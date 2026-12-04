using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>What the wheel, a press, a drag and the keys do to the plane.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlanePointerTests(ScriptFixture scripts)
{
    // The clicks the browser made, and those that got past the plane to the spot and to the document.
    private const string Clicks = """
        window.made = []; window.reached = [];
        addEventListener('click', e => made.push(e), true);
        for (const [heard, by] of [[document.querySelector('#spot'), 'spot'], [document.querySelector('.plane'), 'plane'], [document, 'document']]) {
          heard.addEventListener('click', () => reached.push(by));
        }
        """;

    private static readonly PageTarget Spot = PageTarget.Named("Spot");

    private static readonly PageTarget Key = PageTarget.Selected("#entry");

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test, reducedMotion: true);

    private static async Task<bool> PointedAsync(BrowserTab tab) => await tab.TextAsync("element.classList.contains('pointed')") == "true";

    private static string Kept(double x, double y, double zoom) =>
        FormattableString.Invariant($$"""sessionStorage.setItem('trial-view', JSON.stringify({ x: {{x}}, y: {{y}}, zoom: {{zoom}} }));""");

    /// <summary>What is in view after zooming from 300, 200 at 1 about the spot, 155, 105 from the plane's corner.</summary>
    private static void AssertZoomedAboutTheSpot(ToldView told, double zoom) => AssertView(told, 455 - 155 / zoom, 305 - 105 / zoom, zoom);

    [Theory]
    [InlineData(-200)]
    [InlineData(200)]
    public Task A_turn_of_the_wheel_zooms_about_the_pointer_tells_that_the_wheel_did_it_and_does_not_scroll_the_page(int turn) => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.WheelAsync(Spot, 0, turn);
        var told = await tab.NextToldAsync();

        AssertZoomedAboutTheSpot(told, Math.Exp(-turn * 0.0015));
        Assert.True(told.ByWheel);
        Assert.Equal(0, told.Passage);
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("0", await tab.TextAsync("scrollY"));
    });

    [Fact]
    public Task A_wheel_that_counts_in_lines_zooms_thirty_times_as_far_for_each() => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        // The browser's own wheel input counts in pixels alone, so this event is made in the page.
        await tab.EvaluateAsync("element.dispatchEvent(new WheelEvent('wheel', { deltaY: -10, deltaMode: 1, clientX: 255, clientY: 155, bubbles: true, cancelable: true }))");

        AssertZoomedAboutTheSpot(await tab.NextToldAsync(), Math.Exp(10 * 30 * 0.0015));
    });

    [Fact]
    public Task A_drag_pans_the_view_and_tells_of_it_once_without_the_wheel_even_after_a_turn() => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await tab.WheelAsync(Spot, 0, -200);
        var turned = await tab.NextToldAsync();
        Assert.True(turned.ByWheel);

        await tab.DragAsync(Spot, -100, -50);
        var dragged = await tab.NextToldAsync();

        AssertView(dragged, turned.X + 100 / turned.Zoom, turned.Y + 50 / turned.Zoom, turned.Zoom);
        Assert.False(dragged.ByWheel);
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("false", await tab.TextAsync("element.classList.contains('dragging')"));
    });

    [Fact]
    public Task A_drag_moves_the_picture_and_the_grid_with_the_pointer() => RunAsync(At(300, 200, 2), async tab =>
    {
        await tab.StartedAsync();

        await tab.DragAsync(Spot, -100, -50);

        AssertView(await tab.NextToldAsync(), 350, 225, 2);
        Assert.Equal("translate(-700px, -450px) scale(2)", await tab.TransformAsync());
        Assert.Equal("-700px -450px", await tab.TextAsync("element.style.backgroundPosition"));
    });

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(2, -2)]
    public Task A_move_of_under_four_points_is_a_click_and_moves_nothing(int dx, int dy) => RunAsync(With(before: Kept(300, 200, 1) + Clicks), async tab =>
    {
        await tab.StartedAsync();

        await tab.DragAsync(Spot, dx, dy);

        await tab.WaitUntilAsync("reached.includes('document')", "the click");
        Assert.Equal("spot,plane,document", await tab.TextAsync("reached.join()"));
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
    });

    [Theory]
    [InlineData(4, 0)]
    [InlineData(3, 3)]
    [InlineData(60, 40)]
    public Task The_click_that_ends_a_drag_reaches_nothing_and_the_next_one_does(int dx, int dy) => RunAsync(With(before: Kept(300, 200, 1) + Clicks), async tab =>
    {
        await tab.StartedAsync();

        await tab.DragAsync(Spot, dx, dy);

        AssertView(await tab.NextToldAsync(), 300 - dx, 200 - dy, 1);
        await tab.WaitUntilAsync("made.length === 1", "the click the browser makes as the drag ends");
        Assert.Equal("", await tab.TextAsync("reached.join()"));
        Assert.Equal("true", await tab.TextAsync("made[0].defaultPrevented"));

        await tab.ClickAsync(Spot);

        await tab.WaitUntilAsync("reached.includes('document')", "the next click");
        Assert.Equal("spot,plane,document", await tab.TextAsync("reached.join()"));
    });

    [Fact]
    public Task The_wheel_on_the_key_does_nothing_to_the_plane_and_is_left_to_the_key() => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.WheelAsync(Key, 0, 100);

        await tab.WaitUntilAsync("document.querySelector('.plane-key').scrollTop > 0", "the key scrolled");
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
        Assert.False(await PointedAsync(tab));
    });

    [Fact]
    public Task A_press_and_a_drag_on_the_key_do_nothing_to_the_plane_and_the_click_reaches_what_was_pressed() => RunAsync(
        With(before: Kept(300, 200, 1) + "window.pressed = 0; document.querySelector('#entry').addEventListener('click', () => pressed++);"),
        async tab =>
        {
            await tab.StartedAsync();

            await tab.ClickAsync(Key);
            await tab.WaitUntilAsync("pressed === 1", "the click on the key");
            await tab.DragAsync(Key, 100, -60);

            await tab.AssertNothingMoreToldAsync();
            Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
            Assert.False(await PointedAsync(tab));
        });

    [Theory]
    [InlineData("ArrowUp")]
    [InlineData("ArrowDown")]
    [InlineData("ArrowLeft")]
    [InlineData("ArrowRight")]
    [InlineData("Space")]
    public Task A_key_the_plane_moves_by_does_not_scroll_the_page_while_the_plane_has_the_focus(string key) => RunAsync(
        With(before: "window.prevented = []; addEventListener('keydown', e => prevented.push(e.defaultPrevented));"),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.EvaluateAsync("scrollTo(40, 40); element.focus({ preventScroll: true })");

            await tab.PressAsync(key);

            await tab.WaitUntilAsync("prevented.length === 1", "the key");
            await tab.PauseAsync();
            Assert.Equal("true", await tab.TextAsync("prevented.join()"));
            Assert.Equal("40,40", await tab.TextAsync("[scrollX, scrollY].join()"));
        });

    [Fact]
    public Task Other_keys_and_keys_on_something_inside_the_plane_are_left_to_the_browser() => RunAsync(
        With(before: "window.prevented = []; addEventListener('keydown', e => prevented.push(e.defaultPrevented));"),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.EvaluateAsync("element.focus()");
            await tab.PressAsync("Enter");
            await tab.PressAsync("Tab");
            await tab.EvaluateAsync("document.querySelector('#entry').focus()");
            await tab.PressAsync("ArrowDown");
            await tab.PressAsync("Space");

            await tab.WaitUntilAsync("prevented.length === 4", "the keys");
            Assert.Equal("false,false,false,false", await tab.TextAsync("prevented.join()"));
        });

    [Fact]
    public Task The_plane_is_marked_pointed_by_the_wheel_and_by_a_press_and_not_by_the_pointer_passing_over() => RunAsync(With(), async tab =>
    {
        await tab.StartedAsync();
        Assert.False(await PointedAsync(tab));
        await tab.HoverAsync(Spot);
        await tab.PressAsync("a");
        Assert.False(await PointedAsync(tab));

        await tab.WheelAsync(Spot, 0, 100);
        await tab.WaitUntilAsync("element.classList.contains('pointed')", "the mark after the wheel");

        await tab.EvaluateAsync("element.classList.remove('pointed')");
        await tab.ClickAsync(Spot);
        await tab.WaitUntilAsync("element.classList.contains('pointed')", "the mark after a press");
    });

    [Theory]
    [InlineData("ArrowUp", false)]
    [InlineData("ArrowDown", false)]
    [InlineData("ArrowLeft", false)]
    [InlineData("ArrowRight", false)]
    [InlineData("Space", false)]
    [InlineData("Enter", false)]
    [InlineData("Tab", false)]
    [InlineData("Escape", true)]
    [InlineData("a", true)]
    public Task A_key_that_moves_about_the_plane_takes_the_pointed_mark_and_no_other_does(string key, bool stays) => RunAsync(With(), async tab =>
    {
        await tab.StartedAsync();
        await tab.ClickAsync(Spot);
        await tab.WaitUntilAsync("element.classList.contains('pointed')", "the mark after a press");
        await tab.EvaluateAsync("element.focus(); window.heard = false; addEventListener('keyup', () => heard = true)");

        await tab.PressAsync(key);

        // Tab takes the focus on before the key is let go, which the window still hears.
        await tab.WaitUntilAsync("heard", "the key");
        Assert.Equal(stays, await PointedAsync(tab));
    });

    [Fact]
    public Task A_press_tells_of_a_turn_of_the_wheel_not_yet_told_before_the_press_goes_on_and_it_is_not_told_again() => RunAsync(
        // The wait before a report is drawn out, so that the press surely comes within it.
        With(before: Kept(300, 200, 1) + """
            const timer = window.setTimeout.bind(window);
            window.setTimeout = (run, ms) => timer(run, ms === 150 ? 3000 : ms);
            window.toldAtPress = [];
            addEventListener('pointerdown', () => toldAtPress.push(told.length));
            """),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.WheelAsync(Spot, 0, -200);
            await tab.WaitUntilAsync("element.classList.contains('pointed')", "the turn of the wheel");
            Assert.Equal("0", await tab.TextAsync("told.length"));

            await tab.ClickAsync(Spot);

            await tab.WaitUntilAsync("toldAtPress.length === 1", "the press");
            // The window hears the press on its way back up, after the plane has.
            Assert.Equal("1", await tab.TextAsync("toldAtPress.join()"));
            var told = await tab.NextToldAsync();
            AssertZoomedAboutTheSpot(told, Math.Exp(0.3));
            Assert.True(told.ByWheel);
            await tab.AssertNothingMoreToldAsync(3500);
        });

    [Fact]
    public Task A_press_with_no_turn_of_the_wheel_waiting_tells_nothing() => RunAsync(With(), async tab =>
    {
        await tab.StartedAsync();

        await tab.ClickAsync(Spot);

        await tab.AssertNothingMoreToldAsync();
    });
}
