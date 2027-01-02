using System.Text.Json;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class MarkTipTests : BunitContext
{
    private static readonly Mark Place = new("t", 10, 10, 30);

    private static WorldNode Task() =>
        new() { Id = "demo/t-1", Kind = NodeKind.Task, Address = "SAL-TK-1", Label = "Fix the login", State = NodeState.Running, Repository = "demo" };

    private IRenderedComponent<PlaneMark> Draw(WorldNode node, string? after = null, string? joined = null, string? proxy = null)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<PlaneMark>(p => p.Add(x => x.Node, node).Add(x => x.Place, Place).Add(x => x.After, after).Add(x => x.Joined, joined).Add(x => x.Proxy, proxy));
    }

    private static IEnumerable<(string Name, string Value)> Rows(IRenderedComponent<PlaneMark> mark) =>
        JsonSerializer.Deserialize<string[][]>(mark.Find("g.mark").GetAttribute("data-tip-rows") ?? "[]")!.Select(r => (r[0], r[1]));

    [Fact]
    public void A_mark_is_titled_by_its_address_with_rows_for_its_whole_name_and_facts_and_its_spoken_name_stays_in_the_svg_title()
    {
        var node = Task() with { Tokens = 12345, WaitingFor = WorldNode.WaitingForResources };

        var mark = Draw(node, after: "SAL-PL-1a, SAL-PL-1b");

        var shown = mark.Find("g.mark");
        Assert.Equal("SAL-TK-1", shown.GetAttribute("data-tip"));
        Assert.Equal(
            [("Name", "Fix the login"), ("State", "running"), ("Tokens", "12,345"), ("Waits on", "waiting: resources; SAL-PL-1a, SAL-PL-1b")],
            Rows(mark));
        Assert.Equal(WorldSession.SpokenName(node), mark.Find("g.mark > title").TextContent);
        Assert.NotEqual(shown.GetAttribute("data-tip"), mark.Find("g.mark > title").TextContent);
        Assert.Equal(WorldSession.SpokenName(node), shown.GetAttribute("aria-label"));
    }

    [Fact]
    public void A_fact_that_is_not_known_has_no_row_and_a_mark_with_no_facts_has_no_tip()
    {
        var mark = Draw(Task());

        Assert.Equal(["Name", "State"], Rows(mark).Select(r => r.Name));

        var desk = Draw(new WorldNode { Id = "demo/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "demo" });

        Assert.Null(desk.Find("g.mark").GetAttribute("data-tip"));
        Assert.Null(desk.Find("g.mark").GetAttribute("data-tip-rows"));
    }

    [Theory]
    [InlineData(WaitCause.Plan, "waiting")]
    // As for a step that can no longer be met: who holds the matter is waited on, not the plan that is named.
    [InlineData(WaitCause.Owner, "waiting: the owner")]
    public void A_waiting_plans_tip_gives_its_cause_once_and_never_hides_it(WaitCause cause, string state)
    {
        var plan = new PlanView
        {
            Address = new Address("SAL", Addresses.Plan, 1),
            Title = "T",
            Runs = true,
            Doing = new(PlanDoingKind.Waiting, "Waiting for SAL-PL-3") { State = "Waits on a plan", Cause = WaitCause.Plan },
        };
        var node = WorldView.Of([new("demo")], [], [new RepositoryPlan("demo", plan)]).Nodes.Single(n => n.Kind == NodeKind.Plan);

        var rows = Rows(Draw(node with { Cause = cause }));

        Assert.Contains(("State", state), rows);
        Assert.Contains(("Waits on", "Waiting for SAL-PL-3"), rows);
    }

    [Fact]
    public void The_tip_of_a_plan_whose_owner_takes_a_turn_gives_no_wait()
    {
        var plan = new PlanView
        {
            Address = new Address("SAL", Addresses.Plan, 1),
            Title = "T",
            Runs = true,
            Doing = new(PlanDoingKind.Waiting, "Waiting for the usage limit") { State = PlanDoing.UsageLimit, Cause = WaitCause.UsageLimit, Resumes = DateTimeOffset.UnixEpoch },
        };
        var nodes = WorldView.Of([new("demo")], [], [new RepositoryPlan("demo", plan)]).Nodes;

        var turned = WorldView.PausingOverTurns(nodes, new HashSet<string>([WorldView.PlanNodeId("demo", plan.Address)]));

        var rows = Rows(Draw(turned.Single(n => n.Kind == NodeKind.Plan)));
        Assert.Contains(("State", "running"), rows);
        Assert.DoesNotContain(rows, r => r.Name is "Waits on" or "Resets");
    }

    [Fact]
    public void A_proxy_has_a_row_for_what_is_at_its_other_end()
    {
        var mark = Draw(Task(), joined: "SAL-PL-1a, SAL-PL-1c", proxy: "k");

        Assert.Equal(("Joined to", "SAL-PL-1a, SAL-PL-1c"), Rows(mark).Last());
    }

    [Fact]
    public void The_tip_of_a_mark_changes_when_its_node_or_what_it_waits_on_does()
    {
        var mark = Draw(Task());
        Assert.DoesNotContain("Tokens", Rows(mark).Select(r => r.Name));

        mark.Render(p => p.Add(x => x.Node, Task() with { Tokens = 2000 }).Add(x => x.Place, Place));
        Assert.Contains(("Tokens", "2,000"), Rows(mark));

        mark.Render(p => p.Add(x => x.Node, Task() with { Tokens = 2000 }).Add(x => x.Place, Place).Add(x => x.After, "SAL-PL-1a"));
        Assert.Contains(("Waits on", "SAL-PL-1a"), Rows(mark));

        mark.Render(p => p.Add(x => x.Node, Task() with { Tokens = 2000, State = NodeState.Passed }).Add(x => x.Place, Place).Add(x => x.After, (string?)null));
        Assert.Contains(("State", "passed"), Rows(mark));
        Assert.DoesNotContain("Waits on", Rows(mark).Select(r => r.Name));
    }

    [Fact]
    public void A_world_finds_what_a_node_comes_after_and_has_not_done()
    {
        var step = (string id, NodeState state) => new WorldNode { Id = id, Kind = NodeKind.PlanStep, Address = id, State = state };
        var world = new WorldView(
            [step("a", NodeState.Passed), step("b", NodeState.Running), step("c", NodeState.Waiting)],
            [new("a", "c", LinkKind.ComesBefore, LinkState.Done), new("b", "c", LinkKind.ComesBefore, LinkState.Live)]);

        Assert.Equal("b", NodeTips.After(world, world.Find("c")!));
        Assert.Null(NodeTips.After(world, world.Find("a")!));
    }
}

public class ColumnTipTests : PlaneContext
{
    private static IEnumerable<(string Name, string Value)> Rows(AngleSharp.Dom.IElement element) =>
        JsonSerializer.Deserialize<string[][]>(element.GetAttribute("data-tip-rows") ?? "[]")!.Select(r => (r[0], r[1]));

    [Fact]
    public void The_tasks_of_a_step_are_each_titled_by_address_with_their_state()
    {
        Open("plan-tree");
        var step = World.World.Nodes.First(n => n.Kind == NodeKind.PlanStep && World.World.Children(n.Id).Count(c => c.Kind == NodeKind.Task) > 1);
        Session.Select(step.Id);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var tasks = World.World.Children(step.Id).Where(n => n.Kind == NodeKind.Task).ToList();
        var items = column.FindAll(".step-tasks li");
        Assert.Equal(tasks.Count, items.Count);
        Assert.Equal(tasks.Select(t => t.Address), items.Select(i => i.GetAttribute("data-tip")));
        Assert.All(items, i => Assert.Equal("State", Rows(i).First().Name));
    }
}
