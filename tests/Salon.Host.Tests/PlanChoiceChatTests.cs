using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>A plan's choice in its owner's conversation, and answering it there.</summary>
public sealed class PlanChoiceChatTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Key = "repo";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n"
        + "- [ ] [[e]] {after a; choice} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[c]] {after e} Paint.\n- [ ] [[b]] {after c; gate} Land.\n";

    private const string AtGate = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[n]] {at b; choice, unawaited} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[b]] {after a; gate} Land.\n";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = TempFolder.Make();
    private readonly FixedRepositories _list;

    public PlanChoiceChatTests()
    {
        _list = new FixedRepositories(new ListedRepository(Key, _repo.Root));
        _repo.ConfigureUserName("test");
    }

    private void Approve(string text)
    {
        _repo.Write(Document, text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private Salon.SourceControl.IRepository Source() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    public void Dispose()
    {
        _repo.Dispose();
        TempFolder.Remove(_home);
    }

    private static string Node => WorldView.PlanNodeId(Key, One);

    private Task<TaskResult> Start(string id, string step) =>
        _repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, Steps = [step] });

    private Conversation Conversation()
    {
        var tasks = _repo.Source.FeedOf(_list, dataFolder: _home);
        Until.True(
            () =>
            {
                tasks.Refresh();
                return tasks.Plans.Any(p => p.Repository == Key);
            },
            "the plan to be read");
        return new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source)).Conversation(Node)!;
    }

    private FreshCommands Chat()
    {
        var feed = _repo.Source.FeedOf(_list, dataFolder: _home);
        var machine = new MachineCommands(_list, null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), TestEngine.Of<DeskRoomFactory>(_repo.Source), TestEngine.Of<SpecialistRoomFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source), "no-such-salon", [], archive: null, dataFolder: _home, new PauseFile(_home), TimeProvider.System);
        var moves = new PlanMoves(_list, machine, _repo.Source, TestEngine.Of<PlanBranchesFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source),
            TestEngine.Of<PlanApprovals>(_repo.Source), TestEngine.Of<PlanMarksDone>(_repo.Source), TestEngine.Of<FollowUpMarks>(_repo.Source), TestEngine.Of<PlanLandings>(_repo.Source),
            TestEngine.Of<PlanChanges>(_repo.Source), TestEngine.Of<PlanBudgets>(_repo.Source), TestEngine.Of<PlanDeclines>(_repo.Source),
            _home, resources: null);
        return new FreshCommands(machine, feed, new WorkflowFeed(feed, machine), moves, desk: null);
    }

    [Fact]
    public async Task A_choice_asked_by_the_plan_waits_in_the_owners_conversation_and_answering_it_there_records_the_answer_and_closes_it()
    {
        Approve(Text);
        Assert.DoesNotContain(Conversation().Items, i => i.Widget is not null);
        await Start("t", "TST-PL-1a");

        var asked = Assert.Single(Conversation().OpenWidgets);
        Assert.Equal("TST-PL-1e", asked.Id);
        var item = Assert.Single(Conversation().Items, i => i.Id == "TST-PL-1e");
        Assert.Equal(("Choice e of TST-PL-1", null), (item.Belongs, item.Row));

        var outcome = await Chat().AnswerAsync(Node, asked.Id, "b", "a pale one");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Empty(Conversation().OpenWidgets);
        var chosen = Assert.IsType<ChooseWidget>(Assert.Single(Conversation().Items, i => i.Id == "TST-PL-1e").Widget);
        Assert.Equal((ChooseState.Chosen, "b"), (chosen.State, chosen.Taken));
    }

    [Fact]
    public async Task An_answer_from_the_conversation_is_what_salon_plan_show_prints_afterwards()
    {
        Approve(Text);
        await Start("t", "TST-PL-1a");
        Assert.True((await Chat().AnswerAsync(Node, "TST-PL-1e", "b", "a pale one")).Done);

        var shown = new StringWriter();
        TestEngine.PlanCheck(_repo.Root, shown, _repo.Source).Show("TST-PL-1", TestEngine.Counting(_repo.Root, _repo.Source), dataFolder: null);

        var text = shown.ToString();
        Assert.Contains("Choice TST-PL-1e", text);
        Assert.DoesNotContain("none yet", text);
        Assert.Contains("a pale one", text);
    }

    [Fact]
    public async Task A_choice_of_a_declined_plan_is_ended_and_not_open_and_keeps_its_answer()
    {
        Approve(Text);
        await Start("t", "TST-PL-1a");
        Assert.Contains(Conversation().OpenWidgets, w => w.Id == "TST-PL-1e");

        PlanDeclines.Decline(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), One, null, TimeProvider.System);

        var conversation = Conversation();
        Assert.Empty(conversation.OpenWidgets);
        Assert.Equal(ChooseState.Withdrawn, ((ChooseWidget)Assert.Single(conversation.Items, i => i.Id == "TST-PL-1e").Widget!).State);
        Assert.False((await Chat().AnswerAsync(Node, "TST-PL-1e", "a", null)).Done);
    }

    [Fact]
    public async Task A_choice_asked_at_a_gate_waits_in_the_owners_conversation_and_is_ended_with_its_answer_once_the_plan_has_landed()
    {
        Approve(AtGate);
        var scheduler = TestEngine.Of<PlanSchedulerFactory>(_repo.Source).For(_repo.Root, resources: null, dataFolder: null, root => TestEngine.Counting(root, _repo.Source));
        scheduler.AnswerChecks();
        await Start("t", "TST-PL-1a");
        scheduler.Next(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
        Assert.Null(await scheduler.CheckAsync(One));

        var asked = Assert.Single(Conversation().OpenWidgets);
        Assert.Equal("TST-PL-1n", asked.Id);
        var waiting = Assert.Single(Conversation().Items, i => i.Id == "TST-PL-1n");
        Assert.Equal(("Gate b of TST-PL-1", null), (waiting.Belongs, waiting.Row));
        Assert.True((await Chat().AnswerAsync(Node, asked.Id, "b", null)).Done);
        Assert.Empty(Conversation().OpenWidgets);

        PlanLandings.Approve(Source(), One, TimeProvider.System, _repo.Source);

        var conversation = Conversation();
        Assert.Empty(conversation.OpenWidgets);
        var ended = Assert.IsType<ChooseWidget>(Assert.Single(conversation.Items, i => i.Id == "TST-PL-1n").Widget);
        Assert.Equal((ChooseState.Chosen, "b"), (ended.State, ended.Taken));
    }

    [Fact]
    public async Task An_answer_from_the_conversation_is_refused_once_a_task_has_begun_on_a_step_that_waits_on_the_choice()
    {
        Approve(Text);
        await Start("t", "TST-PL-1a");
        Assert.True((await Chat().AnswerAsync(Node, "TST-PL-1e", "a", null)).Done);
        await Start("u", "TST-PL-1c");

        var outcome = await Chat().AnswerAsync(Node, "TST-PL-1e", "b", null);

        Assert.False(outcome.Done);
        Assert.Contains("has begun on a step that waits on TST-PL-1e", outcome.Message);
        Assert.Equal("a", ((ChooseWidget)Assert.Single(Conversation().Items, i => i.Id == "TST-PL-1e").Widget!).Taken);
    }
}
