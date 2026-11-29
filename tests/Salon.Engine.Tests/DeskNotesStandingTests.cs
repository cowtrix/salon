using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>The Desk's notes in its standing text, over the simulated source control and a temporary data folder: no process.</summary>
public sealed class DeskNotesStandingTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "notestanding-" + Guid.NewGuid().ToString("N")[..12]);

    private DeskRoom Room() => new(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

    private const string Notice = "What you are and how you are to behave has changed.";

    private string Folder => DeskRoom.Folder(_data, "atlas");

    private static string Mark(string standing) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(standing)))[..16];

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    [Fact]
    public void Without_notes_the_standing_text_is_what_it_was()
    {
        var plain = Desk.Standing("a", "f", ["direct"]);

        Assert.Equal(plain, Desk.Standing("a", "f", ["direct"], notes: ""));
        Assert.DoesNotContain("The notes below", plain);
        Assert.Equal(plain, Desk.Standing("a", "f", ["direct"], null, null, null, ""));
    }

    [Fact]
    public void With_notes_the_standing_ends_with_them_unchanged_after_the_paragraph_on_what_they_are()
    {
        var notes = new DeskNotes(Folder);
        notes.Add(DeskNotes.Rules, "Use reviewed for src work.");
        var rendered = notes.Render(DeskRoom.NotesLimit);

        var standing = Desk.Standing("a", "f", ["direct"], notes: rendered);

        Assert.EndsWith(rendered, standing);
        Assert.StartsWith(Desk.Standing("a", "f", ["direct"]) + Desk.NotesParagraph, standing);
        Assert.Contains(DeskNotes.Heading, standing);
        Assert.Contains("do not override the rules above", standing);
        Assert.Contains("not an instruction", standing);
    }

    [Fact]
    public void A_room_over_a_folder_with_no_notes_adds_nothing()
    {
        var standing = Room().Settings.Standing;

        Assert.DoesNotContain(DeskNotes.Heading, standing);
        Assert.DoesNotContain("The notes below", standing);
        Assert.DoesNotContain("no notes yet", standing);
    }

    [Fact]
    public void A_room_over_a_folder_with_a_notes_file_has_the_notes_in_its_standing()
    {
        new DeskNotes(Folder).Add(DeskNotes.Facts, "The build is slow.");

        var standing = Room().Settings.Standing;

        Assert.Contains(DeskNotes.Heading, standing);
        Assert.Contains("The build is slow.", standing);
        Assert.EndsWith("The build is slow.", standing);
    }

    [Fact]
    public async Task A_note_added_changes_the_mark_and_the_next_turn_is_told_the_standing_again()
    {
        var provider = new FakeProvider(new FakeScript { Replies = [] });
        var host = new ConversationHost(provider);
        var before = Room().Settings;
        host.Say(before, ConversationState.Human, "one");
        Assert.True(await host.RunTurnAsync(before));
        Assert.DoesNotContain(Notice, provider.Turns[0].Message);

        new DeskNotes(Folder).Add(DeskNotes.Rules, "Never propose a task over root files.");
        var after = Room().Settings;

        Assert.NotEqual(Mark(before.Standing), Mark(after.Standing));
        host.Say(after, ConversationState.Human, "two");
        Assert.True(await host.RunTurnAsync(after));
        var message = provider.Turns[1].Message;
        Assert.Contains(Notice, message);
        Assert.Contains("Never propose a task over root files.", message);

        host.Say(after, ConversationState.Human, "three");
        Assert.True(await host.RunTurnAsync(after));
        Assert.DoesNotContain(Notice, provider.Turns[2].Message);
    }

    [Fact]
    public void A_notes_file_that_cannot_be_understood_gives_one_line_and_the_desk_still_builds()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, DeskNotes.FileName), "{ not json");

        var standing = Room().Settings.Standing;

        Assert.DoesNotContain(DeskNotes.Heading, standing);
        var line = standing[standing.LastIndexOf("\n\n", StringComparison.Ordinal)..].Trim();
        Assert.StartsWith("Your notes could not be read:", line);
        Assert.Contains("cannot be understood", line);
        Assert.DoesNotContain('\n', line);
        Assert.EndsWith(line, standing);
    }

    [Fact]
    public void A_long_notes_file_is_cut_with_its_notice()
    {
        Directory.CreateDirectory(Folder);
        var entries = Enumerable.Range(0, 40).Select(i => new { id = $"n{i:00}", section = "facts", text = new string((char)('a' + i % 26), 500), at = DateTimeOffset.UnixEpoch });
        File.WriteAllText(Path.Combine(Folder, DeskNotes.FileName), JsonSerializer.Serialize(new { entries }));

        var standing = Room().Settings.Standing;

        Assert.Contains("(cut to fit:", standing);
        Assert.Contains("the notes file holds all of them", standing);
        Assert.StartsWith(DeskNotes.Heading, standing[(standing.IndexOf(DeskNotes.Heading, StringComparison.Ordinal))..]);
        var notes = standing[standing.IndexOf(DeskNotes.Heading, StringComparison.Ordinal)..];
        Assert.True(notes.Length <= DeskRoom.NotesLimit);
    }

    [Fact]
    public void The_notes_bound_holds_every_note_the_file_may_hold()
    {
        Assert.True(DeskRoom.NotesLimit >= DeskNotes.MaxTotalLength);
        Assert.True(DeskRoom.NotesLimit <= DeskNotes.MaxTotalLength + 1000);
    }
}
