using Salon.Core;

namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// Salon's own page with its connection broken and loaded anew. The notice is the framework's own event's to open and
/// close, and only a served page has both.
/// </summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class LostLinkTests(ScriptFixture scripts, MockPageServer server) : IClassFixture<MockPageServer>
{
    private static readonly TimeSpan ServerWait = TimeSpan.FromSeconds(30);

    private const string Box = "document.querySelector('textarea.bar-input')";
    private const string Notice = "document.getElementById('components-reconnect-modal')";
    private const string Words = "document.querySelector('.feedback-form textarea')";
    private const string Send = "document.querySelector('.feedback-form [type=submit]')";
    private const string Cancel = "[...document.querySelectorAll('.feedback-form button')].find(b => b.textContent.trim() === 'Cancel')";
    private const string Draft = "localStorage.getItem('salon feedback draft')";
    // Presses the key until the dialog is there: nothing shows when the script begins to hear it.
    private const string Opened = "!!" + Words + " || (dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyF', altKey: true, shiftKey: true })), false)";
    private const string Ready = "!!document.querySelector('.plane.ready .mark') && !" + Box
        + ".dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true }))";

    // The framework writes each try to reconnect to the console as an error, which fails a test. So does an answer it
    // still had to send when the link went, which a busy machine leaves it holding.
    private const string Unbroken = "console.error = () => {}, addEventListener('unhandledrejection', e => String(e.reason).includes(\"not in the 'Connected' State\") && e.preventDefault()), ''";

    [Fact]
    public async Task Enter_pressed_as_the_connection_returns_sends_all_that_was_typed_while_it_was_silent()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                Task TypeAsync(string words) => tab.EvaluateAsync($"{Box}.value = '{words}', {Box}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");

                await UntilAsync(Ready);
                // The notice's script asks this by name and goes on where it fails, so nothing else shows that it answers.
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                // A command whose answer quotes what was sent.
                await TypeAsync("/find zzq");
                await UntilAsync("localStorage.getItem('salon bar line') === '/find zzq'");
                await tab.EvaluateAsync(Unbroken);
                link.Silence();
                await TypeAsync("/find zzq and the rest");
                await tab.WaitUntilAsync($"{Notice}.open", "The silence is noticed", TimeSpan.FromMinutes(1.5));

                // What the silent line still held is dropped, so that the server has heard no more than was typed before.
                link.Cut();
                link.Restore();
                await tab.WaitUntilAsync(
                    $"!{Notice}.open && !{Box}.dispatchEvent(new KeyboardEvent('keydown', {{ key: 'Enter', bubbles: true, cancelable: true }}))",
                    "Enter is pressed as the notice goes", TimeSpan.FromMinutes(1));
                await UntilAsync("document.querySelector('.bar-said')?.textContent.includes(\"'zzq and the rest'\")");
            },
            width: 1200, height: 800);
    }

    [Fact]
    public async Task A_decision_pressed_as_the_connection_is_lost_shows_after_the_return_as_made_or_as_still_to_make()
    {
        await using var link = new LostLink(server.Port);
        var task = server.World.Nodes.Single(n => n.Kind == NodeKind.Task);
        await scripts.VisitAsync(
            link.Origin + "/plane?at=" + Uri.EscapeDataString(task.Id),
            async tab =>
            {
                const string Approve = "[...document.querySelectorAll('button')].find(b => b.textContent.trim() === 'Approve')";
                const string Offered = "(b => !!b && !b.disabled)(" + Approve + ")";
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                async Task ReturnAsync()
                {
                    link.Cut();
                    await UntilAsync($"{Notice}.open");
                    link.Restore();
                    await UntilAsync($"!{Notice}.open");
                }

                // The button is drawn before the page has a session to press it in.
                await UntilAsync($"{Ready} && {Offered}");
                await tab.EvaluateAsync(Unbroken);

                // The server never hears this press.
                link.Silence();
                await tab.EvaluateAsync($"{Approve}.click(), ''");
                await ReturnAsync();
                await UntilAsync(Offered);

                // The server hears this one and makes the decision, and the page hears nothing of it.
                var answered = link.SilenceAnswers();
                await tab.EvaluateAsync($"{Approve}.click(), ''");
                await answered.WaitAsync(ServerWait);
                await ReturnAsync();
                await UntilAsync($"!{Approve}");
            },
            width: 1200, height: 800);
    }

    // Only a served page shows what the server holds: it refuses a send of the spaces, which are all it heard before.
    [Fact]
    public async Task Feedback_typed_while_the_connection_is_silent_is_sent_whole_after_the_return()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                Task TypeAsync(string words) => tab.EvaluateAsync($"{Words}.value = '{words}', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await TypeAsync("  ");
                await tab.EvaluateAsync(Unbroken);
                link.Silence();
                await TypeAsync("Said into the silence");
                await tab.WaitUntilAsync($"{Notice}.open", "The silence is noticed", TimeSpan.FromMinutes(1.5));
                link.Cut();
                link.Restore();
                await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));

                await UntilAsync($"{Words}.value === 'Said into the silence'");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");
            },
            width: 1200, height: 800);
    }

    // The draft is dropped by what the served page is drawn, which only a served page draws again after a return.
    [Fact]
    public async Task A_draft_outlives_a_server_started_again_and_goes_though_the_answer_that_stored_it_was_lost()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = 'Kept in the browser', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await UntilAsync($"{Draft} !== null");

                // Started again, the server has none of the page's session: the page loads anew by itself.
                await tab.EvaluateAsync(Unbroken);
                await tab.EvaluateAsync("window.asItWas = true");
                await server.StopAsync();
                await UntilAsync($"{Notice}.open && window.asItWas");
                await server.StartAsync();
                await UntilAsync($"!window.asItWas && {Ready} && !{Notice}.open");
                await UntilAsync(Opened);
                await UntilAsync($"{Words}.value === 'Kept in the browser'");

                // The server hears this press and stores the piece, and the page hears nothing of it.
                await tab.EvaluateAsync(Unbroken);
                var answered = link.SilenceAnswers();
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await answered.WaitAsync(ServerWait);
                link.Cut();
                await UntilAsync($"{Notice}.open");
                link.Restore();
                await UntilAsync($"!{Notice}.open && !{Words} && {Draft} === null");
            },
            width: 1200, height: 800);
    }

    // Only a served page has the limit on one message, which a stand-in for the server would not hold the draft to.
    [Fact]
    public async Task A_long_draft_opens_by_the_key_and_by_the_button_without_breaking_the_connection()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Select = "document.getElementById('quote') || document.body.insertAdjacentHTML('beforeend', `<p id=\"quote\">${'話'.repeat(2000)}</p>`), getSelection().selectAllChildren(document.getElementById('quote')), ''";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Cancel}.click(), ''");
                await UntilAsync($"!{Words}");
                await tab.EvaluateAsync(Unbroken);
                await tab.EvaluateAsync($"new MutationObserver(() => {{ if ({Notice}.open) window.lost = true; }}).observe({Notice}, {{ attributes: true }}), ''");
                await tab.EvaluateAsync("localStorage.setItem('salon feedback draft', JSON.stringify({ kind: 'Friction', words: '漢'.repeat(8000), place: { selection: '語'.repeat(2000) } })), ''");

                foreach (var open in new[] { "dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyF', altKey: true, shiftKey: true }))", "document.querySelector('button.feedback').click()" })
                {
                    await tab.EvaluateAsync(Select);
                    await tab.EvaluateAsync($"{open}, ''");
                    await UntilAsync($"window.lost || {Words}?.value === '漢'.repeat(8000)");
                    Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());
                    // A key pressed in the box and words changed in it each send them whole to the server.
                    await tab.EvaluateAsync($"{Words}.focus(), ''");
                    await tab.PressAsync("End");
                    await tab.EvaluateAsync($"{Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                    await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                    Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());
                    await tab.EvaluateAsync($"{Cancel}.click(), ''");
                    await UntilAsync($"!{Words}");
                }

                await tab.EvaluateAsync("document.querySelector('button.feedback').click(), ''");
                await UntilAsync($"!!{Words}");
                await tab.EvaluateAsync($"{Words}.value = '末'.repeat(8000), {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"window.lost || !{Words}");
                Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                await UntilAsync("[...document.querySelectorAll('.feedback-words')].some(e => e.textContent === '末'.repeat(8000))");
            },
            width: 1200, height: 800);
    }

    [Fact]
    public async Task A_kind_chosen_while_the_connection_is_silent_is_the_kind_sent_after_the_return()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = 'Kind chosen into the silence', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);
                link.Silence();
                await tab.EvaluateAsync("document.querySelector('.feedback-form [value=DesignIdea]').click(), ''");
                await tab.WaitUntilAsync($"{Notice}.open", "The silence is noticed", TimeSpan.FromMinutes(1.5));
                link.Cut();
                link.Restore();
                await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                const string Piece = "[...document.querySelectorAll('.feedback-entry')].find(e => e.textContent.includes('Kind chosen into the silence'))";
                await UntilAsync($"!!({Piece})");
                Assert.Equal("Design idea", (await tab.EvaluateAsync($"({Piece}).querySelector('.feedback-kind-name').textContent"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // What is pressed as the line drops: never heard by the server, or heard and its answer never heard by the page.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_is_removed_or_taken_as_the_connection_drops_stays_so_in_the_draft_and_in_what_is_sent(bool heard)
    {
        await using var link = new LostLink(server.Port);
        var words = $"Pressed as it dropped, heard {heard}";
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                Task TypeAsync(string typed) => tab.EvaluateAsync($"{Words}.value = '{typed}', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                const string Listed = "[...document.querySelectorAll('.feedback-item-name')].map(e => e.textContent)";
                const string Place = "JSON.parse(" + Draft + ").place";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await TypeAsync(words);
                await tab.EvaluateAsync($"{Cancel}.click(), ''");
                await UntilAsync($"!{Words}");
                await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<p id=\"quote\">picked now</p>'), getSelection().selectAllChildren(document.getElementById('quote')), ''");
                await UntilAsync(Opened);
                await UntilAsync($"!!({Here}) && {Listed}.includes('Colours')");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);

                var answered = Task.CompletedTask;
                if (heard)
                {
                    answered = link.SilenceAnswers();
                }
                else
                {
                    link.Silence();
                }

                await tab.EvaluateAsync($"{Here}.click(), document.querySelector('[aria-label=\"Remove colours\"]').click(), ''");
                await answered.WaitAsync(ServerWait);
                await tab.WaitUntilAsync($"{Notice}.open", "The silence is noticed", TimeSpan.FromMinutes(1.5));
                link.Cut();
                link.Restore();
                await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));
                await UntilAsync($"!!{Words}");
                await TypeAsync(words + ", and after");

                Assert.Equal("picked now|none", (await tab.EvaluateAsync($"`${{{Place}.selection}}|${{{Place}.scheme ?? 'none'}}`"))!.ToString());
                await UntilAsync($"{Listed}.includes('Selected text') && !{Listed}.includes('Colours')");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                var piece = $"[...document.querySelectorAll('.feedback-entry')].find(e => e.textContent.includes('{words}, and after'))";
                await UntilAsync($"!!({piece})");
                Assert.Equal("True False", (await tab.EvaluateAsync(
                    $"(names => `${{names.includes('Selected text') ? 'True' : 'False'}} ${{names.includes('Colours') ? 'True' : 'False'}}`)([...({piece}).querySelectorAll('dt')].map(e => e.textContent))"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // Only a served page has the limit on one message, which a full area in three-byte characters passes.
    [Fact]
    public async Task A_full_area_in_three_byte_characters_is_marked_sent_and_listed_without_breaking_the_connection()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Full = "document.querySelectorAll('.feedback-item-name').length > 38";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync(Unbroken);
                await tab.EvaluateAsync($"new MutationObserver(() => {{ if ({Notice}.open) window.lost = true; }}).observe({Notice}, {{ attributes: true }}), ''");
                // Where the rectangle of the keys begins, in the middle of the window.
                await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', `<div style=\"position: fixed; left: 450px; top: 330px; width: 300px; height: 140px; z-index: 10; background: #fff\">${`<div style=\"height: 3px; font-size: 2px; overflow: hidden; white-space: nowrap\">${'漢'.repeat(200)}</div>`.repeat(45)}</div>`), ''");
                await tab.EvaluateAsync($"{Words}.value = 'A full area', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync("document.querySelector('.feedback-form [data-mark]').click(), ''");
                await tab.PressAsync("Enter");
                await UntilAsync($"window.lost || {Full}");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"window.lost || !{Words}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                await UntilAsync("[...document.querySelectorAll('.feedback-recorded dd')].filter(e => e.textContent.includes('漢'.repeat(200))).length > 38");
            },
            width: 1200, height: 800);
    }

    // Only a served page has the limit on one message, which a picture's bytes would pass many times over.
    [Fact]
    public async Task A_picture_of_nearly_5_MB_is_attached_sent_and_listed_without_breaking_the_connection()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Words = "document.querySelector('.feedback-form textarea')";
                const int Size = (5 * 1024 * 1024) - 1;

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync(Unbroken);
                await tab.EvaluateAsync($"new MutationObserver(() => {{ if ({Notice}.open) window.lost = true; }}).observe({Notice}, {{ attributes: true }}), ''");
                await tab.EvaluateAsync($"{Words}.value = 'A large picture', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($$"""
                    const bytes = new Uint8Array({{Size}});
                    bytes.set([137, 80, 78, 71, 13, 10, 26, 10]);
                    const data = new DataTransfer();
                    data.items.add(new File([bytes], 'large.png'));
                    {{Words}}.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
                    ''
                    """);
                await UntilAsync("!!document.querySelector('.feedback-form [data-picture] img').getAttribute('src')");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"window.lost || !{Words}");
                Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                const string Picture = "[...document.querySelectorAll('.feedback-entry')].find(e => e.textContent.includes('A large picture'))?.querySelector('img')";
                await UntilAsync($"!!{Picture}");
                Assert.Equal($"{Size} image/png nosniff", (await tab.EvaluateAsync(
                    $"fetch({Picture}.src).then(async r => `${{(await r.arrayBuffer()).byteLength}} ${{r.headers.get('content-type')}} ${{r.headers.get('x-content-type-options')}}`)"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // Marked earlier and heard, then an element removed as the line drops: never heard by the server, which hears of a
    // second marking only on the return, or heard and its answer never heard by the page.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_area_marked_or_an_element_removed_as_the_connection_drops_stays_so_in_the_draft_and_in_what_is_sent(bool heard)
    {
        await using var link = new LostLink(server.Port);
        var words = $"Area as it dropped, heard {heard}";
        // The server that heard the removal is left with the second element alone; the other is marked again, both.
        var expected = heard ? "Second here" : "First here,Second here,Third here";
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                Task MarkAsync() => tab.EvaluateAsync("document.querySelector('.feedback-form [data-mark]').click(), ''");
                const string Rows = "document.querySelectorAll('.feedback-place [data-change^=area]').length";
                const string Values = "[...document.querySelectorAll('.feedback-place [data-change^=area]')].map(e => e.parentElement.querySelector('.feedback-item-value').textContent.match(/“(.*)”/)[1]).join()";
                const string Drafted = "JSON.parse(" + Draft + ").place.area.elements.map(e => e.text).join()";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<div id=\"board\" style=\"position: fixed; left: 450px; top: 330px; width: 300px; height: 140px; z-index: 10; background: #fff\"><p>First here</p><p>Second here</p></div>'), ''");
                await tab.EvaluateAsync($"{Words}.value = '{words}', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await MarkAsync();
                await tab.PressAsync("Enter");
                await UntilAsync($"{Rows} === 2");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);

                var answered = Task.CompletedTask;
                if (heard)
                {
                    answered = link.SilenceAnswers();
                }
                else
                {
                    link.Silence();
                }

                await tab.EvaluateAsync("document.querySelector('[aria-label=\"Remove element 1\"]').click(), ''");
                if (!heard)
                {
                    await tab.EvaluateAsync("document.getElementById('board').insertAdjacentHTML('beforeend', '<p>Third here</p>'), ''");
                    await MarkAsync();
                    await tab.PressAsync("Enter");
                }

                await answered.WaitAsync(ServerWait);
                await tab.WaitUntilAsync($"{Notice}.open", "The silence is noticed", TimeSpan.FromMinutes(1.5));
                link.Cut();
                link.Restore();
                await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));
                await UntilAsync($"!!{Words} && {Values} === '{expected}'");
                Assert.Equal(expected, (await tab.EvaluateAsync(Drafted))!.ToString());
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                var piece = $"[...document.querySelectorAll('.feedback-entry')].find(e => e.textContent.includes('{words}'))";
                await UntilAsync($"!!({piece})");
                Assert.Equal(expected, (await tab.EvaluateAsync(
                    $"[...({piece}).querySelectorAll('.feedback-recorded dd')].map(e => e.textContent.match(/“(.*)”/)?.[1]).filter(t => t?.endsWith(' here')).join()"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // Only a served page has the limit on one message. A piece's words on /feedback have no most characters.
    [Fact]
    public async Task A_long_piece_is_edited_and_saved_whole_without_breaking_the_connection()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Edited = "document.querySelector('.feedback-edit textarea')";
                const string Edit = "[...([...document.querySelectorAll('.feedback-entry')].find(e => e.querySelector('.feedback-words')?.textContent === '改'.repeat(8000))?.querySelectorAll('button') ?? [])].find(b => b.textContent === 'Edit')";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = '改'.repeat(8000), {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                await tab.EvaluateAsync(Unbroken);
                await tab.EvaluateAsync($"new MutationObserver(() => {{ if ({Notice}.open) window.lost = true; }}).observe({Notice}, {{ attributes: true }}), ''");
                // The page is drawn before it hears a press.
                await UntilAsync($"!!{Edited} || (Date.now() - (window.pressed ?? 0) > 2000 && (window.pressed = Date.now(), {Edit}?.click()), false)");
                await tab.EvaluateAsync($"{Edited}.value += '終'.repeat(20000), {Edited}.dispatchEvent(new Event('input', {{ bubbles: true }})), {Edited}.focus(), ''");
                await tab.PressAsync("End");
                await tab.EvaluateAsync("document.querySelector('.feedback-edit [type=submit]').click(), ''");
                await UntilAsync($"window.lost || !{Edited}");
                Assert.Equal("kept", (await tab.EvaluateAsync("window.lost ? 'lost' : 'kept'"))!.ToString());

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                await UntilAsync("[...document.querySelectorAll('.feedback-words')].some(e => e.textContent === '改'.repeat(8000) + '終'.repeat(20000))");
            },
            width: 1200, height: 800);
    }

    // The list is opened from the sidebar, and a call made to the page as it is first drawn is lost with all after it:
    // only a served page draws the list again on the return and takes what is then typed.
    [Fact]
    public async Task A_piece_edited_after_its_list_was_drawn_as_the_connection_dropped_is_saved_as_typed()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Edited = "document.querySelector('.feedback-edit textarea')";
                const string Edit = "[...([...document.querySelectorAll('.feedback-entry')].find(e => e.querySelector('.feedback-words')?.textContent === 'Before the drop')?.querySelectorAll('button') ?? [])].find(b => b.textContent === 'Edit')";
                const string Link = "document.querySelector('a.side-link[href$=feedback]')";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = 'Before the drop', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Send}.click(), ''");
                await UntilAsync($"!{Words}");

                await tab.LoadAsync(link.Origin + "/list", ServerWait);
                // The sidebar is drawn before the page has a session to follow its links in.
                await UntilAsync("window.live || ((async () => { await DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard'); window.live = true; })().catch(() => { }), false)");
                await tab.EvaluateAsync(Unbroken);
                // The first thing the page sends from here wraps what hears the server, which goes deaf at the call.
                await tab.EvaluateAsync("(send => WebSocket.prototype.send = function (data) { if (window.arm) { window.arm = false; const hear = this.onmessage; this.onmessage = e => { if (window.missed || new TextDecoder().decode(e.data).includes('feedback.js')) window.missed = true; else hear.call(this, e); }; } send.call(this, data); })(WebSocket.prototype.send), window.arm = true, ''");
                await tab.EvaluateAsync($"{Link}.click(), ''");
                await UntilAsync($"!!({Edit})");
                // A call made once the list is drawn has arrived by now.
                await Task.Delay(TimeSpan.FromSeconds(1));
                await ReturnAsync(tab, link);

                await UntilAsync($"!!{Edited} || (Date.now() - (window.pressed ?? 0) > 2000 && (window.pressed = Date.now(), {Edit}?.click()), false)");
                // Two lines, and more of them than one message takes.
                await tab.EvaluateAsync($"{Edited}.value = 'Typed after\\n' + '後'.repeat(9000), {Edited}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync("document.querySelector('.feedback-edit [type=submit]').click(), ''");
                await UntilAsync($"!{Edited}");

                await tab.LoadAsync(link.Origin + "/feedback", ServerWait);
                await UntilAsync("[...document.querySelectorAll('.feedback-words')].some(e => e.textContent === 'Typed after\\n' + '後'.repeat(9000))");
            },
            width: 1200, height: 800);
    }

    // The server hears the press, and the call for the draft, or for the place at the button, is lost.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_opening_cut_off_by_a_lost_connection_leaves_the_draft_and_the_next_has_it(bool byButton)
    {
        await using var link = new LostLink(server.Port);
        var words = $"Drafted before, by button {byButton}";
        var open = byButton
            ? "document.querySelector('button.feedback').click()"
            : "dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyF', altKey: true, shiftKey: true }))";
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = '{words}', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Cancel}.click(), ''");
                await UntilAsync($"!{Words}");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);

                var answered = link.SilenceAnswers();
                await tab.EvaluateAsync($"{open}, ''");
                await answered.WaitAsync(ServerWait);
                await ReturnAsync(tab, link);

                // Within a few seconds of the return, long before the framework gives the lost call up.
                await tab.WaitUntilAsync($"!!{Words} || ({open}, false)", "The dialog opens again", TimeSpan.FromSeconds(10));
                Assert.Equal(words, (await tab.EvaluateAsync($"{Words}.value"))!.ToString());
                Assert.Equal(words, (await tab.EvaluateAsync($"JSON.parse({Draft}).words"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // The page hears the server take the draft, and nothing of the dialog drawn with it or said after.
    [Fact]
    public async Task A_place_taken_after_an_opening_the_page_heard_only_in_part_is_the_one_the_dialog_lists()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);

                await UntilAsync(Ready);
                await tab.EvaluateAsync(Picked("picked first"));
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = 'Heard in part', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Cancel}.click(), ''");
                await UntilAsync($"!{Words}");
                await tab.EvaluateAsync(Picked("picked now"));
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);
                // The first thing the page sends from here wraps what hears the server, which goes deaf at the dialog.
                await tab.EvaluateAsync("(send => WebSocket.prototype.send = function (data) { if (window.arm) { window.arm = false; const hear = this.onmessage; this.onmessage = e => { if (window.missed || new TextDecoder().decode(e.data).includes('feedback-form')) window.missed++; else hear.call(this, e); }; } send.call(this, data); })(WebSocket.prototype.send), window.missed = 0, window.arm = true, ''");

                await tab.EvaluateAsync("dispatchEvent(new KeyboardEvent('keydown', { code: 'KeyF', altKey: true, shiftKey: true })), ''");
                await UntilAsync("window.missed > 0");
                // What else the server says of the opening is missed too.
                await Task.Delay(TimeSpan.FromSeconds(1));
                await ReturnAsync(tab, link);
                await UntilAsync($"!!({Here})");
                await tab.EvaluateAsync($"{Here}.click(), ''");
                await UntilAsync($"[...document.querySelectorAll('.feedback-item-value')].some(e => e.textContent === 'picked now')");
                await tab.EvaluateAsync($"{Words}.value += ', and after', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");

                Assert.Equal("picked now", (await tab.EvaluateAsync($"JSON.parse({Draft}).place.selection"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // The server hears the press and discards, and the page hears nothing of it.
    [Fact]
    public async Task A_draft_discarded_as_the_connection_drops_leaves_neither_its_words_nor_its_place()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Discard = "[...document.querySelectorAll('.feedback-form button')].find(b => b.textContent.trim() === 'Discard draft')";
                const string Confirm = "[...document.querySelectorAll('.feedback-form button')].find(b => b.textContent.trim() === 'Discard')";

                await UntilAsync(Ready);
                await tab.EvaluateAsync(Picked("picked first"));
                await UntilAsync(Opened);
                await tab.EvaluateAsync($"{Words}.value = 'To be discarded', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await tab.EvaluateAsync($"{Cancel}.click(), ''");
                await UntilAsync($"!{Words}");
                await tab.EvaluateAsync(Picked("picked now"));
                await UntilAsync(Opened);
                await UntilAsync($"!!({Discard})");
                await tab.EvaluateAsync($"{Discard}.click(), ''");
                await UntilAsync($"!!({Confirm})");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);

                var answered = link.SilenceAnswers();
                await tab.EvaluateAsync($"{Confirm}.click(), ''");
                await answered.WaitAsync(ServerWait);
                await ReturnAsync(tab, link);
                await UntilAsync($"{Words}?.value === ''");

                Assert.Equal("gone", (await tab.EvaluateAsync($"{Draft} ?? 'gone'"))!.ToString());
                await tab.EvaluateAsync($"{Words}.value = 'Written anew', {Words}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                Assert.Equal("Written anew|picked now", (await tab.EvaluateAsync($"(d => `${{d.words}}|${{d.place.selection}}`)(JSON.parse({Draft}))"))!.ToString());
            },
            width: 1200, height: 800);
    }

    // The rows below the one removed move up, so it is the bottom row's button that leaves the page with the focus.
    [Fact]
    public async Task Escape_closes_the_dialog_after_the_bottom_recorded_item_was_removed()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Rows = "document.querySelectorAll('.feedback-place li').length";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await UntilAsync($"{Rows} > 2");
                await tab.EvaluateAsync($"window.before = {Rows}, document.querySelector('.feedback-place li:last-child button').focus(), ''");
                await tab.PressAsync("Enter");
                await UntilAsync($"{Rows} === window.before - 1");

                await tab.PressAsync("Escape");
                await UntilAsync($"!{Words}");
            },
            width: 1200, height: 800);
    }

    // The two last rows, pressed while neither is drawn away: by a server that never hears, and by one that hears
    // while the page hears nothing of it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Escape_closes_the_dialog_after_its_last_recorded_items_were_removed_as_the_connection_dropped(bool heard)
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Remove = "document.querySelector('.feedback-place li button')";
                const string Rows = "document.querySelectorAll('.feedback-place li').length";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await UntilAsync($"(rows => rows === 2 || (window.rows !== rows && (window.rows = rows, {Remove}.click()), false))({Rows})");
                await tab.EvaluateAsync($"{Remove}.focus(), ''");
                await tab.EvaluateAsync("DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard')");
                await tab.EvaluateAsync(Unbroken);

                var answered = Task.CompletedTask;
                if (heard)
                {
                    answered = link.SilenceAnswers();
                }
                else
                {
                    link.Silence();
                }

                await tab.PressAsync("Enter");
                await answered.WaitAsync(ServerWait);
                await tab.EvaluateAsync($"document.querySelectorAll('.feedback-place li button')[1].focus(), ''");
                await tab.PressAsync("Enter");
                await ReturnAsync(tab, link);
                await UntilAsync($"{Rows} === 0");

                await tab.PressAsync("Escape");
                await UntilAsync($"!{Words}");
            },
            width: 1200, height: 800);
    }

    // Only a served page has the notice, which lies above the overlay and takes the focus from it.
    [Fact]
    public async Task A_marking_open_as_the_connection_is_lost_takes_no_key_until_it_is_back_and_then_goes_on()
    {
        await using var link = new LostLink(server.Port);
        await scripts.VisitAsync(
            link.Origin + "/plane",
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);
                const string Rect = "(r => `${r.left} ${r.top} ${r.width} ${r.height}`)(document.querySelector('.marking-box').getBoundingClientRect())";
                const string Values = "[...document.querySelectorAll('.feedback-place [data-change^=area]')].map(e => e.parentElement.querySelector('.feedback-item-value').textContent.match(/“(.*)”/)[1]).join()";

                await UntilAsync(Ready);
                await UntilAsync(Opened);
                await tab.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<div style=\"position: fixed; left: 450px; top: 330px; width: 300px; height: 140px; z-index: 10; background: #fff\"><p>First here</p><p>Second here</p></div>'), ''");
                await tab.EvaluateAsync("document.querySelector('.feedback-form [data-mark]').click(), ''");
                var before = (await tab.EvaluateAsync(Rect))!.ToString();
                await tab.EvaluateAsync(Unbroken);

                link.Cut();
                await UntilAsync($"{Notice}.open");
                await tab.PressAsync("Escape");
                await tab.PressAsync("ArrowRight");
                Assert.Equal(before, (await tab.EvaluateAsync(Rect))!.ToString());

                link.Restore();
                await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));
                await tab.PressAsync("Enter");

                await UntilAsync($"{Values} === 'First here,Second here'");
            },
            width: 1200, height: 800);
    }

    private const string Here = "[...document.querySelectorAll('.feedback-form button')].find(b => b.textContent.trim() === 'Use this place')";

    // Selects words of the page's own, which the next opening records.
    private static string Picked(string words) =>
        $"document.getElementById('quote')?.remove(), document.body.insertAdjacentHTML('beforeend', '<p id=\"quote\">{words}</p>'), getSelection().selectAllChildren(document.getElementById('quote')), ''";

    private static async Task ReturnAsync(BrowserTab tab, LostLink link)
    {
        link.Cut();
        await tab.WaitUntilAsync($"{Notice}.open", "The loss is noticed", ServerWait);
        link.Restore();
        await tab.WaitUntilAsync($"!{Notice}.open", "The connection is back", TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task A_half_written_line_outlives_a_reload_and_a_lost_connection_takes_no_press_until_it_is_back()
    {
        await using var link = new LostLink(server.Port);
        var page = link.Origin + "/plane";
        await scripts.VisitAsync(
            page,
            async tab =>
            {
                Task UntilAsync(string condition) => tab.WaitUntilAsync(condition, condition, ServerWait);

                await UntilAsync(Ready);
                await tab.EvaluateAsync($"{Box}.value = 'Half a li', {Box}.dispatchEvent(new Event('input', {{ bubbles: true }})), ''");
                await UntilAsync("localStorage.getItem('salon bar line') === 'Half a li'");

                await tab.LoadAsync(page, ServerWait);
                await UntilAsync(Ready);
                await UntilAsync($"{Box}.value === 'Half a li'");

                await tab.EvaluateAsync(Unbroken);
                link.Cut();
                await UntilAsync($"{Notice}.open");
                await tab.PressAsync("/");
                await UntilAsync($"!document.querySelector('.bar-panel').checkVisibility() && {Notice}.contains(document.elementFromPoint(5, 5))");

                link.Restore();
                await UntilAsync($"!{Notice}.open && {Box}.value === 'Half a li' && !document.querySelector('.bar-panel').checkVisibility()");

                // The notice takes the focus and gives it back, which leaves the bar as it was: shut by Escape, open,
                // or left for its stand-in.
                const string Shown = "document.querySelector('.bar-panel').checkVisibility()";
                const string OnStandIn = "document.activeElement.matches('.bar-wrap [data-bar-open]')";
                async Task LoseAndRestoreAsync(string asItWas)
                {
                    await UntilAsync(asItWas);
                    link.Cut();
                    await UntilAsync($"{Notice}.open");
                    link.Restore();
                    await UntilAsync($"!{Notice}.open && {asItWas}");
                }

                await tab.PressAsync("/");
                await UntilAsync($"document.activeElement === {Box}");
                await tab.PressAsync("Escape");
                await LoseAndRestoreAsync($"!{Shown} && {OnStandIn}");

                await tab.PressAsync("/");
                await LoseAndRestoreAsync($"{Shown} && document.activeElement === {Box}");

                await tab.EvaluateAsync("document.querySelector('.bar-wrap [data-bar-open]').focus()");
                await LoseAndRestoreAsync($"!{Shown} && {OnStandIn}");

                // Started again, the server has none of the page's session: the page loads anew by itself.
                await tab.EvaluateAsync("window.asItWas = true");
                await server.StopAsync();
                await UntilAsync($"{Notice}.open && window.asItWas");
                await server.StartAsync();
                await UntilAsync($"!window.asItWas && {Ready} && !{Notice}.open && {Box}.value === 'Half a li'");
            },
            width: 1200, height: 800);
    }
}
