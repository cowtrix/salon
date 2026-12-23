using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>The plane's view at rest: where it starts, where it is kept, how far it may go and the grid behind it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlaneViewTests(ScriptFixture scripts)
{
    private const string Show = "show: { x: 200, y: 100, width: 300, height: 200 },";
    private const string First = "first: { x: 600, y: 400, width: 600, height: 400 },";

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test, reducedMotion: true);

    [Fact]
    public Task The_view_asked_to_be_shown_is_taken_before_what_the_tab_kept() => RunAsync(At(100, 50, 1, Show + First), async tab =>
    {
        var told = await tab.StartedAsync();

        AssertView(told, 200, 100, 2);
        Assert.False(told.ByWheel);
        Assert.Equal(0, told.Passage);
    });

    [Fact]
    public Task With_nothing_to_show_what_the_tab_kept_is_taken_before_the_first_view() => RunAsync(At(100, 50, 1, First), async tab =>
    {
        AssertView(await tab.StartedAsync(), 100, 50, 1);
        Assert.Equal("translate(-100px, -50px) scale(1)", await tab.TransformAsync());
    });

    [Theory]
    [InlineData(null)]
    [InlineData("not a view")]
    [InlineData("null")]
    [InlineData("""{"x":100,"y":50,"scene":""}""")]
    public Task With_nothing_to_show_and_no_view_kept_the_first_view_is_fitted(string? kept) => RunAsync(
        With(First, kept is null ? "" : $"sessionStorage.setItem('trial-view', '{kept}');"),
        async tab => AssertView(await tab.StartedAsync(), 600, 400, 1));

    [Fact]
    public Task With_nothing_to_show_nothing_kept_and_no_first_view_the_bounds_are_fitted() => RunAsync(
        With("bounds: { x: 100, y: 200, width: 1200, height: 800 },"),
        async tab => AssertView(await tab.StartedAsync(), 100, 200, 0.5));

    [Fact]
    public Task The_view_is_kept_in_the_tabs_storage_under_its_key_and_nothing_in_the_browsers() => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.DragAsync(PageTarget.Named("Spot"), -60, -40);
        var told = await tab.NextToldAsync();

        AssertView(told, 360, 240, 1);
        Assert.Equal("""{"x":360,"y":240,"zoom":1,"scene":""}""", await tab.TextAsync("sessionStorage.getItem('trial-view')"));
        Assert.Equal("trial-view", await tab.TextAsync("Object.keys(sessionStorage).join()"));
        Assert.Equal("0", await tab.TextAsync("localStorage.length"));
    });

    [Fact]
    public Task A_fitted_view_is_fitted_again_when_the_elements_size_changes() => RunAsync(With(Show), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync("element.style.width = '300px'");

        var told = await tab.NextToldAsync();
        Assert.Equal((200.0, 0.0, 1.0), (told.X, told.Y, told.Zoom));
    });

    [Theory]
    [InlineData("drag")]
    [InlineData("wheel")]
    public Task A_view_the_user_moved_keeps_its_zoom_and_middle_when_the_elements_size_changes(string gesture) => RunAsync(With(Show), async tab =>
    {
        await tab.StartedAsync();
        await (gesture == "drag" ? tab.DragAsync(PageTarget.Named("Spot"), -60, -40) : tab.WheelAsync(PageTarget.Named("Spot"), 0, 200));
        var made = await tab.NextToldAsync();

        await tab.EvaluateAsync("element.style.width = '400px'");

        var told = await tab.NextToldAsync();
        Assert.Equal(made.Zoom, told.Zoom, 6);
        Assert.Equal(made.X + (made.Width / 2), told.X + (told.Width / 2), 6);
        Assert.Equal(made.Y + (made.Height / 2), told.Y + (told.Height / 2), 6);
    });

    // As after a reload, or a look at another page and back, with the sidebar or the column since changed.
    [Fact]
    public Task A_kept_view_that_was_fitted_is_fitted_to_the_size_the_element_now_has() => RunAsync(
        With(before: Kept(200, 100, 2) + """sessionStorage.setItem('trial-view.fitted', '{"x":200,"y":100,"width":300,"height":200,"scene":""}'); document.querySelector('.plane').style.width = '300px';"""),
        async tab =>
        {
            var told = await tab.StartedAsync();

            Assert.Equal((200.0, 0.0, 1.0), (told.X, told.Y, told.Zoom));
        });

    // The view and the box kept in a plan's scene, as after Usage and All tasks, or a reload at the top.
    private static string KeptFor(string scene) =>
        Kept(200, 100, 2, scene) + $$"""sessionStorage.setItem('trial-view.fitted', '{"x":200,"y":100,"width":300,"height":200,"scene":"{{scene}}"}');""";

    [Fact]
    public Task A_view_and_box_kept_for_another_scene_are_not_used_and_the_first_view_is_fitted() => RunAsync(
        With(First + "scene: '',", KeptFor("plan-a")),
        async tab => AssertView(await tab.StartedAsync(), 600, 400, 1));

    [Fact]
    public Task The_scene_the_view_was_kept_in_gets_it_back_as_the_user_left_it() => RunAsync(
        With(First + "scene: 'plan-a',", Kept(120, 80, 1.5, "plan-a")),
        async tab => AssertView(await tab.StartedAsync(), 120, 80, 1.5));

    [Fact]
    public Task The_scene_the_view_was_fitted_in_gets_the_box_fitted_again() => RunAsync(
        With(First + "scene: 'plan-a',", KeptFor("plan-a")),
        async tab => AssertView(await tab.StartedAsync(), 200, 100, 2));

    [Fact]
    public Task A_view_kept_with_no_scene_is_not_used() => RunAsync(
        With(First, """
            sessionStorage.setItem('trial-view', '{"x":120,"y":80,"zoom":1.5}');
            sessionStorage.setItem('trial-view.fitted', '{"x":200,"y":100,"width":300,"height":200}');
            """),
        async tab => AssertView(await tab.StartedAsync(), 600, 400, 1));

    [Fact]
    public Task After_a_passage_the_view_is_kept_under_the_new_scene() => RunAsync(At(300, 200, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync("element.querySelector('.plane-view').dataset.passage = '1|0,0,1200,800|0,0,1200,800|||plan-b'");
        await tab.WaitUntilAsync("JSON.parse(sessionStorage.getItem('trial-view')).scene === 'plan-b'", "the view kept for the new scene");

        Assert.Equal("plan-b", await tab.TextAsync("JSON.parse(sessionStorage.getItem('trial-view.fitted')).scene"));
    });

    [Theory]
    [InlineData(1200, 800, 1.0 / 6)]
    [InlineData(1200, 1600, 1.0 / 12)]
    [InlineData(3600, 800, 1.0 / 18)]
    [InlineData(100, 50, 2)]
    public Task The_view_goes_out_until_the_whole_picture_is_a_third_of_the_window_and_in_no_further_than_the_most(int width, int height, double furthest) =>
        RunAsync(With($"bounds: {{ x: 0, y: 0, width: {width}, height: {height} }},"), async tab =>
        {
            await tab.StartedAsync();

            await tab.WheelAsync(PageTarget.Named("Spot"), 0, 10000);
            Assert.Equal(furthest, (await tab.NextToldAsync()).Zoom, 9);

            await tab.WheelAsync(PageTarget.Named("Spot"), 0, -10000);
            Assert.Equal(2, (await tab.NextToldAsync()).Zoom, 9);
        });

    [Theory]
    [InlineData(-250, -150, 1, 200, 150, -300, -200)]
    [InlineData(850, 550, 1, -200, -150, 900, 600)]
    [InlineData(-100, -50, 2, 200, 150, -150, -100)]
    [InlineData(1000, 650, 2, -200, -150, 1050, 700)]
    public Task Half_a_view_may_show_past_each_edge_of_the_picture_and_no_more(
        double x, double y, double zoom, double dx, double dy, double heldX, double heldY) => RunAsync(At(x, y, zoom), async tab =>
    {
        AssertView(await tab.StartedAsync(), x, y, zoom);

        await tab.DragAsync(PageTarget.Named("Spot"), dx, dy);

        AssertView(await tab.NextToldAsync(), heldX, heldY, zoom);
    });

    [Fact]
    public Task A_picture_that_shrank_leaves_the_view_where_it_is_and_draws_in_how_far_it_may_go() => RunAsync(At(800, 100, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync("plane.resize(element, { x: 0, y: 0, width: 600, height: 400 })");

        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("translate(-800px, -100px) scale(1)", await tab.TransformAsync());

        await tab.DragAsync(PageTarget.Named("Spot"), -10, 0);
        AssertView(await tab.NextToldAsync(), 300, 100, 1);

        await tab.WheelAsync(PageTarget.Named("Spot"), 0, 10000);
        Assert.Equal(1.0 / 3, (await tab.NextToldAsync()).Zoom, 9);
    });

    [Fact]
    public Task A_picture_that_grew_lets_the_view_go_further() => RunAsync(At(850, 100, 1), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync("plane.resize(element, { x: 0, y: 0, width: 2400, height: 800 })");

        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("translate(-850px, -100px) scale(1)", await tab.TransformAsync());

        await tab.DragAsync(PageTarget.Named("Spot"), -200, 0);
        AssertView(await tab.NextToldAsync(), 1050, 100, 1);

        await tab.WheelAsync(PageTarget.Named("Spot"), 0, 10000);
        Assert.Equal(1.0 / 12, (await tab.NextToldAsync()).Zoom, 9);
    });

    // Lines closer than 24 points on the screen are thinned to every fifth, as often as it takes. Labels are hidden below 0.3.
    [Theory]
    [InlineData(100, 1, "100px 100px", "-300px -200px", false)]
    [InlineData(100, 0.3, "30px 30px", "-90px -60px", false)]
    [InlineData(100, 0.25, "25px 25px", "-75px -50px", true)]
    [InlineData(100, 0.2, "100px 100px", "-60px -40px", true)]
    [InlineData(1, 0.5, "62.5px 62.5px", "-150px -100px", false)]
    [InlineData(0, 0.5, "50px 50px", "-150px -100px", false)]
    public Task The_grid_moves_and_scales_with_the_view_and_a_view_far_out_is_marked_so(int grid, double zoom, string cells, string offset, bool far) =>
        // A picture large enough that the view is not held back at any of these zooms.
        RunAsync(At(300, 200, zoom, $"grid: {grid}, bounds: {{ x: 0, y: 0, width: 6000, height: 4000 }},"), async tab =>
        {
            await tab.StartedAsync();

            Assert.Equal(cells, await tab.TextAsync("element.style.backgroundSize"));
            Assert.Equal(offset, await tab.TextAsync("element.style.backgroundPosition"));
            Assert.Equal(far ? "true" : "false", await tab.TextAsync("element.classList.contains('far')"));
        });

    [Fact]
    public Task The_grid_and_the_far_mark_follow_a_turn_of_the_wheel_out_and_back() => RunAsync(At(300, 200, 0.5), async tab =>
    {
        await tab.StartedAsync();

        await tab.WheelAsync(PageTarget.Named("Spot"), 0, 10000);
        await tab.NextToldAsync();
        Assert.Equal("true", await tab.TextAsync("element.classList.contains('far')"));
        // At a sixth, lines 100 apart would be under 24 points from each other.
        Assert.StartsWith("83.33", await tab.TextAsync("element.style.backgroundSize"));

        await tab.WheelAsync(PageTarget.Named("Spot"), 0, -10000);
        await tab.NextToldAsync();
        Assert.Equal("false", await tab.TextAsync("element.classList.contains('far')"));
        Assert.Equal("200px 200px", await tab.TextAsync("element.style.backgroundSize"));
    });
}
