using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>The passage to another scene, as it is written on the group: its number, the bounds, the box to end on, the box that was and the box that is now.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlanePassageTests(ScriptFixture scripts)
{
    // Seen from 300, 200 at 1, the old box's middle is at 150, 125 on the screen. The new one is four times as wide.
    private const string Out = "1|0,0,2400,1600|0,0,2400,1600|400,300,100,50|1000,600,400,200";

    // The old box fills much of the view and the new one is an eighth as wide, so the scene starts at 8, beyond the most.
    private const string In = "1|0,0,2400,1600|0,0,2400,1600|400,300,400,200|1000,600,50,25";

    // A picture four times too wide to be seen whole within the limits of the one left.
    private const string Cut = "1|0,0,6000,4000|0,0,6000,4000||";

    private const string Boxed = "1|0,0,6000,4000|0,0,6000,4000|400,300,100,50|1000,600,400,200";

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test);

    private static string Held(string also = "") => With(before: Kept(300, 200, 1) + HeldFrames + also);

    private static string Write(string passage) => $"element.querySelector('.plane-view').dataset.passage = '{passage}'";

    [Fact]
    public Task A_new_passage_puts_the_new_box_where_the_old_one_was_and_glides_to_its_end_which_is_told_with_its_number() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync(Write(Out));

        await tab.AssertDrawnAsync(600, 200, 0.25);
        Assert.Equal("1", await tab.TextAsync("queued.size"));
        await tab.AssertNothingMoreToldAsync();

        await tab.EvaluateAsync("frame(225)");
        await tab.AssertDrawnAsync(300, 100, 0.25);

        await tab.EvaluateAsync("frame(225)");

        Assert.Equal("0", await tab.TextAsync("queued.size"));
        var told = await tab.NextToldAsync();
        AssertView(told, 0, 0, 0.25);
        Assert.False(told.ByWheel);
        Assert.Equal(1, told.Passage);
        await tab.AssertNothingMoreToldAsync();

        await tab.DragAsync(PageTarget.Named("Spot"), -10, 0);
        Assert.Equal(1, (await tab.NextToldAsync()).Passage);
    });

    [Fact]
    public Task A_passage_may_begin_further_in_than_the_view_is_otherwise_let_go() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync(Write(In));
        await tab.AssertDrawnAsync(987.5, 587.5, 8);

        await tab.EvaluateAsync("frame(112.5)");
        var zoom = 8 * Math.Pow(1.0 / 32, 0.0625);
        await tab.AssertDrawnAsync(1025 + 175 * 0.0625 - 300 / zoom, 612.5 + 187.5 * 0.0625 - 200 / zoom, zoom);

        await tab.EvaluateAsync("finish()");
        AssertView(await tab.NextToldAsync(), 0, 0, 0.25);
    });

    [Fact]
    public Task A_passage_glides_past_the_limits_and_is_held_to_them_where_it_ends() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync($"{Write("1|0,0,1200,800|-1000,-1000,600,400|400,300,100,100|400,300,100,100")}");
        await tab.EvaluateAsync("frame(400)");

        var gone = 1 - Math.Pow(2.0 / 9, 3) / 2;
        await tab.AssertDrawnAsync(300 - 1300 * gone, 200 - 1200 * gone, 1);

        await tab.EvaluateAsync("finish()");
        AssertView(await tab.NextToldAsync(), -300, -200, 1);
    });

    [Fact]
    public Task A_press_stops_a_passage_holds_the_view_to_the_limits_and_tells_of_it() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync(Write(In));
        await tab.EvaluateAsync("frame(112.5)");

        await tab.ClickAsync(PageTarget.Named("Spot"));

        var zoom = 8 * Math.Pow(1.0 / 32, 0.0625);
        var told = await tab.NextToldAsync();
        AssertView(told, 1025 + 175 * 0.0625 - 300 / zoom, 612.5 + 187.5 * 0.0625 - 200 / zoom, 2);
        Assert.Equal(1, told.Passage);
        Assert.Equal("0", await tab.TextAsync("queued.size"));
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_passage_with_the_number_last_made_or_with_no_box_to_end_on_is_ignored() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync(Write(Cut));
        await tab.NextToldAsync();
        var drawn = await tab.TransformAsync();

        await tab.EvaluateAsync(Write(Out));
        await tab.EvaluateAsync(Write("2|0,0,1200,800|||"));

        await tab.AssertNothingMoreToldAsync();
        Assert.Equal(drawn, await tab.TransformAsync());
        Assert.Equal("0", await tab.TextAsync("queued.size"));

        await tab.DragAsync(PageTarget.Named("Spot"), -10, 0);
        Assert.Equal(1, (await tab.NextToldAsync()).Passage);
    });

    [Fact]
    public Task The_passage_written_when_the_plane_starts_is_told_as_made_and_not_made_again() => RunAsync(
        Held($"{Write("3|0,0,1200,800|0,0,600,400||")};"),
        async tab =>
        {
            var first = await tab.StartedAsync();
            AssertView(first, 300, 200, 1);
            Assert.Equal(3, first.Passage);

            await tab.EvaluateAsync(Write("3|0,0,1200,800|600,400,300,200||"));

            await tab.AssertNothingMoreToldAsync();
            Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
        });

    [Theory]
    [InlineData(Cut, false)]
    [InlineData(Cut, true)]
    [InlineData(Boxed, true)]
    public Task A_passage_with_no_boxes_or_with_reduced_motion_is_a_cut_to_its_end(string passage, bool reduced) => scripts.RunAsync(
        Held(Recorded),
        async tab =>
        {
            await tab.StartedAsync();
            await tab.EvaluateAsync("seen.length = 0");

            await tab.EvaluateAsync(Write(passage));

            Assert.Equal("0", await tab.TextAsync("queued.size"));
            var told = await tab.NextToldAsync();
            // Only the new picture's bounds let the view out this far.
            AssertView(told, 0, 0, 0.1);
            Assert.False(told.ByWheel);
            Assert.Equal(1, told.Passage);
            Assert.Single(await tab.SeenAsync());
        },
        reducedMotion: reduced);

    [Fact]
    public Task A_passage_ends_a_glide_under_way() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();
        await tab.EvaluateAsync("plane.moveTo(element, { x: 600, y: 400, width: 300, height: 200 }); frame(100)");

        await tab.EvaluateAsync(Write(Cut));

        Assert.Equal("0", await tab.TextAsync("queued.size"));
        AssertView(await tab.NextToldAsync(), 0, 0, 0.1);
        await tab.AssertNothingMoreToldAsync();
    });

    [Fact]
    public Task A_passage_drops_the_report_a_turn_of_the_wheel_is_waiting_to_make() => RunAsync(Held(), async tab =>
    {
        await tab.StartedAsync();
        await tab.WheelAsync(PageTarget.Named("Spot"), 0, -200);
        await tab.WaitUntilAsync("turns === 1", "the turn of the wheel");

        // The turn ends and the passage is written before the wait for the turn's report can run out.
        await tab.EvaluateAsync($"finish(); {Write(Out)}");

        await tab.AssertNothingMoreToldAsync();
        await tab.EvaluateAsync("finish()");
        var told = await tab.NextToldAsync();
        AssertView(told, 0, 0, 0.25);
        Assert.False(told.ByWheel);
    });
}
