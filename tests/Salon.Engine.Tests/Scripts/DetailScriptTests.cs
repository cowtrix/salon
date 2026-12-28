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
          <script src="/lost.js"></script>
          <script type="module">
            import * as detail from '/detail.js';
            const world = document.querySelector('.world');
            window.show = (at, open = true) => {
              world.classList.toggle('detail', !!at && open);
              if (at) world.dataset.at = at; else delete world.dataset.at;
            };
            addEventListener('popstate', () => { const at = history.state?.at; setTimeout(() => show(at)); });
            window.closeOver = detail.closeOver;
            window.open_ = at => { history.pushState({ at }, ''); show(at); };
            // A chat as bar.js opens and closes it.
            window.talk = () => {
              let bar = document.querySelector('.bar-wrap');
              if (!bar) {
                document.body.insertAdjacentHTML('beforeend', '<div class="bar-wrap"><button type="button" data-bar-open></button><button type="button" data-bar-close>x</button></div>');
                bar = document.querySelector('.bar-wrap');
                bar.querySelector('[data-bar-open]').onclick = () => bar.setAttribute('data-open', '');
                bar.querySelector('[data-bar-close]').onclick = () => bar.removeAttribute('data-open');
              }
              bar.setAttribute('data-open', '');
            };
            window.shut = () => document.querySelector('[data-bar-close]').click();
            window.talking = () => !!document.querySelector('.bar-wrap[data-open]');
            // The Archive dialog as the server draws and takes it away: its backdrop closes it.
            window.shelve = () => {
              document.body.insertAdjacentHTML('beforeend', '<div class="modal-backdrop archive-backdrop"></div>');
              document.querySelector('.archive-backdrop').onclick = event => event.target.remove();
            };
            window.unshelve = () => document.querySelector('.archive-backdrop').click();
            window.shelved = () => !!document.querySelector('.archive-backdrop');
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

    private static Task BecomesSelectedAsync(BrowserTab tab, string at) => tab.WaitUntilAsync($"seen().startsWith('{at} ')", $"\"{at}\" selected");

    private static Task ChatEntryAsync(BrowserTab tab) => tab.WaitUntilAsync("history.state?.salonChat", "the chat has its entry");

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
                history.replaceState({ at: 'one' }, '');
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

    [Fact]
    public Task A_step_through_history_closes_a_dialog_over_the_selection_and_says_so() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one')");
        await BecomesAsync(tab, "one back");
        await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<div class=\"modal-backdrop\" onclick=\"this.remove()\"></div>')");

        // A navigation that no step through history asked for closes nothing.
        Assert.Equal("false", (await tab.EvaluateAsync("String(closeOver())"))!.ToString());

        await tab.EvaluateAsync("dispatchEvent(new PopStateEvent('popstate'))");

        Assert.Equal("true", (await tab.EvaluateAsync("String(closeOver())"))!.ToString());
        await tab.WaitUntilAsync("!document.querySelector('.modal-backdrop')", "what lay over the page closed");
    });

    // With nothing selected the entry beneath is the one the page was opened at, straight at its address.
    [Theory]
    [InlineData("one")]
    [InlineData(null)]
    public Task A_step_back_closes_the_chat_and_keeps_the_screen_beneath(string? selected) => RunAsync(async tab =>
    {
        if (selected is not null)
        {
            await tab.EvaluateAsync($"open_('{selected}')");
        }

        await tab.EvaluateAsync("window.stays = true; talk()");
        await ChatEntryAsync(tab);

        await tab.EvaluateAsync("history.back()");

        await tab.WaitUntilAsync($"!talking() && window.stays && seen().startsWith('{selected ?? "-"} ')", "the chat closed over the same screen");
    });

    // At once is before the script has taken the closed chat's entry away.
    [Theory]
    [InlineData("shut()", "!history.state.salonChat")]
    [InlineData("shut(); history.back()", "true")]
    public Task A_chat_closed_by_its_control_leaves_no_step_back_that_does_nothing(string close, string then) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one'); talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync(close);
        await tab.WaitUntilAsync(then, "the chat's entry was taken away, where that is waited for");

        if (then != "true")
        {
            await tab.EvaluateAsync("history.back()");
        }

        await BecomesSelectedAsync(tab, "-");
    });

    // The press that closes a chat may select too, as on a mark or "Details": nothing may step back over what it selects.
    // The last is a selection the server answers with while the script's own step back is under way.
    [Theory]
    [InlineData("shut(); open_('two')")]
    [InlineData("open_('two'); shut()")]
    [InlineData("const back = history.back.bind(history); history.back = () => { history.back = back; back(); open_('two'); }; shut()")]
    public Task What_is_selected_as_a_chat_closes_stays_selected_and_is_one_step_from_the_screen_before(string press) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one'); talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync(press);
        await tab.EvaluateAsync("new Promise(done => setTimeout(done, 500))");
        await BecomesSelectedAsync(tab, "two");
        await tab.WaitUntilAsync("!history.state.salonChat", "no chat's entry is left");
        await tab.EvaluateAsync("talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync("shut()");
        await tab.WaitUntilAsync("!history.state.salonChat", "the next chat's entry was taken away");

        await tab.EvaluateAsync("history.back()");

        await BecomesSelectedAsync(tab, "one");
    });

    // The entry a page was opened at has no state, and the router's replacement of it counts it as the first.
    [Theory]
    [InlineData("shut()")]
    [InlineData("history.back()")]
    public Task What_is_selected_over_a_chat_stays_as_it_closes_on_a_page_opened_at_its_address(string close) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("show('one'); talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync("history.replaceState({ at: 'two', _index: 0 }, ''); show('two')");

        await tab.EvaluateAsync(close);

        await tab.WaitUntilAsync("!talking() && !history.state?.salonChat", "the chat closed and its entry is left");
        await tab.EvaluateAsync("new Promise(done => setTimeout(done, 500))");
        await BecomesSelectedAsync(tab, "two");
    });

    [Theory]
    [InlineData("one")]
    [InlineData(null)]
    public Task A_step_back_closes_the_Archive_dialog_and_keeps_the_screen_beneath(string? selected) => RunAsync(async tab =>
    {
        if (selected is not null)
        {
            await tab.EvaluateAsync($"open_('{selected}')");
        }

        await tab.EvaluateAsync("window.stays = true; shelve()");
        await tab.WaitUntilAsync("history.state?.salonArchive", "the dialog has its entry");

        await tab.EvaluateAsync("history.back()");

        await tab.WaitUntilAsync($"!shelved() && window.stays && seen().startsWith('{selected ?? "-"} ')", "the dialog closed over the same screen");
    });

    [Fact]
    public Task A_step_forward_opens_neither_the_dialog_a_step_back_closed_nor_the_chat() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one'); talk(); shut(); shelve()");
        await tab.WaitUntilAsync("history.state?.salonArchive", "the dialog has its entry");
        await tab.EvaluateAsync("history.back()");
        await tab.WaitUntilAsync("!shelved() && !history.state.salonArchive", "the dialog closed");

        await tab.EvaluateAsync("history.forward()");

        // Forward lands on the left entry, which is then taken away.
        await tab.EvaluateAsync("new Promise(done => setTimeout(done, 700))");
        await tab.WaitUntilAsync("!talking() && !shelved() && !history.state.salonArchive && seen().startsWith('one ')", "the screen and nothing over it");
    });

    [Fact]
    public Task A_step_forward_opens_again_the_chat_a_step_back_closed() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one'); talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync("history.back()");
        await tab.WaitUntilAsync("!talking() && !history.state.salonChat", "the chat closed");

        await tab.EvaluateAsync("history.forward()");

        await tab.WaitUntilAsync("talking() && history.state.salonChat && seen().startsWith('one ')", "the chat is open again");
    });

    [Fact]
    public Task A_page_loaded_again_with_a_chat_open_has_no_step_back_that_does_nothing() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("open_('one'); talk()");
        await ChatEntryAsync(tab);
        await tab.EvaluateAsync("window.stays = true; setTimeout(() => location.reload())");
        await tab.WaitUntilAsync("!window.stays && window.seen && history.state && !history.state.salonChat", "the page is loaded and off the chat's entry");

        await tab.EvaluateAsync("history.back()");

        await tab.WaitUntilAsync("history.state?.at === undefined", "one step left the selection");
    });

    [Fact]
    public Task A_press_on_the_strips_back_with_a_chat_open_only_closes_the_chat() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            open_('one'); show('one', false);
            document.querySelector('.world-skin').insertAdjacentHTML('beforeend', '<section class="strip"><button type="button" class="strip-back" onclick="window.left = true">Back</button></section>');
            talk()
            """);
        await ChatEntryAsync(tab);

        await tab.EvaluateAsync("document.querySelector('.strip-back').click()");

        await tab.WaitUntilAsync("!talking() && !window.left", "the chat closed and the press went no further");
    });

    [Fact]
    public Task A_strip_that_goes_while_it_holds_the_focus_leaves_the_focus_on_the_skin() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            show('one', false);
            document.querySelector('.world-skin').insertAdjacentHTML('beforeend', '<section class="strip"><button type="button" class="strip-back">Back</button></section>');
            document.querySelector('.strip-back').focus();
            """);

        await tab.EvaluateAsync("document.querySelector('.strip').remove(); show(null)");

        await BecomesAsync(tab, "- outline");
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
