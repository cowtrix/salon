using System.Text;

namespace Salon.Core;

/// <summary>What a step is told before its role: the goal, its place, its workflow and how it works.</summary>
public static class StepStanding
{
    /// <param name="workflow">The workflow as the task runs it, a plan's task's without its last gate.</param>
    /// <param name="inWorktree">Whether the step's folder is a copy salon made for it.</param>
    /// <param name="config">Gives each check its command. Null names the checks alone.</param>
    public static string Of(Step step, TaskState state, Workflow workflow, bool inWorktree, SalonConfig? config) =>
        Texts.Fill("step", new Dictionary<string, string>
        {
            ["step"] = step.Id,
            ["task"] = state.Address ?? state.TaskId ?? "",
            ["place"] = Place(state),
            ["workflow"] = workflow.Id,
            ["steps"] = Steps(workflow, step.Id, config),
            ["worktree"] = inWorktree ? Texts.Template("step-worktree") + " " : "",
        });

    private static string Place(TaskState state) => state switch
    {
        { Plan: { } plan } when state.Mend is not null || state.PlanSteps.Count == 0 => Texts.Fill("step-place-mend", new Dictionary<string, string> { ["plan"] = plan }),
        { Plan: { } plan } => Texts.Fill("step-place-plan", new Dictionary<string, string>
        {
            ["steps"] = BuiltSteps(state),
            ["plan"] = plan,
        }),
        { PlanSteps: [var first, ..] } when Addresses.ParseStep(first) is { } step => $"{Who(state).TrimEnd()} " + Texts.Fill("step-place-builds", new Dictionary<string, string>
        {
            ["steps"] = BuiltSteps(state),
            ["plan"] = step.Plan.ToString(),
        }),
        _ => Who(state),
    };

    /// <summary>The plan steps the task builds, as "step `SAL-PL-1c`" or "steps `SAL-PL-1c` and `SAL-PL-1d`".</summary>
    public static string BuiltSteps(TaskState state) =>
        (state.PlanSteps.Count == 1 ? "step " : "steps ") + And(state.PlanSteps.Select(s => $"`{s}`"));

    /// <summary>The plan whose steps the task builds, approved or not; null where it builds none, and for a mend.</summary>
    public static string? BuiltPlan(TaskState state) =>
        state.Mend is not null || state.PlanSteps is not [var first, ..] ? null : state.Plan ?? Addresses.ParseStep(first)?.Plan.ToString();

    private static string Who(TaskState state) => Texts.Template(state.DispatchedBy == Desk.Dispatcher ? "step-place-desk" : "step-place-user");

    private static string Steps(Workflow workflow, string own, SalonConfig? config)
    {
        var sb = new StringBuilder();
        foreach (var step in workflow.Steps)
        {
            sb.Append($"- `{step.Id}`: {What(step, config)}{(step.Id == own ? " (you)" : "")}\n");
        }

        foreach (var loop in workflow.Loops)
        {
            sb.Append($"If `{loop.From}` fails, the task goes back to `{loop.BackTo}`, at most {(loop.Limit == 1 ? "once" : $"{loop.Limit} times")}.\n");
        }

        return sb.ToString().TrimEnd('\n');
    }

    private static string What(Step step, SalonConfig? config) => step.Kind switch
    {
        StepKind.Author => step.WriteScope.Count > 0 ? "an author, which changes files" : "an author, which changes no file",
        StepKind.Verify => step.Verifies.Count > 0 ? $"a reviewer of {And(step.Verifies.Select(v => $"`{v}`"))}" : "a reviewer",
        StepKind.Check => $"salon runs the check{(step.Checks.Count == 1 ? "" : "s")} {And(step.Checks.Select(c => Check(c, config)))}",
        _ => step.GoesToDesk ? "the Desk is given a turn, and the user decides" : "the user decides",
    };

    private static string Check(string name, SalonConfig? config) =>
        name == Plans.CheckName ? $"`{name}`, salon's own check of the plans"
        : config?.Checks.GetValueOrDefault(name) is { } command ? $"`{name}` (`{command}`)"
        : $"`{name}`";

    private static string And(IEnumerable<string> items) => items.ToList() switch
    {
        [] => "",
        [var one] => one,
        var many => $"{string.Join(", ", many.SkipLast(1))} and {many[^1]}",
    };
}
