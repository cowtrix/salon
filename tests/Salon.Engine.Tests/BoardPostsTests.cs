using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Salon tells the repository's board what became of its plans, and of its tasks that are of no plan.</summary>
public sealed class BoardPostsTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\nSpecialist: docs\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Approval = "Plan TST-PL-1, A plan, was approved.";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    });

    private readonly string _key;

    public BoardPostsTests()
    {
        _repo.ConfigureUserName("test");
        Specialist("docs");
        Specialist("elsewhere");
        _repo.Write(Document, Text);
        _repo.Commit("A plan");
        _key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private void Specialist(string name) =>
        _repo.Write($"docs/salon/specialists/{name}.json", $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 100 }
            """);

    private IRepository Source() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    /// <summary>The engine as a program registers it, with its data folder.</summary>
    private T Of<T>()
        where T : notnull =>
        new ServiceCollection()
            .AddSalonEngine()
            .AddSingleton<ISourceControl>(_repo.Source)
            .AddSingleton(TimeProvider.System)
            .AddSingleton(new BoardPosts(_data.Path, _repo.Source, TimeProvider.System))
            .BuildServiceProvider()
            .GetRequiredService<T>();

    private void Approve() => Of<PlanApprovals>().Approve(Source(), One, 1000, ["src/**", "tests/**"]);

    private Driver Driver()
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.DataFolder = _data.Path;
        return driver;
    }

    private IReadOnlyList<BoardPost> Posts() => new ProjectBoard(_data.Path, _key, new BoardConfig(), TimeProvider.System).Active();

    /// <summary>Puts a file where the repository's board keeps its folder.</summary>
    private void BlockBoard()
    {
        var folder = ProjectBoard.Folder(_data.Path, _key);
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        File.WriteAllText(folder, "in the way");
    }

    private string Failures() => File.ReadAllText(Path.Combine(_data.Path, BoardPosts.FailuresFile));

    [Fact]
    public void An_approved_plan_is_posted_once_tagged_to_its_owner_and_the_specialist_that_holds_it()
    {
        Approve();
        Assert.ThrowsAny<SalonSetupException>(Approve);

        var post = Assert.Single(Posts());
        Assert.Equal((BoardAgent.Salon, Approval), (post.Author, post.Text));
        Assert.Equal(["TST-PL-1"], post.Plans);
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], post.Tags);
    }

    [Fact]
    public void A_declined_plan_is_posted_once()
    {
        Approve();

        Of<PlanDeclines>().Decline(Source(), One, "not wanted");
        Of<PlanDeclines>().Decline(Source(), One, "not wanted");

        Assert.Equal([Approval, "Plan TST-PL-1, A plan, was declined."], Posts().Select(p => p.Text));
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], Posts()[1].Tags);
    }

    [Fact]
    public async Task A_landed_plan_is_posted_and_the_plans_own_tasks_and_steps_are_not()
    {
        Approve();
        await Driver().StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        scheduler.Next(TimeProvider.System.GetUtcNow());
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal([Approval], Posts().Select(p => p.Text));

        Of<PlanLandings>().Approve(Source(), One, TestEngine.Counting(_repo.Root, _repo.Source), dataFolder: null, server: null);

        Assert.Equal([Approval, "Plan TST-PL-1, A plan, landed at gate b."], Posts().Select(p => p.Text));
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], Posts()[1].Tags);
    }

    [Fact]
    public void A_squashed_landing_cut_off_and_finished_by_a_decline_is_posted_as_landed()
    {
        Approve();
        var source = Source();
        var branch = new PlanLog(_repo.Root, One).State().Branch!;
        var (stretch, from) = (source.ResolveBranch(branch), source.Head());
        var message = new CommitMessage(CommitKind.Change, "gate b");
        var squash = source.CommitAs(stretch, [from], message);
        var join = source.CommitAs(squash, [stretch, squash], message);
        new PlanLog(_repo.Root, One).Append(
            TimeProvider.System, _ => new LandingSquashed { Gate = "b", Approved = stretch, Stretch = stretch, Commit = squash, Join = join, From = from });
        Assert.Null(source.FastForward(squash));

        Of<PlanDeclines>().Decline(Source(), One, "enough");

        Assert.Equal([Approval, "Plan TST-PL-1, A plan, landed at gate b.", "Plan TST-PL-1, A plan, was declined."], Posts().Select(p => p.Text));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_merged_task_of_no_plan_is_posted_once(bool squashed)
    {
        if (squashed)
        {
            _repo.WriteConfig(DefaultConfig with { LandAs = SalonConfig.Squash });
            _repo.Commit("land as one commit");
        }

        var driver = Driver();
        var task = await driver.StartAsync(Direct, new TaskOptions());

        await driver.DecideAsync(task.TaskId, approve: true);
        await driver.MergeAsync(task.TaskId);

        var post = Assert.Single(Posts());
        Assert.Equal(BoardAgent.Salon, post.Author);
        Assert.Contains("was merged.", post.Text);
        Assert.Equal([task.TaskId], post.Tasks);
    }

    private Task<ToolCallResult> ProposeReshaping(string workflow, string rewrites, string reshapes) =>
        TestEngine.DeskRoom(_data.Path, _key, _repo.Root, ["direct", "plan"], "model-a", _repo.Source).Tools(TestEngine.Conversations())
            .CallAsync(Desk.ProposeTask, DeskFixture.Propose("Split the plan", "Split it.", workflow, "0", "nothing", "docs/salon/plans/**", rewrites: rewrites, reshapes: reshapes), CancellationToken.None);

    private IReadOnlyList<Proposal> Proposals() => ConversationHost.Read(DeskRoom.Folder(_data.Path, _key)).Proposals;

    /// <summary>Records a proposal that reshapes the plan, and decides it as the page does.</summary>
    private async Task Decide(bool approve)
    {
        var settings = new ConversationSettings(Path.Combine(_data.Path, "talk"), _repo.Root, "model-a", "");
        var host = TestEngine.Conversations();
        host.Record(settings, new TaskProposed { Id = "TST-PR-1", Name = "Split", Description = "Split it.", Workflow = "direct", Reshapes = ["TST-PL-1"] });
        var (done, message) = await ProposalAnswers.DecideAsync(host, settings, "docs", "TST-PR-1", approve, null,
            (_, _) => Task.FromResult(new ProposalStarted(true, "", "t", "TST-TK-1")), new BoardPosts(_data.Path, _repo.Source, TimeProvider.System));
        Assert.True(done, message);
    }

    private Task<TaskResult> StartReshaping() => Driver().StartAsync(Direct, new TaskOptions { TaskId = "t", Reshapes = ["TST-PL-1"] });

    [Fact]
    public async Task A_proposal_that_reshapes_a_plan_that_is_not_there_is_refused()
    {
        var result = await ProposeReshaping("direct", "", "TST-PL-9");

        Assert.True(result.Refused);
        Assert.Contains("no plan TST-PL-9", result.Text, StringComparison.Ordinal);
        Assert.Empty(Proposals());
    }

    [Fact]
    public async Task A_rewritten_plan_counts_once_among_the_plans_a_proposal_reshapes()
    {
        var result = await ProposeReshaping("plan", "TST-PL-1", "tst-pl-1, TST-PL-1");

        Assert.False(result.Refused, result.Text);
        Assert.Equal(["TST-PL-1"], Assert.Single(Proposals()).Asked.Reshaped);
    }

    [Fact]
    public async Task A_proposal_approved_from_the_page_is_posted()
    {
        await Decide(approve: true);

        var post = Assert.Single(Posts());
        Assert.Equal("Plan TST-PL-1 is being split or rewritten by task TST-TK-1.", post.Text);
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], post.Tags);
        Assert.Equal(["TST-PL-1"], post.Plans);
        Assert.Equal(["t"], post.Tasks);
    }

    [Fact]
    public async Task A_proposal_that_rewrites_two_plans_is_posted_for_each()
    {
        _repo.Write("docs/salon/plans/TST-PL-2-another.md", Text);
        _repo.Commit("Another plan");
        var settings = new ConversationSettings(Path.Combine(_data.Path, "talk"), _repo.Root, "model-a", "");
        var host = TestEngine.Conversations();
        host.Record(settings, new TaskProposed { Id = "TST-PR-1", Name = "Plan", Description = "Plan again.", Workflow = "plan", Rewrites = "TST-PL-1, TST-PL-2" });

        var (done, message) = await ProposalAnswers.DecideAsync(host, settings, "docs", "TST-PR-1", true, null,
            (_, _) => Task.FromResult(new ProposalStarted(true, "", "t", "TST-TK-1")), new BoardPosts(_data.Path, _repo.Source, TimeProvider.System));

        Assert.True(done, message);
        var post = Assert.Single(Posts(), p => p.Text.Contains("being split or rewritten", StringComparison.Ordinal));
        Assert.Equal("Plans TST-PL-1, TST-PL-2 are being split or rewritten by task TST-TK-1.", post.Text);
        Assert.Equal(["TST-PL-1", "TST-PL-2"], post.Plans);
        Assert.Contains(BoardAgent.Owner("TST-PL-2"), post.Tags);
    }

    [Fact]
    public async Task A_declined_proposal_posts_nothing()
    {
        await Decide(approve: false);

        Assert.Empty(Posts());
    }

    [Fact]
    public async Task The_merge_of_a_reshaping_task_is_one_post()
    {
        await StartReshaping();

        await Driver().DecideAsync("t", approve: true);
        await Driver().MergeAsync("t");

        var post = Assert.Single(Posts());
        Assert.Contains("has landed", post.Text, StringComparison.Ordinal);
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], post.Tags);
        Assert.Equal(["t"], post.Tasks);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_declined_reshaping_task_is_one_post(bool atItsGate)
    {
        await StartReshaping();

        if (atItsGate)
        {
            await Driver().DecideAsync("t", approve: false);
        }
        else
        {
            await Driver().GiveUpAsync("t");
        }

        var post = Assert.Single(Posts());
        Assert.Contains("will not happen", post.Text, StringComparison.Ordinal);
        Assert.Equal(["TST-PL-1"], post.Plans);
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], post.Tags);
    }

    [Fact]
    public async Task A_board_that_cannot_be_written_stops_neither_the_approval_nor_the_end_of_a_reshaping()
    {
        BlockBoard();

        await Decide(approve: true);
        await StartReshaping();
        await Driver().StartAsync(Direct, new TaskOptions { TaskId = "u", Reshapes = ["TST-PL-1"] });
        await Driver().DecideAsync("u", approve: false);
        var merged = await Driver().DecideAsync("t", approve: true);

        Assert.True(merged.Merge!.Done);
        Assert.Single(_repo.Events("u").OfType<GateDecided>());
        Assert.Contains("the reshaping by t, Started", Failures());
        Assert.Contains("the reshaping by t, Landed", Failures());
        Assert.Contains("the reshaping by u, Dropped", Failures());
    }

    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly Address Three = new("TST", "PL", 3);

    /// <summary>Plan 1 is approved with a step waiting on a step of a plan that has an address and no document.</summary>
    private void WaitingOn(Address draft)
    {
        _repo.Write(Document, $"# A plan\n\nSpecialist: docs\n\n- [ ] [[a]] {{after {draft}c}} One.\n- [ ] [[b]] {{gate}} Land.\n");
        _repo.Commit("A plan that waits");
        Approve();
    }

    private PlanLog Log() => new(_repo.Root, One);

    private IEnumerable<string> Next() =>
        TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks()).Next(TimeProvider.System.GetUtcNow()).Select(s => s.Step);

    private void AssertTold(Address draft, StrandReason reason)
    {
        Assert.Equal([new StrandedStep("a", draft.ToString(), reason)], Log().State().Stranded);
        var post = Assert.Single(Posts(), p => p.Text.Contains(draft.ToString(), StringComparison.Ordinal) && p.Text.Contains("never to be met", StringComparison.Ordinal));
        Assert.Contains(BoardAgent.Owner("TST-PL-1"), post.Tags);
        Assert.Contains("step a", post.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("TST-PL-1a", Next());
    }

    [Fact]
    public async Task A_drafted_plan_that_is_declined_tells_the_owner_of_the_plan_waiting_on_it()
    {
        var catalogue = new Catalogue(_repo.Root, "TST", _repo.Source);
        catalogue.Mint(Addresses.Plan);
        catalogue.Mint(Addresses.Plan);
        WaitingOn(Two);
        _repo.Write("docs/salon/plans/TST-PL-2-a-draft.md", "# A draft\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        _repo.Commit("A draft");

        await Of<PlanDeclines>().DeclineAndEndAsync(Source(), Two, null, (_, _) => Task.FromResult(true), TestEngine.Counting(_repo.Root, _repo.Source));

        AssertTold(Two, StrandReason.Declined);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_drafted_plans_document_that_lands_with_no_step_of_the_letter_tells_the_owner_of_the_plan_waiting_on_it(bool holdsLetter)
    {
        var text = $"# A draft\n\n- [ ] [[a]] One.\n{(holdsLetter ? "- [ ] [[c]] Three.\n" : "")}- [ ] [[b]] {{gate}} Land.\n";
        var drafted = "docs/salon/plans/TST-PL-3-a-draft.md";
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [drafted] = text } })));
        driver.DataFolder = _data.Path;
        var drafting = Direct with { Id = Plans.Workflow, Steps = [.. Direct.Steps.Select(s => s.WriteScope.Count > 0 ? s with { WriteScope = ["src/**", "docs/salon/plans/**"] } : s)] };
        var task = await driver.StartAsync(drafting, new TaskOptions { TaskId = "draft" });
        new Catalogue(_repo.Root, "TST", _repo.Source).Mint(Addresses.Plan);
        WaitingOn(Three);

        var done = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(done.Merge?.Done == true);
        Assert.True(File.Exists(Path.Combine(_repo.Root, drafted)));
        if (holdsLetter)
        {
            Assert.Empty(Log().State().Stranded);
            Assert.DoesNotContain(Posts(), p => p.Text.Contains("never to be met", StringComparison.Ordinal));
        }
        else
        {
            AssertTold(Three, StrandReason.LandedWithoutLetter);
        }
    }

    /// <summary>A task drafting a plan, waiting at its gate, and the address it drafts; plan 1 waits on that.</summary>
    private async Task<(Driver Driver, string Task, Address Draft)> Drafting()
    {
        var driver = Driver();
        var task = await driver.StartAsync(Direct with { Id = Plans.Workflow }, new TaskOptions { TaskId = "draft" });
        var draft = Addresses.Parse(_repo.Events(task.TaskId).OfType<TaskStarted>().Single().WritesPlan)!.Value;
        WaitingOn(draft);
        return (driver, task.TaskId, draft);
    }

    [Fact]
    public async Task A_drafting_task_that_is_declined_tells_the_owner_of_the_plan_waiting_on_its_draft()
    {
        var (driver, task, draft) = await Drafting();

        await driver.GiveUpAsync(task);

        AssertTold(draft, StrandReason.DraftEnded);
    }

    [Fact]
    public async Task A_drafting_task_that_is_declined_strands_nothing_while_another_task_drafts_the_same_plan()
    {
        var (driver, task, draft) = await Drafting();
        var other = Path.Combine(_repo.TasksDirectory, "again");
        Directory.CreateDirectory(other);
        File.Copy(Path.Combine(_repo.TasksDirectory, task, "workflow.json"), Path.Combine(other, "workflow.json"));
        new EventStore(Path.Combine(other, "events.jsonl")).Append(
            new TaskStarted { TaskId = "again", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "salon/again", WritesPlan = draft.ToString(), Seq = 1, At = DateTimeOffset.UnixEpoch });

        await driver.GiveUpAsync(task);

        Assert.Empty(Log().State().Stranded);
        Assert.DoesNotContain(Posts(), p => p.Text.Contains("never to be met", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_board_that_cannot_be_written_stops_neither_an_approval_nor_a_merge()
    {
        BlockBoard();

        Approve();
        var driver = Driver();
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.NotNull(new PlanLog(_repo.Root, One).State().Document);
        Assert.True(result.Merge!.Done);
        Assert.Single(_repo.Events(task.TaskId).OfType<Merged>());
        Assert.Contains("TST-PL-1 was approved", Failures());
        Assert.Contains($"{task.TaskId} was merged", Failures());
    }
}
