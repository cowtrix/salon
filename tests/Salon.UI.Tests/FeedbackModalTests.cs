using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class FeedbackModalTests : BunitContext
{
    private readonly RecordingFeedback _feedback = new();
    private readonly WorldSession _session = new();
    private readonly HeldDraft _draft = new();
    private readonly BunitJSModuleInterop _script;

    public FeedbackModalTests()
    {
        Services.AddSingleton(_session);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _script = JSInterop.SetupModule("./_content/Salon.UI/feedback.js");
        _script.Mode = JSRuntimeMode.Loose;
        _script.Setup<IJSStreamReference>("draft", _ => true).SetResult(_draft);
    }

    private IRenderedComponent<FeedbackModal> Open()
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        modal.Find("button.feedback").Click();
        return modal;
    }

    // As feedback.js tells the component of words that fit in one message.
    private static Task TypeAsync(IRenderedComponent<FeedbackModal> modal, string words) =>
        modal.InvokeAsync(() => modal.Instance.Typed(words, true, true));

    private static bool[] Kinds(IRenderedComponent<FeedbackModal> modal) =>
        [.. modal.FindAll("[role=dialog] input[type=radio]").Select(r => r.HasAttribute("checked"))];

    [Fact]
    public async Task A_refused_piece_stays_as_written_with_the_reason_and_only_a_stored_one_clears_it()
    {
        _feedback.Answer = new CommandOutcome(false, "The disk is full.");
        var modal = Open();
        modal.FindAll("input[type=radio]")[1].Change("on");
        await TypeAsync(modal, "A wider column");

        modal.Find("form").Submit();

        Assert.Equal("The disk is full.", modal.Find("[role=dialog] [role=alert]").TextContent);
        Assert.Equal([false, true], Kinds(modal));

        _feedback.Answer = new CommandOutcome(true, "");
        modal.Find("form").Submit();

        Assert.Equal((FeedbackKind.DesignIdea, "A wider column"), (_feedback.Given[^1].Kind, _feedback.Given[^1].Words));
        Assert.Empty(modal.FindAll("[role=dialog]"));
        modal.Find("button.feedback").Click();
        Assert.Equal("", modal.Find("textarea").GetAttribute("value") ?? "");
        Assert.Equal([true, false], Kinds(modal));
        Assert.Empty(modal.FindAll("[role=alert]"));
    }

    [Fact]
    public async Task A_piece_is_sent_with_the_page_s_path_and_query_and_the_open_repository()
    {
        _session.Show(new WorldView([new WorldNode { Id = "demo", Kind = NodeKind.Repository, Label = "demo" }], []));
        Services.GetRequiredService<NavigationManager>().NavigateTo("plane?at=demo%2F%40desk");
        var modal = Open();
        await TypeAsync(modal, "From here");

        modal.Find("form").Submit();

        var given = Assert.Single(_feedback.Given);
        Assert.Equal(("/plane?at=demo%2F%40desk", "demo"), (given.Place.Address, given.Repository));
    }

    private static FeedbackPlace Read(string address) => new()
    {
        Address = address,
        Selection = "a private line",
        Focus = new FeedbackElement { Tag = "textarea", Label = "Notes" },
        BarPanel = true,
    };

    // As feedback.js writes it in the browser.
    private static string Stored(string kind, string words, FeedbackPlace place) =>
        JsonSerializer.Serialize(new { kind, words, place }, JsonSerializerOptions.Web);

    // Opens as the key does, with this draft in the browser.
    private Task OpenByKeyAsync(IRenderedComponent<FeedbackModal> modal, FeedbackPlace read, string draft = "null")
    {
        _draft.Json = draft;
        return modal.InvokeAsync(() => modal.Instance.OpenByKey(read));
    }

    private static IElement Button(IRenderedComponent<FeedbackModal> modal, string says) =>
        modal.FindAll("[role=dialog] button").Single(b => b.TextContent.Trim() == says);

    private static bool Offers(IRenderedComponent<FeedbackModal> modal, string says) =>
        modal.FindAll("[role=dialog] button").Any(b => b.TextContent.Trim() == says);

    // The place the dialog draws as listed, and the one it draws as read, which feedback.js goes by.
    private static (FeedbackPlace? Listed, FeedbackPlace? Read) Told(IRenderedComponent<FeedbackModal> modal)
    {
        FeedbackPlace? Drawn(string name) => JsonSerializer.Deserialize<FeedbackPlace>(modal.Find("form").GetAttribute(name)!, JsonSerializerOptions.Web);
        return (Drawn("data-place"), Drawn("data-read"));
    }

    // What feedback.js drops the draft on, when it changes.
    private static string? Dropped(IRenderedComponent<FeedbackModal> modal) => modal.Find("button.feedback").GetAttribute("data-dropped");

    [Fact]
    public async Task What_the_person_removes_is_listed_no_longer_and_is_not_sent()
    {
        _script.Setup<FeedbackPlace?>("taken", _ => true).SetResult(Read("/plane"));
        var modal = Open();
        await TypeAsync(modal, "Slow here");
        Assert.Contains("a private line", modal.Find("[role=dialog] ul").TextContent);

        modal.Find("[aria-label='Remove selected text']").Click();
        modal.Find("[aria-label='Remove address']").Click();

        Assert.DoesNotContain("a private line", modal.Find("[role=dialog] ul").TextContent);
        modal.Find("form").Submit();
        Assert.Equal(Read("/plane") with { Address = null, Selection = null }, Assert.Single(_feedback.Given).Place);
    }

    // feedback.js drops from the drafted place what a press names, so a wrong name leaves a removed item in the draft.
    [Fact]
    public async Task What_a_press_names_to_feedback_js_is_what_the_component_removes()
    {
        var full = Read("/all") with
        {
            Node = "demo",
            Pointer = new FeedbackElement { Tag = "button" },
            Tip = "Run again",
            ByButton = true,
            MachinePanel = true,
            Drawer = true,
            Dialog = new FeedbackElement { Tag = "div" },
            Plane = new FeedbackPlaneView { X = 1 },
            ColumnScroll = 3,
            Window = new FeedbackWindow { Width = 4, Height = 5 },
            Scheme = "dark",
        };
        var area = new FeedbackArea { Elements = [new FeedbackElement { Tag = "h2", Key = "m-0" }, new FeedbackElement { Tag = "p", Key = "m-1" }], LeftOut = 1 };
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        await OpenByKeyAsync(modal, full, Stored("Friction", "", full with { Area = area }));
        var held = JsonSerializer.SerializeToNode(full with { Area = area }, JsonSerializerOptions.Web)!.AsObject();
        Assert.Contains("1 more element left out", modal.Find("[role=dialog]").TextContent);

        while (modal.FindAll("[role=dialog] li button").FirstOrDefault() is { } remove)
        {
            // As feedback.js does it: an element of the area is named by its key, and the last takes the area.
            var what = remove.GetAttribute("data-change")!;
            if (what.StartsWith("area:", StringComparison.Ordinal))
            {
                var elements = held["area"]!["elements"]!.AsArray();
                elements.Remove(elements.Single(e => "area:" + (string?)e!["key"] == what));
                held["area"] = elements.Count > 0 ? held["area"]!.DeepClone() : null;
            }
            else
            {
                held[what] = null;
            }

            remove.Click();
        }

        await TypeAsync(modal, "Nothing recorded");
        modal.Find("form").Submit();
        var sent = Assert.Single(_feedback.Given).Place;
        Assert.Equal(sent, held.Deserialize<FeedbackPlace>(JsonSerializerOptions.Web));
        Assert.Equal(new FeedbackPlace(), sent);
    }

    // A removal done again after a lost connection, and one noted before a second marking, must find that element or none.
    [Fact]
    public async Task A_removal_handed_over_twice_takes_one_element_and_none_of_an_area_marked_since()
    {
        static FeedbackArea Area(string marking) => new()
        {
            Elements = [new FeedbackElement { Tag = "h2", Key = marking + "-0" }, new FeedbackElement { Tag = "p", Key = marking + "-1" }],
        };
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        await OpenByKeyAsync(modal, Read("/second"), Stored("Friction", "Slow here", Read("/first") with { Area = Area("m") }));

        modal.Find("[data-changes]").Input("area:m-0");
        modal.Find("[data-changes]").Input("area:m-0 here");
        Assert.Single(modal.FindAll("[data-change^=area]"));

        var handed = JsonSerializer.Serialize(Area("n"), JsonSerializerOptions.Web);
        modal.Find("[data-area]").Change("=" + handed[..9]);
        modal.Find("[data-area]").Change("+" + handed[9..]);
        modal.Find("[data-area]").Change("!");
        modal.Find("[data-changes]").Input("area:m-0 here area:m-1");

        modal.Find("form").Submit();
        var sent = Assert.Single(_feedback.Given).Place!;
        Assert.Equal((2, "/second"), (sent.Area!.Elements.Count, sent.Address));
    }

    // The server did not hear the presses: after the return it is handed what feedback.js noted of them.
    [Theory]
    [InlineData("selection", "/first", null)]
    [InlineData("here", "/second", "a private line")]
    [InlineData("here selection", "/second", null)]
    public async Task A_press_handed_over_after_a_lost_connection_is_done_to_what_is_listed_and_sent(string noted, string address, string? selection)
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        await OpenByKeyAsync(modal, Read("/second"), Stored("Friction", "Slow here", Read("/first")));

        modal.Find("[data-changes]").Input(noted);

        Assert.Equal(selection is not null, modal.Find("[role=dialog] ul").TextContent.Contains("a private line"));
        modal.Find("form").Submit();
        Assert.Equal(Read(address) with { Selection = selection }, Assert.Single(_feedback.Given).Place);
    }

    [Fact]
    public async Task Where_the_draft_cannot_be_had_the_dialog_does_not_open_until_it_can()
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        var draft = Stored("Friction", "In the browser", Read("/first"));
        _draft.Fails = new JSException("No stream.");

        await OpenByKeyAsync(modal, Read("/second"), draft);
        Assert.Empty(modal.FindAll("[role=dialog]"));
        Assert.Contains("not opened", Says(modal).Label);

        _draft.Fails = null;
        await OpenByKeyAsync(modal, Read("/second"), draft);
        Assert.Equal("In the browser", modal.Find("textarea").GetAttribute("value"));
        Assert.DoesNotContain("not opened", Says(modal).Label);
    }

    // What the button is called and what its tip says.
    private static (string Label, string Tip) Says(IRenderedComponent<FeedbackModal> modal)
    {
        var button = modal.Find("button.feedback");
        return (button.GetAttribute("aria-label")!, button.GetAttribute("data-tip")!);
    }

    // As where the browser holds a file of another build beside this one's.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_press_where_the_script_does_not_load_says_to_reload(bool pressedWhileLoading)
    {
        var script = new UnloadedScript();
        Services.AddSingleton<IJSRuntime>(script);
        var failure = new JSException("Failed to fetch dynamically imported module.");
        if (!pressedWhileLoading)
        {
            script.Import.SetException(failure);
        }

        var modal = Open();
        if (pressedWhileLoading)
        {
            Assert.DoesNotContain("not opened", Says(modal).Label);
            script.Import.SetException(failure);
        }

        modal.WaitForAssertion(() => Assert.Contains("not opened", Says(modal).Label));
        Assert.Contains("Reload the page", Says(modal).Tip);
        Assert.Empty(modal.FindAll("[role=dialog]"));
    }

    [Theory]
    [InlineData(typeof(JSDisconnectedException))]
    [InlineData(typeof(TaskCanceledException))]
    // What Blazor Server throws while the browser is away and its session is still held.
    [InlineData(typeof(InvalidOperationException))]
    public void A_press_the_connection_fails_marks_nothing(Type lost)
    {
        _draft.Fails = lost == typeof(JSDisconnectedException) ? new JSDisconnectedException("gone") : (Exception)Activator.CreateInstance(lost)!;

        var modal = Open();

        Assert.Empty(modal.FindAll("[role=dialog]"));
        Assert.DoesNotContain("not opened", Says(modal).Label);
    }

    [Fact]
    public async Task An_opening_given_up_after_a_lost_connection_is_asked_for_anew()
    {
        var arrives = new TaskCompletionSource();
        _draft.Waits = arrives.Task;
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        var first = OpenByKeyAsync(modal, Read("/first"), Stored("Friction", "Old answer", Read("/first")));
        _draft.Waits = null;

        // As lost.js raises it on the box drawn while an opening waits.
        modal.Find("[data-opening]").Input("");
        await OpenByKeyAsync(modal, Read("/second"), Stored("Friction", "Slow here", Read("/second")));
        arrives.SetResult();
        await first;

        Assert.Equal("Slow here", modal.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public async Task A_second_opening_does_not_open_without_the_draft_the_first_is_waiting_for()
    {
        var arrives = new TaskCompletionSource();
        _draft.Waits = arrives.Task;
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        var first = OpenByKeyAsync(modal, Read("/first"), Stored("Friction", "Slow here", Read("/first")));
        _draft.Waits = null;

        await modal.InvokeAsync(() => modal.Instance.OpenByKey(Read("/second")));
        modal.Find("button.feedback").Click();
        Assert.Empty(modal.FindAll("[role=dialog]"));

        arrives.SetResult();
        await first;

        modal.WaitForAssertion(() => Assert.Equal("Slow here", modal.Find("textarea").GetAttribute("value")));
    }

    [Fact]
    public async Task An_opening_closed_with_nothing_written_leaves_no_place_for_the_next()
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        await OpenByKeyAsync(modal, Read("/first"));
        modal.Find("[aria-label='Remove focus']").Click();
        Button(modal, "Cancel").Click();

        await OpenByKeyAsync(modal, Read("/second"));
        Assert.False(Offers(modal, "Use this place"));
        Assert.False(Offers(modal, "Discard draft"));
        await TypeAsync(modal, "Again");
        modal.Find("form").Submit();

        Assert.Equal(Read("/second"), Assert.Single(_feedback.Given).Place);
    }

    [Fact]
    public async Task A_draft_opens_with_the_place_it_began_with_until_the_person_takes_this_one()
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        var first = Read("/first") with { Selection = null };

        await OpenByKeyAsync(modal, Read("/second"), Stored("DesignIdea", "A wider column", first));

        Assert.Equal("A wider column", modal.Find("textarea").GetAttribute("value"));
        Assert.Equal([false, true], Kinds(modal));
        Assert.Contains("/first", modal.Find("[role=dialog] ul").TextContent);
        Assert.DoesNotContain("a private line", modal.Find("[role=dialog] ul").TextContent);
        Assert.Equal((first, Read("/second")), Told(modal));

        Button(modal, "Use this place").Click();

        modal.Find("form").Submit();
        Assert.Equal(Read("/second"), Assert.Single(_feedback.Given).Place);
    }

    [Fact]
    public async Task A_draft_is_discarded_only_once_the_person_says_so_again()
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        await OpenByKeyAsync(modal, Read("/second"), Stored("DesignIdea", "Old words", Read("/first")));

        Button(modal, "Discard draft").Click();

        JSInterop.VerifyFocusAsyncInvoke(calledTimes: 2).Last().Arguments[0].ShouldBeElementReferenceTo(Button(modal, "Keep draft"));
        Button(modal, "Keep draft").Click();
        Assert.Equal("Old words", modal.Find("textarea").GetAttribute("value"));
        var before = Dropped(modal);

        Button(modal, "Discard draft").Click();
        Button(modal, "Discard").Click();

        Assert.NotEqual(before, Dropped(modal));
        Assert.Equal("", modal.Find("textarea").GetAttribute("value") ?? "");
        Assert.Equal([true, false], Kinds(modal));
        Assert.Contains("/second", modal.Find("[role=dialog] ul").TextContent);
        Assert.False(Offers(modal, "Use this place"));
        Assert.False(Offers(modal, "Discard draft"));
    }

    [Fact]
    public async Task The_draft_is_dropped_only_when_the_piece_is_stored_also_after_the_dialog_was_closed()
    {
        var answer = new TaskCompletionSource<CommandOutcome>();
        _feedback.Waits = answer.Task;
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));
        var before = Dropped(modal);
        await OpenByKeyAsync(modal, Read("/first"));
        await TypeAsync(modal, "Slow here");
        modal.Find("form").Submit();
        Button(modal, "Cancel").Click();
        answer.SetResult(new CommandOutcome(false, "The disk is full."));
        modal.WaitForAssertion(() => Assert.Contains("not sent", modal.Find("button.feedback").GetAttribute("aria-label")));
        Assert.Equal(before, Dropped(modal));

        answer = new TaskCompletionSource<CommandOutcome>();
        _feedback.Waits = answer.Task;
        await OpenByKeyAsync(modal, Read("/first"), Stored("Friction", "Slow here", Read("/first")));
        modal.Find("form").Submit();
        Button(modal, "Cancel").Click();
        answer.SetResult(new CommandOutcome(true, ""));

        modal.WaitForAssertion(() => Assert.NotEqual(before, Dropped(modal)));
    }

    // Storage may hold what another build, or a hand, put there.
    [Theory]
    [InlineData("5")]
    [InlineData("""{"kind":"Praise","words":"w","place":{}}""")]
    [InlineData("""{"kind":"Friction","words":"w","place":{"columnScroll":"far"}}""")]
    [InlineData("""{"kind":"Friction","place":{}}""")]
    public async Task What_cannot_be_read_as_a_draft_opens_the_dialog_as_a_first_time(string stored)
    {
        var modal = Render<FeedbackModal>(parameters => parameters.Add(m => m.Feedback, _feedback));

        await OpenByKeyAsync(modal, Read("/here"), stored);

        Assert.Equal("", modal.Find("textarea").GetAttribute("value") ?? "");
        Assert.False(Offers(modal, "Discard draft"));
        await TypeAsync(modal, "Still sends");
        modal.Find("form").Submit();
        Assert.Equal(Read("/here"), Assert.Single(_feedback.Given).Place);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task A_picture_that_does_not_arrive_whole_is_not_sent_without(int missing)
    {
        var picture = new HeldDraft { Json = "picture", Missing = missing };
        _script.Setup<bool>("pictured", _ => true).SetResult(true);
        _script.Setup<IJSStreamReference>("attached", _ => true).SetResult(picture);
        var modal = Open();
        await TypeAsync(modal, "See this");
        // As feedback.js notes a picture attached.
        modal.Find("[data-pictured]").Input("1");

        modal.Find("form").Submit();

        if (missing == 0)
        {
            Assert.Equal(Encoding.UTF8.GetBytes("picture"), Assert.Single(_feedback.Pictures));
            return;
        }

        Assert.Empty(_feedback.Given);
        modal.WaitForAssertion(() => Assert.Contains("nothing was sent", modal.Find("[role=dialog] [role=alert]").TextContent));
    }

    private static bool SaysItStays(IRenderedComponent<FeedbackModal> modal) =>
        modal.Find("[role=dialog] .modal-foot").TextContent.Contains("Stays on this machine");

    // The repository is named at the command line while the page is up.
    [Fact]
    public void The_dialog_says_the_feedback_stays_here_only_where_no_repository_is_named_asking_at_each_opening()
    {
        _feedback.NoneNamed = Task.FromResult(true);
        var modal = Open();
        Assert.True(SaysItStays(modal));
        Button(modal, "Cancel").Click();

        _feedback.NoneNamed = Task.FromResult(false);
        modal.Find("button.feedback").Click();

        Assert.False(SaysItStays(modal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_dialog_opens_before_it_is_known_whether_a_repository_is_named_and_sends_if_that_fails(bool fails)
    {
        var answer = new TaskCompletionSource<bool>();
        _feedback.NoneNamed = answer.Task;
        var modal = Open();
        await TypeAsync(modal, "Slow here");
        Assert.False(SaysItStays(modal));

        if (fails)
        {
            answer.SetException(new IOException("The disk is gone."));
        }
        else
        {
            answer.SetResult(true);
        }

        modal.WaitForAssertion(() => Assert.Equal(!fails, SaysItStays(modal)));
        modal.Find("form").Submit();
        Assert.Equal("Slow here", Assert.Single(_feedback.Given).Words);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_header_offers_feedback_only_where_the_page_is_given_somewhere_to_keep_it(bool kept)
    {
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed());
        if (kept)
        {
            Services.AddSingleton<IFeedback>(_feedback);
        }

        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));

        Assert.Equal(kept ? 1 : 0, layout.FindAll("header.top button.feedback").Count);
    }

    // A browser whose import of feedback.js ends only when the test says how. bUnit's own lets no import fail.
    private sealed class UnloadedScript : IJSRuntime
    {
        public TaskCompletionSource<IJSObjectReference> Import { get; } = new();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => new((Task<TValue>)(object)Import.Task);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }

    // Stands for the stream feedback.js answers a call for the draft with.
    private sealed class HeldDraft : IJSStreamReference
    {
        public string Json { get; set; } = "null";

        /// <summary>What reading it throws, where a test sets one.</summary>
        public Exception? Fails { get; set; }

        /// <summary>What a reading waits for, where a test sets one.</summary>
        public Task? Waits { get; set; }

        /// <summary>How many bytes short of its length the stream ends.</summary>
        public int Missing { get; set; }

        public long Length => Encoding.UTF8.GetByteCount(Json) + Missing;

        public async ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            var (json, waits) = (Json, Waits);
            if (waits is not null)
            {
                await waits;
            }

            return Fails is null ? new MemoryStream(Encoding.UTF8.GetBytes(json)) : throw Fails;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class RecordingFeedback : IFeedback
    {
        public List<(FeedbackKind Kind, string Words, FeedbackPlace Place, string? Repository)> Given { get; } = [];

        public CommandOutcome Answer { get; set; } = new(true, "");

        /// <summary>An answer that is still to come, where a test sets one.</summary>
        public Task<CommandOutcome>? Waits { get; set; }

        public event Action? Changed
        {
            add { }
            remove { }
        }

        /// <summary>The answer to whether no repository is named to read feedback.</summary>
        public Task<bool> NoneNamed { get; set; } = Task.FromResult(false);

        public Task<bool> NoneNamedAsync() => NoneNamed;

        public Task<FeedbackListing> ListAsync() => throw new NotSupportedException();

        public Task<CommandOutcome> EditAsync(long number, FeedbackKind kind, string words) => throw new NotSupportedException();

        public Task<CommandOutcome> SetStateAsync(long number, FeedbackState state) => throw new NotSupportedException();

        public Task<CommandOutcome> DeleteAsync(long number) => throw new NotSupportedException();

        public List<byte[]?> Pictures { get; } = [];

        public Task<FeedbackPicture?> PictureAsync(long number) => throw new NotSupportedException();

        public Task<CommandOutcome> RemovePictureAsync(long number) => throw new NotSupportedException();

        public Task<CommandOutcome> GiveAsync(FeedbackKind kind, string words, FeedbackPlace place, string? repository, byte[]? picture)
        {
            Pictures.Add(picture);
            Given.Add((kind, words, place, repository));
            return Waits ?? Task.FromResult(Answer);
        }
    }
}
