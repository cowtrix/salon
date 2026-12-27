using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class FeedbackStoreTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "feedback-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly HandClock _clock = new();

    private FeedbackStore Store => new(_data, _clock);

    private string Folder => Path.Combine(_data, FeedbackStore.FolderName);

    private string PieceFile(long number) => Path.Combine(Folder, $"{number}", FeedbackStore.PieceFileName);

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, true);
        }
    }

    private sealed class HandClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("test+5:30", new TimeSpan(5, 30, 0), null, null);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private Feedback Say(string words) => Store.Add(new FeedbackDraft(FeedbackKind.Friction, words, "1.2.3"));

    private IEnumerable<string> Words() => Store.List().Select(p => p.Words);

    private IEnumerable<string> FilesHolding(string words) =>
        Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(f) != FeedbackStore.LockFileName && File.ReadAllText(f).Contains(words));

    [Fact]
    public void A_piece_is_read_back_by_another_instance_as_it_was_given()
    {
        var made = Store.Add(new FeedbackDraft(FeedbackKind.DesignIdea, "  a shortcut\r\nfor notes ", "1.2.3") { Repository = "repo" });

        var read = Store.List().Single();
        Assert.Equal(made, read);
        Assert.Equal((1, FeedbackKind.DesignIdea, "a shortcut\nfor notes"), (read.Number, read.Kind, read.Words));
        Assert.Equal(("1.2.3", "repo", FeedbackState.Open), (read.Version, read.Repository, read.State));
        Assert.Equal(_clock.Now, read.At);
        Assert.Equal(new TimeSpan(5, 30, 0), read.At.Offset);
    }

    [Fact]
    public void A_piece_kept_when_the_place_was_only_an_address_still_reads()
    {
        Say("First");
        var file = PieceFile(1);
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!;
        json["place"] = System.Text.Json.Nodes.JsonNode.Parse("""{ "address": "/plane" }""");
        File.WriteAllText(file, json.ToJsonString());

        Assert.Equal(new FeedbackPlace { Address = "/plane" }, Assert.Single(Store.List()).Place);
    }

    [Fact]
    public void A_piece_can_be_put_in_each_state_and_reopened()
    {
        Say("slow");

        foreach (var state in new[]
        {
            FeedbackState.TakenUp("SAL-TK-1"), FeedbackState.SetAside("as intended"), FeedbackState.Done, FeedbackState.Open,
        })
        {
            Store.SetState(1, state);
            Assert.Equal(state, Store.List().Single().State);
        }
    }

    [Fact]
    public void A_refused_change_changes_nothing()
    {
        Assert.Throws<FeedbackException>(() => Say(" \n "));
        Assert.Empty(Store.List());

        var made = Say("kept");

        Assert.Throws<FeedbackException>(() => Store.Edit(1, FeedbackKind.Friction, " "));
        Assert.Throws<FeedbackException>(() => Store.SetState(1, FeedbackState.SetAside(" ")));
        Assert.Throws<FeedbackException>(() => Store.SetState(1, FeedbackState.TakenUp("")));
        Assert.Throws<FeedbackException>(() => Store.Edit(2, FeedbackKind.Friction, "other"));
        Assert.Throws<FeedbackException>(() => Store.SetState(2, FeedbackState.Done));
        Assert.Throws<FeedbackException>(() => Store.Delete(2));
        Assert.Equal([made], Store.List());
    }

    [Fact]
    public void An_edit_and_a_delete_leave_no_copy_of_the_words_on_disk()
    {
        Say("first-words");

        var edited = Store.Edit(1, FeedbackKind.DesignIdea, "second-words");

        Assert.Equal([edited], Store.List());
        Assert.Equal((FeedbackKind.DesignIdea, "second-words"), (edited.Kind, edited.Words));
        Assert.Empty(FilesHolding("first-words"));

        // What an edit cut short by a crash leaves behind.
        File.WriteAllText(PieceFile(1) + ".pending", "third-words");
        Store.Delete(1);

        Assert.Empty(Store.List());
        Assert.Empty(FilesHolding("second-words"));
        Assert.Empty(FilesHolding("third-words"));
    }

    [Fact]
    public void A_delete_that_cannot_remove_everything_says_so()
    {
        // Elsewhere an open file can be deleted.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Say("held");
        using var held = new FileStream(PieceFile(1), FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.Throws<FeedbackException>(() => Store.Delete(1));
    }

    [Fact]
    public void The_number_of_a_deleted_newest_piece_is_not_given_again()
    {
        Say("one");
        Say("two");
        Store.Delete(2);

        Assert.Equal(3, Say("three").Number);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a number")]
    public void Without_its_record_of_the_last_number_no_number_on_disk_is_given_again(string? record)
    {
        Say("one");
        Say("two");
        File.WriteAllText(PieceFile(2), "{");
        var last = Path.Combine(Folder, FeedbackStore.LastNumberFileName);
        if (record is null)
        {
            File.Delete(last);
        }
        else
        {
            File.WriteAllText(last, record);
        }

        Assert.Equal(3, Say("three").Number);
    }

    [Fact]
    public void Deleting_the_newest_piece_after_the_record_is_lost_does_not_free_its_number()
    {
        Say("one");
        Say("two");
        File.Delete(Path.Combine(Folder, FeedbackStore.LastNumberFileName));
        Store.Delete(2);

        Assert.Equal(3, Say("three").Number);
    }

    [Theory]
    [InlineData("\"words\": \"cut sh")]
    [InlineData("""{"number":2,"kind":"Praise","words":"new","at":"2026-12-01T00:00:00+00:00","version":"9","state":{"status":"Open"}}""")]
    [InlineData("""{"number":2,"kind":"Friction","words":"new","at":"2026-12-01T00:00:00+00:00","version":"9","state":{"status":"Parked"}}""")]
    [InlineData("""{"number":2,"kind":"Friction","words":null,"at":"2026-12-01T00:00:00+00:00","version":"9","state":{"status":"Open"}}""")]
    [InlineData(null)]
    public void A_piece_that_cannot_be_read_hides_no_other_and_can_still_be_deleted(string? written)
    {
        Say("before");
        Say("broken");
        Say("after");
        if (written is null)
        {
            File.Delete(PieceFile(2));
        }
        else
        {
            File.WriteAllText(PieceFile(2), written);
        }

        Assert.Equal(["before", "after"], Words());
        Assert.Equal([2L], Store.ReadAll().Unread);
        Assert.Throws<FeedbackException>(() => Store.SetState(2, FeedbackState.Done));

        Store.Delete(2);

        Assert.False(Directory.Exists(Path.GetDirectoryName(PieceFile(2))));
        Assert.Equal(["before", "after"], Words());
    }

    [Fact]
    public async Task Two_writers_are_never_given_one_number()
    {
        const int each = 50;
        await Task.WhenAll(Enumerable.Range(0, 2).Select(w => Task.Run(() =>
        {
            var store = new FeedbackStore(_data, TimeProvider.System);
            for (var i = 0; i < each; i++)
            {
                store.Add(new FeedbackDraft(FeedbackKind.Friction, $"w{w}-{i}", "1"));
            }
        })));

        var read = new FeedbackStore(_data, TimeProvider.System).List();
        Assert.Equal(2 * each, read.Select(p => p.Words).Distinct().Count());
        Assert.Equal(2 * each, read.Select(p => p.Number).Distinct().Count());
    }

    [Fact]
    public async Task A_list_read_while_pieces_are_deleted_does_not_fail()
    {
        const int pieces = 50;
        for (var i = 0; i < pieces; i++)
        {
            Say($"{i}");
        }

        var deleting = Task.Run(() =>
        {
            for (var number = 1; number <= pieces; number++)
            {
                Store.Delete(number);
            }
        });
        while (!deleting.IsCompleted)
        {
            Store.List();
        }

        await deleting;
        Assert.Empty(Store.List());
    }
}
