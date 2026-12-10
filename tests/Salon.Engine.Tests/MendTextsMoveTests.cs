using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>Temporary: each mend's text filled from its template is the text the code built before.</summary>
public class MendTextsMoveTests
{
    private static readonly Address Plan = new("TST", "PL", 1);

    private static readonly PlanState State = PlanState.Initial with
    {
        Branch = "tst/pl-1",
        Into = "main",
        Tasks =
        [
            new PlanTask("addressed", "TST-TK-1", ["a"]),
            new PlanTask("unaddressed", "", ["b"]),
        ],
    };

    // A plan's state before approval names no branch.
    private static readonly PlanState[] States = [State, PlanState.Initial];

    [Theory]
    [InlineData("src/a.cs")]
    [InlineData("src/a.cs", "tests/b.cs", "docs/{{c}}.md")]
    public void A_conflicts_mend_is_told_the_same(params string[] paths)
    {
        var conflict = new BranchConflict("1111", "2222", paths);

        Assert.All(States, state => Assert.Equal(OldMendText(state, Plan, conflict), PlanScheduler.MendText(state, Plan, conflict)));
    }

    [Theory]
    [InlineData("0123456789abcdef", null, "")]
    [InlineData("0123456789ab", "error one", "")]
    [InlineData("012345", "error one", "printed\nlines\n")]
    [InlineData("", null, "{{printed}}\r\n")]
    public void A_checks_mend_is_told_the_same(string commit, string? errors, string output)
    {
        var failing = new BranchEscalation(commit, "addressed", "build", output) { Errors = errors };

        Assert.All(States, state => Assert.Equal(OldFixText(state, Plan, failing), PlanScheduler.FixText(state, Plan, failing)));
    }

    [Theory]
    [InlineData("Change it.")]
    [InlineData("")]
    [InlineData("  Two lines,\r\nwith {{braces}}.\n\n")]
    public void A_landings_mend_is_told_the_same(string note)
    {
        var revising = new LandingRevision("c", "1111", note, "someone");

        Assert.All(States, state => Assert.Equal(OldReviseText(state, Plan, revising), PlanScheduler.ReviseText(state, Plan, revising)));
    }

    [Theory]
    [InlineData("addressed", "Change it.")]
    [InlineData("unaddressed", "")]
    [InlineData("absent", "  Two lines,\r\nwith {{braces}}.\n\n")]
    public void A_sent_back_tasks_mend_is_told_the_same(string task, string note)
    {
        var sent = new TaskNote(task, note, "someone", 3);

        Assert.All(States, state => Assert.Equal(OldSentBackText(state, Plan, sent), PlanScheduler.SentBackText(state, Plan, sent)));
    }

    private static string OldMendText(PlanState state, Address plan, BranchConflict conflict) => $"""
        Mend the merge of {state.Into} into {state.Branch}, the branch of plan {plan}. The two changed the same lines of: {string.Join(", ", conflict.Paths)}.

        Your worktree holds the merge begun. Each of those files has both sides where they differ: the plan's side after a line that begins <<<<<<<, then a line =======, then the side of {state.Into}, ended by a line that begins >>>>>>>. Change each file so that it keeps what both sides meant and holds none of those lines. A file one side deleted has no such lines and is there as the other left it. Do not run git: the merge is finished when your changes are reviewed.
        """;

    private static string OldFixText(PlanState state, Address plan, BranchEscalation failing) => $"""
        Mend the branch of plan {plan}, {state.Branch}: its check `{failing.Check}` fails at {(failing.Commit.Length > 12 ? failing.Commit[..12] : failing.Commit)}. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.

        {FailedCheckText.ForMend(failing)}
        """;

    private static string OldReviseText(PlanState state, Address plan, LandingRevision revising) => $"""
        Mend the branch of plan {plan}, {state.Branch}. The user was shown what it holds at gate {revising.Gate} and sent it back with the note below. Your worktree is that branch as it stands. Change what the note asks, and nothing more.

        The user's note:

        {revising.Note}
        """;

    private static string OldSentBackText(PlanState state, Address plan, TaskNote note) => $"""
        Mend the branch of plan {plan}, {state.Branch}. The user sent back task {(state.Tasks.LastOrDefault(task => task.TaskId == note.TaskId) is { Address.Length: > 0 } task ? task.Address : note.TaskId)}, whose work is merged into that branch, with the note below. Your worktree is that branch as it stands. Change what the note asks, and nothing more.

        The user's note:

        {note.Note}
        """;
}
