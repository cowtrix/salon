using Salon.Core;

namespace Salon.Engine.Tests;

public class FollowUpRecordTests
{
    private static readonly Address One = new("TST", "FU", 1);
    private static readonly string Document = FollowUpRecord.PathOf(One);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Merged = Noon.AddDays(3);

    /// <summary>A record committed on a branch at noon and merged into main three days later.</summary>
    /// <param name="onTheBranch">Run while the branch is still checked out.</param>
    private static SimulatedTestRepo Recorded(HandTime clock, string follows = "TK", Action<SimulatedTestRepo>? onTheBranch = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Clock = clock;
        repo.StartBranch("work");
        FollowUpRecords.Write(repo.Root, new FollowUpRecord
        {
            Address = One, Title = "Watch the import", Follows = new Address("TST", follows, 1),
            Try = "Read the log.", Judge = "No row is skipped.", Days = 14,
        });
        repo.CommitPath(Document, "The work");
        onTheBranch?.Invoke(repo);
        repo.CheckOutBranch("main");
        clock.Advance(Merged - Noon);
        repo.NeverFastForwardOnMerge();
        repo.MergeByHand("work");
        return repo;
    }

    /// <summary>The follow-up as it is read afresh, which is what a restart reads.</summary>
    private static FollowUp? At(SimulatedTestRepo repo, DateTimeOffset now)
    {
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        var read = Assert.Single(FollowUpRecords.Read(repository, repository.Head()).Records);
        return FollowUps.Of(read.Record, read.Arrived, now);
    }

    private static void Mark(SimulatedTestRepo repo, TimeProvider clock, FollowUpMarkKind kind, string note) =>
        new FollowUpMarks(clock).Mark(PlanLandings.Open(repo.Root, repo.Source), One, kind, PlanMarksDone.ByCommand, note);

    private static void Refused(SimulatedTestRepo repo, string why, FollowUpMarkKind kind, string note)
    {
        var before = (repo.Head(), File.ReadAllText(Path.Combine(repo.Root, Document)));

        var refused = Assert.Throws<SalonSetupException>(() => Mark(repo, TimeProvider.System, kind, note));

        Assert.Contains(why, refused.Message);
        Assert.Equal(before, (repo.Head(), File.ReadAllText(Path.Combine(repo.Root, Document))));
    }

    [Theory]
    [InlineData("TK")]
    [InlineData("PL")]
    public void A_record_is_due_its_days_after_the_merge_that_brought_it_and_a_mark_does_not_start_them_again(string follows)
    {
        var clock = new HandTime { From = Noon };
        using var repo = Recorded(clock, follows);

        Assert.Equal(FollowUpState.NotYetDue, At(repo, Merged.AddDays(14).AddSeconds(-1))!.State);
        Assert.Equal(FollowUpState.Ready, At(repo, Merged.AddDays(14))!.State);

        clock.Advance(TimeSpan.FromDays(5));
        var before = repo.Head();
        Mark(repo, clock, FollowUpMarkKind.Failed, "Rows are skipped.");

        var failed = At(repo, clock.GetUtcNow())!;
        Assert.Equal((FollowUpState.Failed, Merged.AddDays(14)), (failed.State, failed.Due));
        Assert.Equal("Rows are skipped.", Assert.Single(failed.Failures).Note);
        Assert.Equal(before, PlanLandings.Open(repo.Root, repo.Source).Log(repo.Head(), 2)[1].Commit);
        Assert.Empty(repo.ChangedPaths());

        Mark(repo, clock, FollowUpMarkKind.Dropped, "Not worth it.");
        Assert.Null(At(repo, clock.GetUtcNow()));
    }

    [Fact]
    public void A_record_read_on_its_branch_before_the_merge_still_arrives_with_the_merge()
    {
        var known = new Dictionary<Address, (string, string, DateTimeOffset)>();
        DateTimeOffset? Arrived(SimulatedTestRepo repo)
        {
            var repository = PlanLandings.Open(repo.Root, repo.Source);
            return Assert.Single(FollowUpRecords.Read(repository, repository.Head(), known).Records).Arrived;
        }

        DateTimeOffset? onTheBranch = null;
        using var repo = Recorded(new HandTime { From = Noon }, onTheBranch: branch => onTheBranch = Arrived(branch));

        Assert.Equal((Noon, Merged), (onTheBranch, Arrived(repo)));
    }

    [Fact]
    public void A_mark_that_is_refused_commits_nothing_and_leaves_the_record_as_it_was()
    {
        using var repo = Recorded(new HandTime { From = Noon });

        Refused(repo, "needs a note", FollowUpMarkKind.Failed, " ");
        Refused(repo, "no failure that stands", FollowUpMarkKind.Dropped, "Not worth it.");

        repo.StartBranch("tst/tk-2");
        Refused(repo, "Branch tst/tk-2 is checked out", FollowUpMarkKind.Done, "");
        repo.CheckOutBranch("main");
        repo.DetachHead();
        Refused(repo, "on no branch", FollowUpMarkKind.Done, "");
        repo.CheckOutBranch("main");

        var committed = File.ReadAllText(Path.Combine(repo.Root, Document));
        repo.Write(Document, committed + "Mine, not committed.\n");
        Refused(repo, "commit", FollowUpMarkKind.Done, "");
        repo.Write(Document, committed);

        Mark(repo, TimeProvider.System, FollowUpMarkKind.Done, "");
        Refused(repo, "already marked done", FollowUpMarkKind.Done, "");
    }

    [Theory]
    [InlineData("TK", FollowUpMarkKind.Done)]
    [InlineData("PL", FollowUpMarkKind.Dropped)]
    public async Task The_pages_acts_mark_a_record_in_a_commit_each_with_who_and_the_note(string follows, FollowUpMarkKind last)
    {
        using var repo = Recorded(new HandTime { From = Noon }, follows);
        var page = PlanMovesTests.Moves(repo);
        var start = repo.Head();

        var early = await page.MarkFollowUpAsync("atlas", One, FollowUpMarkKind.Dropped, "Not worth it.");
        Assert.False(early.Done, early.Message);
        Assert.Equal(start, repo.Head());

        var failed = await page.MarkFollowUpAsync("atlas", One, FollowUpMarkKind.Failed, "Rows are skipped.");
        Assert.True(failed.Done, failed.Message);
        var ended = await page.MarkFollowUpAsync("atlas", One, last, "Seen enough.");
        Assert.True(ended.Done, ended.Message);

        var repository = PlanLandings.Open(repo.Root, repo.Source);
        var marks = Assert.Single(FollowUpRecords.Read(repository, repository.Head()).Records).Record.Marks;
        Assert.Equal(
            [(FollowUpMarkKind.Failed, "Rows are skipped.", "test", PlanMarksDone.ByPage), (last, "Seen enough.", "test", PlanMarksDone.ByPage)],
            marks.Select(mark => (mark.Kind, mark.Note, mark.By, mark.How)));
        Assert.Equal(start, repository.Log(repo.Head(), 3)[2].Commit);
        Assert.Empty(repo.ChangedPaths());
    }

    [Fact]
    public async Task The_command_marks_a_record_and_lists_what_is_left()
    {
        using var repo = Recorded(new HandTime { From = Noon });
        var data = repo.NewFolder();
        Task<(int ExitCode, string Output)> Salon(params string[] line) => InProcessSalon.RunAsync(repo.Root, data, repo.Source, ["followup", .. line]);

        Assert.Contains("Watch the import", (await Salon("list")).Output);
        var failed = await Salon("fail", "TST-FU-1", "--note", "Rows are skipped.");
        Assert.True(failed.ExitCode == 0, failed.Output);
        Assert.Contains("TST-FU-1  failed", (await Salon("list")).Output);
        var dropped = await Salon("drop", "TST-FU-1", "--note", "Not worth it.");
        Assert.True(dropped.ExitCode == 0, dropped.Output);
        Assert.DoesNotContain("Watch the import", (await Salon("list")).Output);
    }
}
