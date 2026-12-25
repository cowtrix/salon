using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.Components;

namespace Salon.UI.Tests;

/// <summary>Folders a test lays out by hand. A path it was not given cannot be listed.</summary>
internal sealed class FakeFolders : IFolders
{
    public const string Top = "";
    public const string Drive = @"C:\";
    public const string Home = @"C:\me";
    public const string Code = @"C:\me\code";
    public const string Salon = @"C:\me\code\salon";

    public List<string?> Asked { get; } = [];

    public Dictionary<string, FolderListing> At { get; } = new()
    {
        [Top] = new(Top, null, [new(Drive, Drive, false, false)]),
        [Drive] = new(Drive, Top, [new("me", Home, false, false)]),
        [Home] = new(Home, Drive, [new("code", Code, false, false), new(Samples.Markup, @"C:\me\odd", false, false)]),
        [Code] = new(Code, Home, [new("demo", FakeFeed.DemoPath, true, true), new("notes", @"C:\me\code\notes", false, false), new("salon", Salon, true, false)]),
        [Salon] = new(Salon, Code, [], Repository: true),
    };

    /// <summary>When set, a listing does not arrive until the test completes it.</summary>
    public TaskCompletionSource<FolderListing>? Pending { get; set; }

    public Task<FolderListing> ListAsync(string? path)
    {
        Asked.Add(path);
        return Pending?.Task ?? Task.FromResult(At.GetValueOrDefault(path ?? Home) ?? new FolderListing(path!, null, [], Problem: $"No folder {path} {Samples.Markup}"));
    }
}


public class FolderPickerTests : BunitContext
{
    private const string Remembered = "salon.folder.repository";
    private const string Nowhere = @"Z:\nowhere";

    private readonly FakeCommands _commands = new();
    private readonly FakeFolders _folders = new();

    public FolderPickerTests()
    {
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<IFolders>(_folders);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void LastUsedAt(string path) => JSInterop.Setup<string?>("localStorage.getItem", Remembered).SetResult(path);

    /// <summary>The dialog, opened where it was last used, or at home when that is nowhere.</summary>
    private IRenderedComponent<AddRepository> Open(string? lastUsedAt = null)
    {
        if (lastUsedAt is not null)
        {
            LastUsedAt(lastUsedAt);
        }

        var picker = Render<AddRepository>();
        picker.Find("button").Click();
        picker.WaitForAssertion(() => Assert.NotEmpty(_folders.Asked));
        return picker;
    }

    private static string Box(IRenderedComponent<AddRepository> picker) => picker.Find("input.path").GetAttribute("value") ?? "";

    private static string[] Names(IRenderedComponent<AddRepository> picker) => [.. picker.FindAll(".folder-list .folder .name").Select(b => b.TextContent)];

    private static AngleSharp.Dom.IElement Add(IRenderedComponent<AddRepository> picker) => picker.Find(".modal-foot button.primary");

    private static string Hint(IRenderedComponent<AddRepository> picker) => picker.Find(".modal-foot .hint").TextContent;

    private static void Folder(IRenderedComponent<AddRepository> picker, string name) =>
        picker.FindAll(".folder-list .folder").Single(b => b.QuerySelector(".name")!.TextContent == name).Click();

    private static void Type(IRenderedComponent<AddRepository> picker, string path)
    {
        picker.Find("input.path").Change(path);
        picker.Find("form.path-bar").Submit();
    }

    private IEnumerable<IReadOnlyList<object?>> Kept => JSInterop.Invocations.Where(i => i.Identifier == "localStorage.setItem").Select(i => i.Arguments);

    [Fact]
    public void Nothing_is_listed_until_the_dialog_is_opened()
    {
        var picker = Render<AddRepository>();

        Assert.Empty(_folders.Asked);
        Assert.Empty(picker.FindAll("[role=dialog]"));
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void With_no_place_remembered_it_opens_at_the_home_folder()
    {
        var picker = Open();

        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));
        Assert.Equal([null], _folders.Asked);
        Assert.Equal(["code", Samples.Markup], Names(picker));
        // A screen reader names the dialog from this.
        Assert.Equal(picker.Find("[role=dialog] h2").TextContent, picker.Find("[role=dialog]").GetAttribute("aria-label"));
        Assert.Equal([Remembered], JSInterop.Invocations.Single(i => i.Identifier == "localStorage.getItem").Arguments);
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData("Cancel")]
    [InlineData("backdrop")]
    public void A_closed_picker_gives_the_focus_back_to_the_button_that_opened_it(string how)
    {
        var picker = Render<AddRepository>();
        // Read now: bUnit keeps an element's reference only until the next render.
        var button = picker.Find("button").GetAttribute("blazor:elementreference");
        picker.Find("button").Click();

        switch (how)
        {
            case "Escape":
                picker.Find(".modal-backdrop").KeyDown("Escape");
                break;
            case "Cancel":
                picker.FindAll(".modal-foot button")[0].Click();
                break;
            default:
                picker.Find(".modal-backdrop").Click();
                break;
        }

        picker.WaitForAssertion(() => Assert.Equal(
            button,
            ((Microsoft.AspNetCore.Components.ElementReference)JSInterop.Invocations.Last(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]!).Id));
    }

    [Fact]
    public void It_opens_at_the_place_it_was_last_used()
    {
        var picker = Open(FakeFolders.Code);

        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Code, Box(picker)));
        Assert.Equal([FakeFolders.Code], _folders.Asked);
        Assert.Equal(["demo", "notes", "salon"], Names(picker));
    }

    [Fact]
    public void A_remembered_place_that_cannot_be_listed_gives_way_to_the_home_folder_and_is_not_complained_of()
    {
        var picker = Open(Nowhere);

        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));
        Assert.Equal([Nowhere, null], _folders.Asked);
        Assert.Empty(picker.FindAll(".banner"));
    }

    [Fact]
    public void A_browser_that_keeps_nothing_opens_the_home_folder()
    {
        JSInterop.Setup<string?>("localStorage.getItem", Remembered).SetException(new Microsoft.JSInterop.JSException("no storage"));

        var picker = Open();

        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));
        Assert.Equal([null], _folders.Asked);
    }

    [Fact]
    public void A_folder_with_none_inside_says_so()
    {
        var picker = Open(FakeFolders.Salon);

        picker.WaitForAssertion(() => Assert.Single(picker.FindAll(".folder-list .none")));
        Assert.Empty(Names(picker));

        picker.Find("button.up").Click();

        Assert.Empty(picker.FindAll(".folder-list .none"));
    }

    [Fact]
    public void Back_returns_through_the_folders_shown_before_and_is_off_when_there_are_none()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.True(picker.Find("button.back").HasAttribute("disabled")));
        Folder(picker, "code");
        Folder(picker, "salon");
        Assert.False(picker.Find("button.back").HasAttribute("disabled"));

        picker.Find("button.back").Click();

        Assert.Equal(FakeFolders.Code, Box(picker));
        Assert.Equal(["demo", "notes", "salon"], Names(picker));

        picker.Find("button.back").Click();

        Assert.Equal(FakeFolders.Home, Box(picker));
        Assert.Equal([null, FakeFolders.Code, FakeFolders.Salon, FakeFolders.Code, FakeFolders.Home], _folders.Asked);
        Assert.True(picker.Find("button.back").HasAttribute("disabled"));
    }

    [Fact]
    public void Listing_the_folder_already_shown_adds_nothing_to_go_back_to()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));

        Type(picker, FakeFolders.Home);

        Assert.Equal([null, FakeFolders.Home], _folders.Asked);
        Assert.True(picker.Find("button.back").HasAttribute("disabled"));
    }

    [Fact]
    public void Up_lists_the_parent_until_the_top_which_has_nothing_above_it()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.False(picker.Find("button.up").HasAttribute("disabled")));

        picker.Find("button.up").Click();

        Assert.Equal(FakeFolders.Drive, Box(picker));
        Assert.Equal(["me"], Names(picker));

        picker.Find("button.up").Click();

        Assert.Equal(FakeFolders.Top, _folders.Asked[^1]);
        Assert.Equal("", Box(picker));
        Assert.Equal([FakeFolders.Drive], Names(picker));
        Assert.True(picker.Find("button.up").HasAttribute("disabled"));
        Assert.True(Add(picker).HasAttribute("disabled"));

        picker.Find("button.back").Click();

        Assert.Equal(FakeFolders.Drive, Box(picker));
    }

    [Fact]
    public void A_path_typed_in_the_bar_is_listed_without_the_space_around_it()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));

        Type(picker, $"  {FakeFolders.Code} ");

        Assert.Equal([null, FakeFolders.Code], _folders.Asked);
        Assert.Equal(FakeFolders.Code, Box(picker));
        Assert.Equal(["demo", "notes", "salon"], Names(picker));

        picker.Find("button.back").Click();

        Assert.Equal(FakeFolders.Home, Box(picker));
    }

    [Fact]
    public void A_listing_that_fails_says_why_as_text_and_the_last_one_stays()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));

        Folder(picker, Samples.Markup);

        Assert.Equal([null, @"C:\me\odd"], _folders.Asked);
        Assert.Equal($@"No folder C:\me\odd {Samples.Markup}", picker.Find("[role=dialog] .banner.failed").TextContent);
        Assert.Equal(FakeFolders.Home, Box(picker));
        Assert.Equal(["code", Samples.Markup], Names(picker));
        Assert.True(picker.Find("button.back").HasAttribute("disabled"));
        Assert.Empty(picker.FindAll("script"));
        Assert.Empty(picker.FindAll("[role=dialog] b"));

        Folder(picker, "code");

        Assert.Empty(picker.FindAll(".banner"));
        Assert.Equal(FakeFolders.Code, Box(picker));
    }

    [Fact]
    public void A_typed_path_that_cannot_be_listed_stays_in_the_bar_over_the_last_listing()
    {
        var picker = Open();
        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, Box(picker)));

        Type(picker, Nowhere);

        Assert.StartsWith($"No folder {Nowhere}", picker.Find(".banner.failed").TextContent);
        Assert.Equal(Nowhere, Box(picker));
        Assert.Equal(["code", Samples.Markup], Names(picker));
    }

    [Fact]
    public void A_repository_is_tagged_git_and_one_already_added_says_so()
    {
        var picker = Open(FakeFolders.Code);

        picker.WaitForAssertion(() => Assert.Equal(3, picker.FindAll(".folder-list li").Count));
        var tags = picker.FindAll(".folder-list li").Select(row => row.QuerySelectorAll(".tag").Select(t => (t.TextContent, t.ClassName)).ToArray());
        Assert.Equal([[("Added", "tag")], [], [("git", "tag git")]], tags);
    }

    [Fact]
    public void Only_a_git_repository_not_yet_added_can_be_added()
    {
        _folders.At[FakeFeed.DemoPath] = new(FakeFeed.DemoPath, FakeFolders.Code, [], Repository: true, Listed: true);
        var picker = Open();
        picker.WaitForAssertion(() => Assert.True(Add(picker).HasAttribute("disabled")));
        var none = Hint(picker);

        Folder(picker, "code");
        Folder(picker, "salon");

        var may = Hint(picker);
        Assert.False(Add(picker).HasAttribute("disabled"));

        picker.Find("button.back").Click();
        Folder(picker, "demo");

        // The hint beside the button says why it can or cannot be pressed, differently in each case.
        Assert.Equal(3, new[] { none, may, Hint(picker) }.Distinct().Count());
        Assert.True(Add(picker).HasAttribute("disabled"));
        Assert.Empty(_commands.Added);
    }

    [Fact]
    public void Adding_sends_the_folder_shown_once_closes_the_dialog_and_remembers_the_folder_that_holds_it()
    {
        var picker = Open(FakeFolders.Salon);
        picker.WaitForAssertion(() => Assert.False(Add(picker).HasAttribute("disabled")));

        Add(picker).Click();

        Assert.Equal([FakeFolders.Salon], _commands.Added);
        Assert.Empty(picker.FindAll("[role=dialog]"));
        Assert.Equal([[Remembered, FakeFolders.Code]], Kept);
    }

    [Fact]
    public void A_repository_with_no_folder_above_it_is_itself_the_place_remembered()
    {
        _folders.At[FakeFolders.Drive] = new(FakeFolders.Drive, FakeFolders.Top, [], Repository: true);
        var picker = Open(FakeFolders.Drive);
        picker.WaitForAssertion(() => Assert.False(Add(picker).HasAttribute("disabled")));

        Add(picker).Click();

        Assert.Equal([[Remembered, FakeFolders.Drive]], Kept);
    }

    [Fact]
    public void An_add_that_is_refused_says_why_as_text_and_the_dialog_stays_open()
    {
        _commands.Answer = new CommandOutcome(false, Samples.Markup);
        var picker = Open(FakeFolders.Salon);
        picker.WaitForAssertion(() => Assert.False(Add(picker).HasAttribute("disabled")));

        Add(picker).Click();

        Assert.Equal(Samples.Markup, picker.Find("[role=dialog] .banner.failed").TextContent);
        Assert.Empty(picker.FindAll("script"));
        Assert.Equal(FakeFolders.Salon, Box(picker));
        Assert.Empty(Kept);
        Assert.False(Add(picker).HasAttribute("disabled"));

        _commands.Answer = new CommandOutcome(true, "");
        Add(picker).Click();

        Assert.Equal([FakeFolders.Salon, FakeFolders.Salon], _commands.Added);
        Assert.Empty(picker.FindAll("[role=dialog]"));
    }

    [Fact]
    public void While_an_add_is_under_way_nothing_more_is_sent_or_listed()
    {
        var picker = Open(FakeFolders.Code);
        picker.WaitForAssertion(() => Assert.Equal(3, Names(picker).Length));
        Folder(picker, "salon");
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();

        Add(picker).Click();
        Add(picker).Click();
        picker.Find("button.back").Click();
        picker.Find("button.up").Click();
        Type(picker, FakeFolders.Home);

        Assert.Equal([FakeFolders.Salon], _commands.Added);
        Assert.Equal([FakeFolders.Code, FakeFolders.Salon], _folders.Asked);
        Assert.All(picker.FindAll("button.back, button.up, .modal-foot button.primary"), b => Assert.True(b.HasAttribute("disabled")));
        Assert.NotEmpty(picker.FindAll("[role=dialog]"));

        _commands.Pending.SetResult(_commands.Answer);

        picker.WaitForAssertion(() => Assert.Empty(picker.FindAll("[role=dialog]")));
    }

    [Fact]
    public void While_a_listing_is_awaited_nothing_more_is_asked_or_sent()
    {
        var picker = Open(FakeFolders.Salon);
        picker.WaitForAssertion(() => Assert.False(Add(picker).HasAttribute("disabled")));
        _folders.Pending = new TaskCompletionSource<FolderListing>();

        picker.Find("button.up").Click();
        picker.Find("button.up").Click();
        Add(picker).Click();
        Type(picker, FakeFolders.Home);

        Assert.Equal([FakeFolders.Salon, FakeFolders.Code], _folders.Asked);
        Assert.Empty(_commands.Added);
        Assert.All(picker.FindAll("button.back, button.up, button.folder, .modal-foot button.primary"), b => Assert.True(b.HasAttribute("disabled")));

        _folders.Pending.SetResult(_folders.At[FakeFolders.Code]);

        picker.WaitForAssertion(() => Assert.Equal(FakeFolders.Code, Box(picker)));
        Assert.All(picker.FindAll("button.up, button.folder"), b => Assert.False(b.HasAttribute("disabled")));
    }

    [Fact]
    public void Cancel_escape_and_a_press_outside_close_the_dialog_and_add_nothing()
    {
        var picker = Open(FakeFolders.Salon);
        picker.WaitForAssertion(() => Assert.False(Add(picker).HasAttribute("disabled")));

        picker.FindAll(".modal-foot button").Single(b => b.TextContent == "Cancel").Click();
        Assert.Empty(picker.FindAll("[role=dialog]"));

        picker.Find("button").Click();
        picker.WaitForAssertion(() => Assert.Equal(2, _folders.Asked.Count));
        picker.Find(".modal-backdrop").KeyDown("a");
        Assert.NotEmpty(picker.FindAll("[role=dialog]"));
        picker.Find(".modal-backdrop").KeyDown("Escape");
        Assert.Empty(picker.FindAll("[role=dialog]"));

        picker.Find("button").Click();
        picker.WaitForAssertion(() => Assert.Equal(3, _folders.Asked.Count));
        Assert.Throws<MissingEventHandlerException>(() => picker.Find("[role=dialog] h2").Click());
        Assert.NotEmpty(picker.FindAll("[role=dialog]"));
        picker.Find(".modal-backdrop").Click();
        Assert.Empty(picker.FindAll("[role=dialog]"));

        Assert.Empty(_commands.Added);
        Assert.Empty(Kept);
    }
}

public class AddRepositoryTests : BunitContext
{
    public AddRepositoryTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_host_without_both_commands_and_folders_gets_no_button(bool commands, bool folders)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(new FakeCommands());
        }

        if (folders)
        {
            Services.AddSingleton<IFolders>(new FakeFolders());
        }

        Assert.Equal("", Render<AddRepository>().Markup.Trim());
    }

    [Fact]
    public void A_host_with_commands_and_folders_gets_the_button_with_the_label_and_class_it_is_given()
    {
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton<IFolders>(new FakeFolders());

        var given = Render<AddRepository>(parameters => parameters.Add(p => p.Label, Samples.Markup).Add(p => p.Class, "side-add")).Find("button");
        Assert.Equal(Samples.Markup, given.TextContent);
        Assert.Equal("side-add", given.ClassName);
    }
}
