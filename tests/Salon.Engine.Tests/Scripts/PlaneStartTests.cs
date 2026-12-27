namespace Salon.Engine.Tests.Scripts;

[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PlaneStartTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><head><style>
          body { margin: 0 }
          .plane { width: 800px; height: 600px; overflow: hidden }
        </style></head><body>
          <div class="plane" tabindex="0"><svg width="800" height="600"><g class="plane-view" data-passage=""></g></svg></div>
          <script type="module">
            import * as plane from '/plane.js';
            // Plane.razor calls the first four by name, and feedback.js imports keptView.
            window.missing = ['start', 'stop', 'resize', 'moveTo', 'keptView']
              .filter(name => typeof plane[name] !== 'function').join();
            window.told = [];
            const page = { invokeMethodAsync: (...said) => { told.push(said); return Promise.resolve(); } };
            plane.start(document.querySelector('.plane'), page,
              { bounds: { x: 0, y: 0, width: 1600, height: 1200 }, maxZoom: 2, grid: 100, key: 'trial-view' });
          </script>
        </body></html>
        """;

    [Fact]
    public Task The_plane_is_loaded_and_started_with_the_whole_picture_in_view() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("document.querySelector('.plane.ready')", "the plane started");

        Assert.Equal("", (await tab.EvaluateAsync("missing"))?.ToString());
        Assert.Equal("translate(0px, 0px) scale(0.5)", (await tab.EvaluateAsync("document.querySelector('.plane-view').style.transform"))?.ToString());
        Assert.Equal("""["ViewSettled",0,0,1600,1200,0.5,false,0]""", (await tab.EvaluateAsync("JSON.stringify(told[0])"))?.ToString());
        Assert.Equal("""{"x":0,"y":0,"zoom":0.5,"scene":""}""", (await tab.EvaluateAsync("sessionStorage.getItem('trial-view')"))?.ToString());
    });
}
