using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What a Specialist hears of a change it asked a plan's owner for.</summary>
public sealed class PlanRequestOutcomeTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";
    private const string Lines = "- [ ] [[c]] Three, and the index too.";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public PlanRequestOutcomeTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        _repo.Write(Document, Text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private OwnerNews News() => TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source);

    private PlanState State => new PlanLog(_repo.Root, One).State();

    /// <summary>What salon has said in the Specialist's conversation.</summary>
    private string[] Heard =>
        [.. ConversationHost.Read(SpecialistRoom.Folder(_data.Path, Key, Name)).Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private Task<ToolCallResult> Ask(string words) =>
        TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source).Tools(TestEngine.Conversations())
            .CallAsync(Core.PlanRequests.Ask, ["TST-PL-1", words], CancellationToken.None);

    /// <summary>A request the owner has been told of.</summary>
    private async Task Asked()
    {
        Assert.False((await Ask("Add the index.")).Refused);
        News().Due();
    }

    private Task<bool> OwnerTurn(FakeReply reply) =>
        TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, One, "model-a", sourceControl: _repo.Source)
            .RunTurnAsync(TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [reply] })));

    private Task<bool> OwnerTurn(params FakeToolCall[] calls) => OwnerTurn(new FakeReply { ToolCalls = [.. calls] });

    private static FakeToolCall Proposes(string request) =>
        new() { Tool = Owner.ProposeChange, Select = [Lines, "The Specialist migration asked for it.", "", "", request] };

    private static FakeToolCall Declines(string request, string why) =>
        new() { Tool = Core.PlanRequests.Decline, Select = [request, why] };

    /// <summary>Does what the server does with the change the owner proposed.</summary>
    private void Put()
    {
        var news = News();
        var (plan, ask) = Assert.Single(news.Asks());
        var (done, message) = news.Propose(plan, ask);
        news.Settled(plan, ask, done, message);
    }

    private void Append(PlanEvent e) => new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => e);

    private void Reject(int change, string reason) => TestEngine.Of<PlanChanges>(_repo.Source).Reject(Repository, One, change, reason);

    [Fact]
    public async Task A_declined_request_is_told_once_with_the_reason_also_to_a_paused_Specialist()
    {
        await Asked();
        await OwnerTurn(Declines("1", "The index is another plan's."));
        var controls = new SpecialistControls(_data.Path, Key, TestEngine.Of<LandedWork>(_repo.Source));
        Assert.Null(controls.Pause(Repository, Name).Refusal);

        var news = News();
        news.Pass();
        news.Pass();
        News().Pass();

        var said = Assert.Single(Heard);
        Assert.StartsWith("Request 1 of plan TST-PL-1", said);
        Assert.Contains("declined", said);
        Assert.Contains("~~~\nThe index is another plan's.\n~~~", said);
        Assert.Empty(News().SpecialistTurnsDue());

        Assert.Null(controls.Resume(Repository, Name).Refusal);
        Assert.Equal(Name, Assert.Single(News().SpecialistTurnsDue()).Name);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_change_put_and_decided_between_two_looks_is_told_as_both_in_order(bool approved)
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        Put();
        if (approved)
        {
            TestEngine.Of<PlanChanges>(_repo.Source).Approve(Repository, One, 1, out _);
        }
        else
        {
            Reject(1, "Not now.");
        }

        News().Pass();
        News().Pass();

        Assert.Equal(2, Heard.Length);
        Assert.Contains("put to the user as change 1", Heard[0]);
        Assert.Contains(approved ? "the user approved change 1" : "the user declined change 1", Heard[1]);
        Assert.Equal(!approved, Heard[1].Contains("~~~\nNot now.\n~~~", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_later_change_that_names_the_request_takes_it_over()
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        Put();
        News().Pass();

        await OwnerTurn(Proposes("1"));
        Put();
        News().Pass();
        News().Pass();
        Reject(2, "");
        News().Pass();

        Assert.Equal(3, Heard.Length);
        Assert.Contains("change 2 was put to the user in place of change 1", Heard[1]);
        Assert.Contains("the user declined change 2", Heard[2]);
    }

    [Fact]
    public async Task A_later_change_that_does_not_name_the_request_closes_it_for_good()
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        Put();
        await OwnerTurn(Proposes(""));
        Put();
        News().Pass();

        Assert.Equal(2, Heard.Length);
        Assert.Contains("closed as replaced", Heard[1]);
        Assert.Contains("Change 2 took the place of change 1", Heard[1]);

        await OwnerTurn(Proposes("1"));
        Assert.Empty(News().Asks());
        Assert.NotNull(Engine.PlanRequests.Decline(new PlanLog(_repo.Root, One), TimeProvider.System, 1, "No.", () => []));
        Assert.False((await Ask("The index, then.")).Refused);
        Reject(2, "");
        News().Pass();
        Assert.Equal(2, Heard.Length);
    }

    [Fact]
    public async Task A_request_closed_before_the_put_is_not_answered_by_the_change_which_is_still_put()
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        Append(new RequestDeclined { Request = 1, Why = "No." });

        Put();
        News().Pass();

        Assert.Equal(1, State.Change!.Number);
        Assert.Null(State.Requests[0].Change);
        Assert.Contains("declined it", Assert.Single(Heard));
    }

    [Fact]
    public async Task A_log_that_names_the_answered_requests_after_the_change_reads_as_answered()
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        Put();
        Append(new ChangeProposed { Change = 2, Lines = Lines });
        Append(new RequestsAnswered { Requests = [1], Change = 2 });

        News().Pass();

        Assert.Equal(2, State.Requests[0].Change);
        Assert.Equal(2, Heard.Length);
        Assert.Contains("change 2 was put to the user in place of change 1", Heard[1]);
    }

    [Theory]
    [InlineData("landed", false)]
    [InlineData("landed", true)]
    [InlineData("declined", false)]
    [InlineData("declined", true)]
    [InlineData("finished, its branch gone", false)]
    [InlineData("finished, its branch gone", true)]
    public async Task A_plan_that_ends_leaves_no_answer_coming(string how, bool changeWaits)
    {
        await Asked();
        if (changeWaits)
        {
            await OwnerTurn(Proposes("1"));
            Put();
        }

        switch (how)
        {
            case "landed":
                Append(new LandingMerged { Gate = "d", Commit = _repo.Head(), From = _repo.Head() });
                break;
            case "declined":
                Append(new PlanDeclined { Commit = _repo.Head(), Tag = "declined" });
                break;
            default:
                _repo.Write("docs/salon/plans/done/TST-PL-1-a-plan.md", Text);
                File.Delete(Path.Combine(_repo.Root, Document));
                _repo.DeleteBranch(One.Branch);
                break;
        }

        News().Pass();
        News().Pass();

        Assert.Equal(changeWaits ? 2 : 1, Heard.Length);
        Assert.Contains("no answer is coming. The plan ended", Heard[^1]);
        Assert.Equal(changeWaits, Heard[^1].Contains("while change 1 waited", StringComparison.Ordinal));

        // A decision made of the change since says nothing more.
        if (changeWaits)
        {
            Append(new ChangeRejected { Change = 1 });
            News().Pass();
            Assert.Equal(2, Heard.Length);
        }
    }

    [Theory]
    [InlineData("ended")]
    [InlineData("failed")]
    [InlineData("refused")]
    public async Task An_owner_whose_turn_is_over_with_nothing_done_leaves_no_answer_coming(string turn)
    {
        await Asked();
        if (turn == "refused")
        {
            News().Refused(One, "The owner could not be given a turn: no salon");
        }
        else
        {
            await OwnerTurn(new FakeReply { Succeeded = turn == "ended" });
        }

        News().Pass();
        News().Pass();

        Assert.Contains("no answer is coming. The plan's owner", Assert.Single(Heard));
        Assert.False((await Ask("Please, the index.")).Refused);
    }

    [Fact]
    public async Task A_request_whose_change_is_taken_back_is_open_again_and_the_owner_has_a_turn_on_it_anew()
    {
        var takesBack = new FakeToolCall { Tool = Owner.WithdrawChange, Select = ["A mistake."] };
        await Asked();
        await OwnerTurn(Proposes("1"));
        Put();
        News().Pass();

        await OwnerTurn(takesBack);
        News().Pass();
        News().Pass();

        Assert.True(State.Requests[0].Open);
        Assert.Equal(2, Heard.Length);
        Assert.Contains("took change 1 back, and the request is open again", Heard[1]);
        Assert.Contains("~~~\nA mistake.\n~~~", Heard[1]);

        News().Due();
        News().Pass();
        Assert.True(State.Requests[0].Open);
        await OwnerTurn(Proposes("1"));
        Put();
        News().Pass();
        Assert.Equal(2, State.Requests[0].Change);
        Assert.Contains("put to the user as change 2", Heard[^1]);

        await OwnerTurn(takesBack);
        News().Due();
        await OwnerTurn();
        News().Pass();
        News().Pass();

        Assert.True(State.Requests[0].Unanswered);
    }

    [Fact]
    public async Task An_owner_not_yet_told_or_with_its_turn_to_come_is_not_silent()
    {
        await Ask("Add the index.");
        News().Pass();
        News().Due();
        News().Pass();

        Assert.True(State.Requests[0].Open);
        Assert.Empty(Heard);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("plan")]
    [InlineData("repository")]
    public async Task A_paused_owner_is_not_taken_for_silent(string paused)
    {
        var node = paused switch
        {
            "owner" => PauseNode.Owner("TST-PL-1"),
            "plan" => PauseNode.Plan("TST-PL-1"),
            _ => PauseNode.Repository,
        };
        await Asked();
        await OwnerTurn();
        new PauseFile(_data.Path).Pause(Repository, node);

        News().Pass();

        Assert.True(State.Requests[0].Open);
        Assert.Empty(Heard);

        new PauseFile(_data.Path).Resume(Repository, node);
        News().Pass();
        Assert.Contains("no answer is coming", Assert.Single(Heard));
    }

    [Fact]
    public async Task An_owner_held_at_the_providers_limit_is_not_taken_for_silent()
    {
        await Asked();
        await OwnerTurn(new FakeReply { Limit = new FakeLimit { ResetsAt = DateTimeOffset.UtcNow.AddHours(3) } });

        News().Pass();

        Assert.True(State.Requests[0].Open);
        Assert.Empty(Heard);
    }

    [Fact]
    public async Task A_proposal_that_salon_refuses_at_the_put_leaves_the_request_open_until_the_owners_next_turn()
    {
        await Asked();
        await OwnerTurn(Proposes("1"));
        News().Pass();
        Assert.True(State.Requests[0].Open);

        // A task takes the step, so the change can no longer be put.
        Append(new TaskDispatched { TaskId = "t", Address = "TST-TK-1", Steps = ["c"] });
        Put();
        News().Pass();

        Assert.Null(State.Change);
        Assert.True(State.Requests[0].Open);
        Assert.Empty(Heard);

        await OwnerTurn();
        News().Pass();
        Assert.Contains("no answer is coming", Assert.Single(Heard));
    }
}
