using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>What is left of a plane once it is stopped.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlaneStopTests(ScriptFixture scripts)
{
    // What the browser has been asked to add and to watch, and not since to remove or to stop watching.
    private const string Held = """
        window.listening = []; window.watching = new Set();
        const capture = options => typeof options === 'boolean' ? options : !!options?.capture;
        const add = EventTarget.prototype.addEventListener, remove = EventTarget.prototype.removeEventListener;
        EventTarget.prototype.addEventListener = function (type, heard, options) {
          listening.push({ on: this, type, heard, capture: capture(options) });
          add.call(this, type, heard, options);
        };
        EventTarget.prototype.removeEventListener = function (type, heard, options) {
          const at = listening.findIndex(l => l.on === this && l.type === type && l.heard === heard && l.capture === capture(options));
          if (at >= 0) listening.splice(at, 1);
          remove.call(this, type, heard, options);
        };
        for (const kind of [MutationObserver, ResizeObserver, IntersectionObserver]) {
          const { observe, disconnect } = kind.prototype;
          kind.prototype.observe = function (...asked) { watching.add(this); observe.apply(this, asked); };
          kind.prototype.disconnect = function () { watching.delete(this); disconnect.call(this); };
        }
        """;

    private static readonly PageTarget Spot = PageTarget.Named("Spot");

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test);

    [Fact]
    public Task Stopping_removes_every_listener_starting_added_and_disconnects_every_observer() => RunAsync(With(before: Held), async tab =>
    {
        await tab.StartedAsync();
        Assert.Equal("true", await tab.TextAsync("listening.length > 0 && watching.size > 0"));

        await tab.EvaluateAsync("plane.stop(element)");

        Assert.Equal("", await tab.TextAsync("listening.map(l => l.type).join()"));
        Assert.Equal("0", await tab.TextAsync("watching.size"));
    });

    [Fact]
    public Task A_stopped_plane_moves_for_nothing_and_tells_of_nothing() => RunAsync(
        With(before: Kept(300, 200, 1) + """
            window.clicked = 0; document.addEventListener('click', () => clicked++);
            window.prevented = []; addEventListener('keydown', e => prevented.push(e.defaultPrevented));
            """),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.EvaluateAsync("plane.stop(element)");
            var marked = await tab.TextAsync("element.className");

            await tab.DragAsync(Spot, -100, -50);
            await tab.WaitUntilAsync("clicked === 1", "the click that ends the drag");
            await tab.EvaluateAsync("element.focus({ preventScroll: true })");
            await tab.PressAsync("ArrowDown");
            await tab.WaitUntilAsync("prevented.length === 1", "the key");
            Assert.Equal("false", await tab.TextAsync("prevented.join()"));
            await tab.EvaluateAsync("scrollTo(0, 0)");
            await tab.WheelAsync(Spot, 0, 100);
            await tab.WaitUntilAsync("scrollY > 0", "the page scrolled by the wheel");
            await tab.EvaluateAsync("""
                element.style.width = '500px';
                element.querySelector('.plane-view').dataset.passage = '1|0,0,1200,800|0,0,600,400||';
                plane.resize(element, { x: 0, y: 0, width: 300, height: 200 });
                plane.moveTo(element, { x: 600, y: 400, width: 300, height: 200 });
                plane.stop(element);
                """);

            await tab.AssertNothingMoreToldAsync();
            Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
            Assert.Equal(marked, await tab.TextAsync("element.className"));
        });

    [Fact]
    public Task Stopping_drops_a_report_waiting_to_be_made() => scripts.RunAsync(
        At(300, 200, 1),
        async tab =>
        {
            await tab.StartedAsync();

            await tab.EvaluateAsync(
                "element.dispatchEvent(new WheelEvent('wheel', { deltaY: -200, clientX: 255, clientY: 155, bubbles: true, cancelable: true })); plane.stop(element)");

            await tab.AssertNothingMoreToldAsync();
            Assert.Equal("""{"x":300,"y":200,"zoom":1,"scene":""}""", await tab.TextAsync("sessionStorage.getItem('trial-view')"));
        },
        reducedMotion: true);

    [Theory]
    [InlineData("plane.moveTo(element, { x: 600, y: 400, width: 300, height: 200 })")]
    [InlineData("element.dispatchEvent(new WheelEvent('wheel', { deltaY: -200, clientX: 255, clientY: 155, bubbles: true, cancelable: true }))")]
    [InlineData("element.querySelector('.plane-view').dataset.passage = '1|0,0,1200,800|0,0,600,400|0,0,10,10|0,0,20,20'")]
    public Task Stopping_ends_a_motion_under_way(string begin) => RunAsync(With(before: Kept(300, 200, 1) + HeldFrames), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync(begin);
        await tab.EvaluateAsync("frame()");
        Assert.Equal("1", await tab.TextAsync("queued.size"));
        var drawn = await tab.TransformAsync();

        await tab.EvaluateAsync("plane.stop(element)");

        Assert.Equal("0", await tab.TextAsync("queued.size"));
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal(drawn, await tab.TransformAsync());
    });
}
