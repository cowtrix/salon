using System.Globalization;
using System.Text.Json.Nodes;

namespace Salon.Engine.Tests.Scripts;

/// <summary>What the page object was told by <c>ViewSettled</c>.</summary>
internal sealed record ToldView(double X, double Y, double Width, double Height, double Zoom, bool ByWheel, int Passage);

/// <summary>
/// A page with a plane of 600 by 400 on it, marked up as the component marks it up, which <c>/plane.js</c> is started on.
/// <c>#spot</c> is a place on the plane off its middle, at 155, 105 from its corner.
/// </summary>
internal static class PlaneFixturePage
{
    public const double Width = 600;
    public const double Height = 400;

    /// <summary>Longer than the 150 ms a report is held back after a change.</summary>
    private const int Silence = 500;

    private const string Template = """
        <!doctype html><html><head><style>
          body { margin: 0; width: 3000px; height: 3000px }
          .plane { position: absolute; left: 100px; top: 50px; width: 600px; height: 400px; overflow: hidden; touch-action: none; user-select: none }
          .plane svg { display: block; width: 100%; height: 100% }
          #spot { position: absolute; left: 150px; top: 100px; width: 10px; height: 10px; background: #888 }
          .plane-key { position: absolute; left: 10px; bottom: 10px; width: 100px; height: 60px; overflow-y: auto; background: #ccc }
          .plane-key button { display: block; height: 20px }
          .plane-key div { height: 600px }
        </style></head><body>
          <div class="plane" tabindex="0">
            <svg><g class="plane-view" data-passage=""></g></svg>
            <div id="spot" role="button" aria-label="Spot"></div>
            <div class="plane-key"><button id="entry">Key</button><div></div></div>
          </div>
          <script type="module">
            import * as plane from '/plane.js';
            window.plane = plane;
            window.element = document.querySelector('.plane');
            window.told = [];
            const page = { invokeMethodAsync: (name, ...said) => { if (name === 'ViewSettled') told.push(said); return Promise.resolve(); } };
            localStorage.clear();
            /*before*/
            plane.start(element, page, { bounds: { x: 0, y: 0, width: 1200, height: 800 }, maxZoom: 2, grid: 100, key: 'trial-view', /*options*/ });
          </script>
        </body></html>
        """;

    /// <param name="options">Members of the options <c>start</c> is given, over the usual ones.</param>
    /// <param name="before">What the page does before the plane is started.</param>
    public static string With(string options = "", string before = "") =>
        Template.Replace("/*before*/", before).Replace("/*options*/", options);

    /// <summary>A page whose tab has kept this view, which the plane therefore starts on.</summary>
    public static string At(double x, double y, double zoom, string options = "") =>
        With(options, string.Create(CultureInfo.InvariantCulture, $$"""sessionStorage.setItem('trial-view', JSON.stringify({ x: {{x}}, y: {{y}}, zoom: {{zoom}} }));"""));

    /// <summary>
    /// Waits for the plane to have started and told of its first view twice, at once and again when its size is first
    /// observed. Gives what was told first, and forgets both.
    /// </summary>
    public static async Task<ToldView> StartedAsync(this BrowserTab tab)
    {
        await tab.WaitUntilAsync("window.told?.length >= 2", "the plane's first reports");
        var first = await tab.NextToldAsync();
        await tab.EvaluateAsync("told.length = 0");
        return first;
    }

    /// <summary>The earliest report not yet taken, waited for where there is none.</summary>
    public static async Task<ToldView> NextToldAsync(this BrowserTab tab)
    {
        await tab.WaitUntilAsync("told.length > 0", "a report of the view");
        var said = (await tab.EvaluateAsync("told.shift()"))!.AsArray();
        double Number(int i) => said[i]!.GetValue<double>();
        return new ToldView(Number(0), Number(1), Number(2), Number(3), Number(4), said[5]!.GetValue<bool>(), (int)Number(6));
    }

    public static async Task AssertNothingMoreToldAsync(this BrowserTab tab, int milliseconds = Silence)
    {
        await tab.PauseAsync(milliseconds);
        Assert.Equal("[]", await tab.TextAsync("JSON.stringify(told)"));
    }

    /// <summary>For a claim that nothing happens; anything else is waited for as a condition.</summary>
    public static Task PauseAsync(this BrowserTab tab, int milliseconds = Silence) =>
        tab.EvaluateAsync($"new Promise(done => setTimeout(done, {milliseconds}))");

    public static async Task<string> TextAsync(this BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    public static Task<string> TransformAsync(this BrowserTab tab) => tab.TextAsync("element.querySelector('.plane-view').style.transform");

    public static void AssertView(ToldView told, double x, double y, double zoom)
    {
        Assert.Equal(zoom, told.Zoom, 6);
        Assert.Equal(x, told.X, 6);
        Assert.Equal(y, told.Y, 6);
        Assert.Equal(Width / zoom, told.Width, 6);
        Assert.Equal(Height / zoom, told.Height, 6);
    }
}
