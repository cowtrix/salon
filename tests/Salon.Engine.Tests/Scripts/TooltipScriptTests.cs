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

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the tips started");
        await test(tab);
    });

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    /// <summary>Brings the keyboard to the element: onto the one before it by script, then on by Tab.</summary>
    private static async Task TabToAsync(BrowserTab tab, string id)
    {
        await tab.EvaluateAsync($$"""
            {
              const all = [...document.querySelectorAll('button, [tabindex]')];
              all[all.indexOf(document.getElementById('{{id}}')) - 1].focus();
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
