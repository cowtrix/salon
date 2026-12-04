using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>How the view moves: a glide to a box, the closing in of a turn of the wheel, and what ends either.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlaneMotionTests(ScriptFixture scripts)
{
    // At 1 the view's middle is 400, 250; the box is shown at 2 from 600, 400, its middle at 750, 500.
    private const string ToCorner = "plane.moveTo(element, { x: 600, y: 400, width: 300, height: 200 })";

    private const string ToStart = "plane.moveTo(element, { x: 0, y: 0, width: 600, height: 400 })";

    private static readonly PageTarget Spot = PageTarget.Named("Spot");

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test);

    private Task StillAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test, reducedMotion: true);

    private static string Held(double x, double y, double zoom, string also = "") => With(before: Kept(x, y, zoom) + HeldFrames + also);

    /// <summary>The view part way from 100, 50 at 1 to the corner: the share of the way gone is that of the middle and of the zoom.</summary>
    private static (double X, double Y, double Zoom) OnTheWayToTheCorner(double gone)
    {
        var zoom = Math.Pow(2, gone);
        return (400 + 350 * gone - 300 / zoom, 250 + 250 * gone - 200 / zoom, zoom);
    }

    private static async Task<string> FramesAskedAsync(BrowserTab tab) => await tab.TextAsync("queued.size");

    private static async Task TurnAsync(BrowserTab tab, int deltaY, int turn = 1)
    {
        await tab.WheelAsync(Spot, 0, deltaY);
        await tab.WaitUntilAsync($"turns === {turn}", "the turn of the wheel");
    }

    [Fact]
    public Task A_move_passes_through_views_between_and_ends_on_the_box() => RunAsync(With(before: Kept(100, 50, 1) + Recorded), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync($"seen.length = 0; {ToCorner}");

        var told = await tab.NextToldAsync();

        AssertView(told, 600, 400, 2);
        Assert.False(told.ByWheel);
        var seen = await tab.SeenAsync();
        Assert.Contains(seen, v => v.Zoom > 1.001 && v.Zoom < 1.999);
        Assert.Equal(seen.Select(v => v.Zoom).Order(), seen.Select(v => v.Zoom));
        Assert.Equal(2, seen[^1].Zoom, 3);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_glide_moves_the_middle_and_the_zoom_together_easing_in_and_out_over_450_ms_and_is_told_of_where_it_ends() => RunAsync(Held(100, 50, 1), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync(ToCorner);

        foreach (var (ms, gone) in new[] { (112.5, 0.0625), (112.5, 0.5), (112.5, 0.9375) })
        {
            await tab.EvaluateAsync(FormattableString.Invariant($"frame({ms})"));
            var (x, y, zoom) = OnTheWayToTheCorner(gone);
            await tab.AssertDrawnAsync(x, y, zoom);
        }

        // The motion is the script's own, frame by frame: nothing is left to the stylesheet.
        Assert.Equal("0s", await tab.TextAsync("getComputedStyle(element.querySelector('.plane-view')).transitionDuration"));
        Assert.Equal("plane ready", await tab.TextAsync("element.className"));
        await tab.EvaluateAsync("frame(111.5)");
        Assert.Equal("1", await FramesAskedAsync(tab));
        await tab.AssertNothingMoreToldAsync();

        await tab.EvaluateAsync("frame(1)");

        Assert.Equal("0", await FramesAskedAsync(tab));
        AssertView(await tab.NextToldAsync(), 600, 400, 2);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_move_is_held_to_the_limits_all_the_way() => RunAsync(Held(800, 100, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync($"plane.resize(element, {{ x: 0, y: 0, width: 600, height: 400 }}); {ToStart}; frame(1)");

        await tab.AssertDrawnAsync(300, 100, 1);
    });

    [Fact]
    public Task A_later_move_replaces_one_under_way_and_goes_on_from_where_that_had_got() => RunAsync(Held(100, 50, 1), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync($"{ToCorner}; frame(225); {ToStart}");
        Assert.Equal("1", await FramesAskedAsync(tab));

        await tab.EvaluateAsync("frame(225)");

        var zoom = Math.Pow(2, 0.25);
        await tab.AssertDrawnAsync(437.5 - 300 / zoom, 287.5 - 200 / zoom, zoom);

        await tab.EvaluateAsync("frame(225)");

        Assert.Equal("0", await FramesAskedAsync(tab));
        AssertView(await tab.NextToldAsync(), 0, 0, 1);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_turn_of_the_wheel_replaces_a_glide_under_way_and_zooms_from_where_that_had_got() => RunAsync(Held(100, 50, 1), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync($"{ToCorner}; frame(225)");

        await TurnAsync(tab, -200);
        Assert.Equal("1", await FramesAskedAsync(tab));
        await tab.EvaluateAsync("finish()");

        var (x, y, left) = OnTheWayToTheCorner(0.5);
        var zoom = left * Math.Exp(0.3);
        var told = await tab.NextToldAsync();
        AssertView(told, x + 155 / left - 155 / zoom, y + 105 / left - 105 / zoom, zoom);
        Assert.True(told.ByWheel);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_move_replaces_a_turn_of_the_wheel_under_way() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -200);

        await tab.EvaluateAsync($"frame(); {ToStart}");
        Assert.Equal("1", await FramesAskedAsync(tab));
        await tab.EvaluateAsync("finish()");

        var told = await tab.NextToldAsync();
        AssertView(told, 0, 0, 1);
        Assert.False(told.ByWheel);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_later_turn_of_the_wheel_adds_to_where_the_one_under_way_is_going() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -200);
        await tab.EvaluateAsync("frame()");

        await TurnAsync(tab, -100, turn: 2);
        Assert.Equal("1", await FramesAskedAsync(tab));
        await tab.EvaluateAsync("finish()");

        var told = await tab.NextToldAsync();
        AssertZoomedAboutTheSpot(told, Math.Exp(0.45));
        Assert.True(told.ByWheel);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_turn_of_the_wheel_closes_on_its_zoom_a_share_of_the_way_each_frame_about_the_pointer() => RunAsync(With(before: Kept(300, 200, 1) + Recorded), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync("seen.length = 0");

        await tab.WheelAsync(Spot, 0, -200);
        var told = await tab.NextToldAsync();

        var aim = Math.Exp(0.3);
        AssertZoomedAboutTheSpot(told, aim);
        Assert.True(told.ByWheel);
        var seen = await tab.SeenAsync();
        Assert.True(seen.Count > 5, $"The view passed through {seen.Count} views.");
        Assert.All(seen, v =>
        {
            Assert.Equal(455, v.X + 155 / v.Zoom, 0.05);
            Assert.Equal(305, v.Y + 105 / v.Zoom, 0.05);
        });
        double[] left = [0.3, .. seen.SkipLast(1).Select(v => Math.Log(aim / v.Zoom))];
        Assert.All(left.Zip(left.Skip(1)), pair => Assert.Equal(0.7, pair.Second / pair.First, 0.01));
        Assert.Equal(aim, seen[^1].Zoom, 0.001);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_turn_of_the_wheel_inwards_at_the_most_ends_at_its_first_frame() => RunAsync(Held(300, 200, 2), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -200);

        await tab.EvaluateAsync("frame()");

        Assert.Equal("0", await FramesAskedAsync(tab));
        AssertView(await tab.NextToldAsync(), 300, 200, 2);
    });

    [Fact]
    public Task A_turn_of_the_wheel_past_the_most_closes_on_the_most_and_ends() => RunAsync(Held(300, 200, 1.9), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -1000);

        await tab.EvaluateAsync("finish()");

        Assert.Equal("0", await FramesAskedAsync(tab));
        AssertView(await tab.NextToldAsync(), 300 + 155 / 1.9 - 155.0 / 2, 200 + 105 / 1.9 - 105.0 / 2, 2);
    });

    [Fact]
    public Task A_turn_of_the_wheel_whose_zoom_will_go_no_further_than_short_of_its_aim_ends_there() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, 10000);

        // The picture shrinks under the turn, which can then no longer go out as far as it was going.
        await tab.EvaluateAsync("frame(); plane.resize(element, { x: 0, y: 0, width: 600, height: 400 }); finish()");

        Assert.Equal("0", await FramesAskedAsync(tab));
        Assert.Equal(1.0 / 3, (await tab.NextToldAsync()).Zoom, 9);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_turn_of_the_wheel_with_nothing_left_to_measure_ends() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -200);

        await tab.EvaluateAsync("element.style.display = 'none'; frame()");

        Assert.Equal("0", await FramesAskedAsync(tab));
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task With_reduced_motion_a_move_arrives_at_once() => StillAsync(With(before: Kept(100, 50, 1) + HeldFrames + Recorded), async tab =>
    {
        await tab.StartedAsync();

        var drawn = await tab.TextAsync($"(seen.length = 0, {ToCorner}, element.querySelector('.plane-view').style.transform)");

        Assert.Equal("translate(-1200px, -800px) scale(2)", drawn);
        Assert.Equal("0", await FramesAskedAsync(tab));
        var told = await tab.NextToldAsync();
        AssertView(told, 600, 400, 2);
        Assert.False(told.ByWheel);
        Assert.Single(await tab.SeenAsync());
    });

    [Fact]
    public Task With_reduced_motion_a_turn_of_the_wheel_arrives_at_once() => StillAsync(With(before: Kept(300, 200, 1) + HeldFrames + Recorded), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync("seen.length = 0");

        await TurnAsync(tab, -200);

        Assert.Equal("0", await FramesAskedAsync(tab));
        AssertZoomedAboutTheSpot(await tab.NextToldAsync(), Math.Exp(0.3));
        Assert.Single(await tab.SeenAsync());
    });

    [Fact]
    public Task A_press_stops_a_glide_tells_of_where_it_is_at_once_and_a_drag_goes_on_from_there() => RunAsync(
        Held(100, 50, 1, "window.toldAtPress = []; addEventListener('pointerdown', () => toldAtPress.push(told.length));"),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.EvaluateAsync($"{ToCorner}; frame(225)");

            await tab.DragAsync(Spot, -100, 0);

            await tab.WaitUntilAsync("toldAtPress.length === 1", "the press");
            // The window hears the press on its way back up, after the plane has.
            Assert.Equal("1", await tab.TextAsync("toldAtPress.join()"));
            Assert.Equal("0", await FramesAskedAsync(tab));
            var (x, y, zoom) = OnTheWayToTheCorner(0.5);
            AssertView(await tab.NextToldAsync(), x, y, zoom);
            AssertView(await tab.NextToldAsync(), x + 100 / zoom, y, zoom);
            await tab.AssertNothingMoreToldAsync();
        });

    [Fact]
    public Task A_glide_drops_the_report_a_turn_of_the_wheel_is_waiting_to_make() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();
        await TurnAsync(tab, -200);

        // The turn ends and the move begins before the wait for the turn's report can run out.
        await tab.EvaluateAsync($"finish(); {ToStart}");

        await tab.AssertNothingMoreToldAsync();
        await tab.EvaluateAsync("finish()");
        var told = await tab.NextToldAsync();
        AssertView(told, 0, 0, 1);
        Assert.False(told.ByWheel);
    });

    [Fact]
    public Task With_reduced_motion_a_move_after_a_turn_of_the_wheel_not_yet_told_is_told_of_once_and_not_as_the_wheels() => StillAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync(
            "element.dispatchEvent(new WheelEvent('wheel', { deltaY: -200, clientX: 255, clientY: 155, bubbles: true, cancelable: true })); " + ToStart);

        var told = await tab.NextToldAsync();
        AssertView(told, 0, 0, 1);
        Assert.False(told.ByWheel);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_move_to_a_box_that_gives_no_view_leaves_the_view_where_it_is() => RunAsync(Held(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync("plane.moveTo(element, { x: 0, y: 0 }); finish()");

        AssertView(await tab.NextToldAsync(), 300, 200, 1);
        Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
    });
}
