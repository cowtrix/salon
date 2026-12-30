using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>What a refresh asks of tasks that have ended, held by counts over the large world, and what it may not miss.</summary>
public sealed class FinishedCountsTests : IDisposable
{
    private const int Ended = 8;

    private readonly SimulatedTestRepo _repo = LargeWorld.OnSimulated();
    private readonly SteppedTime _time = new();
    private readonly FolderTaskFeed _feed;

    public FinishedCountsTests() => _feed = SimulatedFeeds.Feed(_repo, _repo.Source, _time);

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void A_quiet_refresh_asks_of_each_ended_task_one_stat_of_its_log_and_one_listing_of_its_folder()
    {
        const int Plans = 2;
        _feed.Open();
        _feed.Refresh();
        var before = Quiet();

        var ended = AddEnded(Plans);
        Keep(ended.Tasks[0], "kept");
        // Left by a driver that died: this process's number, with a start that is not its own.
        File.WriteAllText(
            Path.Combine(Folder(ended.Tasks[1]), TaskLock.OwnerFile),
            JsonSerializer.Serialize(new { processId = Environment.ProcessId, startedAt = DateTimeOffset.UnixEpoch }));
        _feed.Refresh();
        _feed.Refresh();

        Assert.Equal(
            before with
            {
                LogStats = before.LogStats + Ended,
                Listings = before.Listings + Ended,
                // Whether the process written down still lives is in no file.
                DrivenAsks = before.DrivenAsks + 1,
                // The large world's plan and the ended ones, each asked about once.
                PlanLogStats = 1 + Plans,
            },
            Quiet());
    }

    [Fact]
    public void A_finished_task_that_another_process_takes_further_is_no_longer_shown_finished()
    {
        var id = Followed();
        Assert.True(Shown(id).Finished);

        // As salon appends, which removes the task's record.
        new EventStore(Log(id)).Append(new MergeReopened { Seq = 11 });

        Assert.True(_feed.Refresh());
        Assert.False(Shown(id).Finished);
    }

    [Fact]
    public void The_timer_leaves_ended_tasks_alone_between_its_looks_at_them_and_shows_at_the_next_what_moved()
    {
        var id = Followed();
        long Listings(Func<bool> read)
        {
            var before = _feed.Reads.FolderListings;
            read();
            return _feed.Reads.FolderListings - before;
        }

        Assert.Equal(Listings(_feed.Refresh) - Ended, Listings(_feed.Tick));

        new EventStore(Log(id)).Append(new MergeReopened { Seq = 11 });
        _feed.Tick();
        Assert.True(Shown(id).Finished);

        _time.Advance((int)FolderTaskFeed.EndedInterval.TotalMilliseconds);
        Assert.True(_feed.Tick());
        Assert.False(Shown(id).Finished);
    }

    [Fact]
    public void A_driver_that_takes_a_finished_task_up_is_shown()
    {
        var id = Followed();
        Assert.Null(Shown(id).DrivenBy);

        using var held = TaskLock.Take(Folder(id), id);

        Assert.True(_feed.Refresh());
        Assert.Equal(Environment.ProcessId, Shown(id).DrivenBy);
    }

    [Fact]
    public void Each_move_kept_by_hand_on_a_finished_task_is_shown_by_the_next_refresh()
    {
        var id = Followed(new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Which?", Blocks = "Nothing.", Seq = 11 });

        Keep(id, "first");
        Assert.True(_feed.Refresh());
        Assert.Equal(["first"], Replies(id));

        // Added to a file that is there already.
        Keep(id, "second");
        Assert.True(_feed.Refresh());
        Assert.Equal(["first", "second"], Replies(id));
    }

    // The listing stands in for reading the kept moves, so it has to be right as soon as a write has ended.
    [Fact]
    public void The_listing_of_a_task_folder_gives_the_kept_moves_length_and_time_as_soon_as_a_write_has_ended()
    {
        var id = AddEnded().Tasks[0];
        var archive = _repo.Archive();

        for (var i = 0; i < 20; i++)
        {
            Keep(id, $"reply {i}");

            // Listed first: asking the file itself could bring its folder up to date.
            var listed = archive.Files(id).Replies;
            var file = new FileInfo(Path.Combine(Folder(id), KeptReplies.File));
            Assert.Equal((file.Length, file.LastWriteTimeUtc), listed);
        }
    }

    private sealed record Cost(long LogStats, long Listings, long DrivenAsks, long LogOpens, long Identities, long Kept, long PlanLogStats);

    /// <summary>What a refresh with nothing moved reads.</summary>
    private Cost Quiet()
    {
        var reads = _feed.Reads;
        Cost Read() => new(reads.LogStats, reads.FolderListings, reads.DrivenAsks, reads.LogOpens, reads.Identities, reads.Kept, reads.PlanLogStats);
        var was = Read();
        _time.Advance(100);
        Assert.False(_feed.Refresh());
        var now = Read();
        return new(
            now.LogStats - was.LogStats, now.Listings - was.Listings, now.DrivenAsks - was.DrivenAsks, now.LogOpens - was.LogOpens,
            now.Identities - was.Identities, now.Kept - was.Kept, now.PlanLogStats - was.PlanLogStats);
    }

    private LargeWorld.EndedWork AddEnded(int plans = 0) => LargeWorld.AddEnded(
        _repo.Root, (path, text) => _repo.Write(path, text), message => _repo.Commit(message), () => _repo.Head(),
        Engine.Tests.SimulatedTestRepo.DefaultConfig.Models, Ended, plans);

    /// <summary>A merged task the feed has read and then found unmoved, with <paramref name="then"/> at the end of its log.</summary>
    private string Followed(TaskEvent? then = null)
    {
        var id = AddEnded().Tasks[0];
        if (then is not null)
        {
            File.AppendAllText(Log(id), Line(then));
        }

        _feed.Open();
        _feed.Refresh();
        Assert.True(Shown(id).Stripped);
        return id;
    }

    private TaskView Shown(string id) => _feed.Find("sim", id)!;

    private IEnumerable<string> Replies(string id) => Assert.Single(Shown(id).Questions).Replies.Select(r => r.Text);

    private void Keep(string id, string reply) =>
        new KeptReplies(Folder(id)).Keep(new QuestionReplied { Question = 11, Text = reply, By = "person", KeptAs = reply });

    private string Folder(string id) => Path.Combine(Driver.TasksDirectory(_repo.Root), id);

    private string Log(string id) => Path.Combine(Folder(id), "events.jsonl");

    private static string Line(TaskEvent e) => SalonJson.SerializeEvent(e) + "\n";
}
