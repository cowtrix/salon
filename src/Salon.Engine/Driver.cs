using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

public sealed record RunOptions
{
    public string? RunId { get; init; }

    /// <summary>Overrides the configured budget for this run.</summary>
    public long? Budget { get; init; }

    /// <summary>Stored in run.json so a later process can rebuild the same provider.</summary>
    public string ProviderName { get; init; } = "";

    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();
}

public sealed record RunInfo
{
    public required string RunId { get; init; }
    public required string WorkflowId { get; init; }
    public required string RunBranch { get; init; }
    public string ProviderName { get; init; } = "";
    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();
}

internal static class RunInfoJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static string Write(RunInfo info) => JsonSerializer.Serialize(info, Options);

    public static RunInfo Read(string json) => JsonSerializer.Deserialize<RunInfo>(json, Options)!;
}

public sealed record RunResult(string RunId, RunOutcome Outcome, string RunDirectory, string RunBranch);

internal enum DriverPoint
{
    AfterStepStarted,
    AfterProvider,
    AfterCommit,
}

internal sealed class DriverInterruptedException() : Exception("The driver was interrupted by a test probe.");

public sealed class Driver
{
    private readonly Git _git;
    private readonly IAgentProvider _provider;
    private readonly TimeProvider _time;

    public Driver(string repositoryPath, IAgentProvider provider, TimeProvider? time = null)
    {
        _git = new Git(Git.FindRoot(repositoryPath));
        _provider = provider;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Tests return true to stop the driver dead at a point, as a crash would.</summary>
    internal Func<DriverPoint, string, int, bool>? Probe { get; set; }

    public static string RunsDirectory(string repositoryRoot) => Path.Combine(repositoryRoot, "docs", "salon", "runs");

    public static RunInfo ReadRunInfo(string repositoryPath, string runId)
    {
        var path = Path.Combine(RunsDirectory(Git.FindRoot(repositoryPath)), runId, "run.json");
        if (!File.Exists(path))
        {
            throw new SalonSetupException(SetupError.RunNotFound, $"Run '{runId}' was not found.");
        }

        return RunInfoJson.Read(File.ReadAllText(path));
    }

    public async Task<RunResult> StartAsync(Workflow workflow, RunOptions options, CancellationToken cancellationToken = default)
    {
        var config = ConfigLoader.Load(_git.Root);
        ConfigLoader.Require(workflow, config);

        var runId = options.RunId ?? NewRunId(workflow.Id);
        if (!Validator.IsValidRunId(runId))
        {
            throw new SalonSetupException(SetupError.InvalidRunId, $"'{runId}' is not a usable run id.");
        }

        var run = new Run(this, runId, workflow, config);
        if (Directory.Exists(run.Directory))
        {
            throw new SalonSetupException(SetupError.RunExists, $"Run '{runId}' already exists. Use resume to continue it.");
        }

        var head = _git.Head();
        var info = new RunInfo
        {
            RunId = runId,
            WorkflowId = workflow.Id,
            RunBranch = $"salon/{runId}",
            ProviderName = options.ProviderName,
            ProviderOptions = options.ProviderOptions,
        };

        _git.RemoveWorktreesUnder(run.WorktreeRoot);
        _git.CreateBranch(info.RunBranch, head);
        try
        {
            Directory.CreateDirectory(run.Directory);
            File.WriteAllText(Path.Combine(run.Directory, "workflow.json"), SalonJson.Serialize(workflow));
            File.WriteAllText(Path.Combine(run.Directory, "run.json"), RunInfoJson.Write(info));
            run.Append(new RunStarted
            {
                RunId = runId,
                WorkflowId = workflow.Id,
                BaseCommit = head,
                RunBranch = info.RunBranch,
                Models = config.Models,
                Budget = options.Budget ?? config.Budget,
            });
        }
        catch
        {
            if (Directory.Exists(run.Directory))
            {
                Directory.Delete(run.Directory, recursive: true);
            }

            _git.DeleteBranch(info.RunBranch, head);
            throw;
        }

        return await run.LoopAsync(cancellationToken);
    }

    public async Task<RunResult> ResumeAsync(string runId, CancellationToken cancellationToken = default)
    {
        var run = Open(runId);
        _git.RemoveWorktreesUnder(run.WorktreeRoot);
        return await run.LoopAsync(cancellationToken);
    }

    public async Task<RunResult> DecideAsync(string runId, bool approve, CancellationToken cancellationToken = default)
    {
        var run = Open(runId);
        if (run.State.Outcome != RunOutcome.AwaitingGate)
        {
            throw new SalonSetupException(SetupError.NoOpenGate, $"Run '{runId}' has no open gate.");
        }

        run.Append(new GateDecided { StepId = run.State.CurrentStep!, Approved = approve });
        return await run.LoopAsync(cancellationToken);
    }

    /// <summary>The changed paths a step may not keep: outside its write scope, or protected whatever the scope says.</summary>
    internal static IReadOnlyList<string> OutsideScope(Step step, IReadOnlyList<string> protectedPaths, IEnumerable<string> changedPaths) =>
        changedPaths
            .Where(path => !Globs.MatchesAny(step.WriteScope, path) || Policy.IsProtected(protectedPaths, path))
            .ToList();

    /// <summary>Run ids are only unique within a repository, so worktree folders are keyed by repository too.</summary>
    private static string RepositoryKey(string repositoryRoot)
    {
        var normalized = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..12];
    }

    private Run Open(string runId)
    {
        var directory = Path.Combine(RunsDirectory(_git.Root), runId);
        var workflowPath = Path.Combine(directory, "workflow.json");
        if (!Validator.IsValidRunId(runId) || !File.Exists(workflowPath))
        {
            throw new SalonSetupException(SetupError.RunNotFound, $"Run '{runId}' was not found.");
        }

        var workflow = SalonJson.ParseWorkflow(File.ReadAllText(workflowPath));
        var state = RunState.Fold(new EventStore(Path.Combine(directory, "events.jsonl")).ReadAll());
        if (state.RunBranch is null)
        {
            throw new SalonSetupException(SetupError.RunNotFound, $"Run '{runId}' has no readable start event and cannot be continued.");
        }

        if (_git.CheckedOutBranch() == state.RunBranch)
        {
            throw new SalonSetupException(SetupError.RunBranchCheckedOut,
                $"Branch '{state.RunBranch}' is checked out here. Switch to another branch before continuing the run.");
        }

        // The models a run started with are the ones it finishes with, whatever salon.json says now.
        var config = ConfigLoader.Load(_git.Root) with { Models = state.Models };
        ConfigLoader.Require(workflow, config);

        var run = new Run(this, runId, workflow, config);
        run.Replay();
        return run;
    }

    private string NewRunId(string workflowId)
    {
        var stem = $"{_time.GetLocalNow():yyyyMMdd-HHmm}-{workflowId}";
        var id = stem;
        for (var n = 2; Directory.Exists(Path.Combine(RunsDirectory(_git.Root), id)) || _git.BranchExists($"salon/{id}"); n++)
        {
            id = $"{stem}-{n}";
        }

        return id;
    }

    private sealed class Run(Driver driver, string runId, Workflow workflow, SalonConfig config)
    {
        private readonly EventStore _store = new(Path.Combine(RunsDirectory(driver._git.Root), runId, "events.jsonl"));
        private readonly IReadOnlyList<string> _protectedPaths = Policy.ProtectedPaths(config);

        public string Directory { get; } = Path.Combine(RunsDirectory(driver._git.Root), runId);

        public string WorktreeRoot { get; } = Path.Combine(Path.GetTempPath(), "salon", "worktrees", RepositoryKey(driver._git.Root), runId);

        public RunState State { get; private set; } = RunState.Initial;

        private Git Git => driver._git;

        public void Replay() => State = RunState.Fold(_store.ReadAll());

        public void Append(RunEvent e)
        {
            var stamped = e with { Seq = State.LastSeq + 1, At = driver._time.GetUtcNow() };
            _store.Append(stamped);
            State = State.Apply(stamped);
        }

        public async Task<RunResult> LoopAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                switch (Planner.Next(State, workflow))
                {
                    case RunStep step:
                        await RunStepAsync(step, cancellationToken);
                        break;
                    case OpenGate gate:
                        Append(new GateOpened { StepId = gate.Step.Id });
                        break;
                    case LoopBack back:
                        Append(new LoopIteration { From = back.Loop.From, BackTo = back.Loop.BackTo, Count = back.Count });
                        break;
                    case Escalate escalate:
                        Append(new Escalated { StepId = escalate.StepId, Reason = escalate.Reason });
                        break;
                    case StopForBudget stop:
                        Append(new BudgetExceeded { Used = stop.Used, Budget = stop.Budget });
                        break;
                    case Finish finish:
                        Append(new RunFinished { Outcome = finish.Outcome });
                        break;
                    default:
                        File.WriteAllText(Path.Combine(Directory, "summary.md"), SummaryWriter.Write(_store.ReadAll()));
                        RemoveIfEmpty(WorktreeRoot);
                        RemoveIfEmpty(Path.GetDirectoryName(WorktreeRoot)!);
                        return new RunResult(runId, State.Outcome, Directory, State.RunBranch!);
                }
            }
        }

        private async Task RunStepAsync(RunStep action, CancellationToken cancellationToken)
        {
            var step = action.Step;
            var head = State.Head!;
            if (action.RewindTo is not null)
            {
                head = action.RewindTo;
                Git.RewindBranch(State.RunBranch!, head);
            }

            var model = step.RunsOnProvider ? State.Models[step.Model] : null;
            Append(new StepStarted { StepId = step.Id, Attempt = action.Attempt, BaseCommit = head, Model = model });
            Check(DriverPoint.AfterStepStarted, action);

            var worktree = Git.AddWorktree(Path.Combine(WorktreeRoot, $"{step.Id}-{action.Attempt}-{Guid.NewGuid():N}"[..^24]), head);
            var crashed = false;
            try
            {
                if (step.Kind == StepKind.Check)
                {
                    RunChecks(step, action.Attempt, worktree.Path);
                }
                else
                {
                    await RunOnProviderAsync(action, model!, head, worktree, cancellationToken);
                }
            }
            catch (DriverInterruptedException)
            {
                crashed = true;
                throw;
            }
            finally
            {
                if (!crashed)
                {
                    Git.RemoveWorktree(worktree.Path);
                }
            }
        }

        private void RunChecks(Step step, int attempt, string worktree)
        {
            var failed = new List<string>();
            foreach (var name in step.Checks)
            {
                var result = Processes.RunShell(config.Checks[name], worktree);
                Append(new CheckResult { StepId = step.Id, Attempt = attempt, Name = name, ExitCode = result.ExitCode, Output = result.Output });
                if (result.ExitCode != 0)
                {
                    failed.Add(name);
                    break;
                }
            }

            Append(new StepFinished
            {
                StepId = step.Id,
                Attempt = attempt,
                Succeeded = failed.Count == 0,
                Result = failed.Count == 0 ? "checks passed" : $"check failed: {failed[0]}",
            });
        }

        private async Task RunOnProviderAsync(RunStep action, string model, string head, Worktree worktree, CancellationToken cancellationToken)
        {
            var step = action.Step;
            var request = new StepRequest
            {
                RunId = runId,
                StepId = step.Id,
                Attempt = action.Attempt,
                Role = step.Role,
                Prompt = step.Role,
                Model = model,
                WorkingDirectory = worktree.Path,
                WriteScope = step.WriteScope,
                Inputs = step.Inputs.Where(State.Results.ContainsKey).ToDictionary(id => id, id => State.Results[id]),
            };

            var result = "the provider ended without a result";
            var succeeded = false;
            try
            {
                await foreach (var e in driver._provider.RunStepAsync(request, cancellationToken))
                {
                    switch (e)
                    {
                        case AgentText text:
                            Append(new AgentOutput { StepId = step.Id, Attempt = action.Attempt, Kind = "text", Text = text.Text });
                            break;
                        case AgentToolCall call:
                            Append(new AgentOutput { StepId = step.Id, Attempt = action.Attempt, Kind = "toolCall", Text = $"{call.Name} {call.Input}" });
                            break;
                        case AgentFileChanged file:
                            Append(new FileChanged { StepId = step.Id, Attempt = action.Attempt, Path = Globs.Normalize(file.Path) });
                            break;
                        case AgentUsage usage:
                            Append(new UsageReported { StepId = step.Id, Attempt = action.Attempt, InputTokens = usage.InputTokens, OutputTokens = usage.OutputTokens });
                            break;
                        case AgentFinished finished:
                            result = finished.Result;
                            succeeded = finished.Succeeded;
                            break;
                    }
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                result = $"the provider failed: {e.Message}";
                succeeded = false;
            }

            Check(DriverPoint.AfterProvider, action);

            var outside = OutsideScope(step, _protectedPaths, Engine.Git.ChangedPaths(worktree));
            if (outside.Count > 0)
            {
                Append(new ScopeViolation { StepId = step.Id, Attempt = action.Attempt, Paths = outside });
                Append(new StepFinished
                {
                    StepId = step.Id,
                    Attempt = action.Attempt,
                    Succeeded = false,
                    Result = $"scope violation: {string.Join(", ", outside)}",
                });
                return;
            }

            string? commit = null;
            if (succeeded)
            {
                commit = Engine.Git.CommitAll(worktree, $"{Engine.Git.CommitPrefix}{step.Id} (attempt {action.Attempt})\n\nRun {runId}");
                if (commit is not null)
                {
                    Git.AdvanceBranch(State.RunBranch!, commit, head);
                    Check(DriverPoint.AfterCommit, action);
                }
            }

            Append(new StepFinished { StepId = step.Id, Attempt = action.Attempt, Succeeded = succeeded, Commit = commit, Result = result });
        }

        private static void RemoveIfEmpty(string directory)
        {
            if (System.IO.Directory.Exists(directory) && !System.IO.Directory.EnumerateFileSystemEntries(directory).Any())
            {
                System.IO.Directory.Delete(directory);
            }
        }

        private void Check(DriverPoint point, RunStep action)
        {
            if (driver.Probe?.Invoke(point, action.Step.Id, action.Attempt) == true)
            {
                throw new DriverInterruptedException();
            }
        }
    }
}
