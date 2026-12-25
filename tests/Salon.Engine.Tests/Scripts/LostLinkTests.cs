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

                // The framework writes each try to reconnect to the console as an error, which fails a test. So does an
                // answer it still had to send when the link went, which a busy machine leaves it holding.
                await tab.EvaluateAsync("console.error = () => {}, addEventListener('unhandledrejection', e => String(e.reason).includes(\"not in the 'Connected' State\") && e.preventDefault()), ''");
                link.Cut();
                await UntilAsync($"{Notice}.open");
                await tab.PressAsync("/");
                await UntilAsync($"!document.querySelector('.bar-panel').checkVisibility() && {Notice}.contains(document.elementFromPoint(5, 5))");

                link.Restore();
                await UntilAsync($"!{Notice}.open && {Box}.value === 'Half a li'");

                // Started again, the server has none of the page's session: the page loads anew by itself.
                // The words kept are handed to the server a second after its return, which should not meet it going.
                await tab.EvaluateAsync("new Promise(done => setTimeout(() => done(window.asItWas = true), 1500))");
                await server.StopAsync();
                await UntilAsync($"{Notice}.open && window.asItWas");
                await server.StartAsync();
                await UntilAsync($"!window.asItWas && {Ready} && !{Notice}.open && {Box}.value === 'Half a li'");
            },
            width: 1200, height: 800);
    }
}
