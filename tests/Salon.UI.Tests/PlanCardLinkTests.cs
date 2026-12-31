using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>The plan's address on an escalation, an offer and a plan change.</summary>
public class PlanCardLinkTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly string DeskId = WorldView.DeskNodeId("r");

    private readonly ChattyFeed _feed = new();
    private readonly WorldSession _session = new();

    public PlanCardLinkTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed());
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton(_session);
        var plan = new PlanView
        {
            Address = One,
            Title = "A plan",
            Runs = true,
            Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Waiting }],
        };
        var world = WorldView.Of([new("r")], [], [new RepositoryPlan("r", plan)]);
        _feed.World = new WorldView(world.Nodes.Select(n => n with { MayBeTalkedTo = n.Kind == NodeKind.Desk }), world.Links);
        _session.Show(_feed.World);
    }

    private static Widget Card(string kind, bool ended) => kind switch
    {
        "escalation" => new EscalationWidget("Desk", At, "Stuck", "Why.", "It is stuck.", "r", One, "k", null, "a", null,
            ended ? EscalationState.Ended : EscalationState.Open),
        "offer" => new OfferWidget("Desk", At, "Try it", "It is ready.", "r", new(One, "a", null), null, ended ? "Done" : null),
        _ => new ChangeWidget("Desk", At, "r", One, 1, ended ? ChangeState.Declined : ChangeState.Open),
    };

    [Theory]
    [InlineData("escalation", false)]
    [InlineData("escalation", true)]
    [InlineData("offer", false)]
    [InlineData("offer", true)]
    [InlineData("change", false)]
    [InlineData("change", true)]
    public void A_cards_plan_address_opens_the_plan_and_leaves_an_opened_card_open(string kind, bool ended)
    {
        _feed.Conversations[DeskId] = new Conversation([new ConversationItem("c1", Widget: Card(kind, ended))]);
        var node = _feed.World.Nodes.Single(n => n.Id == DeskId);
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, node.Id).Add(x => x.Node, node));
        if (ended)
        {
            cut.Find(".ended-line").Click();
        }

        cut.Find("button.work-link").Click();

        Assert.Equal((WorldView.PlanNodeId("r", One), true), (_session.Selected, _session.ColumnOpen));
        if (ended)
        {
            Assert.Equal("true", cut.Find(".ended-line").GetAttribute("aria-expanded"));
            Assert.NotEmpty(cut.FindAll("button.work-link"));
        }
    }
}
