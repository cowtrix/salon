namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>drawer.js</c> does to a sidebar marked up as <c>Sidebar.razor</c> marks it, under salon's stylesheet.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class DrawerScriptTests(ScriptFixture scripts)
{
    // The links' own navigation is held back, as the page's router holds it back.
    private const string Page = """
        <!doctype html><html><head><meta name="viewport" content="width=device-width"><link rel="stylesheet" href="/salon.css"></head><body>
          <header class="top">
            <div class="name"><button type="button" class="menu icon-button" data-drawer-open aria-expanded="false" aria-label="Menu">Menu</button></div>
          </header>
          <div class="frame">
            <aside id="side" class="side collapsed" aria-label="Repositories">
              <button type="button" class="side-close icon-button" data-drawer-close aria-label="Close menu">x</button>
              <button type="button" class="side-toggle">Fold</button>
              <nav class="side-nav"><a class="side-link" href="list"><span class="name">All tasks</span></a></nav>
              <button type="button" class="side-add">+ Add repository</button>
            </aside>
            <div class="side-backdrop" data-drawer-close></div>
            <main><button type="button" id="behind">Behind</button></main>
          </div>
          <script type="module">
            import * as drawer from '/drawer.js';
            const side = document.querySelector('.side');
            addEventListener('click', e => e.preventDefault());
            drawer.start(side);
            window.seen = () => {
              const at = document.activeElement;
              return `${side.hasAttribute('data-open') ? 'open' : 'shut'} ${at.id || at.classList[0] || at.localName}`;
            };
          </script>
        </body></html>
        """;

    private static readonly PageTarget Menu = PageTarget.Named("Menu", "button");

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.seen", "the drawer started");
        await test(tab);
    }, width: 390, height: 844);

    private static Task BecomesAsync(BrowserTab tab, string seen) => tab.WaitUntilAsync($"seen() === '{seen}'", $"\"{seen}\"");

    private static async Task OpenAsync(BrowserTab tab)
    {
        await tab.ClickAsync(Menu);
        await BecomesAsync(tab, "open side-close");
    }

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    [Fact]
    public Task The_focus_stays_in_the_open_drawer_and_the_page_behind_cannot_take_it() => RunAsync(async tab =>
    {
        await OpenAsync(tab);

        await tab.PressAsync("Shift+Tab");
        await BecomesAsync(tab, "open side-add");
        await tab.PressAsync("Tab");
        await BecomesAsync(tab, "open side-close");
        await tab.EvaluateAsync("behind.focus()");

        await BecomesAsync(tab, "open side-close");
    });

    [Theory]
    [InlineData("Escape")]
    [InlineData("outside")]
    [InlineData("close")]
    public Task Dismissing_the_drawer_returns_the_focus_to_the_menu_button(string by) => RunAsync(async tab =>
    {
        // At the widest the drawer is narrow enough to leave the backdrop's middle to be pressed.
        await tab.EmulateAsync(640, 844, dark: false, reducedMotion: false);
        await OpenAsync(tab);

        if (by == "Escape")
        {
            await tab.PressAsync("Escape");
        }
        else
        {
            await tab.ClickAsync(by == "close" ? PageTarget.Named("Close menu", "button") : PageTarget.Selected(".side-backdrop"));
        }

        await BecomesAsync(tab, "shut menu");
        Assert.Equal("false", await ValueAsync(tab, "String(document.querySelector('main').inert)"));
    });

    [Fact]
    public Task Following_a_link_closes_the_drawer() => RunAsync(async tab =>
    {
        await OpenAsync(tab);

        await tab.ClickAsync(PageTarget.Selected(".side-link"));

        await tab.WaitUntilAsync("!side.hasAttribute('data-open') && !document.querySelector('main').inert", "the drawer shut");
    });

    [Fact]
    public Task Widening_the_window_with_the_drawer_open_leaves_a_desktop_page() => RunAsync(async tab =>
    {
        await OpenAsync(tab);

        await tab.EmulateAsync(641, 844, dark: false, reducedMotion: false);

        await tab.WaitUntilAsync("!side.hasAttribute('data-open') && !document.querySelector('main').inert", "the drawer shut");
        Assert.Equal("none", await ValueAsync(tab, "getComputedStyle(document.querySelector('.side-backdrop')).display"));
        Assert.Equal("none", await ValueAsync(tab, "getComputedStyle(document.querySelector('.menu')).display"));
        Assert.Equal("none", await ValueAsync(tab, "getComputedStyle(document.querySelector('.side-close')).display"));
    });

    [Fact]
    public Task A_sidebar_folded_on_the_desktop_opens_as_a_labelled_drawer() => RunAsync(async tab =>
    {
        await OpenAsync(tab);

        Assert.Equal("true", await ValueAsync(tab, "String(document.querySelector('.side-link .name').checkVisibility())"));
        Assert.Equal("true", await ValueAsync(tab, "String(side.classList.contains('collapsed'))"));
    });
}
