namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>bar.js</c> does to a bar marked up as <c>CommandBar.razor</c> marks it, under salon's stylesheet.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class BarScriptTests(ScriptFixture scripts)
{
    // The page holds back the form's own submission and counts it. A key's "taken" is what it was once all had heard it.
    private const string Page = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <header class="top">
            <div class="name"><button type="button" id="before">Before</button></div>
            <div class="bar-wrap">
              <button type="button" class="bar-fake" data-bar-open aria-controls="bar-panel">
                <span class="bar-to">To <b>demo</b></span>
                <span class="bar-fake-box blank">Message…</span>
                <kbd class="bar-key" aria-hidden="true">/</kbd>
                <span class="bar-key-said">or a command beginning with a stroke</span>
              </button>
              <div class="bar-panel" id="bar-panel" role="region" tabindex="-1" aria-label="Conversation and commands">
                <form class="bar" role="search">
                  <textarea class="bar-input" rows="1" data-enter-sends aria-label="A message to demo, or a command beginning with a stroke" autocomplete="off" spellcheck="false"></textarea>
                  <kbd class="bar-key" aria-hidden="true">/</kbd>
                  <button type="submit" class="bar-send icon-button" aria-label="Send"><svg class="icon"></svg></button>
                </form>
                <header class="bar-panel-head">
                  <nav class="bar-target" aria-label="Who this is with"><ol><li aria-current="true"><b>demo</b></li></ol></nav>
                  <div class="bar-chips" role="group" aria-label="Commands that apply"><button type="button"><code>/find</code></button></div>
                  <button type="button" class="pin icon-button" aria-pressed="false" aria-label="Pin"><svg class="icon"></svg></button>
                  <button type="button" class="shut icon-button" data-bar-close aria-label="Close"><svg class="icon"></svg></button>
                </header>
              </div>
            </div>
          </header>
          <main style="margin-top: 300px">
            <button type="button" id="after">After</button>
            <p id="elsewhere">Elsewhere on the page</p>
            <input id="words" aria-label="Words">
            <textarea id="notes" aria-label="Notes"></textarea>
            <select id="choice" aria-label="Choice"><option>one</option><option>two</option></select>
            <div id="prose" contenteditable="true" role="textbox" aria-label="Prose" style="min-height: 2em"></div>
          </main>
          <script type="module">
            import * as bar from '/bar.js';
            const wrap = document.querySelector('.bar-wrap');
            const box = wrap.querySelector('.bar-input');
            window.submits = 0;
            window.inputs = [];
            window.keys = [];
            wrap.querySelector('form').addEventListener('submit', e => { e.preventDefault(); submits++; });
            box.addEventListener('input', () => inputs.push(box.value));
            addEventListener('keydown', e => { if (window.takeFirst) e.preventDefault(); }, true);
            addEventListener('keydown', e => keys.push(`${e.key} ${e.defaultPrevented ? 'taken' : 'left'}`));
            window.seen = () => {
              const at = document.activeElement;
              return `${wrap.querySelector('.bar-panel').checkVisibility() ? 'shown' : 'shut'} ${at.id || at.classList[0] || at.localName}`;
            };
            bar.start(wrap);
            Object.assign(window, { bar, wrap, box });
          </script>
        </body></html>
        """;

    [Fact]
    public Task The_bar_is_told_whether_the_window_is_narrow_at_first_and_as_it_changes() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("bar.stop(wrap); bar.start(wrap, { invokeMethodAsync: (_, narrow) => { window.told = narrow; return Promise.resolve(); } })");
        await tab.WaitUntilAsync("window.told === false", "a wide window said");

        await tab.EmulateAsync(640, 844, dark: false, reducedMotion: false);
        await tab.WaitUntilAsync("window.told === true", "a narrow window said");
    });

    private static readonly PageTarget StandIn = PageTarget.Selected(".bar-fake");
    private static readonly PageTarget Close = PageTarget.Named("Close", "button");
    private static readonly PageTarget Elsewhere = PageTarget.Selected("#elsewhere");

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.bar", "the bar started");
        await test(tab);
    });

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    /// <summary>Waits for the panel to be shown or shut and the focus to be on what is named.</summary>
    private static Task BecomesAsync(BrowserTab tab, string seen) => tab.WaitUntilAsync($"seen() === '{seen}'", $"\"{seen}\"");

    /// <summary>For a claim that nothing happens: gives it the time to, then says how the page stands.</summary>
    private static async Task StaysAsync(BrowserTab tab, string seen)
    {
        await tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 150)))");
        Assert.Equal(seen, await ValueAsync(tab, "seen()"));
    }

    private static async Task OpenByPressAsync(BrowserTab tab)
    {
        await tab.ClickAsync(StandIn);
        await BecomesAsync(tab, "shown bar-input");
    }

    private static async Task DismissByEscapeAsync(BrowserTab tab)
    {
        await tab.PressAsync("Escape");
        await BecomesAsync(tab, "shut bar-fake");
    }

    private static async Task FocusAsync(BrowserTab tab, string id)
    {
        await tab.EvaluateAsync($"{id}.focus()");
        await BecomesAsync(tab, $"shut {id}");
    }

    // Added here and not to the page, where they would come between the stand-in and the panel for the Tab key.
    [Theory]
    [InlineData("bar-others")]
    [InlineData("bar-question")]
    [InlineData("bar-side-details")]
    public Task A_button_that_lies_on_the_stand_in_takes_its_own_press(string name) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync($$"""
            wrap.querySelector('.bar-fake').insertAdjacentHTML('afterend', '<div class="bar-side"><button type="button" class="{{name}}">Aside</button></div>');
            window.presses = 0;
            wrap.querySelector('.{{name}}').addEventListener('click', () => presses++);
            """);

        await tab.ClickAsync(PageTarget.Selected($".{name}"));

        await tab.WaitUntilAsync("presses === 1", "the button's click");
        await StaysAsync(tab, "shut body");
    });

    [Fact]
    public Task The_panel_opens_when_the_focus_comes_from_outside_and_the_box_takes_it() => RunAsync(async tab =>
    {
        await FocusAsync(tab, "before");

        await tab.PressAsync("Tab");

        await BecomesAsync(tab, "shown bar-input");
    });

    [Fact]
    public Task Shift_Tab_back_to_the_stand_in_closes_the_panel() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);

        await tab.PressAsync("Shift+Tab");

        await BecomesAsync(tab, "shut bar-fake");
        await StaysAsync(tab, "shut bar-fake");
    });

    [Fact]
    public Task A_press_elsewhere_closes_the_panel() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);

        await tab.ClickAsync(Elsewhere);

        await BecomesAsync(tab, "shut body");
    });

    [Fact]
    public Task The_panel_stays_open_while_the_focus_moves_within_it_and_closes_when_it_goes_elsewhere() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);

        foreach (var within in new[] { "bar-send", "button", "pin", "shut" })
        {
            await tab.PressAsync("Tab");
            // The chip has neither an id nor a class.
            await BecomesAsync(tab, $"shown {within}");
        }

        await tab.PressAsync("Tab");

        await BecomesAsync(tab, "shut after");
    });

    [Fact]
    public Task Focus_lost_to_nothing_leaves_the_panel_open() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.PressAsync("Tab");
        await BecomesAsync(tab, "shown bar-send");

        await tab.EvaluateAsync("document.activeElement.disabled = true");

        await BecomesAsync(tab, "shown body");
        await StaysAsync(tab, "shown body");
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task The_close_control_dismisses_the_panel_and_puts_the_focus_on_the_stand_in(bool byKey) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);

        if (byKey)
        {
            await tab.EvaluateAsync("wrap.querySelector('[data-bar-close]').focus()");
            await tab.PressAsync("Enter");
        }
        else
        {
            await tab.ClickAsync(Close);
        }

        await BecomesAsync(tab, "shut bar-fake");
        await StaysAsync(tab, "shut bar-fake");
    });

    [Fact]
    public Task A_dismissed_panel_stays_shut_when_the_focus_returns_to_the_stand_in_from_nothing() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await DismissByEscapeAsync(tab);

        // As when the window is left and come back to: no element is where the focus came from.
        await tab.EvaluateAsync("document.activeElement.blur(); wrap.querySelector('.bar-fake').focus()");

        await StaysAsync(tab, "shut bar-fake");
    });

    [Theory]
    [InlineData("press")]
    [InlineData("Enter")]
    public Task A_press_of_the_stand_in_opens_a_dismissed_panel(string by) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await DismissByEscapeAsync(tab);

        if (by == "press")
        {
            await tab.ClickAsync(StandIn);
        }
        else
        {
            await tab.PressAsync(by);
        }

        await BecomesAsync(tab, "shown bar-input");
    });

    // Only a pinned panel leaves a dismissed bar a box to type in. Unpinned then, it is shown only if it has opened.
    [Theory]
    [InlineData("", "shut body")]
    [InlineData("x", "shown bar-input")]
    public Task A_dismissed_panel_opens_again_by_typing_and_not_by_the_focus_alone(string typed, string unpinned) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("wrap.classList.add('pinned')");
        await tab.ClickAsync(PageTarget.Selected(".bar-input"));
        await tab.PressAsync("Escape");
        await BecomesAsync(tab, "shown bar-fake");
        await tab.PressAsync("Tab");
        await BecomesAsync(tab, "shown bar-input");

        await tab.TypeAsync(typed);
        await tab.WaitUntilAsync($"box.value === '{typed}'", "the typing");
        await tab.EvaluateAsync("wrap.classList.remove('pinned')");

        await BecomesAsync(tab, unpinned);
        await StaysAsync(tab, unpinned);
    });

    [Fact]
    public Task A_dismissed_panel_opens_when_the_focus_comes_from_elsewhere_again() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await DismissByEscapeAsync(tab);
        await tab.PressAsync("Shift+Tab");
        await BecomesAsync(tab, "shut before");

        await tab.PressAsync("Tab");

        await BecomesAsync(tab, "shown bar-input");
    });

    [Fact]
    public Task Enter_submits_once_and_writes_nothing() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.TypeAsync("hello");

        await tab.PressAsync("Enter");

        await tab.WaitUntilAsync("submits > 0", "the submission");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("1", await ValueAsync(tab, "submits"));
        Assert.Equal("hello", await ValueAsync(tab, "box.value"));
    });

    [Fact]
    public Task Shift_Enter_makes_a_line_and_submits_nothing() => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.TypeAsync("one");

        await tab.PressAsync("Shift+Enter");
        await tab.TypeAsync("two");

        await tab.WaitUntilAsync("box.value === 'one\\ntwo'", "the second line");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("0", await ValueAsync(tab, "submits"));
    });

    [Theory]
    [InlineData(" \\n\\t ")]
    public Task Enter_on_a_blank_box_submits_nothing_and_writes_nothing(string held) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.EvaluateAsync($"box.value = '{held}'");

        await tab.PressAsync("Enter");

        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("0", await ValueAsync(tab, "submits"));
        Assert.Equal("true", await ValueAsync(tab, $"box.value === '{held}'"));
    });

    // The browser's input cannot say that a key was pressed while composing, so the event is made in the page.
    [Theory]
    [InlineData("isComposing: true")]
    [InlineData("keyCode: 229")]
    public Task Enter_pressed_while_composing_submits_nothing_and_is_left_to_the_browser(string composing) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.TypeAsync("word");
        const string Enter = "box.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true";

        // True where nothing prevented what the browser does by the key.
        Assert.Equal("true", await ValueAsync(tab, $"{Enter}, {composing} }}))"));

        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("0", await ValueAsync(tab, "submits"));
        Assert.Equal("false", await ValueAsync(tab, $"{Enter} }}))"));
        Assert.Equal("1", await ValueAsync(tab, "submits"));
    });

    [Fact]
    public Task A_stroke_from_the_page_leads_to_the_box_and_is_written_into_an_empty_one() => RunAsync(async tab =>
    {
        await FocusAsync(tab, "after");

        await tab.PressAsync("/");

        await BecomesAsync(tab, "shown bar-input");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("/", await ValueAsync(tab, "box.value"));
        Assert.Equal("""["/"]""", await ValueAsync(tab, "JSON.stringify(inputs)"));
    });

    [Theory]
    [InlineData("/")]
    [InlineData("Control+K")]
    public Task A_key_that_leads_to_the_box_writes_nothing_into_one_that_holds_words(string key) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await tab.TypeAsync("kept");
        await tab.ClickAsync(Elsewhere);
        await BecomesAsync(tab, "shut body");
        await tab.EvaluateAsync("inputs.length = 0");

        await tab.PressAsync(key);

        await BecomesAsync(tab, "shown bar-input");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("kept", await ValueAsync(tab, "box.value"));
        Assert.Equal("0", await ValueAsync(tab, "inputs.length"));
    });

    [Fact]
    public Task Ctrl_K_from_the_page_leads_to_the_box_and_writes_nothing() => RunAsync(async tab =>
    {
        await FocusAsync(tab, "after");

        await tab.PressAsync("Control+K");

        await BecomesAsync(tab, "shown bar-input");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("", await ValueAsync(tab, "box.value"));
        Assert.Equal("k taken", await ValueAsync(tab, "keys.at(-1)"));
    });

    [Theory]
    [InlineData("/")]
    [InlineData("Control+K")]
    public Task A_key_that_leads_to_the_box_opens_a_dismissed_panel(string key) => RunAsync(async tab =>
    {
        await OpenByPressAsync(tab);
        await DismissByEscapeAsync(tab);

        await tab.PressAsync(key);

        await BecomesAsync(tab, "shown bar-input");
    });

    [Theory]
    [InlineData("words", "/")]
    [InlineData("notes", "/")]
    [InlineData("choice", "one")]
    [InlineData("prose", "/")]
    public Task A_stroke_is_left_to_what_is_being_written_in_elsewhere(string id, string holds) => RunAsync(async tab =>
    {
        await FocusAsync(tab, id);

        await tab.PressAsync("/");

        await StaysAsync(tab, $"shut {id}");
        Assert.Equal(holds, await ValueAsync(tab, $"{id}.value ?? {id}.textContent"));
        Assert.Equal("/ left", await ValueAsync(tab, "keys.at(-1)"));
        Assert.Equal("", await ValueAsync(tab, "box.value"));
    });

    [Theory]
    [InlineData("words", "")]
    [InlineData("notes", "")]
    [InlineData("choice", "one")]
    [InlineData("prose", "")]
    public Task Ctrl_K_is_taken_while_writing_elsewhere(string id, string holds) => RunAsync(async tab =>
    {
        await FocusAsync(tab, id);

        await tab.PressAsync("Control+K");

        await BecomesAsync(tab, "shown bar-input");
        Assert.Equal("k taken", await ValueAsync(tab, "keys.at(-1)"));
        Assert.Equal(holds, await ValueAsync(tab, $"{id}.value ?? {id}.textContent"));
    });

    [Theory]
    [InlineData("/", "/")]
    [InlineData("Control+K", "k")]
    public Task No_key_leads_to_the_box_while_a_modal_is_open(string key, string named) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""document.querySelector('main').insertAdjacentHTML('beforeend', '<div class="modal" role="dialog" aria-modal="true" aria-label="Start"></div>')""");
        await FocusAsync(tab, "after");

        await tab.PressAsync(key);

        await StaysAsync(tab, "shut after");
        Assert.Equal($"{named} left", await ValueAsync(tab, "keys.at(-1)"));
        Assert.Equal("", await ValueAsync(tab, "box.value"));
    });

    [Theory]
    [InlineData("/")]
    [InlineData("Control+K")]
    public Task A_key_already_taken_does_not_lead_to_the_box(string key) => RunAsync(async tab =>
    {
        await FocusAsync(tab, "after");
        await tab.EvaluateAsync("window.takeFirst = true");

        await tab.PressAsync(key);

        await StaysAsync(tab, "shut after");
        Assert.Equal("", await ValueAsync(tab, "box.value"));
    });

    [Fact]
    public Task Open_shows_the_panel_with_the_box_focused_though_it_was_dismissed() => RunAsync(async tab =>
    {
        await FocusAsync(tab, "after");

        await tab.EvaluateAsync("bar.open(wrap)");
        await BecomesAsync(tab, "shown bar-input");

        await DismissByEscapeAsync(tab);
        await tab.EvaluateAsync("bar.open(wrap)");

        await BecomesAsync(tab, "shown bar-input");
    });

    [Fact]
    public Task Starting_twice_does_what_starting_once_does() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("bar.start(wrap)");
        await FocusAsync(tab, "after");

        await tab.PressAsync("/");
        await BecomesAsync(tab, "shown bar-input");
        await tab.TypeAsync("find");
        await tab.PressAsync("Enter");

        await tab.WaitUntilAsync("submits > 0", "the submission");
        await StaysAsync(tab, "shown bar-input");
        Assert.Equal("1", await ValueAsync(tab, "submits"));
        Assert.Equal("/find", await ValueAsync(tab, "box.value"));
        Assert.Equal("""["/","/f","/fi","/fin","/find"]""", await ValueAsync(tab, "JSON.stringify(inputs)"));

        // One stop undoes both.
        await tab.ClickAsync(Elsewhere);
        await BecomesAsync(tab, "shut body");
        await tab.EvaluateAsync("bar.stop(wrap)");
        await tab.PressAsync("Control+K");

        await StaysAsync(tab, "shut body");
    });

    [Theory]
    [InlineData("/", "/")]
    [InlineData("Control+K", "k")]
    public Task No_key_from_the_page_is_heard_after_stop(string key, string named) => RunAsync(async tab =>
    {
        await FocusAsync(tab, "after");
        await tab.EvaluateAsync("bar.stop(wrap)");

        await tab.PressAsync(key);

        await StaysAsync(tab, "shut after");
        Assert.Equal($"{named} left", await ValueAsync(tab, "keys.at(-1)"));
        Assert.Equal("", await ValueAsync(tab, "box.value"));
    });
}
