using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Eval;
using Salon.Install;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary>What <c>salon eval</c> takes from the process and the machine around it.</summary>
internal sealed record EvalWorld
{
    /// <summary>The root of the repository the command is run in.</summary>
    public required Func<string> Root { get; init; }

    public required TextWriter Out { get; init; }

    public required TextWriter Error { get; init; }

    /// <summary>Reads a variable of the environment.</summary>
    public required Func<string, string?> Variable { get; init; }

    /// <summary>The providers the command line knows, from which its options and usage are built.</summary>
    public required ProviderRegistrations Providers { get; init; }

    public required Func<string, IReadOnlyDictionary<string, string>, IAgentProvider> Provider { get; init; }

    /// <summary>Starts what serves tools, for a provider whose agents call them over the tool endpoint.</summary>
    public required Func<Task<ToolServing>> Serving { get; init; }

    /// <summary>Salon's commit that is run, and whether its checkout holds changes that are not committed.</summary>
    public required Func<string, (string Commit, bool Changed)> Salon { get; init; }

    /// <summary>The build as a task's log records it; empty where none is known.</summary>
    public string BuildVersion { get; init; } = "";

    public string CasesFolder { get; init; } = CaseReader.BesideTheBuild;

    /// <summary>What makes a task case's fixture a repository, of the kind the command's source control opens.</summary>
    public IFixtureRepositories Fixtures { get; init; } = new GitFixtureRepositories();

    /// <summary>The time a new run is named by.</summary>
    public required Func<DateTimeOffset> Now { get; init; }
}

/// <summary>
/// <c>salon eval probes</c>, <c>salon eval review</c>, <c>salon eval tasks</c>, <c>salon eval pin</c> and
/// <c>salon eval reviews</c>. All are the person's: none runs inside a task's step.
/// </summary>
internal sealed class EvalCommand(ISourceControl sourceControl, TaskEvals taskRuns, EvalWorld world)
{
    private const int DefaultRepeats = Baseline.FewestRepeats;

    private const string UsageTemplate = """
        salon eval probes [<case>...] --provider <provider> --model <model> --budget <weighted tokens>
                  [--repeats <number>] [--resume <run>] {provider-options}
        salon eval review [<case>...], with the options of probes
        salon eval tasks [<case>...] --provider <provider> --budget <weighted tokens> [--model <level>=<model>]...
                  [--repeats <number>] [--resume <run>] {provider-options}
        salon eval pin <run>
        salon eval reviews
        """;

    private string Usage => UsageTemplate.Replace("{provider-options}", world.Providers.OptionsUsage(), StringComparison.Ordinal);

    public async Task<int> RunAsync(IReadOnlyList<string> args)
    {
        if (args is not (["probes" or "review" or "tasks", ..] or ["pin", _] or ["reviews"]))
        {
            return Fail(Program.Invalid, Usage);
        }

        // First, so that nothing is read, spent or written for an agent.
        if (StepMark.Marked(world.Variable))
        {
            return Fail(Program.SetupFailed,
                $"salon eval {args[0]} is the person's to run, and this is inside a task's step: {StepMark.Variable} is set.");
        }

        try
        {
            return args[0] switch
            {
                "pin" => Pin(args[1]),
                "reviews" => Reviews(),
                _ => await ProbeAsync(args[0], [.. args.Skip(1)]),
            };
        }
        catch (Exception e) when (e is ProbeCaseException or JsonException or ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return Fail(Program.SetupFailed, e.Message);
        }
    }

    private int Pin(string run)
    {
        var root = world.Root();
        var results = new RunResults(root, run);
        if (!File.Exists(results.FilePath))
        {
            return Fail(Program.SetupFailed, $"No results of a run '{run}' are saved: {results.FilePath} is not there.");
        }

        var saved = results.Read();
        Baseline.Pin(root, saved);
        world.Out.WriteLine($"Pinned {saved.Select(r => r.Case).Distinct().Count()} case(s) of run {run} as the baseline, in evals/baseline.json. Commit it to keep it.");
        return Program.Ok;
    }

    private int Reviews()
    {
        var read = PersonReviews.All(new TaskArchive(world.Root(), sourceControl));
        Say("Only the tasks on this machine are counted.");
        if (read.Tallies.Count == 0)
        {
            Say("No review in the logs that were read passed or gave no answer.");
        }

        foreach (var tally in read.Tallies)
        {
            var group = tally.Group;
            Say($"{group.Role} on {Held(group.Model)}{Beside(group.Effort)}, instructions {Held(group.RoleMark)}, templates {Held(group.TextsMark)}:");
            Say($"  passed, then approved at a gate: {tally.Approved}");
            Say($"  passed, then sent back or declined at a gate: {tally.Overruled.Count}");
            foreach (var one in tally.Overruled)
            {
                var task = one.Address.Length > 0 ? $"{one.Address} ({one.TaskId})" : one.TaskId;
                var done = one.BackTo is null ? "declined" : $"sent back to {one.BackTo}";
                var reason = one.Reason.Length > 0 ? $"\"{one.Reason.ReplaceLineEndings(" ")}\"" : "no reason given";
                Say($"    {task}, {one.StepId} attempt {one.Attempt}: {done} at gate {one.Gate}, {one.At.ToUniversalTime():yyyy-MM-dd HH:mm}Z, by {(one.By.Length > 0 ? one.By : "unknown")}: {reason}");
            }

            Say($"  passed, with no decision of a person: {tally.Undecided}");
            Say($"  no answer: {tally.NoAnswer}");
        }

        if (read.Skipped.Count > 0)
        {
            Say("Skipped, as their logs could not be read:");
            foreach (var skipped in read.Skipped)
            {
                Say($"  {skipped.TaskId}: \"{skipped.Why.ReplaceLineEndings(" ")}\"");
            }
        }

        return Program.Ok;

        void Say(string line) => world.Out.WriteLine(FrictionCommand.Printable(line));

        static string Held(string value) => value.Length > 0 ? value : "(missing)";
    }

    private async Task<int> ProbeAsync(string command, IReadOnlyList<string> args)
    {
        var tasks = command == "tasks";
        var names = new List<string>();
        var flags = new Dictionary<string, string>();
        var levels = new Dictionary<string, string>();
        for (var i = 0; i < args.Count; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                names.Add(args[i]);
                continue;
            }

            var flag = args[i][2..];
            if (tasks && flag == "model")
            {
                if (i + 1 == args.Count || args[++i].Split('=', 2) is not [{ Length: > 0 } level, { Length: > 0 } chosen] || !levels.TryAdd(level, chosen))
                {
                    return Fail(Program.Invalid, "salon eval tasks takes --model <level>=<model>, once for a level.");
                }

                continue;
            }

            if ((!SalonFlags.Eval.Contains(flag) && !world.Providers.OptionNames.Contains(flag)) || i + 1 == args.Count || !flags.TryAdd(flag, args[++i]))
            {
                return Fail(Program.Invalid, Usage);
            }
        }

        if (!flags.TryGetValue("budget", out var budgetText))
        {
            return Fail(Program.Invalid, $"salon eval {command} needs --budget <weighted tokens>: the most it may spend.");
        }

        if (!long.TryParse(budgetText, NumberStyles.None, CultureInfo.InvariantCulture, out var budget) || budget <= 0)
        {
            return Fail(Program.Invalid, $"--budget takes a whole number of weighted tokens above zero, not '{budgetText}'.");
        }

        var repeats = DefaultRepeats;
        if (flags.TryGetValue("repeats", out var repeatsText) && (!int.TryParse(repeatsText, NumberStyles.None, CultureInfo.InvariantCulture, out repeats) || repeats <= 0))
        {
            return Fail(Program.Invalid, $"--repeats takes a whole number above zero, not '{repeatsText}'.");
        }

        var named = flags.GetValueOrDefault("model", "");
        if (!flags.TryGetValue("provider", out var providerName) || (!tasks && !flags.ContainsKey("model")))
        {
            return Fail(Program.Invalid, tasks ? "salon eval tasks needs --provider <provider>." : $"salon eval {command} needs --provider <provider> and --model <model>.");
        }

        var root = world.Root();
        var config = ConfigLoader.Load(root) with { Provider = providerName };
        var model = config.SelectedModels.GetValueOrDefault(named, named);
        var review = command == "review";
        var all = Probes.Reader().ReadAll(world.CasesFolder)
            .Where(c => tasks ? c is TaskCase : review ? c is ReviewCase : c is ProbeCase)
            .ToList();
        if (names.FirstOrDefault(name => all.All(c => c.Name != name)) is { } unknown)
        {
            var kind = tasks ? "task case" : review ? "review case" : "case";
            return Fail(Program.Invalid, $"There is no {kind} '{unknown}'. The cases are: {(all.Count == 0 ? "none" : string.Join(", ", all.Select(c => c.Name)))}.");
        }

        // A configured entry carries its effort; a bare id has none.
        ModelChoice Bare(string name) => ModelSelection.Find(config, name) ?? new(name, providerName, name, 0);
        var choices = tasks
            ? TaskEvals.Levels(world.CasesFolder, all.OfType<TaskCase>())
                .Select(level => levels.TryGetValue(level, out var chosen) ? Bare(chosen) : ModelSelection.Find(config, level))
                .OfType<ModelChoice>()
            : [Bare(named)];
        if (UnfitModel.Refusal(ModelSelection.UnfitChoices(config, providerName, choices)) is { } unfit)
        {
            return Fail(Program.SetupFailed, unfit);
        }

        // With no names, probes leaves the review cases to their own command, so that running both pays for them once.
        var cases = all.Where(c => names.Count == 0 ? tasks || review || c is not ReviewCase : names.Contains(c.Name)).ToList();
        if (cases.Count == 0)
        {
            return Fail(Program.SetupFailed, $"There is no case to run in {world.CasesFolder}.");
        }

        var run = flags.GetValueOrDefault("resume") ?? NewRun(root, world.Now());
        var results = new RunResults(root, run);
        if (flags.ContainsKey("resume") && !File.Exists(results.FilePath))
        {
            return Fail(Program.SetupFailed, $"No results of a run '{run}' are saved to resume: {results.FilePath} is not there.");
        }

        var saved = results.Read();
        var baseline = Baseline.Read(root);
        var options = flags.Where(f => !SalonFlags.Eval.Contains(f.Key)).ToDictionary(f => f.Key, f => f.Value);
        var provider = world.Provider(providerName, options);
        var (commit, changed) = world.Salon(root);
        var serving = provider.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) ? await world.Serving() : null;

        int count;
        string? effort;
        Estimate estimate;
        Func<Action<EvalResult>, Task<ProbeRunEnd>> start;
        if (tasks)
        {
            // Every level any task case uses, so that running some of the cases records the same models as running all.
            var used = TaskEvals.Levels(world.CasesFolder, all.OfType<TaskCase>());
            if (levels.Keys.FirstOrDefault(level => !used.Contains(level)) is { } unused)
            {
                return Fail(Program.Invalid, $"No task case uses the level '{unused}'. The levels are: {string.Join(", ", used)}.");
            }

            if (used.FirstOrDefault(level => !levels.ContainsKey(level) && !config.SelectedModels.ContainsKey(level)) is { } missing)
            {
                return Fail(Program.SetupFailed, $"No model is given for the level '{missing}': give --model {missing}=<model>, or map it under models in {SalonConfig.RelativePath}.");
            }

            var settings = new TaskSettings
            {
                Provider = provider,
                Models = used.ToDictionary(level => level, level => levels.TryGetValue(level, out var chosen) ? config.SelectedModels.GetValueOrDefault(chosen, chosen) : config.SelectedModels[level]),
                Efforts = used.Select(level => (level, effort: (levels.TryGetValue(level, out var chosen) ? Bare(chosen) : ModelSelection.Find(config, level))?.Effort))
                    .Where(e => e.effort is not null).ToDictionary(e => e.level, e => e.effort!),
                Weights = config,
                CasesFolder = world.CasesFolder,
                Commit = commit,
                Changed = changed,
                Serving = serving,
                BuildVersion = world.BuildVersion,
                Fixtures = world.Fixtures,
                Now = () => world.Now().ToUniversalTime(),
            };
            model = settings.Model;
            effort = settings.Effort;
            var planned = TaskEvals.Plan(settings, cases.OfType<TaskCase>(), repeats, saved);
            (count, estimate) = (planned.Count, TaskEvals.EstimateOf(planned, baseline));
            start = ended => taskRuns.RunAsync(settings, planned, budget, ended);
        }
        else
        {
            var settings = new ProbeSettings
            {
                Now = () => world.Now().ToUniversalTime(),
                Provider = provider,
                Model = model,
                Effort = choices.Single().Effort,
                Weights = config,
                CasesFolder = world.CasesFolder,
                Commit = commit,
                Changed = changed,
                Serving = serving,
            };
            effort = settings.Effort;
            var planned = Probes.Plan(settings, cases.OfType<ProbeCase>(), repeats, saved);
            (count, estimate) = (planned.Count, Probes.EstimateOf(planned, baseline));
            start = ended => Probes.RunAsync(settings, planned, budget, ended);
        }

        world.Out.WriteLine($"run {run}: {cases.Count} case(s), {repeats} repeat(s) each, on {model}{Beside(effort)} ({provider.Name}).");
        world.Out.WriteLine($"{count} repeat(s) to run; {(cases.Count * repeats) - count} held by saved results.");
        world.Out.WriteLine($"Estimate: {estimate.Tokens} weighted tokens ({estimate.FromBaseline} repeat(s) reckoned from the baseline, {estimate.Repeats - estimate.FromBaseline} at their case's limit). Cap: {budget}.");
        if (tasks)
        {
            world.Out.WriteLine($"A task is stopped at {TaskEvals.BoundOverLimit} times its case's limit. The one under way when the cap is reached is left to finish.");
        }

        var end = await start(result =>
        {
            results.Save(result);
            world.Out.WriteLine($"{result.Case} #{result.Repeat}: {Word(result.Outcome)}, {result.Tokens} of {result.Limit} weighted tokens. {FrictionCommand.Printable(result.Detail.ReplaceLineEndings(" "))}");
            if (result.Columns is not null)
            {
                world.Out.WriteLine($"  {TaskScore.Said(result)}");
            }
        });

        world.Out.WriteLine($"Used {end.Spent} weighted tokens.");
        if (end.NotStarted > 0)
        {
            world.Out.WriteLine($"{end.NotStarted} repeat(s) not started: {(end.AtLimit ? "the provider's limit was reached" : "the cap was reached")}. Resume with --resume {run}.");
        }

        var held = results.Read();
        if (tasks)
        {
            world.Out.WriteLine($"Columns of run {run}:");
            foreach (var result in Eval.Results.Standing(held).Where(r => r.Columns is not null))
            {
                world.Out.WriteLine($"  {result.Case} #{result.Repeat}: {Word(result.Outcome)}; {TaskScore.Said(result)}");
            }
        }

        Print(Comparison.Of(baseline, held), baseline is not null);
        if (review)
        {
            Print(Calibration.Of(all.OfType<ReviewCase>(), held));
        }

        return end.AtLimit ? Program.ProviderLimit : end.NotStarted > 0 ? Program.BudgetExceeded : Program.Ok;
    }

    private static string NewRun(string root, DateTimeOffset now)
    {
        var stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var run = stamp;
        for (var i = 2; File.Exists(new RunResults(root, run).FilePath); i++)
        {
            run = $"{stamp}-{i}";
        }

        return run;
    }

    private void Print(IReadOnlyList<Comparison> comparisons, bool pinned)
    {
        var output = world.Out;
        if (!pinned)
        {
            output.WriteLine("No baseline is pinned: there is nothing to compare with. salon eval pin <run> pins one.");
        }

        foreach (var compared in comparisons)
        {
            output.WriteLine($"{compared.Model}{Beside(compared.Effort)} ({compared.Provider}): {Said(compared)}");
            foreach (var one in compared.Cases)
            {
                output.WriteLine($"  {one.Case}: pinned {Said(one.Pinned)}; now {Said(one.Now)}");
            }

            List("not in the baseline", compared.NotPinned);
            List("not in this run", compared.NotRun);
            List("case changed since pinned", compared.Changed);
            List("no answer", compared.Unanswered);
        }

        void List(string what, IReadOnlyList<string> cases)
        {
            if (cases.Count > 0)
            {
                output.WriteLine($"  {what}: {string.Join(", ", cases)}");
            }
        }
    }

    private void Print(IReadOnlyList<Calibration> calibrations)
    {
        var output = world.Out;
        foreach (var one in calibrations)
        {
            var faulty = one.Kinds.Where(k => k.Kind != FaultKind.Sound).ToList();
            var sound = one.Kinds.Where(k => k.Kind == FaultKind.Sound).ToList();
            var blocked = one.Kinds.Sum(k => k.Blocked);
            output.WriteLine($"Calibration of the reviewer on {one.Model}{Beside(one.Effort)} ({one.Provider}):");
            output.WriteLine($"  faults passed: {faulty.Sum(k => k.Wrong)} of {faulty.Sum(k => k.Answered)}");
            output.WriteLine($"  sound changes failed: {sound.Sum(k => k.Wrong)} of {sound.Sum(k => k.Answered)}");
            output.WriteLine($"  failures that name no faulty file: {faulty.Sum(k => k.Unnamed)} of {faulty.Sum(k => k.Answered - k.Wrong)}");
            output.WriteLine($"  blocked reviews: {blocked} of {blocked + one.Kinds.Sum(k => k.Answered)}");
            output.WriteLine("  by kind:");
            foreach (var kind in one.Kinds)
            {
                output.WriteLine(kind.Kind == FaultKind.Sound
                    ? $"    {Word(kind.Kind)}: {kind.Wrong} of {kind.Answered} failed; {kind.Blocked} blocked"
                    : $"    {Word(kind.Kind)}: {kind.Wrong} of {kind.Answered} passed; {kind.Unnamed} of {kind.Answered - kind.Wrong} failures name no faulty file; {kind.Blocked} blocked");
            }

            foreach (var miss in one.Misses)
            {
                var what = miss.What switch
                {
                    MissKind.FaultPassed => "a fault passed",
                    MissKind.SoundFailed => "a sound change failed",
                    _ => "failed without naming a faulty file",
                };
                output.WriteLine($"  miss: {miss.Result.Case} #{miss.Result.Repeat} ({Word(miss.Fault)}), {what}. Findings:");
                foreach (var line in (miss.Result.Findings ?? "(none saved)").ReplaceLineEndings("\n").Split('\n'))
                {
                    output.WriteLine($"    {line}");
                }
            }
        }
    }

    private static string Beside(string? effort) => effort is null ? "" : $" at {effort}";

    private static string Word(FaultKind kind) => Calibration.NameOf(kind);

    private static string Said(Comparison compared) => compared.Verdict == Verdict.NothingToCompare
        ? "nothing to compare with the baseline."
        : $"{compared.Verdict.ToString().ToLowerInvariant()}: pass rate {Percent(compared.Rate)}, pinned {Percent(compared.PinnedRate)}, noise floor {Percent(compared.Floor)}.";

    private static string Said(Tally tally) => $"{tally.Pass} pass, {tally.OverBudget} over budget, {tally.Fail} fail, {tally.Blocked} blocked";

    private static string Percent(double? rate) => ((rate ?? 0) * 100).ToString("0", CultureInfo.InvariantCulture) + "%";

    private static string Word(EvalOutcome outcome) => outcome == EvalOutcome.OverBudget ? "over budget" : outcome.ToString().ToLowerInvariant();

    private int Fail(int code, string message)
    {
        world.Error.WriteLine(message);
        return code;
    }

    /// <summary>
    /// An installed build says its own commit. A build of the source tree is taken to be run in salon's checkout, whose
    /// saved results are no change to salon.
    /// </summary>
    public static (string Commit, bool Changed) Checkout(string version, string root) => version != SalonHome.Dev
        ? (version, false)
        : (Git(root, "rev-parse", "HEAD"), Git(root, "status", "--porcelain", "--", ".", ":(exclude)evals/results").Length > 0);

    private static string Git(string root, params string[] arguments)
    {
        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException("git could not be started.");
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new InvalidOperationException($"git {arguments[0]} failed: {error.GetAwaiter().GetResult().Trim()}");
    }
}
