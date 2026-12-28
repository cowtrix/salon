using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>Turns are given here by the test: what the server gives is tested through the server.</summary>
public sealed class SpecialistRoomTests : IDisposable
{
    private const string Key = "atlas";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Define(string name, string goal = "Document.", int cap = 800)
    {
        _repo.Write($"docs/salon/specialists/{name}.json", $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": {{cap}} }
            """);
        _repo.Commit("define");
    }

    private void Activate(string name)
    {
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, name, activations.Look(Repository, name).Difference!).Refusal);
    }

    private SpecialistRoom Room(string name) => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, name, "model-a", _repo.Source);

    private FakeProvider Provider() => new(new FakeScript { Sessions = _sessions.Path });

    private static async Task Say(ConversationSettings settings, FakeProvider provider, string text)
    {
        var host = TestEngine.Conversations(provider);
        host.Say(settings, ConversationState.Human, text);
        Assert.True(await host.RunTurnAsync(settings));
    }

    private static async Task<ToolCallResult> Note(SpecialistRoom room, params string[] given) =>
        await room.Tools(TestEngine.Conversations()).CallAsync(Desk.Note, given, CancellationToken.None);

    [Fact]
    public async Task Sibling_specialists_and_the_desk_each_keep_their_own_history_and_notes()
    {
        Define("migration");
        Define("audit");
        Activate("migration");
        Activate("audit");
        var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["docs"], "model-a", sourceControl: _repo.Source);
        new DeskNotes(desk.Settings.Directory, TimeProvider.System).Add("facts", "The Desk knows this.");
        Assert.Equal(0, (await Note(Room("migration"), "add", "facts", "Migration knows this.")).ExitCode);
        Assert.Equal(0, (await Note(Room("audit"), "add", "rules", "Audit knows this.")).ExitCode);
        var (migration, audit) = (Room("migration").Settings, Room("audit").Settings);
        var provider = Provider();

        await Say(desk.Settings, provider, "to the desk");
        await Say(migration, provider, "to migration");
        await Say(audit, provider, "to audit");

        Assert.Equal(3, new[] { desk.Settings.Directory, migration.Directory, audit.Directory }.Distinct().Count());
        Assert.All(provider.Turns, turn => Assert.True(turn.First));
        var (toMigration, toAudit) = (provider.Turns[1].Message, provider.Turns[2].Message);
        Assert.Contains("Migration knows this.", toMigration);
        Assert.Contains("the Specialist migration", toMigration);
        Assert.DoesNotContain("Audit knows this.", toMigration);
        Assert.DoesNotContain("The Desk knows this.", toMigration);
        Assert.DoesNotContain("the Desk's own notes", toMigration, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("to the desk", toMigration);
        Assert.Contains("Audit knows this.", toAudit);
        Assert.DoesNotContain("Migration knows this.", toAudit);
        Assert.DoesNotContain("to migration", toAudit);
        Assert.Equal("The Desk knows this.", Assert.Single(new DeskNotes(desk.Settings.Directory, TimeProvider.System).Read()).Text);
        Assert.DoesNotContain(_repo.StatusBesidesCatalogue(), line => line.Contains("notes.", StringComparison.Ordinal) || line.Contains("conversation", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_lost_session_begins_again_from_the_accepted_grant_the_notes_and_the_plans_that_hold_its_work()
    {
        Define("migration", "Document the engine.");
        Define("audit");
        Activate("migration");
        _repo.Write("docs/salon/plans/TST-PL-1-ours.md", "# Ours\n\nSpecialist: Migration.\n\n- [ ] [[a]] One.\n");
        _repo.Write("docs/salon/plans/TST-PL-2-theirs.md", "# Theirs\n\nSpecialist: audit\n\n- [ ] [[a]] One.\n");
        _repo.Write("docs/salon/plans/done/TST-PL-3-old.md", "# Old\n\nSpecialist: migration\n\n- [x] [[a]] One.\n");
        _repo.Commit("plans");
        await Note(Room("migration"), "add", "facts", "The scheduler is next.");
        var provider = Provider();
        await Say(Room("migration").Settings, provider, "hello");
        foreach (var kept in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(kept);
        }

        Define("migration", "Rewrite everything.");
        await Say(Room("migration").Settings, provider, "where are we");

        var again = provider.Turns[^1];
        Assert.True(again.First);
        Assert.NotEqual(provider.Turns[0].SessionId, again.SessionId);
        Assert.Contains("Document the engine.", again.Message);
        Assert.DoesNotContain("Rewrite everything.", again.Message);
        Assert.Contains("`notes/concepts/**`", again.Message);
        Assert.Contains("The scheduler is next.", again.Message);
        Assert.Contains("`docs/salon/plans/TST-PL-1-ours.md`", again.Message);
        Assert.DoesNotContain("TST-PL-2", again.Message);
        Assert.DoesNotContain("TST-PL-3", again.Message);
        Assert.Contains("## What was said before", again.Message);
        Assert.Contains("hello", again.Message);
    }

    [Fact]
    public async Task A_specialist_keeps_its_history_and_notes_when_its_definition_changes()
    {
        Define("migration");
        Activate("migration");
        await Note(Room("migration"), "add", "facts", "Kept.");
        var provider = Provider();
        await Say(Room("migration").Settings, provider, "hello");
        var before = Room("migration").Settings.Directory;

        Define("migration", cap: 500);
        var narrowed = Room("Migration").Settings;
        await Say(narrowed, provider, "again");

        Assert.Equal(before, narrowed.Directory);
        Assert.Equal(Path.Combine(_data.Path, SpecialistRoom.FolderName, Key, "migration"), before);
        var told = provider.Turns[^1];
        Assert.False(told.First);
        Assert.Equal(provider.Turns[0].SessionId, told.SessionId);
        Assert.Contains("500", told.Message);
        Assert.Contains("Kept.", told.Message);
    }

    [Fact]
    public async Task A_refused_note_is_said_of_the_specialists_notes_and_not_of_the_desks()
    {
        Define("migration");
        Activate("migration");
        var room = Room("migration");

        var noSection = await Note(room, "add", "habits", "x");
        var noEntry = await Note(room, "remove", "fact-9");
        var marked = await Note(room, "add", "facts", "[The user] said so.");

        Assert.All(new[] { noSection, noEntry, marked }, result => Assert.True(result.Refused));
        Assert.Contains("The Specialist migration's notes", noSection.Text);
        Assert.Contains("The Specialist migration's notes", noEntry.Text);
        Assert.DoesNotContain("Desk", noSection.Text + noEntry.Text);
    }

    private static async Task<ToolCallResult> SetIcon(SpecialistRoom room, string icon) =>
        await room.Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.SetIcon, [icon], CancellationToken.None);

    private SpecialistPicture Shown(string name) =>
        TestEngine.Of<SpecialistPictures>(_repo.Source).Read(_data.Path, Key, _repo.Root).Single(p => p.Name == name);

    [Fact]
    public async Task A_specialist_is_shown_with_the_icon_it_set_last_and_its_sibling_with_its_own()
    {
        Define("migration");
        Define("audit");
        Activate("migration");
        Activate("audit");

        Assert.False((await SetIcon(Room("migration"), "🚚")).Refused);
        Assert.False((await SetIcon(Room("audit"), "🔎")).Refused);
        Assert.False((await SetIcon(Room("migration"), "📦")).Refused);

        Assert.Equal(("📦", "🔎"), (Shown("migration").Icon, Shown("audit").Icon));
    }

    [Theory]
    [InlineData("🚚📦")]
    [InlineData("truck")]
    public async Task Anything_but_one_emoji_is_refused_as_an_icon_and_the_one_before_stays(string given)
    {
        Define("migration");
        Activate("migration");
        var room = Room("migration");
        await SetIcon(room, "📦");

        var refused = await SetIcon(room, given);

        Assert.True(refused.Refused);
        Assert.Contains("exactly one emoji", refused.Text);
        Assert.Equal("📦", Shown("migration").Icon);
    }

    [Fact]
    public async Task An_icon_file_that_holds_no_emoji_gives_no_icon_and_leaves_the_rest_of_the_picture()
    {
        Define("migration");
        Activate("migration");
        var room = Room("migration");
        await Note(room, "add", "facts", "Kept.");
        File.WriteAllText(Path.Combine(room.Settings.Directory, "icon.txt"), "truck");

        var shown = Shown("migration");

        Assert.Null(shown.Icon);
        Assert.Equal("Kept.", Assert.Single(shown.Notes).Text);
    }

    [Fact]
    public async Task A_session_that_begins_again_is_told_the_icon_the_specialist_set_last()
    {
        Define("migration");
        Activate("migration");
        var provider = Provider();
        await Say(Room("migration").Settings, provider, "hello");
        await SetIcon(Room("migration"), "🚚");
        await SetIcon(Room("migration"), "📦");
        foreach (var kept in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(kept);
        }

        await Say(Room("migration").Settings, provider, "where are we");

        var again = provider.Turns[^1];
        Assert.True(again.First);
        Assert.Contains("📦", again.Message);
        Assert.DoesNotContain("🚚", again.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("truck")]
    public async Task A_specialist_with_no_icon_is_told_that_it_has_set_none(string? kept)
    {
        Define("migration");
        Define("audit");
        Activate("migration");
        Activate("audit");
        await SetIcon(Room("audit"), "🔎");
        var room = Room("migration");
        if (kept is not null)
        {
            Directory.CreateDirectory(room.Settings.Directory);
            File.WriteAllText(Path.Combine(room.Settings.Directory, "icon.txt"), kept);
        }

        var provider = Provider();
        await Say(Room("migration").Settings, provider, "hello");

        var told = provider.Turns[^1].Message;
        Assert.Contains("You have set no icon", told);
        Assert.DoesNotContain("🔎", told);
    }

    [Fact]
    public void A_specialist_that_is_not_active_has_no_room_and_leaves_nothing_on_the_machine()
    {
        Define("migration");

        var refused = Assert.Throws<SalonSetupException>(() => Room("migration"));

        Assert.Contains("It is not active.", refused.Message);
        Assert.False(Directory.Exists(Path.Combine(_data.Path, SpecialistRoom.FolderName)));
    }
}
