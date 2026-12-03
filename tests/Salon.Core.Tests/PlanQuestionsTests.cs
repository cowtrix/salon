using Salon.Core;

namespace Salon.Core.Tests;

public class PlanQuestionsTests
{
    private static readonly Address Task = new("SAL", "TK", 7);
    private static readonly DateTimeOffset At = new(2026, 12, 4, 23, 30, 0, TimeSpan.FromHours(2));

    private static readonly IReadOnlyList<ForkOption> Two =
        [new("a", "One", "here", "little"), new("b", "As soon\nas made", "a commit for each reply", "much")];

    private static ChoicesOffered Offered(bool meanwhile = true, long seq = 61) =>
        new() { Seq = seq, At = At, StepId = "plan", Attempt = 1, Fork = "When?", Options = Two, Elevated = "b", Why = "sooner", ProceedsMeanwhile = meanwhile };

    private static QuestionAsked Asked(long seq = 61) => new() { Seq = seq, At = At, StepId = "plan", Attempt = 1, Question = "Who?", Blocks = "Step b" };

    private static QuestionReplied Reply(string text = "", string? option = "b") => new() { Question = 61, Text = text, Option = option, By = "sean", At = At };

    private static QuestionWithdrawn Withdrawn => new() { Question = 61, By = "sean", At = At };

    private static QuestionThread Thread(QuestionPut put, params QuestionReplied[] replies) => new(put, replies, null);

    private static QuestionThread Gone(QuestionPut put) => new(put, [], Withdrawn);

    private const string Entry =
        "- **Choice 61 of SAL-TK-7: when a reply is\n  recorded, e.g. early.** Written on\n  option b. Holds up SAL-PL-1c.\n";

    private const string Other = "- **Choice 61 of SAL-TK-6: another task's.** Written on option b. Holds up a.\n";

    private const string Plan = $"# A plan\n\n## Decided\n\n- 2026-12-04, the person: \"Yes\".\n\n## The author's choices\n\nWritten on option b.\n\n- **A choice.** Why.\n\n## Open\n\n{Entry}\n## Steps\n\n- [ ] [[a]] Do it.\n";

    private const string Recorded =
        "- **Choice 61 of SAL-TK-7: when a reply is recorded, e.g. early.** Option b (sean, 2026-12-04): \"As\n  soon as made\". Leads to: a commit for each reply\n";

    [Fact]
    public void Entries_are_read_from_the_three_sections_with_headings_that_break_over_lines()
    {
        var text = Plan.Replace("- 2026-12-04, the person: \"Yes\".\n", "- **Question 3 of SAL-TK-7: who? Or what.** sean: \"me\".\n") + "\n## Words\n\n" + Other;

        var entries = PlanQuestions.Read(text);

        Assert.Equal(
            [(3L, QuestionSection.Decided, "who? Or what"), (61L, QuestionSection.Open, "when a reply is recorded, e.g. early")],
            entries.Select(e => (e.Number, e.Section, e.Title)));
        Assert.All(entries, e => Assert.Equal(Task, e.Task));
        Assert.True(entries[1].WrittenOn("b"));
        Assert.False(entries[1].WrittenOn("a"));
    }

    [Theory]
    [InlineData("```")]
    [InlineData("~~~~")]
    public void An_entry_inside_a_fenced_block_is_not_read(string fence)
    {
        var text = $"## Open\n\n{fence}\n{Entry}## Decided\n{fence}\n";

        Assert.Empty(PlanQuestions.Read(text));
        Assert.Equal(text, PlanQuestions.Move(text, Task, Thread(Offered(), Reply())));
    }

    [Fact]
    public void A_bare_reply_taking_the_option_written_on_moves_the_entry_to_decided()
    {
        var moved = PlanQuestions.Move(Plan, Task, Thread(Offered(), Reply()));

        var expected = Plan.Replace($"{Entry}\n", "Nothing.\n\n").Replace("\"Yes\".\n", $"\"Yes\".\n{Recorded}");
        Assert.Equal(expected, moved);
        Assert.Equal(QuestionSection.Decided, Assert.Single(PlanQuestions.Read(moved)).Section);
    }

    [Fact]
    public void A_withdrawal_moves_the_entry_to_the_authors_choices()
    {
        var moved = PlanQuestions.Move(Plan, Task, Gone(Offered()));

        var expected = Plan.Replace($"{Entry}\n", "Nothing.\n\n").Replace(
            "- **A choice.** Why.\n",
            "- **A choice.** Why.\n- **Choice 61 of SAL-TK-7: when a reply is recorded, e.g. early.** Option b, as written; withdrawn\n  by sean, 2026-12-04.\n");
        Assert.Equal(expected, moved);
    }

    [Theory]
    [InlineData("", "a")]
    [InlineData("But later.", "b")]
    [InlineData("Neither.", null)]
    public void Any_other_reply_leaves_the_document_as_it_is(string text, string? option) =>
        Assert.Equal(Plan, PlanQuestions.Move(Plan, Task, Thread(Offered(), Reply(text, option))));

    [Fact]
    public void A_question_a_blocking_choice_and_an_unanswered_thread_leave_the_document_as_it_is()
    {
        Assert.Equal(Plan, PlanQuestions.Move(Plan, Task, Thread(Asked(), Reply("Me.", null))));
        Assert.Equal(Plan, PlanQuestions.Move(Plan, Task, Thread(Offered(meanwhile: false), Reply())));
        Assert.Equal(Plan, PlanQuestions.Move(Plan, Task, Gone(Offered(meanwhile: false))));
        Assert.Equal(Plan, PlanQuestions.Move(Plan, Task, Thread(Offered())));
    }

    [Theory]
    [InlineData(Other)]
    [InlineData("- **Choice 62 of SAL-TK-7: another number.** Written on option b. Holds up a.\n")]
    [InlineData("- **Choice 61 of SAL-TK-7: another letter.** Written on option a. Holds up a.\n")]
    [InlineData("- **Choice 61 of SAL-TK-7: blocking.** Holds up a.\n")]
    [InlineData("Nothing.\n")]
    public void Open_with_no_entry_for_the_thread_saying_the_option_leaves_the_document_as_it_is(string open)
    {
        var text = Plan.Replace(Entry, open);

        Assert.Equal(text, PlanQuestions.Move(text, Task, Thread(Offered(), Reply())));
    }

    [Theory]
    [InlineData(Other)]
    [InlineData("Only what is undecided.\n")]
    [InlineData("1. An older question.\n")]
    public void Open_keeps_its_other_text_and_does_not_read_nothing(string other)
    {
        var text = Plan.Replace(Entry, $"{other}\n{Entry}");

        var moved = PlanQuestions.Move(text, Task, Thread(Offered(), Reply()));

        Assert.Contains($"## Open\n\n{other}\n## Steps", moved, StringComparison.Ordinal);
        Assert.DoesNotContain("Nothing.", moved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_section_the_document_lacks_is_made_before_open()
    {
        var text = $"# A plan\n\n## Open\n\n{Entry}";

        var moved = PlanQuestions.Move(text, Task, Thread(Offered(), Reply()));

        Assert.Equal($"# A plan\n\n## Decided\n\n{Recorded}\n## Open\n\nNothing.\n", moved);
    }

    [Fact]
    public void A_section_that_reads_nothing_holds_the_entry_instead()
    {
        var text = $"## Decided\n\nNothing.\n## Open\n\n{Entry}";

        Assert.Equal($"## Decided\n\n{Recorded}\n## Open\n\nNothing.\n", PlanQuestions.Move(text, Task, Thread(Offered(), Reply())));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Line_endings_are_kept(bool ended)
    {
        var unix = $"## Decided\n\n## Open\n\n{Entry}\n## Steps\n\nLast.{(ended ? "\n" : "")}";

        var moved = PlanQuestions.Move(unix.ReplaceLineEndings("\r\n"), Task, Thread(Offered(), Reply()));

        Assert.Equal($"## Decided\n\n{Recorded}\n## Open\n\nNothing.\n\n## Steps\n\nLast.{(ended ? "\n" : "")}".ReplaceLineEndings("\r\n"), moved);
    }

    [Fact]
    public void A_text_from_the_log_with_lines_of_its_own_reads_back_as_one_entry()
    {
        var leads = $"{new string('x', 90)}\n\n## Steps\n```\n- [ ] [[z]] no\n{new string('y', 95)} ~~~ more";
        var put = Offered() with { Options = [new("b", "Two", leads, "much")] };

        var moved = PlanQuestions.Move(Plan, Task, Thread(put, Reply()));

        var entry = Assert.Single(PlanQuestions.Read(moved));
        Assert.EndsWith($"{new string('y', 95)} ~~~ more", entry.Said, StringComparison.Ordinal);
        var read = Plans.Read(new Address("SAL", "PL", 1), moved);
        Assert.Equal(["a"], read.Steps.Select(s => s.Letter));
        Assert.Empty(read.Problems);
    }

    [Fact]
    public void An_answered_question_under_open_and_not_under_decided_is_refused_twice()
    {
        var refusals = PlanQuestions.Refusals(Plan, Task, [Thread(Offered(), Reply())]);

        var line = "- **Choice 61 of SAL-TK-7: when a reply is recorded, e.g. early.** Option b (sean, 2026-12-04): \"As soon as made\". Leads to: a commit for each reply";
        Assert.Equal(2, refusals.Count);
        Assert.All(refusals, r => Assert.StartsWith("Question 61 of SAL-TK-7", r, StringComparison.Ordinal));
        Assert.All(refusals, r => Assert.EndsWith(line, r, StringComparison.Ordinal));
        Assert.Contains("has an entry under \"Open\"", refusals[0], StringComparison.Ordinal);
        Assert.Contains("no entry under \"Decided\"", refusals[1], StringComparison.Ordinal);
    }

    [Fact]
    public void An_answered_question_with_no_entry_under_decided_is_given_the_line_with_the_persons_words()
    {
        var refusal = Assert.Single(PlanQuestions.Refusals("## Open\n\nNothing.\n", Task, [Thread(Asked(), Reply("Me.\nOnly me.", null))]));

        Assert.EndsWith("Write there: - **Question 61 of SAL-TK-7: <title>.** (sean, 2026-12-04): \"Me. Only me.\"", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_withdrawn_choice_the_plan_was_written_on_is_refused_while_under_open()
    {
        var refusal = Assert.Single(PlanQuestions.Refusals(Plan, Task, [Gone(Offered())]));

        Assert.StartsWith("Question 61 of SAL-TK-7 is withdrawn", refusal, StringComparison.Ordinal);
        Assert.EndsWith("- **Choice 61 of SAL-TK-7: when a reply is recorded, e.g. early.** Option b, as written; withdrawn by sean, 2026-12-04.", refusal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Other)]
    [InlineData("- **Choice 61 of SAL-TK-7: another letter.** Written on option a. Holds up a.\n")]
    public void An_unanswered_choice_the_plan_was_written_on_needs_an_entry_under_open_saying_the_option(string open)
    {
        var refusal = Assert.Single(PlanQuestions.Refusals(Plan.Replace(Entry, open), Task, [Thread(Offered())]));

        Assert.StartsWith("Question 61 of SAL-TK-7 is unanswered", refusal, StringComparison.Ordinal);
        Assert.Contains("Write there: - **Choice 61 of SAL-TK-7: ", refusal, StringComparison.Ordinal);
        Assert.EndsWith(".** Written on option b. <what it holds up>", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_document_that_lists_the_questions_as_they_stand_is_not_refused()
    {
        var moved = PlanQuestions.Move(Plan, Task, Thread(Offered(), Reply()));

        Assert.Empty(PlanQuestions.Refusals(Plan, Task, [Thread(Offered()), Thread(Asked(62)), Gone(Offered(meanwhile: false, seq: 63)), Gone(Offered(seq: 64))]));
        Assert.Empty(PlanQuestions.Refusals(moved, Task, [Thread(Offered(), Reply())]));
        Assert.Empty(PlanQuestions.Refusals(PlanQuestions.Move(Plan, Task, Gone(Offered())), Task, [Gone(Offered())]));
    }
}
