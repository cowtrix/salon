using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>What fingers on a touch screen do to the plane: two zoom it, one pans it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlanePinchTests(ScriptFixture scripts)
{
    // Where each finger moved to, how many were lifted or cancelled, and the clicks that got past the plane.
    private const string Heard = """
        window.heard = new Set(); addEventListener('pointermove', e => heard.add(e.clientX + ',' + e.clientY), true);
        window.lifted = 0;
        for (const type of ['pointerup', 'pointercancel']) addEventListener(type, () => lifted++, true);
        window.reached = []; window.pressed = 0;
        for (const [heard, by] of [[document.querySelector('#spot'), 'spot'], [document.querySelector('.plane'), 'plane'], [document, 'document']]) {
          heard.addEventListener('click', () => reached.push(by));
        }
        document.querySelector('#entry').addEventListener('click', () => pressed++);
        """;

    // The plane is at 100, 50 in the window. These two are 100 apart, and half way between them is 255, 200 of the plane.
    private static readonly (int, int, int) First = (1, 305, 250);
    private static readonly (int, int, int) Second = (2, 405, 250);

    private Task RunAsync(string page, Func<BrowserTab, Hand, Task> test) => scripts.RunAsync(page, async tab =>
    {
        await tab.StartedAsync();
        await test(tab, new Hand(tab));
    });

    private static string At(double x, double y, double zoom, string also = "") => With(before: Kept(x, y, zoom) + Heard + also);

    [Theory]
    [InlineData(300, 200, 2, -40, 320, 200)]
    [InlineData(300, 200, 2, 40, 280, 200)]
    [InlineData(-1200, -800, 1.0 / 6, -40, -960, -800)]
    [InlineData(-1200, -800, 1.0 / 6, 40, -1440, -800)]
    public Task Two_fingers_that_move_together_pan_and_do_not_zoom_at_a_limit(double x, double y, double zoom, int by, double toX, double toY) =>
        RunAsync(At(x, y, zoom), async (tab, hand) =>
        {
            await hand.DownAsync((1, 255, 250), (2, 455, 250));
            for (var i = 1; i <= 3; i++)
            {
                await hand.MoveAsync((1, 255 + by * i / 3, 250), (2, 455 + by * i / 3, 250));
            }

            await tab.AssertDrawnAsync(toX, toY, zoom);
            await hand.LiftAsync();
            AssertView(await tab.NextToldAsync(), toX, toY, zoom);
        });

    [Theory]
    // Apart, together, apart along a slant, and apart while both also move.
    [InlineData(155, 250, 355, 250, 377.5, 300, 2)]
    [InlineData(230, 250, 280, 250, 145, 0, 0.5)]
    [InlineData(175, 190, 335, 310, 377.5, 300, 2)]
    [InlineData(185, 280, 385, 280, 362.5, 285, 2)]
    public Task A_pinch_keeps_the_point_between_the_fingers_between_them_and_follows_them_at_once(
        int x1, int y1, int x2, int y2, double x, double y, double zoom) => RunAsync(At(300, 200, 1, HeldFrames), async (tab, hand) =>
    {
        await hand.DownAsync((1, 205, 250), (2, 305, 250));

        await hand.MoveAsync((1, x1, y1), (2, x2, y2));

        await tab.AssertDrawnAsync(x, y, zoom);
    });

    [Theory]
    [InlineData(100, new[] { 400, 300, 200, 150 }, new[] { 2, 2, 2, 1.5 })]
    [InlineData(200, new[] { 20, 30, 40 }, new[] { 1.0 / 6, 1.0 / 6, 0.2 })]
    public Task A_pinch_stops_at_a_limit_and_turns_where_the_fingers_come_back_to_where_it_was_reached(int apart, int[] then, double[] zooms) =>
        RunAsync(At(300, 200, 1), async (tab, hand) =>
        {
            await hand.DownAsync((1, 355 - apart / 2, 250), (2, 355 + apart / 2, 250));

            foreach (var (now, zoom) in then.Zip(zooms))
            {
                await hand.MoveAsync((1, 355 - now / 2, 250), (2, 355 + now / 2, 250));
                await tab.AssertDrawnAsync(555 - 255 / zoom, 400 - 200 / zoom, zoom);
            }
        });

    [Fact]
    public Task A_pinch_is_told_once_as_the_wheel_is_when_both_fingers_have_lifted() => RunAsync(At(300, 200, 1), async (tab, hand) =>
    {
        await hand.DownAsync(First, Second);
        await hand.MoveAsync((1, 330, 250), (2, 380, 250));
        await tab.AssertNothingMoreToldAsync();
        await hand.LiftAsync(2);
        await tab.AssertNothingMoreToldAsync();

        await hand.LiftAsync(1);

        var told = await tab.NextToldAsync();
        AssertView(told, 45, 0, 0.5);
        Assert.True(told.ByWheel);
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("false", await tab.TextAsync("element.classList.contains('dragging')"));
    });

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public Task The_finger_left_of_a_pinch_pans_from_where_it_is(int goes) => RunAsync(At(300, 200, 1), async (tab, hand) =>
    {
        await hand.DownAsync(First, Second);
        await hand.MoveAsync((1, 255, 250), (2, 455, 250));
        await tab.AssertDrawnAsync(427.5, 300, 2);

        await hand.LiftAsync(goes);
        await tab.AssertDrawnAsync(427.5, 300, 2);
        var (stays, x) = goes == 1 ? (2, 455) : (1, 255);
        await hand.MoveAsync((stays, x - 30, 230));

        await tab.AssertDrawnAsync(442.5, 310, 2);
        await hand.LiftAsync();
        AssertView(await tab.NextToldAsync(), 442.5, 310, 2);
    });

    [Fact]
    public Task A_pinch_goes_on_with_the_two_fingers_left_of_three_from_where_they_are() => RunAsync(At(300, 200, 1), async (tab, hand) =>
    {
        await hand.DownAsync(First, Second, (3, 505, 250));

        await hand.LiftAsync(1);
        await tab.AssertDrawnAsync(300, 200, 1);
        await hand.MoveAsync((2, 380, 250), (3, 530, 250));

        // Half as far apart again, about 455, 250 in the window.
        await tab.AssertDrawnAsync(655 - 355 / 1.5, 400 - 200 / 1.5, 1.5);
    });

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public Task No_click_of_a_pinch_reaches_a_mark_and_the_next_tap_does_and_the_key_is_clicked_all_along(bool whileHeld, bool after) =>
        RunAsync(At(300, 200, 1), async (tab, hand) =>
        {
            // The test browser makes no click after two fingers, so the page makes what another browser may.
            const string Click = "document.querySelector('#spot').click()";
            await hand.DownAsync((1, 255, 155), (2, 355, 155));
            await hand.MoveAsync((1, 230, 155), (2, 380, 155));
            await hand.LiftAsync(2);
            if (whileHeld)
            {
                await tab.EvaluateAsync(Click);
            }

            await hand.LiftAsync(1);
            await tab.EvaluateAsync("document.querySelector('#entry').click()");
            Assert.Equal("1", await tab.TextAsync("pressed"));
            await tab.EvaluateAsync("reached.length = 0");
            if (after)
            {
                await tab.EvaluateAsync(Click);
                Assert.Equal("", await tab.TextAsync("reached.join()"));
            }

            // Whether the test browser makes a click of a tap after two fingers varies with timing, so it is kept from
            // making one and the page makes the tap's one click.
            await tab.EvaluateAsync("addEventListener('touchend', e => e.preventDefault(), { capture: true, passive: false })");
            await hand.DownAsync((1, 255, 155));
            await hand.LiftAsync();
            await tab.EvaluateAsync(Click);

            Assert.Equal("spot,plane,document", await tab.TextAsync("reached.join()"));
        });

    [Fact]
    public Task A_cancelled_pinch_leaves_nothing_held_and_one_finger_then_pans_without_the_wheel() => RunAsync(At(300, 200, 1), async (tab, hand) =>
    {
        await hand.DownAsync(First, Second);
        await hand.MoveAsync((1, 280, 250), (2, 430, 250));

        await hand.CancelAsync();

        var pinched = await tab.NextToldAsync();
        Assert.Equal("false", await tab.TextAsync("element.classList.contains('dragging')"));

        await hand.DownAsync(First);
        await hand.MoveAsync((1, 275, 220));
        await hand.LiftAsync();

        var panned = await tab.NextToldAsync();
        AssertView(panned, pinched.X + 30 / 1.5, pinched.Y + 30 / 1.5, 1.5);
        Assert.False(panned.ByWheel);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_view_that_was_fitted_is_not_fitted_again_after_a_pinch_or_after_the_pan_of_a_finger_left_of_two(bool pinched) =>
        // Nothing is kept, so the view starts fitted to the whole picture, at 0.5.
        RunAsync(With(before: Heard), async (tab, hand) =>
        {
            await hand.DownAsync(First, Second);
            if (pinched)
            {
                await hand.MoveAsync((1, 280, 250), (2, 430, 250));
            }
            else
            {
                await hand.LiftAsync(2);
                await hand.MoveAsync((1, 275, 230));
            }

            await hand.LiftAsync();
            var left = await tab.NextToldAsync();

            await tab.EvaluateAsync("element.style.width = '300px'");

            var resized = await tab.NextToldAsync();
            AssertView(left, pinched ? 170 : 60, pinched ? 400 / 3.0 : 40, pinched ? 0.75 : 0.5);
            Assert.Equal(left.Zoom, resized.Zoom, 6);
            Assert.Equal(left.X + left.Width / 2, resized.X + 150 / resized.Zoom, 6);
            Assert.Equal(left.Y, resized.Y, 6);
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_finger_on_the_key_takes_no_part_in_a_pinch(bool keyFirst) => RunAsync(At(300, 200, 1), async (tab, hand) =>
    {
        (int, int, int) onKey = (1, 150, 420), onPlane = (2, 355, 150);
        await hand.DownAsync(keyFirst ? onKey : onPlane);
        await hand.DownAsync(keyFirst ? onPlane : onKey);

        await hand.MoveAsync((2, 315, 120));

        await tab.AssertDrawnAsync(340, 230, 1);
    });

    [Theory]
    // Another scene is drawn, which is put at 600, 400 and 1.
    [InlineData("element.querySelector('.plane-view').dataset.passage = '1|0,0,6000,4000|600,400,600,400||'", 642.5, 1300 / 3.0, 1.2)]
    // The plane is narrowed.
    [InlineData("element.style.width = '300px'", 655 - 255 / 1.8, 400 - 200 / 1.8, 1.8)]
    // A glide begins under the fingers and is half way, at 485, 316.67, when they move again.
    [InlineData("plane.moveTo(element, { x: 585, y: 400, width: 400, height: 200 }); frame(225)", 655 - 255 / 1.8, 450 - 200 / 1.8, 1.8)]
    public Task A_pinch_goes_on_without_a_jump_from_where_something_else_has_put_the_view(string moves, double x, double y, double zoom) =>
        RunAsync(At(300, 200, 1, HeldFrames), async (tab, hand) =>
        {
            await hand.DownAsync(First, Second);
            await hand.MoveAsync((1, 280, 250), (2, 430, 250));
            await tab.AssertDrawnAsync(385, 800 / 3.0, 1.5);
            await tab.EvaluateAsync(moves);
            // A passage and a change of size tell of themselves; a glide stopped part way does not.
            await tab.PauseAsync();

            await hand.MoveAsync((1, 265, 250), (2, 445, 250));

            await tab.AssertDrawnAsync(x, y, zoom);
            Assert.Equal("0", await tab.TextAsync("queued.size"));
        });

    /// <summary>The fingers on the screen. Each event is waited for: the browser holds a move back until its next frame.</summary>
    private sealed class Hand(BrowserTab tab)
    {
        private readonly SortedDictionary<int, (int X, int Y)> _down = [];
        private int _lifted;

        private (int, double, double)[] Down => [.. _down.Select(f => (f.Key, (double)f.Value.X, (double)f.Value.Y))];

        public async Task DownAsync(params (int Finger, int X, int Y)[] fingers)
        {
            foreach (var (finger, x, y) in fingers)
            {
                _down[finger] = (x, y);
                await tab.TouchAsync("touchStart", Down);
            }
        }

        public async Task MoveAsync(params (int Finger, int X, int Y)[] fingers)
        {
            var moved = fingers.Where(f => _down[f.Finger] != (f.X, f.Y)).ToList();
            foreach (var (finger, x, y) in fingers)
            {
                _down[finger] = (x, y);
            }

            await tab.EvaluateAsync("heard.clear()");
            await tab.TouchAsync("touchMove", Down);
            foreach (var (_, x, y) in moved)
            {
                await tab.WaitUntilAsync($"heard.has('{x},{y}')", $"the move to {x}, {y}");
            }
        }

        /// <summary>Lifts the fingers given, or all where none is.</summary>
        public async Task LiftAsync(params int[] fingers)
        {
            var goes = fingers.Length > 0 ? fingers : [.. _down.Keys];
            await tab.TouchAsync("touchEnd", [.. Down.Where(f => goes.Contains(f.Item1))]);
            await GoneAsync(goes);
        }

        public async Task CancelAsync()
        {
            await tab.TouchAsync("touchCancel");
            await GoneAsync([.. _down.Keys]);
        }

        private async Task GoneAsync(int[] fingers)
        {
            foreach (var finger in fingers)
            {
                _down.Remove(finger);
            }

            _lifted += fingers.Length;
            await tab.WaitUntilAsync($"lifted === {_lifted}", "the fingers to be gone");
        }
    }
}
