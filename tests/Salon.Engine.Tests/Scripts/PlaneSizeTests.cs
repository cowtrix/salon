using static Salon.Engine.Tests.Scripts.PlaneFixturePage;

namespace Salon.Engine.Tests.Scripts;

/// <summary>A plane on an element that has no size, as one not shown has none.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlaneSizeTests(ScriptFixture scripts)
{
    private const string Hide = "element.style.display = 'none'";
    private const string Reveal = "element.style.display = ''";

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, test);

    [Theory]
    [InlineData("show: { x: 200, y: 100, width: 300, height: 200 },", 200, 100, 2)]
    [InlineData("", 0, 0, 0.5)]
    public Task An_element_with_no_size_has_no_view_worked_out_and_the_fit_asked_at_the_start_is_made_once_it_has_one(
        string options, double x, double y, double zoom) => RunAsync(With(options, Hide + ";"), async tab =>
    {
        await tab.WaitUntilAsync("element.classList.contains('ready')", "the plane started");
        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("", await tab.TransformAsync());
        Assert.Equal("0", await tab.TextAsync("sessionStorage.length"));

        await tab.EvaluateAsync(Reveal);

        AssertView(await tab.NextToldAsync(), x, y, zoom);
    });

    [Theory]
    [InlineData("plane.moveTo(element, { x: 600, y: 400, width: 300, height: 200 })", 600, 400, 2, 0)]
    [InlineData("element.querySelector('.plane-view').dataset.passage = '1|0,0,1200,800|600,400,300,200|0,0,10,10|0,0,20,20'", 600, 400, 2, 1)]
    public Task A_fit_asked_while_the_element_has_no_size_is_made_without_motion_once_it_has_one(
        string ask, double x, double y, double zoom, int passage) => RunAsync(With(before: Kept(300, 200, 1) + HeldFrames), async tab =>
    {
        await tab.StartedAsync();

        await tab.EvaluateAsync($"{Hide}; {ask}");

        await tab.AssertNothingMoreToldAsync();
        Assert.Equal("translate(-300px, -200px) scale(1)", await tab.TransformAsync());
        Assert.Equal("""{"x":300,"y":200,"zoom":1,"scene":""}""", await tab.TextAsync("sessionStorage.getItem('trial-view')"));

        await tab.EvaluateAsync(Reveal);

        var told = await tab.NextToldAsync();
        AssertView(told, x, y, zoom);
        Assert.Equal(passage, told.Passage);
        Assert.Equal("0", await tab.TextAsync("queued.size"));
    });
}
