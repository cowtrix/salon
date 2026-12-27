namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// What <c>feedback.js</c> does with the key and the button, beside <c>bar.js</c> and <c>tooltip.js</c>, on a page
/// marked up as salon's is, under its stylesheet.
/// </summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class FeedbackScriptTests(ScriptFixture scripts)
{
    // "server" stands for the component: it draws a dialog from what it is given, as the component does, tells the
    // script which place it lists, counts how often it was asked and keeps the place it was given, or asked the script
    // for. It hears nothing that is typed, as a server does whose connection is lost.
    private const string Page = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <header class="top">
            <div class="name">salon</div>
            <div class="bar-wrap">
              <button type="button" class="bar-fake" data-bar-open aria-controls="bar-panel"><span class="bar-fake-box blank">Message…</span></button>
              <div class="bar-panel" id="bar-panel" role="region" tabindex="-1" aria-label="Conversation and commands">
                <form class="bar"><textarea class="bar-input" rows="1" aria-label="A message"></textarea></form>
              </div>
            </div>
            <section class="machine" aria-label="Machine">
              <div class="machine-panel" hidden>Machine use</div>
            </section>
            <button type="button" class="feedback icon-button" aria-label="Feedback" data-tip="Feedback (Alt+Shift+F)"><svg class="icon"></svg></button>
          </header>
          <main style="margin-top: 300px">
            <textarea id="notes" aria-label="Notes"></textarea>
            <p id="quote">Said on the page</p>
            <button type="button" id="retry" class="primary" data-tip="Run the step again">Retry</button>
          </main>
          <div id="salon-tooltip" class="tooltip" role="tooltip" hidden></div>
          <script type="module">
            import * as bar from '/bar.js';
            import * as feedback from '/feedback.js';
            import * as tips from '/tooltip.js';
            const button = document.querySelector('.feedback');
            window.asked = 0;
            window.keys = [];
            let parts = [];
            // As the component does: after the click, it asks the script for the place.
            button.addEventListener('click', () => { window.got = feedback.taken(button); });
            const server = {
              invokeMethodAsync: (name, place, first, last) => {
                // Words told as they are typed: the parts are joined as the component joins them.
                if (name === 'Typed') {
                  parts = first ? [place] : [...parts, place];
                  if (last) { window.told = parts; }
                  return Promise.resolve();
                }
                asked++;
                window.got = place;
                const draft = window.draft = JSON.parse(new TextDecoder().decode(feedback.draft()));
                const dialog = document.createElement('div');
                dialog.className = 'modal-backdrop feedback-backdrop';
                dialog.innerHTML = `<form class="modal feedback-form" role="dialog" aria-modal="true">
                  <input type="radio" name="feedback-kind" value="Friction"><input type="radio" name="feedback-kind" value="DesignIdea">
                  <textarea id="words"></textarea><button>Send</button>
                  <button type="button" data-change="selection">Remove selected text</button>
                  <button type="button" data-change="here">Use this place</button></form>`;
                dialog.querySelector(`[value="${draft?.kind ?? 'Friction'}"]`).checked = true;
                dialog.querySelector('#words').value = draft?.words ?? '';
                // A send that is never answered.
                dialog.addEventListener('submit', e => e.preventDefault());
                dialog.addEventListener('keydown', e => { if (e.key === 'Escape') shut(); });
                Object.assign(dialog.querySelector('form').dataset, { place: JSON.stringify(draft?.place ?? place), read: JSON.stringify(place) });
                button.after(dialog);
                dialog.querySelector('#words').focus();
                return Promise.resolve();
              },
            };
            window.shut = () => {
              document.querySelector('.feedback-backdrop').remove();
              feedback.back(button);
            };
            addEventListener('keydown', e => { if (e.code === 'KeyF') keys.push(e.defaultPrevented ? 'taken' : 'left'); });
            bar.start(document.querySelector('.bar-wrap'));
            tips.start(document.getElementById('salon-tooltip'));
            feedback.start(button, server);
            Object.assign(window, { feedback, button });
          </script>
        </body></html>
        """;

    private const string Key = "Alt+Shift+F";

    [Fact]
    public Task The_key_asks_for_the_dialog_while_the_person_writes_and_closing_it_puts_them_back() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('#notes').focus()");

        await tab.PressAsync(Key);
        await tab.WaitUntilAsync("asked === 1 && document.activeElement.id === 'words'", "the dialog");
        await tab.EvaluateAsync("shut()");

        await tab.WaitUntilAsync("document.activeElement.id === 'notes'", "the focus back in the box");
        Assert.Equal("taken", (await tab.EvaluateAsync("keys.join()"))!.ToString());
    });

    [Fact]
    public Task Closing_it_opens_the_bar_again_where_the_key_was_pressed_in_the_bar() => RunAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(".bar-fake"));
        await tab.WaitUntilAsync("document.activeElement.classList.contains('bar-input')", "the bar's box");

        await tab.PressAsync(Key);
        await tab.WaitUntilAsync("document.activeElement.id === 'words'", "the dialog");
        await tab.EvaluateAsync("shut()");

        await tab.WaitUntilAsync("document.activeElement.classList.contains('bar-input')", "the focus back in the bar");
    });

    [Fact]
    public Task The_key_does_nothing_while_a_dialog_is_open() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('main').insertAdjacentHTML('beforeend', '<div role=\"dialog\" aria-modal=\"true\">Other</div>')");

        await tab.PressAsync(Key);

        Assert.Equal("0 left", (await tab.EvaluateAsync("`${asked} ${keys.join()}`"))!.ToString());
    });

    [Theory]
    [InlineData("Control+Alt+Shift+F")]
    [InlineData("Alt+F")]
    [InlineData("Shift+F")]
    public Task Another_chord_with_the_same_key_is_left_alone(string chord) => RunAsync(async tab =>
    {
        await tab.PressAsync(chord);

        Assert.Equal("0 left", (await tab.EvaluateAsync("`${asked} ${keys.join()}`"))!.ToString());
    });

    [Fact]
    public Task At_phone_width_the_dialog_is_the_one_thing_over_the_page() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.feedback", "the script started");
        await tab.EvaluateAsync("document.querySelector('.machine-panel').hidden = false");

        await tab.PressAsync(Key);
        await tab.WaitUntilAsync("asked === 1", "the dialog");

        Assert.Equal("False", (await tab.EvaluateAsync("document.querySelector('.machine-panel').checkVisibility()"))!.ToString(), ignoreCase: true);
    }, width: 390, height: 800);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task The_place_holds_the_focus_and_the_bar_s_panel_as_they_were_before_the_press(bool byKey) => RunAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(".bar-fake"));
        await tab.WaitUntilAsync("document.activeElement.classList.contains('bar-input')", "the bar's box");

        await AskAsync(tab, byKey);

        Assert.Equal("textarea bar-input A message|true", await ValueAsync(tab, "`${got.focus.tag} ${got.focus.classes} ${got.focus.label}|${got.barPanel}`"));
    });

    [Fact]
    public Task The_key_takes_the_element_under_the_pointer_and_the_tip_that_was_shown() => RunAsync(async tab =>
    {
        await tab.HoverAsync(PageTarget.Selected("#retry"));
        await tab.WaitUntilAsync("!document.getElementById('salon-tooltip').hidden", "the tip");

        await AskAsync(tab, byKey: true);

        Assert.Equal("button retry primary Retry|Run the step again|", await ValueAsync(tab,
            "`${got.pointer.tag} ${got.pointer.id} ${got.pointer.classes} ${got.pointer.label}|${got.tip}|${got.byButton ?? ''}`"));
    });

    [Fact]
    public Task The_button_takes_no_element_under_the_pointer_and_no_tip_and_says_so() => RunAsync(async tab =>
    {
        await tab.HoverAsync(PageTarget.Selected(".feedback"));
        await tab.WaitUntilAsync("!document.getElementById('salon-tooltip').hidden", "the button's tip");

        await AskAsync(tab, byKey: false);

        Assert.Equal("none none true", await ValueAsync(tab, "`${got.pointer ?? 'none'} ${got.tip ?? 'none'} ${got.byButton}`"));
    });

    [Fact]
    public Task The_place_holds_the_selection_the_node_the_scrolls_the_plane_and_the_window() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.feedback", "the script started");
        await tab.EvaluateAsync("""
            {
              document.body.insertAdjacentHTML('beforeend', `<div class="world" data-at="demo/@desk"></div>
                <div class="column-detail" style="height: 40px; overflow: auto"><div style="height: 400px"></div></div><div class="plane"></div>`);
              document.querySelector('.column-detail').scrollTop = 120;
              sessionStorage.setItem('salon.plane.view', JSON.stringify({ x: 12, y: -30, zoom: 0.5, scene: 'demo/@plan/DEM-PL-2' }));
              document.querySelector('.machine-panel').hidden = false;
              getSelection().selectAllChildren(document.getElementById('quote'));
            }
            """);

        await AskAsync(tab, byKey: true);

        Assert.Equal("/page-|demo/@desk|Said on the page|120|12 -30 0.5 demo/@plan/DEM-PL-2|700 500 dark|true", await ValueAsync(tab,
            "`${got.address.replace(/\\d+$/, '')}|${got.node}|${got.selection}|${got.columnScroll}|${got.plane.x} ${got.plane.y} ${got.plane.scale} ${got.plane.scene}|${got.window.width} ${got.window.height} ${got.scheme}|${got.machinePanel}`"));
    }, width: 700, height: 500, dark: true);

    [Fact]
    public Task A_view_of_a_plane_that_has_been_left_is_not_recorded() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("sessionStorage.setItem('salon.plane.view', JSON.stringify({ x: 1, y: 2, zoom: 1, scene: '' }))");

        await AskAsync(tab, byKey: true);

        Assert.Equal("none", await ValueAsync(tab, "got.plane ?? 'none'"));
    });

    [Fact]
    public Task What_a_box_holds_is_recorded_only_where_the_person_had_selected_it() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            {
              document.querySelector('.bar-fake-box').textContent = 'unsent words';
              const notes = document.getElementById('notes');
              notes.value = 'private and picked';
              notes.focus();
            }
            """);
        await tab.HoverAsync(PageTarget.Selected(".bar-fake"));

        await AskAsync(tab, byKey: true);

        Assert.Equal("false", await ValueAsync(tab, "/private|unsent/.test(JSON.stringify(got))"));

        await tab.EvaluateAsync("shut(); notes.focus(); notes.setSelectionRange(12, 18)");
        await AskAsync(tab, byKey: true);

        Assert.Equal("picked", await ValueAsync(tab, "got.selection"));
    });

    [Fact]
    public Task A_long_text_is_cut_before_it_is_sent() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            {
              const quote = document.getElementById('quote');
              quote.textContent = 'x'.repeat(100000);
              getSelection().selectAllChildren(quote);
              document.getElementById('notes').setAttribute('aria-label', 'y'.repeat(100000));
              document.getElementById('notes').focus({ preventScroll: true });
              getSelection().selectAllChildren(quote);
            }
            """);

        await AskAsync(tab, byKey: true);

        Assert.Equal("2000 200", await ValueAsync(tab, "`${got.selection.length} ${got.focus.label.length}`"));
    });

    [Fact]
    public Task A_press_that_ends_without_a_click_leaves_no_place_for_a_later_one_by_keyboard() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<div class=\"world\" data-at=\"first\"></div>')");
        await tab.DragAsync(PageTarget.Selected(".feedback"), -200, 200);
        await tab.EvaluateAsync("document.querySelector('.world').dataset.at = 'second'; button.focus()");

        await tab.PressAsync("Enter");
        await tab.WaitUntilAsync("window.got", "the place");

        Assert.Equal("second true", await ValueAsync(tab, "`${got.node} ${got.byButton}`"));
    });

    // The component's words are only what it is told, and one message of its connection has a size limit.
    [Fact]
    public Task Long_words_are_told_whole_in_parts_that_part_no_character() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);

        await tab.EvaluateAsync("""
            {
              const words = document.getElementById('words');
              words.value = 'a' + '😀'.repeat(3999);
              words.dispatchEvent(new Event('input', { bubbles: true }));
            }
            """);

        Assert.Equal("true true true", await ValueAsync(tab,
            "`${told.join('') === document.getElementById('words').value} ${told.length > 1} ${told.every(part => part.length <= 4000 && part.isWellFormed())}`"));
    });

    [Fact]
    public Task What_is_written_is_there_after_Escape_and_a_reload_with_the_place_it_began_with() => RunAsync(async tab =>
    {
        await At(tab, "first");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Slow here");
        await tab.ClickAsync(PageTarget.Selected("[value=DesignIdea]"));
        await tab.PressAsync("Escape");

        await At(tab, "second");
        await AskAsync(tab, byKey: true);

        Assert.Equal("Slow here|DesignIdea|first|second", await ValueAsync(tab, Drafted));

        await tab.TypeAsync(", still", PageTarget.Selected("#words"));
        await ReloadAsync(tab);
        await At(tab, "third");
        await AskAsync(tab, byKey: true);

        Assert.Equal("Slow here, still|DesignIdea|first|third", await ValueAsync(tab, Drafted));
    });

    [Fact]
    public Task A_place_changed_after_the_last_keystroke_is_the_one_the_draft_keeps() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("getSelection().selectAllChildren(document.getElementById('quote'))");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Slow here");

        await tab.ClickAsync(PageTarget.Selected("[data-change=selection]"));
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("none", await ValueAsync(tab, "draft.place.selection ?? 'none'"));
    });

    // The server here hears no press, as one does whose connection is lost.
    [Fact]
    public Task What_is_removed_or_taken_by_a_press_the_server_never_hears_stays_so_in_the_draft() => RunAsync(async tab =>
    {
        await At(tab, "first");
        await tab.EvaluateAsync("getSelection().selectAllChildren(document.getElementById('quote'))");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Slow here");

        await tab.ClickAsync(PageTarget.Selected("[data-change=selection]"));
        await tab.TypeAsync(", still", PageTarget.Selected("#words"));
        await ReloadAsync(tab);
        await At(tab, "second");
        await AskAsync(tab, byKey: true);

        Assert.Equal("first|none", await ValueAsync(tab, "`${draft.place.node}|${draft.place.selection ?? 'none'}`"));

        await tab.ClickAsync(PageTarget.Selected("[data-change=here]"));
        await tab.TypeAsync(", and", PageTarget.Selected("#words"));
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("second", await ValueAsync(tab, "draft.place.node"));
    });

    [Fact]
    public Task A_dialog_closed_with_nothing_written_leaves_no_draft() => RunAsync(async tab =>
    {
        await At(tab, "first");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("x");
        await tab.PressAsync("Backspace");
        await tab.PressAsync("Escape");

        await At(tab, "second");
        await AskAsync(tab, byKey: true);

        Assert.Equal("none", await ValueAsync(tab, "draft ?? 'none'"));
    });

    [Fact]
    public Task The_draft_stays_through_a_send_until_it_is_stored_or_discarded() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Not yet stored");
        await tab.ClickAsync(PageTarget.Selected(".feedback-form button:not([data-change])"));
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("Not yet stored", await ValueAsync(tab, "draft?.words ?? 'none'"));

        // As the component draws a piece stored or a draft discarded.
        await tab.EvaluateAsync("shut(); button.dataset.dropped = 1");
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("none", await ValueAsync(tab, "draft ?? 'none'"));
    });

    [Fact]
    public Task Storage_that_refuses_keeps_the_draft_while_the_page_lasts() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("Storage.prototype.getItem = Storage.prototype.setItem = Storage.prototype.removeItem = () => { throw new DOMException('refused'); }");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Kept in the page");
        await tab.PressAsync("Escape");

        await AskAsync(tab, byKey: true);

        Assert.Equal("Kept in the page", await ValueAsync(tab, "draft.words"));
    });

    [Fact]
    public Task What_storage_holds_that_cannot_be_read_is_no_draft() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("localStorage.setItem('salon feedback draft', '{not json')");

        await AskAsync(tab, byKey: true);

        Assert.Equal("1 none", await ValueAsync(tab, "`${asked} ${draft ?? 'none'}`"));
    });

    // The server can ask for the focus to go back before what it drew without the dialog has reached the page.
    [Fact]
    public Task The_focus_goes_back_although_asked_while_the_dialog_is_still_on_the_page() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('#notes').focus()");
        await AskAsync(tab, byKey: true);

        await tab.EvaluateAsync("feedback.back(button); setTimeout(() => document.querySelector('.feedback-backdrop').remove(), 100)");

        await tab.WaitUntilAsync("document.activeElement.id === 'notes'", "the focus back in the box");
    });

    private const string Drafted = "`${draft.words}|${draft.kind}|${draft.place.node}|${got.node}`";

    // Where the person is, as the place reads it.
    private static Task At(BrowserTab tab, string node) => tab.EvaluateAsync($$"""
        {
          document.querySelector('.world')?.remove();
          document.body.insertAdjacentHTML('beforeend', '<div class="world" data-at="{{node}}"></div>');
        }
        """);

    private static async Task ReloadAsync(BrowserTab tab)
    {
        await tab.EvaluateAsync("window.old = true; location.reload()");
        await tab.WaitUntilAsync("!window.old && window.feedback", "the page again");
    }

    private static async Task AskAsync(BrowserTab tab, bool byKey)
    {
        await tab.EvaluateAsync("window.got = null");
        if (byKey)
        {
            await tab.PressAsync(Key);
        }
        else
        {
            await tab.ClickAsync(PageTarget.Selected(".feedback"));
        }

        await tab.WaitUntilAsync("window.got", "the place");
    }

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.feedback", "the script started");
        // The tabs share the browser's storage, so a draft that an earlier test left is dropped.
        await tab.EvaluateAsync("localStorage.removeItem('salon feedback draft')");
        await test(tab);
    });
}
