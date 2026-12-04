namespace Salon.Engine.Tests.Scripts;

/// <summary>How a tab finds what is to be acted on, and why it will not.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class BrowserTargetTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><head><title>Send</title><style>
          body { margin: 0; height: 2000px }
          button, input { margin: 4px }
          #veil { position: absolute; left: 0; top: 300px; width: 400px; height: 60px }
          #veiled { position: absolute; left: 10px; top: 310px }
          #scroller { position: absolute; left: 500px; top: 0; width: 200px; height: 50px; overflow: hidden }
          #clipped { position: relative; top: 200px }
          #low { position: absolute; top: 1500px }
          #gone { display: none }
          #unseen { visibility: hidden }
        </style></head><body>
          <button id="pin">Pin</button>
          <button id="close" aria-label="Close">×</button>
          <h2>Send</h2>
          <button id="send"><span>Send</span></button>
          <label for="words">Your words</label><input id="words">
          <span id="by">Told by another</span><button id="told" aria-labelledby="by">x</button>
          <svg width="100" height="40"><g id="mark" role="button" aria-label="Task one, waiting"><rect width="100" height="40"/></g></svg>
          <button class="twin">Twin</button><button class="twin">Twin</button><button class="twin">Twin</button>
          <button id="veiled">Veiled</button><div id="veil" class="panel">Saving</div>
          <div id="scroller"><button id="clipped">Clipped</button></div>
          <button id="low">Low</button>
          <button id="gone">Gone</button>
          <button id="unseen">Unseen</button>
        </body></html>
        """;

    private static async Task<string> AtAsync(BrowserTab tab, PageTarget target)
    {
        var at = await tab.FindAsync(target);
        return (await tab.EvaluateAsync(FormattableString.Invariant($"document.elementFromPoint({at.X}, {at.Y}).closest('[id]').id")))!.ToString();
    }

    private static Task<TargetRefusedException> RefusedAsync(BrowserTab tab, PageTarget target) =>
        Assert.ThrowsAsync<TargetRefusedException>(() => tab.FindAsync(target));

    [Fact]
    public Task A_thing_is_found_by_the_name_and_role_the_browser_computes_for_it() => scripts.RunAsync(Page, async tab =>
    {
        Assert.Equal("pin", await AtAsync(tab, PageTarget.Named("Pin", "button")));
        Assert.Equal("pin", await AtAsync(tab, PageTarget.Named("Pin")));
        Assert.Equal("close", await AtAsync(tab, PageTarget.Named("Close", "button")));
        Assert.Equal("send", await AtAsync(tab, PageTarget.Named("Send", "button")));
        Assert.Equal("words", await AtAsync(tab, PageTarget.Named("Your words", "textbox")));
        Assert.Equal("told", await AtAsync(tab, PageTarget.Named("Told by another", "button")));
        Assert.Equal("mark", await AtAsync(tab, PageTarget.Named("Task one, waiting", "button")));
    });

    [Fact]
    public Task A_thing_is_found_by_a_selector() => scripts.RunAsync(Page, async tab =>
    {
        Assert.Equal("words", await AtAsync(tab, PageTarget.Selected("input#words")));
        Assert.Equal("mark", await AtAsync(tab, PageTarget.Selected("[aria-label^='Task one']")));
    });

    [Fact]
    public Task A_name_that_nothing_has_whole_is_refused_with_the_names_there_are() => scripts.RunAsync(Page, async tab =>
    {
        var refused = await RefusedAsync(tab, PageTarget.Named("Pin it", "button"));

        Assert.Equal(TargetRefusal.NoMatch, refused.Refusal);
        Assert.Equal(0, refused.Count);
        Assert.Equal("Nothing is named the button \"Pin it\".", refused.Message);
        Assert.All(refused.Others, other => Assert.Equal("button", other.Role));
        Assert.Contains(new NamedThing("button", "Pin"), refused.Others);
        Assert.Contains(new NamedThing("button", "Close"), refused.Others);
        Assert.DoesNotContain(refused.Others, other => other.Name == "Gone");
        // Part of a name is not the name, and the title of the page and runs of its text are not things.
        Assert.Equal(TargetRefusal.NoMatch, (await RefusedAsync(tab, PageTarget.Named("Pi"))).Refusal);
        Assert.Equal(TargetRefusal.NoMatch, (await RefusedAsync(tab, PageTarget.Named("Saving"))).Refusal);
        Assert.Equal(TargetRefusal.NoMatch, (await RefusedAsync(tab, PageTarget.Named("Pin", "textbox"))).Refusal);
    });

    [Fact]
    public Task A_selector_that_matches_nothing_is_refused() => scripts.RunAsync(Page, async tab =>
    {
        var refused = await RefusedAsync(tab, PageTarget.Selected("#nowhere"));

        Assert.Equal(TargetRefusal.NoMatch, refused.Refusal);
        Assert.Equal("Nothing matches the selector \"#nowhere\".", refused.Message);
    });

    [Fact]
    public Task More_than_one_match_is_refused_with_their_number() => scripts.RunAsync(Page, async tab =>
    {
        var named = await RefusedAsync(tab, PageTarget.Named("Twin", "button"));
        var selected = await RefusedAsync(tab, PageTarget.Selected(".twin"));
        // A heading and a button share this name, which only a role tells apart.
        var shared = await RefusedAsync(tab, PageTarget.Named("Send"));

        Assert.Equal((TargetRefusal.SeveralMatches, 3), (named.Refusal, named.Count));
        Assert.Equal("3 things are named the button \"Twin\".", named.Message);
        Assert.Equal((TargetRefusal.SeveralMatches, 3), (selected.Refusal, selected.Count));
        Assert.Equal((TargetRefusal.SeveralMatches, 2), (shared.Refusal, shared.Count));
    });

    [Theory]
    [InlineData("#low")]
    [InlineData("#clipped")]
    [InlineData("#gone")]
    [InlineData("#unseen")]
    public Task A_thing_that_is_not_in_view_is_refused(string css) => scripts.RunAsync(Page, async tab =>
    {
        var refused = await RefusedAsync(tab, PageTarget.Selected(css));

        Assert.Equal(TargetRefusal.NotInView, refused.Refusal);
        Assert.EndsWith("is not in view.", refused.Message, StringComparison.Ordinal);
    });

    [Fact]
    public Task A_thing_under_another_is_refused_with_what_covers_it() => scripts.RunAsync(Page, async tab =>
    {
        var refused = await RefusedAsync(tab, PageTarget.Named("Veiled", "button"));

        Assert.Equal(TargetRefusal.Covered, refused.Refusal);
        Assert.Equal("div#veil \"Saving\"", refused.CoveredBy);
        Assert.EndsWith("is covered by div#veil \"Saving\".", refused.Message, StringComparison.Ordinal);
    });

    [Fact]
    public Task What_cannot_be_found_is_not_acted_on() => scripts.RunAsync(Page, async tab =>
    {
        await tab.EvaluateAsync("window.pressed = 0; addEventListener('pointerdown', () => pressed++, true)");

        await Assert.ThrowsAsync<TargetRefusedException>(() => tab.ClickAsync(PageTarget.Named("Veiled")));
        await Assert.ThrowsAsync<TargetRefusedException>(() => tab.DragAsync(PageTarget.Selected(".twin"), 10, 10));
        await Assert.ThrowsAsync<TargetRefusedException>(() => tab.TypeAsync("x", PageTarget.Selected("#low")));

        Assert.Equal("0", (await tab.EvaluateAsync("pressed"))?.ToString());
    });
}
