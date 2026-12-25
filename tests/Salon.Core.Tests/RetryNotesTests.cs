using Salon.Core;

namespace Salon.Core.Tests;

public class RetryNotesTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["src/**"] };

    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Model = "verifier", Verifies = ["implement"] };

    private static readonly DateTimeOffset At = new(2026, 12, 17, 15, 29, 0, TimeSpan.Zero);

    // The part of the rule that tells a reader which of two contradicting notes holds.
    private const string Rule = "A later note replaces what it contradicts in an earlier one";

    private static TaskState State(params TaskEvent[] events)
    {
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "abc", TaskBranch = "salon/r", Description = "d" }, .. events];
        return TaskState.Fold(all.Select((e, i) => e with { Seq = i + 1 }));
    }

    private static StepFinished Done(string step) => new() { StepId = step, Attempt = 1, Succeeded = true, Result = "ok" };

    private static GateSentBack SentBack(string note, int minutes, string to = "implement") =>
        new() { StepId = "approve", BackTo = to, Note = note, At = At.AddMinutes(minutes) };

    private static string Author(TaskState state) => PromptBuilder.Build(Implement, 3, state, []);

    private static string Reviewer(TaskState state) => PromptBuilder.Build(Review, 3, state, [], "change.diff");

    [Fact]
    public void An_author_and_a_reviewer_are_both_shown_which_of_two_contradicting_notes_holds()
    {
        var state = State(
            Done("implement"), SentBack("capitalise the file name", 0),
            Done("implement"), SentBack("keep the file name in lowercase", 4));

        var author = Author(state);
        var reviewer = Reviewer(state);

        Assert.Contains(Rule, author);
        Assert.Contains(Rule, reviewer);
        // The author has been told the latest note already, as why it runs again, and the reviewer has not.
        Assert.Contains("2026-12-17, the latest note: the note above", author);
        Assert.Contains("2026-12-17, the latest note:\n\n~~~\nkeep the file name in lowercase\n~~~\n", reviewer);
        foreach (var prompt in new[] { author, reviewer })
        {
            Assert.Contains("2026-12-17:\n\n~~~\ncapitalise the file name\n~~~\n", prompt);
        }
    }

    [Fact]
    public void The_latest_note_is_the_latest_of_those_the_prompt_shows()
    {
        var state = State(
            SentBack("first", 0), SentBack("second", 1), SentBack("for the reviewer", 2, to: "review"),
            Done("implement"));

        Assert.Contains("the latest note:\n\n~~~\nsecond\n~~~", Author(state));
        Assert.Contains("the latest note: the note above", Reviewer(state));
    }

    [Fact]
    public void A_note_given_again_is_the_latest_one()
    {
        var state = State(SentBack("tabs", 0), SentBack("spaces", 1), SentBack("tabs", 2), Done("implement"));

        Assert.Contains("the latest note:\n\n~~~\ntabs\n~~~", Author(state));
    }

    [Fact]
    public void A_single_note_is_not_marked_as_the_latest()
    {
        var state = State(SentBack("tidy it", 0), Done("implement"));

        foreach (var prompt in new[] { Author(state), Reviewer(state) })
        {
            Assert.Contains("2026-12-17:\n\n~~~\ntidy it\n~~~\n", prompt);
            Assert.DoesNotContain("the latest note", prompt);
        }
    }
}
