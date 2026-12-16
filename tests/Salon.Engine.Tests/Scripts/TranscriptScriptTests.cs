namespace Salon.Engine.Tests.Scripts;

/// <summary>What <c>transcript.js</c> does to a transcript marked up as <c>StepDetail.razor</c> marks it.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class TranscriptScriptTests(ScriptFixture scripts)
{
    private const string Page = """
        <!doctype html><html><body>
          <details id="fold"><summary>Transcript</summary>
            <div class="transcript-frame" id="frame">
              <div class="transcript-scroll" id="view" style="height: 100px; overflow-y: auto">
                <ol id="list"><li style="height: 1000px">Long</li></ol>
              </div>
              <button type="button" id="bottom" data-bottom>Bottom</button>
            </div>
          </details>
          <script type="module">
            import { follow } from '/transcript.js';
            follow(frame);
            window.add = () => list.insertAdjacentHTML('beforeend', '<li style="height: 200px">New</li>');
            window.started = true;
          </script>
        </body></html>
        """;

    private const string AtBottom = "view.clientHeight > 0 && view.scrollHeight - view.scrollTop - view.clientHeight < 4";

    /// <summary>For a claim that nothing happens: gives it the time to.</summary>
    private static Task SettleAsync(BrowserTab tab) =>
        tab.EvaluateAsync("new Promise(done => requestAnimationFrame(() => setTimeout(done, 150)))");

    [Fact]
    public Task A_transcript_taken_away_and_drawn_again_is_where_the_reader_left_it() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the script started");
        await tab.EvaluateAsync("fold.open = true");
        await tab.WaitUntilAsync(AtBottom, "the newest entry on opening");

        // The first frame was followed without a name, as the test above has it; its copy is given one.
        const string Again = "(async () => { const { follow } = await import('/transcript.js'); const old = document.getElementById('frame'); const copy = old.cloneNode(true); old.replaceWith(copy); follow(copy, 'one'); })()";
        await tab.EvaluateAsync(Again);
        await tab.EvaluateAsync("document.getElementById('view').scrollTop = 300");
        await tab.WaitUntilAsync("document.getElementById('frame').classList.contains('scrolled-up')", "the reader scrolled up");
        await SettleAsync(tab);
        await tab.EvaluateAsync(Again);

        await tab.WaitUntilAsync("document.getElementById('view').scrollTop === 300", "the place the reader left");
    });

    [Fact]
    public Task The_transcript_opens_at_the_bottom_and_stays_there_until_the_reader_scrolls_up() => scripts.RunAsync(Page, async tab =>
    {
        await tab.WaitUntilAsync("window.started", "the script started");
        await tab.EvaluateAsync("fold.open = true");
        await tab.WaitUntilAsync(AtBottom, "the newest entry on opening");

        await tab.EvaluateAsync("add()");
        await tab.WaitUntilAsync(AtBottom, "the entry that arrived");

        await tab.EvaluateAsync("view.scrollTop = 300");
        await tab.WaitUntilAsync("frame.classList.contains('scrolled-up')", "the reader scrolled up");
        await tab.EvaluateAsync("add()");
        await SettleAsync(tab);
        Assert.Equal("300", (await tab.EvaluateAsync("view.scrollTop"))!.ToString());

        await tab.EvaluateAsync("bottom.click()");
        await tab.WaitUntilAsync($"{AtBottom} && !frame.classList.contains('scrolled-up')", "back at the bottom");
        await tab.EvaluateAsync("add()");
        await tab.WaitUntilAsync(AtBottom, "following again");
    });
}
