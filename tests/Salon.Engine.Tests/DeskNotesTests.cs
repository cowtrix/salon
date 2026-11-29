using System.Text.Json;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class DeskNotesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "salon-tests", "notes-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly FakeClock _clock = new();

    private DeskNotes Notes => new(_folder, _clock);

    private string File_ => Path.Combine(_folder, DeskNotes.FileName);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void A_missing_file_is_empty_and_reading_creates_nothing()
    {
        Assert.Empty(Notes.Read());
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void ReadChanges_gives_the_last_lines_newest_first_and_passes_over_a_bad_line()
    {
        Assert.Empty(Notes.ReadChanges(3));

        var notes = Notes;
        var a = notes.Add("rules", "first");
        _clock.Now = _clock.Now.AddMinutes(1);
        notes.Replace(a, "again");
        _clock.Now = _clock.Now.AddMinutes(1);
        notes.Add("facts", "second");
        File.AppendAllText(notes.LogPath, "not json\n");

        var changes = notes.ReadChanges(2);

        Assert.Equal(2, changes.Count);
        Assert.Equal("added", changes[0].Kind);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 12, 2, 0, TimeSpan.Zero), changes[0].At);
        Assert.Equal(a, changes[1].Id);
    }

    [Fact]
    public void Add_replace_and_remove_round_trip()
    {
        var notes = Notes;
        var a = notes.Add("rules", "first");
        var b = notes.Add("facts", "second");

        Assert.Equal(["first", "second"], new DeskNotes(_folder).Read().Select(n => n.Text));
        Assert.Equal("facts", notes.Read()[1].Section);

        notes.Replace(a, "changed\nover two lines");
        Assert.Equal("changed\nover two lines", notes.Read()[0].Text);
        Assert.Equal(a, notes.Read()[0].Id);

        notes.Remove(a);
        Assert.Equal([b], notes.Read().Select(n => n.Id));
    }

    [Fact]
    public void Ids_are_unique()
    {
        var notes = Notes;
        var ids = Enumerable.Range(0, 60).Select(i => notes.Add("facts", "n" + i)).ToList();

        Assert.Equal(60, ids.Distinct().Count());
    }

    [Fact]
    public void An_unknown_section_an_empty_text_a_control_character_and_a_long_text_are_refused()
    {
        var notes = Notes;

        Assert.Contains("no section 'bogus'", Assert.Throws<DeskNotesException>(() => notes.Add("bogus", "x")).Message);
        Assert.Contains("empty", Assert.Throws<DeskNotesException>(() => notes.Add("rules", "  \n ")).Message);
        Assert.Contains("control", Assert.Throws<DeskNotesException>(() => notes.Add("rules", "a\tb")).Message);
        var tooLong = Assert.Throws<DeskNotesException>(() => notes.Add("rules", new string('x', DeskNotes.MaxEntryLength + 1)));
        Assert.Contains(DeskNotes.FileName, tooLong.Message);
        Assert.Contains(DeskNotes.MaxEntryLength.ToString(), tooLong.Message);
        Assert.Empty(notes.Read());
        notes.Add("rules", new string('x', DeskNotes.MaxEntryLength));
    }

    [Fact]
    public void The_whole_file_bound_refuses_an_addition_and_a_growing_replacement_and_drops_nothing()
    {
        var notes = Notes;
        var ids = new List<string>();
        for (var i = 0; i < DeskNotes.MaxTotalLength / DeskNotes.MaxEntryLength; i++)
        {
            ids.Add(notes.Add("facts", new string('x', DeskNotes.MaxEntryLength)));
        }

        var add = Assert.Throws<DeskNotesException>(() => notes.Add("facts", "one more"));
        Assert.Contains("Replace or remove", add.Message);
        notes.Replace(ids[0], "short");
        notes.Add("facts", "fits now");
        Assert.Throws<DeskNotesException>(() => notes.Replace(ids[0], new string('y', DeskNotes.MaxEntryLength)));
        Assert.Equal("short", notes.Read()[0].Text);
        Assert.Equal(ids.Count + 1, notes.Read().Count);
    }

    [Fact]
    public void An_unknown_id_is_refused()
    {
        var notes = Notes;
        notes.Add("rules", "x");

        Assert.Contains("no entry 'nope'", Assert.Throws<DeskNotesException>(() => notes.Replace("nope", "y")).Message);
        Assert.Throws<DeskNotesException>(() => notes.Remove("nope"));
    }

    [Fact]
    public void A_malformed_file_is_refused_and_left_as_it_was()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(File_, "{ not json");
        var notes = Notes;

        Assert.Contains("Mend it or delete it", Assert.Throws<DeskNotesException>(() => notes.Read()).Message);
        Assert.Throws<DeskNotesException>(() => notes.Add("rules", "x"));
        Assert.Throws<DeskNotesException>(() => notes.Render(1000));
        Assert.Equal("{ not json", File.ReadAllText(File_));

        File.WriteAllText(File_, """{"entries":[{"id":"a","section":"nowhere","text":"t","at":"2026-01-01T00:00:00Z"}]}""");
        Assert.Throws<DeskNotesException>(() => notes.Read());
    }

    [Fact]
    public void A_write_that_fails_halfway_leaves_the_old_file()
    {
        var notes = Notes;
        notes.Add("rules", "kept");
        var before = File.ReadAllText(File_);
        Directory.CreateDirectory(File_ + ".pending");

        Assert.Throws<DeskNotesException>(() => notes.Add("rules", "lost"));

        Assert.Equal(before, File.ReadAllText(File_));
        Assert.Empty(File.ReadAllLines(Path.Combine(_folder, DeskNotes.LogFileName)).Skip(1));

        Directory.Delete(File_ + ".pending");
        notes.Add("rules", "again");
        Assert.Equal(["kept", "again"], notes.Read().Select(n => n.Text));
    }

    [Fact]
    public void A_stale_pending_file_is_replaced()
    {
        var notes = Notes;
        notes.Add("rules", "a");
        File.WriteAllText(File_ + ".pending", "stale");

        notes.Add("rules", "b");

        Assert.False(File.Exists(File_ + ".pending"));
        Assert.Equal(2, notes.Read().Count);
    }

    [Fact]
    public async Task Two_writers_on_one_folder_lose_no_entry()
    {
        const int writers = 6;
        const int each = 6;
        await Task.WhenAll(Enumerable.Range(0, writers).Select(w => Task.Run(() =>
        {
            var notes = new DeskNotes(_folder);
            for (var i = 0; i < each; i++)
            {
                notes.Add("incidents", $"w{w}-{i}");
            }
        })));

        var read = Notes.Read();
        Assert.Equal(writers * each, read.Count);
        Assert.Equal(writers * each, read.Select(n => n.Id).Distinct().Count());
        Assert.Equal(writers * each, File.ReadAllLines(Path.Combine(_folder, DeskNotes.LogFileName)).Length);
    }

    [Fact]
    public void The_change_log_has_a_line_for_each_change_in_order_with_the_clock_time()
    {
        var notes = Notes;
        var id = notes.Add("rules", "one");
        _clock.Now = _clock.Now.AddMinutes(1);
        notes.Replace(id, "two");
        _clock.Now = _clock.Now.AddMinutes(1);
        notes.Remove(id);

        var lines = File.ReadAllLines(Path.Combine(_folder, DeskNotes.LogFileName))
            .Select(l => JsonDocument.Parse(l).RootElement).ToList();

        Assert.Equal(["added", "replaced", "removed"], lines.Select(l => l.GetProperty("kind").GetString()));
        Assert.Equal(["one", "two", "two"], lines.Select(l => l.GetProperty("text").GetString()));
        Assert.All(lines, l => Assert.Equal(id, l.GetProperty("id").GetString()));
        Assert.All(lines, l => Assert.Equal("rules", l.GetProperty("section").GetString()));
        Assert.Equal(
            [_clock.Now.AddMinutes(-2), _clock.Now.AddMinutes(-1), _clock.Now],
            lines.Select(l => l.GetProperty("at").GetDateTimeOffset()));
    }

    [Fact]
    public void A_hand_edited_file_is_read_even_past_the_bound()
    {
        Directory.CreateDirectory(_folder);
        var big = new string('z', DeskNotes.MaxEntryLength * 3);
        File.WriteAllText(File_, $$"""{"entries":[{"id":"h1","section":"facts","text":"{{big}}","at":"2026-01-01T00:00:00Z"}]}""");
        var notes = Notes;

        Assert.Equal(big, notes.Read().Single().Text);
        notes.Replace("h1", "short");
        Assert.Equal("short", notes.Read().Single().Text);
    }

    [Fact]
    public void Render_puts_the_heading_first_and_keeps_section_order()
    {
        var notes = Notes;
        notes.Add("facts", "a fact");
        notes.Add("rules", "a rule");
        notes.Add("incidents", "an incident");

        var text = notes.Render(2000);

        Assert.StartsWith(DeskNotes.Heading, text);
        Assert.True(text.IndexOf("a rule") < text.IndexOf("an incident"));
        Assert.True(text.IndexOf("an incident") < text.IndexOf("a fact"));
        Assert.DoesNotContain("cut to fit", text);
    }

    [Fact]
    public void Render_says_so_when_it_cut()
    {
        var notes = Notes;
        for (var i = 0; i < 10; i++)
        {
            notes.Add("rules", $"rule {i} " + new string('x', 100));
        }

        var text = notes.Render(DeskNotes.MinRenderLimit + 200);

        Assert.StartsWith(DeskNotes.Heading, text);
        Assert.True(text.Length <= DeskNotes.MinRenderLimit + 200);
        Assert.Contains("cut to fit", text);
        Assert.Contains("rule 0", text);
        Assert.DoesNotContain("rule 9", text);
        Assert.Throws<ArgumentOutOfRangeException>(() => notes.Render(10));
    }

    [Fact]
    public void Render_of_no_notes_says_there_are_none()
    {
        Assert.Contains("no notes yet", Notes.Render(1000));
    }
}
