namespace Salon.Engine.Tests.Scripts;

/// <summary>The made-up world of the <c>sixty-finished</c> scene, which has an Archive dialog with finished and archived tasks.</summary>
public sealed class ArchivePageServer : MockPageServer
{
    public ArchivePageServer()
        : base("sixty-finished")
    {
    }
}

/// <summary>The Archive dialog's focus and history, on a narrow window where no size is named, served by the built salon with its own router.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class ArchivePageTests(ScriptFixture scripts, ArchivePageServer server) : IClassFixture<ArchivePageServer>
{
    private const string Control = "[id='archive:demo']";
    private const string Open = "document.querySelector('.archive-backdrop') && history.state?.salonArchive";
    private const string Shut = "!document.querySelector('.archive-backdrop') && !history.state?.salonArchive";
    private const string OnControl =
        "document.activeElement === document.querySelector('.plane') && document.querySelector('.plane').getAttribute('aria-activedescendant') === 'archive:demo'";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    // A Back is the browser's own, and leaving the page is what a stand-in cannot show.
    [Fact]
    public Task A_Back_closes_the_dialog_and_stays_on_the_page() => VisitAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(Control));
        await tab.WaitUntilAsync(Open, "the dialog, with its place in the history", Wait);

        await tab.EvaluateAsync("history.back()");

        await tab.WaitUntilAsync($"{Shut} && location.pathname === '/plane' && document.querySelector('.plane .mark')", "the plane again", Wait);
    });

    // Where the focus is after the dialog is the browser's to say: the control is a shape that cannot hold it.
    [Fact]
    public Task The_focus_returns_to_the_Archive_control_whose_key_opens_the_dialog_again() => VisitAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(Control));
        await tab.WaitUntilAsync(Open, "the dialog", Wait);
        await tab.ClickAsync(PageTarget.Selected(".archive-close"));
        await tab.WaitUntilAsync($"{Shut} && {OnControl}", "the focus on the control after Close", Wait);

        await tab.PressAsync("Enter");
        await tab.WaitUntilAsync($"{Open} && document.activeElement.closest('.archive-modal')", "the dialog by Enter, with the focus", Wait);
        await tab.PressAsync("Escape");

        await tab.WaitUntilAsync($"{Shut} && {OnControl}", "the focus on the control after Escape", Wait);
        await tab.PressAsync("Space");
        await tab.WaitUntilAsync(Open, "the dialog by Space", Wait);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task A_pressed_row_leaves_its_screen_one_Back_from_the_plane(bool archived) => VisitAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(Control));
        await tab.WaitUntilAsync(Open, "the dialog", Wait);
        if (archived)
        {
            await tab.ClickAsync(PageTarget.Selected(".archive-only input"));
            await tab.WaitUntilAsync("document.querySelector('.archive-body li:first-child .archive-mark')", "the archived tasks", Wait);
        }

        await tab.ClickAsync(PageTarget.Selected(".archive-body li:first-child .archive-row"));
        var there = archived
            ? "location.pathname.startsWith('/r/demo/') && !document.querySelector('.world')"
            : "document.querySelector('aside.column')?.checkVisibility() && document.activeElement.matches('aside.column > .back')";
        await tab.WaitUntilAsync($"{Shut} && {there}", "the row's screen", Wait);

        await tab.EvaluateAsync("history.back()");

        await tab.WaitUntilAsync(
            $"{Shut} && location.pathname === '/plane' && !document.querySelector('aside.column')?.checkVisibility() && document.querySelector('.plane .mark')",
            "the plane again",
            Wait);
    });

    // With a column beside the plane, no other thing is there to take the focus the dialog leaves.
    [Fact]
    public Task A_pressed_row_on_a_wide_window_leaves_the_focus_on_the_plane() => VisitAsync(
        async tab =>
        {
            await tab.ClickAsync(PageTarget.Selected(Control));
            // A wide window gives the dialog no place in the history.
            await tab.WaitUntilAsync("document.querySelector('.archive-backdrop')", "the dialog", Wait);

            await tab.ClickAsync(PageTarget.Selected(".archive-body li:first-child .archive-row"));

            await tab.WaitUntilAsync(
                $"{Shut} && document.querySelector('aside.column') && document.activeElement === document.querySelector('.plane')",
                "the column, with the focus on the plane",
                Wait);
        },
        width: 1280,
        height: 720);

    // A row that goes takes the focus to the page's body, where no key of the dialog's is heard.
    [Fact]
    public Task A_task_brought_back_leaves_the_focus_in_the_dialog() => VisitAsync(async tab =>
    {
        await tab.ClickAsync(PageTarget.Selected(Control));
        await tab.WaitUntilAsync(Open, "the dialog", Wait);
        await tab.ClickAsync(PageTarget.Selected(".archive-only input"));
        await tab.WaitUntilAsync("document.querySelector('.unarchive')", "the archived tasks", Wait);

        await tab.ClickAsync(PageTarget.Selected(".archive-body li:first-child .unarchive"));

        await tab.WaitUntilAsync("document.activeElement === document.querySelector('.archive-body')", "the focus on the list", Wait);
        await tab.PressAsync("Escape");
        await tab.WaitUntilAsync(Shut, "the dialog closed by Escape", Wait);
    });

    private Task VisitAsync(Func<BrowserTab, Task> test, int width = 390, int height = 844) => scripts.VisitAsync(
        server.Origin + "/plane",
        async tab =>
        {
            await tab.WaitUntilAsync("document.querySelector('.plane.ready .mark')", "the plane ready", Wait);
            await test(tab);
        },
        width: width,
        height: height);
}
