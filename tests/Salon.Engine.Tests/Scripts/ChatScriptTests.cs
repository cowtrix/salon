namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>chat.js</c> does to a conversation marked up as <c>ConversationView.razor</c> marks it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class ChatScriptTests(ScriptFixture scripts)
{
    // The page holds back the form's own submission and counts it.
    private const string Page = """
        <!doctype html><html><body>
          <section class="conversation" id="section">
            <form class="say" id="say">
              <textarea id="box" rows="2" data-enter-sends aria-label="Message"></textarea>
              <button type="submit">Send</button>
            </form>
            <div class="said-scroll" id="list" style="height: 100px; overflow-y: auto">
              <div style="height: 1000px">Long</div>
            </div>
            <button type="button" class="jump" data-jump>Newest</button>
            <ol class="said"><li class="holds-widget">
              <form class="say" id="reply"><textarea id="thread" aria-label="Reply"></textarea><button type="submit">Reply</button></form>
            </li></ol>
          </section>
          <p id="elsewhere">Elsewhere</p>
          <script type="module">
            import * as chat from '/chat.js';
            window.submits = [];
            for (const form of document.forms) {
              form.addEventListener('submit', e => { e.preventDefault(); submits.push(form.id); });
            }
            chat.start(section);
            Object.assign(window, { chat });
            window.started = true;
          </script>
        </body></html>
        """;

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the conversation started");
        await test(tab);
    });

    private static async Task<string> ValueAsync(BrowserTab tab, string expression) => (await tab.EvaluateAsync(expression))!.ToString();

    private static Task AwayAsync(BrowserTab tab, bool away) =>
        tab.WaitUntilAsync($"section.classList.contains('scrolled-away') === {(away ? "true" : "false")}", away ? "the list scrolled away" : "the list back at its start");

    /// <summary>For a claim that nothing happens: gives it the time to, then says how the page stands.</summary>
    private static Task SettleAsync(BrowserTab tab) =>
        tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 150)))");

    [Fact]
    public Task Enter_in_the_conversations_box_sends_once_and_Shift_Enter_makes_a_line() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("box.focus()");
        await tab.TypeAsync("one");

        await tab.PressAsync("Shift+Enter");
        await tab.TypeAsync("two");
        await tab.WaitUntilAsync("box.value === 'one\\ntwo'", "the second line");

        Assert.Equal("0", await ValueAsync(tab, "submits.length"));

        await tab.PressAsync("Enter");

        await tab.WaitUntilAsync("submits.length > 0", "the submission");
        await SettleAsync(tab);
        Assert.Equal("""["say"]""", await ValueAsync(tab, "JSON.stringify(submits)"));
        Assert.Equal("one\ntwo", await ValueAsync(tab, "box.value"));
    });

    [Theory]
    [InlineData(" \\n\\t ")]
    public Task Enter_on_a_blank_box_sends_nothing_and_writes_nothing(string held) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync($"box.value = '{held}'; box.focus()");

        await tab.PressAsync("Enter");

        await SettleAsync(tab);
        Assert.Equal("0", await ValueAsync(tab, "submits.length"));
        Assert.Equal("true", await ValueAsync(tab, $"box.value === '{held}'"));
    });

    // The browser's input cannot say that a key was pressed while composing, so the event is made in the page.
    [Fact]
    public Task Enter_pressed_while_composing_sends_nothing_and_is_left_to_the_browser() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("box.value = 'word'; box.focus()");
        const string Enter = "box.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true";

        // True where nothing prevented what the browser does by the key.
        Assert.Equal("true", await ValueAsync(tab, $"{Enter}, isComposing: true }}))"));

        await SettleAsync(tab);
        Assert.Equal("0", await ValueAsync(tab, "submits.length"));
        Assert.Equal("false", await ValueAsync(tab, $"{Enter} }}))"));
        Assert.Equal("1", await ValueAsync(tab, "submits.length"));
    });

    [Fact]
    public Task Enter_in_a_box_not_marked_to_send_makes_a_line_and_sends_nothing() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("thread.focus()");
        await tab.TypeAsync("reply");

        await tab.PressAsync("Enter");
        await tab.TypeAsync("more");

        await tab.WaitUntilAsync("thread.value === 'reply\\nmore'", "the second line");
        await SettleAsync(tab);
        Assert.Equal("0", await ValueAsync(tab, "submits.length"));
    });

    [Fact]
    public Task The_conversation_tells_when_its_list_is_scrolled_away_from_the_newest_and_when_it_is_back() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("list.scrollTop = 40");
        await SettleAsync(tab);
        Assert.Equal("false", await ValueAsync(tab, "section.classList.contains('scrolled-away')"));

        await tab.EvaluateAsync("list.scrollTop = 41");
        await AwayAsync(tab, true);

        await tab.EvaluateAsync("list.scrollTop = 0");
        await AwayAsync(tab, false);
    });

    [Fact]
    public Task The_jump_control_takes_the_list_back_to_the_newest_and_a_press_elsewhere_does_not() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("list.scrollTop = 500");
        await AwayAsync(tab, true);

        await tab.ClickAsync(PageTarget.Selected("#elsewhere"));
        await SettleAsync(tab);
        Assert.Equal("500", await ValueAsync(tab, "list.scrollTop"));

        await tab.ClickAsync(PageTarget.Selected(".jump"));

        await tab.WaitUntilAsync("list.scrollTop === 0", "the list at the newest");
        await AwayAsync(tab, false);
    });

    // A list 300px high of two rows: a message of 100px and one of 600px, each beside actions 1000px high. The style the page gives a message is repeated.
    private const string MessagePage = """
        <!doctype html><html><body>
          <section class="conversation" id="section">
            <style>body { margin: 0 } .message-cell { position: sticky; top: 2rem; align-self: start } .row { display: grid; grid-template-columns: 1fr 1fr; align-items: start }</style>
            <div class="said-scroll" id="list" style="height: 300px; overflow-y: auto">
              <div class="row"><div class="message-cell" id="short" style="height: 100px"></div><ol style="height: 1000px; margin: 0"></ol></div>
              <div class="row"><div class="message-cell" id="tall" style="height: 600px"></div><ol style="height: 1000px; margin: 0"></ol></div>
            </div>
          </section>
          <script type="module">
            import * as chat from '/chat.js';
            chat.start(section);
            window.started = true;
          </script>
        </body></html>
        """;

    [Fact]
    public Task A_message_taller_than_the_list_is_read_to_its_end_by_scrolling_the_list_and_a_short_one_keeps_its_place() => scripts.RunAsync(MessagePage, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the conversation started");
        await tab.WaitUntilAsync("tall.style.top !== ''", "the messages placed");

        // The short message waits 32px from the top of the list while its actions go on.
        await tab.EvaluateAsync("list.scrollTop = 400");
        await SettleAsync(tab);
        Assert.Equal("32", await ValueAsync(tab, "Math.round(short.getBoundingClientRect().top - list.getBoundingClientRect().top)"));

        // The tall message's end is at the foot of the list, as its actions go on past it.
        await tab.EvaluateAsync("list.scrollTop = 1300");
        await SettleAsync(tab);
        Assert.Equal("300", await ValueAsync(tab, "Math.round(tall.getBoundingClientRect().bottom - list.getBoundingClientRect().top)"));
        Assert.Equal("false", await ValueAsync(tab, "tall.scrollHeight > tall.clientHeight"));
    });

    // The panel of a long conversation, hidden and then shown: 900 rows, each a message of several lines, one beside an action.
    private const string LongPage = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <div class="bar-wrap" id="wrap" style="position: relative; width: 45rem; margin-left: 15rem">
            <div class="bar-panel" style="position: absolute; top: 3rem">
              <section class="conversation docked" id="section"><div class="said-scroll" id="list"><div class="rows" id="rows"></div></div></section>
            </div>
          </div>
          <script type="module">
            import * as chat from '/chat.js';
            const sentence = 'The step was <code>checked</code> and a <strong>reviewer</strong> read it again. ';
            const paragraph = `<p>${sentence.repeat(4)}</p>`;
            rows.innerHTML = Array.from({ length: 900 }, (_, i) =>
              `<div class="row"><div class="message-cell" id="m${i}"><article class="said agent">${paragraph}${paragraph}</article></div>` +
              (i === 450 ? '<ol class="actions-lane"><li data-item="a" tabindex="-1">Act</li></ol>' : '') + '</div>').join('');
            chat.start(section);
            window.started = true;
          </script>
        </body></html>
        """;

    [Fact]
    public Task A_long_conversation_shown_after_being_hidden_answers_and_places_its_first_message_within_seconds() => scripts.RunAsync(LongPage, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the conversation started");

        await tab.EvaluateAsync("wrap.dataset.open = ''");

        // 2rem of the stylesheet's 15px root.
        await tab.WaitUntilAsync("m0.style.top === '30px'", "the first message placed", TimeSpan.FromSeconds(10));
    }, width: 1500, height: 900);

    // The browser's own scroll anchoring is off here, so the arrival tests show what the script does.
    // Twenty rows of 60px in a list 100px high, each with an open action 40px high: those of rows 0, 1 and 15 are open. The view is a stub that records what it is told.
    private const string LanePage = """
        <!doctype html><html><body>
          <section class="conversation" id="section">
            <style>body, ol { margin: 0; padding: 0 } li { list-style: none }</style>
            <div class="said-scroll" id="list" style="height: 100px; overflow-y: auto; overflow-anchor: none"></div>
            <button type="button" data-hidden="above" id="up">above</button>
            <button type="button" data-hidden="below" id="down">below</button>
          </section>
          <script type="module">
            import * as chat from '/chat.js';
            window.calls = [];
            window.view = { invokeMethodAsync: (name, ...args) => { calls.push([name, ...args]); return Promise.resolve(); } };
            window.addRow = (id, open, actions = 'actions-lane') => {
              const row = document.createElement('div');
              row.className = 'row';
              row.style.height = '60px';
              row.innerHTML = open ? `<ol class="${actions}"><li data-item="${id}" data-open-action tabindex="-1" style="height: 40px">${id}</li></ol>` : 'message';
              list.append(row);
            };
            for (let i = 0; i < 20; i++) {
              addRow('row' + i, [0, 1, 15].includes(i));
            }
            chat.start(section, view);
            Object.assign(window, { chat });
            window.started = true;
          </script>
        </body></html>
        """;

    private Task RunLaneAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(LanePage, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the conversation started");
        await test(tab);
    });

    private static Task HiddenAsync(BrowserTab tab, int above, int below) =>
        tab.WaitUntilAsync($"JSON.stringify(calls.filter(c => c[0] === 'SetHidden').at(-1)) === '[\"SetHidden\",{above},{below}]'", $"{above} above and {below} below");

    [Fact]
    public Task An_action_far_down_the_list_is_counted_below_and_those_in_sight_are_not_counted() => RunLaneAsync(async tab =>
    {
        await HiddenAsync(tab, 0, 1);
    });

    [Fact]
    public Task The_counts_follow_the_list_as_it_is_scrolled() => RunLaneAsync(async tab =>
    {
        await HiddenAsync(tab, 0, 1);

        await tab.EvaluateAsync("list.scrollTop = 900");
        await HiddenAsync(tab, 2, 0);

        await tab.EvaluateAsync("list.scrollTop = 0");
        await HiddenAsync(tab, 0, 1);
    });

    [Fact]
    public Task The_counts_are_true_after_a_jump_the_length_of_the_list_that_shows_no_action_between() => RunLaneAsync(async tab =>
    {
        await HiddenAsync(tab, 0, 1);

        await tab.EvaluateAsync("list.scrollTop = list.scrollHeight");
        await HiddenAsync(tab, 3, 0);

        await tab.EvaluateAsync("list.scrollTop = 0");
        await HiddenAsync(tab, 0, 1);
    });

    [Fact]
    public Task Pressing_the_marker_below_brings_the_nearest_hidden_action_into_view_and_focuses_it() => RunLaneAsync(async tab =>
    {
        await HiddenAsync(tab, 0, 1);

        await tab.ClickAsync(PageTarget.Selected("#down"));

        await tab.WaitUntilAsync("document.activeElement.getAttribute('data-item') === 'row15'", "the action focused");
        await tab.WaitUntilAsync("list.scrollTop > 0 && document.activeElement.getBoundingClientRect().bottom <= list.getBoundingClientRect().bottom", "the action in view");
        Assert.Equal("""["Open","row15"]""", await ValueAsync(tab, "JSON.stringify(calls.filter(c => c[0] === 'Open').at(-1))"));
    });

    [Fact]
    public Task Actions_inside_their_messages_are_counted_and_the_marker_below_goes_to_the_nearest() => RunLaneAsync(async tab =>
    {
        await tab.EvaluateAsync("(() => { list.replaceChildren(); for (let i = 0; i < 20; i++) addRow('in' + i, [0, 12, 15].includes(i), 'inline-actions'); })()");
        await HiddenAsync(tab, 0, 2);

        await tab.ClickAsync(PageTarget.Selected("#down"));

        await tab.WaitUntilAsync("document.activeElement.getAttribute('data-item') === 'in12'", "the nearer action below focused");
    });

    [Fact]
    public Task With_no_action_left_the_focus_goes_to_the_command_bars_box_where_the_conversation_has_none() => RunLaneAsync(async tab =>
    {
        await tab.EvaluateAsync("(() => { const bar = document.createElement('div'); bar.className = 'bar-panel'; bar.innerHTML = '<textarea class=\"bar-input\"></textarea>'; document.body.append(bar); bar.append(section); })()");

        await tab.EvaluateAsync("chat.focusAction(section, null)");

        Assert.Equal("bar-input", await ValueAsync(tab, "document.activeElement.className"));
    });

    [Fact]
    public Task A_fold_opened_above_an_action_that_pushes_it_out_of_sight_counts_it() => RunLaneAsync(async tab =>
    {
        await tab.EvaluateAsync("list.insertAdjacentHTML('afterbegin', '<details id=\"fold\"><summary>Note</summary><div style=\"height: 200px\"></div></details>')");
        await HiddenAsync(tab, 0, 1);

        await tab.EvaluateAsync("fold.open = true");

        await HiddenAsync(tab, 0, 3);
    });

    [Fact]
    public Task Pressing_the_marker_above_goes_to_the_nearest_hidden_action_above() => RunLaneAsync(async tab =>
    {
        await tab.EvaluateAsync("list.scrollTop = 900");
        await HiddenAsync(tab, 2, 0);

        await tab.ClickAsync(PageTarget.Selected("#up"));

        await tab.WaitUntilAsync("document.activeElement.getAttribute('data-item') === 'row1'", "the nearer action above focused");
    });

    [Fact]
    public Task A_row_added_with_an_open_action_changes_the_counts_and_one_removed_changes_them_back() => RunLaneAsync(async tab =>
    {
        await HiddenAsync(tab, 0, 1);

        await tab.EvaluateAsync("addRow('late', true)");
        await HiddenAsync(tab, 0, 2);

        await tab.EvaluateAsync("list.querySelector('[data-item=late]').closest('.row').remove()");
        await HiddenAsync(tab, 0, 1);
    });

    private static Task<string> TopOfAsync(BrowserTab tab, string row) =>
        ValueAsync(tab, $"String(Math.round(document.getElementById('{row}').getBoundingClientRect().top - list.getBoundingClientRect().top))");

    [Fact]
    public Task A_row_added_above_while_the_list_is_scrolled_away_leaves_the_row_being_read_where_it_was() => RunLaneAsync(async tab =>
    {
        await tab.EvaluateAsync("document.querySelectorAll('.row').forEach((r, i) => r.id = 'r' + i)");
        await tab.EvaluateAsync("list.scrollTop = 330");
        await AwayAsync(tab, true);
        await SettleAsync(tab);
        var before = await TopOfAsync(tab, "r6");

        await tab.EvaluateAsync("(() => { const row = document.createElement('div'); row.className = 'row'; row.style.height = '90px'; row.textContent = 'arrived'; list.prepend(row); })()");
        await SettleAsync(tab);

        Assert.Equal(before, await TopOfAsync(tab, "r6"));
        Assert.Equal("420", await ValueAsync(tab, "list.scrollTop"));
    });

    [Fact]
    public Task A_row_added_at_the_top_while_the_list_is_at_the_top_leaves_it_there() => RunLaneAsync(async tab =>
    {
        await SettleAsync(tab);

        await tab.EvaluateAsync("(() => { const row = document.createElement('div'); row.className = 'row'; row.style.height = '90px'; row.textContent = 'arrived'; list.prepend(row); })()");
        await SettleAsync(tab);

        Assert.Equal("0", await ValueAsync(tab, "list.scrollTop"));
    });

    [Fact]
    public Task Starting_twice_does_what_starting_once_does() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("chat.start(section)");
        await tab.EvaluateAsync("box.value = 'hello'; box.focus()");

        await tab.PressAsync("Enter");

        await tab.WaitUntilAsync("submits.length > 0", "the submission");
        await SettleAsync(tab);
        Assert.Equal("1", await ValueAsync(tab, "submits.length"));
    });
}
