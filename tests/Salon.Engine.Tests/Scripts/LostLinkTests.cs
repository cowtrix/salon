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
