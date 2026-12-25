using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Eval;

/// <summary>What a run of fixture tasks is made with.</summary>
public sealed record TaskSettings
{
    public required IAgentProvider Provider { get; init; }

    /// <summary>The concrete name of the model of each role level the tasks' workflows use.</summary>
    public required IReadOnlyDictionary<string, string> Models { get; init; }

    /// <summary>The effort of each level in <see cref="Models"/> that has one. A level not here runs at the provider's default.</summary>
    public IReadOnlyDictionary<string, string> Efforts { get; init; } = new Dictionary<string, string>();

    /// <summary>The configuration whose weights tokens are counted with.</summary>
    public required SalonConfig Weights { get; init; }

    public required string CasesFolder { get; init; }

    /// <summary>The commit of salon that is run.</summary>
    public required string Commit { get; init; }

    public required bool Changed { get; init; }

    public ToolServing? Serving { get; init; }

    public string BuildVersion { get; init; } = "";

    /// <summary>What makes a fixture a repository that the run's source control can open.</summary>
    public required IFixtureRepositories Fixtures { get; init; }

    /// <summary>How long one task may take.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromHours(1);

    public required Func<DateTimeOffset> Now { get; init; }

    /// <summary>The models as a result records them, every level, so that only runs on the same ones are compared.</summary>
    public string Model => string.Join(", ", Models.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => $"{m.Key}={m.Value}"));

    /// <summary>The efforts as a result records them, <c>level=effort</c> in name order; null where no level has one.</summary>
    public string? Effort => Efforts.Count == 0
        ? null
        : string.Join(", ", Efforts.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => $"{e.Key}={e.Value}"));
}

/// <summary>One repeat of one task that a run still has to make.</summary>
public sealed record PlannedTask(TaskCase Case, int Repeat, EvalSource Source);

public sealed class TaskEvals(ISourceControl sourceControl, DriverFactory drivers, TaskArchiveFactory archives)
{
    /// <summary>The name the fixture holds its <c>salon.json</c> under.</summary>
    public const string HeldConfig = "salon-config.json";

    /// <summary>The name the fixture holds its <c>.gitignore</c> under.</summary>
    public const string HeldIgnore = "gitignore.txt";

    public const string AnswerFolder = "known-answer";

    /// <summary>A task is stopped at this many times its case's limit, so that over budget is told and nothing runs on without bound.</summary>
    public const int BoundOverLimit = 3;

    private const string TaskId = "eval";

    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromMinutes(5);

    public static Workflow WorkflowOf(string casesFolder, TaskCase task) => Templates.Names.Contains(task.Workflow)
        ? Templates.Load(task.Workflow)
        : SalonJson.ParseWorkflow(File.ReadAllText(Beside(casesFolder, task, task.Workflow, folder: false)));

    /// <summary>The role levels the tasks' workflows give their agents.</summary>
    public static IReadOnlyList<string> Levels(string casesFolder, IEnumerable<TaskCase> tasks) =>
        [.. tasks.SelectMany(t => WorkflowOf(casesFolder, t).Steps.Where(s => s.RunsOnProvider).Select(s => s.Model)).Distinct().Order(StringComparer.Ordinal)];

    /// <summary>
    /// The repeats of the tasks that the saved results do not hold. A case that cannot be run throws
    /// <see cref="ProbeCaseException"/> here, before anything is spent.
    /// </summary>
    public static IReadOnlyList<PlannedTask> Plan(TaskSettings settings, IEnumerable<TaskCase> tasks, int repeats, IReadOnlyList<EvalResult> saved)
    {
        var planned = new List<PlannedTask>();
        foreach (var task in tasks)
        {
            var workflow = WorkflowOf(settings.CasesFolder, task);
            var held = Path.Combine(Beside(settings.CasesFolder, task, task.Repository, folder: true), HeldConfig);
            Beside(settings.CasesFolder, task, task.Answer, folder: true);
            if (task.Run.Count == 0 || !File.Exists(held))
            {
                throw Bad(task, task.Run.Count == 0 ? "run is empty." : $"Its repository has no {HeldConfig}.");
            }

            try
            {
                ConfigLoader.RequireAtStart(workflow, Configured(settings, File.ReadAllText(held)).Config);
            }
            catch (SalonSetupException e)
            {
                throw Bad(task, e.Message);
            }

            var source = new EvalSource
            {
                Commit = settings.Commit,
                Changed = settings.Changed,
                TextMark = Marks.Of(string.Concat(workflow.Steps.Where(s => s.RunsOnProvider).Select(s => $"{s.Id} {TextMarks.OfRole(s.Role)}\n")) + TextMarks.OfBuiltInTemplates),
                CaseMark = task.Mark,
                Model = settings.Model,
                Provider = settings.Provider.Name,
                Effort = settings.Effort,
            };
            planned.AddRange(Results.Missing(saved, task.Name, source, repeats).Select(repeat => new PlannedTask(task, repeat, source)));
        }

        return planned;
    }

    public static Estimate EstimateOf(IReadOnlyList<PlannedTask> planned, Baseline? baseline) =>
        Probes.EstimateOf([.. planned.Select(p => ((EvalCase)p.Case, p.Source))], baseline);

    /// <summary><see cref="Probes.RunAsync"/>, for tasks.</summary>
    public Task<ProbeRunEnd> RunAsync(TaskSettings settings, IReadOnlyList<PlannedTask> planned, long budget, Action<EvalResult> ended, CancellationToken cancellationToken = default) =>
        Probes.UnderCapAsync(planned, budget, task => OneAsync(settings, task, cancellationToken), ended);

    private async Task<(EvalResult Result, bool AtLimit)> OneAsync(TaskSettings settings, PlannedTask planned, CancellationToken cancellationToken)
    {
        var task = planned.Case;
        var root = Directory.CreateTempSubdirectory("salon-eval-task-").FullName;
        var repository = Path.Combine(root, "repository");
        string? worktrees = null;
        try
        {
            var workflow = WorkflowOf(settings.CasesFolder, task);
            LayOut(settings, task, repository);

            string? broke = null;
            string? branch = null;
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(settings.Timeout);
            try
            {
                var serving = settings.Provider.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer) && settings.Serving is { } served
                    ? new Served(served)
                    : null;
                // No search key: an eval reaches no search service.
                var driver = drivers.For(repository, settings.Provider, resources: null, Path.Combine(root, "data"), searchKey: null, serving);
                driver.BuildVersion = settings.BuildVersion;
                var ran = await driver.StartAsync(workflow, new TaskOptions
                {
                    TaskId = TaskId,
                    Description = task.Description,
                    ProviderName = settings.Provider.Name,
                    Budget = task.Tokens * BoundOverLimit,
                }, deadline.Token);
                branch = ran.TaskBranch;
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                broke = deadline.IsCancellationRequested ? "the task ran past its time" : $"the task broke: {e.Message}";
            }

            var archive = archives.For(repository);
            worktrees = archive.Worktree(TaskId);
            var log = Path.Combine(Driver.TasksDirectory(repository), TaskId, "events.jsonl");
            IReadOnlyList<TaskEvent> events = File.Exists(log) ? archive.Events(TaskId).ReadAll() : [];
            var unanswered = TaskScore.Unanswered(events) ?? broke;

            bool? known = null;
            var answered = "";
            if (unanswered is null)
            {
                try
                {
                    (known, answered) = await AnswerAsync(settings, task, repository, Path.Combine(root, "answer"), branch!, cancellationToken);
                }
                catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                {
                    unanswered = $"the known-answer check could not be run: {e.Message}";
                }
            }

            var columns = TaskScore.Columns(workflow, events, known);
            var state = TaskState.Fold(events);
            var tokens = state.WeightedTokens(settings.Weights);
            bool? right = unanswered is null ? TaskScore.Right(task, events, columns) : null;
            var detail = unanswered
                ?? $"the task stopped as {(state.Outcome == TaskOutcome.Rejected ? "Declined" : state.Outcome.ToString())}{(events.OfType<Escalated>().LastOrDefault() is { } stopped ? $": {stopped.Reason}" : "")}"
                    + (known == false && !task.CannotDo ? $"; the check said: {answered}" : "");
            var result = new EvalResult
            {
                Case = task.Name,
                Repeat = planned.Repeat,
                Outcome = Outcomes.Of(right, tokens, task.Tokens),
                Tokens = tokens,
                Limit = task.Tokens,
                Source = planned.Source,
                At = settings.Now(),
                Detail = detail.Length <= 500 ? detail : detail[..500] + "…",
                Columns = columns,
            };
            return (result, events.OfType<ProviderLimitReached>().Any());
        }
        finally
        {
            Remove(root);
            if (worktrees is not null)
            {
                Remove(worktrees);
            }
        }
    }

    /// <summary>Makes the fixture a repository of its own, with its configuration in place and the run's models in it.</summary>
    private static void LayOut(TaskSettings settings, TaskCase task, string repository)
    {
        Copy(Beside(settings.CasesFolder, task, task.Repository, folder: true), repository);
        var held = Path.Combine(repository, HeldConfig);
        var config = Path.Combine(repository, SalonConfig.RelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(config)!);
        File.WriteAllText(config, Configured(settings, File.ReadAllText(held)).Text);
        File.Delete(held);
        var ignore = Path.Combine(repository, HeldIgnore);
        if (File.Exists(ignore))
        {
            File.Move(ignore, Path.Combine(repository, ".gitignore"));
        }

        settings.Fixtures.Make(repository);
    }

    internal static (string Text, SalonConfig Config) Configured(TaskSettings settings, string held)
    {
        var json = JsonNode.Parse(held, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
        var models = new JsonObject();
        foreach (var (level, model) in settings.Models)
        {
            models[level] = new JsonObject
            {
                ["id"] = model,
                ["weight"] = settings.Weights.WeightOf(model),
            };
            if (settings.Efforts.GetValueOrDefault(level) is { } effort)
            {
                models[level]!["effort"] = effort;
            }
        }

        json.Remove("providers");
        json.Remove("roleModels");
        json["models"] = models;
        json["provider"] = settings.Provider.Name;
        var text = json.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        return (text, SalonJson.ParseConfig(text, ConfigLoader.Registered));
    }

    private async Task<(bool Passed, string Said)> AnswerAsync(TaskSettings settings, TaskCase task, string repository, string checkout, string branch, CancellationToken cancellationToken)
    {
        // Nothing is committed through this, so the author names no commit.
        var opened = sourceControl.Open(repository, new Signature("salon eval", "eval@salon.invalid"));
        opened.AddWorkingCopy(checkout, opened.ResolveBranch(branch));
        var target = Path.Combine(checkout, AnswerFolder);
        Remove(target);
        Copy(Beside(settings.CasesFolder, task, task.Answer, folder: true), target);

        var (exit, output) = await RunCommandAsync(checkout, task.Run, AnswerTimeout, cancellationToken);
        return (exit == 0, output);
    }

    internal static async Task<(int ExitCode, string Output)> RunCommandAsync(string folder, IReadOnlyList<string> command, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo(command[0])
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in command.Skip(1))
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"{command[0]} could not be started.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var error = process.StandardError.ReadToEndAsync(deadline.Token);
            await process.WaitForExitAsync(deadline.Token);
            return (process.ExitCode, ((await output) + (await error)).Trim());
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    private static string Beside(string casesFolder, TaskCase task, string relative, bool folder)
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.Combine(casesFolder, task.Name))!, relative));
        var used = task.Uses.Select(use => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.Combine(casesFolder, task.Name))!, use)));
        // What a case does not use would change without changing its mark.
        if (!used.Any(u => path == u || path.StartsWith(u + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            throw Bad(task, $"'{relative}' is not among what it uses.");
        }

        return (folder ? Directory.Exists(path) : File.Exists(path)) ? path : throw Bad(task, $"'{relative}' does not exist.");
    }

    private static ProbeCaseException Bad(TaskCase task, string why) => new($"The case '{task.Name}' cannot be run. {why}");

    /// <summary>Copies a folder, leaving out what a build wrote.</summary>
    internal static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.EnumerateDirectories(from))
        {
            if (Path.GetFileName(folder) is not ("bin" or "obj"))
            {
                Copy(folder, Path.Combine(to, Path.GetFileName(folder)));
            }
        }
    }

    private static void Remove(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        try
        {
            // git keeps its objects read-only.
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed class Served(ToolServing serving) : IToolServer
    {
        public ToolEndpoint Register(IStepTools tools) => serving.Register(tools);

        public void Unregister(ToolEndpoint endpoint) => serving.Unregister(endpoint);
    }
}
