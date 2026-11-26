using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class AddressUiTests : PlaneContext
{
    private static string RowOf(string nodeId) => $"[id='row:{nodeId}']";

    [Fact]
    public void The_made_up_worlds_shortcodes_have_no_leading_zeroes()
    {
        var mock = Open("quiet-task");

        var task = Assert.Single(mock.World.Nodes, n => n.Kind == NodeKind.Task);
        Assert.Equal("DEM-TK-1", task.Address);
        var desk = Assert.Single(Open("three-repositories").World.Nodes, n => n.Kind == NodeKind.Desk && n.Repository == "demo");
        Assert.Equal("DEM-DK-1", desk.Address);
        Assert.All(mock.World.Nodes.Where(n => n.Address is not null), n => Assert.DoesNotMatch("-0[0-9]", n.Address!));
    }

    [Fact]
    public async Task A_task_started_in_the_made_up_world_gets_the_next_number_without_zeroes()
    {
        var mock = Open("quiet-task");

        var outcome = await mock.StartAsync("demo", "another", "light", 0);

        Assert.Equal("DEM-TK-2", mock.World.Find($"demo/{outcome.TaskId}")!.Address);
    }

    [Fact]
    public void The_outline_shows_a_task_and_a_desk_by_the_address_beside_the_name()
    {
        var mock = Open("three-repositories");
        var cut = RenderList();

        var task = mock.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Repository == "demo");
        var desk = mock.World.Nodes.Single(n => n.Kind == NodeKind.Desk && n.Repository == "demo");
        Assert.Matches("^DEM-TK-[1-9][0-9]*$", cut.Find($"{RowOf(task.Id)} code.address").TextContent);
        Assert.Equal(task.Address, cut.Find($"{RowOf(task.Id)} code.address").TextContent);
        Assert.Equal("DEM-DK-1", cut.Find($"{RowOf(desk.Id)} code.address").TextContent);
    }

    [Fact]
    public async Task The_column_shows_the_selected_tasks_address_and_the_parts_beneath_it_by_theirs()
    {
        var mock = Open("quiet-task");
        WithCommands();
        var cut = RenderList();
        var task = mock.World.Nodes.Single(n => n.Kind == NodeKind.Task);
        var step = mock.World.Nodes.First(n => n.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate);

        await cut.InvokeAsync(() => Session.Select(task.Id));
        cut.WaitForAssertion(() => Assert.Equal("DEM-TK-1", cut.Find("aside.column code.address").TextContent));
        await cut.InvokeAsync(() => Session.Select(step.Id));

        cut.WaitForAssertion(() => Assert.StartsWith("DEM-TK-1/", cut.Find("aside.column code.address").TextContent));
    }
}

public class TaskDetailAddressTests : BunitContext
{
    private IRenderedComponent<TaskDetail> Detail(TaskView task)
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<TaskDetail>(p => p.Add(x => x.Task, task));
    }

    private static string[] Facts(IRenderedComponent<TaskDetail> cut) =>
        [.. cut.FindAll("details.about dl.facts dt").Select(d => d.TextContent)];

    [Fact]
    public void A_task_with_an_address_shows_it_before_the_id()
    {
        var cut = Detail(Samples.AtGate("t-1") with { Address = "SAL-TK-7" });

        Assert.Equal(["Address", "Id", "Repository", "Workflow", "Branch", "Commits", "Started", "Last event", "Tokens"], Facts(cut));
        Assert.Equal("SAL-TK-7", cut.Find("details.about dl.facts div:first-child dd").TextContent);
        Assert.Equal("t-1", cut.FindAll("details.about dl.facts div")[1].QuerySelector("dd")!.TextContent);
    }

    [Fact]
    public void A_task_without_an_address_shows_no_address_fact()
    {
        var cut = Detail(Samples.AtGate("t-1") with { Address = null });

        Assert.Equal(["Id", "Repository", "Workflow", "Branch", "Commits", "Started", "Last event", "Tokens"], Facts(cut));
    }
}

public class FindByAddressTests
{
    private static TaskView WithAddress(string taskId, string? address, string description = "Update the readme") =>
        Samples.AtGate(taskId, description) with { Repository = "demo", Address = address };

    private static WorldView World(params TaskView[] tasks) => WorldView.Of([new("demo")], tasks);

    [Theory]
    [InlineData("SAL-TK-1")]
    [InlineData("sal-tk-1")]
    [InlineData("Sal-Tk-1")]
    [InlineData("TK-1")]
    [InlineData("sal-tk")]
    public void A_task_is_found_by_its_address_in_any_case_or_by_part_of_it(string words)
    {
        var found = Bar.Find(World(WithAddress("20261125-0900-reviewed", "SAL-TK-1")), [], words);

        Assert.Contains(found, f => f.NodeId == "demo/20261125-0900-reviewed");
    }

    [Theory]
    [InlineData("SAL-TK-0007")]
    [InlineData("sal-tk-0007")]
    [InlineData("sal-tk-7")]
    [InlineData("SAL-TK-7")]
    [InlineData("Sal-Tk-00000007")]
    public void An_address_written_with_zeroes_or_in_any_case_finds_the_task_of_that_address(string words)
    {
        var seven = WithAddress("a-7", "SAL-TK-7");
        var eight = WithAddress("a-8", "SAL-TK-8");

        var found = Bar.Find(World(seven, eight), [], words);

        Assert.Contains(found, f => f.NodeId == "demo/a-7");
        Assert.DoesNotContain(found, f => f.NodeId?.StartsWith("demo/a-8", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void An_archived_task_is_found_by_an_address_written_with_zeroes()
    {
        var archived = WithAddress("old-7", "SAL-TK-7", "something else");

        Assert.Equal(["old-7"], Bar.Find(World(), [archived], "sal-tk-0007").Select(f => f.TaskId!));
        Assert.Equal(["old-7"], Bar.Archived([archived], "SAL-TK-0007").Select(f => f.TaskId!));
    }

    [Fact]
    public void Words_that_do_not_read_as_an_address_are_looked_for_as_typed()
    {
        var seven = WithAddress("a-7", "SAL-TK-7", "Update the readme");

        Assert.Empty(Bar.Find(World(seven), [], "TK-0007"));
        Assert.Empty(Bar.Find(World(seven), [], "tk-0007 readme"));
        Assert.Contains(Bar.Find(World(seven), [], "readme sal-tk-0007"), f => f.NodeId == "demo/a-7");
        Assert.Contains(Bar.Find(World(seven), [], "READ"), f => f.NodeId == "demo/a-7");
    }

    [Fact]
    public void A_find_of_one_address_finds_that_task_and_not_another()
    {
        var one = WithAddress("a-1", "SAL-TK-1");
        var two = WithAddress("b-2", "SAL-TK-2");

        var found = Bar.Find(World(one, two), [], "SAL-TK-2");

        Assert.Contains(found, f => f.NodeId == "demo/b-2");
        Assert.DoesNotContain(found, f => f.NodeId == "demo/a-1");
    }

    [Fact]
    public void An_address_finds_the_parts_of_the_task_beneath_it_too()
    {
        var found = Bar.Find(World(WithAddress("a-1", "SAL-TK-1")), [], "SAL-TK-1/implement");

        Assert.Contains(found, f => f.NodeId == "demo/a-1/implement");
        Assert.DoesNotContain(found, f => f.NodeId == "demo/a-1");
    }

    [Fact]
    public void The_id_still_finds_a_task_that_has_an_address()
    {
        var found = Bar.Find(World(WithAddress("20261125-0900-reviewed", "SAL-TK-1")), [], "0900-reviewed");

        Assert.Contains(found, f => f.NodeId == "demo/20261125-0900-reviewed");
    }

    [Fact]
    public void An_old_task_is_found_by_its_id_as_before_and_an_address_finds_nothing_of_it()
    {
        var old = WithAddress("old-1", null);

        Assert.Contains(Bar.Find(World(old), [], "old-1"), f => f.NodeId == "demo/old-1");
        Assert.DoesNotContain(Bar.Find(World(old), [], "SAL-TK-1"), f => f.NodeId == "demo/old-1");
    }

    [Fact]
    public void An_archived_task_is_found_by_its_address()
    {
        var archived = WithAddress("old-1", "SAL-TK-1", "something else");

        var found = Bar.Find(World(), [archived], "SAL-TK-1");

        Assert.Equal([("Archived task", "old-1")], found.Select(f => (f.Kind, f.TaskId!)));
    }
}
