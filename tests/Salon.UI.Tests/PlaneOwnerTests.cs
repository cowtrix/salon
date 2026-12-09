using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneOwnerTests
{
    private static readonly WorldView World = Scenes.Load("plan-tree")!.World;

    private static string Plan(int number) => WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, number));

    private static void AssertClearAtTheTop(WorldView world, string plan)
    {
        var layout = PlaneLayout.Of(world, plan);
        var box = layout.Bound!.Box;
        var owner = layout.Owner!;
        var room = PlaneLayout.OwnerBox(owner);

        Assert.True(room.Y > box.Y && room.Y + room.Height < box.CentreY);
        Assert.True(layout.NameLine < room.Y);
        Assert.True(Math.Abs(owner.X - box.CentreX) < box.Width / 4);
        Assert.All(layout.Marks, m => Assert.True(m.Y - PlaneShape.HeldReach(m.R) > room.Y + room.Height));
        Assert.All(layout.Proxies, p => Assert.True(
            p.Mark.X + p.Mark.R < room.X || p.Mark.X - p.Mark.R > room.X + room.Width || p.Mark.Y + p.Mark.R + 40 < room.Y || p.Mark.Y - p.Mark.R > room.Y + room.Height));
        var holder = layout.FlowIn!.Mark;
        var after = world.Links.Where(l => l.Kind == LinkKind.ComesBefore && world.Find(l.From)?.Parent == plan).Select(l => l.To).ToHashSet();
        Assert.All(layout.Marks.Where(m => !after.Contains(m.Id)), top => Assert.False(PlaneLayout.Crosses(holder, top, room)));
        Assert.All(
            world.Links.Where(l => layout.AcrossOf(l.Id) is not null),
            l => Assert.False(PlaneLayout.Crosses(layout.ProxyFor(world, l.From)!.Mark, layout.Find(l.To)!, room)));
        var picture = layout.Picture;
        Assert.True(picture.Y <= room.Y && picture.X <= room.X && picture.X + picture.Width >= room.X + room.Width);
        Assert.True(layout.Bounds.Holds(owner.X, owner.Y));
        Assert.Null(layout.Find(owner.Id));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_running_plans_owner_stands_at_the_top_of_its_square_clear_of_all_else(int plan) => AssertClearAtTheTop(World, Plan(plan));

    [Fact]
    public void An_owner_stands_just_aside_of_a_line_that_comes_down_the_middle()
    {
        var world = MadePlan.World(1, _ => [], live: true);

        AssertClearAtTheTop(world, MadePlan.Plan);

        var layout = PlaneLayout.Of(world, MadePlan.Plan);
        var owner = layout.Owner!;
        // The selected ring and the bold label reach about 44 to each side.
        var seen = new Box(owner.X - 56, owner.Y - owner.R, 112, (2 * owner.R) + 40);
        Assert.False(PlaneLayout.Crosses(layout.FlowIn!.Mark, Assert.Single(layout.Marks), seen));
        Assert.True(Math.Abs(owner.X - layout.Bound!.Box.CentreX) <= 80);
    }

    [Theory]
    [InlineData(NodeState.Passed, false)]
    [InlineData(NodeState.Failed, false)]
    [InlineData(NodeState.AwaitingHuman, false)]
    [InlineData(NodeState.Waiting, false)]
    [InlineData(NodeState.Waiting, true)]
    public void A_plan_that_does_not_run_has_no_owner(NodeState state, bool landed)
    {
        var made = MadePlan.World(2, s => s == 0 ? [] : [0], live: true);
        var world = new WorldView([.. made.Nodes.Select(n => n.Id == MadePlan.Plan ? n with { State = state, Landed = landed } : n)], made.Links);

        Assert.Null(PlaneLayout.Of(world, MadePlan.Plan).Owner);
    }

    [Fact]
    public void Only_a_plans_own_scene_has_an_owner()
    {
        Assert.Null(PlaneLayout.Of(World).Owner);
        Assert.Null(PlaneLayout.Of(World, $"{Plan(1)}/d").Owner);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void A_waiting_change_or_an_escalation_with_the_person_asks_for_them(bool change, bool escalated, bool asks)
    {
        var plan = new PlanView
        {
            Address = new Address("DEM", Addresses.Plan, 1),
            Runs = true,
            Change = change ? new PlanChangeView(1, "A step more.", []) : null,
            Escalations = [new PlanEscalationView("k", "step:a", "It failed.", escalated ? Escalations.User : "owner") { Open = true }],
        };

        var world = WorldView.Of([new WorldRepository("demo", false)], [], [new RepositoryPlan("demo", plan)]);

        Assert.Equal(asks, world.Find(Plan(1))!.AsksYou);
    }

    [Fact]
    public void The_mock_has_one_owner_taking_a_turn_and_one_waiting_on_the_person()
    {
        var feed = Scenes.Load("plan-tree")!;

        Assert.True(feed.Conversation(Plan(1))!.Answering);
        Assert.Empty(feed.Conversation(Plan(1))!.OpenWidgets);
        Assert.False(feed.Conversation(Plan(2))!.Answering);
        Assert.Single(feed.Conversation(Plan(2))!.OpenWidgets);
    }
}

public class PlaneOwnerMarkTests : PlaneContext
{
    private static readonly string Plan = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));

    /// <summary>A feed whose world stays as it is while what the owner's conversation says is changed.</summary>
    private sealed class OwnerFeed(MockWorld inner) : IWorldFeed
    {
        public Conversation? Owner { get; set; }

        public bool AsksYou { get; set; }

        public WorldView World => AsksYou
            ? new WorldView([.. inner.World.Nodes.Select(n => n.Id == Plan ? n with { AsksYou = true } : n)], inner.World.Links)
            : inner.World;

        public string? Notice => null;

        public DeskDetail? Desk(string nodeId) => null;

        public BoardDetail? Board(string nodeId) => null;

        public Conversation? Conversation(string id) => id == Plan ? Owner : null;

        public event Action? Changed;

        public void Raise() => Changed?.Invoke();
    }

    private OwnerFeed _feed = default!;

    private IRenderedComponent<PlanePage> Scene()
    {
        Open("plan-tree", w => _feed = new OwnerFeed(w));
        var cut = RenderPage();
        cut.InvokeAsync(() => Session.Select(Plan));
        cut.WaitForElement(".mark.owner");
        return cut;
    }

    private static string Spoken(IRenderedComponent<PlanePage> cut) => cut.Find(".mark.owner").GetAttribute("aria-label")!;

    [Fact]
    public void The_owner_is_labelled_and_says_when_it_takes_a_turn_though_the_world_stays_the_same()
    {
        var cut = Scene();

        Assert.Equal("Owner", cut.Find(".mark.owner .label").TextContent.Trim());
        Assert.Equal("Owner of DEM-PL-1", Spoken(cut));
        Assert.Empty(cut.FindAll(".mark.owner .sign"));

        _feed.Owner = new Conversation([]) { Answering = true };
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("Owner of DEM-PL-1, running", Spoken(cut)));
        Assert.Single(cut.FindAll(".mark.owner .sign-running"));

        _feed.Owner = new Conversation([]);
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".mark.owner .sign")));
    }

    [Fact]
    public void The_owner_waits_on_the_person_for_an_open_widget_or_what_the_plan_asks()
    {
        var cut = Scene();

        _feed.Owner = new Conversation([new ConversationItem("w1", null, new AskWidget("Owner", DateTimeOffset.UnixEpoch, "Which?", "", "b", AskState.Open, []))]) { Answering = true };
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("Owner of DEM-PL-1, running, waiting on you", Spoken(cut)));
        Assert.Single(cut.FindAll(".mark.owner .sign-awaiting"));

        _feed.Owner = null;
        _feed.AsksYou = true;
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("Owner of DEM-PL-1, waiting on you", Spoken(cut)));
    }

    [Fact]
    public void Pressing_the_owner_selects_the_plan_and_leaves_its_scene_shown()
    {
        var cut = Scene();
        cut.InvokeAsync(() => Session.Select($"{Plan}/e"));
        cut.WaitForAssertion(() => Assert.Equal("false", cut.Find(".mark.owner").GetAttribute("aria-pressed")));

        cut.Find(".mark.owner").Click();

        Assert.Equal(Plan, Session.Selected);
        Assert.Equal(Plan, Session.Scope);
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find(".mark.owner").GetAttribute("aria-pressed")));
    }
}
