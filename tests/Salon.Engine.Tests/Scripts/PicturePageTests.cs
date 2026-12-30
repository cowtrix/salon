namespace Salon.Engine.Tests.Scripts;

/// <summary>The made-up world of the <c>looks</c> scene, whose author's <c>look</c> calls have pictures.</summary>
public sealed class PicturePageServer : MockPageServer
{
    public PicturePageServer()
        : base("looks")
    {
    }
}

/// <summary>A picture's dialog under the browser's own keys and focus, served by the built salon.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class PicturePageTests(ScriptFixture scripts, PicturePageServer server) : IClassFixture<PicturePageServer>
{
    private const string Grid = ".transcript li:nth-of-type(2) .pictures";
    private const string Thumbnail = $"{Grid} li:first-child button";
    private const string Shut = "!document.querySelector('.picture-dialog')";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    // Where Tab goes, what Escape reaches and where the focus is afterwards are the browser's, which bUnit has none of.
    [Fact]
    public Task Tab_stays_in_the_dialog_and_Escape_closes_it_alone() => VisitAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(Thumbnail));
        await tab.WaitUntilAsync(Focused("Close"), "the dialog, with the focus on Close", Wait);
        foreach (var button in new[] { "Previous", "Next", "Close", "Previous" })
        {
            await tab.PressAsync("Tab");
            await tab.WaitUntilAsync(Focused(button), $"the focus on {button} by Tab", Wait);
        }

        await tab.PressAsync("Escape");
        await tab.WaitUntilAsync(
            $"{Shut} && document.activeElement === document.querySelector('{Thumbnail}') && location.search.includes('implement')",
            "the step still selected, with the focus on the thumbnail",
            Wait);

        await tab.PressAsync("Enter");
        await tab.WaitUntilAsync(Focused("Close"), "the dialog again, by Enter", Wait);
    });

    [Fact]
    public Task A_picture_that_does_not_load_says_so() => VisitAsync(tab => tab.WaitUntilAsync(
        $"document.querySelector('{Grid} li:nth-child(3) .picture-none') && document.querySelector('{Thumbnail} img')?.naturalWidth > 0",
        "the removed picture said to be gone, beside one that is shown",
        Wait));

    private static string Focused(string button) =>
        $"document.activeElement.closest('.picture-dialog') && document.activeElement.textContent.trim() === '{button}'";

    private Task VisitAsync(Func<BrowserTab, Task> test) => scripts.VisitAsync(
        server.Origin + "/plane?at=demo%2F20261125-0857-reviewed%2Fimplement",
        async tab =>
        {
            await tab.WaitUntilAsync($"document.querySelector('.plane.ready') && document.querySelector('{Thumbnail}')", "the thumbnails", Wait);
            await test(tab);
        },
        width: 1440,
        height: 900);
}
