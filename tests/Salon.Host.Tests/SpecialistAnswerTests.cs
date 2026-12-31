using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>Answering a Specialist's question or fork from the bar, as the page's command does it.</summary>
public sealed class SpecialistAnswerTests : IDisposable
{
    private const string Key = "repo";
    private const string Name = "migration";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = TempFolder.Make();
    private readonly MachineCommands _commands;
    private readonly ConversationSettings _settings;

    public SpecialistAnswerTests()
    {
        _repo.ConfigureUserName("test");
        var list = new FixedRepositories(new ListedRepository(Key, _repo.Root));
        // The name of no program means that no turn starts: the launcher refuses and the answer is still kept.
        _commands = new MachineCommands(list, null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), TestEngine.Of<DeskRoomFactory>(_repo.Source), TestEngine.Of<SpecialistRoomFactory>(_repo.Source), TestEngine.Of<SpendingLimitFactory>(_repo.Source), "no-such-salon", [], archive: null, dataFolder: _home, new PauseFile(_home), TimeProvider.System);
        _settings = new ConversationSettings(SpecialistRoom.Folder(_home, Key, Name), _repo.Root, "m", "s");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(_settings, new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] });
        host.Record(_settings, new ForkPut { Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")] });
    }

    public void Dispose()
    {
        _repo.Dispose();
        TempFolder.Remove(_home);
    }

    private static string Node => WorldView.SpecialistNodeId(Key, Name);

    [Fact]
    public async Task A_question_and_a_fork_of_a_specialist_are_answered_from_the_bar_and_told_to_it_as_the_persons_word()
    {
        var question = await _commands.AnswerAsync(Node, "SAL-PR-1", null, "Postgres.");
        var fork = await _commands.AnswerAsync(Node, "SAL-PR-2", "b", null);

        Assert.True(question.Done, question.Message);
        Assert.True(fork.Done, fork.Message);
        Assert.Contains("not taken its turn", question.Message);
        Assert.Contains("not taken its turn", fork.Message);
        var state = ConversationHost.Read(_settings.Directory);
        Assert.All(state.Forks, f => Assert.NotNull(f.Answer));
        Assert.Equal(2, state.Pending.Count(l => l.From == ConversationState.Human));
    }

    [Fact]
    public async Task A_specialists_question_dismissed_from_the_bar_and_a_released_fork_ask_for_no_turn()
    {
        new ConversationHost(provider: null, TimeProvider.System).Record(_settings, new ForkPut { Id = "SAL-PR-5", Fork = "Move it first?", Options = [], Holds = ["TST-PL-1"] });
        await _commands.AnswerAsync(Node, "SAL-PR-5", null, "Yes.");

        var released = await _commands.AnswerAsync(Node, "SAL-PR-5", Widgets.Release, null);
        var dismissed = await _commands.AnswerAsync(Node, "SAL-PR-1", Widgets.Dismiss, null);

        // A turn asked for here would be reported as not taken.
        Assert.True(released.Done, released.Message);
        Assert.True(dismissed.Done, dismissed.Message);
        Assert.DoesNotContain("not taken its turn", released.Message + dismissed.Message);
    }

    [Fact]
    public async Task A_plan_proposal_of_a_specialist_declined_from_the_bar_is_told_to_it_and_one_approved_where_nothing_can_start_stays_open()
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(_settings, new TaskProposed { Id = "SAL-PR-3", Name = "Move", Description = "Move it.", Workflow = "plan" });
        host.Record(_settings, new TaskProposed { Id = "SAL-PR-4", Name = "Move more", Description = "Move more.", Workflow = "plan" });

        var approved = await _commands.AnswerAsync(Node, "SAL-PR-3", Widgets.Approve, null);
        var declined = await _commands.AnswerAsync(Node, "SAL-PR-4", Widgets.Decline, "Not now.");

        Assert.False(approved.Done);
        Assert.True(declined.Done, declined.Message);
        var proposals = ConversationHost.Read(_settings.Directory).Proposals;
        Assert.True(proposals.Single(p => p.Asked.Id == "SAL-PR-3").Open);
        Assert.False(proposals.Single(p => p.Asked.Id == "SAL-PR-4").Open);
        Assert.Contains(ConversationHost.Read(_settings.Directory).Pending, l => l.Text.Contains("Not now.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_answer_to_a_question_already_answered_or_to_a_node_that_is_no_specialist_is_refused()
    {
        Assert.True((await _commands.AnswerAsync(Node, "SAL-PR-2", "a", null)).Done);

        Assert.False((await _commands.AnswerAsync(Node, "SAL-PR-2", "b", null)).Done);
        Assert.False((await _commands.AnswerAsync(Node, "SAL-PR-9", null, "x")).Done);
        Assert.False((await _commands.AnswerAsync(Key + "/@specialist", "SAL-PR-1", null, "x")).Done);
    }
}
