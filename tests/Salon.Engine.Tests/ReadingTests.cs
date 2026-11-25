using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>Reading a log while it grows, as the web page does.</summary>
public sealed class EventReadingTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    private string LogPath => Path.Combine(_directory, "events.jsonl");

    private EventStore Store => new(LogPath);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static AgentOutput Said(int seq) => new() { StepId = "s", Attempt = 1, Kind = "text", Text = $"line {seq} é", Seq = seq };

    [Fact]
    public void A_log_that_does_not_exist_reads_as_empty()
    {
        var read = Store.ReadFrom(0);

        Assert.Empty(read.Events);
        Assert.Equal(0, read.Offset);
        Assert.Null(read.Problem);
    }

    [Fact]
    public void Each_read_returns_what_was_added_since_the_offset_it_was_given()
    {
        Store.Append(Said(1));
        Store.Append(Said(2));

        var first = Store.ReadFrom(0);
        var nothing = Store.ReadFrom(first.Offset);
        Store.Append(Said(3));
        var second = Store.ReadFrom(first.Offset);

        Assert.Equal([1, 2], first.Events.Select(e => e.Seq));
        Assert.Equal(new FileInfo(LogPath).Length - Encoding.UTF8.GetByteCount(SalonJson.SerializeEvent(Said(3)) + "\n"), first.Offset);
        Assert.Empty(nothing.Events);
        Assert.Equal(first.Offset, nothing.Offset);
        Assert.Equal("line 3 é", Assert.IsType<AgentOutput>(Assert.Single(second.Events)).Text);
        Assert.Equal(new FileInfo(LogPath).Length, second.Offset);
    }

    [Fact]
    public void A_final_line_still_being_written_is_left_for_a_later_read()
    {
        Store.Append(Said(1));
        var line = SalonJson.SerializeEvent(Said(2));
        File.AppendAllText(LogPath, line[..20]);

        var early = Store.ReadFrom(0);
        File.AppendAllText(LogPath, line[20..] + "\n");
        var late = Store.ReadFrom(early.Offset);

        Assert.Equal([1], early.Events.Select(e => e.Seq));
        Assert.Null(early.Problem);
        Assert.Equal([2], late.Events.Select(e => e.Seq));
    }

    [Fact]
    public void A_line_that_cannot_be_read_ends_the_read_there_and_says_so()
    {
        Store.Append(Said(1));
        File.AppendAllText(LogPath, "this is not an event\n");
        Store.Append(Said(3));

        var read = Store.ReadFrom(0);
        var again = Store.ReadFrom(read.Offset);

        Assert.Equal([1], read.Events.Select(e => e.Seq));
        Assert.NotNull(read.Problem);
        Assert.Equal(Encoding.UTF8.GetByteCount(SalonJson.SerializeEvent(Said(1)) + "\n"), read.Offset);
        Assert.Empty(again.Events);
        Assert.Equal(read.Offset, again.Offset);
        Assert.NotNull(again.Problem);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"seq\":99,\"type\":\"runFinished\",\"outcome\":\"Approved\"}")]
    [InlineData("[1,2]")]
    [InlineData("null")]
    [InlineData("{\"type\":\"stepStarted\",\"stepId\":null,\"attempt\":1,\"baseCommit\":\"x\"}")]
    [InlineData("{\"type\":\"scopeViolation\",\"stepId\":\"s\",\"attempt\":1,\"paths\":null}")]
    [InlineData("{\"type\":\"scopeViolation\",\"stepId\":\"s\",\"attempt\":1,\"paths\":[\"a\",null]}")]
    [InlineData("{\"type\":\"loopIteration\",\"from\":null,\"backTo\":null,\"count\":1}")]
    [InlineData("{\"type\":\"runStarted\",\"runId\":\"r\",\"workflowId\":\"w\",\"baseCommit\":\"c\",\"runBranch\":\"b\",\"task\":null}")]
    [InlineData("{\"type\":\"runStarted\",\"runId\":\"r\",\"workflowId\":\"w\",\"baseCommit\":\"c\",\"runBranch\":\"b\",\"models\":{\"strong\":null}}")]
    [InlineData("{\"type\":\"gateDecided\",\"stepId\":\"g\",\"approved\":true,\"by\":null}")]
    [InlineData("{\"type\":\"checkResult\",\"stepId\":\"c\",\"attempt\":1,\"name\":\"build\",\"exitCode\":0,\"output\":null}")]
    public void Json_that_is_not_an_event_is_an_unreadable_line_too(string line)
    {
        Store.Append(Said(1));
        File.AppendAllText(LogPath, line + "\n");

        var read = Store.ReadFrom(0);

        Assert.Equal([1], read.Events.Select(e => e.Seq));
        Assert.NotNull(read.Problem);
    }

    [Fact]
    public void Events_with_their_optional_members_left_out_or_null_are_read()
    {
        Directory.CreateDirectory(_directory);
        File.AppendAllText(LogPath, "{\"type\":\"stepStarted\",\"stepId\":\"s\",\"attempt\":1,\"baseCommit\":\"x\",\"model\":null}\n{\"type\":\"stepFinished\",\"stepId\":\"s\",\"attempt\":1,\"succeeded\":true}\n{\"type\":\"summaryRecorded\",\"commit\":null}\n");

        var read = Store.ReadFrom(0);

        Assert.Null(read.Problem);
        Assert.Equal(3, read.Events.Count);
    }

    [Fact]
    public void An_offset_past_the_end_says_to_start_again()
    {
        Store.Append(Said(1));

        var read = Store.ReadFrom(10_000);

        Assert.Empty(read.Events);
        Assert.Equal(0, read.Offset);
    }

    [Fact]
    public async Task Appending_and_reading_at_once_loses_nothing_and_refuses_nothing()
    {
        const int Count = 400;
        var writer = Task.Run(() =>
        {
            for (var seq = 1; seq <= Count; seq++)
            {
                Store.Append(Said(seq));
            }
        });

        var seen = new List<long>();
        var offset = 0L;
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (seen.Count < Count && DateTime.UtcNow < deadline)
        {
            var read = Store.ReadFrom(offset);
            Assert.Null(read.Problem);
            seen.AddRange(read.Events.Select(e => e.Seq));
            offset = read.Offset;
        }

        await writer;
        Assert.Equal(Enumerable.Range(1, Count).Select(i => (long)i), seen);
        Assert.Equal(Count, Store.ReadAll().Count);
    }
}

/// <summary>The read-only view of a repository's runs that the web page is built on.</summary>
public class RunArchiveTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static string[] Fingerprint(TestRepo repo) =>
    [
        string.Join('\n', repo.Status()),
        repo.Git("for-each-ref", "--format=%(refname) %(objectname)"),
        repo.Git("worktree", "list", "--porcelain"),
        repo.Git("rev-parse", "HEAD"),
        string.Join('\n', Directory.EnumerateFiles(repo.RunsDirectory, "*", SearchOption.AllDirectories).Order().Select(f => $"{f} {new FileInfo(f).Length}")),
    ];

    private static RunView View(RunArchive archive, string runId) =>
        RunView.Build(runId, archive.Workflow(runId), archive.Events(runId).ReadFrom(0).Events);

    [Fact]
    public async Task It_lists_the_folders_that_are_runs_and_gives_each_ones_workflow()
    {
        using var repo = new TestRepo();
        var first = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "b-run" });
        var second = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new RunOptions { RunId = "a-run" });
        repo.Write("docs/salon/runs/20261124-2150-by-hand/summary.md", "a stage 0 summary");
        repo.Write("docs/salon/runs/half/workflow.json", SalonJson.Serialize(Direct));
        repo.Write("docs/salon/runs/not a run id/workflow.json", SalonJson.Serialize(Direct));
        repo.Write("docs/salon/runs/not a run id/events.jsonl", "");

        var archive = new RunArchive(Path.Combine(repo.Root, "src"));

        Assert.Equal(Path.GetFullPath(repo.Root), archive.Root);
        Assert.Equal([second.RunId, first.RunId], archive.RunIds());
        Assert.Equal("direct", archive.Workflow(first.RunId).Id);
        Assert.Equal("reviewed", archive.Workflow(second.RunId).Id);
        Assert.Equal(repo.Events(first.RunId).Count, archive.Events(first.RunId).ReadFrom(0).Events.Count);
    }

    [Fact]
    public async Task Nothing_is_read_through_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new TestRepo();
        var run = await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions { RunId = "real" });
        var outside = Directory.CreateTempSubdirectory("salon-outside").FullName;
        try
        {
            File.Copy(Path.Combine(run.RunDirectory, "workflow.json"), Path.Combine(outside, "workflow.json"));
            File.Copy(Path.Combine(run.RunDirectory, "events.jsonl"), Path.Combine(outside, "events.jsonl"));
            File.WriteAllText(Path.Combine(outside, "summary.md"), "a secret from outside");
            using (var link = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", Path.Combine(repo.RunsDirectory, "linked"), outside]) { RedirectStandardOutput = true, UseShellExecute = false })!)
            {
                link.WaitForExit();
                Assert.Equal(0, link.ExitCode);
            }

            var archive = new RunArchive(repo.Root);

            Assert.Equal(["real"], archive.RunIds());
            Assert.Contains("stopped: escalated", archive.Record("real", "summary.md", null));
        }
        finally
        {
            Directory.Delete(Path.Combine(repo.RunsDirectory, "linked"));
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task No_run_is_listed_when_the_runs_folder_itself_is_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions { RunId = "real" });
        var moved = Directory.CreateTempSubdirectory("salon-moved").FullName;
        Directory.Delete(moved);
        try
        {
            Directory.Move(repo.RunsDirectory, moved);
            using (var link = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", repo.RunsDirectory, moved]) { RedirectStandardOutput = true, UseShellExecute = false })!)
            {
                link.WaitForExit();
                Assert.Equal(0, link.ExitCode);
            }

            Assert.True(File.Exists(Path.Combine(repo.RunsDirectory, "real", "events.jsonl")));
            Assert.Empty(new RunArchive(repo.Root).RunIds());
        }
        finally
        {
            Directory.Delete(repo.RunsDirectory);
            Directory.Delete(moved, recursive: true);
        }
    }

    [Fact]
    public async Task A_logs_identity_holds_while_it_grows_and_changes_when_it_is_replaced()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new RunOptions { RunId = "run" });
        var archive = new RunArchive(repo.Root);
        var log = Path.Combine(repo.RunsDirectory, "run", "events.jsonl");

        var first = archive.Identity("run");
        await driver.DecideAsync("run", approve: true);
        var grown = archive.Identity("run");
        var lines = File.ReadAllLines(log);
        File.WriteAllText(log, lines[0].Replace("\"runId\":\"run\"", "\"runId\":\"other\"") + "\n" + string.Join('\n', lines.Skip(1)) + "\n");
        var replaced = archive.Identity("run");
        File.WriteAllText(log, lines[0][..30]);

        Assert.NotEqual("", first);
        Assert.Equal(first, grown);
        Assert.NotEqual(first, replaced);
        Assert.Equal("", archive.Identity("run"));
        Assert.Equal("", archive.Identity("no-such-run"));
    }

    [Fact]
    public void A_repository_with_no_runs_folder_has_no_runs()
    {
        using var repo = new TestRepo();

        Assert.Empty(new RunArchive(repo.Root).RunIds());
    }

    [Fact]
    public async Task Records_are_found_on_the_run_branch_or_in_the_run_folder_wherever_the_run_left_them()
    {
        using var repo = new TestRepo();
        var archive = new RunArchive(repo.Root);

        var gate = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "gate" });
        var approvedDriver = repo.Driver(new FakeProvider(Script(Passing)));
        await approvedDriver.StartAsync(Direct, new RunOptions { RunId = "approved" });
        await approvedDriver.DecideAsync("approved", approve: true);
        var rejectedDriver = repo.Driver(new FakeProvider(Script(Passing)));
        await rejectedDriver.StartAsync(Direct, new RunOptions { RunId = "rejected" });
        await rejectedDriver.DecideAsync("rejected", approve: false, reason: "no thanks");
        await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions { RunId = "escalated" });

        string? Summary(string id) => archive.Record(id, "summary.md", View(archive, id).SummaryCommit);
        string? Outcome(string id) => archive.Record(id, "outcome.md", View(archive, id).OutcomeCommit);

        Assert.Equal(repo.Show(gate.RunBranch, Driver.RecordPath("gate", "summary.md")), Summary("gate")!.Trim());
        Assert.Null(Outcome("gate"));
        Assert.Contains("stopped: gate", Summary("approved"));
        Assert.Equal(repo.Show("salon/approved", Driver.RecordPath("approved", "outcome.md")), Outcome("approved")!.Trim());
        Assert.Contains("stopped: gate", Summary("rejected"));
        Assert.Contains("no thanks", Outcome("rejected"));
        Assert.Contains("stopped: escalated", Summary("escalated"));
        Assert.Null(Outcome("escalated"));
    }

    [Fact]
    public async Task The_change_is_gits_diff_from_the_base_to_the_end_of_the_work()
    {
        using var repo = new TestRepo();
        var run = await repo.Driver(new FakeProvider(Script(Writes("src/ok.txt", "pass\n<b>bold</b>\n")))).StartAsync(Direct, new RunOptions());
        var archive = new RunArchive(repo.Root);
        var view = View(archive, run.RunId);

        var change = archive.Change(view.BaseCommit!, view.WorkHead!);

        Assert.Equal(repo.Git("diff", view.BaseCommit!, view.WorkHead!), change!.Trim());
        Assert.Contains("+<b>bold</b>", change);
        Assert.DoesNotContain("summary.md", change);
        Assert.NotEqual(view.Head, view.WorkHead);
        Assert.Equal("", archive.Change(view.BaseCommit!, view.BaseCommit!));
    }

    [Fact]
    public async Task A_long_change_is_cut_and_says_how_much_went()
    {
        using var repo = new TestRepo();
        var big = string.Join('\n', Enumerable.Range(0, 30_000).Select(i => $"line {i:D6}"));
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/big.txt"] = big } };
        var run = await repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Direct, new RunOptions());
        var archive = new RunArchive(repo.Root);
        var view = View(archive, run.RunId);

        var change = archive.Change(view.BaseCommit!, view.WorkHead!)!;

        Assert.StartsWith("diff --git", change);
        Assert.EndsWith(" more characters removed]\n", change);
        Assert.InRange(change.Length, RunArchive.ChangeLimit, RunArchive.ChangeLimit + 60);
    }

    [Fact]
    public async Task What_is_not_a_commit_or_a_record_never_reaches_git_or_the_disk()
    {
        using var repo = new TestRepo();
        var run = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());
        var archive = new RunArchive(repo.Root);
        var head = repo.Git("rev-parse", "HEAD");
        var planted = Path.Combine(repo.Root, "planted.txt");

        Assert.Null(archive.Change($"--output={planted}", head));
        Assert.Null(archive.Change(head, "main"));
        Assert.Null(archive.Change(head, new string('0', 40)));
        Assert.Null(archive.Record(run.RunId, "summary.md", $"--output={planted}"));
        Assert.Throws<ArgumentException>(() => archive.Record(run.RunId, "run.json", null));
        Assert.Throws<ArgumentException>(() => archive.Record("../..", "summary.md", null));
        Assert.Throws<ArgumentException>(() => archive.Workflow(".."));
        Assert.Throws<ArgumentException>(() => archive.Events("a/b"));
        Assert.False(File.Exists(planted));
    }

    [Fact]
    public async Task Using_all_of_it_changes_nothing_in_the_repository()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions { RunId = "escalated" });
        var before = Fingerprint(repo);

        var archive = new RunArchive(repo.Root);
        foreach (var id in archive.RunIds())
        {
            var view = View(archive, id);
            archive.Record(id, "summary.md", view.SummaryCommit);
            archive.Record(id, "outcome.md", view.OutcomeCommit);
            archive.Change(view.BaseCommit!, view.WorkHead!);
            archive.Change(view.BaseCommit!, view.Head!);
        }

        Assert.Equal(before, Fingerprint(repo));
        Assert.Equal(RunOutcome.Approved, (await driver.DecideAsync(run.RunId, approve: true)).Outcome);
    }
}
