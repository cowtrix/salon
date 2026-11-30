using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A step of a plan that is ready, and the task to start for it.</summary>
/// <param name="Step">The step's address, as <c>SAL-PL-1b</c>.</param>
public sealed record StepToStart(Address Plan, string Step, string Workflow, string Description);

/// <summary>
/// Says which steps of a repository's approved plans are to be started now. It keeps nothing but what it can read
/// again: the plans' logs and branches say what is done, so another server finds the same steps waiting.
/// </summary>
public sealed class PlanScheduler(string folder, ISourceControl? sourceControl = null, TimeProvider? time = null)
{
    /// <summary>The workflow a step's task runs, which has a review of its own.</summary>
    public const string Workflow = "reviewed";

    /// <summary>How long a step whose start failed is left before it is tried again.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    private readonly Dictionary<Address, (long Seq, string Tip, IReadOnlyList<StepToStart> Ready)> _read = [];
    private readonly Dictionary<string, DateTimeOffset> _failed = [];
    private IRepository? _repository;
    private RunningTasks? _running;

    /// <summary>
    /// The steps to start, those of the plan approved first before the rest and no more than the limit on running
    /// tasks leaves room for. Empty when the repository or its settings cannot be read.
    /// </summary>
    public IReadOnlyList<StepToStart> Next(DateTimeOffset now)
    {
        try
        {
            var ready = Ready().Where(step => !_failed.TryGetValue(step.Step, out var at) || now - at >= Patience).ToList();
            if (ready.Count == 0)
            {
                return ready;
            }

            var root = _repository!.MainRootFolder;
            var others = (_running ??= new RunningTasks(root, sourceControl)).Others("");
            return [.. ready.Take(Math.Max(0, ConfigLoader.Load(root).RunningOrDefault - others.Running - others.Waiting.Count))];
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>A step's start failed: it is left for a while, so that a start that cannot succeed is not made over and over.</summary>
    public void Failed(StepToStart step, DateTimeOffset now) => _failed[step.Step] = now;

    private List<StepToStart> Ready()
    {
        var runs = Path.Combine(folder, PlanRuns.Folder.Replace('/', Path.DirectorySeparatorChar));
        if (_repository is null && !Directory.Exists(runs))
        {
            return [];
        }

        _repository ??= SourceRepositories.Open(sourceControl ?? SourceRepositories.Default(), folder);
        var root = _repository.MainRootFolder;

        // A task of a plan is started only in the main checkout, where the plans' logs are.
        if (!string.Equals(Path.GetFullPath(_repository.RootFolder), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase) || !Directory.Exists(runs))
        {
            return [];
        }

        var plans = new List<(DateTimeOffset Approved, Address Plan, IReadOnlyList<StepToStart> Ready)>();
        foreach (var name in Directory.GetDirectories(runs).Select(Path.GetFileName))
        {
            if (Addresses.Parse(name!) is not { Kind: Addresses.Plan } plan)
            {
                continue;
            }

            PlanState state;
            string tip;
            try
            {
                var log = new PlanLog(root, plan);
                if (log.State() is not { Approved: true })
                {
                    continue;
                }

                // A start cut off after the plan's log had it would hold its steps for good.
                PlanTasks.DropCutOff(log, time ?? TimeProvider.System, Path.Combine(root, "docs", "salon", "tasks"));
                state = log.State();
                tip = _repository.ResolveBranch(state.Branch!);
            }
            catch (Exception e) when (e is JsonException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (!_read.TryGetValue(plan, out var read) || read.Seq != state.LastSeq || read.Tip != tip)
            {
                _read[plan] = read = (state.LastSeq, tip, Read(plan, state, tip));
            }

            plans.Add((state.ApprovedAt!.Value, plan, read.Ready));
        }

        return [.. plans.OrderBy(p => p.Approved).ThenBy(p => p.Plan.Number).SelectMany(p => p.Ready)];
    }

    private IReadOnlyList<StepToStart> Read(Address plan, PlanState state, string tip)
    {
        if (_repository!.ReadFileAt(tip, state.Document!) is not { } text)
        {
            return [];
        }

        return [.. PlanSchedule.Ready(state, Plans.Read(plan, text), after => Holds(tip, after)).Select(step =>
        {
            var address = new StepAddress(plan, step.Letter).ToString();
            return new StepToStart(plan, address, Workflow, $"{step.Text}\n\nThis is step {address} of the plan in {state.Document}.");
        })];
    }

    /// <summary>Whether the plan's branch holds what a step comes after outside its plan: a task once its merge is in the branch.</summary>
    private bool Holds(string tip, After after)
    {
        if (after.Thing.Kind == Addresses.Plan)
        {
            return false;
        }

        try
        {
            var archive = new TaskArchive(_repository!.MainRootFolder, sourceControl);
            if (archive.TaskIdOf(after.Thing) is not { } taskId || archive.Events(taskId).ReadFrom(0) is not { Problem: null } read)
            {
                return false;
            }

            return TaskState.Fold(read.Events).Merge?.Commit is { } commit && _repository.IsAncestor(commit, tip);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException or JsonException)
        {
            return false;
        }
    }
}
