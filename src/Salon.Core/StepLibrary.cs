namespace Salon.Core;

/// <summary>A step as salon defines it: what kind it is and what its agent is told. A workflow that is assembled names these and sets neither.</summary>
/// <param name="Title">The one word the page shows for it. Null where it has no agent.</param>
/// <param name="What">One line for whoever assembles a workflow, on when the step fits.</param>
/// <param name="Assembles">Whether an assembled workflow may name it. The <c>plan</c> workflow's own steps are named only by it.</param>
public sealed record LibraryStep(string Name, StepKind Kind, string Role, string? Title, string What, bool Assembles = true);

public static class StepLibrary
{
    public static IReadOnlyList<LibraryStep> Steps { get; } =
    [
        new("implement", StepKind.Author, "Implement the task. Test only what a user could meet broken; write no test that only repeats the code.", "Implementer",
            "An author that changes code."),
        new("implement-contained", StepKind.Author, "Implement the task. This workflow is for changes with no effect beyond the task itself. End with a short account of what you changed and why nothing else is affected. Test only what a user could meet broken; write no test that only repeats the code.", "Implementer",
            "An author for a change with no effect beyond the task itself; it ends with an account that `confirm` reads."),
        new("write", StepKind.Author, "Write or change the documentation the task asks for. Read the code and the other documents first, and say nothing they do not bear out. Change no code.", "Writer",
            "An author that changes documentation and no code."),
        new("check", StepKind.Check, "", null,
            "Salon runs the repository's checks itself. No agent."),
        new("review", StepKind.Verify, "Review the change against the task. Succeed only if it is correct and complete. A new test that would pass whatever the change did, or that only repeats the code, is a finding, as the project's own rule on tests, where it has one, says.", "Reviewer",
            "A reviewer of a change to code."),
        new("review-docs", StepKind.Verify, "Review the change against the task, and against the code and the other documents. Succeed only if it is correct, complete and agrees with them.", "Reviewer",
            "A reviewer of a change to documentation."),
        new("confirm", StepKind.Verify, "Confirm that the change does what the task asks and has no effect beyond it. The author's account is below; hold it against the diff. Fail if the change could alter any behaviour the task did not ask for, or if the account does not match the diff.", "Verifier",
            "A short confirmation of an `implement-contained` step, given that step as an input."),
        new("approve", StepKind.HumanGate, "", null,
            "A gate the user decides."),
        new("plan", StepKind.Author, Texts.Fill("plan", new Dictionary<string, string>
        {
            ["briefRule"] = Texts.Template("brief-rule"),
            ["longestReason"] = $"{CannotDo.LongestReason}",
        }), "Planner",
            "The author of the `plan` workflow, which writes a plan.", Assembles: false),
        new("review-plan", StepKind.Verify, Texts.Template("review-plan"), "Reviewer",
            "The reviewer of the `plan` workflow.", Assembles: false),
    ];

    /// <summary>The steps an assembled workflow may name.</summary>
    public static IEnumerable<LibraryStep> ForAssembly => Steps.Where(s => s.Assembles);

    public static LibraryStep? Find(string name) => Steps.FirstOrDefault(s => s.Name == name);
}
