using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.UI;

namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// Salon's own page over a made-up world, served by the built salon: the components' markup and the page's scripts
/// together. A test fails on any error the page throws.
/// </summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class MockPageTests(ScriptFixture scripts, MockPageServer server) : IClassFixture<MockPageServer>
{
    // The first answer of a server just started, and its circuit, may take longer than a wait on a page of the test's own.
    private static readonly TimeSpan ServerWait = TimeSpan.FromSeconds(30);

    private const string Shown = "document.querySelector('.bar-panel').checkVisibility()";
    private const string View = "document.querySelector('.plane-view').style.transform";
    private const string Kept = "sessionStorage.getItem('salon.plane.view')";

    private static readonly PageTarget Plane = PageTarget.Selected(".plane");
    private static readonly PageTarget StandIn = PageTarget.Selected(".bar-wrap [data-bar-open]");

    private WorldNode Desk => server.World.Nodes.Single(n => n.Kind == NodeKind.Desk);

    private WorldNode OnlyTask =>server.World.Nodes.Single(n => n.Kind == NodeKind.Task);

    [Fact]
    public Task The_bars_panel_opens_on_its_stand_in_closes_on_Escape_and_opens_on_a_stroke() => RunAsync(async tab =>
    {
        Assert.False(await IsAsync(tab, Shown));

        await tab.ClickAsync(StandIn);
        await UntilAsync(tab, $"{Shown} && document.activeElement.matches('textarea.bar-input')", "the panel open with the box focused");

        await tab.PressAsync("Escape");
        await UntilAsync(tab, $"!{Shown} && document.activeElement.matches('[data-bar-open]')", "the panel shut with the stand-in focused");

        await tab.PressAsync("/");
        await UntilAsync(tab, $"{Shown} && document.activeElement.matches('textarea.bar-input') && document.activeElement.value === '/'", "the panel open on the stroke");
        // The list is the server's, so the stroke the script wrote has reached the component.
        await UntilAsync(tab, "document.querySelector('.bar-panel .commands-offered')?.checkVisibility()", "the commands offered");
    });

    [Fact]
    public Task A_click_on_a_mark_found_by_its_spoken_name_selects_it() => RunAsync(async tab =>
    {
        var name = Spoken(Desk);
        await UntilAsync(tab, $"{Mark(name)}?.getAttribute('aria-pressed') === 'false'", $"the mark \"{name}\", not selected");

        await tab.ClickAsync(PageTarget.Named(name, "button"));

        await UntilAsync(tab, $"{Mark(name)}.getAttribute('aria-pressed') === 'true' && new URLSearchParams(location.search).get('at') === {Js(Desk.Id)}", "the mark selected");
        Assert.Equal("1", await ValueAsync(tab, "document.querySelectorAll('.plane [aria-pressed=\"true\"]').length"));
    });

    [Fact]
    public Task A_turn_of_the_wheel_zooms_the_planes_view() => RunAsync(async tab =>
    {
        var (_, _, zoom) = await ViewAsync(tab);

        await tab.WheelAsync(Plane, 0, -200);

        await UntilAsync(tab, $"new DOMMatrix({View}).a > {Number(zoom * 1.1)}", "the view zoomed in");
    });

    [Fact]
    public Task A_drag_that_begins_on_a_mark_moves_the_planes_view_and_selects_nothing() => RunAsync(async tab =>
    {
        var name = Spoken(Desk);
        await UntilAsync(tab, Mark(name), $"the mark \"{name}\"");
        var (x, y, zoom) = await ViewAsync(tab);
        var address = await ValueAsync(tab, "location.href");

        await tab.DragAsync(PageTarget.Named(name, "button"), 120, 60);

        await UntilAsync(
            tab,
            $"(m => Math.abs(m.e - {Number(x + 120)}) < 1 && Math.abs(m.f - {Number(y + 60)}) < 1 && Math.abs(m.a - {Number(zoom)}) < 0.001)(new DOMMatrix({View}))",
            "the view moved with the pointer");
        // That nothing is selected can only be seen by giving a selection the time to show.
        await Task.Delay(1000);
        Assert.Equal("0", await ValueAsync(tab, "document.querySelectorAll('.plane [aria-pressed=\"true\"]').length"));
        Assert.Equal(address, await ValueAsync(tab, "location.href"));
    });

    [Fact]
    public Task Going_into_a_task_passes_to_its_scene_and_comes_to_rest_with_its_parts_in_view() => RunAsync(async tab =>
    {
        var name = Spoken(OnlyTask);
        var parts = server.World.Children(OnlyTask.Id).Select(Spoken).ToList();
        Assert.NotEmpty(parts);
        await UntilAsync(tab, Mark(name), $"the mark \"{name}\"");
        await tab.EvaluateAsync($$"""
            window.passed = new Set();
            window.before = {{Kept}};
            new MutationObserver(() => passed.add({{View}}))
                .observe(document.querySelector('.plane-view'), { attributes: true, attributeFilter: ['style'] });
            """);

        await tab.ClickAsync(PageTarget.Named(name, "button"));

        await UntilAsync(tab, $"document.querySelector('.plane .bound')?.getAttribute('aria-label') === {Js(name)}", "the task's scene");
        // The module keeps the view once it has come to rest.
        await UntilAsync(
            tab,
            $"{Kept} !== before && (k => (m => Math.abs(m.e + k.x * k.zoom) < 0.5 && Math.abs(m.f + k.y * k.zoom) < 0.5)(new DOMMatrix({View})))(JSON.parse({Kept}))",
            "the view at rest");
        var rest = await ValueAsync(tab, View);
        await Task.Delay(500);
        Assert.Equal(rest, await ValueAsync(tab, View));
        Assert.True(int.Parse(await ValueAsync(tab, "passed.size"), CultureInfo.InvariantCulture) > 3, "The view cut to the scene without passing to it.");
        Assert.Equal("", await ValueAsync(tab, OutOfView(parts)));
        foreach (var part in parts)
        {
            // Refused where the part is out of the window or something lies over it.
            await tab.FindAsync(PageTarget.Named(part, "button"));
        }
    });

    [Fact]
    public Task The_page_with_the_plane_is_no_taller_than_the_window() => RunAsync(async tab =>
        Assert.Equal("0", await ValueAsync(tab, "document.documentElement.scrollHeight - innerHeight")));

    /// <summary>Opens the plane and waits for the server to have made it live and both scripts to have started.</summary>
    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.VisitAsync(
        server.Origin + "/plane",
        async tab =>
        {
            await UntilAsync(tab, "document.querySelector('.plane.ready .mark')", "the plane ready with its marks drawn");
            // Only the started bar takes Enter in its box, and in an empty box it does nothing else.
            await UntilAsync(
                tab,
                "!document.querySelector('textarea.bar-input').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }))",
                "the bar started");
            await test(tab);
        },
        width: 1200, height: 800, reducedMotion: false);

    private string Spoken(WorldNode node) => WorldSession.SpokenName(node, server.World);

    private static string Js(string text) => JsonSerializer.Serialize(text);

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The mark of that spoken name, as an expression of the page's.</summary>
    private static string Mark(string name) =>
        $"[...document.querySelectorAll('.plane .mark')].find(m => m.getAttribute('aria-label') === {Js(name)})";

    /// <summary>The names of those of the marks that are not drawn whole within the plane.</summary>
    private static string OutOfView(IReadOnlyList<string> names) => $$"""
        (() => {
            const plane = document.querySelector('.plane').getBoundingClientRect();
            return {{JsonSerializer.Serialize(names)}}.filter(name => {
                const body = [...document.querySelectorAll('.plane .mark:not(.proxy)')].find(m => m.getAttribute('aria-label') === name)?.querySelector('.body');
                const r = body?.getBoundingClientRect();
                return !r || r.width === 0 || r.left < plane.left || r.top < plane.top || r.right > plane.right || r.bottom > plane.bottom;
            }).join('; ');
        })()
        """;

    private static Task UntilAsync(BrowserTab tab, string expression, string awaited) => tab.WaitUntilAsync(expression, awaited, ServerWait);

    private static async Task<bool> IsAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.GetValue<bool>();

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    /// <summary>Where the plane's view stands on the page: how far it is moved and how far zoomed.</summary>
    private static async Task<(double X, double Y, double Zoom)> ViewAsync(BrowserTab tab)
    {
        var values = (await ValueAsync(tab, $"(m => [m.e, m.f, m.a].join(' '))(new DOMMatrix({View}))"))
            .Split(' ').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        return (values[0], values[1], values[2]);
    }
}
