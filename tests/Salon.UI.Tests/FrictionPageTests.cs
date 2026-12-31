using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.Pages;
using TaskFriction = Salon.UI.Components.TaskFriction;

namespace Salon.UI.Tests;

public class FrictionPageTests : BunitContext
{
    private static MockWorld Load(string scene) => Scenes.Load(scene)!;

    private void Give(MockWorld world)
    {
        Services.AddSingleton<ITaskFeed>(world);
        Services.AddSingleton<IFrictionFeed>(world);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static TaskView WithItems(MockWorld world) =>
        world.Tasks.First(t => ((IFrictionFeed)world).OfTask(t.Repository, t.TaskId)!.Items.Count > 0);

    private static TaskView WithNone(MockWorld world) =>
        world.Tasks.First(t => ((IFrictionFeed)world).OfTask(t.Repository, t.TaskId)!.Items.Count == 0);

    [Fact]
    public void A_tasks_details_have_its_friction_behind_a_disclosure()
    {
        var world = Load("friction");
        Give(world);
        var task = WithItems(world);

        var cut = Render<TaskFriction>(p => p.Add(x => x.Task, task));

        var found = ((IFrictionFeed)world).OfTask(task.Repository, task.TaskId)!;
        Assert.Single(cut.FindAll("details.task-friction > summary"));
        Assert.Equal(found.Items.Count, cut.FindAll("li.friction-item").Count);
    }

    [Fact]
    public void An_item_names_every_test_that_failed_however_many_there_are()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var config = new SalonConfig
        {
            Checks = new Dictionary<string, string> { ["test"] = "dotnet test" },
            CheckReaders = new Dictionary<string, string?> { ["test"] = "dotnet-test" },
        };
        var output = string.Concat(Enumerable.Range(1, 20).Select(n => $"  Failed Billing.Tests.T{n} [1 ms]\n  Error Message:\n   boom\n\n"))
            + "Failed!  - Failed:    20, Passed:     5, Skipped:     0, Total:    25, Duration: 2 s - Billing.Tests.dll (net10.0)";
        var item = new FrictionItem { Kind = FrictionKind.PassedUnchanged, TaskId = "r", At = default, Check = "test", Output = output, What = "test passed unchanged" };

        var cut = Render<FrictionItems>(p => p.Add(x => x.Items, [new ShownFriction(item, "r")]).Add(x => x.Config, config));

        Assert.Equal(20, cut.FindAll("ul.friction-tests > li").Count);
    }

    [Fact]
    public void A_task_with_no_friction_has_no_disclosure()
    {
        var world = Load("friction");
        Give(world);

        var cut = Render<TaskFriction>(p => p.Add(x => x.Task, WithNone(world)));

        Assert.Equal("", cut.Markup.Trim());
    }

    [Fact]
    public void A_task_whose_log_is_not_read_does_not_read_as_one_with_none()
    {
        var world = Load("friction");
        Give(world);
        var task = WithNone(world) with { TaskId = "20261124-0800-reviewed" };

        var cut = Render<TaskFriction>(p => p.Add(x => x.Task, task));

        Assert.Contains("cannot be read", cut.Find("details.task-friction > summary").TextContent);
        Assert.Contains("Line 14", cut.Find("blockquote").TextContent);
    }

    [Fact]
    public void The_page_lists_the_items_newest_first_each_leading_to_its_task()
    {
        var world = Load("friction");
        Give(world);
        var found = ((IFrictionFeed)world).OfRepository("demo")!;

        var cut = Render<FrictionPage>();

        Assert.Equal(found.Items.Select(i => i.Item.At).OrderByDescending(at => at), found.Items.Select(i => i.Item.At));
        Assert.True(found.Items.Select(i => i.Item.TaskId).Distinct().Count() > 1);
        var links = cut.FindAll("section.friction-all .friction-head a");
        Assert.Equal(found.Items.Select(i => i.Task), links.Select(a => a.TextContent));
        Assert.All(found.Items.Zip(links), pair => Assert.StartsWith(Format.Address("demo", pair.First.Item.TaskId), pair.Second.GetAttribute("href")));
        Assert.Contains("20261124-0800-reviewed", cut.Find("section.friction-unread").TextContent);
    }

    [Fact]
    public void Free_text_is_quoted_as_text_and_never_as_markup()
    {
        Give(Load("friction"));

        var cut = Render<FrictionPage>();

        Assert.Empty(cut.FindAll("script"));
        Assert.Empty(cut.FindAll("blockquote *"));
        Assert.Contains(cut.FindAll("blockquote"), q => q.TextContent.Contains("<script>alert(1)</script>", StringComparison.Ordinal));
    }

    [Fact]
    public void The_page_says_how_often_each_check_and_test_passed_unchanged()
    {
        var world = Load("friction");
        Give(world);

        var cut = Render<FrictionPage>();

        var rows = cut.FindAll("section.friction-passed tbody tr")
            .Select(r => r.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToArray())
            .ToList();
        Assert.Equal(["test", "", "2"], rows[0]);
        var tests = Friction.FailedTests(
            ((IFrictionFeed)world).OfRepository("demo")!.Items.First(i => i.Item.Check == "test" && i.Item.Kind == FrictionKind.PassedUnchanged).Item,
            ((IFrictionFeed)world).Config("demo"));
        Assert.NotEmpty(tests);
        var listed = cut.FindAll("section.friction-passed tr.friction-test")
            .Select(r => (Name: r.QuerySelector(".test-exact, .test-unread")!.TextContent, Times: r.QuerySelectorAll("td")[2].TextContent.Trim()))
            .ToList();
        Assert.Equal(tests.Order().Select(test => (test, "2")), listed.OrderBy(r => r.Name));
        Assert.Contains(rows, r => r is ["build", "", "1"]);
    }

    [Fact]
    public void With_no_friction_the_page_lists_nothing()
    {
        var feed = new Nothing();
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath)] });
        Services.AddSingleton<IFrictionFeed>(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<FrictionPage>();

        Assert.Empty(cut.FindAll("section"));
        Assert.Single(cut.FindAll(".empty"));
    }

    [Fact]
    public void The_sidebar_links_to_the_page()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        JSInterop.Mode = JSRuntimeMode.Loose;

        var link = Render<Sidebar>().FindAll(".side-nav > a.side-link").Single(a => a.QuerySelector(".name")!.TextContent == "Friction");

        Assert.Equal("friction", link.GetAttribute("href"));
    }

    private sealed class Nothing : IFrictionFeed
    {
        public TimeZoneInfo Zone => TimeZoneInfo.Utc;

        public SalonConfig? Config(string repository) => null;

        public FrictionShown? OfRepository(string repository) => new([], []);

        public FrictionShown? OfTask(string repository, string taskId) => new([], []);
    }
}
