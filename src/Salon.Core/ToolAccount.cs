namespace Salon.Core;

/// <summary>A call that salon carried out, by the tool's name alone.</summary>
/// <param name="End">One of <see cref="ToolCallFinished"/>'s ends; null where the log tells of none.</param>
/// <param name="ExitCode">Null where the log tells of no end.</param>
/// <param name="Source">The call's start in the log.</param>
public sealed record RecordedToolCall(string Tool, string? End, int? ExitCode, FactSource Source);

/// <summary>A call salon would not carry out. It shows neither that the tool was granted nor that it was offered.</summary>
public sealed record RecordedRefusal(string Tool, FactSource Source);

/// <summary>A use the log tells of by an event of its own, not as a call.</summary>
public sealed record RecordedUse(string Tool, FactSource Source);

/// <summary>What the log holds of the tools one start asked for.</summary>
/// <param name="Start">The start's place in the log. Two starts may share a step and a number.</param>
public sealed record RecordedTools(
    string StepId, int Attempt, long Start, IReadOnlyList<RecordedToolCall> Calls, IReadOnlyList<RecordedRefusal> Refusals,
    IReadOnlyList<RecordedUse> Uses);

/// <summary>What bears on a step's tools that is not in the task's records.</summary>
/// <param name="Config">The repository's configuration now; null where it cannot be read.</param>
/// <param name="FileTools">Whether the step's provider now needs salon's file tools; null where there is no provider to ask.</param>
/// <param name="Transport">Whether a request to it would carry salon's tools; null where there is no provider to ask.</param>
public sealed record TodaysToolInputs(SalonConfig? Config, bool? FileTools, bool? Transport, RegisteredProviders Registered);

/// <summary>Something that decides which tools a step is offered.</summary>
public enum ToolCondition
{
    Naming,
    Checks,
    Questions,
    PlanSteps,
    Drafting,
    CitedLogs,
    FileTools,
    WebRead,
    ProjectCommands,
    AddressRequests,
    Transport,
    Search,
    KeptSources,
    FollowUps,
}

/// <summary>Something a <see cref="ToolCondition"/> is decided from.</summary>
public enum ToolInput
{
    Workflow,
    Attempt,
    TaskName,
    TaskStart,
    Configuration,
    Provider,
}

public enum InputFrom
{
    Records,
    Repository,
    Build,
    Missing,
}

public sealed record UsedInput(ToolInput Input, InputFrom From);

/// <param name="Holds">Null where an input is missing and the outcome hangs on it.</param>
public sealed record TodaysCondition(ToolCondition Condition, bool? Holds, IReadOnlyList<UsedInput> Inputs);

/// <summary>
/// The tools a step would be eligible for under today's rules, given what one start's records say. It is not what that
/// start was offered. A step that runs on no provider has no conditions and no tools.
/// </summary>
/// <param name="Start">The start whose records were read; null for a step not yet started.</param>
/// <param name="Eligible">The tools a request would carry today.</param>
/// <param name="Undecided">Tools that hang on a missing input, among them those a configuration that was not read could turn on.</param>
public sealed record ToolsToday(
    long? Start, IReadOnlyList<TodaysCondition> Conditions, IReadOnlyList<string> Eligible, IReadOnlyList<string> Undecided)
{
    internal static ToolsToday Of(SavedTask task, Step saved, StartRecord? start, int? attempt, TodaysToolInputs today)
    {
        if (!saved.RunsOnProvider)
        {
            return new(start?.Seq, [], [], []);
        }

        // The task as it stood when the start was made, which is what the driver read.
        TaskEvent[] before = [.. task.Events.Where(e => start is null || e.Seq < start.Seq)];
        var state = before.OfType<TaskStarted>().Any() ? TaskState.Fold(before) : null;
        var workflow = state is { Specialist: null } ? task.Workflow.WithinTerritory(state.Territory) : task.Workflow;
        var step = workflow.FindStep(saved.Id)!;
        var config = today.Config;
        var agent = step.Kind is StepKind.Author or StepKind.Verify;

        // Every value a missing input could have: the outcome is known where they all agree.
        bool[] names = state is null ? [false, true] : [state.Name is not null];
        int[] numbers = attempt is { } number ? [number] : [1, 2];
        var namings = numbers.SelectMany(n => names.Select(named => Rights.NamingOffered(step, workflow, n, named))).Distinct().ToList();
        bool? naming = namings is [var only] ? only : null;

        var checks = Rights.ChecksOffered(step, workflow);
        var asking = Questions.OfferedTo(step, workflow);
        var drafting = SpecialistDrafting.Is(workflow);
        var sources = Rights.WebStepsVerified(step, workflow).Count > 0;
        bool? planSteps = !PlanStepTool.OfferedTo(step) ? false
            : state is null ? null
            : PlanStepTool.Built(state) is var (_, letters) && PlanStepTool.Offered(Addresses.Parse(state.Address), letters);
        bool? cited = !agent ? false : state is null ? null : CitedLogs.Offered(step, state.Description);
        bool? followUps = step.Kind != StepKind.Author ? false : state is null ? null : LeaveFollowUp.OfferedTo(state);
        bool? web = config is not null ? Rights.WebReadGrant(config, step) is not null
            : Rights.HeldBy(step).Any(r => r.Name == Rights.WebRead) ? null : false;
        bool? search = config is not null ? Rights.SearchGrant(config, step) is not null
            : Rights.HeldBy(step).Any(r => r.Name == Rights.Search) ? null : false;
        var runnable = config is null ? [] : ToolCommands.Runnable(config, workflow);
        bool? commands = config is null ? null
            : ToolCommands.Available(config, step.Kind == StepKind.Author && runnable.Count > 0).Count > 0;
        bool? addresses = config is not null ? AddressRequests.OfferedTo(step, config)
            : step.Kind == StepKind.Author && step.WriteScope.Count > 0 ? null : false;

        var workflowInput = new UsedInput(ToolInput.Workflow, InputFrom.Records);
        var taskStart = new UsedInput(ToolInput.TaskStart, state is null ? InputFrom.Missing : InputFrom.Records);
        var configuration = new UsedInput(ToolInput.Configuration, config is null ? InputFrom.Missing : InputFrom.Repository);
        UsedInput Provider(bool? said) => new(ToolInput.Provider, said is null ? InputFrom.Missing : InputFrom.Build);

        TodaysCondition[] conditions =
        [
            new(ToolCondition.Naming, naming,
            [
                workflowInput,
                new(ToolInput.Attempt, attempt is null ? InputFrom.Missing : InputFrom.Records),
                new(ToolInput.TaskName, state is null ? InputFrom.Missing : InputFrom.Records),
            ]),
            new(ToolCondition.Checks, checks, [workflowInput]),
            new(ToolCondition.Questions, asking, [workflowInput]),
            new(ToolCondition.PlanSteps, planSteps, [workflowInput, taskStart]),
            new(ToolCondition.FollowUps, followUps, [workflowInput, taskStart]),
            new(ToolCondition.Drafting, SpecialistDrafting.OfferedTo(step, drafting), [workflowInput]),
            new(ToolCondition.CitedLogs, cited, [taskStart]),
            new(ToolCondition.FileTools, today.FileTools, [Provider(today.FileTools)]),
            new(ToolCondition.WebRead, web, [workflowInput, configuration]),
            new(ToolCondition.Search, search, [workflowInput, configuration]),
            new(ToolCondition.ProjectCommands, commands, [workflowInput, configuration]),
            new(ToolCondition.AddressRequests, addresses, [workflowInput, configuration]),
            new(ToolCondition.Transport, today.Transport, [Provider(today.Transport)]),
            new(ToolCondition.KeptSources, sources, [workflowInput]),
        ];

        // Each condition only ever adds tools, so the least and the most come from taking the unknown ones as false and as true.
        IReadOnlyList<string> Offered(bool otherwise) => Rights.ToolsOf(
            config ?? new SalonConfig { Registered = today.Registered }, step, checks, naming ?? otherwise, asking, planSteps ?? otherwise, state?.Description ?? "",
            fileTools: today.FileTools ?? otherwise, drafting: drafting, sources: sources, runnable: runnable, followUps: followUps ?? otherwise);

        var least = Offered(false).Where(tool => config is not null || tool != AddressRequests.Tool).ToList();
        // An empty configuration names none of these, and one that was not read may name any.
        string[] configured = config is null && checks
            ? [ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, ToolCommands.Look]
            : [];
        var mayRunChecks = config is null && checks && step.Kind == StepKind.Author && ToolCommands.Named(workflow).Any();
        var most = Offered(true)
            .Concat(cited is null ? [Rights.ReadLogTool] : [])
            .Concat(configured)
            .Concat(mayRunChecks ? [ToolCommands.RunCheck] : [])
            .Concat(web is null || search is null ? [Rights.FetchTool] : [])
            .Concat(search is null ? [Rights.SearchTool] : [])
            // The records do not say whether the repository had a submodule.
            .Concat(Rights.Held(step, checks, naming: false).Contains(Rights.Write) ? [MoveSubmodule.Tool] : []);
        List<string> eligible = today.Transport == true ? least : [];
        return new(start?.Seq, conditions, eligible, today.Transport == false ? [] : [.. most.Except(eligible)]);
    }
}
