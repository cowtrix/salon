using System.Globalization;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary>
/// `salon measure`: what <see cref="CompressionMeasure"/> counts over this repository's task archive, with
/// `--attempts` what <see cref="AttemptMeasure"/> counts over it, and with `--turns` what <see cref="TurnMeasure"/>
/// counts over the logs of its conversations in salon's data folder. It writes only to the terminal. It takes no
/// provider.
/// </summary>
internal sealed class MeasureCommand(TaskArchive archive, ISourceControl sourceControl, string working, string data, TextWriter output)
{
    public sealed record Request(
        DateTimeOffset? Since, DateTimeOffset? Until, IReadOnlyList<string> Builds, bool Turns, bool Attempts, CostShares Shares);

    private const string Usage = "measure takes --turns or --attempts, --since <date>, --until <date> and --build <id>, which may be repeated; "
        + "with --attempts also --cache-read-share, --cache-write-share, --cache-hour-write-share and --output-share <number>.";

    private static readonly string[] ShareOptions = ["--cache-read-share", "--cache-write-share", "--cache-hour-write-share", "--output-share"];

    /// <summary>What the options ask; null where they are not understood, which <paramref name="refusal"/> then says.</summary>
    public static Request? Options(string[] options, out string? refusal)
    {
        refusal = null;
        DateTimeOffset? since = null;
        DateTimeOffset? until = null;
        var builds = new List<string>();
        var turns = false;
        var attempts = false;
        var shares = new Dictionary<string, double>(StringComparer.Ordinal);
        for (var i = 0; i < options.Length; i++)
        {
            var name = options[i];
            if (name == "--turns")
            {
                turns = true;
                continue;
            }

            if (name == "--attempts")
            {
                attempts = true;
                continue;
            }

            if (name is not ("--since" or "--until" or "--build") && !ShareOptions.Contains(name, StringComparer.Ordinal))
            {
                refusal = $"measure has no option '{name}'. {Usage}";
                return null;
            }

            if (i + 1 >= options.Length || options[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                refusal = $"{name} takes a value. {Usage}";
                return null;
            }

            var value = options[++i];
            if (name == "--build")
            {
                if (!builds.Contains(value, StringComparer.Ordinal))
                {
                    builds.Add(value);
                }

                continue;
            }

            if (ShareOptions.Contains(name, StringComparer.Ordinal))
            {
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var share) || !double.IsFinite(share) || share < 0)
                {
                    refusal = $"{name} takes a number of zero or more, such as 1.25, not '{value}'.";
                    return null;
                }

                if (!shares.TryAdd(name, share))
                {
                    refusal = $"{name} is given twice.";
                    return null;
                }

                continue;
            }

            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
            {
                refusal = $"{name} takes a date such as 2026-12-18, not '{value}'.";
                return null;
            }

            if (name == "--since" ? since is not null : until is not null)
            {
                refusal = $"{name} is given twice.";
                return null;
            }

            if (name == "--since")
            {
                since = date;
            }
            else
            {
                until = date;
            }
        }

        if (since is { } from && until is { } to && to <= from)
        {
            refusal = "--until must be later than --since.";
            return null;
        }

        if (turns && builds.Count > 0)
        {
            refusal = "--build selects builds of tasks, and --turns measures conversations: give one of them.";
            return null;
        }

        if (turns && attempts)
        {
            refusal = "--attempts measures the attempts of tasks, and --turns measures conversations: give one of them.";
            return null;
        }

        if (!attempts && shares.Count > 0)
        {
            refusal = $"{shares.Keys.First()} prices the cost of attempts: give it with --attempts.";
            return null;
        }

        var priced = new CostShares();
        foreach (var (name, share) in shares)
        {
            priced = name switch
            {
                "--cache-read-share" => priced with { CacheRead = share },
                "--cache-write-share" => priced with { CacheWrite = share },
                "--cache-hour-write-share" => priced with { CacheHourWrite = share },
                _ => priced with { Output = share },
            };
        }

        return new Request(since, until, builds, turns, attempts, priced);
    }

    public int Run(Request range)
    {
        if (range.Turns)
        {
            return RunTurns(range);
        }

        if (range.Attempts)
        {
            return RunAttempts(range);
        }

        var (tasks, unreadable) = SavedTasks();
        var whole = CompressionMeasure.Of(tasks.Select(MeasuredTask.Of));
        var report = new CompressionReport([.. whole.Attempts.Where(a => (range.Since is not { } s || a.Started >= s) && (range.Until is not { } u || a.Started < u))]);

        Line($"Measure of the first implement attempts of tasks of the 'reviewed' workflow, {report.Attempts.Count} in range.");
        Line("Time used for the dates: when the task's first implement attempt started, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");
        Line($"Builds: {(range.Builds.Count == 0 ? "every recorded build, each apart" : string.Join(", ", range.Builds))}");
        Line($"Overview consumption: {CompressionMeasure.OverviewConsumption}");

        Heading("Left out of every comparison");
        Tasks("Unfinished attempts (the log holds no finish)", report.Unfinished.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Attempts of no single known build", report.Excluded.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Tasks whose records could not be read", unreadable);

        Heading("Missing evidence");
        var missing = report.Attempts
            .Select(a => (a.TaskId, Gaps: Gaps(a)))
            .Where(m => m.Gaps.Count > 0)
            .Select(m => $"{m.TaskId}: {string.Join("; ", m.Gaps)}")
            .ToList();
        Tasks("Attempts with a gap in the log", missing);

        var byBuild = report.ByBuild;
        IReadOnlyList<string> shown = range.Builds.Count == 0 ? [.. byBuild.Keys] : range.Builds;
        foreach (var build in shown)
        {
            Heading($"Build {Printable(build)}");
            if (byBuild.TryGetValue(build, out var split))
            {
                Figures(split);
            }
            else
            {
                Line("No finished attempt of this build records it as its one build.");
            }
        }

        if (range.Builds.Count > 0)
        {
            Heading($"Combined: {Printable(string.Join(", ", range.Builds))}");
            Figures(report.Combined(range.Builds));
        }

        Definitions();
        return Program.Ok;
    }

    private (List<SavedTask> Tasks, List<string> Unreadable) SavedTasks()
    {
        var tasks = new List<SavedTask>();
        var unreadable = new List<string>();
        foreach (var id in archive.TaskIds())
        {
            try
            {
                tasks.Add(archive.Saved(id));
            }
            catch (SalonSetupException)
            {
                unreadable.Add(id);
            }
        }

        return (tasks, unreadable);
    }

    private int RunAttempts(Request range)
    {
        var weights = ConfigLoader.Weights(PlanLandings.Open(working, sourceControl).MainRootFolder);
        var (tasks, unreadable) = SavedTasks();
        var chosen = AttemptMeasure.Of(tasks)
            .Where(a => (range.Since is not { } s || a.Started >= s) && (range.Until is not { } u || a.Started < u))
            .OrderBy(a => a.Started)
            .ToList();
        var finished = chosen.Where(a => a.Finished).ToList();
        var shares = range.Shares;

        Line($"Measure of the attempts of implementer steps, {chosen.Count} in range.");
        Line("Implementer: an author step titled 'Implementer' or taken from the step 'implement' or 'implement-contained'; "
            + "with neither a title nor a step it was taken from, an author step with the id 'implement'. Every workflow is counted.");
        Line("Time used for the dates: when the attempt's first start was logged, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");
        Line($"Builds: {(range.Builds.Count == 0 ? "all together, named under each group" : string.Join(", ", range.Builds))}");
        Line($"Cost of a token in fresh input tokens: fresh input 1, cache read {Number(shares.CacheRead)}, cache write kept five minutes "
            + $"{Number(shares.CacheWrite)}, kept an hour {Number(shares.CacheHourWrite)}, output {Number(shares.Output)}.");

        Heading("Left out of every figure");
        Tasks("Unfinished attempts (the log holds no finish)", chosen.Where(a => !a.Finished).Select(a => $"{Named(a)} ({Built(a)})"));
        if (range.Builds.Count > 0)
        {
            Tasks("Attempts of no single known build", finished.Where(a => a.BuildState != BuildState.Known).Select(a => $"{Named(a)} ({Built(a)})"));
        }

        Tasks("Tasks whose records could not be read", unreadable);

        if (range.Builds.Count == 0)
        {
            Heading("All builds");
            Attempted(finished, weights, shares);
        }
        else
        {
            foreach (var build in range.Builds)
            {
                Heading($"Build {Printable(build)}");
                var these = finished.Where(a => a.Build == build).ToList();
                if (these.Count > 0)
                {
                    Attempted(these, weights, shares);
                }
                else
                {
                    Line("No finished attempt of this build records it as its one build.");
                }
            }

            Heading($"Combined: {Printable(string.Join(", ", range.Builds))}");
            Attempted([.. finished.Where(a => a.Build is { } build && range.Builds.Contains(build, StringComparer.Ordinal))], weights, shares);
        }

        AttemptDefinitions();
        return Program.Ok;
    }

    private void Attempted(IReadOnlyList<MeasuredStepAttempt> attempts, SalonConfig weights, CostShares shares)
    {
        var f = AttemptFigures.Of(attempts, weights, shares);

        Group("First attempts", f.First, [.. attempts.Where(a => !a.Repeat)]);
        Line($"  Read files an earlier step of the task had read: {Share(f.ReadEarlierShare)} "
            + $"({f.ReadEarlier} of {f.ReadFiles} files, {f.ReadShareAttempts} attempts). Left out for no earlier agent step: {f.NoEarlierStep} attempts.");

        Line();
        Group("Repeat attempts", f.Repeat, [.. attempts.Where(a => a.Repeat)]);
        Line($"  Began within an hour of the attempt before: {f.WithinHour} of {f.Repeat.Attempts}. Later: {f.AfterHour}. Unknown: {f.HourUnknown}.");
        Line($"  Repeats whose attempt before has a known session size: {f.SizedBefore}.");
        foreach (var size in AttemptFigures.Sizes)
        {
            Line($"  Attempt before ended at {size} tokens or over: {Share(f.AtOrOverShare(size))} ({f.AtOrOver[size]} of {f.SizedBefore}).");
        }

        Line();
        Line($"Share of weighted tokens that repeats took: {Share(f.RepeatShare)} ({f.RepeatWeighted} of {f.FirstWeighted + f.RepeatWeighted}; "
            + $"{f.Repeat.Recorded} repeat and {f.First.Recorded} first attempts with recorded usage).");

        Line();
        var armed = f.Arms.Values.Sum(a => a.Attempts);
        if (armed == 0)
        {
            Line("Trial arms: no attempt records one.");
            return;
        }

        Line($"Trial arms. In no arm, as they record none: {attempts.Count - armed} attempts.");
        foreach (var (arm, figures) in f.Arms)
        {
            Arm(arm, figures, [.. attempts.Where(a => a.Arm == arm)]);
        }
    }

    private void Arm(TrialArm arm, ArmFigures f, IReadOnlyList<MeasuredStepAttempt> attempts)
    {
        Line();
        Line($"{arm} arm: {f.Attempts} attempts.");
        if (f.Attempts == 0)
        {
            return;
        }

        var back = f.SentBack;
        Line($"  Builds: {BuildsOf(attempts)}.");
        Line($"  Sent-back attempts: {back.Attempts}. With recorded usage: {back.Recorded}.");
        Line($"  Went on in a session: {f.WentOn} of {back.Attempts}.");
        var sized = back.Attempts == 0 || f.SizeUnknown < back.Attempts;
        Line($"  Over the line of {StepSessions.CompressionLine} tokens: {Known(f.OverLine, sized)} of {back.Attempts}. Size before unknown: {f.SizeUnknown}.");
        Cost(back);
        Line(back.Recorded == 0
            ? "  Weighted tokens: unknown (0 attempts)."
            : $"  Weighted tokens: {f.Weighted} in total, median {Typical(f.WeightedMedian)} ({back.Recorded} attempts).");
        Line($"  Compression calls: {f.CompressionCalls} ({back.Attempts} attempts).");
        Line($"  Median minutes: {Typical(back.Minutes)} ({back.Recorded} attempts).");
        Line($"  Next review passed: {Share(f.PassShare)} ({f.Passed} of {f.Reviewed}). Left out for no review: {back.Attempts - f.Reviewed}.");
        Line($"  Steps that reached their loop's limit: {f.ReachedLimit} of {f.Steps}.");
        Line($"  Findings with a title of the review before: {f.RepeatedFindings} of {f.Findings}.");
    }

    private static string BuildsOf(IEnumerable<MeasuredStepAttempt> attempts) => string.Join(
        "; ", attempts.GroupBy(Built).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} ({g.Count()})"));

    private void Cost(AttemptGroupFigures f) => Line(f.Recorded == 0
        ? "  Cost in fresh input tokens: unknown (0 attempts)."
        : $"  Cost in fresh input tokens: {f.Cost.ToString("0", CultureInfo.InvariantCulture)} in total, median {Typical(f.CostMedian)} ({f.Recorded} attempts)."
            + (f.CostTooLow > 0 ? $" TOO LOW: {f.CostTooLow} of them have no record of cache writes, or only a lower bound of their use." : ""));

    private void Group(string label, AttemptGroupFigures f, IReadOnlyList<MeasuredStepAttempt> attempts)
    {
        Line($"{label}: {f.Attempts}. With recorded usage: {f.Recorded}; the others are in no median, cost, weighted share or file share.");
        if (f.Attempts == 0)
        {
            return;
        }

        Line($"  Builds: {BuildsOf(attempts)}.");
        Line($"  Median fresh input tokens: {Typical(f.FreshInput)} ({f.Recorded} attempts).");
        Line($"  Median tool calls: {Typical(f.ToolCalls)} ({f.Recorded} attempts).");
        Line($"  Median minutes: {Typical(f.Minutes)} ({f.Recorded} attempts).");
        Line($"  Median session size at the end: {Typical(f.SessionAtEnd)} ({f.Sized} attempts).");
        Cost(f);
    }

    private void AttemptDefinitions()
    {
        Heading("Definitions");
        Line("First attempt: number 1. Repeat: any higher number, whatever sent the step back. A restarted attempt is one attempt.");
        Line("Tokens and tool calls are summed over an attempt's starts. Minutes are those of each start, to its finish or else its last event, without the pauses.");
        Line("Fresh input tokens: input less cached, what was written to the cache included. Tool calls: the calls of salon's tools the log records.");
        Line("Cost: each kind of token at its share above, times the model's weight in salon.json. A write with no record is counted as fresh input.");
        Line("Weighted tokens: as budgets count them, with no cache reads and output as input, times the model's weight.");
        Line("Session size at the end: the last size the attempt records; unknown where the session was compressed after it.");
        Line("Within an hour: from the finish of the attempt before to the repeat's first start.");
        Line("Attempt before ended at a size or over: of the repeats whose attempt before has a known size, whether or not their own usage was recorded.");
        Line("Read file: a distinct path of a successful textual read. Earlier step: another agent step of the task, before the attempt started.");
        Line("The median of an even number is the mean of the middle two; unknown where a median has no attempts.");
        Line("Trial arm: the one the attempt's start records, whether or not the attempt began fresh. An arm's figures are of its finished attempts.");
        Line("Sent back: by a loop or at a gate, since the attempt before. Not salon's own send-back, a question, a time-out, a retry or a conflict.");
        Line("Over the line: the attempt before ended at that size or over. Compression calls: those salon asked for, their tokens and time included.");
        Line("Next review: the first of the step to give a verdict after the attempt and before the step's next one.");
        Line("Loop's limit: the task escalated as a loop back to the step was used up. A step is counted once.");
        Line("Findings: of a review whose step's attempt before sent a report, those with a title of that report. Reworded ones are missed.");
        Line("These figures show association. They do not show that one thing causes another.");
    }

    private static string Named(MeasuredStepAttempt a) => $"{a.TaskId} {a.StepId} attempt {a.Number}";

    private static string Built(MeasuredStepAttempt a) => a.BuildState switch
    {
        BuildState.Known => $"build {Printable(a.Build!)}",
        BuildState.Missing => "no recorded build",
        BuildState.Unidentifiable => "unidentifiable build",
        _ => $"mixed builds: {string.Join(", ", a.Builds.Select(Starting))}",
    };

    private static string Starting(string? build) =>
        build is null ? "none recorded"
        : build.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) ? "unidentifiable"
        : Printable(build);

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Typical(double? median) => median is { } known ? known.ToString("0.#", CultureInfo.InvariantCulture) : "unknown";

    private int RunTurns(Request range)
    {
        // The list holds main checkouts, and this may be run from a worktree.
        var mainRoot = PlanLandings.Open(working, sourceControl).MainRootFolder;
        var key = ListedKey(mainRoot);
        var weights = ConfigLoader.Weights(mainRoot);

        var conversations = new List<MeasuredConversation>();
        var unreadable = new List<(ConversationRole Role, string Name)>();
        var owners = new List<string>();
        Read(ConversationRole.Desk, "", DeskRoom.Folder(data, key));
        var plans = PlanNoteFile.Folder(data, key);
        foreach (var folder in Directory.Exists(plans) ? Directory.EnumerateDirectories(plans).Order(StringComparer.Ordinal) : Enumerable.Empty<string>())
        {
            Read(ConversationRole.Owner, Path.GetFileName(folder), folder);
        }

        foreach (var folder in SpecialistRoom.Folders(data, key).Order(StringComparer.Ordinal))
        {
            Read(ConversationRole.Specialist, Path.GetFileName(folder), folder);
        }

        var turns = TurnMeasure.Of(conversations, range.Since, range.Until);
        var givenUp = TurnMeasure.GivenUp(conversations, range.Since, range.Until);

        Line($"Measure of the turns of this repository's conversations, {turns.Count} in range.");
        Line("Time used for the dates: when the turn began, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");

        Heading("Left out of every figure");
        Tasks("Conversations whose log could not be read to its end", unreadable.Select(u => Conversation(u.Role, u.Name)));

        Role("Owners", ConversationRole.Owner);
        foreach (var plan in owners)
        {
            Heading($"Owner of {Printable(plan)}");
            if (unreadable.Contains((ConversationRole.Owner, plan)))
            {
                Line("Unknown: its log could not be read to its end.");
            }
            else
            {
                Turned(
                    TurnFigures.Of(turns.Where(t => t.Role == ConversationRole.Owner && t.Name == plan), weights),
                    givenUp.Count(c => c.Role == ConversationRole.Owner && c.Name == plan));
            }
        }

        Role("Desk", ConversationRole.Desk);
        Role("Specialists", ConversationRole.Specialist);

        foreach (var provider in turns.GroupBy(t => t.Provider).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            Heading($"Turns by length of break: {(provider.Key.Length == 0 ? "no recorded provider" : Printable(provider.Key))}");
            ByBreak([.. provider]);
        }

        foreach (var (label, role) in Roles)
        {
            Heading($"Split of fresh tokens: {label}");
            if (Unknown(role))
            {
                Line("Unknown: no log of these could be read to its end.");
            }
            else
            {
                Split([.. turns.Where(t => t.Role == role)], weights);
            }
        }

        Heading("Size of a compressed session");
        foreach (var (label, role) in Roles.Where(r => r.Role != ConversationRole.Specialist))
        {
            if (Unknown(role))
            {
                Line($"{label}: unknown, as no log of these could be read to its end.");
                continue;
            }

            var sizes = CompressedSizes.Of(turns.Where(t => t.Role == role));
            Line($"{label}: median {Typical(sizes.Median)} tokens at the end of the turn that compressed it ({sizes.Turns} turns).");
        }

        Heading("Estimate of the saving");
        foreach (var (label, role) in Roles)
        {
            if (Unknown(role))
            {
                Line($"{label}: unknown, as no log of these could be read to its end.");
                continue;
            }

            var e = SavingEstimate.Of(turns.Where(t => t.Role == role));
            Line($"{label}: median fresh tokens of a turn that began a session {Median(e.BeganMedian)} ({e.Began} turns), "
                + $"of a turn after a break {Median(e.AfterBreakMedian)} ({e.AfterBreak} turns). "
                + $"Estimate of the saving: {Median(e.Saving)}.");
        }

        TurnDefinitions();
        return Program.Ok;

        void Read(ConversationRole role, string name, string folder)
        {
            var log = Path.Combine(folder, ConversationHost.LogFile);
            if (!File.Exists(log))
            {
                return;
            }

            if (role == ConversationRole.Owner)
            {
                owners.Add(name);
            }

            try
            {
                var read = new EventStore(log).ReadFrom(0);
                if (read.Problem is null)
                {
                    conversations.Add(new(role, name, read.Events));
                    return;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }

            unreadable.Add((role, name));
        }

        // Every log there is of the role was unreadable, so its figures are not nothing.
        bool Unknown(ConversationRole role) => unreadable.Any(u => u.Role == role) && conversations.All(c => c.Role != role);

        void Role(string label, ConversationRole role)
        {
            Heading(label);
            if (Unknown(role))
            {
                Line("Unknown: no log of these could be read to its end.");
                return;
            }

            if (unreadable.Count(u => u.Role == role) is var lost and > 0)
            {
                Line($"Without {lost} that could not be read.");
            }

            Turned(TurnFigures.Of(turns.Where(t => t.Role == role), weights), givenUp.Count(c => c.Role == role));
        }
    }

    private static readonly (string Label, ConversationRole Role)[] Roles =
        [("Owners", ConversationRole.Owner), ("Desk", ConversationRole.Desk), ("Specialists", ConversationRole.Specialist)];

    private string ListedKey(string mainRoot)
    {
        var root = Path.GetFullPath(mainRoot);
        try
        {
            return new RepositoryList(data, sourceControl).Read()
                    .FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase))?.Key
                ?? throw new SalonSetupException(SetupError.NothingToActOn,
                    $"{root} is not on this machine's list of repositories, so salon keeps no conversations of it to measure. 'salon repos add' lists it.");
        }
        catch (RepositoryListException e)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, e.Message);
        }
    }

    private static string Conversation(ConversationRole role, string name) => role switch
    {
        ConversationRole.Desk => "the Desk",
        ConversationRole.Owner => $"the owner of {name}",
        _ => $"the Specialist {name}",
    };

    private void Turned(TurnFigures f, int givenUp)
    {
        var sums = f.Turns == 0 || f.Unrecorded < f.Turns;
        var judged = f.AfterBreak > 0 || f.Unjudged == 0;
        Line($"Turns: {f.Turns}.{(f.Unrecorded > 0 ? $" No recorded usage: {f.Unrecorded}, in no sum." : "")}");
        Line($"Fresh tokens: {Known(f.Fresh, sums)}. Weighted tokens: {Known(f.Weighted, sums)}.");
        Line($"Turns after a break: {Known(f.AfterBreak, judged)}."
            + (f.Unjudged > 0 ? $" Over an hour and cannot be judged: {f.Unjudged}." : ""));
        Line($"Fresh tokens in turns after a break: {Known(f.FreshAfterBreak, judged)}.");
        Line($"Old session read again: {Known(f.ReadAgain, judged)}.");
        Line($"Turns after a break told only of a merge, an expected cost passed or an unchanged check: {Known(f.AfterBreakAskedNothing, judged)}.");
        Line($"Sessions given up for age: {givenUp}.");
    }

    private void ByBreak(IReadOnlyList<MeasuredTurn> turns)
    {
        Line($"Began a session, with no break: {turns.Count(t => t.Fresh)} turns.");
        foreach (var length in Enum.GetValues<BreakLength>())
        {
            var these = turns.Where(t => !t.Fresh && t.Length == length).ToList();
            if (length == BreakLength.Unknown)
            {
                if (these.Count > 0)
                {
                    Line($"{Sentence(Length(length))}: {these.Count} turns.");
                    FirstCalls(these);
                }

                continue;
            }

            var unsized = these.Count(t => t.Recorded && t.SessionBefore is null);
            var unrecorded = these.Count(t => !t.Recorded);
            var judged = these.Count == 0 || unsized + unrecorded < these.Count;
            Line($"{Sentence(Length(length))}: {these.Count} turns, {Known(these.Count(t => t.ReachedShare == true), judged)} reached 80% of the earlier session."
                + (unsized + unrecorded > 0 ? $" Cannot be judged: {unsized} with no known size of the session, {unrecorded} with no recorded usage." : ""));
            if (these.Count > 0)
            {
                FirstCalls(these);
            }
        }
    }

    private void FirstCalls(IReadOnlyList<MeasuredTurn> turns)
    {
        var both = turns.Where(t => t.FirstCallFresh is not null && t.SessionBefore is not null).ToList();
        Line(both.Count > 0
            ? $"  First call: {both.Sum(t => t.FirstCallFresh!.Value)} fresh tokens, beside {both.Sum(t => t.SessionBefore!.Value)} of the earlier session, in {both.Count} turns that record both."
            : "  First call's fresh tokens beside the earlier session's size: unknown.");
    }

    private void Split(IReadOnlyList<MeasuredTurn> turns, SalonConfig weights)
    {
        foreach (var place in Enum.GetValues<TurnPlace>())
        {
            var these = turns.Where(t => t.Place == place).ToList();
            var label = place switch
            {
                TurnPlace.AfterBreak => "After a break",
                TurnPlace.Began => "Began a session",
                TurnPlace.Compressed => "Compressed",
                _ => "The rest",
            };
            Line($"{label}: {Part(TurnFigures.Of(these, weights))}");
            if (place != TurnPlace.Rest)
            {
                continue;
            }

            foreach (var group in these.GroupBy(t => (t.Cause, t.Length)).OrderBy(g => g.Key.Cause, StringComparer.Ordinal).ThenBy(g => g.Key.Length))
            {
                Line($"  {group.Key.Cause}, {Length(group.Key.Length)}: {Part(TurnFigures.Of(group, weights))}");
            }
        }
    }

    private static string Part(TurnFigures f)
    {
        var sums = f.Turns == 0 || f.Unrecorded < f.Turns;
        return $"{f.Turns} turns{(f.Unrecorded > 0 ? $" ({f.Unrecorded} with no recorded usage)" : "")}, "
            + $"fresh tokens {Known(f.Fresh, sums)}, output tokens {Known(f.Output, sums)}, tool calls {Known(f.ToolCalls, sums)}.";
    }

    private static string Length(BreakLength length) => length switch
    {
        BreakLength.UnderFive => "break under 5 minutes",
        BreakLength.FiveToFifteen => "break of 5 to 15 minutes",
        BreakLength.FifteenToSixty => "break of 15 to 60 minutes",
        BreakLength.OverSixty => "break over 60 minutes",
        _ => "break not known",
    };

    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Known(long value, bool known) => known ? value.ToString(CultureInfo.InvariantCulture) : "unknown";

    private static string Median(double? value) => value is { } known ? known.ToString("0.#", CultureInfo.InvariantCulture) : "n/a";

    private void TurnDefinitions()
    {
        Heading("Definitions");
        Line("Fresh tokens: input less cached, output left out. Weighted tokens: fresh and output, times the model's weight in salon.json.");
        Line("Began a session: the turn's start is marked as beginning one, whatever ended the session before.");
        Line("Break: from the end of the last turn of the same session to the turn's start. A turn that began a session has none.");
        Line("After a break: began over an hour after that end, and its fresh tokens came to 80% or more of the session's size before it.");
        Line("Size before: the last size above zero the log records in the session before the turn. A size from before a compression does not count.");
        Line("Cannot be judged: over an hour, with no known size or no recorded usage. It is not counted as below 80%.");
        Line("Old session read again: of a turn after a break, the smaller of its fresh tokens and the earlier session's size.");
        Line("No recorded usage: the turn is counted as a turn, and is in no median and no sum.");
        Line("Split: each turn is in one place: after a break, else began a session, else compressed, else the rest.");
        Line("The rest is by the cause salon recorded, else by whether the turn was told of the person's words or of salon's lines only.");
        Line("Tool calls: every call the log records in the turn, of the harness's own tools and of salon's.");
        Line("Told only of a merge, an expected cost passed or an unchanged check: every line the turn was told of is salon's telling of one.");
        Line("Estimate: median fresh tokens of turns after a break, less the median of turns that began a session, times the turns after a break.");
        Line("It is an estimate and no measured saving. The median of an even number is the mean of the middle two; n/a where a median has no turns.");
        Line("Several model calls in one turn add up, so a long turn can reach 80% without the session having been read again. The log cannot tell these apart.");
        Line("A turn that was cut off is ended in the log only when salon next looks at the conversation, so the break after it reads short.");
        Line("Given up for age: a session salon ended as large and no longer kept by the provider, counted by when it ended.");
        Line("A session the provider lost, or one left for another provider, is not given up for age.");
        Line("First call: the fresh tokens of a turn's first model call, summed beside the size before, over the turns that record both.");
        Line("Size of a compressed session: the size a turn records after its compression. A turn that records none is not counted.");
    }

    private static List<string> Gaps(MeasuredAttempt a)
    {
        var gaps = new List<string>();
        if (a.UnsizedReads > 0)
        {
            gaps.Add($"{a.UnsizedReads} of {a.Reads} reads have no recorded size");
        }

        if (a.CutReadPaths.Count > 0)
        {
            gaps.Add($"{a.CutReadPaths.Count} read paths were likely cut by the log and match no brief and no changed file");
        }

        return gaps;
    }

    private void Figures(CompressionSplit split)
    {
        Block("All attempts", split.All);
        Block("Compressed", split.Compressed);
        Block("Not compressed", split.NotCompressed);
        foreach (var (band, figures) in split.Bands)
        {
            Block($"Changed {Band(band)}", figures);
        }
    }

    private void Block(string label, CompressionFigures f)
    {
        var weak = f.Weak ? $" WEAK EVIDENCE: fewer than {CompressionFigures.Enough} attempts." : "";
        Line();
        Line($"{label}: {f.Attempts} attempts, {f.Compressed} compressed.{weak}");
        if (f.Attempts == 0)
        {
            return;
        }

        Line($"  Reads: {f.Reads} of {f.ReadFiles} read files, {f.WholeReads} whole-file reads, {f.UnsizedReads} with no recorded size.");
        Line($"  Whole-file share: {Share(f.WholeShare)} ({f.WholeChars} of {f.TextChars} characters, from the attempts' sized reads).");
        Line($"  Characters per attempt: {(f.CharsPerAttempt is { } per ? per.ToString("0", CultureInfo.InvariantCulture) : "n/a")} ({f.CompleteAttempts} attempts give every size).");
        Line($"  Rereading share: {Share(f.RereadShare)} ({f.RereadChars} of {f.AfterChars} characters read after compression; "
            + $"{f.RereadReads} of {f.AfterReads} reads, {f.UnsizedAfterReads} unsized).");
        Line($"  Read files named in the brief: {Share(f.NamedReadShare)} ({f.NamedReadFiles} of {f.ReadFiles}).");
        Line($"  Changed files named in the brief: {Share(f.NamedChangedShare)} ({f.NamedChangedFiles} of {f.ChangedFiles}).");
    }

    private void Definitions()
    {
        Heading("Definitions");
        Line("Sample: the first implement attempt of each task of the 'reviewed' workflow, counted once however often it restarted.");
        Line("Compressed: the attempt's log holds a session compression.");
        Line("Read file: a distinct path of a successful textual read. Whole-file read: a read by part or 'whole'. Shares divide sums, not averages.");
        Line("Rereading: after the first compression, characters read of a path read before it. Revisiting a path does not prove the same passage was read.");
        Line("Changed file: a distinct path the log says changed. Named in the brief: its path from the root appears in the task's description.");
        Line($"Size bands: by the number of changed files, none, 1 to 2, 3 to 5, 6 or more. Fewer than {CompressionFigures.Enough} attempts is weak evidence.");
        Line("Builds: the build recorded when the first attempt started. Shown apart: unfinished, no recorded build, unidentifiable and mixed builds.");
        Line("These figures show association. They do not show that one thing causes another.");
    }

    private static string Band(SizeBand band) => band switch
    {
        SizeBand.None => "no files",
        SizeBand.OneOrTwo => "1 to 2 files",
        SizeBand.ThreeToFive => "3 to 5 files",
        _ => "6 or more files",
    };

    private static string Build(MeasuredAttempt a) => a.BuildState switch
    {
        BuildState.Known => $"build {Printable(a.Build!)}",
        BuildState.Missing => "no recorded build",
        BuildState.Unidentifiable => "unidentifiable build",
        _ => "mixed builds",
    };

    private static string Share(double? share) => share is { } value ? $"{(value * 100).ToString("0.#", CultureInfo.InvariantCulture)}%" : "n/a";

    private static string Date(DateTimeOffset? date, string none) => date is { } value ? $"{value.ToUniversalTime():yyyy-MM-dd HH:mm}Z" : none;

    private static string Printable(string text) => FrictionCommand.Printable(text);

    private void Tasks(string what, IEnumerable<string> items)
    {
        var list = items.ToList();
        Line($"{what}: {(list.Count == 0 ? "none" : list.Count.ToString(CultureInfo.InvariantCulture))}");
        foreach (var item in list)
        {
            Line($"  {item}");
        }
    }

    private void Line(string text = "") => output.WriteLine(Printable(text));

    private void Heading(string text)
    {
        Line();
        Line($"== {text} ==");
    }
}
