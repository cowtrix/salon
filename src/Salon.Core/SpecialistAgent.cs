namespace Salon.Core;

/// <summary>The agent of one Specialist: what it is told it is, and which plans hold its work. No I/O.</summary>
public static class SpecialistAgent
{
    /// <summary>What a plan's line begins with to say that the plan holds a Specialist's work: <c>Specialist: Migration</c>.</summary>
    public const string PlanLine = "Specialist:";

    /// <summary>Starts a task of its own, once for each key.</summary>
    public const string StartTask = "start_task";

    /// <summary>Lists its own tasks and where each stands.</summary>
    public const string OwnTasks = "own_tasks";

    /// <summary>Takes back a question or choice put to the person that is not yet answered.</summary>
    public const string Withdraw = "withdraw";

    /// <summary>Puts a task of the planning workflow to the person, to approve, change or turn down. It is the only workflow a Specialist proposes.</summary>
    public const string ProposePlan = "propose_plan";

    /// <summary>The workflow a Specialist may propose.</summary>
    public const string PlanWorkflow = "plan";

    public static IReadOnlyList<string> Tools { get; } = [Desk.Note, SpecialistListening.Tool, StartTask, OwnTasks, Owner.RetryTask, Escalations.Tool, Questions.Ask, Questions.Choose, Withdraw, ProposePlan];

    /// <summary>The brief with the line that makes the plan it writes the Specialist's, added where the brief has none.</summary>
    public static string WithLine(string brief, string name) =>
        Holds(brief, name) ? brief : $"{brief.TrimEnd()}\n\nWrite this line in the plan's document, on a line of its own:\n\n{PlanLine} {name}";

    public static bool Holds(string plan, string name) =>
        plan.ReplaceLineEndings("\n").Split('\n').Any(line =>
            line.StartsWith(PlanLine, StringComparison.OrdinalIgnoreCase)
            && string.Equals(line[PlanLine.Length..].Trim().TrimEnd('.'), name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The standing text of a session, which is all a session that begins again has besides the conversation's log.</summary>
    /// <param name="folder">The checkout the agent reads.</param>
    /// <param name="grant">What the Specialist may do now, with the objective the person accepted.</param>
    /// <param name="plans">The paths of the plans that hold its work.</param>
    /// <param name="notes">Its notes already rendered, or empty for none.</param>
    /// <param name="listeners">The listeners in effect on this machine.</param>
    public static string Standing(string repository, string folder, Specialist grant, IReadOnlyList<ListenerRule> listeners, IReadOnlyList<string> plans, string notes)
    {
        var definition = grant.Definition;
        return Texts.Fill("specialist", new Dictionary<string, string>
        {
            ["name"] = definition.Name,
            ["repository"] = repository,
            ["folder"] = folder,
            ["goal"] = definition.Goal,
            ["progress"] = definition.Progress,
            ["sources"] = Listed(definition.Sources),
            ["territory"] = $"{definition.Territory}: {Listed(grant.Writes)}",
            ["workflows"] = Listed(definition.Workflows),
            ["rights"] = definition.Rights.Count == 0 ? "none" : string.Join(", ", definition.Rights.Select(Right)),
            ["cap"] = definition.Cap.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["listeners"] = string.Join('\n', listeners.Select(SpecialistListening.Line)),
            ["listenersTool"] = SpecialistListening.Tool,
            ["startTool"] = StartTask,
            ["ownTool"] = OwnTasks,
            ["askTool"] = Questions.Ask,
            ["chooseTool"] = Questions.Choose,
            ["withdrawTool"] = Withdraw,
            ["proposeTool"] = ProposePlan,
            ["plans"] = plans.Count == 0
                ? "No committed plan has your line yet."
                : $"The committed plans with your line are:\n\n{string.Join('\n', plans.Select(p => $"- `{p}`"))}",
            ["notes"] = notes.Length == 0 ? "You have no notes yet." : notes,
        });
    }

    private static string Listed(IReadOnlyList<string> values) =>
        values.Count == 0 ? "none" : string.Join(", ", values.Select(v => $"`{v}`"));

    private static string Right(StepRight right) =>
        right.Any ? $"{right.Name} (any host)" : right.Hosts is { Count: > 0 } hosts ? $"{right.Name} ({string.Join(", ", hosts)})" : right.Name;
}
