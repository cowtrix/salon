using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What a Specialist puts to the person with `ask` and `choose`, and how the answer reaches it.</summary>
public sealed class SpecialistAskTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Options = """[{"label":"Split it","leadsTo":"Two tasks","costToUndo":"Low"},{"label":"Keep it","leadsTo":"One task","costToUndo":"Low"}]""";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly FakeProvider _provider;

    public SpecialistAskTests()
    {
        _provider = new(new FakeScript { Sessions = _sessions.Path });
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);

    private ConversationState State => ConversationHost.Read(Room().Settings.Directory);

    private async Task<string> Put(string tool, params string[] given)
    {
        var result = await Room().Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);
        Assert.False(result.Refused, result.Text);
        return State.Forks[^1].Put.Id;
    }

    private async Task<string> Told()
    {
        Assert.True(await Room().RunTurnAsync(TestEngine.Conversations(_provider)));
        return _provider.Turns[^1].Message;
    }

    [Fact]
    public async Task A_question_is_put_to_the_person_answered_and_told_at_the_next_turn_which_it_gives()
    {
        var id = await Put(Questions.Ask, "Should the engine keep the old format?", "Two callers read it.", "The migration step.", "src/Salon.Engine/Old.cs\ndocs/salon/design.md");

        var fork = Assert.Single(State.Forks);
        Assert.True(fork.Open);
        Assert.Empty(fork.Put.Options);
        Assert.Equal(["src/Salon.Engine/Old.cs", "docs/salon/design.md"], fork.Put.Sources);
        Assert.False(State.Asked);

        Assert.True(Room().Answer(TestEngine.Conversations(), id, null, "Drop it.").Done);

        Assert.True(State.Asked);
        var told = await Told();
        Assert.Contains("Should the engine keep the old format?", told);
        Assert.Contains("Drop it.", told);
        Assert.False(State.Asked);
        Assert.False(Room().Answer(TestEngine.Conversations(), id, null, "Again.").Done);
    }

    [Fact]
    public async Task A_question_keeps_its_sources_and_what_it_is_about_apart()
    {
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.Commit("a plan");

        await Put(Questions.Ask, "Which order?", "", "The plan.", "docs/salon/design.md", "TST-PL-1");

        var put = Assert.Single(State.Forks).Put;
        Assert.Equal(["docs/salon/design.md"], put.Sources);
        Assert.Equal(["TST-PL-1"], put.About);
    }

    [Fact]
    public async Task A_question_that_holds_nothing_and_blocks_nothing_is_put_as_advice()
    {
        await Put(Questions.Ask, "Which order?", "", "");

        Assert.True(Assert.Single(State.Forks).Put.Advice);
    }

    [Fact]
    public async Task A_question_may_hold_work_by_its_address_alone()
    {
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.Commit("a plan");

        await Put(Questions.Ask, "Which order?", "", "", "", "", "TST-PL-1");

        var put = Assert.Single(State.Forks).Put;
        Assert.Equal(["TST-PL-1"], put.Holds);
        Assert.False(put.Advice);
    }

    [Fact]
    public async Task A_fork_is_put_to_the_person_answered_with_an_option_and_told()
    {
        var id = await Put(Questions.Choose, "How should the work go?", Options, "a", "It is the smaller change.", "", "docs/salon/design.md");

        Assert.Equal(["docs/salon/design.md"], State.Forks[0].Put.Sources);
        Assert.False(Room().Answer(TestEngine.Conversations(), id, "z", "").Done);
        Assert.False(Room().Answer(TestEngine.Conversations(), id, null, "").Done);
        Assert.True(Room().Answer(TestEngine.Conversations(), id, "b", "One task is enough.").Done);

        var told = await Told();
        Assert.Contains("option b (Keep it)", told);
        Assert.Contains("One task is enough.", told);
    }

    [Fact]
    public async Task An_answer_given_during_a_turn_is_not_lost_and_waits_for_the_next_turn()
    {
        var id = await Put(Questions.Ask, "Which order?", "", "The plan.");
        var room = Room();
        var host = TestEngine.Conversations(new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Replies = [new FakeReply { When = "hello", ToolCalls = [new FakeToolCall { Tool = Desk.Note, Select = ["add", "facts", "A note."] }] }],
        }));
        host.Say(room.Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(room.Settings, new AnsweringDuring(room.Tools(host), () => Assert.True(room.Answer(host, id, null, "Oldest first.").Done)), CancellationToken.None, first: () => { }, refusal: () => null, wakes: () => false);

        Assert.True(State.Asked);
        Assert.Single(State.Pending, line => line.Text.Contains("Oldest first.", StringComparison.Ordinal));
        var told = await Told();
        Assert.Contains("Oldest first.", told);
    }

    [Fact]
    public async Task A_fork_whose_option_carries_a_draft_is_refused_and_put_to_no_one()
    {
        const string withDraft = """[{"label":"Split it","leadsTo":"Two tasks","costToUndo":"Low","draft":{"act":"send_back","target":"TST-TK-1","text":"Add a test."}},{"label":"Keep it","leadsTo":"One task","costToUndo":"Low"}]""";

        var result = await Room().Tools(TestEngine.Conversations()).CallAsync(Questions.Choose, ["How should the work go?", withDraft, "", "", "", ""], CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Contains("carries a draft", result.Text, StringComparison.Ordinal);
        Assert.Empty(State.Forks);
    }

    [Fact]
    public async Task A_withdrawn_fork_waits_on_no_one_and_is_told_to_no_one()
    {
        var id = await Put(Questions.Choose, "How should the work go?", Options, "", "", "");

        var withdrawn = await Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.Withdraw, [id, "It no longer matters."], CancellationToken.None);

        Assert.False(withdrawn.Refused, withdrawn.Text);
        Assert.False(State.Forks[0].Open);
        Assert.False(Room().Answer(TestEngine.Conversations(), id, "a", "").Done);
        Assert.False(State.Asked);
        Assert.False(await Room().RunTurnAsync(TestEngine.Conversations(_provider)));
        Assert.True((await Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.Withdraw, [id, "Again."], CancellationToken.None)).Refused);
    }

    [Fact]
    public async Task An_answered_fork_cannot_be_withdrawn()
    {
        var id = await Put(Questions.Ask, "Which order?", "", "The plan.");
        Assert.True(Room().Answer(TestEngine.Conversations(), id, null, "Oldest first.").Done);

        var refused = await Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.Withdraw, [id, "Too late."], CancellationToken.None);

        Assert.True(refused.Refused);
        Assert.NotNull(State.Forks[0].Answer);
    }

    [Fact]
    public async Task An_answer_is_refused_and_not_told_where_the_fork_was_settled_after_it_was_checked()
    {
        var id = await Put(Questions.Ask, "Which order?", "", "The plan.");
        var settings = Room().Settings;
        Assert.True((await Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.Withdraw, [id, "Settled."], CancellationToken.None)).Refused is false);

        // What the answer's check saw as open is settled by the time of its write: the log under the lock decides.
        var written = TestEngine.Conversations().RecordIf(
            settings,
            state => state.Forks.Any(f => f.Put.Id == id && f.Open),
            new ForkAnswered { Id = id, Words = "Late.", By = ConversationState.Human },
            (ConversationState.Human, "Late."));

        Assert.False(written);
        Assert.Null(State.Forks[0].Answer);
        Assert.False(State.Asked);
    }

    private sealed class AnsweringDuring(IStepTools inner, Action answer) : IStepTools
    {
        public IReadOnlyList<string> Names => inner.Names;

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            answer();
            return inner.CallAsync(tool, select, cancellationToken);
        }
    }
}
