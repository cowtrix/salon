using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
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

        Of<PlanLandings>().Approve(Source(), One, TestEngine.Counting(_repo.Root, _repo.Source));

        Assert.Equal([Approval, "Plan TST-PL-1, A plan, landed at gate b."], Posts().Select(p => p.Text));
        Assert.Equal([BoardAgent.Owner("TST-PL-1"), BoardAgent.Specialist("docs")], Posts()[1].Tags);
    }

    [Fact]
    public async Task A_merged_task_of_no_plan_is_posted_once()
    {
        var driver = Driver();
        var task = await driver.StartAsync(Direct, new TaskOptions());

        await driver.DecideAsync(task.TaskId, approve: true);
        await driver.MergeAsync(task.TaskId);

        var post = Assert.Single(Posts());
        Assert.Equal(BoardAgent.Salon, post.Author);
        Assert.Contains("was merged.", post.Text);
        Assert.Equal([task.TaskId], post.Tasks);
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
