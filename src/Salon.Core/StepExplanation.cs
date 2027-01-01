namespace Salon.Core;

/// <summary>What a fact about a step is about.</summary>
public enum Fact
{
    WorkflowId,

    /// <summary>The name, path or built-in the workflow was loaded from. No record keeps it.</summary>
    SourceWorkflow,
    Assembled,
    Library,
    Role,
    Start,
    RoleMark,
    TextsMark,
    BuildVersion,

    /// <summary><see cref="Step.Model"/>.</summary>
    StepModel,

    /// <summary><see cref="Step.Assignment"/>.</summary>
    Assignment,
    ModelFallback,

    /// <summary><see cref="Step.SelectedModel"/>.</summary>
    SelectedModel,

    /// <summary>The step's entry in <see cref="Workflow.StepModels"/>.</summary>
    ChosenForTask,

    /// <summary>What a start asked its provider for, which says nothing of what ran.</summary>
    RequestedModel,
    RequestedProvider,

    /// <summary>The effort a start asked its provider for, and where it was chosen.</summary>
    Effort,

    /// <summary>What a provider said ran, which says nothing of what was asked for.</summary>
    ReportedModel,

    /// <summary>The version of the provider's program that a session itself reported.</summary>
    ProviderVersion,

    /// <summary>What the saved workflow's id names today.</summary>
    Resolves,

    /// <summary>The mark of the role that what the id names today gives this step.</summary>
    ResolvedRole,

    /// <summary>The paths that could not be changed when the step ran. No record keeps them.</summary>
    ProtectedPaths,

    /// <summary>What the task's Specialist was allowed when the step ran. No record keeps it.</summary>
    SpecialistAuthority,

    /// <summary>What the task's plan let its tasks write.</summary>
    PlanTerritory,

    /// <summary>The rights a start was granted beyond the baseline.</summary>
    Grant,

    /// <summary>The tools a start's request carried. No record keeps them.</summary>
    ToolOffer,

    /// <summary>Where a start's tools were served, if they were. No record keeps it.</summary>
    ToolEndpoint,

    /// <summary>What a start's provider could do then. No record keeps it.</summary>
    ProviderCapabilities,
}

/// <summary>Where a record keeps a fact: a file of the task and, in the log, the event.</summary>
public sealed record FactSource(string File, string? Event = null, long? Seq = null, int? Attempt = null);

public sealed record RecordedFact(Fact Fact, string Value, FactSource Source);

/// <summary>Which of the things that can change since the task ran a fact was read from.</summary>
public enum TodaysInput
{
    Build,
    Repository,
}

/// <param name="Of">The name the fact is about, where <paramref name="Value"/> is not that name.</param>
public sealed record TodaysFact(Fact Fact, string Value, TodaysInput From, string? Of = null);

/// <param name="Seq">The start the gap is of; null for a gap that belongs to no one start.</param>
public sealed record UnknownFact(Fact Fact, string Missing, long? Seq = null);

/// <summary>A workflow that the saved id names today: a built-in of this build, or a file of the repository.</summary>
/// <param name="Name">The built-in's name, or the file's path from the repository's root.</param>
/// <param name="Step">The workflow's step of the explained step's id; null where it has none.</param>
public sealed record WorkflowToday(string Name, TodaysInput From, Step? Step);

/// <summary>A step's place in the saved workflow, all of it read from <c>workflow.json</c>.</summary>
/// <param name="Place">From 1, among <paramref name="Steps"/>.</param>
/// <param name="Judges">The steps a review judges.</param>
/// <param name="Checks">The checks a check step runs.</param>
/// <param name="DeskGetsATurn">Null for a step that is no gate. The user decides every gate, whether or not the Desk gets a turn.</param>
public sealed record StepPurpose(
    string TaskId,
    string WorkflowId,
    string StepId,
    StepKind Kind,
    int Place,
    int Steps,
    IReadOnlyList<string> Inputs,
    IReadOnlyList<string> Judges,
    IReadOnlyList<string> Checks,
    bool? DeskGetsATurn);

/// <summary>Where a saved step came from, with what is recorded, what follows today and what is unknown kept apart.</summary>
public sealed record StepExplanation
{
    private const string WorkflowFile = "workflow.json";
    private const string LogFile = "events.jsonl";

    public required StepPurpose Purpose { get; init; }
    public required StepRecord Record { get; init; }
    public required RecordedWriting Writing { get; init; }
    public required WritingToday WritingToday { get; init; }

    /// <summary>One for each start of the selected attempt.</summary>
    public required IReadOnlyList<RecordedTools> Tools { get; init; }

    /// <summary>One for each start of the selected attempt, and one for an agent's step not yet started.</summary>
    public required IReadOnlyList<ToolsToday> ToolsToday { get; init; }

    public required IReadOnlyList<RecordedFact> Recorded { get; init; }
    public required IReadOnlyList<TodaysFact> Today { get; init; }
    public required IReadOnlyList<UnknownFact> Unknown { get; init; }

    /// <summary>The saved role's text. Null where it was not asked for, or none was saved.</summary>
    public required string? Role { get; init; }

    /// <param name="today">What the saved workflow's id names now.</param>
    /// <param name="bounds">What bears on writing now.</param>
    /// <param name="tools">What bears on tools now.</param>
    public static StepExplanation Of(
        SavedTask task, StepSelection selection, IReadOnlyList<WorkflowToday> today, TodaysBounds bounds, TodaysToolInputs tools, bool withRole)
    {
        var (step, record) = selection;
        var workflow = task.Workflow;
        var recorded = new List<RecordedFact>();
        var unknown = new List<UnknownFact>();

        void Saved(Fact fact, string value) => recorded.Add(new(fact, value, new(WorkflowFile)));

        Saved(Fact.WorkflowId, workflow.Id);
        unknown.Add(new(Fact.SourceWorkflow, "No record keeps the name, path or built-in the workflow was loaded from. Its id does not show it."));

        if (workflow.Assembled)
        {
            Saved(Fact.Assembled, "assembled");
        }
        else
        {
            unknown.Add(new(Fact.Assembled, $"{WorkflowFile} has no assembled flag, which an older record may lack."));
        }

        if (step.Library is { } library)
        {
            Saved(Fact.Library, library);
        }
        else
        {
            unknown.Add(new(Fact.Library, $"{WorkflowFile} names no library step for this step."));
        }

        if (step.Role.Length > 0)
        {
            Saved(Fact.Role, "saved with the step");
        }
        else if (step.RunsOnProvider)
        {
            unknown.Add(new(Fact.Role, $"The role is unavailable: {WorkflowFile} saved none."));
        }

        if (step.RunsOnProvider)
        {
            if (step.Model.Length > 0)
            {
                Saved(Fact.StepModel, step.Model);
            }
            else
            {
                unknown.Add(new(Fact.StepModel, $"{WorkflowFile} names no model for the step."));
            }

            if (step.Assignment is { } choice)
            {
                Saved(Fact.Assignment, $"{choice.Name}: {choice.Provider} {choice.Id}");
            }

            if (step.ModelFallback)
            {
                Saved(Fact.ModelFallback, "the step's model is used only where the role has none");
            }

            if (step.SelectedModel.Length > 0)
            {
                Saved(Fact.SelectedModel, step.SelectedModel);
            }

            if (workflow.StepModels?.GetValueOrDefault(step.Id) is { } chosen)
            {
                Saved(Fact.ChosenForTask, Effort.Split(chosen).Name);
            }
        }

        if (record is AttemptRecord attempt)
        {
            foreach (var start in attempt.Starts)
            {
                var fromTask = workflow.StepModels?.GetValueOrDefault(step.Id) is { } entry && Effort.Split(entry).Effort is not null;
                OfStart(step, attempt.Attempt, start, fromTask, recorded, unknown);
            }
        }
        else if (step.Kind != StepKind.HumanGate)
        {
            unknown.Add(new(Fact.Start, "The log holds no start of the step."));
            if (step.RunsOnProvider)
            {
                unknown.Add(new(Fact.RoleMark, "No start records a role mark."));
                unknown.Add(new(Fact.RequestedModel, "No start records a requested model."));
                unknown.Add(new(Fact.Effort, "No start records a requested effort."));
                unknown.Add(new(Fact.ReportedModel, "No provider report is logged."));
                unknown.Add(new(Fact.ProviderVersion, "No provider report is logged."));
            }
        }

        var now = new List<TodaysFact>();
        foreach (var candidate in today)
        {
            now.Add(new(Fact.Resolves, candidate.Name, candidate.From));
            if (candidate.Step is { Role.Length: > 0 } other)
            {
                now.Add(new(Fact.ResolvedRole, TextMarks.OfRole(other.Role), candidate.From, candidate.Name));
            }
        }

        var writing = Writes(task, step, record, unknown);
        var gate = step.Kind == StepKind.HumanGate;
        var selected = record as AttemptRecord;
        return new StepExplanation
        {
            Tools = selected is null ? [] : [.. selected.Starts.Select(start => ToolsOfStart(step.Id, selected.Attempt, start))],
            ToolsToday = selected is not null
                ? [.. selected.Starts.Select(start => Salon.Core.ToolsToday.Of(task, step, start, selected.Attempt, tools))]
                : step.RunsOnProvider ? [Salon.Core.ToolsToday.Of(task, step, null, null, tools)] : [],
            Writing = writing,
            WritingToday = new(
                workflow, TaskState.Fold(task.Events).WorkflowGrantName, step, writing.PlanTerritory, writing.Specialist, bounds),
            Purpose = new(
                task.TaskId,
                workflow.Id,
                step.Id,
                step.Kind,
                workflow.IndexOf(step.Id) + 1,
                workflow.Steps.Count,
                step.Inputs,
                step.Kind == StepKind.Verify ? step.Verifies : [],
                step.Kind == StepKind.Check ? step.Checks : [],
                gate ? step.GoesToDesk : null),
            Record = record,
            Recorded = recorded,
            Today = now,
            Unknown = unknown,
            Role = withRole && step.Role.Length > 0 ? step.Role : null,
        };
    }

    private static RecordedTools ToolsOfStart(string stepId, int attempt, StartRecord start)
    {
        FactSource Logged(string named, long seq) => new(LogFile, named, seq, attempt);

        return new(
            stepId,
            attempt,
            start.Seq,
            [
                .. start.Calls.Select(call => new RecordedToolCall(
                    call.Started.Tool, call.Outcome?.End, call.Outcome?.ExitCode, Logged(nameof(ToolCallStarted), call.Started.Seq))),
            ],
            [
                .. start.Events.OfType<ToolCallRefused>()
                    .Select(refused => new RecordedRefusal(refused.Tool, Logged(nameof(ToolCallRefused), refused.Seq))),
            ],
            [
                .. start.Events
                    .Select(e => (Tool: UsedBy(e), Event: e))
                    .Where(use => use.Tool is not null)
                    .Select(use => new RecordedUse(use.Tool!, Logged(use.Event.GetType().Name, use.Event.Seq))),
            ]);
    }

    /// <summary>The tool whose use an event alone records; null for every other event.</summary>
    private static string? UsedBy(TaskEvent e) => e switch
    {
        TaskNamed => TaskNames.Tool,
        ChangeDescribed => DescribeChange.Tool,
        FollowUpLeft => LeaveFollowUp.Tool,
        ReportSent => AgentReports.Tool,
        FrictionReported => ReportFriction.Tool,
        QuestionAsked => Questions.Ask,
        ChoicesOffered => Questions.Choose,
        StepFinished { Blocked: true } => CannotDo.Tool,
        _ => null,
    };

    private static RecordedWriting Writes(SavedTask task, Step step, StepRecord record, List<UnknownFact> unknown)
    {
        var saved = new FactSource(WorkflowFile);
        var started = task.Events.OfType<TaskStarted>().FirstOrDefault();
        var held = Rights.HeldBy(step);
        if (step.RunsOnProvider)
        {
            unknown.Add(new(Fact.ProtectedPaths, "No record keeps the paths that were protected when the step ran."));
        }

        if (step.RunsOnProvider && started?.Specialist is { } specialist)
        {
            unknown.Add(new(Fact.SpecialistAuthority, $"No record keeps what the Specialist {specialist} was allowed when the step ran."));
        }

        // A continue records the territory it took; the attempt ran under the last one taken before its latest start.
        var lastStart = (record as AttemptRecord)?.Starts.LastOrDefault()?.Seq ?? long.MaxValue;
        var taken = task.Events.OfType<TerritoryTaken>().LastOrDefault(e => e.Seq < lastStart);
        if (taken is null && started is { Plan: not null, Territory: null })
        {
            unknown.Add(new(Fact.PlanTerritory, "The task's start names its plan and records no territory."));
        }

        var grants = new List<RecordedGrant>();
        if (record is AttemptRecord attempt)
        {
            foreach (var start in attempt.Starts)
            {
                if (start.Granted is not { } granted)
                {
                    unknown.Add(new(Fact.Grant, "The step holds rights, and the log records no grant for this start.", start.Seq));
                    continue;
                }

                var logged = start.Events.OfType<RightsGranted>().LastOrDefault();
                grants.Add(new(
                    start.Seq,
                    granted,
                    Rights.SameGrants(Holding(held), Holding(granted)),
                    logged is null ? saved : new(LogFile, nameof(RightsGranted), logged.Seq, attempt.Attempt)));
            }
        }

        return new(
            step.WriteScope,
            step.Territories,
            held,
            saved,
            started?.Plan,
            taken?.Territory ?? started?.Territory,
            started?.Specialist,
            taken is not null ? new(LogFile, nameof(TerritoryTaken), taken.Seq)
                : started is null ? null : new(LogFile, nameof(TaskStarted), started.Seq),
            grants);

        Workflow Holding(IReadOnlyList<StepRight> rights) => new() { Id = "", Steps = [step with { Rights = rights }] };
    }

    private static void OfStart(Step step, int attempt, StartRecord start, bool effortFromTask, List<RecordedFact> recorded, List<UnknownFact> unknown)
    {
        var started = new FactSource(LogFile, nameof(StepStarted), start.Seq, attempt);

        void Logged(Fact fact, string? value, string missing)
        {
            if (value is null)
            {
                unknown.Add(new(fact, missing, start.Seq));
            }
            else
            {
                recorded.Add(new(fact, value, started));
            }
        }

        Logged(Fact.TextsMark, start.TextsMark, "The start records no mark of the templates.");
        Logged(Fact.BuildVersion, start.BuildVersion, "The start records no build.");
        if (!step.RunsOnProvider)
        {
            return;
        }

        unknown.Add(new(Fact.ToolOffer, "No record keeps the tools the request carried. Calls show use, and none does not show that none was offered.", start.Seq));
        unknown.Add(new(Fact.ToolEndpoint, "No record keeps where the tools were served.", start.Seq));
        unknown.Add(new(Fact.ProviderCapabilities, "No record keeps what the provider could do.", start.Seq));
        Logged(Fact.RoleMark, start.RoleMark, "The start records no role mark.");
        Logged(Fact.RequestedModel, start.Model, "The start records no requested model.");
        recorded.Add(new(
            Fact.Effort,
            start.Effort is null ? "the provider's default"
                : $"{start.Effort}, chosen by {(effortFromTask ? "a task's stepModels" : "the model entry")}",
            started));
        if (start.Provider is { } provider)
        {
            recorded.Add(new(Fact.RequestedProvider, provider, started));
        }

        var reports = start.Events.OfType<ModelsReported>().Where(r => r.Models.Count > 0).ToList();
        if (reports.Count == 0)
        {
            unknown.Add(new(Fact.ReportedModel, "The log holds no provider report of the model that ran.", start.Seq));
        }

        recorded.AddRange(reports.Select(r => new RecordedFact(
            Fact.ReportedModel, string.Join(", ", r.Models), new(LogFile, nameof(ModelsReported), r.Seq, attempt))));

        var versions = start.Events.OfType<ProviderVersionReported>().ToList();
        if (versions.Count == 0)
        {
            unknown.Add(new(Fact.ProviderVersion, "The log holds no provider report of the version that ran.", start.Seq));
        }

        recorded.AddRange(versions.Select(v => new RecordedFact(
            Fact.ProviderVersion, v.Version, new(LogFile, nameof(ProviderVersionReported), v.Seq, attempt))));
    }
}
