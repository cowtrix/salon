namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// What <c>focus.js</c> does for Tab in a dialog, on a page marked up as <c>ModalBackdrop.razor</c> marks it. Only a
/// browser moves the focus by Tab.
/// </summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class DialogFocusScriptTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><head><link rel="stylesheet" href="/salon.css"></head><body>
          <button type="button" id="before">Before</button>
          <div class="modal-backdrop">
            <span class="focus-turn" tabindex="0"></span>
            <form class="modal" role="dialog" aria-modal="true" tabindex="-1" id="dialog">
              <input type="radio" name="kind" id="unchosen"><input type="radio" name="kind" id="chosen" checked>
              <ul><li><button type="button" id="folder">A folder</button></li></ul>
              <button type="button" id="cancel">Cancel</button>
              <button type="submit" id="start">Start</button>
            </form>
            <span class="focus-turn" tabindex="0"></span>
          </div>
          <button type="button" id="after">After</button>
          <script type="module">
            import { keepInside } from '/focus.js';
            keepInside();
            window.ready = true;
          </script>
        </body></html>
        """;

    private Task RunAsync(Func<BrowserTab, Task> test) => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.ready", "the script started");
        await test(tab);
    });

    private static async Task PressedAsync(BrowserTab tab, string stroke, string focused)
    {
        await tab.PressAsync(stroke);
        await tab.WaitUntilAsync($"document.activeElement.id === '{focused}'", $"the focus on {focused} after {stroke}");
    }

    [Fact]
    public Task Tab_past_either_end_comes_round_to_the_other_though_the_last_button_is_disabled() => RunAsync(async tab =>
    {
        await tab.EvaluateAsync("dialog.focus()");
        await PressedAsync(tab, "Shift+Tab", "start");
        await PressedAsync(tab, "Tab", "chosen");
        await PressedAsync(tab, "Shift+Tab", "start");

        await tab.EvaluateAsync("start.disabled = true; cancel.focus()");
        await PressedAsync(tab, "Tab", "chosen");
        await PressedAsync(tab, "Shift+Tab", "cancel");
    });

    [Theory]
    [InlineData("before.focus()", "Tab", "chosen")]
    [InlineData("after.focus()", "Shift+Tab", "start")]
    // The folder that was pressed leaves the list, and the focus with it.
    [InlineData("folder.focus(); folder.parentElement.remove()", "Tab", "chosen")]
    public Task Tab_from_outside_the_dialog_goes_into_it(string lose, string stroke, string focused) => RunAsync(async tab =>
    {
        await tab.EvaluateAsync(lose);
        await PressedAsync(tab, stroke, focused);
    });
}
