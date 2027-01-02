using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A follow-up record the person failed: what the Desk is told, and what a merged mend does to it.</summary>
public sealed class RecordMendTests : IDisposable
{
    private static readonly Address One = new("TST", "FU", 1);
    private static readonly Address Two = new("TST", "FU", 2);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    private string _key = "";

    /// <summary>The commit of the work the records follow.</summary>
    private string _work = "";

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <summary>Two records on main, neither due for 14 days.</summary>
    private SimulatedTestRepo Recorded()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write("src/work.txt", "work");
        repo.Commit("The work");
        _work = repo.Head();
        foreach (var (address, title) in new[] { (One, "Watch the import"), (Two, "Watch the export") })
        {
            FollowUpRecords.Write(repo.Root, new FollowUpRecord
            {
                Address = address, Title = title, Follows = new Address("TST", "TK", 1), Commits = [_work[..12]],
                Try = "Read the log.", Judge = "No row is skipped.", Days = 14,
            });
            repo.CommitPath(FollowUpRecord.PathOf(address), "A record");
        }

        _key = new RepositoryList(_data.Path, repo.Source).Add(repo.Root).Key;
        return repo;
    }

    private static IRepository Repository(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static void Fail(SimulatedTestRepo repo, Address record, string note) =>
        new FollowUpMarks(TimeProvider.System).Mark(Repository(repo), record, FollowUpMarkKind.Failed, PlanMarksDone.ByCommand, note);

    private static string Text(SimulatedTestRepo repo, Address record) => File.ReadAllText(Path.Combine(repo.Root, FollowUpRecord.PathOf(record)));

    private static FollowUpRecord Record(SimulatedTestRepo repo, Address record) => FollowUpRecord.Read(record, Text(repo, record))!;

    private static FollowUp At(SimulatedTestRepo repo, Address record)
    {
        var repository = Repository(repo);
        var read = FollowUpRecords.Read(repository, repository.Head()).Records.Single(one => one.Record.Address == record);
        return FollowUps.Of(read.Record, read.Arrived, DateTimeOffset.UtcNow)!;
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, _key, repo.Root, repo.Source);

    private DeskRoom Room(SimulatedTestRepo repo) =>
        TestEngine.DeskRoom(_data.Path, _key, repo.Root, ["direct", "reviewed"], "model-a", sourceControl: repo.Source);

    private ConversationHost Host(params FakeReply[] replies) =>
        TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] }));

    private IReadOnlyList<string> Told(SimulatedTestRepo repo) =>
        [.. ConversationHost.Read(Room(repo).Settings.Directory).Lines.Where(line => line.From == ConversationState.Salon).Select(line => line.Text)];

    private async Task<string> Propose(SimulatedTestRepo repo, string mends, string builds = "")
    {
        var tools = Room(repo).Tools(Host());
        var select = DeskFixture.Propose("Mend it", "Mend the fault", "direct", "0", "No task shares a file.", "src/**", builds: builds, mends: mends);
        return (await tools.CallAsync(Desk.ProposeTask, select, CancellationToken.None)).Text;
    }

    private async Task DeskTurn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var room = Room(repo);
        var host = Host(replies);
        Assert.True(await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue));
    }

    private static FakeReply PassUp(Address record, string line) =>
        new() { When = "failed", ToolCalls = [new() { Tool = Escalations.Tool, Select = [$"{record}", line] }] };

    private void Decide(SimulatedTestRepo repo, string proposal, bool approved, string? task = null) =>
        Host().Record(Room(repo).Settings, new ProposalDecided { Id = proposal, Approved = approved, TaskId = task });

    /// <summary>A mend's task, proposed, approved and waiting at its gate.</summary>
    private async Task<Driver> MendTask(SimulatedTestRepo repo, Address record, FakeAttempt? work = null)
    {
        Assert.Contains("TST-PR-1", await Propose(repo, $"{record}"));
        var driver = repo.DriverWithChecks(new FakeProvider(Script(work ?? Passing)));
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "m" })).Outcome);
        Decide(repo, "TST-PR-1", approved: true, task: "m");
        return driver;
    }

    private static async Task Merge(Driver driver)
    {
        await driver.DecideAsync("m", approve: true);
        await driver.MergeAsync("m");
    }

    private BuildWork Work(SimulatedTestRepo repo, string build) =>
        new(TestEngine.Of<LandedWork>(repo.Source), new RunningBuild(build[..12], build));

    private FolderTaskFeed Feed(SimulatedTestRepo repo, BuildWork? builds = null) => new(
        new FixedRepositories(new ListedRepository(_key, repo.Root)), NullLogger<FolderTaskFeed>.Instance, repo.Source,
        TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, _data.Path,
        TestEngine.Of<SpendingLimitFactory>(repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source),
        isRepository: Directory.Exists, builds: builds);

    private static FollowUp Shows(FolderTaskFeed feed, Func<FollowUp, bool> seen)
    {
        Assert.True(SpinWait.SpinUntil(
            () => { feed.Refresh(); return feed.FollowUps.Any(one => one.FollowUp.Address == $"{One}" && seen(one.FollowUp)); }, TimeSpan.FromSeconds(30)));
        return feed.FollowUps.Single(one => one.FollowUp.Address == $"{One}").FollowUp;
    }

    [Fact]
    public async Task A_failed_record_reaches_the_desk_and_a_merged_mend_is_written_into_it_once()
    {
        using var repo = Recorded();
        var feed = Feed(repo);
        Fail(repo, One, "Rows are skipped.");

        Assert.NotNull(News(repo).Pass());
        var told = Assert.Single(Told(repo));
        Assert.Contains("TST-FU-1", told);
        Assert.Contains("Rows are skipped.", told);
        Assert.Contains("without `builds`", await Propose(repo, "TST-FU-1", builds: "TST-PL-1a"));
        Assert.Contains("no standing failure", await Propose(repo, "TST-FU-2"));

        var driver = await MendTask(repo, One);
        Assert.Contains("Proposal TST-PR-1 mends TST-FU-1 and is still open", await Propose(repo, "TST-FU-1"));
        await DeskTurn(repo, PassUp(One, "A mend is proposed."));
        News(repo).Pass();

        var open = Shows(feed, followUp => followUp.Mending == "m" && followUp.Line.Length > 0);
        Assert.Equal((FollowUpState.Failed, "A mend is proposed."), (open.State, open.Line));
        Assert.Empty(Record(repo, One).Mends);

        await Merge(driver);
        var merged = repo.Head();
        var committed = Text(repo, One);
        repo.Write(FollowUpRecord.PathOf(One), committed + "Mine, not committed.\n");
        News(repo).Pass();

        Assert.Equal(merged, repo.Head());
        repo.Write(FollowUpRecord.PathOf(One), committed);
        News(repo).Pass();
        News(repo).Pass();

        var mend = Assert.Single(Record(repo, One).Mends);
        Assert.Equal((0, "m"), (mend.Failure, mend.Task));
        Assert.Contains($" m {mend.Commit}\n", Text(repo, One));
        Assert.Single(Told(repo));
        var mended = At(repo, One);
        Assert.Equal((FollowUpState.Ready, "Mended, try again"), (mended.State, mended.Said));
        Assert.Equal("Rows are skipped.", Assert.Single(mended.Failures).Note);
        Assert.Null(Shows(feed, followUp => followUp.State == FollowUpState.Ready).Mending);
        var listed = await InProcessSalon.RunAsync(repo.Root, _data.Path, repo.Source, ["followup", "list"]);
        Assert.Contains("TST-FU-1  Mended, try again", listed.Output);
        Assert.Contains("no standing failure", await Propose(repo, "TST-FU-1"));

        Fail(repo, One, "Still skipped.");
        Assert.NotNull(News(repo).Pass());

        var again = Told(repo)[^1];
        Assert.Contains("Still skipped.", again);
        Assert.Contains("Rows are skipped.", again);
        Assert.Equal((FollowUpState.Failed, null), (At(repo, One).State, At(repo, One).Mend));
        Assert.Single(Record(repo, One).Mends);
        Assert.Contains("TST-PR-2", await Propose(repo, "TST-FU-1"));
    }

    [Fact]
    public async Task A_follow_up_a_task_left_is_merged_failed_mended_and_completed()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        _key = new RepositoryList(_data.Path, repo.Source).Add(repo.Root).Key;
        var left = Passing with { ToolCalls = [new() { Tool = LeaveFollowUp.Tool, Select = ["Watch the import", "Read the log.", "No row is skipped.", ""] }] };
        var first = repo.DriverWithChecks(new FakeProvider(Script(left)));
        var task = await first.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "first" });
        await first.DecideAsync(task.TaskId, approve: true);
        Assert.Equal((FollowUpState.Ready, "Watch the import"), (At(repo, One).State, Record(repo, One).Title));

        Fail(repo, One, "Rows are skipped.");
        Assert.NotNull(News(repo).Pass());
        var mend = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/mend.txt"] = "mended" } };
        await Merge(await MendTask(repo, One, mend));
        News(repo).Pass();
        Assert.Equal("m", Assert.Single(Record(repo, One).Mends).Task);
        new FollowUpMarks(TimeProvider.System).Mark(Repository(repo), One, FollowUpMarkKind.Done, PlanMarksDone.ByCommand, "");

        var listed = await InProcessSalon.RunAsync(repo.Root, _data.Path, repo.Source, ["followup", "list"]);
        Assert.DoesNotContain("TST-FU-1", listed.Output);
    }

    [Fact]
    public async Task Each_failed_record_is_told_once_and_a_mend_of_one_leaves_the_other_failed()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        Fail(repo, Two, "The file is empty.");

        News(repo).Pass();
        News(repo).Pass();

        var told = Told(repo);
        Assert.Equal(2, told.Count);
        Assert.Single(told, text => text.Contains("TST-FU-1") && text.Contains("Rows are skipped."));
        Assert.Single(told, text => text.Contains("TST-FU-2") && text.Contains("The file is empty."));

        await Merge(await MendTask(repo, One));
        News(repo).Pass();

        Assert.Equal((FollowUpState.Ready, FollowUpState.Failed), (At(repo, One).State, At(repo, Two).State));
        Assert.Empty(Record(repo, Two).Mends);
    }

    [Fact]
    public async Task A_mend_whose_proposal_is_declined_leaves_the_record_failed()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        Assert.Contains("TST-PR-1", await Propose(repo, "TST-FU-1"));
        Decide(repo, "TST-PR-1", approved: false);

        News(repo).Pass();

        Assert.Equal(FollowUpState.Failed, At(repo, One).State);
        Assert.Contains("TST-PR-2", await Propose(repo, "TST-FU-1"));
    }

    [Fact]
    public async Task A_mend_merged_into_another_branch_leaves_the_record_failed()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        var driver = await MendTask(repo, One);
        repo.CreateBranch("elsewhere");
        repo.CheckOutBranch("elsewhere");
        await Merge(driver);
        repo.CheckOutBranch("main");

        News(repo).Pass();

        Assert.Empty(Record(repo, One).Mends);
        Assert.Equal(FollowUpState.Failed, At(repo, One).State);
    }

    [Fact]
    public void Nothing_is_told_while_a_salon_branch_is_checked_out()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        repo.StartBranch("tst/tk-2");

        News(repo).Pass();
        Assert.Empty(Told(repo));

        repo.CheckOutBranch("main");
        News(repo).Pass();
        Assert.Single(Told(repo));
    }

    [Fact]
    public async Task A_merged_mend_waits_to_be_written_while_a_salon_branch_or_no_branch_is_checked_out()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        await Merge(await MendTask(repo, One));

        repo.StartBranch("tst/tk-2");
        News(repo).Pass();
        Assert.Empty(Record(repo, One).Mends);

        repo.CheckOutBranch("main");
        repo.DetachHead();
        News(repo).Pass();
        Assert.Empty(Record(repo, One).Mends);

        repo.CheckOutBranch("main");
        News(repo).Pass();
        Assert.Single(Record(repo, One).Mends);
    }

    [Fact]
    public async Task An_open_mend_of_an_earlier_failure_still_refuses_another()
    {
        using var repo = Recorded();
        Fail(repo, One, "First.");
        Assert.Contains("TST-PR-1", await Propose(repo, "TST-FU-1"));

        Fail(repo, One, "Second.");

        Assert.Contains("Proposal TST-PR-1 mends TST-FU-1 and is still open", await Propose(repo, "TST-FU-1"));
    }

    [Fact]
    public async Task A_build_is_said_to_hold_a_mended_records_work_only_with_the_mend()
    {
        using var repo = Recorded();
        Fail(repo, One, "Rows are skipped.");
        var before = repo.Head();
        await Merge(await MendTask(repo, One));
        var merged = repo.Head();
        News(repo).Pass();

        BuildHolding? Of(Address record, string build) => Work(repo, build).With(Repository(repo), At(repo, record)).Build;
        Assert.Equal(new BuildHolding(before[..12], false), Of(One, before));
        Assert.Equal(new BuildHolding(merged[..12], true), Of(One, merged));
        // The other is not due, so nobody is to try it.
        Assert.Null(Of(Two, merged));
        Assert.Equal(new BuildHolding(before[..12], false), Shows(Feed(repo, Work(repo, before)), followUp => followUp.Build is not null).Build);
    }

    [Fact]
    public void A_record_with_no_mend_entry_is_read_as_before()
    {
        var read = FollowUpRecord.Read(One,
            "# TST-FU-1 Watch the import\n\nFollows: TST-TK-1\nCommits: \nDue after days: 14\n\n## What to try or measure\n\nRead the log.\n\n"
            + "## How to tell good from bad\n\nNo row is skipped.\n\n## Marks\n\n- failed 2026-12-01T10:00:00.0000000+00:00 command test\n  > Rows are skipped.\n")!;

        Assert.Equal(("Rows are skipped.", 0), (Assert.Single(read.Marks).Note, read.Standing));
        Assert.Empty(read.Mends);
    }
}
