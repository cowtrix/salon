using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

/// <summary>Which addresses in a text become links, and what a press on one does.</summary>
public class AddressLinkTests : BunitContext
{
    private static readonly TaskView Started = Samples.Running() with { Repository = "r", TaskId = "t1", Address = "TST-TK-1" };

    private readonly ArchiveFeed _tasks = new()
    {
        Repositories = [new("r", @"C:\work\r") { Prefix = "TST" }],
        Tasks = [Started],
        Archived = [Started with { TaskId = "t0", Address = "TST-TK-9" }],
    };

    private readonly ChattyFeed _feed = new();
    private readonly WorldSession _session = new();

    public AddressLinkTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_tasks);
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton(_session);
        Show(1);
    }

    private void Show(int plans)
    {
        _feed.World = WorldView.Of([new("r")], [Started], Enumerable.Range(1, plans).Select(number => new RepositoryPlan("r", new PlanView
        {
            Address = new Address("TST", "PL", number),
            Title = "A plan",
            Runs = true,
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Waiting },
                new PlanStepView { Letter = "b", Text = "The gate.", State = PlanStepState.Waiting, Gate = true },
            ],
        })));
        _session.Show(_feed.World);
    }

    private IRenderedComponent<MarkdownText> Draw(string text) =>
        Render<MarkdownText>(p => p.Add(m => m.Text, text).Add(m => m.Repository, "r"));

    private static string[] Links(IRenderedComponent<MarkdownText> cut) =>
        [.. cut.FindAll(".work-link").Select(link => link.TextContent)];

    private string NodeAt(string address) => _feed.World.Nodes.Single(n => n.Address == address).Id;

    [Theory]
    [InlineData("It is TST-TK-1.", "TST-TK-1")]
    [InlineData("It is TK-1.", "TK-1")]
    [InlineData("**Under PL-1a**, then `TST-PL-1a.2`", "PL-1a", "TST-PL-1a.2")]
    [InlineData("TST-TK-9 and TST-PL-1.", "TST-TK-9", "TST-PL-1")]
    public void An_address_salon_knows_is_a_link_that_keeps_what_was_written(string text, params string[] links) =>
        Assert.Equal(links, Links(Draw(text)));

    [Theory]
    [InlineData("TST-TK-99 is not known.")]
    [InlineData("SAL-TK-1 is another repository's.")]
    [InlineData("See PR-1.")]
    [InlineData("Run `git show TST-TK-1`.")]
    [InlineData("```\nTST-TK-1\n```")]
    [InlineData("It is in docs/TST-PL-1-links.md, on the branch salon/TST-PL-1.")]
    [InlineData("[TST-TK-1](https://example.com/TST-TK-1) and https://example.com/TST-TK-1")]
    public void Other_text_stays_as_written(string text) => Assert.Empty(Links(Draw(text)));

    [Fact]
    public void A_press_on_a_gates_address_opens_the_gate()
    {
        var cut = Draw("PL-1b waits on you.");

        cut.Find(".work-link").Click();

        Assert.Equal(NodeAt("TST-PL-1b"), _session.Selected);
    }

    [Fact]
    public void A_press_on_a_page_with_no_column_goes_to_the_plane()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("r/r/tasks/t1");
        var cut = Draw("PL-1b waits on you.");

        cut.Find(".work-link").Click();

        Assert.Equal($"{navigation.BaseUri}plane?at={Uri.EscapeDataString(NodeAt("TST-PL-1b"))}", navigation.Uri);
    }

    [Fact]
    public void An_archived_tasks_address_opens_its_page() =>
        Assert.Equal("r/r/tasks/t0", Draw("TST-TK-9 did it.").Find("a.work-link").GetAttribute("href"));

    [Fact]
    public void A_PR_address_opens_its_item_in_the_agents_conversation()
    {
        var desk = WorldView.DeskNodeId("r");
        _feed.World = new WorldView(_feed.World.Nodes.Select(n => n with { MayBeTalkedTo = n.Id == desk }), _feed.World.Links);
        _session.Show(_feed.World);
        _feed.Opened["TST-PR-1"] = (desk, "TST-PR-1");
        var cut = Draw("See TST-PR-1.");

        cut.Find(".work-link").Click();

        Assert.Equal((desk, "TST-PR-1"), _session.ItemAsked);
    }

    [Fact]
    public void An_address_becomes_a_link_once_its_thing_appears()
    {
        var cut = Draw("TST-PL-2 follows.");
        Assert.Empty(Links(cut));

        Show(2);
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal(["TST-PL-2"], Links(cut)));
    }

    [Fact]
    public void A_link_pressed_in_the_dialog_of_a_long_text_closes_it()
    {
        var cut = Render<LongText>(p => p
            .Add(t => t.Text, "The account.\n\nTST-TK-1 did it.\n\nNothing else.")
            .Add(t => t.Title, "Account")
            .Add(t => t.Repository, "r"));
        cut.Find(".long-preview, .long-open").Click();

        cut.Find(".text-modal .work-link").Click();

        Assert.Empty(cut.FindAll(".text-modal"));
    }
}
