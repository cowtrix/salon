using Salon.SourceControl;

namespace Salon.Core.Tests;

public class CommitMessageTests
{
    private const string Title = "Add budget beside what is used";

    private static Address Task(long number) => new("SAL", Addresses.Task, number);

    private static Address Plan(long number) => new("SAL", Addresses.Plan, number);

    private static StepAddress Step(long plan, string letter) => new(Plan(plan), letter);

    private static string FirstLine(CommitMessage message, CommitBy by = CommitBy.Salon) => CommitRenderer.Render(message, by).Split('\n')[0];

    private static string Refusal(CommitMessage message, CommitBy by = CommitBy.Salon)
    {
        var refusal = Assert.Throws<CommitMessageException>(() => message.Check(by)).Message;
        Assert.Equal(refusal, Assert.Throws<CommitMessageException>(() => CommitRenderer.Render(message, by)).Message);
        return refusal;
    }

    private static CommitMessage Docs(string line = "Say how commits are written") => new(CommitKind.Docs, line);

    private static CommitMessage Merge() => new(CommitKind.Merge, "into sal/pl-9") { Task = Task(136) };

    private static CommitMessage Implement() => new(CommitKind.Implement, Title) { Task = Task(136), Attempt = 1 };

    [Fact]
    public void An_authors_whole_message_is_the_line_the_body_and_the_trailers()
    {
        var message = Implement() with { Steps = [Step(9, "e")], Body = "The page shows the budget.\r\n\r\nA second paragraph.\n" };

        Assert.Equal(
            "[SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used\n\n"
            + "The page shows the budget.\n\nA second paragraph.\n\n"
            + "Salon-Task: SAL-TK-136\nSalon-Step: SAL-PL-9e\nSalon-Kind: implement\nSalon-Attempt: 1",
            CommitRenderer.Render(message, CommitBy.Salon));
    }

    [Fact]
    public void The_persons_examples_are_rendered_as_written()
    {
        Assert.Equal("[SAL-PL-9 take-in] main at 37fec8a", FirstLine(new(CommitKind.TakeIn, "main at 37fec8a") { Plan = Plan(9) }));
        Assert.Equal("[SAL-TK-136 merge] into sal/pl-9", FirstLine(Merge()));
        Assert.Equal("[SAL-PL-9 tick] SAL-PL-9e by SAL-TK-136", FirstLine(new(CommitKind.Tick, "SAL-PL-9e by SAL-TK-136") { Plan = Plan(9) }));
        Assert.Equal("[SAL-PL-10 land] gate d", FirstLine(new(CommitKind.Land, "gate d") { Plan = Plan(10) }));
        Assert.Equal("[SAL-TK-136 summary] Add budget beside what is used", FirstLine(new(CommitKind.Summary, Title) { Task = Task(136) }));
    }

    [Fact]
    public void A_message_with_no_task_address_leaves_the_task_out()
    {
        var message = new CommitMessage(CommitKind.Work, Title) { Steps = [Step(9, "e")], Attempt = 2 };

        Assert.Equal(
            "[SAL-PL-9e work·2] Add budget beside what is used\n\nSalon-Step: SAL-PL-9e\nSalon-Kind: work\nSalon-Attempt: 2",
            CommitRenderer.Render(message, CommitBy.Salon));
    }

    [Fact]
    public void A_task_of_no_plan_names_no_step()
    {
        var message = new CommitMessage(CommitKind.Plan, Title) { Task = Task(139), Attempt = 1, Body = "  \n" };

        Assert.Equal(
            "[SAL-TK-139 plan·1] Add budget beside what is used\n\nSalon-Task: SAL-TK-139\nSalon-Kind: plan\nSalon-Attempt: 1",
            CommitRenderer.Render(message, CommitBy.Salon));
    }

    [Fact]
    public void A_plan_and_each_step_stand_in_order_with_a_trailer_each()
    {
        var message = new CommitMessage(CommitKind.Change, Title) { Task = Task(1), Plan = Plan(2), Steps = [Step(3, "a"), Step(3, "b.1")] };

        Assert.Equal(
            "[SAL-TK-1 SAL-PL-2 SAL-PL-3a SAL-PL-3b.1 change] Add budget beside what is used\n\n"
            + "Salon-Task: SAL-TK-1\nSalon-Plan: SAL-PL-2\nSalon-Step: SAL-PL-3a\nSalon-Step: SAL-PL-3b.1\nSalon-Kind: change",
            CommitRenderer.Render(message, CommitBy.Salon));
    }

    [Fact]
    public void A_message_serving_nothing_is_its_kind_alone()
    {
        Assert.Equal("[docs] Say how commits are written\n\nSalon-Kind: docs", CommitRenderer.Render(Docs(), CommitBy.Hand));
        Assert.Equal("[plan] Say how commits are written", FirstLine(new(CommitKind.Plan, Docs().Line), CommitBy.Hand));
    }

    [Fact]
    public void Salons_kinds_and_the_kinds_by_hand_are_read_from_their_names()
    {
        Assert.Equal(
            "implement write plan work merge take-in up-to-date tick land summary outcome change begin-merge record address",
            string.Join(' ', CommitKinds.Of(CommitBy.Salon).Select(kind => kind.Name())));
        Assert.Equal("plan write-up docs fix change merge", string.Join(' ', CommitKinds.Of(CommitBy.Hand).Select(kind => kind.Name())));
        foreach (var by in new[] { CommitBy.Salon, CommitBy.Hand })
        {
            Assert.All(CommitKinds.Of(by), kind => Assert.Equal(kind, CommitKinds.Read(kind.Name(), by)));
        }
    }

    [Fact]
    public void A_name_of_no_kind_is_refused_with_the_kinds_and_an_example()
    {
        Assert.Equal(
            "`build` is not a kind of commit. Use one of plan, write-up, docs, fix, change, merge, "
            + "as in `salon commit docs --for SAL-PL-13 -m \"Say how commits are written\"`.",
            Assert.Throws<CommitMessageException>(() => CommitKinds.Read("build", CommitBy.Hand)).Message);
        Assert.StartsWith(
            "`docs` is not a kind of salon's commit. Use one of implement, write,",
            Assert.Throws<CommitMessageException>(() => CommitKinds.Read("docs", CommitBy.Salon)).Message);
    }

    [Fact]
    public void A_kind_outside_the_set_is_refused()
    {
        Assert.StartsWith("`docs` is not a kind of salon's commit.", Refusal(Docs()));
        Assert.StartsWith("`tick` is not a kind of commit.", Refusal(new(CommitKind.Tick, "gate d"), CommitBy.Hand));
        Assert.StartsWith("`99` is not a kind of commit.", Refusal(new((CommitKind)99, "gate d"), CommitBy.Hand));
    }

    [Theory]
    [InlineData("", "is empty")]
    [InlineData("   ", "is empty")]
    [InlineData("one\ntwo", "more than one line")]
    [InlineData("one\r", "more than one line")]
    [InlineData("[docs] Say it", "begins `[`")]
    [InlineData("salon: Say it", "begins `salon:`")]
    public void A_line_that_is_not_one_line_of_what_changed_is_refused(string line, string wrong)
    {
        var refusal = Refusal(Docs(line), CommitBy.Hand);

        Assert.Contains(wrong, refusal);
        Assert.Contains("as in `Say how commits are written`", refusal);
    }

    [Fact]
    public void A_line_may_be_72_characters_and_no_longer()
    {
        Docs(new string('x', 72)).Check(CommitBy.Hand);

        Assert.Contains("is 73 characters. Say it in at most 72", Refusal(Docs(new string('x', 73)), CommitBy.Hand));
    }

    [Fact]
    public void A_body_may_be_100_words_and_no_more()
    {
        string Words(int count) => string.Join('\n', Enumerable.Repeat("word", count));
        (Docs() with { Body = Words(100) }).Check(CommitBy.Hand);

        Assert.Equal("The body is 101 words. Say it in at most 100.", Refusal(Docs() with { Body = Words(101) }, CommitBy.Hand));
    }

    [Theory]
    [InlineData("Salon-Task: SAL-TK-1")]
    [InlineData("What changed.\r\nSalon-Kind: fix")]
    [InlineData("\nSalon-Attempt: 3")]
    public void A_line_of_the_body_that_reads_as_a_trailer_is_refused(string body) =>
        Assert.Contains("begins `Salon-`, which only the trailers do. Begin that line another way.", Refusal(Docs() with { Body = body }, CommitBy.Hand));

    [Theory]
    [InlineData(CommitKind.Implement)]
    [InlineData(CommitKind.Write)]
    [InlineData(CommitKind.Plan)]
    [InlineData(CommitKind.Work)]
    public void A_work_kind_of_salons_needs_an_attempt_from_1(CommitKind kind)
    {
        var work = new CommitMessage(kind, Title) { Task = Task(1) };
        Assert.Contains("needs its attempt. Give the number of the attempt, from 1.", Refusal(work));
        Assert.Equal("0 is not an attempt. Give the number of the attempt, from 1.", Refusal(work with { Attempt = 0 }));
        Assert.StartsWith("-1 is not an attempt.", Refusal(work with { Attempt = -1 }));
    }

    [Fact]
    public void A_plan_commit_of_salons_that_serves_no_task_needs_no_attempt() =>
        Assert.Equal("[SAL-PL-2 plan] " + Title, FirstLine(new(CommitKind.Plan, Title) { Plan = Plan(2) }));

    [Fact]
    public void An_attempt_on_any_other_kind_is_refused()
    {
        foreach (var kind in CommitKinds.Of(CommitBy.Salon).Skip(4))
        {
            Assert.Contains("has no attempt. Leave the attempt out", Refusal(new(kind, Title) { Attempt = 1 }));
        }
    }

    [Fact]
    public void A_commit_by_hand_never_has_an_attempt()
    {
        foreach (var kind in CommitKinds.Of(CommitBy.Hand))
        {
            Assert.Equal("A commit by hand has no attempt. Leave the attempt out.", Refusal(new(kind, Title) { Attempt = 1 }, CommitBy.Hand));
        }
    }

    [Fact]
    public void An_address_of_the_wrong_kind_is_refused()
    {
        Assert.Equal("`SAL-PL-1` is not a task's address. Name a task as in `SAL-TK-136`.", Refusal(Merge() with { Task = Plan(1) }));
        Assert.Equal("`SAL-TK-1` is not a plan's address. Name a plan as in `SAL-PL-13`.", Refusal(Merge() with { Plan = Task(1) }));
        Assert.Equal(
            "`SAL-TK-1` is not a plan's address. Name a step as in `SAL-PL-13a`.",
            Refusal(Merge() with { Steps = [new StepAddress(Task(1), "a")] }));
    }

    [Fact]
    public void A_plan_beside_its_own_step_is_refused() =>
        Assert.Equal(
            "`SAL-PL-9` is said twice, by the plan and by its step `SAL-PL-9e`. Name the step and leave the plan out.",
            Refusal(Implement() with { Plan = Plan(9), Steps = [Step(9, "e")] }));

    [Fact]
    public void Steps_of_two_plans_are_refused() =>
        Assert.Equal(
            "`SAL-PL-9e` and `SAL-PL-10a` are steps of two plans. Name steps of one plan.",
            Refusal(Implement() with { Steps = [Step(9, "e"), Step(10, "a")] }));

    [Fact]
    public void A_step_named_twice_is_refused() =>
        Assert.Equal("`SAL-PL-9e` is named twice. Name each step once.", Refusal(Implement() with { Steps = [Step(9, "e"), Step(9, "e")] }));
}
