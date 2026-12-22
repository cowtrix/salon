using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DeskForkDraftTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static ConversationState State(NoteDesk desk) => ConversationHost.Read(desk.Folder);

    private static async Task GateTask(NoteDesk desk) =>
        Assert.Equal(TaskOutcome.AwaitingGate, (await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t" })).Outcome);

    private static string Options(string act, string target, string text) =>
        System.Text.Json.JsonSerializer.Serialize(new object[]
        {
            new { label = "one", leadsTo = "x", costToUndo = "none", draft = new { act, target, text } },
            new { label = "two", leadsTo = "y", costToUndo = "none" },
        });

    private static Task<ToolCallResult> Put(NoteDesk desk, string act, string target, string text) =>
        desk.Result(Questions.Choose, "Which?", Options(act, target, text), "", "", "");

    private static (bool Done, string Message) Answer(NoteDesk desk, string? option, string? words) =>
        ForkAnswers.Record(desk.Host, desk.Room.Settings, State(desk).Forks.Single().Put.Id, option, words, ConversationState.Human);

    [Fact]
    public async Task An_options_draft_is_not_live_while_the_fork_is_open_and_keeps_the_subject_taken_when_it_was_put()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var put = await Put(desk, "send_back", "TST-TK-1", "Add a test.");

        var opened = desk.Repo.Events("t").OfType<GateOpened>().Single();
        var draft = Assert.Single(State(desk).Forks).Put.Options[0].Draft!;
        Assert.False(put.Refused, put.Text);
        Assert.Empty(State(desk).Drafts);
        Assert.Contains($"record {opened.Seq}", draft.Subject, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Taking_the_option_makes_its_draft_live_and_replaces_the_live_draft_for_the_same_target_and_act()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);
        await desk.Result(Desk.DraftAct, "send_back", "t", "earlier");
        await Put(desk, "send_back", "TST-TK-1", "from the option");
        var offered = State(desk).Forks.Single().Put.Options[0].Draft!;

        Assert.True(Answer(desk, "a", null).Done);

        var drafts = State(desk).Drafts;
        Assert.Equal(["earlier:True", "from the option:False"], drafts.Select(d => $"{d.Made.Text}:{d.Replaced}"));
        Assert.Equal((offered.Id, offered.Subject, "TST-TK-1"), (drafts[1].Made.Id, drafts[1].Made.Subject, drafts[1].Made.Target));
        Assert.Equal(GateSources.CheckoutOf(desk.Repo.Root), drafts[1].Made.Checkout);
        Assert.Equal(2, drafts.Select(d => d.Made.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("b", null)]
    [InlineData(null, "Neither.")]
    public async Task An_answer_in_words_alone_or_another_option_opens_no_draft(string? option, string? words)
    {
        using var desk = new NoteDesk();
        await GateTask(desk);
        await Put(desk, "send_back", "TST-TK-1", "from the option");

        Assert.True(Answer(desk, option, words).Done);

        Assert.Empty(State(desk).Drafts);
    }

    [Theory]
    [InlineData("decline", "TST-TK-1", "words")]
    [InlineData("approve", "TST-TK-1", "words")]
    [InlineData("send_back", "TST-TK-1", " ")]
    [InlineData("send_back", "OTH-TK-1", "words")]
    [InlineData("send_back", "TST-TK-9", "words")]
    [InlineData("retry_with_note", "TST-TK-1", "words")]
    [InlineData("message", "nobody", "words")]
    public async Task An_option_draft_that_draft_act_refuses_refuses_the_whole_fork(string act, string target, string text)
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var alone = await desk.Result(Desk.DraftAct, act, target, text);
        var fork = await Put(desk, act, target, text);

        Assert.True(alone.Refused);
        Assert.True(fork.Refused, fork.Text);
        Assert.Empty(State(desk).Forks);
    }

    [Fact]
    public async Task An_option_draft_over_the_limit_refuses_the_fork()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var fork = await Put(desk, "send_back", "TST-TK-1", new string('x', DraftActs.TextLimit + 1));

        Assert.True(fork.Refused);
        Assert.Empty(State(desk).Forks);
    }

    [Fact]
    public void A_fork_a_specialist_or_a_planning_task_puts_refuses_an_option_with_a_draft()
    {
        var options = Options("send_back", "TST-TK-1", "words");

        // Both put their forks through Questions.Fork, which allows a draft only where the Desk says it does.
        var (taken, refusal) = Questions.Fork("Which?", options, null, "", "");
        var (desks, _) = Questions.Fork("Which?", options, null, "", "", mayDraft: true);

        Assert.Null(taken);
        Assert.Contains("draft", refusal, StringComparison.Ordinal);
        Assert.NotNull(desks);
    }
}
