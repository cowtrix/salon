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
                  <button type="button" data-change="here">Use this place</button>
                  <button type="button" data-mark>Mark area</button><input type="hidden" data-keep data-area>
                  <div data-picture hidden><img><button type="button" data-unattach>Remove picture</button></div>
                  <div data-picture-said hidden></div><button type="button" data-attach>Add picture</button><input type="file" data-file hidden>
                  <input type="hidden" data-pictured></form>`;
                // The area as the component puts it together from the parts it is handed.
                let handed = '';
                dialog.querySelector('[data-area]').addEventListener('change', e => {
                  const way = e.target.value[0];
                  if (way === '!') { window.area = JSON.parse(handed); }
                  else { handed = (way === '=' ? '' : handed) + e.target.value.slice(1); }
                });
                dialog.querySelector(`[value="${draft?.kind ?? 'Friction'}"]`).checked = true;
                dialog.querySelector('#words').value = draft?.words ?? '';
                // A send that is never answered.
                dialog.addEventListener('submit', e => e.preventDefault());
                dialog.addEventListener('keydown', e => { if (e.key === 'Escape') shut(); });
                dialog.addEventListener('click', e => { if (e.target === dialog) shut(); });
                Object.assign(dialog.querySelector('form').dataset, { place: JSON.stringify(draft?.place ?? place), read: JSON.stringify(place) });
                button.after(dialog);
                dialog.querySelector('#words').focus();
                feedback.show();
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
            Object.assign(window, { feedback, button, server });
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
    public Task The_button_is_not_the_focus_of_a_second_opening_by_it() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('#notes').focus()");
        await AskAsync(tab, byKey: false);
        // As the component does after the click.
        await tab.EvaluateAsync("server.invokeMethodAsync('Open', got)");
        await tab.EvaluateAsync("shut()");
        await tab.WaitUntilAsync("document.activeElement === button", "the focus on the button");

        await AskAsync(tab, byKey: false);

        Assert.Equal("none", await ValueAsync(tab, "got.focus?.label ?? 'none'"));
    });

    [Theory]
    [InlineData("Enter", false, "Notes")]
    [InlineData("Enter", true, "none")]
    [InlineData(Key, false, "Notes")]
    public Task With_the_focus_on_the_button_the_place_holds_what_had_it_before(string press, bool removed, string expected) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelector('#notes').focus()");
        await tab.PressAsync("Shift+Tab");
        await tab.WaitUntilAsync("document.activeElement === button", "the focus on the button");
        if (removed)
        {
            await tab.EvaluateAsync("document.querySelector('#notes').remove()");
        }

        await tab.EvaluateAsync("window.got = null");
        await tab.PressAsync(press);
        await tab.WaitUntilAsync("window.got", "the place");

        Assert.Equal(expected, await ValueAsync(tab, "got.focus?.label ?? 'none'"));
    });

    [Fact]
    public Task What_is_in_the_dialog_is_not_what_had_the_focus_before_the_button() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync("button.focus(); window.got = null");

        await tab.PressAsync("Enter");
        await tab.WaitUntilAsync("window.got", "the place");

        Assert.Equal("none", await ValueAsync(tab, "got.focus?.tag ?? 'none'"));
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
        await tab.ClickAsync(PageTarget.Selected(".feedback-form button:not([data-change], [data-mark], [data-attach], [data-unattach])"));
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("Not yet stored", await ValueAsync(tab, "draft?.words ?? 'none'"));

        // As the component draws a piece stored or a draft discarded.
        await tab.EvaluateAsync("shut(); button.dataset.dropped = 1");
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("none", await ValueAsync(tab, "draft ?? 'none'"));
    });

    // A picture of so many bytes, pasted as the clipboard hands it over, with plain text beside it where given.
    private const string Paste = """
        window.paste = (head, size, text) => {
          const bytes = new Uint8Array(size);
          bytes.set(head);
          const data = new DataTransfer();
          data.items.add(new File([bytes], 'picture.png', { type: 'image/png' }));
          if (text) { data.items.add(text, 'text/plain'); }
          document.querySelector('.feedback-form textarea').dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
        };
        """;

    private const string Shown = "!!document.querySelector('.feedback-form [data-picture] img')?.getAttribute('src')";

    // What a send takes: the picture's size and first bytes.
    private const string Attached = "feedback.pictured().then(h => h ? feedback.attached() : []).then(b => `${b.length} ${b.slice(0, 4).join()}`)";

    // How many pictures the browser's storage holds.
    private static string Holds(int count) => $$"""
        new Promise(done => {
          const opening = indexedDB.open('salon feedback');
          opening.onsuccess = () => {
            const db = opening.result;
            if (!db.objectStoreNames.length) { db.close(); done(false); return; }
            const got = db.transaction('picture').objectStore('picture').count();
            got.onsuccess = () => { db.close(); done(got.result === {{count}}); };
          };
        })
        """;

    [Fact]
    public Task A_pasted_picture_is_there_after_Escape_and_a_reload_until_the_draft_is_dropped() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync(Paste);
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 2000)");
        await tab.WaitUntilAsync(Shown, "the picture");
        await tab.PressAsync("Escape");
        await tab.WaitUntilAsync(Holds(1), "the bytes kept");
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);
        await tab.WaitUntilAsync(Shown, "the picture again");

        Assert.Equal("2000 137,80,78,71", await ValueAsync(tab, Attached));

        await tab.EvaluateAsync("shut(); button.dataset.dropped = 1");
        await tab.WaitUntilAsync(Holds(0), "the bytes gone");
        await AskAsync(tab, byKey: true);

        Assert.Equal("0 ", await ValueAsync(tab, Attached));
    });

    [Fact]
    public Task A_refused_file_and_a_paste_of_text_leave_the_picture_that_was_there() => RunAsync(async tab =>
    {
        const string Said = "document.querySelector('.feedback-form [data-picture-said]').textContent";
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync(Paste);
        await tab.EvaluateAsync("paste([255, 216, 255], 100)");
        await tab.WaitUntilAsync(Shown, "the picture");

        await tab.EvaluateAsync("paste([71, 73, 70, 56], 300)");
        await tab.WaitUntilAsync($"{Said}.includes('PNG, JPEG or WebP')", "the type refused");
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 5 * 1024 * 1024 + 1)");
        await tab.WaitUntilAsync($"{Said}.includes('5 MB')", "the size refused");
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 400, 'words')");

        Assert.Equal("100 255,216,255,0", await ValueAsync(tab, Attached));

        // A second takes the first one's place, and the person can take it away.
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 500)");
        Assert.Equal("500 137,80,78,71", await ValueAsync(tab, Attached));
        await tab.WaitUntilAsync(Shown, "the second picture");
        await tab.ClickAsync(PageTarget.Selected("[data-unattach]"));

        Assert.Equal("0 ", await ValueAsync(tab, Attached));
    });

    // Holds the reading of the next file until it is let through, or fails as of a photo that could not be fetched.
    private const string Hold = """
        window.hold = () => {
          const real = Blob.prototype.arrayBuffer;
          window.settle = null;
          Blob.prototype.arrayBuffer = function () {
            if (!(this instanceof File)) { return real.call(this); }
            Blob.prototype.arrayBuffer = real;
            return new Promise((done, fail) => { window.settle = ok => ok ? done(real.call(this)) : fail(new Error('gone')); });
          };
        };
        window.answer = () => feedback.pictured().then(String, () => 'refused');
        """;

    [Fact]
    public Task A_send_that_waited_on_a_file_which_cannot_be_read_is_refused_once() => RunAsync(async tab =>
    {
        const string Png = "paste([137, 80, 78, 71, 13, 10, 26, 10], 500)";
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync(Paste);
        await tab.EvaluateAsync(Hold);
        await tab.EvaluateAsync($"hold(); {Png}");
        await tab.WaitUntilAsync("!!window.settle", "the file being read");

        Assert.Equal("refused false", await ValueAsync(tab,
            "(() => { const asked = answer(); settle(false); return asked.then(async first => `${first} ${await answer()}`); })()"));

        // The reading ends after Send was pressed and before the server asks.
        await tab.EvaluateAsync($"hold(); {Png}");
        await tab.WaitUntilAsync("!!window.settle", "the file being read");
        await tab.ClickAsync(PageTarget.Selected(".feedback-form button:not([data-change], [data-mark], [data-attach], [data-unattach])"));
        await tab.EvaluateAsync("settle(false)");
        await tab.WaitUntilAsync("!document.querySelector('[data-picture-said]').hidden", "the reason");

        Assert.Equal("refused", await ValueAsync(tab, "answer()"));
    });

    [Fact]
    public Task A_file_refused_while_another_is_read_leaves_that_one_to_be_sent() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync(Paste);
        await tab.EvaluateAsync(Hold);
        await tab.EvaluateAsync("hold(); paste([137, 80, 78, 71, 13, 10, 26, 10], 500)");
        await tab.WaitUntilAsync("!!window.settle", "the file being read");
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 5 * 1024 * 1024 + 1)");
        await tab.WaitUntilAsync("!document.querySelector('[data-picture-said]').hidden", "the size refused");

        // A send must still ask for the picture.
        Assert.Equal("1", await ValueAsync(tab, "document.querySelector('[data-pictured]').value"));

        await tab.EvaluateAsync("settle(true)");

        Assert.Equal("500 137,80,78,71", await ValueAsync(tab, Attached));
    });

    // What another tab does to the draft and its picture, in the storage they share: it sends or discards the draft,
    // removes the picture, or puts a JPEG of 300 bytes in its place.
    private const string Elsewhere = """
        window.elsewhere = change => new Promise(done => {
          const key = 'salon feedback draft';
          const draft = JSON.parse(localStorage.getItem(key));
          const opening = indexedDB.open('salon feedback');
          opening.onsuccess = () => {
            const db = opening.result;
            const transaction = db.transaction('picture', 'readwrite');
            const pictures = transaction.objectStore('picture');
            if (change === 'replaced') {
              const bytes = new Uint8Array(300);
              bytes.set([255, 216, 255]);
              pictures.put({ id: 'other', type: 'image/jpeg', bytes }, 'draft');
              localStorage.setItem(key, JSON.stringify({ kind: 'Friction', words: 'Of the other tab', place: draft.place, picture: 'other' }));
            } else {
              pictures.delete('draft');
              if (change === 'dropped') { localStorage.removeItem(key); }
              else { localStorage.setItem(key, JSON.stringify({ ...draft, picture: undefined })); }
            }
            transaction.oncomplete = () => { db.close(); done(true); };
          };
        });
        """;

    [Theory]
    [InlineData("dropped", 0, "0 ")]
    [InlineData("unpictured", 0, "0 ")]
    [InlineData("replaced", 300, "300 255,216,255,0")]
    public Task A_send_of_a_picture_that_another_tab_took_away_is_refused_once_and_keeps_the_words(string change, int shown, string next) => RunAsync(async tab =>
    {
        await At(tab, "first");
        await AskAsync(tab, byKey: true);
        await tab.TypeAsync("Look at this");
        await tab.ClickAsync(PageTarget.Selected("[value=DesignIdea]"));
        await PictureAsync(tab);
        await tab.EvaluateAsync(Hold);
        await tab.EvaluateAsync($"elsewhere('{change}')");

        Assert.Equal("refused", await ValueAsync(tab, "answer()"));
        Assert.Equal("false|Look at this|DesignIdea|Look at this|DesignIdea|first", await ValueAsync(tab,
            "(d => `${document.querySelector('[data-picture-said]').hidden}|${document.querySelector('#words').value}|${document.querySelector('[type=radio]:checked').value}|${d.words}|${d.kind}|${d.place.node}`)(JSON.parse(localStorage.getItem('salon feedback draft')))"));

        // The dialog now shows what the draft holds, and the next send takes that.
        await tab.WaitUntilAsync($"document.querySelector('.feedback-form [data-picture]').hidden || {Shown}", "the draft's picture drawn");
        Assert.Equal($"{shown}", await ValueAsync(tab,
            "(img => img.closest('[data-picture]').hidden ? 0 : fetch(img.src).then(r => r.blob()).then(b => b.size))(document.querySelector('.feedback-form [data-picture] img'))"));
        Assert.Equal(next, await ValueAsync(tab, Attached));
    });

    // The server asks the script for a picture only where the hidden box says there may be one.
    [Fact]
    public Task A_send_still_asks_for_the_picture_shown_after_a_file_is_refused_following_another_tab() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await PictureAsync(tab);
        await tab.EvaluateAsync(Hold);
        await tab.EvaluateAsync("elsewhere('dropped')");

        await tab.EvaluateAsync("paste([71, 73, 70, 56], 300)");
        await tab.WaitUntilAsync("!document.querySelector('[data-picture-said]').hidden", "the type refused");

        Assert.Equal("1", await ValueAsync(tab, "document.querySelector('[data-pictured]').value"));
        Assert.Equal("refused", await ValueAsync(tab, "answer()"));
    });

    // The server asks whether there is a picture and then for its bytes, and another tab can act between the two.
    [Fact]
    public Task A_picture_that_another_tab_replaces_while_it_is_sent_is_not_swapped_for_the_other() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await PictureAsync(tab);

        Assert.Equal("2000 137,80,78,71", await ValueAsync(tab,
            "feedback.pictured().then(() => elsewhere('replaced')).then(() => feedback.attached()).then(b => `${b.length} ${b.slice(0, 4).join()}`)"));
    });

    // Pastes a PNG of 2000 bytes, waits until it is shown and kept, and readies the other tab.
    private static async Task PictureAsync(BrowserTab tab)
    {
        await tab.EvaluateAsync(Paste);
        await tab.EvaluateAsync(Elsewhere);
        await tab.EvaluateAsync("paste([137, 80, 78, 71, 13, 10, 26, 10], 2000)");
        await tab.WaitUntilAsync(Shown, "the picture");
        await tab.WaitUntilAsync(Holds(1), "the bytes kept");
    }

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

    // What the rectangle from the middle of the window to 100 80 holds, and what it must not: a wrapper, a control of
    // several parts, what is clipped, hidden or covered, a box with words in it, addresses and a mark of the plane.
    private const string Board = """
        document.body.insertAdjacentHTML('beforeend', `<div id="board" style="position: fixed; inset: 0; background: #fff">
          <style>#board > * { position: absolute; margin: 0; white-space: nowrap; }</style>
          <div style="left: 110px; top: 90px; width: 280px"><h2 style="margin: 0; display: inline">Heading</h2></div>
          <button type="button" class="danger" aria-label="Decline the task" style="left: 110px; top: 120px"><span>Decline</span> <svg class="icon" width="10" height="10"></svg></button>
          <div style="left: 110px; top: 150px; width: 60px; height: 20px; overflow: hidden"><span style="margin-left: 90px">Clipped</span></div>
          <p style="left: 190px; top: 150px; visibility: hidden">Unseen</p>
          <p style="left: 250px; top: 150px">Covered</p>
          <div style="left: 240px; top: 145px; width: 90px; height: 30px; background: #fff"></div>
          <p style="left: 340px; top: 150px; width: 1px; height: 1px; overflow: hidden">For a reader</p>
          <textarea id="secret" aria-label="Reason" style="left: 110px; top: 180px; width: 100px; height: 24px">private words</textarea>
          <div style="left: 230px; top: 180px"><code class="address">SAL-TK-7</code> <span class="of-one">of one</span></div>
          <div style="left: 110px; top: 215px"><code class="address">SAL-TK-8</code> <code class="address">SAL-TK-9</code> <span>of two</span></div>
          <svg style="left: 110px; top: 245px" width="200" height="40">
            <g class="mark" role="button" aria-label="Task Build it, waits on SAL-TK-2" data-tip="SAL-TK-3"><rect width="90" height="30" fill="#ccc"></rect><text x="5" y="20">Build it</text></g>
          </svg>
          <p style="left: 500px; top: 120px">Outside</p>
        </div>`);
        """;

    [Fact]
    public Task An_area_takes_the_innermost_elements_it_shows_and_nothing_hidden_covered_or_outside() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);

        await MarkAsync(tab, -300, -220);

        Assert.Equal(
            """
            h2||Heading|
            button||Decline|Decline the task
            textarea|||Reason
            code|SAL-TK-7|SAL-TK-7|
            span|SAL-TK-7|of one|
            code|SAL-TK-8|SAL-TK-8|
            code|SAL-TK-9|SAL-TK-9|
            span||of two|
            g|SAL-TK-3|Build it|Task Build it, waits on SAL-TK-2
            """.ReplaceLineEndings("\n"),
            await ValueAsync(tab, "area.elements.map(e => `${e.tag}|${e.shortcode ?? ''}|${e.text ?? ''}|${e.label ?? ''}`).join('\\n')"));
        Assert.Equal("false 0 true", await ValueAsync(tab,
            "`${JSON.stringify(area).includes('private')} ${area.leftOut} ${document.activeElement.hasAttribute('data-mark')}`"));
    });

    [Fact]
    public Task An_address_a_message_mentions_is_not_the_address_of_what_is_around_it() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            document.body.insertAdjacentHTML('beforeend', `<div style="position: fixed; inset: 0; background: #fff">
              <div class="markdown" style="position: absolute; left: 110px; top: 120px"><span>It waits on</span> <button type="button" class="work-link"><code class="address" data-address="SAL-TK-7">TK-7</code></button></div>
            </div>`);
            """);
        await AskAsync(tab, byKey: true);

        await MarkAsync(tab, -300, -220);

        Assert.Equal("span|\nbutton|SAL-TK-7", await ValueAsync(tab, "area.elements.map(e => `${e.tag}|${e.shortcode ?? ''}`).join('\\n')"));
    });

    [Fact]
    public Task A_small_rectangle_in_a_long_paragraph_takes_the_paragraph() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            document.body.insertAdjacentHTML('beforeend', `<p id="long" style="position: fixed; left: 0; top: 100px; margin: 0; width: 800px; background: #fff">${'Long words here. '.repeat(200)}</p>`)
            """);
        await AskAsync(tab, byKey: true);

        await MarkAsync(tab, -30, -20);

        Assert.Equal("1 p long 200", await ValueAsync(tab,
            "`${area.elements.length} ${area.elements[0].tag} ${area.elements[0].id} ${area.elements[0].text.length}`"));
    });

    // 40 elements, 200 characters a text and 8,000 in all.
    [Theory]
    [InlineData(4, "40 20")]
    [InlineData(400, "true true")]
    public Task An_area_is_bounded_and_says_how_many_elements_it_left_out(int length, string expected) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync($$"""
            document.body.insertAdjacentHTML('beforeend', `<div style="position: fixed; left: 100px; top: 100px; width: 300px; height: 200px; background: #fff; display: grid; grid-template-columns: repeat(6, 1fr); overflow: hidden">
              ${`<span style="overflow: hidden; height: 12px; white-space: nowrap">${'w'.repeat({{length}})}</span>`.repeat(60)}</div>`)
            """);
        await AskAsync(tab, byKey: true);

        await MarkAsync(tab, -300, -220);

        Assert.Equal(expected, await ValueAsync(tab, length < 100
            ? "`${area.elements.length} ${area.leftOut}`"
            : """
              `${area.elements.every(e => e.text.length <= 200) && area.elements.length + area.leftOut === 60} ${area.elements.length < 40
                  && area.elements.reduce((sum, e) => sum + ['shortcode', 'text', 'tag', 'id', 'role', 'label', 'classes'].reduce((n, k) => n + (e[k]?.length ?? 0), 0), 0) <= 8000}`
              """));
    });

    [Fact]
    public Task The_keyboard_alone_marks_an_area_and_what_it_presses_reaches_nothing_else() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            document.body.insertAdjacentHTML('beforeend', `<button type="button" style="position: fixed; left: 600px; top: 500px">In the corner</button>`);
            window.heard = [];
            document.addEventListener('keydown', e => heard.push(e.key));
            """);
        await AskAsync(tab, byKey: true);
        await tab.EvaluateAsync("document.querySelector('[data-mark]').focus()");

        await tab.PressAsync("Enter");
        await tab.WaitUntilAsync("document.activeElement.classList.contains('marking')", "the marking");
        Assert.Equal("false true", await ValueAsync(tab,
            "`${document.querySelector('.feedback-backdrop').checkVisibility()} ${document.getElementById(document.activeElement.getAttribute('aria-describedby')).textContent.includes('Enter')}`"));
        await tab.EvaluateAsync("heard.length = 0; asked = 0");

        // From the middle, 320 by 160, to the lower right corner and no further.
        for (var i = 0; i < 20; i++)
        {
            await tab.PressAsync("ArrowRight");
            await tab.PressAsync("ArrowDown");
        }

        await tab.PressAsync("Shift+ArrowLeft");
        Assert.Equal("480 440 304 160", await ValueAsync(tab,
            "(r => `${r.left} ${r.top} ${r.width} ${r.height}`)(document.querySelector('.marking-box').getBoundingClientRect())"));
        await tab.PressAsync(Key);
        await tab.PressAsync("Tab");
        await tab.PressAsync("Enter");

        await tab.WaitUntilAsync("window.area", "the area");
        Assert.Equal("In the corner|0 0 true true", await ValueAsync(tab,
            "`${area.elements.map(e => e.text)}|${asked} ${heard.length} ${document.querySelector('.feedback-backdrop').checkVisibility()} ${document.activeElement.hasAttribute('data-mark')}`"));
    });

    [Fact]
    public Task Escape_leaves_the_area_marked_earlier_and_the_dialog_open() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);
        await MarkAsync(tab, -300, -220);
        await tab.EvaluateAsync("window.before = localStorage.getItem('salon feedback draft')");

        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));
        await tab.PressAsync("ArrowRight");
        await tab.PressAsync("Escape");

        Assert.Equal("true true true", await ValueAsync(tab,
            "`${localStorage.getItem('salon feedback draft') === before} ${!!document.querySelector('.feedback-backdrop')?.checkVisibility()} ${document.activeElement.hasAttribute('data-mark')}`"));
    });

    // On a phone, Back closes what lies over the page by a click on its backdrop (detail.js), hidden or not.
    [Fact]
    public Task Back_while_marking_ends_it_and_shows_the_dialog_with_its_earlier_area() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);
        await MarkAsync(tab, -300, -220);
        await tab.EvaluateAsync("window.before = localStorage.getItem('salon feedback draft')");
        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));

        await tab.EvaluateAsync("[...document.querySelectorAll('.modal-backdrop')].at(-1).click()");

        Assert.Equal("false false true true true", await ValueAsync(tab,
            "`${!!document.querySelector('.marking')} ${document.documentElement.hasAttribute('data-marking')} ${!!document.querySelector('.feedback-backdrop')?.checkVisibility()} ${localStorage.getItem('salon feedback draft') === before} ${document.activeElement.hasAttribute('data-mark')}`"));
    });

    [Fact]
    public Task The_marking_ends_where_its_dialog_leaves_the_page() => RunAsync(async tab =>
    {
        await AskAsync(tab, byKey: true);
        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));

        await tab.EvaluateAsync("shut()");

        await tab.WaitUntilAsync("!document.querySelector('.marking') && !document.documentElement.hasAttribute('data-marking')", "the marking gone");
    });

    [Fact]
    public Task A_press_without_a_drag_draws_nothing_and_presses_nothing_beneath() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("""
            document.body.insertAdjacentHTML('beforeend', `<button type="button" style="position: fixed; inset: 100px; width: 600px; height: 400px">Beneath</button>`);
            window.pressed = 0;
            for (const type of ['pointerdown', 'click']) { document.addEventListener(type, e => { if (!e.target.closest('.feedback-backdrop')) pressed++; }); }
            """);
        await AskAsync(tab, byKey: true);
        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));

        await tab.ClickAsync(PageTarget.Selected(".marking"));

        Assert.Equal("true 0 none", await ValueAsync(tab, "`${!!document.querySelector('.marking')} ${pressed} ${window.area ?? 'none'}`"));
    });

    [Fact]
    public Task A_finger_draws_the_rectangle() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);
        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));

        await tab.TouchAsync("touchStart", (1, 400, 115));
        await tab.TouchAsync("touchMove", (1, 250, 112));
        await tab.TouchAsync("touchMove", (1, 100, 80));
        await tab.TouchAsync("touchEnd");

        await tab.WaitUntilAsync("window.area", "the area");
        Assert.Equal("Heading", await ValueAsync(tab, "area.elements.map(e => e.text).join()"));
    });

    [Theory]
    [InlineData("Seen here")]
    [InlineData("")]
    public Task A_marked_area_is_there_after_the_dialog_is_closed_and_the_page_loaded_again(string words) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);
        if (words.Length > 0)
        {
            await tab.TypeAsync(words);
        }

        await MarkAsync(tab, -300, -220);
        await tab.PressAsync("Escape");
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal($"{words}|9", await ValueAsync(tab, "`${draft.words}|${draft.place.area.elements.length}`"));
    });

    // The server here hears no press, as one does whose connection is lost.
    [Fact]
    public Task An_element_removed_stays_removed_and_Use_this_place_keeps_the_area() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(Board);
        await AskAsync(tab, byKey: true);
        await MarkAsync(tab, -300, -220);
        await tab.EvaluateAsync("""
            document.querySelector('.feedback-form').insertAdjacentHTML('beforeend',
              `<button type="button" data-change="area:${JSON.parse(localStorage.getItem('salon feedback draft')).place.area.elements[0].key}">Remove element 1</button>`)
            """);

        await tab.ClickAsync(PageTarget.Selected("[data-change^=area]"));
        await tab.ClickAsync(PageTarget.Selected("[data-change=here]"));
        await ReloadAsync(tab);
        await AskAsync(tab, byKey: true);

        Assert.Equal("8 button", await ValueAsync(tab, "`${draft.place.area.elements.length} ${draft.place.area.elements[0].tag}`"));
    });

    // Draws from the middle of the window, 400 300, and waits for the area to be handed over.
    private static async Task MarkAsync(BrowserTab tab, int x, int y)
    {
        await tab.EvaluateAsync("window.area = null");
        await tab.ClickAsync(PageTarget.Selected("[data-mark]"));
        await tab.DragAsync(PageTarget.Selected(".marking"), x, y);
        await tab.WaitUntilAsync("window.area", "the area");
    }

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
