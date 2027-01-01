using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using Salon.UI.World;

namespace Salon.Host.Tests;

public sealed class QuoteEvidencePageTests : Bunit.BunitContext
{
    private static readonly Address One = new("TST", "PL", 1);
    private readonly SimulatedDesk _world = new();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _world.Dispose();
        }
    }

    [Fact]
    public async Task Evidence_of_a_step_built_by_two_tasks_opens_with_the_desk_paused_and_nothing_recorded()
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        var repo = _world.Repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n  - [ ] [[a.1]] Half.\n  - [ ] [[a.2]] Rest.\n"
            + "- [ ] [[b]] {after a; gate} Land.\n  - Read: account of TST-PL-1a\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        foreach (var (task, step) in new[] { ("t1", "TST-PL-1a.1"), ("t2", "TST-PL-1a.2") })
        {
            var attempt = SimulatedTestRepo.Passing with { Result = $"Built by {task}." };
            attempt.Files[$"src/{task}.md"] = task;
            await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(attempt)))
                .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = task, Steps = [step] });
        }

        var scheduler = TestEngine.Of<PlanSchedulerFactory>(repo.Source)
            .For(repo.Root, resources: null, dataFolder: null, root => TestEngine.Counting(root, repo.Source));
        scheduler.Next(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
        Assert.Null(await scheduler.CheckAsync(One));
        var (exit, output) = await _world.RunAsync("pause", "desk");
        Assert.True(exit == Program.Ok, output);

        var list = new FixedRepositories(new ListedRepository(_world.Key, repo.Root));
        var tasks = repo.Source.FeedOf(list, dataFolder: _world.Home);
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        var feed = new DeskFeed(tasks, _world.Home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(repo.Source));
        var about = tasks.Plans.Single().Plan.Landing!.ReferenceTo(_world.Key, One, 0)!;
        string[] Logs() => [.. Directory.GetFiles(repo.Root, "*.jsonl", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(_world.Home, "*.jsonl", SearchOption.AllDirectories))
            .Order().Select(File.ReadAllText)];
        var before = Logs();

        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<OptionalParts>();
        var view = Render<QuoteEvidenceView>(p => p.Add(x => x.Subject, "account of TST-PL-1a").Add(x => x.Read, () => feed.Origins(about)));
        view.Find("button.long-open").Click();

        var shown = view.FindAll("[role=dialog] section.evidence-origin");
        Assert.Equal(2, shown.Count);
        Assert.All(shown, part => Assert.Matches(@"^\s*Task TST-TK-\d+, step implement, attempt 1", part.TextContent));
        Assert.All(shown, part => Assert.Contains("began from commit", part.TextContent));
        Assert.Equal(before, Logs());
    }
}
