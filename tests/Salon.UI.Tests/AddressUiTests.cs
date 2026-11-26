using Bunit;
using Salon.Core;
using Salon.Mock;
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
