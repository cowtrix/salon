namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>tooltip.js</c> reads out when the keyboard reaches an element marked up as <c>Tip.cs</c> marks it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class TooltipScriptTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <button type="button" id="before">Before</button>
          <button type="button" id="plain" data-tip="Run the step again">Retry</button>
          <button type="button" id="rows" data-tip="Usage &lt;now>"
                  data-tip-rows='[["&lt;b>bold&lt;/b>","\"3\""],["Left","4"]]'>Usage</button>
          <button type="button" id="named" data-tip="Send" aria-label="Send">s</button>
          <div id="meter" role="img" tabindex="0" data-tip="Usage" data-tip-rows='[["Left","4"]]' aria-label="Usage. Left: 4">m</div>
          <p id="other">Said already</p>
          <button type="button" id="described" data-tip="More" aria-describedby="other">d</button>
          <button type="button" id="broken" data-tip="Title alone" data-tip-rows='[["unfinished'>b</button>
          <button type="button" id="odd" data-tip="Odd rows" data-tip-rows='{"a":1}'>o</button>
          <dl><dd id="figure" tabindex="0" data-tip="Weighted tokens">5,000</dd></dl>
          <svg width="40" height="40"><circle id="dot" tabindex="0" data-tip="A dot" cx="20" cy="20" r="10"></circle></svg>
          <div id="salon-tooltip" class="tooltip" role="tooltip" hidden></div>
          <script type="module">
            import * as tips from '/tooltip.js';
            const tip = document.getElementById('salon-tooltip');
            tips.start(tip);
            window.said = id => `${tip.hidden ? 'hidden' : tip.textContent}|${document.getElementById(id).getAttribute('aria-describedby') ?? ''}`;
            window.started = true;
          </script>
        </body></html>
        """;

    // Taller than the window, and with a box that scrolls, so that the keyboard reaches elements that are out of view.
    // "scrolls" counts the scrolls the tips have heard, each a few frames after it was heard.
    private const string TallPage = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <button type="button" id="before">Before</button>
          <button type="button" id="near" data-tip="Near by">Near</button>
          <div id="box" style="height: 100px; overflow: auto">
            <button type="button" id="boxtop">Top</button>
            <div style="height: 1000px"></div>
            <button type="button" id="boxed" data-tip="In the box">Boxed</button>
            <div style="height: 1000px"></div>
          </div>
          <div style="height: 3000px"></div>
          <button type="button" id="far" data-tip="Far below">Far</button>
          <div style="height: 3000px"></div>
          <div id="plane" tabindex="0" aria-activedescendant="node"><span id="node" data-tip="A node">n</span></div>
          <div style="height: 3000px"></div>
          <div id="salon-tooltip" class="tooltip" role="tooltip" hidden></div>
          <script type="module">
            import * as tips from '/tooltip.js';
            const tip = document.getElementById('salon-tooltip');
            tips.start(tip);
            window.said = id => `${tip.hidden ? 'hidden' : tip.textContent}|${document.getElementById(id).getAttribute('aria-describedby') ?? ''}`;
            window.scrolls = 0;
            window.fewFrames = () => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => requestAnimationFrame(done))));
            document.addEventListener('scroll', async () => { await fewFrames(); window.scrolls++; }, true);
            window.started = true;
          </script>
        </body></html>
        """;

    private Task RunAsync(Func<BrowserTab, Task> test) => RunAsync(Page, test);

    private Task RunAsync(string page, Func<BrowserTab, Task> test) => scripts.RunAsync(page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the tips started");
        await test(tab);
    });

    /// <summary>Waits until the tips have heard a scroll made since <paramref name="act"/> began, and done what follows it.</summary>
    private static async Task ScrollAsync(BrowserTab tab, Func<Task> act)
    {
        var heard = await ValueAsync(tab, "scrolls");
        await act();
        await tab.WaitUntilAsync($"scrolls > {heard}", "a scroll");
    }

    /// <summary>Whether the tip stands just above or below the element, over its width, with both in the window.</summary>
    private static Task<string> BesideAsync(BrowserTab tab, string id) => ValueAsync(tab, $$"""
        (() => {
          const tip = document.getElementById('salon-tooltip').getBoundingClientRect();
          const at = document.getElementById('{{id}}').getBoundingClientRect();
          return tip.width > 0 && tip.left >= 0 && tip.top >= 0 && tip.right <= innerWidth && tip.bottom <= innerHeight
            && at.top >= 0 && at.bottom <= innerHeight && tip.left < at.right && tip.right > at.left
            && (Math.abs(tip.top - at.bottom) < 40 || Math.abs(tip.bottom - at.top) < 40);
        })()
        """);

    [Theory]
    [InlineData("far", "far", "Far below", "scrollY")]
    [InlineData("boxed", "boxed", "In the box", "box.scrollTop")]
    [InlineData("plane", "node", "A node", "scrollY")]
    public Task A_tip_that_focus_opened_stays_beside_its_element_through_the_scroll_the_focus_made(
        string focused, string holder, string words, string scrolled) => RunAsync(TallPage, async tab =>
    {
        await ScrollAsync(tab, () => TabToAsync(tab, focused));

        Assert.Equal("True", await ValueAsync(tab, $"{scrolled} > 0"), ignoreCase: true);
        Assert.Equal($"{words}|salon-tooltip", await ValueAsync(tab, $"said('{holder}')"));
        Assert.Equal("true", await BesideAsync(tab, holder), ignoreCase: true);
    });

    [Theory]
    [InlineData("wheel")]
    [InlineData("End")]
    [InlineData("scroll bar")]
    public Task A_scroll_after_the_one_the_focus_made_hides_the_tip(string by) => RunAsync(TallPage, async tab =>
    {
        await ScrollAsync(tab, () => TabToAsync(tab, "far"));

        await ScrollAsync(tab, () => by switch
        {
            "wheel" => tab.WheelAsync(PageTarget.Selected("#far"), 0, 100),
            "End" => tab.PressAsync("End"),
            _ => tab.EvaluateAsync("scrollBy(0, 100)"),
        });

        Assert.Equal("hidden|", await ValueAsync(tab, "said('far')"));
    });

    [Fact]
    public Task A_key_that_scrolls_right_after_a_focus_that_scrolled_hides_the_tip() => RunAsync(TallPage, async tab =>
    {
        await ScrollAsync(tab, async () =>
        {
            await TabToAsync(tab, "far");
            await tab.PressAsync("End");
        });
        await tab.WaitUntilAsync("scrollY + innerHeight >= document.documentElement.scrollHeight - 1", "the end of the page");
        // The count may be the focus's scroll alone: the page can be at its end before the key's scroll is heard.
        await tab.EvaluateAsync("fewFrames()");

        Assert.Equal("hidden|", await ValueAsync(tab, "said('far')"));
    });

    // A scroll set by script stands for a dragged scroll bar, which the page hears nothing else of.
    [Fact]
    public Task A_focus_that_scrolled_nothing_lets_no_later_scroll_keep_the_tip() => RunAsync(TallPage, async tab =>
    {
        await TabToAsync(tab, "near");
        await tab.EvaluateAsync("fewFrames()");
        Assert.Equal("Near by|salon-tooltip", await ValueAsync(tab, "said('near')"));

        await ScrollAsync(tab, () => tab.EvaluateAsync("scrollBy(0, 100)"));

        Assert.Equal("hidden|", await ValueAsync(tab, "said('near')"));
    });

    [Fact]
    public Task A_tip_that_hover_opened_is_hidden_by_a_scroll() => RunAsync(TallPage, async tab =>
    {
        await tab.HoverAsync(PageTarget.Selected("#near"));
        await tab.WaitUntilAsync("said('near') === 'Near by|salon-tooltip'", "the hover tip");

        await ScrollAsync(tab, () => tab.EvaluateAsync("scrollBy(0, 100)"));

        Assert.Equal("hidden|", await ValueAsync(tab, "said('near')"));
    });

    [Fact]
    public Task A_pointer_left_resting_does_not_take_the_tip_when_the_focus_scrolls_the_page_under_it() => RunAsync(TallPage, async tab =>
    {
        await tab.HoverAsync(PageTarget.Selected("#near"));
        await tab.WaitUntilAsync("said('near') === 'Near by|salon-tooltip'", "the hover tip");

        await ScrollAsync(tab, () => TabToAsync(tab, "far"));
        // Longer than the browser takes to say that something else is now under the pointer.
        await tab.EvaluateAsync("new Promise(done => setTimeout(done, 600))");

        Assert.Equal("Far below|salon-tooltip", await ValueAsync(tab, "said('far')"));
    });

    // A finger on the element whose tip is shown leaves the tip, so only the scroll it drags can hide it.
    [Fact]
    public Task A_touch_scroll_hides_a_tip_that_focus_opened() => RunAsync(TallPage, async tab =>
    {
        await ScrollAsync(tab, () => TabToAsync(tab, "far"));
        var at = await tab.FindAsync(PageTarget.Selected("#far"));
        var from = await ValueAsync(tab, "scrollY");

        await ScrollAsync(tab, async () =>
        {
            await tab.TouchAsync("touchStart", (1, at.X, at.Y));
            for (var step = 1; step <= 8; step++)
            {
                await tab.TouchAsync("touchMove", (1, at.X, at.Y - (step * 20)));
            }

            await tab.TouchAsync("touchEnd");
        });

        Assert.Equal("True", await ValueAsync(tab, $"scrollY > {from}"), ignoreCase: true);
        Assert.Equal("hidden|", await ValueAsync(tab, "said('far')"));
    });

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    /// <summary>Brings the keyboard to the element: onto the one before it by script, then on by Tab.</summary>
    private static async Task TabToAsync(BrowserTab tab, string id)
    {
        // The script's focus scrolls nothing, so that the only scroll a test hears is the one Tab makes.
        await tab.EvaluateAsync($$"""
            {
              const all = [...document.querySelectorAll('button, [tabindex]')];
              all[all.indexOf(document.getElementById('{{id}}')) - 1].focus({ preventScroll: true });
            }
            """);
        await tab.PressAsync("Tab");
        await tab.WaitUntilAsync($"document.activeElement.id === '{id}'", $"the focus on {id}");
    }

    [Theory]
    [InlineData("plain", "Run the step again")]
    [InlineData("figure", "Weighted tokens")]
    [InlineData("dot", "A dot")]
    public Task Keyboard_focus_describes_the_element_with_its_words_until_it_leaves(string id, string words) => RunAsync(async tab =>
    {
        await TabToAsync(tab, id);

        Assert.Equal($"{words}|salon-tooltip", await ValueAsync(tab, $"said('{id}')"));

        await tab.EvaluateAsync("document.activeElement.blur()");

        Assert.Equal("hidden|", await ValueAsync(tab, $"said('{id}')"));
    });

    [Fact]
    public Task A_shown_tip_is_drawn_by_the_stylesheet_next_to_its_element_and_within_the_window() => RunAsync(async tab =>
    {
        await TabToAsync(tab, "plain");

        Assert.Equal("true", await ValueAsync(tab, """
            (() => {
              const tip = document.getElementById('salon-tooltip').getBoundingClientRect();
              const at = document.getElementById('plain').getBoundingClientRect();
              return tip.width > 0 && tip.left >= 0 && tip.top >= 0 && tip.right <= innerWidth && tip.bottom <= innerHeight
                && (Math.abs(tip.top - at.bottom) < 40 || Math.abs(tip.bottom - at.top) < 40);
            })()
            """));
    });

    [Fact]
    public Task A_title_with_rows_is_read_with_breaks_and_drawn_as_text_and_never_markup() => RunAsync(async tab =>
    {
        await TabToAsync(tab, "rows");

        Assert.Equal("Usage <now>. <b>bold</b>: \"3\". Left: 4|salon-tooltip", await ValueAsync(tab, "said('rows')"));
        Assert.Equal("0", await ValueAsync(tab, "document.querySelectorAll('#salon-tooltip b').length"));
        Assert.Equal("<b>bold</b>=\"3\";Left=4", await ValueAsync(tab, """
            [...document.querySelectorAll('.tooltip-row')]
              .map(row => `${row.querySelector('.tooltip-name').textContent}=${row.querySelector('.tooltip-value').textContent}`).join(';')
            """));
    });

    [Theory]
    [InlineData("named", "Send")]
    [InlineData("meter", "Usage. Left: 4")]
    public Task An_element_whose_label_says_the_same_is_not_told_twice(string id, string words) => RunAsync(async tab =>
    {
        await TabToAsync(tab, id);

        Assert.Equal($"{words}|", await ValueAsync(tab, $"said('{id}')"));
    });

    [Fact]
    public Task A_description_an_element_already_has_is_kept_beside_the_tip_and_after_it() => RunAsync(async tab =>
    {
        await TabToAsync(tab, "described");
        Assert.Equal("More|other salon-tooltip", await ValueAsync(tab, "said('described')"));

        await tab.EvaluateAsync("document.activeElement.blur()");

        Assert.Equal("hidden|other", await ValueAsync(tab, "said('described')"));
    });

    [Theory]
    [InlineData("broken", "Title alone")]
    [InlineData("odd", "Odd rows")]
    public Task Rows_that_cannot_be_read_leave_the_title_and_the_next_tip_still_shows(string id, string title) => RunAsync(async tab =>
    {
        await TabToAsync(tab, id);
        Assert.Equal($"{title}|salon-tooltip", await ValueAsync(tab, $"said('{id}')"));

        await TabToAsync(tab, "plain");

        Assert.Equal("Run the step again|salon-tooltip", await ValueAsync(tab, "said('plain')"));
    });

    [Fact]
    public Task A_tip_that_changes_while_shown_is_drawn_again_and_one_that_goes_is_hidden() => RunAsync(async tab =>
    {
        await TabToAsync(tab, "plain");

        await tab.EvaluateAsync("plain.setAttribute('data-tip', 'Now'); plain.setAttribute('data-tip-rows', '[[\"a\",\"1\"]]')");
        await tab.WaitUntilAsync("said('plain') === 'Now. a: 1|salon-tooltip'", "the new tip");

        await tab.EvaluateAsync("plain.removeAttribute('data-tip-rows'); plain.removeAttribute('data-tip')");
        await tab.WaitUntilAsync("said('plain') === 'hidden|'", "the tip gone");
    });
}
