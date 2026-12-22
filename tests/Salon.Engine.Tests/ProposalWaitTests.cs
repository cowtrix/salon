using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ProposalWaitTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static Driver DriverOf(SimulatedTestRepo repo) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing)));

    private static string DataFolder(SimulatedTestRepo repo) => Path.Combine(repo.Root, ".git", "data");

    private static ProposalWaits Waits(SimulatedTestRepo repo) => TestEngine.ProposalWaits(DataFolder(repo), "repo", repo.Root, repo.Source);

    private static void Say(SimulatedTestRepo repo, params TaskEvent[] events)
    {
        var settings = new ConversationSettings(DeskRoom.Folder(DataFolder(repo), "repo"), repo.Root, "model", "");
        foreach (var e in events)
        {
            TestEngine.Conversations().Record(settings, e);
        }
    }

    private static TaskEvent[] Waiting(string id, params string[] after) =>
        [
            new TaskProposed { Id = id, Name = "n", Description = "d", Workflow = "reviewed", After = after },
            new ProposalDecided { Id = id, Approved = true, Waiting = true },
        ];

    /// <summary>TST-TK-1 is "other", which waits at its gate.</summary>
    private static async Task<SimulatedTestRepo> WithTask()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await DriverOf(repo).StartAsync(Reviewed, new TaskOptions { TaskId = "other" });
        return repo;
    }

    private static IEnumerable<string> Due(SimulatedTestRepo repo) => Waits(repo).Due().Select(p => p.Asked.Id);

    [Fact]
    public async Task A_proposal_waiting_on_a_running_task_is_neither_due_nor_held_until_it_merges()
    {
        using var repo = await WithTask();
        Say(repo, Waiting("TST-PR-1", "TST-TK-1"));

        Assert.Empty(Due(repo));
        Assert.Empty(Waits(repo).Held());

        await DriverOf(repo).DecideAsync("other", approve: true);

        Assert.Equal(["TST-PR-1"], Due(repo));
        Assert.Empty(Waits(repo).Held());
    }

    [Fact]
    public async Task A_declined_awaited_task_holds_the_proposal_with_its_address_and_reason_at_once()
    {
        using var repo = await WithTask();
        Say(repo, Waiting("TST-PR-1", "TST-TK-1", "TST-TK-7"));
        await DriverOf(repo).DecideAsync("other", approve: false);

        var held = Assert.Single(Waits(repo).Held());

        Assert.Equal(("TST-PR-1", "TST-TK-1"), (held.Id, held.Awaited));
        Assert.Contains("TST-TK-1", held.Why);
        Assert.Empty(Due(repo));
    }

    [Fact]
    public async Task A_proposal_whose_hold_is_recorded_is_not_held_again_and_is_still_not_due()
    {
        using var repo = await WithTask();
        Say(repo, Waiting("TST-PR-1", "TST-TK-1"));
        await DriverOf(repo).DecideAsync("other", approve: false);
        Say(repo, new ProposalHeld { Id = "TST-PR-1", Awaited = "TST-TK-1", Why = "declined" });

        Assert.Empty(Waits(repo).Held());
        Assert.Empty(Due(repo));
    }

    [Fact]
    public async Task A_proposal_waiting_on_a_waiting_proposal_is_due_only_once_that_has_a_merged_task()
    {
        using var repo = await WithTask();
        Say(repo, Waiting("TST-PR-1", "TST-TK-1"));
        Say(repo, Waiting("TST-PR-2", "TST-PR-1"));

        Assert.Empty(Due(repo));
        Assert.Empty(Waits(repo).Held());

        await DriverOf(repo).DecideAsync("other", approve: true);
        Assert.Equal(["TST-PR-1"], Due(repo));

        Say(repo, new WaitingProposalStarted { Id = "TST-PR-1", TaskId = "other" });
        Assert.Equal(["TST-PR-2"], Due(repo));
    }

    [Theory]
    [InlineData("declined")]
    [InlineData("withdrawn")]
    [InlineData("dropped")]
    public async Task A_proposal_waiting_on_a_proposal_that_ended_unmade_is_held(string how)
    {
        using var repo = await WithTask();
        TaskEvent[] ended = how switch
        {
            "declined" => [new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "reviewed" }, new ProposalDecided { Id = "TST-PR-1", Approved = false }],
            "withdrawn" => [new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "reviewed" }, new ProposalWithdrawn { Id = "TST-PR-1" }],
            _ => [.. Waiting("TST-PR-1", "TST-TK-1"), new ProposalDropped { Id = "TST-PR-1" }],
        };
        Say(repo, ended);
        Say(repo, Waiting("TST-PR-2", "TST-PR-1"));

        var held = Assert.Single(Waits(repo).Held());

        Assert.Equal(("TST-PR-2", "TST-PR-1"), (held.Id, held.Awaited));
        Assert.Contains(how, held.Why);
    }

    [Fact]
    public async Task Open_started_and_dropped_proposals_are_never_returned()
    {
        using var repo = await WithTask();
        SayOpenStartedAndDropped(repo);

        await DriverOf(repo).DecideAsync("other", approve: true);
        Assert.Empty(Due(repo));
    }

    [Fact]
    public async Task Open_started_and_dropped_proposals_are_never_held()
    {
        using var repo = await WithTask();
        SayOpenStartedAndDropped(repo);

        await DriverOf(repo).DecideAsync("other", approve: false);
        Assert.Empty(Waits(repo).Held());
    }

    private static void SayOpenStartedAndDropped(SimulatedTestRepo repo)
    {
        Say(repo, new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-TK-1"] });
        Say(repo, Waiting("TST-PR-2", "TST-TK-1"));
        Say(repo, new WaitingProposalStarted { Id = "TST-PR-2", TaskId = "other" });
        Say(repo, Waiting("TST-PR-3", "TST-TK-1"));
        Say(repo, new ProposalDropped { Id = "TST-PR-3" });
    }

    [Fact]
    public async Task An_address_that_is_not_found_or_not_read_yet_makes_a_proposal_neither_due_nor_held()
    {
        using var repo = await WithTask();
        await DriverOf(repo).DecideAsync("other", approve: true);
        Say(repo, Waiting("TST-PR-1", "TST-TK-1", "TST-TK-9"));
        Say(repo, Waiting("TST-PR-2", "TST-TK-1", "TST-PL-1a"));

        Assert.Empty(Due(repo));
        Assert.Empty(Waits(repo).Held());
        Assert.Equal(AwaitedStanding.Unknown, Waits(repo).StateOf("TST-TK-9").Standing);
        Assert.Equal(AwaitedStanding.Unknown, Waits(repo).StateOf("TST-PR-9").Standing);
        Assert.Equal(AwaitedStanding.Done, Waits(repo).StateOf("TST-TK-1").Standing);
    }
}
