using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Pages;
using Salon.UI.Plane;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class FollowUpsDialogTests : PlaneContext
{
    private const string Demo = "demo";

    private IRenderedComponent<PlanePage> Page()
    {
        Open("plan-waits-on-you");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    private static void OpenDialog(IRenderedComponent<PlanePage> page, string repository = Demo) =>
        page.Find($"[id='{PlaneMark.ElementId(WorldView.FollowUpsNodeId(repository))}']").Click();

    private List<WorldNode> Plans => [.. World.World.Nodes.Where(n => n.Repository == Demo && n.Kind == NodeKind.Plan)];

    [Fact]
    public void The_control_above_a_repository_opens_its_follow_ups_in_groups()
    {
        var page = Page();

        OpenDialog(page);

        var dialog = page.Find(".followups-backdrop [role=dialog]");
        Assert.Equal("Follow-ups of demo", dialog.GetAttribute("aria-label"));
        Assert.Equal(["Ready", "Not yet due", "Failed"], page.FindAll(".followup-group").Select(g => g.GetAttribute("aria-label")));
        Assert.Equal(8, page.FindAll(".followups-backdrop .archive-row").Count);
    }

    [Fact]
    public async Task A_group_of_follow_ups_with_nothing_in_it_is_left_out()
    {
        var page = Page();
        await page.InvokeAsync(() => Session.Show(new WorldView(World.World.Nodes.Where(n => n.FollowUp?.State != FollowUpState.NotYetDue), World.World.Links)));

        OpenDialog(page);

        Assert.Equal(["Ready", "Failed"], page.FindAll(".followup-group").Select(g => g.GetAttribute("aria-label")));
    }

    [Fact]
    public void A_repository_with_no_follow_ups_lists_none_of_anothers()
    {
        var page = Page();

        OpenDialog(page, "atlas");

        Assert.Empty(page.FindAll(".followups-backdrop .archive-row"));
        Assert.Contains("No follow-ups.", page.Find(".followups-backdrop").TextContent);
    }

    private static string Control(string repository) => WorldView.FollowUpsNodeId(repository);

    private static string Standing(IRenderedComponent<PlanePage> page) => page.Find(".plane").GetAttribute("aria-activedescendant")!;

    private static Task Press(IRenderedComponent<PlanePage> page, string key) =>
        page.InvokeAsync(() => page.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key }));

    [Theory]
    [InlineData("Escape")]
    [InlineData("Close")]
    public void A_closed_dialog_leaves_the_focus_on_the_control_where_Enter_opens_it_again(string by)
    {
        var page = Page();
        OpenDialog(page);

        if (by == "Escape")
        {
            page.Find(".followups-backdrop [role=dialog]").KeyDown("Escape");
        }
        else
        {
            page.Find(".followups-backdrop .archive-close").Click();
        }

        Assert.Empty(page.FindAll(".followups-backdrop"));
        Assert.Equal(PlaneMark.ElementId(Control(Demo)), Standing(page));

        page.Find(".plane").KeyDown("Enter");

        Assert.NotEmpty(page.FindAll(".followups-backdrop"));
        Assert.Null(Session.Selected);
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public async Task A_picked_follow_up_leaves_a_key_to_open_its_dialog_again(string key)
    {
        var page = Page();
        OpenDialog(page);
        page.FindAll(".followups-backdrop .archive-row")[0].Click();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".followups-backdrop")));

        await Press(page, key);

        Assert.NotEmpty(page.FindAll(".followups-backdrop"));
    }

    [Theory]
    [InlineData("ArrowRight")]
    [InlineData("ArrowLeft")]
    public async Task The_arrows_leave_a_focused_follow_up_as_they_leave_its_control(string key)
    {
        var page = Page();
        await page.InvokeAsync(() => Session.FocusOn(Control(Demo)));
        await Press(page, key);
        var beside = Standing(page);
        Assert.NotEqual(PlaneMark.ElementId(Control(Demo)), beside);
        await page.InvokeAsync(() => Session.FocusOn(World.World.Children(Control(Demo)).First().Id));

        await Press(page, key);

        Assert.Equal(beside, Standing(page));
    }

    [Theory]
    [InlineData("crowded-repository")]
    [InlineData("review-loop")]
    public async Task The_arrows_stop_at_the_control_between_what_is_beside_it_both_ways(string scene)
    {
        Open(scene);
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var repository = World.World.Nodes.First(n => n.Kind == NodeKind.Repository).Id;
        var row = Session.Children(repository).ToList();
        var at = row.FindIndex(n => n.Kind == NodeKind.FollowUps);
        var (before, after) = (row[at - 1], row[at + 1]);
        List<string> stops = [PlaneMark.ElementId(before.Id), PlaneMark.ElementId(Control(repository)), PlaneMark.ElementId(after.Id)];
        // With a Board the Archive control stands beside it, before the follow-ups' control.
        if (before.Kind == NodeKind.Board)
        {
            stops.Insert(1, Salon.UI.Plane.Plane.ArchiveId(repository));
        }

        Assert.Equal(scene == "crowded-repository" ? 4 : 3, stops.Count);
        await page.InvokeAsync(() => Session.FocusOn(before.Id));

        foreach (var stop in stops.Skip(1))
        {
            await Press(page, "ArrowRight");
            Assert.Equal(stop, Standing(page));
        }

        foreach (var stop in Enumerable.Reverse(stops).Skip(1))
        {
            await Press(page, "ArrowLeft");
            Assert.Equal(stop, Standing(page));
        }
    }

    [Fact]
    public async Task The_list_stands_on_a_row_it_draws_where_the_focus_is_on_follow_ups_it_has_no_row_for()
    {
        var page = Page();
        await page.InvokeAsync(() => Session.Show(new WorldView(World.World.Nodes.Where(n => n.Parent != Control(Demo)), World.World.Links)));
        var desk = WorldView.DeskNodeId(Demo);

        // Where the list shows more than the Desk, it stands there and goes on to what is beside it.
        await page.InvokeAsync(() => Session.FocusOn(Control(Demo)));
        Assert.Equal((desk, false), Session.ListRow);
        await page.InvokeAsync(() => Session.PressListed("ArrowDown"));
        Assert.Equal(Session.Listed(Demo)[1].Id, Session.ListRow?.Id);

        // Where the Desk is all it shows, it stands on the repository and goes on to the next one.
        await page.InvokeAsync(() => Session.FocusOn(Control("atlas")));
        Assert.Equal(("atlas", false), Session.ListRow);
        await page.InvokeAsync(() => Session.PressListed("ArrowUp"));
        Assert.Equal((Demo, false), Session.ListRow);
    }

    [Fact]
    public void A_press_on_a_row_closes_the_dialog_and_selects_the_follow_up()
    {
        var page = Page();
        OpenDialog(page);

        page.FindAll(".followups-backdrop .archive-row").First(r => r.TextContent.Contains("As a picture")).Click();

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".followups-backdrop")));
        var selected = World.World.Find(Session.Selected!)!;
        Assert.Equal(NodeKind.FollowUp, selected.Kind);
        Assert.EndsWith("e.2", selected.Address);
    }

    [Fact]
    public void The_count_the_sidebar_shows_is_what_the_Desk_lists_as_waiting_on_you()
    {
        Page();
        var desk = World.World.Nodes.First(n => n.Kind == NodeKind.Desk && n.Repository == Demo);
        Session.Select(desk.Id);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var counted = World.World.Nodes.Count(n => n.Repository == Demo && WaitRule.Counted(n));
        Assert.Equal(6, counted);
        Assert.Equal(counted, column.FindAll(".waiting-list li").Count);
    }

    [Fact]
    public void A_follow_ups_row_under_the_Desks_waiting_list_shows_its_address_title_and_state()
    {
        Page();
        Session.Select(World.World.Nodes.First(n => n.Kind == NodeKind.Desk && n.Repository == Demo).Id);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var rows = column.FindAll(".waiting-list li").Select(row => row.TextContent).ToList();
        Assert.Contains(rows, row => row.Contains("DEM-PL-3d") && row.Contains("Print the page") && row.Contains("Mended, try again"));
        Assert.Contains(rows, row => row.Contains("DEM-FU-1") && row.Contains("Watch the nightly import"));
        Assert.DoesNotContain(rows, row => row.Contains("DEM-FU-2"));
    }

    private sealed class Marking : IPlanMoves
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> MarkFollowUpAsync(string repository, Address followUp, FollowUpMarkKind kind, string note)
        {
            Asked.Add($"{repository} {followUp} {kind} '{note}'");
            return Task.FromResult(new CommandOutcome(true, "Marked."));
        }
    }

    [Fact]
    public void A_follow_up_record_is_failed_from_its_column_once_it_has_a_note()
    {
        var moves = new Marking();
        Services.AddSingleton<IPlanMoves>(moves);
        Page();
        Session.Select(WorldView.FollowUpNodeId(Demo, "DEM-FU-1"));
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        void Fail() => column.FindAll("button").Single(button => button.TextContent.Trim() == "Fail step").Click();

        Fail();
        Fail();
        Assert.Empty(moves.Asked);
        column.Find("input[aria-label='Note on what failed']").Input("Rows are skipped.");
        Fail();

        Assert.Equal([$"{Demo} DEM-FU-1 Failed 'Rows are skipped.'"], moves.Asked);
    }

    [Fact]
    public void A_landed_plan_whose_mend_runs_is_listed_as_under_way_and_one_with_none_is_history()
    {
        Page();

        var mending = Assert.Single(Plans, p => p.Landed && World.World.Children(p.Id).Any(n => n.Kind == NodeKind.Task && n.Live));
        Assert.Equal(PlanGroup.Active, Session.GroupOf(mending));
        var over = Plans.Where(p => p.Landed && p.Id != mending.Id).ToList();
        Assert.NotEmpty(over);
        Assert.All(over, p => Assert.Equal(PlanGroup.History, Session.GroupOf(p)));
    }

    [Fact]
    public async Task A_landed_plan_with_nothing_left_to_you_stays_under_way_until_its_mend_ends()
    {
        var page = Page();
        var plan = new RepositoryPlan(Demo, new PlanView { Address = new("TST", "PL", 1), Title = "T", Landed = true, Finished = true });
        var id = WorldView.PlanNodeId(Demo, plan.Plan.Address);
        Task Mended(TaskView mend) => page.InvokeAsync(() => Session.Show(WorldView.Of([new(Demo)], [mend with { Plan = "TST-PL-1" }], [plan])));

        // Driven, so the mend asks nothing of the person and the plan is not listed for attention.
        await Mended(Samples.Running() with { DrivenBy = 4242 });
        Assert.Equal(PlanGroup.Active, Session.GroupOf(Session.World.Find(id)!));
        await page.InvokeAsync(() => Session.Select(WorldView.DeskNodeId(Demo)));
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        column.FindAll("[role=tab]").Single(tab => tab.TextContent.Contains("Plans")).Click();
        Assert.Contains("TST-PL-1", Assert.Single(column.FindAll(".desk-plans li")).TextContent);

        await Mended(MergeSamples.Merged());
        Assert.Equal(PlanGroup.History, Session.GroupOf(Session.World.Find(id)!));
    }

    [Fact]
    public async Task An_ended_plan_that_stays_on_the_plane_is_not_history_and_the_Desk_has_it_under_way()
    {
        var page = Page();
        var plan = new RepositoryPlan(Demo, new PlanView
        {
            Address = new("TST", "PL", 1), Title = "T", Finished = true,
            Steps = [new PlanStepView { Letter = "a", Text = "Read.", State = PlanStepState.Done, TaskIds = ["unread"] }],
        });
        // A log that cannot be read at all: a problem and no events.
        var unread = new TaskView { TaskId = "unread", Repository = Demo, Plan = "TST-PL-1", Problem = "line 1 cannot be read" };

        await page.InvokeAsync(() => Session.Show(WorldView.Of([new(Demo)], [unread], [plan])));

        var node = Session.World.Find(WorldView.PlanNodeId(Demo, plan.Plan.Address))!;
        Assert.True(Session.World.Stays(node));
        Assert.NotEqual(PlanGroup.History, Session.GroupOf(node));
        await page.InvokeAsync(() => Session.Select(WorldView.DeskNodeId(Demo)));
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        column.FindAll("[role=tab]").Single(tab => tab.TextContent.Contains("Plans")).Click();
        Assert.Contains("TST-PL-1", Assert.Single(column.FindAll(".desk-plans li")).TextContent);
    }
}
