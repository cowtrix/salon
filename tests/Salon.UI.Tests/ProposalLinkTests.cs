using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.World;
using Salon.UI.World.Widgets;

namespace Salon.UI.Tests;

/// <summary>What a proposal links to, and what a press on a link does.</summary>
public class ProposalLinkTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly TaskView Started = Samples.Running() with { Repository = "r", TaskId = "t1", Address = "TST-TK-1" };
    private static readonly string DeskId = WorldView.DeskNodeId("r");
    private static readonly string TaskNode = WorldView.TaskNodeId("r", "t1");

    private readonly ArchiveFeed _tasks = new() { Tasks = [Started], Archived = [Started with { TaskId = "t0", Address = "TST-TK-9" }] };
    private readonly ChattyFeed _feed = new();
    private readonly WorldSession _session = new();

    public ProposalLinkTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_tasks);
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton(_session);
        _feed.World = World(One, Two);
        _session.Show(_feed.World);
    }

    private static WorldView World(params Address[] plans)
    {
        var world = WorldView.Of([new("r")], [Started], plans.Select(address => new RepositoryPlan("r", new PlanView
        {
            Address = address,
            Title = "A plan",
            Runs = true,
            Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Waiting }],
        })));
        return new WorldView(world.Nodes.Select(n => n with { MayBeTalkedTo = n.Kind == NodeKind.Desk }), world.Links);
    }

    private static ProposalWidget Proposal(ProposalState state, string? taskId = "t1") =>
        new("Desk", At, "Fix", "Do it", "direct", 0, "alongside", "", state, taskId, "", Repository: "r", TaskAddress: taskId == "t1" ? "TST-TK-1" : null);

    private void Say(ProposalWidget widget) =>
        _feed.Conversations[DeskId] = new Conversation([new ConversationItem("p1", Widget: widget)]);

    private IRenderedComponent<ConversationView> Chat(ProposalWidget widget)
    {
        Say(widget);
        var node = _feed.World.Nodes.Single(n => n.Id == DeskId);
        return Render<ConversationView>(p => p.Add(x => x.Id, node.Id).Add(x => x.Node, node));
    }

    private IRenderedComponent<ProposalView> Card(ProposalWidget widget) =>
        Render<ProposalView>(p => p.Add(x => x.Item, new ConversationItem("p1", Widget: widget)));

    private static string[] Links(IRenderedComponent<ConversationView> cut) =>
        [.. cut.FindAll(".work-link").Select(link => link.TextContent)];

    [Fact]
    public void The_started_task_is_linked_on_the_folded_line_and_the_opened_card_and_a_press_does_not_fold_or_open_it()
    {
        var cut = Chat(Proposal(ProposalState.Approved));

        foreach (var open in new[] { "false", "true" })
        {
            Assert.Equal(open, cut.Find(".ended-line").GetAttribute("aria-expanded"));
            Assert.Equal(["TST-TK-1"], Links(cut));
            Assert.Empty(cut.FindAll("button button"));
            // The node is already selected from the first press on, and the column has been closed since.
            _session.CloseColumn();

            cut.Find("button.work-link").Click();

            Assert.Equal((TaskNode, true), (_session.Selected, _session.ColumnOpen));
            Assert.Equal(open, cut.Find(".ended-line").GetAttribute("aria-expanded"));
            if (open == "false")
            {
                cut.Find(".ended-line").Click();
            }
        }
    }

    [Theory]
    [InlineData(ProposalState.Open)]
    [InlineData(ProposalState.Declined)]
    [InlineData(ProposalState.Withdrawn)]
    [InlineData(ProposalState.Dropped)]
    public void A_proposal_that_started_nothing_links_no_task(ProposalState state)
    {
        var cut = Card(Proposal(state) with { Waits = ["TST-TK-1"], Opens = [new("TST-TK-1", "t1")] });

        Assert.Empty(cut.FindAll(".work-link"));
    }

    [Fact]
    public void An_archived_tasks_address_leads_to_its_page_and_a_removed_tasks_id_is_text()
    {
        var archived = Card(Proposal(ProposalState.Approved, "t0") with { TaskAddress = "TST-TK-9" });
        var removed = Card(Proposal(ProposalState.Approved, "gone"));

        Assert.Equal("r/r/tasks/t0", archived.Find("a.work-link").GetAttribute("href"));
        Assert.Empty(removed.FindAll(".work-link"));
        Assert.Equal("gone", removed.Find("code.address").TextContent);
    }

    [Fact]
    public void A_plan_the_task_writes_is_linked_once_the_world_has_it()
    {
        _feed.World = World();
        var cut = Chat(Proposal(ProposalState.Approved) with { Plan = "TST-PL-1" });
        Assert.DoesNotContain("TST-PL-1", cut.Markup);

        _feed.World = World(One);
        cut.InvokeAsync(_feed.Raise);

        cut.WaitForAssertion(() => Assert.Equal(["TST-TK-1", "TST-PL-1"], Links(cut)));
        cut.FindAll("button.work-link")[1].Click();
        Assert.Equal(WorldView.PlanNodeId("r", One), _session.Selected);
    }

    [Fact]
    public void A_started_rewriting_proposal_names_each_plan_once_and_all_of_them_on_its_folded_line()
    {
        var cut = Chat(Proposal(ProposalState.Approved) with { Plan = "TST-PL-1", Rewrites = "TST-PL-1, TST-PL-2" });

        Assert.Equal(["TST-TK-1", "TST-PL-1", "TST-PL-2"], Links(cut));
        cut.Find(".ended-line").Click();
        Assert.Equal(["TST-TK-1", "TST-PL-1", "TST-PL-2"], Links(cut));
        Assert.DoesNotContain("Rewrites", cut.FindAll("dt").Select(dt => dt.TextContent));
    }

    [Fact]
    public void What_a_proposal_mends_builds_and_rewrites_opens_what_the_world_has_and_is_text_otherwise()
    {
        var cut = Card(Proposal(ProposalState.Open, null) with { Mends = "TST-PL-1a", Builds = ["TST-PL-1a.1"], Rewrites = "TST-PL-2, TST-PL-9" });

        Assert.Equal(["TST-PL-1a", "TST-PL-1a.1", "TST-PL-2"], cut.FindAll(".work-link").Select(link => link.TextContent));
        Assert.Equal("TST-PL-9", cut.FindAll("dd > code.address").Single().TextContent);

        // A part of a step is opened in its step.
        cut.FindAll("button.work-link")[1].Click();

        Assert.Equal(WorldView.PlanStepNodeId("r", One, "a"), _session.Selected);
    }

    [Theory]
    [InlineData(ProposalState.Waiting)]
    [InlineData(ProposalState.Held)]
    public void What_a_proposal_awaits_opens_its_task_or_its_proposal_and_an_unknown_address_is_text(ProposalState state)
    {
        var cut = Card(Proposal(state, null) with
        {
            HeldWhy = state == ProposalState.Held ? "it was declined" : null,
            Waits = ["TST-TK-1", "TST-PR-2", "TST-PR-3"],
            Opens = [new("TST-TK-1", "t1"), new("TST-PR-2", Agent: DeskId, Item: "TST-PR-2")],
        });

        Assert.Equal(["TST-TK-1", "TST-PR-2"], cut.FindAll(".work-link").Select(link => link.TextContent));
        Assert.Contains("TST-PR-3", cut.FindAll("code.address").Select(code => code.TextContent));
        Assert.Contains("Waiting on", cut.Find("header").TextContent);

        cut.FindAll("button.work-link")[0].Click();
        Assert.Equal(TaskNode, _session.Selected);

        cut.FindAll("button.work-link")[1].Click();
        Assert.Equal((DeskId, "TST-PR-2"), (_session.ItemAsked?.Agent, _session.ItemAsked?.Item));
    }

    // The pages with a column keep the screen; the others go to one that has it. Only a phone's bar closes.
    [Theory]
    [InlineData("list", true, true)]
    [InlineData("list", true, false)]
    [InlineData("usage", false, true)]
    [InlineData("r/r/tasks/t1", false, false)]
    public async Task A_link_in_the_bar_opens_its_node_and_closes_only_a_narrow_windows_panel(string from, bool stays, bool narrow)
    {
        Say(Proposal(ProposalState.Approved));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(from);
        _session.Select(DeskId);
        _session.CloseColumn();
        var cut = Render<CommandBar>();
        await cut.InvokeAsync(() => cut.Instance.Narrowed(narrow));
        cut.Find("button.pin").Click();

        cut.Find("button.work-link").Click();

        Assert.Equal(narrow, cut.Find("button.pin").GetAttribute("aria-pressed") == "false");
        if (stays)
        {
            Assert.Equal((TaskNode, true), (_session.Selected, _session.ColumnOpen));
            Assert.Equal(navigation.BaseUri + from, navigation.Uri);
        }
        else
        {
            Assert.Equal($"{navigation.BaseUri}plane?at={Uri.EscapeDataString(TaskNode)}", navigation.Uri);
        }
    }
}
