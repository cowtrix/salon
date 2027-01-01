using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The recommendations the page is given of a thing that waits, from real task, plan and conversation logs.</summary>
public sealed class RecommendationFeedTests : IDisposable
{
    private const string Specialist = "migration";

    private readonly SimulatedDesk _world = new();
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);
    private FolderTaskFeed _tasks = null!;
    private DeskFeed _feed = null!;

    public void Dispose() => _world.Dispose();

    private string Checkout => GateSources.CheckoutOf(_world.Repo.Root);

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model-a", "");

    private void Open()
    {
        var list = new FixedRepositories(new ListedRepository(_world.Key, _world.Repo.Root));
        _tasks = _world.Repo.Source.FeedOf(list, dataFolder: _world.Home);
        var tasks = _tasks;
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        _feed = new DeskFeed(_tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_world.Repo.Source),
            specialists: TestEngine.Of<SpecialistPictures>(_world.Repo.Source));
        _feed.Refresh();
    }

    private void Recommend(string target, string holdsFor, string reason, ConversationSettings? by = null, string? checkout = null) =>
        _host.Record(by ?? Desk, new RecommendationMade { Target = target, HoldsFor = holdsFor, Reason = reason, Checkout = checkout ?? Checkout });

    private IReadOnlyList<ShownRecommendation> Given(string target)
    {
        _tasks.Refresh();
        _feed.Refresh();
        return _feed.Recommendations(_world.Key, target);
    }

    /// <summary>A task that waits at a gate of its own; gives its address and what a recommendation of it holds for.</summary>
    private async Task<(string Target, string HoldsFor)> TaskAtGate()
    {
        var direct = Templates.Load("direct");
        var workflow = direct with
        {
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate }, .. direct.Steps.Skip(3)],
        };
        await _world.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" });
        Open();
        Until.True(() => { _tasks.Refresh(); return _tasks.Find(_world.Key, "t") is not null; }, "the task to be read");
        var task = _tasks.Find(_world.Key, "t")!;
        var opened = _world.Repo.Events("t").OfType<GateOpened>().Last().Seq;
        return (task.Reference, Recommendable.Task(TaskOutcome.AwaitingGate, "look", false, opened, task.Head, false, false)!);
    }

    [Fact]
    public async Task The_desks_and_a_specialists_recommendations_of_a_task_are_both_given()
    {
        _world.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = _world.Script },
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        });
        _world.Repo.Write($"docs/salon/specialists/{Specialist}.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _world.Repo.Commit("define");
        var repository = _world.Repo.Source.Open(_world.Repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_world.Home);
        Assert.Null(activations.Activate(repository, Specialist, activations.Look(repository, Specialist).Difference!).Refusal);
        var (target, holdsFor) = await TaskAtGate();

        Recommend(target, holdsFor, "The checks passed.");
        Recommend(target, holdsFor, "It is what was asked.",
            new ConversationSettings(SpecialistRoom.Folder(_world.Home, _world.Key, Specialist), _world.Repo.Root, "", ""));

        Until.True(() => Given(target).Count == 2, "both recommendations to be given");
        Assert.Equal(
            [(null, "The checks passed.", true), (Specialist, "It is what was asked.", true)],
            Given(target).Select(r => (r.Specialist, r.Reason, r.Current)));
    }

    [Fact]
    public async Task A_recommendation_made_in_another_checkout_is_not_given()
    {
        var (target, holdsFor) = await TaskAtGate();

        Recommend(target, holdsFor, "Made elsewhere.", checkout: "another-checkout");

        Assert.Empty(Given(target));
    }

    [Fact]
    public async Task A_withdrawn_recommendation_is_no_longer_given()
    {
        var (target, holdsFor) = await TaskAtGate();
        Recommend(target, holdsFor, "The checks passed.");
        Until.True(() => Given(target).Count == 1, "the recommendation to be given");

        _host.Record(Desk, new RecommendationWithdrawn { Target = target, Checkout = Checkout });

        Until.True(() => Given(target).Count == 0, "the withdrawal to be read");
    }

    [Fact]
    public async Task A_task_whose_branch_was_moved_by_hand_loses_its_recommendation_and_the_page_is_told()
    {
        var (target, holdsFor) = await TaskAtGate();
        Recommend(target, holdsFor, "The checks passed.");
        Until.True(() => Given(target).Count == 1, "the recommendation to be given");
        var branch = _tasks.Find(_world.Key, "t")!.TaskBranch!;

        _world.Repo.MoveBranch(branch, _world.Repo.MakeCommit(branch, new Dictionary<string, string?> { ["src/hand.txt"] = "by hand" }, "By hand"));

        var told = false;
        Until.True(() => { told |= _feed.Refresh(); return told && _feed.Recommendations(_world.Key, target).Count == 0; }, "the moved branch to be seen");
    }

    [Fact]
    public async Task A_landings_recommendation_goes_with_a_commit_by_hand_and_is_stale_once_the_new_commit_is_ready()
    {
        var about = await ClaimLogs.Landing(_world.Repo, _world.Key);
        var target = $"{ClaimLogs.One}b";
        Open();
        Recommend(target, Recommendable.Landing(new PlanLanding("b", about.Commit), null)!, "The claim holds.");
        Until.True(() => Given(target) is [{ Current: true }], "the recommendation to be given");

        const string Branch = "tst/pl-1";
        var tip = _world.Repo.MakeCommit(Branch, new Dictionary<string, string?> { ["src/hand.txt"] = "by hand" }, "By hand");
        _world.Repo.MoveBranch(Branch, tip);

        Until.True(() => Given(target).Count == 0, "the moved branch to be seen");

        new PlanLog(_world.Repo.Root, ClaimLogs.One).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });

        Until.True(() => Given(target) is [{ Current: false }], "the new commit to be ready");
    }

    [Fact]
    public void A_recommendation_of_a_plans_change_is_given_while_that_change_waits()
    {
        var plan = ClaimLogs.One.ToString();
        _world.Repo.ConfigureUserName("test");
        _world.Repo.Write($"docs/salon/plans/{plan}-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _world.Repo.Commit("A plan");
        PlanApprovals.Approve(_world.Repo.Root, _world.Repo.Source, ClaimLogs.One, 100_000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(_world.Repo.Root, ClaimLogs.One);
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "- [ ] [[a]] One, and the index.", Requests = [] });
        Open();

        Recommend(plan, Recommendable.Change(true, false, false, 1)!, "The index is needed.");

        Until.True(() => Given(plan) is [{ Current: true }], "the recommendation to be given");
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 2, Lines = "- [ ] [[a]] One, and two indexes.", Requests = [] });
        Until.True(() => Given(plan) is [{ Current: false }], "the change in its place to be read");
    }

    [Fact]
    public void An_unapproved_plans_recommendation_is_stale_once_its_document_is_edited_without_a_commit()
    {
        var document = $"docs/salon/plans/{ClaimLogs.One}-a-plan.md";
        const string Text = "# A plan\n\n- [ ] [[a]] One.\n";
        _world.Repo.Write(document, Text);
        Open();
        Recommend(ClaimLogs.One.ToString(), Recommendable.Plan(false, false, false, Text)!, "It is small.");
        Until.True(() => Given(ClaimLogs.One.ToString()) is [{ Current: true }], "the recommendation to be given");

        _world.Repo.Write(document, Text + "- [ ] [[b]] Two.\n");

        Until.True(() => Given(ClaimLogs.One.ToString()) is [{ Current: false }], "the edit to be read");
    }
}
