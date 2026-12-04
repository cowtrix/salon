namespace Salon.Engine.Tests.Scripts;

/// <summary>What a tab does reaches the page as the browser's own input, with what the browser does by it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class BrowserInputTests(ScriptFixture scripts)
{
    // Every event is written down as the browser gave it; one made by a script would not be trusted.
    private const string Page = """
        <!doctype html><html><head><style>
          body { margin: 0; height: 3000px }
          #pad { position: absolute; left: 100px; top: 100px; width: 200px; height: 200px; background: #ccc; user-select: none }
        </style></head><body>
          <button id="first">First</button><button id="second">Second</button><input id="words" aria-label="Words">
          <div id="pad" role="button" aria-label="Pad"></div>
          <script>
            window.log = [];
            const note = (e, more) => { if (e.isTrusted) log.push([e.type, e.target.id || e.target.localName, ...more].join(' ')); };
            for (const type of ['pointerdown', 'pointerup', 'click', 'mouseover']) {
              addEventListener(type, e => note(e, []), true);
            }
            addEventListener('keydown', e => note(e, [e.key, ['ctrl', 'shift', 'alt', 'meta'].filter(m => e[m + 'Key']).join('+') || '-']), true);
            addEventListener('keyup', e => note(e, [e.key]), true);
            addEventListener('input', e => note(e, [e.target.value]), true);
            addEventListener('wheel', e => note(e, [e.deltaX, e.deltaY, e.clientX, e.clientY]), true);
            for (const type of ['pointerdown', 'pointermove', 'pointerup']) {
              pad.addEventListener(type, e => { if (e.isTrusted) (window.path ??= []).push([e.type, e.clientX, e.clientY, e.buttons]); });
            }
          </script>
        </body></html>
        """;

    private static async Task<string[]> LogAsync(BrowserTab tab, string type) =>
        (await tab.EvaluateAsync($"log.filter(l => l.startsWith('{type} ')).join('\\n')"))!.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    [Fact]
    public Task A_click_presses_and_lets_go_on_the_target() => scripts.RunAsync(Page, async tab =>
    {
        await tab.ClickAsync(PageTarget.Named("Second", "button"));

        await tab.WaitUntilAsync("log.includes('click second')", "the click");
        Assert.Equal(["pointerdown second"], await LogAsync(tab, "pointerdown"));
        Assert.Equal(["pointerup second"], await LogAsync(tab, "pointerup"));
        Assert.Equal(["click second"], await LogAsync(tab, "click"));
        Assert.Equal("second", await ValueAsync(tab, "document.activeElement.id"));
    });

    [Fact]
    public Task A_hover_puts_the_pointer_over_the_target_and_presses_nothing() => scripts.RunAsync(Page, async tab =>
    {
        await tab.HoverAsync(PageTarget.Named("Pad"));

        await tab.WaitUntilAsync("pad.matches(':hover')", "the pointer over the pad");
        Assert.Contains("mouseover pad", await LogAsync(tab, "mouseover"));
        Assert.Empty(await LogAsync(tab, "pointerdown"));
    });

    [Fact]
    public Task Typing_writes_into_the_target_key_by_key_and_then_into_what_has_the_focus() => scripts.RunAsync(Page, async tab =>
    {
        await tab.TypeAsync("Hi /é", PageTarget.Named("Words", "textbox"));
        await tab.TypeAsync("2!");

        await tab.WaitUntilAsync("words.value === 'Hi /é2!'", "the words");
        Assert.Equal(7, (await LogAsync(tab, "input")).Length);
        Assert.Contains("keydown words H -", await LogAsync(tab, "keydown"));
        Assert.Contains("keyup words H", await LogAsync(tab, "keyup"));
    });

    [Fact]
    public Task Tab_moves_the_focus_and_Shift_Tab_moves_it_back() => scripts.RunAsync(Page, async tab =>
    {
        await tab.EvaluateAsync("first.focus()");

        await tab.PressAsync("Tab");
        await tab.WaitUntilAsync("document.activeElement === second", "the focus on the second button");
        await tab.PressAsync("Shift+Tab");

        await tab.WaitUntilAsync("document.activeElement === first", "the focus back on the first");
        Assert.Equal(["keydown first Tab -", "keydown second Tab shift"], await LogAsync(tab, "keydown"));
    });

    [Theory]
    [InlineData("Enter")]
    [InlineData("Space")]
    public Task Enter_and_Space_press_the_button_that_has_the_focus(string key) => scripts.RunAsync(Page, async tab =>
    {
        await tab.EvaluateAsync("second.focus()");

        await tab.PressAsync(key);

        await tab.WaitUntilAsync("log.includes('click second')", "the button pressed");
    });

    [Fact]
    public Task A_key_arrives_with_its_name_and_what_is_held_with_it() => scripts.RunAsync(Page, async tab =>
    {
        await tab.EvaluateAsync("words.focus()");

        foreach (var key in new[] { "Escape", "Control+K", "Control+Shift+K", "/", "ArrowDown", "Alt+x", "Meta+Enter", "+" })
        {
            await tab.PressAsync(key);
        }

        await tab.WaitUntilAsync("log.includes('keyup words +')", "the last key");
        Assert.Equal(
            [
                "keydown words Escape -", "keydown words k ctrl", "keydown words K ctrl+shift", "keydown words / -",
                "keydown words ArrowDown -", "keydown words x alt", "keydown words Enter meta", "keydown words + -",
            ],
            await LogAsync(tab, "keydown"));
        // Only the keys that write, pressed alone, have written.
        Assert.Equal("/+", await ValueAsync(tab, "words.value"));
        var unknown = await Assert.ThrowsAsync<InvalidOperationException>(() => tab.PressAsync("Control+Nothing"));
        Assert.Contains("is not a key", unknown.Message);
    });

    [Fact]
    public Task A_wheel_turns_over_the_target_and_the_page_scrolls_by_it() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WheelAsync(PageTarget.Named("Pad"), 0, 40);

        await tab.WaitUntilAsync("scrollY === 40", "the page scrolled");
        Assert.Equal(["wheel pad 0 40 200 200"], await LogAsync(tab, "wheel"));
    });

    [Fact]
    public Task A_drag_presses_on_the_target_moves_that_far_with_the_button_held_and_lets_go() => scripts.RunAsync(Page, async tab =>
    {
        await tab.DragAsync(PageTarget.Named("Pad"), 60, -30);

        await tab.WaitUntilAsync("window.path?.some(p => p[0] === 'pointerup')", "the button let go");
        // The move that brought the pointer there is made with nothing held.
        Assert.Equal("pointerdown,200,200,1", await ValueAsync(tab, "path.find(p => p[0] === 'pointerdown').join()"));
        Assert.Equal("pointermove,260,170,1", await ValueAsync(tab, "path.filter(p => p[0] === 'pointermove').at(-1).join()"));
        Assert.Equal("pointerup,260,170,0", await ValueAsync(tab, "path.at(-1).join()"));
        Assert.Equal("true", await ValueAsync(tab, "path.slice(path.findIndex(p => p[0] === 'pointerdown'), -1).every(p => p[3] === 1)"));
    });
}
