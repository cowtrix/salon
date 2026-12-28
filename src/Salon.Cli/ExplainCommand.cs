using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Cli;

/// <summary>
/// `salon explain`: why a task's step was there and what it could do, from the task's records, with what follows today
/// and what is unknown kept apart. For a task that a Specialist delegated, reading the grant can bring the
/// Specialist's record up to date; it writes nothing else.
/// </summary>
/// <remarks>Task text, prompts, call arguments, refusals' reasons, results and provider options are never written.</remarks>
internal sealed class ExplainCommand(
    TaskArchive archive,
    Func<SpendingLimit> spending,
    Func<string, IReadOnlyDictionary<string, string>, IAgentProvider?> providers,
    TextWriter output,
    TextWriter error)
{
    /// <summary>What follows the task and the step; null where it is not understood, which <paramref name="refusal"/> then says.</summary>
    public static (int? Attempt, bool Role)? Options(string[] options, out string? refusal)
    {
        refusal = null;
        int? attempt = null;
        var role = false;
        for (var i = 0; i < options.Length; i++)
        {
            if (options[i] == "--role")
            {
                role = true;
            }
            else if (options[i] == "--attempt" && i + 1 < options.Length && int.TryParse(options[i + 1], out var number))
            {
                attempt = number;
                i++;
            }
            else
            {
                refusal = options[i] == "--attempt"
                    ? $"--attempt takes a whole number, not '{(i + 1 < options.Length ? options[i + 1] : "")}'."
                    : $"explain has no option '{options[i]}'. It takes --attempt <number> and --role.";
                return null;
            }
        }

        return (attempt, role);
    }

    public int Run(string named, string stepId, int? attempt, bool withRole)
    {
        var task = archive.Saved(named);
        if (StepSelection.Select(task, stepId, attempt, out var refusal) is not { } selection)
        {
            error.WriteLine(refusal);
            return Program.SetupFailed;
        }

        var root = archive.Root;
        var (config, unread) = Configuration(root);
        var bounds = TodaysWriting.Bounds(root, task, spending());
        var provider = Provider(task, selection, config, out var unasked);
        var explanation = StepExplanation.Of(
            task,
            selection,
            Templates.Today(root, task.Workflow.Id, stepId),
            bounds,
            // The command line serves tools to any provider that accepts a server of them.
            TodaysTools.Inputs(root, provider, toolServer: true),
            withRole);

        Purpose(task, explanation);
        Recorded(explanation, selection.Step, withRole);
        Today(task, explanation);
        Unknown(task, explanation, unread, unasked);
        return Program.Ok;
    }

    private static (SalonConfig? Config, string? Unread) Configuration(string root)
    {
        try
        {
            return (ConfigLoader.Weights(root), null);
        }
        catch (SalonSetupException e)
        {
            return (null, e.Message);
        }
    }

    /// <summary>The provider the selected start, or the step, would run on today.</summary>
    private IAgentProvider? Provider(SavedTask task, StepSelection selection, SalonConfig? config, out string? unasked)
    {
        unasked = null;
        if (!selection.Step.RunsOnProvider)
        {
            return null;
        }

        var name = selection.Step.Assignment?.Provider
            ?? (task.Info?.ProviderName is { Length: > 0 } saved ? saved : config?.Provider);
        if (name is null)
        {
            unasked = config?.NoProvider() is { } none
                ? $"task.json does not name the step's provider. {none}"
                : "Neither task.json nor a readable salon.json names the step's provider.";
            return null;
        }

        var provider = providers(name, task.Info?.ProviderOptions ?? new Dictionary<string, string>());
        unasked = provider is null ? $"This salon cannot make the provider '{name}' to ask what it can do." : null;
        return provider;
    }

    private void Line(string text = "") => output.WriteLine(FrictionCommand.Printable(text));

    private void Heading(string text)
    {
        Line();
        Line($"== {text} ==");
    }

    private void Purpose(SavedTask task, StepExplanation explanation)
    {
        var purpose = explanation.Purpose;
        var address = task.Info?.Address is { } held ? $" ({held})" : "";
        Line($"Step '{purpose.StepId}' of task {purpose.TaskId}{address}, workflow '{purpose.WorkflowId}'");
        var what = purpose.Kind switch
        {
            StepKind.Author => "an author, which changes files",
            StepKind.Verify => $"a review, which judges {Listed(purpose.Judges)}",
            StepKind.Check => $"a check, which runs {Listed(purpose.Checks)}",
            _ => $"a gate. The user decides it; the Desk {(purpose.DeskGetsATurn == true ? "gets a turn" : "gets no turn")}",
        };
        Line($"Purpose: {what}. Step {purpose.Place} of {purpose.Steps}.");
        if (purpose.Inputs.Count > 0)
        {
            Line($"Takes as input: {Listed(purpose.Inputs)}");
        }

        foreach (var judged in purpose.Judges)
        {
            Line($"To read a judged step: salon explain {purpose.TaskId} {judged}");
        }

        Line(explanation.Record switch
        {
            AttemptRecord attempt => $"Attempt {attempt.Attempt}, started {Count(attempt.Starts.Count, "time")}.",
            GateRecord => "The gate's openings and decisions are below.",
            _ => purpose.Kind == StepKind.HumanGate ? "The gate has not opened." : "The step has not started.",
        });
    }

    private void Recorded(StepExplanation explanation, Step step, bool withRole)
    {
        Heading("Recorded");
        var starts = (explanation.Record as AttemptRecord)?.Starts ?? [];
        if (step.Kind != StepKind.HumanGate && explanation.Recorded.Any(f => f.Fact == Fact.Assembled))
        {
            Line("Source: the Desk assembled the workflow for this task, and no file or built-in was its source. [workflow.json]");
        }

        foreach (var fact in explanation.Recorded.Where(f => f.Source.Seq is null))
        {
            Line($"{Named(fact.Fact)}: {fact.Value} {From(fact.Source)}");
        }

        if (withRole)
        {
            if (explanation.Role is { } role)
            {
                Line("Role text: [workflow.json]");
                foreach (var line in role.ReplaceLineEndings("\n").Split('\n'))
                {
                    Line($"  | {line}");
                }
            }
            else
            {
                Line(step.RunsOnProvider ? "Role text: unavailable." : "Role text: unavailable, as the step runs on no agent.");
            }
        }

        Writing(explanation);
        if (explanation.Record is GateRecord gate)
        {
            foreach (var move in gate.Moves)
            {
                var said = move switch
                {
                    GateOpened => "opened",
                    GateDecided decided => $"{(decided.Approved ? "approved" : "declined")}{Who(decided.By)}",
                    GateSentBack back => $"sent back to '{back.BackTo}'{Who(back.By)}",
                    _ => "moved",
                };
                Line($"Gate {said}, {Time(move.At)} {From(new("events.jsonl", move.GetType().Name, move.Seq))}");
            }
        }

        foreach (var start in starts)
        {
            Start(explanation, step, start);
        }

        static string Who(string by) => by.Length == 0 ? "" : $" by {by}";
    }

    private void Writing(StepExplanation explanation)
    {
        var writing = explanation.Writing;
        if (explanation.Purpose.Kind is StepKind.HumanGate or StepKind.Check)
        {
            return;
        }

        var saved = From(writing.Step);
        Line($"Write scope: {(writing.Scope.Count == 0 ? "none, so the step is read-only" : Listed(writing.Scope))} {saved}");
        if (writing.Territories is { } territories)
        {
            Line($"Named territories: {Listed(territories)} {saved}");
        }

        Line($"Extra rights the step holds: {Rights(writing.StepRights)} {saved}");
        if (writing.Task is not { } task)
        {
            return;
        }

        if (writing.Plan is { } plan)
        {
            var territory = writing.PlanTerritory is { } paths ? $", whose tasks may write {Listed(paths)}" : "";
            Line($"Plan: {plan}{territory} {From(task)}");
        }

        if (writing.Specialist is { } specialist)
        {
            Line($"Delegated by the Specialist: {specialist} {From(task)}");
        }
    }

    private void Start(StepExplanation explanation, Step step, StartRecord start)
    {
        var tools = explanation.Tools.Single(t => t.Start == start.Seq);
        var attempt = tools.Attempt;
        Line();
        Line($"Start at sequence {start.Seq}, attempt {attempt}, {Time(start.At)} {From(new("events.jsonl", nameof(StepStarted), start.Seq, attempt))}");
        Line($"  Began from commit: {start.BaseCommit}");
        Line(start.Finished is { } finished
            ? $"  Finished: {(finished.Succeeded ? "succeeded" : "failed")} {From(new("events.jsonl", nameof(StepFinished), finished.Seq, attempt))}"
            : start.Events.OfType<StepHeld>().LastOrDefault() is { } held
                ? $"  Stopped by a pause, not judged {From(new("events.jsonl", nameof(StepHeld), held.Seq, attempt))}"
                : "  UNFINISHED: the log holds no finish of this start.");
        if (step.RunsOnProvider)
        {
            Line(start.Delivery == Delivery.Shown
                ? "  Delivery of the request: shown by what the log holds after it."
                : "  Delivery of the request: UNKNOWN, as the log shows nothing from a provider.");
        }

        var own = start.Events.Select(e => e.Seq).Append(start.Seq).ToHashSet();
        foreach (var fact in explanation.Recorded.Where(f => f.Source.Seq is { } seq && own.Contains(seq)))
        {
            Line($"  {Named(fact.Fact)}: {fact.Value} {From(fact.Source)}");
        }

        foreach (var grant in explanation.Writing.Grants.Where(g => g.Start == start.Seq))
        {
            var differs = grant.AsTheStepHolds ? "" : ", which differs from what the saved step holds";
            Line($"  Granted beyond the baseline: {Rights(grant.Rights)}{differs} {From(grant.Source)}");
        }

        foreach (var call in tools.Calls)
        {
            var end = call.End is null ? "no end logged" : $"{call.End}, exit {call.ExitCode}";
            Line($"  Called: {call.Tool} ({end}) {From(call.Source)}");
        }

        foreach (var use in tools.Uses)
        {
            Line($"  Used: {use.Tool} {From(use.Source)}");
        }

        foreach (var refused in tools.Refusals)
        {
            Line($"  Refused call: {refused.Tool} {From(refused.Source)}");
        }

        Paths("Changed file", start.Events.OfType<FileChanged>().Select(e => (e.Path, (TaskEvent)e)));
        Paths("Refused by the driver", start.Events.OfType<ScopeViolation>().SelectMany(e => e.Paths.Select(p => (p, (TaskEvent)e))));
        Paths("Put back by the driver", start.Events.OfType<FilesPutBack>().SelectMany(e => e.Paths.Select(p => (p, (TaskEvent)e))));

        void Paths(string what, IEnumerable<(string Path, TaskEvent Event)> paths)
        {
            foreach (var (path, e) in paths.DistinctBy(p => p.Path))
            {
                Line($"  {what}: {path} {From(new("events.jsonl", e.GetType().Name, e.Seq, attempt))}");
            }
        }
    }

    private void Today(SavedTask task, StepExplanation explanation)
    {
        Heading("Under today's rules");
        Line("None of this says what held when the step ran.");
        Line($"Declaring the id '{explanation.Purpose.WorkflowId}' today (not how a name or path would resolve):");
        var declaring = explanation.Today.Where(f => f.Fact == Fact.Resolves).ToList();
        if (declaring.Count == 0)
        {
            Line("  no built-in of this build and no file of the repository's workflows");
        }

        foreach (var found in declaring)
        {
            Line($"  {found.Value} [{Of(found.From)}]");
            foreach (var role in explanation.Today.Where(f => f.Fact == Fact.ResolvedRole && f.Of == found.Value))
            {
                Line($"    role mark of this step there: {role.Value} [{Of(role.From)}]");
            }
        }

        if (explanation.ToolsToday.Count == 0)
        {
            return;
        }

        var writing = explanation.WritingToday;
        var unread = writing.ProtectedFrom == TodaysInput.Build;
        Line($"Baseline rights: {Listed(writing.Baseline)} [saved step, this build's rules]");
        Line($"Write scope: {(writing.Scope.Count == 0 ? "none" : Listed(writing.Scope))} [saved step and task start, this build's rules]");
        Line($"Protected paths: {Listed(writing.Protected)} "
            + (unread ? "[this build's built-in paths only, as salon.json cannot be read]" : "[this repository's salon.json and this build]"));
        var delegated = explanation.Writing.Specialist is not null;
        if (delegated && !unread)
        {
            if (writing.DelegationMissing)
            {
                Line("Specialist: nothing may run on it now, so no change would be kept. [this repository and machine]");
            }
            else
            {
                Line($"Specialist's territory: {Listed(writing.SpecialistTerritory ?? [])} [this repository]");
                Line($"The delegation {(writing.TaskWithinDelegation == true ? "allows" : "does not allow")} the task's workflow and rights. [this repository and machine]");
            }
        }

        LoggedPaths(task, explanation, delegated && unread);
        foreach (var today in explanation.ToolsToday)
        {
            Line();
            Line(today.Start is { } start ? $"Tools, for the start at sequence {start}:" : "Tools, for a step with no start, its attempt number not known:");
            Line($"  eligible: {(today.Eligible.Count == 0 ? "none known" : Listed(today.Eligible))}");
            if (today.Undecided.Count > 0)
            {
                Line($"  undecided: {Listed(today.Undecided)}");
            }

            foreach (var condition in today.Conditions)
            {
                var holds = condition.Holds switch { true => "yes", false => "no", _ => "undecided" };
                var inputs = condition.Inputs.Select(i => $"{Named(i.Input)} from {(i.From == InputFrom.Missing ? "nowhere (missing)" : Named(i.From))}");
                Line($"  {Named(condition.Condition)}: {holds} [{Listed([.. inputs])}]");
            }
        }
    }

    /// <summary>What today's write rules would make of the files the attempt's records name.</summary>
    private void LoggedPaths(SavedTask task, StepExplanation explanation, bool unjudged)
    {
        var events = (explanation.Record as AttemptRecord)?.Starts.SelectMany(s => s.Events) ?? [];
        var paths = events.SelectMany(e => e switch
        {
            FileChanged changed => [changed.Path],
            ScopeViolation violation => violation.Paths,
            FilesPutBack back => back.Paths,
            _ => [],
        }).Distinct().ToList();
        if (paths.Count == 0)
        {
            return;
        }

        if (unjudged)
        {
            Line("The attempt's files are not judged: the Specialist's delegation cannot be read without salon.json.");
            return;
        }

        var refused = explanation.WritingToday.Refused(paths);
        Line($"Of the files this attempt's records name, refused today: {(refused.Count == 0 ? "none" : Listed(refused))} "
            + "[logged paths, saved step, the protected paths above]");
        if (SpecialistDrafting.Is(task.Workflow))
        {
            Line("  This is not the driver's whole decision: it leaves out the drafting task's rule of exactly one definition file.");
        }

        if (explanation.Writing.Plan is not null)
        {
            Line("  This is not the driver's whole decision: the plan's document is judged by its path only, not by what a change says.");
        }
    }

    private void Unknown(SavedTask task, StepExplanation explanation, string? unread, string? unasked)
    {
        Heading("Unknown");
        // A workflow the Desk assembled had no source to lose, which the records say.
        var assembled = task.Workflow.Assembled;
        foreach (var gap in explanation.Unknown.Where(u => !(assembled && u.Fact == Fact.SourceWorkflow)))
        {
            var start = gap.Seq is { } seq ? $" (start at sequence {seq})" : "";
            Line($"{Named(gap.Fact)}{start}: {gap.Missing}");
        }

        if (task.Info is null)
        {
            Line("Task metadata: the folder has no task.json, so the task's address and provider are unknown.");
        }

        if (unread is not null)
        {
            Line($"Today's configuration: {unread}");
        }

        if (unasked is not null)
        {
            Line($"Today's provider: {unasked}");
        }
    }

    private static string Listed(IReadOnlyList<string> items) => string.Join(", ", items);

    private static string Rights(IReadOnlyList<StepRight> rights) =>
        rights.Count == 0
            ? "none"
            : string.Join(", ", rights.Select(r => r.Any ? $"{r.Name} (any host)" : r.Hosts is { } hosts ? $"{r.Name} (hosts: {Listed(hosts)})" : r.Name));

    private static string Count(int count, string what) => $"{count} {what}{(count == 1 ? "" : "s")}";

    private static string Time(DateTimeOffset at) => $"{at.ToUniversalTime():yyyy-MM-dd HH:mm}Z";

    private static string From(FactSource source) =>
        source.Event is null
            ? $"[{source.File}]"
            : $"[{source.File} {source.Event}, sequence {source.Seq}{(source.Attempt is { } attempt ? $", attempt {attempt}" : "")}]";

    private static string Of(TodaysInput input) => input == TodaysInput.Build ? "this build" : "this repository";

    /// <summary>An enum's name in words: <c>RoleMark</c> as "Role mark".</summary>
    private static string Named(Enum value)
    {
        var name = value.ToString();
        return string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? $" {char.ToLowerInvariant(c)}" : c.ToString()));
    }
}
