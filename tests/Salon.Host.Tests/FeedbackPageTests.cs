using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host.Tests;

public sealed class FeedbackPageTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 9, 30, 0, TimeSpan.Zero);

    private readonly DataFolder _data = new();
    private readonly FeedbackStore _store;
    private readonly PageFeedback _seam;

    public FeedbackPageTests()
    {
        _store = new FeedbackStore(_data.Path, new Zoned());
        _seam = new PageFeedback(_store, new PageBuild("1.2.3"));
    }

    public void Dispose() => _data.Dispose();

    [Fact]
    public async Task A_piece_sent_from_the_page_is_kept_with_the_server_s_time_and_offset_the_version_and_where_it_was_given()
    {
        var place = new FeedbackPlace
        {
            Address = "/plane?at=demo",
            Focus = new FeedbackElement { Tag = "textarea", Label = "Notes" },
            BarPanel = true,
            Plane = new FeedbackPlaneView { X = 12, Y = -30, Scale = 0.5 },
            Window = new FeedbackWindow { Width = 800, Height = 600 },
        };

        var outcome = await _seam.GiveAsync(FeedbackKind.DesignIdea, "A wider column", place, "demo");

        Assert.True(outcome.Done, outcome.Message);
        var piece = Assert.Single(_store.List());
        Assert.Equal((FeedbackKind.DesignIdea, "A wider column", "1.2.3", "demo"), (piece.Kind, piece.Words, piece.Version, piece.Repository));
        Assert.Equal(place, piece.Place);
        Assert.Equal((Now, TimeSpan.FromHours(2)), (piece.At, piece.At.Offset));
    }

    [Fact]
    public async Task A_text_longer_than_its_bound_is_cut_whatever_the_page_sent()
    {
        var long_ = new string('x', 100_000);
        var place = new FeedbackPlace { Selection = long_, Pointer = new FeedbackElement { Label = long_ } };

        await _seam.GiveAsync(FeedbackKind.Friction, "Slow", place, null);

        var kept = Assert.Single(_store.List()).Place!;
        Assert.Equal((FeedbackRules.LongPlaceText, FeedbackRules.ShortPlaceText), (kept.Selection!.Length, kept.Pointer!.Label!.Length));
    }

    [Fact]
    public async Task A_piece_that_is_refused_says_why_and_is_not_kept()
    {
        var outcome = await _seam.GiveAsync(FeedbackKind.Friction, "  \n ", new FeedbackPlace(), null);

        Assert.False(outcome.Done);
        Assert.Contains("empty", outcome.Message);
        Assert.Empty(_store.List());
    }

    [Fact]
    public async Task A_paired_device_gives_feedback_into_the_machine_s_store()
    {
        var page = PairedPage.Limit(new OptionalParts(feedback: _seam), Recorder.Of<ITaskFeed>([]));

        var outcome = await page.Feedback!.GiveAsync(FeedbackKind.Friction, "From the phone", new FeedbackPlace { Address = "/list" }, null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("From the phone", Assert.Single(_store.List()).Words);
    }

    [Fact]
    public async Task A_paired_device_edits_takes_up_and_deletes_in_the_machine_s_store()
    {
        var number = _store.Add(new FeedbackDraft(FeedbackKind.Friction, "Slow", "1.2.3")).Number;
        var page = PairedPage.Limit(new OptionalParts(feedback: _seam), Recorder.Of<ITaskFeed>([])).Feedback!;

        var edited = await page.EditAsync(number, FeedbackKind.DesignIdea, "Faster");
        var taken = await page.SetStateAsync(number, FeedbackState.TakenUp("SAL-TK-7"));

        Assert.True(edited.Done && taken.Done, edited.Message + taken.Message);
        var piece = Assert.Single((await page.ListAsync()).Pieces);
        Assert.Equal(piece, Assert.Single(_store.List()));
        Assert.Equal((FeedbackKind.DesignIdea, "Faster", FeedbackState.TakenUp("SAL-TK-7")), (piece.Kind, piece.Words, piece.State));

        var deleted = await page.DeleteAsync(number);

        Assert.True(deleted.Done, deleted.Message);
        Assert.Empty(_store.List());
    }

    [Fact]
    public async Task A_move_the_store_refuses_is_an_answer_that_says_why()
    {
        var outcome = await _seam.EditAsync(7, FeedbackKind.Friction, "Gone");

        Assert.False(outcome.Done);
        Assert.Contains("7", outcome.Message);
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_says_why()
    {
        // A folder where the lock file belongs cannot be opened as one.
        Directory.CreateDirectory(Path.Combine(_data.Path, FeedbackStore.FolderName, FeedbackStore.LockFileName));

        var listing = await _seam.ListAsync();

        Assert.Contains("could not be read", listing.Problem);
    }

    private sealed class Zoned : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;

        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("two", TimeSpan.FromHours(2), "two", "two");
    }
}
