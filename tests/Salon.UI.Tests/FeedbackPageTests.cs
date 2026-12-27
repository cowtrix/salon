using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class FeedbackPageTests : BunitContext
{
    private const string Copy = "navigator.clipboard.writeText";

    private readonly MockWorld _world = Scenes.Load("feedback")!;

    private IFeedback Kept => _world;

    private IRenderedComponent<FeedbackPage> Page(IFeedback? feedback = null)
    {
        Services.AddSingleton<ITaskFeed>(_world);
        Services.AddSingleton(feedback ?? _world);
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<FeedbackPage>();
    }

    private async Task<Feedback> PieceAsync(long number) => (await Kept.ListAsync()).Pieces.Single(p => p.Number == number);

    private static IElement Row(IRenderedComponent<FeedbackPage> cut, long number) =>
        cut.FindAll("section.feedback-all li.feedback-entry").Single(li => li.QuerySelector(".feedback-number")!.TextContent == $"{number}");

    [Fact]
    public async Task A_picture_is_shown_and_removed_only_once_the_person_says_so_again()
    {
        var cut = Page();
        var number = (await Kept.ListAsync()).Pieces.Single(p => p.PictureType is not null).Number;
        IElement Named(string says) => Row(cut, number).QuerySelectorAll("button").Single(b => b.TextContent.Trim() == says);
        Assert.Equal($"feedback/{number}/picture", Row(cut, number).QuerySelector("img")!.GetAttribute("src"));

        Named("Remove picture").Click();
        Assert.NotNull(await Kept.PictureAsync(number));
        Named("Remove").Click();

        cut.WaitForAssertion(() => Assert.Null(Row(cut, number).QuerySelector("img")));
        Assert.Null(await Kept.PictureAsync(number));
    }

    // As feedback.js hands the page the words: '=' begins them and '+' goes on.
    private static void Hand(IRenderedComponent<FeedbackPage> cut, long number, string part) =>
        Row(cut, number).QuerySelector("input[data-words]")!.Change(part);

    private static void Type(IRenderedComponent<FeedbackPage> cut, long number, string words) => Hand(cut, number, "=" + words);

    // What the box was given: what is typed in it is not drawn back into it.
    private static string? Box(IRenderedComponent<FeedbackPage> cut, long number) => Row(cut, number).QuerySelector("textarea")!.GetAttribute("value");

    private static void Press(IRenderedComponent<FeedbackPage> cut, long number, string name) =>
        Row(cut, number).QuerySelectorAll("button").Single(b => b.TextContent == name).Click();

    private static string[] Numbers(IRenderedComponent<FeedbackPage> cut) =>
        [.. cut.FindAll("section.feedback-all .feedback-number").Select(n => n.TextContent)];

    [Fact]
    public void Every_piece_is_listed_newest_first_with_its_state()
    {
        var cut = Page();

        Assert.Equal(["6", "5", "3", "2", "1"], Numbers(cut));
        Assert.Equal(
            ["Open", "Open", "Taken up by SAL-TK-7", "Set aside: The Usage page already shows it.", "Done"],
            cut.FindAll(".feedback-state").Select(s => s.TextContent));
    }

    [Theory]
    [InlineData("plan SAL-PL-3", "plan `SAL-PL-3`", "SAL-PL-3")]
    [InlineData("plans SAL-PL-3, SAL-PL-4", "plans `SAL-PL-3`, `SAL-PL-4`", "SAL-PL-3", "SAL-PL-4")]
    public async Task A_piece_that_waits_on_plans_names_them_beside_the_task_on_the_list_and_in_the_copy(string listed, string copied, params string[] plans)
    {
        await Kept.SetStateAsync(3, FeedbackState.TakenUp("SAL-TK-7") with { Plans = plans });
        var cut = Page();

        Press(cut, 3, "Copy");

        Assert.Equal($"Taken up by SAL-TK-7, {listed}", Row(cut, 3).QuerySelector(".feedback-state")!.TextContent);
        Assert.Contains($"- State: Taken up by `SAL-TK-7`, {copied}\n", (string)JSInterop.Invocations[Copy].Single().Arguments[0]!);
    }

    [Fact]
    public async Task The_words_and_kind_of_a_piece_are_edited()
    {
        var cut = Page();

        Press(cut, 2, "Edit");
        Type(cut, 2, "Sort by spend.");
        Row(cut, 2).QuerySelectorAll("input[type=radio]")[0].Change(true);
        Row(cut, 2).QuerySelector("form")!.Submit();

        cut.WaitForAssertion(() => Assert.Equal("Sort by spend.", Row(cut, 2).QuerySelector(".feedback-words")!.TextContent));
        var piece = await PieceAsync(2);
        Assert.Equal((FeedbackKind.Friction, "Sort by spend."), (piece.Kind, piece.Words));
    }

    [Fact]
    public async Task Words_told_in_parts_are_saved_whole_each_to_its_own_piece()
    {
        var cut = Page();
        Press(cut, 2, "Edit");
        Press(cut, 5, "Edit");

        Type(cut, 2, "Sort by ");
        Type(cut, 5, "Half ");
        Hand(cut, 2, "+spend.");
        Hand(cut, 5, "+written");
        Row(cut, 2).QuerySelector("form")!.Submit();
        Row(cut, 5).QuerySelector("form")!.Submit();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("form.feedback-edit")));
        Assert.Equal(("Sort by spend.", "Half written"), ((await PieceAsync(2)).Words, (await PieceAsync(5)).Words));
    }

    [Fact]
    public async Task A_piece_is_given_a_state_and_reopened()
    {
        var cut = Page();

        Press(cut, 6, "Set aside");
        Row(cut, 6).QuerySelector("input")!.Input("It is the phone.");
        Row(cut, 6).QuerySelector("form")!.Submit();
        cut.WaitForAssertion(() => Assert.Equal("Set aside: It is the phone.", Row(cut, 6).QuerySelector(".feedback-state")!.TextContent));

        Press(cut, 6, "Reopen");

        cut.WaitForAssertion(() => Assert.Equal("Open", Row(cut, 6).QuerySelector(".feedback-state")!.TextContent));
        Assert.Equal(FeedbackState.Open, (await PieceAsync(6)).State);
    }

    [Fact]
    public void A_piece_is_deleted_only_once_the_person_has_said_so()
    {
        var cut = Page();

        Press(cut, 3, "Delete");
        Press(cut, 3, "Cancel");
        Assert.Contains("3", Numbers(cut));

        Press(cut, 3, "Delete");
        Row(cut, 3).QuerySelector("[role=alertdialog] button.danger")!.Click();

        cut.WaitForAssertion(() => Assert.Equal(["6", "5", "2", "1"], Numbers(cut)));
    }

    [Fact]
    public void A_piece_that_cannot_be_read_is_named_and_can_be_deleted()
    {
        var cut = Page();
        Assert.Contains("Feedback 4", cut.Find("section.feedback-unread").TextContent);

        cut.Find("section.feedback-unread button.danger").Click();
        cut.Find("section.feedback-unread [role=alertdialog] button.danger").Click();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("section.feedback-unread")));
    }

    [Fact]
    public async Task Words_being_written_are_not_lost_when_the_piece_is_deleted_elsewhere()
    {
        var cut = Page();
        Press(cut, 5, "Edit");
        var opened = Box(cut, 5);
        Type(cut, 5, "Half written");

        await cut.InvokeAsync(() => Kept.DeleteAsync(5));
        Row(cut, 5).QuerySelector("form")!.Submit();

        cut.WaitForAssertion(() => Assert.Contains("no feedback 5", Row(cut, 5).QuerySelector("[role=alert]")!.TextContent));
        Assert.Equal(opened, Box(cut, 5));
    }

    [Fact]
    public async Task Words_changed_elsewhere_during_an_edit_are_shown_and_Save_keeps_what_was_typed()
    {
        var cut = Page();
        var kind = (await PieceAsync(5)).Kind;
        Press(cut, 5, "Edit");
        var opened = Box(cut, 5);
        Type(cut, 5, "Half written");
        // The note is announced only where its live region was there before it.
        Assert.Equal("", Row(cut, 5).QuerySelector("form [role=status]")!.TextContent.Trim());

        await cut.InvokeAsync(() => Kept.EditAsync(5, kind, "Changed on the phone"));

        cut.WaitForAssertion(() => Assert.Equal("Changed on the phone", Row(cut, 5).QuerySelector("form [role=status] .feedback-words")!.TextContent));
        Assert.Null(Row(cut, 5).QuerySelector("form [role=status] .feedback-kind-name"));
        // A box drawn anew would lose what is being written in it.
        Assert.Equal(opened, Box(cut, 5));

        Row(cut, 5).QuerySelector("form")!.Submit();

        cut.WaitForAssertion(() => Assert.Equal("Half written", Row(cut, 5).QuerySelector(".feedback-words")!.TextContent));
        Assert.Equal("Half written", (await PieceAsync(5)).Words);
    }

    [Fact]
    public async Task A_kind_changed_elsewhere_during_an_edit_is_shown_with_the_stored_words()
    {
        var cut = Page();
        var piece = await PieceAsync(5);
        var other = piece.Kind == FeedbackKind.Friction ? FeedbackKind.DesignIdea : FeedbackKind.Friction;
        Press(cut, 5, "Edit");

        await cut.InvokeAsync(() => Kept.EditAsync(5, other, piece.Words));

        // The row's head names the stored kind.
        cut.WaitForAssertion(() => Assert.Equal(
            Row(cut, 5).QuerySelector(".feedback-head .feedback-kind-name")!.TextContent,
            Row(cut, 5).QuerySelector("form [role=status] .feedback-kind-name")!.TextContent));
        Assert.Equal(piece.Words, Row(cut, 5).QuerySelector("form [role=status] .feedback-words")!.TextContent);
    }

    [Fact]
    public async Task A_state_changed_elsewhere_during_an_edit_is_no_warning()
    {
        var cut = Page();
        Press(cut, 5, "Edit");

        await cut.InvokeAsync(() => Kept.SetStateAsync(5, FeedbackState.Done));

        cut.WaitForAssertion(() => Assert.Equal("Done", Row(cut, 5).QuerySelector(".feedback-state")!.TextContent));
        Assert.Equal("", Row(cut, 5).QuerySelector("form [role=status]")!.TextContent.Trim());
    }

    [Fact]
    public async Task The_person_s_own_save_shows_no_warning_while_it_is_answered()
    {
        var answer = new TaskCompletionSource();
        var cut = Page(new StandIn(_world) { Answer = answer.Task });
        Press(cut, 5, "Edit");
        Type(cut, 5, "My own words");
        var warned = false;
        cut.OnAfterRender += (_, _) => warned |= cut.FindAll("form [role=status] .feedback-words").Count > 0;

        Row(cut, 5).QuerySelector("form")!.Submit();
        // Stored and told to every page, and not yet answered.
        Assert.NotEmpty(cut.FindAll("form.feedback-edit"));
        answer.SetResult();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("form.feedback-edit")));
        Assert.False(warned);
    }

    [Fact]
    public async Task A_list_that_fails_to_be_read_says_why_and_keeps_the_pieces_last_read()
    {
        var feedback = new StandIn(_world);
        var cut = Page(feedback);

        feedback.Problem = "The disk is gone.";
        await cut.InvokeAsync(() => Kept.DeleteAsync(6));

        cut.WaitForAssertion(() => Assert.Contains("The disk is gone.", cut.Find("[role=alert]").TextContent));
        Assert.Equal(["6", "5", "3", "2", "1"], Numbers(cut));
    }

    [Fact]
    public async Task A_copy_keeps_the_person_s_words_inside_their_own_block()
    {
        const string words = "# Not a heading\n````\n[a link](x)";
        await Kept.EditAsync(1, FeedbackKind.Friction, words);
        var cut = Page();

        Press(cut, 1, "Copy");

        var copied = (string)JSInterop.Invocations[Copy].Single().Arguments[0]!;
        Assert.Contains($"`````text\n{words}\n`````\n", copied);
    }

    // The scene's piece 6 has a marked area with three elements left out.
    [Fact]
    public void The_elements_an_area_left_out_are_counted_on_the_list_and_in_the_copy()
    {
        const string LeftOut = "3 more elements left out";
        var cut = Page();

        Assert.Contains(LeftOut, Row(cut, 6).TextContent);
        Press(cut, 6, "Copy");

        Assert.Contains(LeftOut, (string)JSInterop.Invocations[Copy].Single().Arguments[0]!);
    }

    [Fact]
    public void A_copy_the_browser_refuses_leaves_the_text_to_select()
    {
        JSInterop.SetupVoid(Copy, _ => true).SetException(new JSException("Not allowed"));
        var cut = Page();

        Press(cut, 1, "Copy");

        cut.WaitForAssertion(() => Assert.Contains("## Feedback 1", Row(cut, 1).QuerySelector("textarea[readonly]")!.GetAttribute("value")));
    }

    [Fact]
    public void Where_no_feedback_is_kept_there_is_no_link_and_the_address_still_opens()
    {
        Services.AddSingleton<ITaskFeed>(_world);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = Render<FeedbackPage>();

        Assert.Empty(cut.FindAll("li, button"));
        Assert.Empty(Render<Sidebar>().FindAll("a[href=feedback]"));
    }

    /// <summary>The scene's feedback, with a list that can be made to fail and an edit whose answer can be held back.</summary>
    private sealed class StandIn(IFeedback kept) : IFeedback
    {
        public string? Problem { get; set; }

        public Task Answer { get; init; } = Task.CompletedTask;

        public event Action? Changed
        {
            add => kept.Changed += value;
            remove => kept.Changed -= value;
        }

        public Task<FeedbackListing> ListAsync() =>
            Problem is null ? kept.ListAsync() : Task.FromResult(new FeedbackListing([], []) { Problem = Problem });

        public Task<CommandOutcome> GiveAsync(FeedbackKind kind, string words, FeedbackPlace place, string? repository, byte[]? picture) =>
            kept.GiveAsync(kind, words, place, repository, picture);

        public Task<FeedbackPicture?> PictureAsync(long number) => kept.PictureAsync(number);

        public Task<CommandOutcome> RemovePictureAsync(long number) => kept.RemovePictureAsync(number);

        public async Task<CommandOutcome> EditAsync(long number, FeedbackKind kind, string words)
        {
            var outcome = await kept.EditAsync(number, kind, words);
            await Answer;
            return outcome;
        }

        public Task<CommandOutcome> SetStateAsync(long number, FeedbackState state) => kept.SetStateAsync(number, state);

        public Task<CommandOutcome> DeleteAsync(long number) => kept.DeleteAsync(number);

        public Task<bool> NoneNamedAsync() => kept.NoneNamedAsync();
    }
}
