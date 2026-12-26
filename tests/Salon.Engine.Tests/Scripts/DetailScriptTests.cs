namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>detail.js</c> does for a page marked up as <c>WorldFrame.razor</c> marks it, under salon's stylesheet.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class DetailScriptTests(ScriptFixture scripts)
{
    // The page's router is stood in for: a popstate marks the world with the entry's selection, as Blazor would.
    private const string Page = """
        <!doctype html><html><head><meta name="viewport" content="width=device-width"><link rel="stylesheet" href="/salon.css"></head><body>
          <div class="world" style="height:600px">
            <div class="world-body">
              <div class="world-skin"><div tabindex="0" class="outline"><button type="button" id="row">A task</button></div></div>
              <aside class="column"><button type="button" class="back">Back</button><div class="column-detail"><button type="button" id="act">Act</button><div style="height:2000px"></div></div></aside>
            </div>
          </div>
          <script type="module">
            import * as detail from '/detail.js';
            const world = document.querySelector('.world');
            window.show = (at, open = true) => {
              world.classList.toggle('detail', !!at && open);
              if (at) world.dataset.at = at; else delete world.dataset.at;
            };
            addEventListener('popstate', () => { const at = history.state; setTimeout(() => show(at)); });
            window.closeOver = detail.closeOver;
            window.open_ = at => { history.pushState(at, ''); show(at); };
            document.querySelector('.back').onclick = () => detail.back();
            detail.watch({ invokeMethodAsync: (_, narrow) => { window.narrow = narrow; return Promise.resolve(); } });
            window.seen = () => `${world.dataset.at ?? '-'} ${document.activeElement.id || document.activeElement.classList[0] || document.activeElement.localName}`;
          </script>
        </body></html>
        """;

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.seen", "the script started");
        await test(tab);
    }, width: 390, height: 844);

    private static Task BecomesAsync(BrowserTab tab, string seen) => tab.WaitUntilAsync($"seen() === '{seen}'", $"\"{seen}\"");

    [Fact]
    public Task Back_returns_the_focus_and_the_scroll_of_each_selection_left() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("row.focus(); open_('one')");
        await BecomesAsync(tab, "one back");
        await tab.EvaluateAsync("act.focus(); document.querySelector('.column-detail').scrollTop = 300");
        await tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 50)))");
        await tab.EvaluateAsync("open_('two')");
        await BecomesAsync(tab, "two back");

        await tab.PressAsync("Enter");
        await BecomesAsync(tab, "one act");
        await tab.WaitUntilAsync("document.querySelector('.column-detail').scrollTop === 300", "the scroll returned");

        await tab.EvaluateAsync("history.back()");
        await BecomesAsync(tab, "- row");
    });

    [Fact]
    public Task A_scroll_the_script_makes_is_not_kept_for_the_selection_gone_back_to() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("row.focus(); open_('one')");
        await BecomesAsync(tab, "one back");
        await tab.EvaluateAsync("document.querySelector('.column-detail').scrollTop = 300");
        await tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 50)))");

        // The script sets the scroll of 'two' to 0 in its frame; Back is made in that same frame, before the browser sends the event.
        await tab.EvaluateAsync("""
            new Promise(done => {
              open_('two');
              requestAnimationFrame(() => {
                history.replaceState('one', '');
                dispatchEvent(new PopStateEvent('popstate'));
                show('one');
                done();
              });
            })
            """);
        await BecomesAsync(tab, "one back");
        await tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(done, 50))))");
        await tab.WaitUntilAsync("document.querySelector('.column-detail').scrollTop === 300", "the scroll returned");
    });

    [Theory]
    [InlineData("chat")]
    [InlineData("dialog")]
    public Task A_step_through_history_closes_what_lies_over_the_selection_and_says_so(string over) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one')");
        await BecomesAsync(tab, "one back");
        await tab.EvaluateAsync(over == "chat"
            ? "document.body.insertAdjacentHTML('beforeend', '<div class=\"bar-wrap\" data-open><button data-bar-close onclick=\"this.parentElement.remove()\">x</button></div>')"
            : "document.body.insertAdjacentHTML('beforeend', '<div class=\"modal-backdrop\" onclick=\"this.remove()\"></div>')");

        // A navigation that no step through history asked for closes nothing.
        Assert.Equal("false", (await tab.EvaluateAsync("String(closeOver())"))!.ToString());

        await tab.EvaluateAsync("dispatchEvent(new PopStateEvent('popstate'))");

        Assert.Equal("true", (await tab.EvaluateAsync("String(closeOver())"))!.ToString());
        await tab.WaitUntilAsync("!document.querySelector('.bar-wrap, .modal-backdrop')", "what lay over the page closed");
    });

    [Fact]
    public Task A_column_closed_over_a_selection_leaves_the_focus_on_the_skin() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("row.focus(); open_('one')");
        await BecomesAsync(tab, "one back");

        await tab.EvaluateAsync("show('one', false)");
        await BecomesAsync(tab, "one row");

        // A press on the skin that selects something else leaves the column closed.
        await tab.EvaluateAsync("show('two', false)");
        await tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 50)))");
        await BecomesAsync(tab, "two row");

        await tab.EvaluateAsync("show('two')");
        await BecomesAsync(tab, "two back");
    });

    [Fact]
    public Task The_skin_is_covered_only_by_an_open_column_at_640_pixels_and_below_and_stays_where_it_was() => RunAsync(async tab =>
    {
        const string Covered = "getComputedStyle(document.querySelector('.world-skin')).visibility === 'hidden'";
        await tab.EvaluateAsync("open_('one')");
        await tab.WaitUntilAsync($"narrow && {Covered} && document.querySelector('.column').offsetWidth === innerWidth", "the detail has the width");

        await tab.EmulateAsync(641, 844, dark: false, reducedMotion: false);
        await tab.WaitUntilAsync($"!narrow && !({Covered}) && !document.querySelector('.back').checkVisibility()", "the two stand side by side");

        await tab.EmulateAsync(640, 844, dark: false, reducedMotion: false);
        await tab.WaitUntilAsync($"narrow && {Covered}", "the detail has the width again");

        await tab.EvaluateAsync("show('one', false)");
        await tab.WaitUntilAsync($"!({Covered}) && !document.querySelector('.column').checkVisibility() && document.querySelector('.world-skin').offsetWidth === innerWidth", "the skin has the width");
    });

    [Fact]
    public Task The_strip_is_shown_only_at_640_pixels_and_below_and_stays_in_view_while_the_skin_scrolls() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            document.querySelector('.outline').style.minHeight = '2000px';
            document.querySelector('.world-skin').insertAdjacentHTML('beforeend', '<section class="strip"><button type="button">Back</button></section>');
            """);
        const string Strip = "document.querySelector('.strip')";
        const string Under = $"{Strip}.checkVisibility() && Math.abs({Strip}.getBoundingClientRect().bottom - document.querySelector('.world-skin').getBoundingClientRect().bottom) < 1";
        await tab.WaitUntilAsync(Under, "the strip is at the foot of the skin");

        await tab.EvaluateAsync("document.querySelector('.world-skin').scrollTop = 500");
        await tab.WaitUntilAsync($"document.querySelector('.world-skin').scrollTop === 500 && {Under}", "the strip stayed");

        await tab.EmulateAsync(641, 844, dark: false, reducedMotion: false);
        await tab.WaitUntilAsync($"!{Strip}.checkVisibility()", "a wide window has no strip");
    });
}
