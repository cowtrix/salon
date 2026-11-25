using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

public sealed record RunOptions
{
    public string? RunId { get; init; }

    /// <summary>What the run is asked to do. Placed in every prompt.</summary>
    public string Task { get; init; } = "";

    /// <summary>Overrides the configured budget for this run.</summary>
    public long? Budget { get; init; }

    /// <summary>Stored in run.json so a later process can rebuild the same provider.</summary>
    public string ProviderName { get; init; } = "";

    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>The build of salon that starts the run. Stored in run.json.</summary>
    public string? Version { get; init; }
}

public sealed record RunInfo
{
    public required string RunId { get; init; }
    public required string WorkflowId { get; init; }
    public required string RunBranch { get; init; }
    public string ProviderName { get; init; } = "";
    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>The build of salon that started the run; null in runs from before this was recorded.</summary>
    public string? Version { get; init; }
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

public sealed record RunResult(string RunId, RunOutcome Outcome, string RunDirectory, string RunBranch)
{
    /// <summary>The run branch commit that holds the summary, when it was committed there.</summary>
    public string? SummaryCommit { get; init; }
}

internal enum DriverPoint
{
    AfterStepStarted,
    AfterProvider,
    AfterCommit,
    DuringToolCall,
}

internal sealed class DriverInterruptedException() : Exception("The driver was interrupted by a test probe.");

public sealed class Driver
{
    private readonly Git _git;
    private readonly IAgentProvider _provider;
    private readonly TimeProvider _time;
    private readonly IToolServer? _toolServer;

    public Driver(string repositoryPath, IAgentProvider provider, TimeProvider? time = null, IToolServer? toolServer = null)
    {
        _git = new Git(Git.FindRoot(repositoryPath));
        _provider = provider;
        _time = time ?? TimeProvider.System;
        _toolServer = toolServer;
    }

    /// <summary>Called with the run id and run folder once this driver holds the run and is about to carry it on.</summary>
    public Action<string, string>? Driving { get; set; }

    /// <summary>Tests return true to stop the driver dead at a point, as a crash would.</summary>
    internal Func<DriverPoint, string, int, bool>? Probe { get; set; }

    /// <summary>Tests shorten the longest a tool call may run, which the configuration gives in whole minutes.</summary>
    internal TimeSpan? ToolTimeout { get; set; }

    public static string RunsDirectory(string repositoryRoot) => Path.Combine(repositoryRoot, "docs", "salon", "runs");

    /// <summary>Repository-relative path of a run's committed record, such as summary.md.</summary>
    public static string RecordPath(string runId, string fileName) => $"docs/salon/runs/{runId}/{fileName}";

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
        if (HoldsMore(run.Directory))
        {
            throw new SalonSetupException(SetupError.RunExists, $"Run '{runId}' already exists. Use resume to continue it.");
        }

        var head = _git.Head();
        Directory.CreateDirectory(run.Directory);
        using var held = RunLock.Take(run.Directory, runId);

        // Another start of this id may have finished between the look above and the lock.
        if (HoldsMore(run.Directory))
        {
            throw new SalonSetupException(SetupError.RunExists, $"Run '{runId}' already exists. Use resume to continue it.");
        }

        var info = new RunInfo
        {
            RunId = runId,
            WorkflowId = workflow.Id,
            RunBranch = $"salon/{runId}",
            ProviderName = options.ProviderName,
            ProviderOptions = options.ProviderOptions,
            Version = options.Version,
        };

        try
        {
            _git.RemoveWorktreesUnder(run.WorktreeRoot);
            _git.CreateBranch(info.RunBranch, head);
        }
        catch
        {
            held.Dispose();
            Directory.Delete(run.Directory, recursive: true);
            throw;
        }

        try
        {
            File.WriteAllText(Path.Combine(run.Directory, "workflow.json"), SalonJson.Serialize(workflow));
            File.WriteAllText(Path.Combine(run.Directory, "run.json"), RunInfoJson.Write(info));
            run.Append(new RunStarted
            {
                RunId = runId,
                WorkflowId = workflow.Id,
                BaseCommit = head,
                RunBranch = info.RunBranch,
                Task = options.Task,
                Models = config.Models,
                Budget = options.Budget ?? config.Budget,
            });
        }
        catch
        {
            held.Dispose();
            Directory.Delete(run.Directory, recursive: true);
            _git.DeleteBranch(info.RunBranch, head);
            throw;
        }

        Driving?.Invoke(runId, run.Directory);
        return await run.LoopAsync(cancellationToken);
    }

    public async Task<RunResult> ResumeAsync(string runId, CancellationToken cancellationToken = default)
    {
        using var held = Hold(runId);
        var run = Open(runId);
        _git.RemoveWorktreesUnder(run.WorktreeRoot);
        Driving?.Invoke(runId, run.Directory);
        return await run.LoopAsync(cancellationToken);
    }

    public async Task<RunResult> DecideAsync(string runId, bool approve, string? reason = null, CancellationToken cancellationToken = default)
    {
        using var held = Hold(runId);
        var run = Open(runId);
        if (run.State.Outcome != RunOutcome.AwaitingGate)
        {
            throw new SalonSetupException(SetupError.NoOpenGate, $"Run '{runId}' has no open gate.");
        }

        // A decision is recorded only against the branch the run produced, so a refusal here can be retried.
        _git.RemoveWorktreesUnder(run.WorktreeRoot);
        run.Settle();
        run.RequireBranchAtHead();
        run.Append(new GateDecided { StepId = run.State.CurrentStep!, Approved = approve, By = _git.UserName(), Reason = reason ?? "" });
        Driving?.Invoke(runId, run.Directory);
        return await run.LoopAsync(cancellationToken);
    }

    /// <summary>The changed paths a step may not keep: outside its write scope, or protected whatever the scope says.</summary>
    internal static IReadOnlyList<string> OutsideScope(Step step, IReadOnlyList<string> protectedPaths, IEnumerable<string> changedPaths) =>
        changedPaths
            .Where(path => !Globs.MatchesAny(step.WriteScope, path) || Policy.IsProtected(protectedPaths, path))
            .ToList();

    /// <summary>Shortens a file to <paramref name="limit"/> bytes and says at its end how much went.</summary>
    internal static void CutTo(string path, int limit)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        var removed = file.Length - limit;
        if (removed <= 0)
        {
            return;
        }

        file.SetLength(limit);
        file.Seek(0, SeekOrigin.End);
        file.Write(Encoding.UTF8.GetBytes($"\n[{removed} more bytes removed]\n"));
    }

    /// <summary>Run ids are only unique within a repository, so worktree folders are keyed by repository too.</summary>
    private static string RepositoryKey(string repositoryRoot)
    {
        var normalized = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..12];
    }

    /// <summary>True when a run folder holds anything but the lock and its owner: a run, or someone's notes.</summary>
    private static bool HoldsMore(string runDirectory) =>
        Directory.Exists(runDirectory)
        && Directory.EnumerateFileSystemEntries(runDirectory).Any(e => Path.GetFileName(e) is not (RunLock.LockFile or RunLock.OwnerFile));

    private RunLock Hold(string runId)
    {
        var directory = Path.Combine(RunsDirectory(_git.Root), runId);
        if (!Validator.IsValidRunId(runId) || !File.Exists(Path.Combine(directory, "workflow.json")))
        {
            throw new SalonSetupException(SetupError.RunNotFound, $"Run '{runId}' was not found.");
        }

        return RunLock.Take(directory, runId);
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

        /// <summary>Safe to call from any thread: tool calls arrive on their own while the driver records the agent's output.</summary>
        public RunEvent Append(RunEvent e)
        {
            lock (_store)
            {
                var stamped = e with { Seq = State.LastSeq + 1, At = driver._time.GetUtcNow() };
                _store.Append(stamped);
                State = State.Apply(stamped);
                return stamped;
            }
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
                        Settle();
                        RemoveIfEmpty(WorktreeRoot);
                        RemoveIfEmpty(Path.GetDirectoryName(WorktreeRoot)!);
                        return new RunResult(runId, State.Outcome, Directory, State.RunBranch!)
                        {
                            SummaryCommit = _store.ReadAll().OfType<SummaryRecorded>().LastOrDefault()?.Commit,
                        };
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
            var scratch = $"{worktree.Path}-scratch";
            var crashed = false;
            try
            {
                if (step.Kind == StepKind.Check)
                {
                    RunChecks(step, action.Attempt, worktree.Path);
                }
                else
                {
                    System.IO.Directory.CreateDirectory(scratch);
                    await RunOnProviderAsync(action, model!, head, worktree, scratch, cancellationToken);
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
                    if (System.IO.Directory.Exists(scratch))
                    {
                        Engine.Git.DeleteDirectory(scratch);
                    }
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

        private async Task RunOnProviderAsync(RunStep action, string model, string head, Worktree worktree, string scratch, CancellationToken cancellationToken)
        {
            var step = action.Step;
            string? diffPath = null;
            if (step.Kind == StepKind.Verify)
            {
                diffPath = Path.Combine(scratch, PromptBuilder.DiffFileName);
                Git.WriteDiff(State.BaseCommit!, head, diffPath);
                CutTo(diffPath, PromptBuilder.DiffLimit);
            }

            // Read as committed on the run branch, so the agent is told what the branch says, not the main checkout.
            var context = config.ContextFiles
                .Select(path => (path, text: Git.ReadFileAt(head, path.Replace('\\', '/'))))
                .Where(file => file.text is not null)
                .Select(file => new ContextFile(file.path, file.text!))
                .ToList();

            var toolTimeout = driver.ToolTimeout ?? TimeSpan.FromMinutes(config.ToolTimeoutMinutes);
            await using var tools = new StepTools(
                config, step, action.Attempt, worktree,
                toolTimeout,
                paths => OutsideScope(step, _protectedPaths, paths),
                Append,
                () => Check(DriverPoint.DuringToolCall, action));
            var capabilities = driver._provider.Capabilities;
            ToolEndpoint? endpoint = null;
            var result = "the provider ended without a result";
            var succeeded = false;
            try
            {
                endpoint = tools.Names.Count > 0 && capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer)
                    ? driver._toolServer?.Register(tools)
                    : null;
                IReadOnlyList<string> offered = endpoint is not null || capabilities.HasFlag(ProviderCapabilities.CallsTools) ? tools.Names : [];
                var request = new StepRequest
                {
                    RunId = runId,
                    Tools = offered.Count > 0 ? tools : null,
                    ToolEndpoint = endpoint,
                    ToolTimeout = toolTimeout,
                    StepId = step.Id,
                    Attempt = action.Attempt,
                    Role = step.Role,
                    Prompt = PromptBuilder.Build(step, action.Attempt, State, context, diffPath, offered, ToolCommands.CanSelect(config)),
                    Model = model,
                    Kind = step.Kind == StepKind.Verify ? AgentStepKind.Verify : AgentStepKind.Author,
                    WorkingDirectory = worktree.Path,
                    ScratchDirectory = scratch,
                    CompressAt = config.CompressAt,
                    Timeout = TimeSpan.FromMinutes(config.StepTimeoutMinutes),
                    WriteScope = step.WriteScope,
                    Inputs = step.Inputs.Where(State.Results.ContainsKey).ToDictionary(id => id, id => State.Results[id]),
                };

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
                            Append(new UsageReported { StepId = step.Id, Attempt = action.Attempt, InputTokens = usage.InputTokens, OutputTokens = usage.OutputTokens, CachedInputTokens = usage.CachedInputTokens });
                            break;
                        case AgentSessionCompressed compressed:
                            Append(new SessionCompressed
                            {
                                StepId = step.Id,
                                Attempt = action.Attempt,
                                Trigger = compressed.Trigger == CompressionTrigger.Auto ? "auto" : "requested",
                                TokensBefore = compressed.TokensBefore,
                            });
                            break;
                        case AgentFinished finished:
                            result = finished.Result;
                            succeeded = finished.Succeeded;
                            break;
                    }
                }
            }
            catch (Exception e) when (e is not (OperationCanceledException or DriverInterruptedException))
            {
                result = $"the provider failed: {e.Message}";
                succeeded = false;
            }
            finally
            {
                // Before anything looks at the worktree, so no build is still writing into it.
                if (endpoint is not null)
                {
                    driver._toolServer!.Unregister(endpoint);
                }

                await tools.DisposeAsync();
            }

            Check(DriverPoint.AfterProvider, action);

            var changedPaths = Engine.Git.ChangedPaths(worktree);
            var left = tools.StillLeftBehind()
                .Select(call => (call.Call, call.Tool, Paths: call.Paths.Keys.Intersect(changedPaths, StringComparer.Ordinal).ToList()))
                .Where(call => call.Paths.Count > 0)
                .ToList();
            if (left.Count > 0)
            {
                var paths = left.SelectMany(call => call.Paths).Distinct(StringComparer.Ordinal).ToList();
                Append(new ScopeViolation { StepId = step.Id, Attempt = action.Attempt, Paths = paths });
                Append(new StepFinished
                {
                    StepId = step.Id,
                    Attempt = action.Attempt,
                    Succeeded = false,
                    Result = "files left behind by tool calls: " + string.Join("; ", left.Select(call => $"{call.Tool} (call {call.Call}) left {string.Join(", ", call.Paths)}"))
                        + ". Nothing a tool call writes may be kept; the project's .gitignore should cover build and test output.",
                });
                return;
            }

            var outside = OutsideScope(step, _protectedPaths, changedPaths);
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

        public void RequireBranchAtHead()
        {
            var head = Git.ResolveBranch(State.RunBranch!);
            if (head != State.Head)
            {
                throw new GitException($"Branch '{State.RunBranch}' was moved outside salon. It is at {head}; the run expects {State.Head}.");
            }
        }

        /// <summary>Writes the summary when the run reaches its final gate or ends before it, and the outcome once a human has ended it.</summary>
        public void Settle()
        {
            var atFinalGate = State.Outcome == RunOutcome.AwaitingGate && State.CurrentStep == workflow.Steps[^1].Id;
            if (!State.SummaryRecorded && (State.Finished || atFinalGate))
            {
                var text = SummaryWriter.Write(_store.ReadAll());
                string? commit = null;
                if (State.Outcome is RunOutcome.AwaitingGate or RunOutcome.Approved)
                {
                    commit = CommitRecord("summary.md", text);
                }
                else if (State.Outcome != RunOutcome.Rejected)
                {
                    File.WriteAllText(Path.Combine(Directory, "summary.md"), text);
                }

                Append(new SummaryRecorded { Commit = commit });
            }

            var events = _store.ReadAll();
            if (State.Finished && !State.OutcomeRecorded && State.Outcome is RunOutcome.Approved or RunOutcome.Rejected)
            {
                var text = OutcomeWriter.Write(events);
                string? commit = null;
                if (State.Outcome == RunOutcome.Approved)
                {
                    commit = CommitRecord("outcome.md", text);
                }
                else
                {
                    // A rejected branch is not merged, so its records are left here for the human to commit.
                    File.WriteAllText(Path.Combine(Directory, "summary.md"), SummaryWriter.Write(events));
                    File.WriteAllText(Path.Combine(Directory, "outcome.md"), text);
                }

                Append(new OutcomeRecorded { Commit = commit });
            }
        }

        private string CommitRecord(string fileName, string text)
        {
            var relative = RecordPath(runId, fileName);
            var branch = State.RunBranch!;
            var head = Git.ResolveBranch(branch);

            // Cut off between this commit and its event: the record is already on the branch.
            if (head != State.Head && Git.IsSalonChildOf(head, State.Head!) && Git.FileExistsAt(head, relative))
            {
                return head;
            }

            RequireBranchAtHead();

            var worktree = Git.AddWorktree(Path.Combine(WorktreeRoot, $"record-{Guid.NewGuid():N}"[..15]), head);
            try
            {
                var full = Path.Combine(worktree.Path, relative);
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, text);
                var commit = Engine.Git.CommitFile(worktree, relative, $"{Engine.Git.CommitPrefix}{Path.GetFileNameWithoutExtension(fileName)} of run {runId}");
                Git.AdvanceBranch(branch, commit, head);
                return commit;
            }
            finally
            {
                Git.RemoveWorktree(worktree.Path);
            }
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
