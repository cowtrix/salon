using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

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
    [InlineData("{\"seq\":99,\"type\":\"taskFinished\",\"outcome\":\"Approved\"}")]
    [InlineData("null")]
    [InlineData("{\"type\":\"stepStarted\",\"stepId\":null,\"attempt\":1,\"baseCommit\":\"x\"}")]
    [InlineData("{\"type\":\"scopeViolation\",\"stepId\":\"s\",\"attempt\":1,\"paths\":[\"a\",null]}")]
    [InlineData("{\"type\":\"taskStarted\",\"taskId\":\"r\",\"workflowId\":\"w\",\"baseCommit\":\"c\",\"taskBranch\":\"b\",\"models\":{\"strong\":null}}")]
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

/// <summary>The read-only view of a repository's tasks that the web page is built on.</summary>
public class TaskArchiveTests
{
    private static Workflow Direct => Templates.Load("direct");

    /// <summary>An archive of the simulated repository, given its source control.</summary>
    private static TaskArchive Archive(SimulatedTestRepo repo, string? path = null)
    {
        TaskArchive archive = new(path ?? repo.Root, repo.Source);
        return archive;
    }

    private static string[] Fingerprint(SimulatedTestRepo repo) =>
    [
        string.Join('\n', repo.Status()),
        string.Join('\n', repo.SalonBranches().Prepend("main").Select(b => $"refs/heads/{b} {repo.Rev(b)}")),
        string.Join('\n', repo.Tags().Select(t => $"refs/tags/{t} {repo.TagId(t)}")),
        repo.WorkingCopyCount().ToString(),
        repo.Head(),
        string.Join('\n', Directory.EnumerateFiles(repo.TasksDirectory, "*", SearchOption.AllDirectories).Order().Select(f => $"{f} {new FileInfo(f).Length}")),
    ];

    private static TaskView View(TaskArchive archive, string taskId) =>
        TaskView.Build(taskId, archive.Workflow(taskId), archive.Events(taskId).ReadFrom(0).Events);

    /// <summary>The simulation's diff lacks the <c>diff --git</c> line that starts each file in git's, so this puts it back.</summary>
    internal sealed class GitShaped(ISourceControl inner) : ISourceControl
    {
        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IRepository Open(string folder, Signature author)
        {
            var proxy = DispatchProxy.Create<IRepository, BranchReadingTests.Watched>();
            var watched = (BranchReadingTests.Watched)(object)proxy;
            watched.Target = inner.Open(folder, author);
            watched.On = (name, _, call) => name == nameof(IRepository.ReadDiff) && call() is string diff
                ? Regex.Replace(diff, @"^--- (?:/dev/null\n\+\+\+ b/(.+)|a/(.+)\n\+\+\+ .+)$", "diff --git a/$1$2 b/$1$2\n$0", RegexOptions.Multiline)
                : call();
            return proxy;
        }
    }

    [Fact]
    public async Task It_lists_the_folders_that_are_tasks_and_gives_each_ones_workflow()
    {
        using var repo = new SimulatedTestRepo();
        var first = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "b-run" });
        var second = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "a-run" });
        repo.Write("docs/salon/tasks/20261124-2150-by-hand/summary.md", "a stage 0 summary");
        repo.Write("docs/salon/tasks/half/workflow.json", SalonJson.Serialize(Direct));
        repo.Write("docs/salon/tasks/not a task id/workflow.json", SalonJson.Serialize(Direct));
        repo.Write("docs/salon/tasks/not a task id/events.jsonl", "");

        var archive = Archive(repo, Path.Combine(repo.Root, "src"));

        Assert.Equal(Path.GetFullPath(repo.Root), archive.Root);
        Assert.Equal([second.TaskId, first.TaskId], archive.TaskIds());
        Assert.Equal("direct", archive.Workflow(first.TaskId).Id);
        Assert.Equal("reviewed", archive.Workflow(second.TaskId).Id);
        Assert.Equal(repo.Events(first.TaskId).Count, archive.Events(first.TaskId).ReadFrom(0).Events.Count);
    }

    // Makes a real junction with cmd, so it is a process test whatever the repository is.
    [Trait("Tier", "process")]
    [Fact]
    public async Task Nothing_is_read_through_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new SimulatedTestRepo();
        var escalating = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await escalating.StartAsync(Direct, new TaskOptions { TaskId = "real" });
        var task = await escalating.GiveUpAsync("real");
        using var elsewhere = new TempFolder();
        var outside = elsewhere.Path;
        try
        {
            File.Copy(Path.Combine(task.TaskDirectory, "workflow.json"), Path.Combine(outside, "workflow.json"));
            File.Copy(Path.Combine(task.TaskDirectory, "events.jsonl"), Path.Combine(outside, "events.jsonl"));
            File.WriteAllText(Path.Combine(outside, "summary.md"), "a secret from outside");
            using (var link = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", Path.Combine(repo.TasksDirectory, "linked"), outside]) { RedirectStandardOutput = true, UseShellExecute = false })!)
            {
                link.WaitForExit();
                Assert.Equal(0, link.ExitCode);
            }

            var archive = Archive(repo);

            Assert.Equal(["real"], archive.TaskIds());
            Assert.Contains("stopped: escalated", archive.Record("real", "summary.md", null));
        }
        finally
        {
            Directory.Delete(Path.Combine(repo.TasksDirectory, "linked"));
        }
    }

    // Makes a real junction with cmd, so it is a process test whatever the repository is.
    [Trait("Tier", "process")]
    [Fact]
    public async Task No_task_is_listed_when_the_tasks_folder_itself_is_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "real" });
        using var elsewhere = new TempFolder();
        var moved = Path.Combine(elsewhere.Path, "moved");
        try
        {
            Directory.Move(repo.TasksDirectory, moved);
            using (var link = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", repo.TasksDirectory, moved]) { RedirectStandardOutput = true, UseShellExecute = false })!)
            {
                link.WaitForExit();
                Assert.Equal(0, link.ExitCode);
            }

            Assert.True(File.Exists(Path.Combine(repo.TasksDirectory, "real", "events.jsonl")));
            Assert.Empty(Archive(repo).TaskIds());
        }
        finally
        {
            Directory.Delete(repo.TasksDirectory);
        }
    }

    [Fact]
    public async Task A_logs_identity_holds_while_it_grows_and_changes_when_it_is_replaced()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "task" });
        var archive = Archive(repo);
        var log = Path.Combine(repo.TasksDirectory, "task", "events.jsonl");

        var first = archive.Identity("task");
        await driver.DecideAsync("task", approve: true);
        var grown = archive.Identity("task");
        var lines = File.ReadAllLines(log);
        File.WriteAllText(log, lines[0].Replace("\"taskId\":\"task\"", "\"taskId\":\"other\"") + "\n" + string.Join('\n', lines.Skip(1)) + "\n");
        var replaced = archive.Identity("task");
        File.WriteAllText(log, lines[0][..30]);

        Assert.NotEqual("", first);
        Assert.Equal(first, grown);
        Assert.NotEqual(first, replaced);
        Assert.Equal("", archive.Identity("task"));
        Assert.Equal("", archive.Identity("no-such-task"));
    }

    [Fact]
    public void A_repository_with_no_tasks_folder_has_no_tasks()
    {
        using var repo = new SimulatedTestRepo();

        Assert.Empty(Archive(repo).TaskIds());
    }

    [Fact]
    public async Task Records_are_found_on_the_task_branch_or_in_the_task_folder_wherever_the_task_left_them()
    {
        using var repo = new SimulatedTestRepo();
        var archive = Archive(repo);

        var gate = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "gate" });
        var approvedDriver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await approvedDriver.StartAsync(Direct, new TaskOptions { TaskId = "approved" });
        await approvedDriver.DecideAsync("approved", approve: true);
        var rejectedDriver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass for rejection"))));
        await rejectedDriver.StartAsync(Direct, new TaskOptions { TaskId = "rejected" });
        await rejectedDriver.DecideAsync("rejected", approve: false, reason: "no thanks");
        var escalatedDriver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await escalatedDriver.StartAsync(Direct, new TaskOptions { TaskId = "escalated" });
        await escalatedDriver.GiveUpAsync("escalated");

        string? Summary(string id) => archive.Record(id, "summary.md", View(archive, id).SummaryCommit);
        string? Outcome(string id) => archive.Record(id, "outcome.md", View(archive, id).OutcomeCommit);

        Assert.Equal(repo.Show(gate.TaskBranch, Driver.RecordPath("gate", "summary.md")), Summary("gate")!.Trim());
        Assert.Null(Outcome("gate"));
        Assert.Contains("stopped: gate", Summary("approved"));
        Assert.Equal(repo.Show(repo.Branch("approved"), Driver.RecordPath("approved", "outcome.md")), Outcome("approved")!.Trim());
        Assert.Contains("stopped: gate", Summary("rejected"));
        Assert.Contains("no thanks", Outcome("rejected"));
        Assert.Contains("stopped: escalated", Summary("escalated"));
        Assert.Null(Outcome("escalated"));
    }

    [Fact]
    public async Task The_change_is_gits_diff_from_the_base_to_the_end_of_the_work()
    {
        using var repo = new SimulatedTestRepo();
        var task = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass\n<b>bold</b>\n")))).StartAsync(Direct, new TaskOptions());
        var archive = Archive(repo);
        var view = View(archive, task.TaskId);

        var change = archive.Change(view.BaseCommit!, view.WorkHead!);

        Assert.Equal(repo.Diff(view.BaseCommit!, view.WorkHead!).Trim(), change!.Trim());
        Assert.Contains("+<b>bold</b>", change);
        Assert.DoesNotContain("summary.md", change);
        Assert.NotEqual(view.Head, view.WorkHead);
        Assert.Equal("", archive.Change(view.BaseCommit!, view.BaseCommit!));
    }

    [Fact]
    public async Task A_long_change_is_cut_and_says_how_much_went()
    {
        using var repo = new SimulatedTestRepo();
        var big = string.Join('\n', Enumerable.Range(0, 30_000).Select(i => $"line {i:D6}"));
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/big.txt"] = big } };
        var task = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions());
        var archive = Archive(repo);
        var view = View(archive, task.TaskId);

        var change = archive.Change(view.BaseCommit!, view.WorkHead!)!;

        Assert.StartsWith(repo.Diff(view.BaseCommit!, view.WorkHead!)[..20], change);
        Assert.EndsWith(" more characters removed]\n", change);
        Assert.InRange(change.Length, TaskArchive.ChangeLimit, TaskArchive.ChangeLimit + 60);

        // The size is of the whole change, not of the text that was cut.
        TaskArchive asGit = new(repo.Root, new GitShaped(repo.Source));
        var size = asGit.Size(view.BaseCommit!, view.WorkHead!)!;
        var cut = ChangeSize.Of(asGit.Change(view.BaseCommit!, view.WorkHead!)!);
        Assert.InRange(cut.Added, 1, 29_999);
        Assert.True(size.Added >= 30_000);
        Assert.Null(asGit.Size(view.BaseCommit!, new string('0', 40)));
    }

    [Fact]
    public async Task What_is_not_a_commit_or_a_record_never_reaches_git_or_the_disk()
    {
        using var repo = new SimulatedTestRepo();
        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        var archive = Archive(repo);
        var head = repo.Head();
        var planted = Path.Combine(repo.Root, "planted.txt");

        Assert.Null(archive.Change($"--output={planted}", head));
        Assert.Null(archive.Change(head, "main"));
        Assert.Null(archive.Change(head, new string('0', 40)));
        Assert.Null(archive.Record(task.TaskId, "summary.md", $"--output={planted}"));
        Assert.Throws<ArgumentException>(() => archive.Record(task.TaskId, "task.json", null));
        Assert.Throws<ArgumentException>(() => archive.Record("../..", "summary.md", null));
        Assert.Throws<ArgumentException>(() => archive.Workflow(".."));
        Assert.Throws<ArgumentException>(() => archive.Events("a/b"));
        Assert.False(File.Exists(planted));
    }

    [Fact]
    public async Task Using_all_of_it_changes_nothing_in_the_repository()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "escalated" });
        var before = Fingerprint(repo);

        var archive = Archive(repo);
        foreach (var id in archive.TaskIds())
        {
            var view = View(archive, id);
            archive.Record(id, "summary.md", view.SummaryCommit);
            archive.Record(id, "outcome.md", view.OutcomeCommit);
            archive.Change(view.BaseCommit!, view.WorkHead!);
            archive.Change(view.BaseCommit!, view.Head!);
        }

        Assert.Equal(before, Fingerprint(repo));
        Assert.Equal(TaskOutcome.Approved, (await driver.DecideAsync(task.TaskId, approve: true)).Outcome);
    }
}
