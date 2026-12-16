namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>outline.js</c> does to a list in a box that scrolls, as <c>.world-skin</c> does on a desktop.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class OutlineScriptTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><body>
          <div id="box" style="height: 200px; overflow-y: auto">
            <div style="height: 100px" id="near">Near</div>
            <div style="height: 1000px">Between</div>
            <div style="height: 20px" id="row:demo/@plan/A-1">Far</div>
            <div style="height: 1000px">After</div>
          </div>
          <script type="module">
            import { reveal } from '/outline.js';
            window.reveal = reveal;
            window.started = true;
          </script>
        </body></html>
        """;

    private const string InBox =
        "(r => r.top >= box.getBoundingClientRect().top && r.bottom <= box.getBoundingClientRect().bottom)(document.getElementById('row:demo/@plan/A-1').getBoundingClientRect())";

    [Fact]
    public Task A_row_out_of_view_is_scrolled_into_it_and_one_in_view_is_left_where_it_is() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the script started");

        await tab.EvaluateAsync("reveal('near')");
        Assert.Equal("0", (await tab.EvaluateAsync("box.scrollTop"))!.ToString());

        await tab.EvaluateAsync("reveal('row:demo/@plan/A-1')");
        await tab.WaitUntilAsync(InBox, "the row in view");
    });
}
