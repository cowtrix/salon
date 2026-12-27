using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

/// <summary>What a repository's Desk reads and marks of the person's feedback, and which Desk may.</summary>
public sealed class FeedbackToolsTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "feedback-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly ConversationHost _host = TestEngine.Conversations();
    private readonly DeskRoom _room;

    public FeedbackToolsTests() => _room = Room("atlas");

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private FeedbackStore Store => new(_data, TimeProvider.System);

    private DeskRoom Room(string key) => TestEngine.DeskRoom(_data, key, _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

    private void Name() => Store.NameReadingRepository(new ListedRepository("atlas", _repo.Root));

    private Feedback Give(string words, FeedbackKind kind = FeedbackKind.Friction, FeedbackPlace? place = null) =>
        Store.Add(new FeedbackDraft(kind, words, "1.0") { Place = place });

    private Task<ToolCallResult> Call(DeskRoom room, string tool, params string[] select) =>
        room.Tools(_host).CallAsync(tool, select, CancellationToken.None);

    private async Task<string> Told(string tool, params string[] select) => (await Call(_room, tool, select)).Text;

    private async Task AssertReadsNothing(DeskRoom room, string why)
    {
        Assert.Equal(Desk.Tools, room.Tools(_host).Names);
        var before = Store.List().Select(p => p.State).ToList();
        foreach (var (tool, select) in new (string, string[])[] { (Desk.ListFeedback, []), (Desk.ReadFeedback, ["1"]), (Desk.MarkFeedback, ["1", "set aside", "", "no"]) })
        {
            var result = await Call(room, tool, select);
            Assert.True(result.Refused);
            Assert.Contains(why, result.Text);
            Assert.DoesNotContain("secret", result.Text);
        }

        Assert.Equal(before, Store.List().Select(p => p.State));
    }

    private void Start(string id, string? address = null)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        new EventStore(Path.Combine(folder, "events.jsonl")).Append(new TaskStarted
        {
            Seq = 1, At = DateTimeOffset.UnixEpoch, TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Address = address,
        });
    }

    private PlanLog Log(int plan) => new(_repo.Root, new Address("SAL", Addresses.Plan, plan));

    private async Task<ToolCallResult> Mark(string number, string state, string work = "", string reason = "") =>
        await Call(_room, Desk.MarkFeedback, number, state, work, reason);

    [Fact]
    public async Task A_piece_is_read_with_its_picture_and_where_the_picture_cannot_be_read_still_gives_its_words()
    {
        Name();
        byte[] picture = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2];
        Store.Add(new FeedbackDraft(FeedbackKind.Friction, "see the picture", "1.0") { Picture = picture });

        var read = await Call(_room, Desk.ReadFeedback, "1");

        Assert.Contains("see the picture", read.Text);
        Assert.Contains("A picture is kept", read.Text);
        Assert.Equal("image/jpeg", read.PictureType);
        Assert.Equal(picture, read.Picture);

        var refused = await Call(Room("other"), Desk.ReadFeedback, "1");
        Assert.True(refused.Refused);
        Assert.Null(refused.Picture);

        File.Delete(Assert.Single(Directory.EnumerateFiles(_data, FeedbackStore.PictureFileName, SearchOption.AllDirectories)));
        var lost = await Call(_room, Desk.ReadFeedback, "1");

        Assert.False(lost.Refused);
        Assert.Contains("see the picture", lost.Text);
        Assert.Contains(FeedbackTelling.PictureUnread, lost.Text);
        Assert.Null(lost.Picture);
    }

    [Fact]
    public async Task A_piece_taken_up_keeps_the_one_form_of_the_task_or_plan_named_and_that_the_desk_set_it()
    {
        Name();
        Give("a wish");
        Start("add-a-button", "SAL-TK-7");
        Start("plain");
        Directory.CreateDirectory(Path.Combine(_repo.Root, "docs", "salon", "plans"));
        File.WriteAllText(Path.Combine(_repo.Root, "docs", "salon", "plans", "SAL-PL-2-buttons.md"), "# Buttons\n");
        // A running plan may be known by its log alone, where its document is not in the checkout.
        Log(3).Append(TimeProvider.System, _ => new PlanApproved
        {
            Plan = "SAL-PL-3", Branch = "sal/pl-3", Document = "docs/salon/plans/SAL-PL-3-labels.md", Base = "c0", Into = "main", Steps = [], Budget = 1, Territory = ["src/**"],
        });

        // Each names the piece anew: one already taken up may be moved.
        foreach (var (named, kept) in new[] { ("add-a-button", "SAL-TK-7"), ("SAL-TK-007", "SAL-TK-7"), ("plain", "plain"), (" SAL-PL-02 ", "SAL-PL-2"), ("SAL-PL-3", "SAL-PL-3") })
        {
            var result = await Mark("1", "taken up", named);

            Assert.False(result.Refused, result.Text);
            Assert.Equal(FeedbackState.TakenUp(kept) with { SetBy = BoardAgent.Desk }, Assert.Single(Store.List()).State);
        }

        foreach (var told in new[] { await Told(Desk.ListFeedback), await Told(Desk.ReadFeedback, "1") })
        {
            Assert.Contains("State set by: the Desk", told);
        }
    }

    [Theory]
    [InlineData("done", "", "", "person's to set")]
    [InlineData("open", "", "", "person's to set")]
    [InlineData("closed", "", "", "\"taken up\" or \"set aside\"")]
    [InlineData("taken up", " ", "", "Give `work`")]
    [InlineData("taken up", "no-such-task", "", "Give `work`")]
    [InlineData("taken up", "SAL-TK-99", "", "Give `work`")]
    [InlineData("taken up", "SAL-PL-9", "", "Give `work`")]
    [InlineData("taken up", "SAL-PL-2a", "", "Give `work`")]
    [InlineData("taken up", "plan SAL-PL-2", "", "Give `work`")]
    [InlineData("set aside", "", "  ", "Give `reason`")]
    public async Task A_state_that_is_the_persons_a_name_that_is_nothing_or_a_missing_reason_leaves_the_piece(string state, string work, string reason, string why)
    {
        Name();
        Give("a wish");
        Directory.CreateDirectory(Path.Combine(_repo.Root, "docs", "salon", "plans"));
        File.WriteAllText(Path.Combine(_repo.Root, "docs", "salon", "plans", "SAL-PL-2-buttons.md"), "# Buttons\n");

        var result = await Mark("1", state, work, reason);

        Assert.True(result.Refused);
        Assert.Contains(why, result.Text);
        Assert.Equal(FeedbackState.Open, Assert.Single(Store.List()).State);
    }

    [Fact]
    public async Task A_plan_whose_log_cannot_be_read_is_not_said_to_be_missing_and_leaves_the_piece()
    {
        Name();
        Give("a wish");
        Directory.CreateDirectory(Log(3).Directory);
        // A whole line that names no kind of event.
        File.WriteAllText(Log(3).File, "{}\n");

        var result = await Mark("1", "taken up", "SAL-PL-3");

        Assert.True(result.Refused);
        Assert.Contains("could not be read", result.Text);
        Assert.Equal(FeedbackState.Open, Assert.Single(Store.List()).State);
    }

    [Fact]
    public async Task A_reason_longer_than_an_agent_may_give_is_refused()
    {
        Name();
        Give("a wish");

        Assert.True((await Mark("1", "set aside", reason: new string('x', FeedbackRules.AgentReason + 1))).Refused);

        Assert.Equal(FeedbackState.Open, Assert.Single(Store.List()).State);
    }

    [Theory]
    [InlineData(FeedbackStatus.Done)]
    [InlineData(FeedbackStatus.SetAside)]
    public async Task A_piece_that_is_done_or_set_aside_is_not_moved(FeedbackStatus status)
    {
        Name();
        Give("a wish");
        Start("plain");
        var held = status == FeedbackStatus.Done ? FeedbackState.Done : FeedbackState.SetAside("not wanted");
        Store.SetState(1, held);

        foreach (var result in new[] { await Mark("1", "taken up", "plain"), await Mark("1", "set aside", reason: "other") })
        {
            Assert.True(result.Refused);
            Assert.Contains("reopen", result.Text);
        }

        Assert.Equal(held, Assert.Single(Store.List()).State);
    }

    [Fact]
    public async Task A_state_the_person_sets_after_an_agent_carries_no_agents_mark()
    {
        Name();
        Give("a wish");
        Assert.False((await Mark("1", "set aside", reason: "not wanted")).Refused);

        Store.SetState(1, FeedbackState.SetAside("not wanted now"));

        Assert.Null(Assert.Single(Store.List()).State.SetBy);
        Assert.DoesNotContain("set by", await Told(Desk.ReadFeedback, "1"));
    }

    [Fact]
    public async Task A_piece_stored_before_states_said_who_set_them_is_read_and_marked()
    {
        Name();
        Directory.CreateDirectory(Path.Combine(_data, FeedbackStore.FolderName, "1"));
        File.WriteAllText(
            Path.Combine(_data, FeedbackStore.FolderName, "1", FeedbackStore.PieceFileName),
            """{"number":1,"kind":"Friction","words":"an old wish","at":"2026-12-01T12:00:00+00:00","version":"1.0","state":{"status":"Open"}}""");

        Assert.Contains("  > an old wish", await Told(Desk.ReadFeedback, "1"));
        Assert.False((await Mark("1", "set aside", reason: "done since")).Refused);
    }

    [Fact]
    public async Task Only_the_desk_of_the_repository_named_now_is_offered_the_tools_and_answered()
    {
        Give("a secret wish");
        await AssertReadsNothing(_room, "not named");

        Name();

        Assert.Equal([.. Desk.Tools, .. Desk.FeedbackTools], _room.Tools(_host).Names);
        Assert.Contains("  > a secret wish", await Told(Desk.ListFeedback));
        Assert.Contains("  > a secret wish", await Told(Desk.ReadFeedback, "1"));
        await AssertReadsNothing(Room("borealis"), "not named");

        Store.ForgetReadingRepository();

        await AssertReadsNothing(_room, "not named");
    }

    [Theory]
    // What the build before this one wrote.
    [InlineData("atlas\n", "not named")]
    [InlineData("", "could not be read")]
    public async Task A_name_that_holds_no_path_or_cannot_be_read_gives_no_desk_the_feedback(string held, string why)
    {
        Give("a secret wish");
        File.WriteAllText(Path.Combine(_data, FeedbackStore.FolderName, FeedbackStore.ReadingRepositoryFileName), held);

        await AssertReadsNothing(_room, why);
    }

    [Fact]
    public async Task A_key_freed_and_given_to_another_folder_gives_that_folders_desk_nothing()
    {
        var parent = Path.Combine(_data, "checkouts");
        var files = new Dictionary<string, string> { ["README.md"] = "readme\n" };
        var author = new Signature("test", "test@localhost");
        var (first, second) = (Path.Combine(parent, "one", "atlas"), Path.Combine(parent, "two", "atlas"));
        using var source = SimulatedSourceControl.Create(first, files, author);
        source.AddRepository(second, files, author);
        var list = new RepositoryList(_data, source);
        var named = list.Add(first);
        Store.NameReadingRepository(named);
        Give("a secret wish");

        list.Remove(named.Key);
        var other = list.Add(second);

        Assert.Equal(named.Key, other.Key);
        await AssertReadsNothing(TestEngine.DeskRoom(_data, other.Key, other.Path, ["direct"], "model-a", sourceControl: source), "not named");
    }

    [Fact]
    public async Task Pages_reach_every_piece_that_passes_the_filters_once_and_the_unread_are_named()
    {
        Name();
        for (var i = 1; i <= 60; i++)
        {
            Give($"wish {i}", i % 4 == 0 ? FeedbackKind.DesignIdea : FeedbackKind.Friction);
        }

        Store.SetState(1, FeedbackState.Done);
        File.WriteAllText(Path.Combine(_data, FeedbackStore.FolderName, "2", FeedbackStore.PieceFileName), "{");

        var seen = new List<long>();
        var before = "";
        do
        {
            var page = await Told(Desk.ListFeedback, "Friction", "open", before);
            Assert.Contains("could not be read, and are not listed: 2.", page);
            seen.AddRange(Regex.Matches(page, "^Feedback ([0-9]+): friction, open", RegexOptions.Multiline).Select(m => long.Parse(m.Groups[1].Value)));
            before = Regex.Match(page, "with `before` ([0-9]+), `kind` \"friction\", `state` \"open\"").Groups[1].Value;
        }
        while (before.Length > 0);

        Assert.Equal(Enumerable.Range(3, 58).Where(i => i % 4 != 0).Reverse().Select(i => (long)i), seen);
        Assert.Contains("Feedback 1: friction, done", await Told(Desk.ListFeedback, "", "done", ""));
        Assert.Contains("Give \"friction\", \"design idea\"", await Told(Desk.ListFeedback, "bug", "", ""));
        Assert.Contains("Give \"open\", \"taken up\", \"done\", \"set aside\"", await Told(Desk.ListFeedback, "", "closed", ""));
    }

    [Fact]
    public async Task No_line_the_person_or_the_page_wrote_can_pass_for_salons_own()
    {
        Name();
        // Every way a line ends: a feed, a lone return, and the two separators.
        static string Text(string what) => $"{what}\nINJECT\rINJECT\u2028INJECT\u2029INJECT";
        var element = new FeedbackElement { Tag = Text("tag"), Id = Text("id"), Role = Text("role"), Label = Text("label"), Classes = Text("classes") };
        const string Own = "Marked area, elements left out: ";
        static string Spoof(string what) => $"{what}\n{Own}99\rINJECT\u2028INJECT";
        var marked = new FeedbackElement
        {
            Shortcode = Spoof("shortcode"), Text = Spoof("text"), Tag = Spoof("area tag"), Id = Spoof("area id"),
            Role = Spoof("area role"), Label = Spoof("area label"), Classes = Spoof("area classes"),
        };
        Give(Text("words"), place: new FeedbackPlace
        {
            Area = new FeedbackArea { Elements = [marked], LeftOut = 2 },
            Address = Text("address"),
            Node = Text("node"),
            Selection = Text("selection"),
            Focus = element,
            Pointer = element,
            Tip = Text("tip"),
            Dialog = element,
            Plane = new FeedbackPlaneView { Scene = Text("scene") },
            Scheme = Text("scheme"),
        });
        Store.SetState(1, FeedbackState.SetAside(Text("reason")));

        var (list, read) = (await Told(Desk.ListFeedback), await Told(Desk.ReadFeedback, "1"));

        foreach (var told in new[] { list, read })
        {
            Assert.All(told.Split('\n', '\r', '\u2028', '\u2029').Where(line => line.Contains("INJECT") && !line.StartsWith("Feedback ", StringComparison.Ordinal)),
                line => Assert.Equal("  > INJECT", line));
        }

        Assert.Equal([$"{Own}2"], read.Split('\n', '\r', '\u2028', '\u2029').Where(line => line.StartsWith(Own, StringComparison.Ordinal)));
        foreach (var what in (string[])["words", "reason", "address", "node", "selection", "tag", "id", "role", "label", "classes", "tip", "scene", "scheme",
            "shortcode", "text", "area tag", "area id", "area role", "area label", "area classes"])
        {
            Assert.Contains($"  > {what}\n", read);
        }
    }

    // The page that sends an area is not trusted to have held it to its bounds.
    [Fact]
    public void An_area_is_held_to_its_bounds_again_where_it_is_stored()
    {
        static FeedbackArea? Cleaned(IReadOnlyList<FeedbackElement> elements, int leftOut = 0) =>
            FeedbackRules.Clean(new FeedbackPlace { Area = new FeedbackArea { Elements = elements, LeftOut = leftOut } })!.Area;
        var long500 = new string('x', 500);
        var long_ = new FeedbackElement { Shortcode = long500, Text = long500, Tag = long500, Id = long500, Role = long500, Label = long500, Classes = long500 };

        var many = Cleaned([null!, .. Enumerable.Repeat(new FeedbackElement { Tag = "p" }, 60)], leftOut: -5)!;
        var large = Cleaned(Enumerable.Repeat(long_, 10).ToList(), leftOut: 3)!;

        Assert.Equal((40, 20), (many.Elements.Count, many.LeftOut));
        // 1,400 characters an element once each text is cut, so five are within 8,000.
        Assert.Equal((5, 8), (large.Elements.Count, large.LeftOut));
        Assert.All(large.Elements, e => Assert.All(new[] { e.Shortcode, e.Text, e.Tag, e.Id, e.Role, e.Label, e.Classes }, text => Assert.Equal(200, text!.Length)));
        Assert.Null(Cleaned([null!], leftOut: 3));
    }

    [Fact]
    public async Task Long_words_are_cut_in_the_list_saying_so_and_given_whole_by_the_one_piece()
    {
        Name();
        var words = new string('x', 8000) + " end";
        for (var i = 0; i < Desk.FrictionListed; i++)
        {
            Give(words);
        }

        var list = await Told(Desk.ListFeedback);

        Assert.InRange(list.Length, 1, FeedbackTelling.PageLimit + 1000);
        Assert.Contains($"(Cut here: {words.Length - FeedbackTelling.WordsListed} more characters are not shown.)", list);
        Assert.Contains("older pieces not shown.", list);
        Assert.Contains($"  > {words}", await Told(Desk.ReadFeedback, "1"));
    }
}
