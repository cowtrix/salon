namespace Salon.Core;

/// <summary>What bears on writing that is read from the repository as it is now.</summary>
/// <param name="Protected">The paths protected now, before what a drafting workflow adds.</param>
/// <param name="From">The build alone where the configuration cannot be read, and only the built-in paths are known.</param>
/// <param name="Grant">The task's Specialist as it stands now; null where the task has none or nothing may run on it.</param>
public sealed record TodaysBounds(IReadOnlyList<string> Protected, TodaysInput From, Specialist? Grant);

/// <summary>What one start was granted beyond the baseline. An empty list says it was granted nothing.</summary>
/// <param name="Start">The start's place in the log.</param>
/// <param name="AsTheStepHolds">Whether these are the rights the saved step holds, with the same reach.</param>
/// <param name="Source">The grant's event; the saved step where it holds nothing and so none was logged.</param>
public sealed record RecordedGrant(long Start, IReadOnlyList<StepRight> Rights, bool AsTheStepHolds, FactSource Source);

/// <summary>What the task's records say of where a step could write and what it held.</summary>
/// <param name="Scope">The saved step's write scope; empty for a step that writes nothing.</param>
/// <param name="Territories">The territories the saved step names; null where it names none.</param>
/// <param name="StepRights">The extra rights the saved step holds.</param>
/// <param name="Step">Where <paramref name="Scope"/>, <paramref name="Territories"/> and <paramref name="StepRights"/> are kept.</param>
/// <param name="Plan">The task's plan, <paramref name="PlanTerritory"/> what its tasks may write, and <paramref name="Specialist"/> who delegated it.</param>
/// <param name="Task">The event that keeps those three; null where the log holds no start of the task.</param>
/// <param name="Grants">One for each start of the selected attempt whose grant is known.</param>
public sealed record RecordedWriting(
    IReadOnlyList<string> Scope,
    IReadOnlyList<string>? Territories,
    IReadOnlyList<StepRight> StepRights,
    FactSource Step,
    string? Plan,
    IReadOnlyList<string>? PlanTerritory,
    string? Specialist,
    FactSource? Task,
    IReadOnlyList<RecordedGrant> Grants);

/// <summary>What follows for the saved facts under today's rules. It says nothing of what held when the step ran.</summary>
public sealed class WritingToday
{
    private readonly Step _step;
    private readonly IReadOnlyList<string>? _territory;
    private readonly bool _delegated;
    private readonly DelegatedAuthority? _authority;

    internal WritingToday(
        Workflow workflow, string? grantName, Step step, IReadOnlyList<string>? territory, string? specialist, TodaysBounds bounds)
    {
        _step = step;
        _territory = territory;
        _delegated = specialist is not null;
        Protected = SpecialistDrafting.Guarding(bounds.Protected, SpecialistDrafting.Is(workflow));
        ProtectedFrom = bounds.From;
        _authority = specialist is not null && bounds.Grant is { } grant ? new(grant, territory, Protected) : null;
        Scope = _delegated ? step.WriteScope : step.WithinTerritory(territory).WriteScope;
        Baseline = Rights.Held(step, checks: false, naming: false);
        TaskWithinDelegation = _delegated ? _authority is not null && _authority.Refusals(workflow, grantName).Count == 0 : null;
    }

    /// <summary>The rights the step's kind and scope give by this build. Those that hang on configuration or the task are not among them.</summary>
    public IReadOnlyList<string> Baseline { get; }

    /// <summary>The step's scope, with the plan's territory in its place where the driver puts it there.</summary>
    public IReadOnlyList<string> Scope { get; }

    /// <summary>The paths that may not be changed whatever the scope says.</summary>
    public IReadOnlyList<string> Protected { get; }

    public TodaysInput ProtectedFrom { get; }

    /// <summary>The Specialist's territory as the repository has it now; null where the task has no Specialist or there is no delegation to be had.</summary>
    public IReadOnlyList<string>? SpecialistTerritory => _authority?.Grant.Writes;

    /// <summary>The task is a delegated one and nothing may run on its Specialist now, so the driver would let it write nothing.</summary>
    public bool DelegationMissing => _delegated && _authority is null;

    /// <summary>Whether the delegation now allows the task's workflow and rights; null for a task no Specialist delegated.</summary>
    public bool? TaskWithinDelegation { get; }

    /// <summary>
    /// Those of the paths the step could not keep a change to now. The plan's document, which is ruled by what a
    /// change says and not only by where it is, is judged here by its path alone.
    /// </summary>
    public IReadOnlyList<string> Refused(IEnumerable<string> paths) =>
        WriteDecision.Outside(_step, Protected, paths, _territory, _delegated, _authority);
}
