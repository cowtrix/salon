using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PlanProgressToldTests : IDisposable
{
    private const string Key = "atlas";

    private static readonly Address Own = new("TST", "PL", 1);
    private static readonly Address Running = new("TST", "PL", 2);
    private static readonly Address Gone = new("TST", "PL", 3);

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();

    public PlanProgressToldTests() => _repo.ConfigureUserName("test");

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Source => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private static string Document(Address plan) => $"docs/salon/plans/{plan}-a-plan.md";

    /// <summary>Eight steps, the last a gate, the first <paramref name="ticked"/> of them ticked.</summary>
    private static string Text(int ticked) =>
        "# A plan\n\n" + string.Concat("abcdefgh".Select((letter, i) =>
            $"- [{(i < ticked ? 'x' : ' ')}] [[{letter}]] {(letter == 'h' ? "{after g; gate} " : "")}Step {letter}.\n"));

    private void Approve(Address plan)
    {
        _repo.Write(Document(plan), Text(0));
        _repo.CommitPath(Document(plan), "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
    }

    private void Tick(Address plan, int ticked)
    {
        var source = Source;
        var branch = plan.Branch;
        var tip = source.ResolveBranch(branch);
        var folder = Path.Combine(_data.Path, "put");
        var copy = source.AddWorkingCopy(folder, tip);
        File.WriteAllText(Path.Combine(folder, Document(plan)), Text(ticked));
        source.AdvanceBranch(branch, source.CommitFile(copy, Document(plan), TestMessages.Said("tick")), tip);
        source.RemoveWorkingCopy(folder);
    }

    private void Log(Address plan, PlanEvent e) => new PlanLog(_repo.Root, plan).Append(TimeProvider.System, _ => e);

    private void Dispatch(Address plan, string step) =>
        Log(plan, new TaskDispatched { TaskId = step, Address = "TST-TK-1", Steps = [step] });

    private (ConversationSettings Settings, Func<ConversationHost, Task<bool>> Give) Room(string agent)
    {
        switch (agent)
        {
            case "desk":
                var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);
                return (desk.Settings, host => host.RunTurnAsync(desk.Settings, desk.Tools(host), prepare: desk.PrepareTurn));
            case "specialist":
                _repo.Write("docs/salon/specialists/migration.json", """
                    { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
                      "workflows": ["docs"], "cap": 800 }
                    """);
                _repo.Commit("define");
                var activations = new SpecialistActivations(_data.Path);
                Assert.Null(activations.Activate(Source, "migration", activations.Look(Source, "migration").Difference!).Refusal);
                var specialist = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source);
                return (specialist.Settings, host => specialist.RunTurnAsync(host));
            default:
                var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, Own, "model-a", sourceControl: _repo.Source);
                return (owner.Settings, host => owner.RunTurnAsync(host));
        }
    }

    /// <summary>A room whose <c>Turn</c> gives its agent one turn, as salon gives it, and returns what the agent was given.</summary>
    private Func<Task<TurnRequest>> Conversation(string agent)
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("", Succeeded: true)));
        var host = TestEngine.Conversations(provider);
        var (settings, give) = Room(agent);
        return async () =>
        {
            host.Say(settings, ConversationState.Human, "read");
            Assert.True(await give(host));
            return provider.Turns[^1];
        };
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("specialist")]
    [InlineData("owner")]
    public async Task Each_turn_is_told_the_ticks_and_tasks_of_running_plans_as_their_branches_and_logs_now_have_them(string agent)
    {
        Approve(Own);
        Approve(Running);
        Approve(Gone);
        Assert.True(Source.DeleteBranch(Gone.Branch, Source.ResolveBranch(Gone.Branch)));
        Tick(Running, 5);
        Dispatch(Running, "a");
        Log(Running, new TaskMerged { TaskId = "a", Commit = _repo.Head() });
        Dispatch(Running, "g");
        Log(Running, new TaskDropped { TaskId = "g" });
        Dispatch(Running, "f");
        var turn = Conversation(agent);

        var first = await turn();

        Assert.True(first.First);
        Assert.Contains($"{Running}, branch `{Running.Branch}`. Ticked: a, b, c, d, e. Under way: f.", first.Message);
        Assert.Contains($"{Gone}: its progress is unknown", first.Message);
        Assert.Equal(agent != "owner", first.Message.Contains($"{Own}, branch"));

        Tick(Running, 6);
        Log(Running, new TaskMerged { TaskId = "f", Commit = _repo.Head() });

        var later = await turn();

        Assert.False(later.First);
        Assert.Contains($"{Running}, branch `{Running.Branch}`. Ticked: a, b, c, d, e, f. Under way: none.", later.Message);
        Assert.Contains($"{Gone}: its progress is unknown", later.Message);
        Assert.Equal(agent != "owner", later.Message.Contains($"{Own}, branch"));
    }

    [Fact]
    public async Task A_turn_goes_on_and_says_so_where_the_plans_of_the_checkout_cannot_be_read()
    {
        Approve(Running);
        var turn = Conversation("desk");
        await turn();

        using var held = new FileStream(Path.Combine(_repo.Root, Document(Running)), FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Contains("The running plans could not be read", (await turn()).Message);
    }

    [Fact]
    public void A_long_notice_is_cut_short_and_names_every_plan_it_leaves_out()
    {
        var plans = Enumerable.Range(1, 200).Select(n => new Address("TST", "PL", n))
            .Select(plan => new PlanOnBranch(Plans.Read(plan, Text(5)), PlanState.Initial with { Branch = plan.Branch }))
            .ToList();
        var unread = new Address("TST", "PL", 201);

        var told = PlanProgress.Told(plans, [(unread, "Gone.")], own: null)!;

        var cut = told.IndexOf("Left out for length: ", StringComparison.Ordinal);
        Assert.InRange(cut, 1, PlanProgress.Limit + 1);
        Assert.All(plans, plan => Assert.Contains($"{plan.Document.Address}", told));
        Assert.DoesNotContain("TST-PL-200, branch", told);
        Assert.Contains($"{unread}", told[cut..]);
    }
}
