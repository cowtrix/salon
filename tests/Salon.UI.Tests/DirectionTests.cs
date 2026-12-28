using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.World;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>The made-up world with its tasks, agents and Desks named in a script that reads right to left.</summary>
internal sealed class NamedWorldFeed(MockWorld inner, WorldView world) : IWorldFeed
{
    public event Action? Changed { add { inner.Changed += value; } remove { inner.Changed -= value; } }

    public WorldView World => world;

    public string? Notice => null;

    public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

    public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

    public Conversation? Conversation(string id) => inner.Conversation(id);
}

internal static class Isolation
{
    public const string Name = "\u05E9\u05DC\u05D5\u05DD";

    private static string Css() => Regex.Replace(File.ReadAllText(Path.Combine(Source.UI, "wwwroot", "salon.css")), @"/\*.*?\*/", "", RegexOptions.Singleline);

    /// <summary>The selectors of the stylesheet's rules that isolate their contents for direction.</summary>
    public static IReadOnlyList<string> Selectors { get; } =
        [.. Regex.Matches(Css(), @"([^{}]+)\{([^}]*)\}")
            .Where(m => Regex.IsMatch(m.Groups[2].Value, @"unicode-bidi\s*:\s*isolate\b"))
            .SelectMany(m => m.Groups[1].Value.Split(',').Select(s => s.Trim()))];

    /// <summary>True when the element, or one around it, is a bdi or is matched by a selector that isolates.</summary>
    public static bool IsIsolated(IElement element)
    {
        for (var at = element; at is not null; at = at.ParentElement)
        {
            if (at.LocalName == "bdi" || Selectors.Any(s => at.Matches(s)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The elements that directly hold text in which the name is drawn.</summary>
    public static List<IElement> Drawn(INode root, string name)
    {
        var found = new List<IElement>();
        Walk(root, name, found);
        return found;
    }

    private static void Walk(INode node, string name, List<IElement> found)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child is IText { Data: var text } && text.Contains(name, StringComparison.Ordinal) && child.ParentElement is { LocalName: not "title" } holder && !found.Contains(holder))
            {
                found.Add(holder);
            }
            else
            {
                Walk(child, name, found);
            }
        }
    }

    public static string Describe(IElement element) => $"<{element.LocalName} class=\"{element.ClassName}\"> in {element.ParentElement?.LocalName}.{element.ParentElement?.ClassName}: {element.TextContent.Trim()}";
}

public class StylesheetIsolationTests
{
    [Fact]
    public void The_stylesheet_isolates_every_place_a_name_is_drawn_that_markup_does_not_wrap_in_a_bdi()
    {
        string[] wanted = [".column-head h2", ".task-head h1", ".what", ".column-crumbs li", ".waiting-list li", ".desk-plans li", ".bar-list button", ".mark .label", ".bar-to b", ".column .talk .message"];

        Assert.All(wanted, selector => Assert.Contains(selector, Isolation.Selectors));
    }

    [Theory]
    [InlineData(".bar-to b", "<span class='bar-to'>To <b>x</b></span>", "b")]
    [InlineData(".column .talk .message", "<div class='column'><div class='talk'><button class='message'>Message x</button></div></div>", "button")]
    [InlineData(".what", "<span class='what'>x</span>", "span")]
    public async Task An_element_the_stylesheet_names_is_found_isolated_and_a_bare_one_is_not(string selector, string html, string tag)
    {
        var context = AngleSharp.BrowsingContext.New(AngleSharp.Configuration.Default);
        var document = await context.OpenAsync(r => r.Content("<body>" + html + "<span id=bare>x</span></body>"));

        Assert.Contains(selector, Isolation.Selectors);
        Assert.True(Isolation.IsIsolated(document.QuerySelector(tag)!));
        Assert.False(Isolation.IsIsolated(document.QuerySelector("#bare")!));
    }
}

public class DirectionTests : PlaneContext
{
    private WorldView _named = null!;

    public DirectionTests()
    {
        var scene = Scenes.Load("questions")!;
        _named = new WorldView([.. scene.World.Nodes.Select(n => n.Kind is NodeKind.Task or NodeKind.Agent or NodeKind.Desk or NodeKind.Check or NodeKind.Gate ? n with { Label = Isolation.Name, Icon = null } : n)], scene.World.Links);
        Open("questions", feed: world => new NamedWorldFeed(world, _named), show: false);
        Session.Show(_named);
    }

    private static void AssertEveryPlaceIsolated(IEnumerable<INode> nodes, int atLeast) =>
        AssertEveryPlaceIsolated(nodes.SelectMany(n => Isolation.Drawn(n, Isolation.Name)).ToList(), atLeast);

    private static void AssertEveryPlaceIsolated(INode root, int atLeast) =>
        AssertEveryPlaceIsolated(Isolation.Drawn(root, Isolation.Name), atLeast);

    private static void AssertEveryPlaceIsolated(List<IElement> places, int atLeast)
    {

        Assert.True(places.Count >= atLeast, $"Expected the name drawn in at least {atLeast} places; found {places.Count}.");
        Assert.All(places, place => Assert.True(Isolation.IsIsolated(place), $"Not isolated: {Isolation.Describe(place)}"));
    }

    [Fact]
    public void In_the_column_the_name_is_drawn_only_inside_an_isolating_element_for_a_task_with_a_conversation_and_for_a_desk()
    {
        WithCommands();
        var task = _named.Nodes.First(n => n.Kind == NodeKind.Task);
        Session.Select(task.Id);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.NotNull(column.FindAll(".toolbar .message").FirstOrDefault());
        AssertEveryPlaceIsolated(column.Nodes, 2);

        var desk = _named.Nodes.First(n => n.Kind == NodeKind.Desk && n.Repository == task.Repository);
        Session.Select(desk.Id);
        var deskColumn = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        AssertEveryPlaceIsolated(deskColumn.Nodes, 2);
    }

    [Fact]
    public void In_the_column_a_desk_with_a_task_that_waits_on_the_person_draws_the_name_in_its_waiting_list_isolated()
    {
        WithCommands();
        var waiting = _named.Nodes.First(n => n.Kind == NodeKind.Task && n.WaitsOnHuman);
        var desk = _named.Find(WorldView.DeskNodeId(waiting.Repository!))!;
        Session.Select(desk.Id);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var items = column.FindAll(".waiting-list li");

        Assert.NotEmpty(items);
        Assert.All(items.Where(i => i.TextContent.Contains(Isolation.Name, StringComparison.Ordinal)), i => Assert.True(Isolation.IsIsolated(i), Isolation.Describe(i)));
        AssertEveryPlaceIsolated(column.Nodes, 2);
    }

    [Fact]
    public void In_the_column_the_heading_of_a_selected_link_draws_the_names_it_joins_isolated()
    {
        WithCommands();
        var link = _named.Links.First(l => _named.Find(l.From)?.Label == Isolation.Name || _named.Find(l.To)?.Label == Isolation.Name);
        Session.Select(link.Id);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var heading = column.Find(".column-head h2");
        Assert.Contains(Isolation.Name, heading.GetAttribute("aria-label"));
        Assert.True(Isolation.IsIsolated(heading));
    }

    [Fact]
    public void In_the_column_the_buttons_of_a_selected_links_from_and_to_draw_the_names_isolated()
    {
        WithCommands();
        var link = _named.Links.First(l => _named.Find(l.From)?.Label == Isolation.Name && _named.Find(l.To)?.Label == Isolation.Name);
        Session.Select(link.Id);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var buttons = column.FindAll(".facts dd button.as-link");

        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, b => Assert.Contains(Isolation.Name, b.TextContent));
        Assert.All(buttons, b => Assert.True(Isolation.IsIsolated(b), Isolation.Describe(b)));
        Assert.Contains(".column .facts dd", Isolation.Selectors);
        AssertEveryPlaceIsolated(column.Find("dl.facts"), 2);
    }

    [Fact]
    public void In_the_outline_the_name_is_drawn_only_inside_an_isolating_element()
    {
        foreach (var node in _named.Nodes.Where(n => n.Kind == NodeKind.Task))
        {
            Session.Open(node.Id);
        }

        var outline = Render<Outline>(p => p.Add(x => x.World, _named).Add(x => x.Session, Session));

        AssertEveryPlaceIsolated(outline.Nodes, 3);
    }

    [Fact]
    public void In_the_task_heading_the_name_is_drawn_inside_an_isolating_element()
    {
        var task = Samples.AtGate() with { Name = Isolation.Name };

        var detail = Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Folder, @"C:\work\demo"));

        var heading = detail.Find(".task-head h1");
        Assert.Contains(Isolation.Name, heading.TextContent);
        AssertEveryPlaceIsolated(detail.Nodes, 1);
    }

    [Fact]
    public async Task On_the_plane_the_name_is_drawn_inside_an_isolating_element()
    {
        // A task with an address is named by it on the plane; one with none is named by its title.
        var unaddressed = new WorldView([.. _named.Nodes.Select(n => n.Kind == NodeKind.Task ? n with { Address = null } : n)], _named.Links);
        Session.Show(unaddressed);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, unaddressed).Add(x => x.Session, Session));
        await Settle(cut, 1, World.Repositories[0].Key);

        AssertEveryPlaceIsolated(cut.Nodes, 1);
    }

    [Fact]
    public void In_the_bar_the_listeners_name_and_every_found_name_are_drawn_inside_an_isolating_element()
    {
        WithCommands();
        var agent = _named.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });
        Session.Select(agent.Id);
        var bar = Render<CommandBar>();
        Assert.Contains(Isolation.Name, bar.Find(".bar-to").TextContent);
        AssertEveryPlaceIsolated(bar.Find(".bar-to"), 1);

        bar.Find("textarea.bar-input").Input($"/find {Isolation.Name}");

        var found = bar.FindAll("ul.found li button");
        Assert.NotEmpty(found);
        AssertEveryPlaceIsolated(bar.Find("ul.found"), found.Count);
        Assert.All(found, button => Assert.Contains(Isolation.Name, button.QuerySelector("bdi")!.TextContent));
    }

    [Fact]
    public void A_name_in_a_plain_element_is_caught_by_the_check()
    {
        var plain = Render<Salon.UI.Components.StatusBadge>(p => p.Add(x => x.Kind, "passed").Add(x => x.Text, Isolation.Name));

        var places = Isolation.Drawn(plain.Find("*"), Isolation.Name);

        Assert.NotEmpty(places);
        Assert.All(places, place => Assert.False(Isolation.IsIsolated(place)));
    }
}
