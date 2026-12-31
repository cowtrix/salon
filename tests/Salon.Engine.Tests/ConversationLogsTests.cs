using System.Text.Json;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>A writer that stands for another process writes with <see cref="EventStore.Append"/>, past the reader.</summary>
public sealed class ConversationLogsTests : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private string Log => Path.Combine(_folder.Path, ConversationHost.LogFile);

    private ConversationSettings Settings => new(_folder.Path, _folder.Path, "", "");

    private static string Line(long seq, string text = "Words.") =>
        SalonJson.SerializeEvent(new Said { Seq = seq, At = At, From = ConversationState.Human, Text = text });

    private static string Passable(long seq) => $"{{\"type\":\"fromTheFuture\",\"seq\":{seq},\"passable\":true}}";

    private void Write(params string[] lines) => File.WriteAllText(Log, string.Concat(lines.Select(line => line + "\n")));

    private void Elsewhere(long seq, string text = "Elsewhere.") =>
        new EventStore(Log).Append(new Said { Seq = seq, At = At, From = ConversationState.Human, Text = text });

    private IReadOnlyList<long> Numbers() => [.. File.ReadAllLines(Log).Select(line => JsonDocument.Parse(line).RootElement.GetProperty("seq").GetInt64())];

    private ConversationState FollowedAsFoldedAfresh()
    {
        var followed = ConversationHost.Read(_folder.Path);
        var fresh = ConversationState.Fold(new EventStore(Log).ReadFrom(0).Events);
        Assert.Equal(fresh.Lines, followed.Lines);
        Assert.Equal(fresh.LastSeq, followed.LastSeq);
        return followed;
    }

    [Fact]
    public void An_append_reads_as_much_of_a_very_long_log_as_of_a_short_one()
    {
        long Cost(string name, int between)
        {
            var folder = Path.Combine(_folder.Path, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(
                Path.Combine(folder, ConversationHost.LogFile),
                string.Concat(new[] { Line(1) }.Concat(Enumerable.Range(2, between).Select(seq => Line(seq))).Append(Line(5000)).Select(line => line + "\n")));
            ConversationHost.Read(folder);
            // A time that stands, so that the lines an append reads back are as long in both logs.
            var host = TestEngine.Conversations(time: new HandTime { From = At });
            var settings = new ConversationSettings(folder, folder, "", "");

            var before = ConversationLogs.BytesRead(folder);
            host.Say(settings, ConversationState.Human, "One more.");
            Assert.True(host.SayDrafted(settings, "Drafted.", new DraftActs.Send("s", "d1", false)));
            Assert.True(host.RecordIf(settings, _ => true, new ForkAnswered { Id = "f", Words = "Yes.", By = ConversationState.Human }));
            return ConversationLogs.BytesRead(folder) - before;
        }

        Assert.Equal(Cost("short", 0), Cost("long", 4000));
    }

    [Fact]
    public void A_look_after_another_writers_append_reads_the_new_line_and_only_the_first_and_last_lines_read()
    {
        Write([.. Enumerable.Range(1, 500).Select(seq => Line(seq))]);
        ConversationHost.Read(_folder.Path);
        Elsewhere(501);
        var lines = File.ReadAllLines(Log);
        var before = ConversationLogs.BytesRead(_folder.Path);

        ConversationHost.Read(_folder.Path);

        Assert.Equal(lines[0].Length + 1 + lines[^2].Length + 1 + lines[^1].Length + 1, ConversationLogs.BytesRead(_folder.Path) - before);
        Assert.Equal(501, FollowedAsFoldedAfresh().Lines.Count);
    }

    [Fact]
    public void A_quiet_conversation_is_not_folded_again_and_a_line_added_is_then_seen()
    {
        Assert.Empty(ConversationHost.Read(_folder.Path).Lines);
        Write(Line(1));
        var first = ConversationHost.Read(_folder.Path);

        Assert.Same(first, ConversationHost.Read(_folder.Path));

        Elsewhere(2);
        Assert.Equal(2, ConversationHost.Read(_folder.Path).Lines.Count);
    }

    [Fact]
    public void An_event_another_writer_appends_between_two_of_a_hosts_is_counted_and_read()
    {
        var host = TestEngine.Conversations();
        host.Say(Settings, ConversationState.Human, "One.");
        Elsewhere(2);

        Assert.Equal(3, host.Say(Settings, ConversationState.Human, "Three."));

        Assert.Equal(3, FollowedAsFoldedAfresh().Lines.Count);
    }

    [Fact]
    public async Task Two_writers_at_once_get_numbers_of_their_own()
    {
        Task Writer() => Task.Run(() =>
        {
            var host = TestEngine.Conversations();
            for (var i = 0; i < 25; i++)
            {
                host.Say(Settings, ConversationState.Human, "Words.");
                ConversationHost.Read(_folder.Path);
            }
        });

        await Task.WhenAll(Writer(), Writer());

        Assert.Equal(Enumerable.Range(1, 50).Select(seq => (long)seq), Numbers());
        Assert.Equal(50, FollowedAsFoldedAfresh().Lines.Count);
    }

    [Fact]
    public void A_number_stays_above_a_skipped_passable_line()
    {
        var host = TestEngine.Conversations();
        Write(Line(1), Passable(9));
        Assert.Equal(1, ConversationHost.Read(_folder.Path).LastSeq);

        host.SayDrafted(Settings, "Drafted.", new DraftActs.Send("s", "d1", false));
        // One skipped line that a look has kept before the append, and then one with no newline yet.
        File.AppendAllText(Log, Passable(20) + "\n");
        ConversationHost.Read(_folder.Path);
        var second = host.Say(Settings, ConversationState.Human, "Said.");
        File.AppendAllText(Log, Passable(30));

        Assert.Equal(21, second);
        Assert.Equal(31, host.Say(Settings, ConversationState.Human, "Said again."));
        Assert.Equal([1L, 9L, 10L, 20L, 21L, 30L, 31L], Numbers());
        FollowedAsFoldedAfresh();
    }

    [Fact]
    public void A_last_line_cut_short_is_left_out_and_cut_off_by_the_next_append()
    {
        var host = TestEngine.Conversations();
        Write(Line(1));
        File.AppendAllText(Log, Line(2)[..20]);
        Assert.Single(FollowedAsFoldedAfresh().Lines);

        Assert.Equal(2, host.Say(Settings, ConversationState.Human, "Two."));

        Assert.Equal(["Words.", "Two."], FollowedAsFoldedAfresh().Lines.Select(line => line.Text));
    }

    [Fact]
    public void A_last_line_without_its_newline_counts_for_an_append_and_is_read_once_when_it_is_complete()
    {
        var host = TestEngine.Conversations();
        Write(Line(1));
        File.AppendAllText(Log, SalonJson.SerializeEvent(new Said { Seq = 2, At = At, From = ConversationState.Human, Text = "Two.", Draft = "d1" }));
        Assert.Single(ConversationHost.Read(_folder.Path).Lines);

        Assert.False(host.SayDrafted(Settings, "Two.", new DraftActs.Send("s", "d1", false)));
        Assert.False(ConversationHost.HoldsDraft(_folder.Path, "d1"));
        Assert.Equal(3, host.Say(Settings, ConversationState.Human, "Three."));

        Assert.Equal([1L, 2L, 3L], FollowedAsFoldedAfresh().Lines.Select(line => line.Seq));
        Assert.True(ConversationHost.HoldsDraft(_folder.Path, "d1"));
    }

    [Fact]
    public void A_shortened_log_is_read_again_from_its_start_and_a_log_that_is_gone_reads_as_empty()
    {
        Write(Line(1), Line(2), Line(3));
        ConversationHost.Read(_folder.Path);

        Write(Line(1));
        Assert.Single(FollowedAsFoldedAfresh().Lines);

        File.Delete(Log);
        Assert.Empty(ConversationHost.Read(_folder.Path).Lines);
    }

    [Theory]
    [InlineData("Another first line.")]
    [InlineData("Words.")]
    public void A_log_replaced_by_a_longer_one_is_read_again_from_its_start(string first)
    {
        Write(Line(1), Line(2), Line(3));
        ConversationHost.Read(_folder.Path);

        // With the same first line, only the lines after it tell the two logs apart.
        Write(Line(1, first), Line(2, "Replaced, and longer than it was."), Line(3), Line(4));

        Assert.Equal(4, FollowedAsFoldedAfresh().Lines.Count);
    }

    [Fact]
    public void An_append_accepts_a_line_that_a_look_stops_at_where_the_whole_read_does()
    {
        Write(Line(1), Line(2).Replace("\"Words.\"", "null"), Line(3));
        Assert.Single(FollowedAsFoldedAfresh().Lines);

        Assert.Equal(4, TestEngine.Conversations().Say(Settings, ConversationState.Human, "Four."));

        Assert.Single(FollowedAsFoldedAfresh().Lines);
    }

    [Fact]
    public void An_append_to_a_log_with_a_damaged_line_is_refused()
    {
        Write(Line(1), "not json", Line(3));
        ConversationHost.Read(_folder.Path);

        Assert.ThrowsAny<JsonException>(() => TestEngine.Conversations().Say(Settings, ConversationState.Human, "Four."));
    }
}
