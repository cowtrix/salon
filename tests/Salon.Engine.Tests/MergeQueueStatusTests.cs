using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Host;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What <c>salon status</c> says of the merge queues.</summary>
public sealed class MergeQueueStatusTests : IDisposable
{
    private const string PlanAddress = "TST-PL-1";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig);
    private readonly List<TaskLock> _driven = [];
    private int _number;

    public MergeQueueStatusTests() => _repo.ConfigureUserName("test");

    public void Dispose()
    {
        _driven.ForEach(held => held.Dispose());
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private MergeQueueFile Queues => new(_data.Path);

    // The command keys a repository that is on no list by its folder's name.
    private string Key => Path.GetFileName(_repo.Root);

    private void Plan(params PlanEvent[] events)
    {
        const string document = $"docs/salon/plans/{PlanAddress}-a-plan.md";
        _repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(_repo.Root, new Address("TST", "PL", 1));
        foreach (var e in events)
        {
            log.Append(TimeProvider.System, _ => e);
        }
    }

    private void Task(string id, params TaskEvent[] events)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = $"Do {id}",
            Address = $"TST-TK-{++_number}", Seq = seq,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }

        _driven.Add(TaskLock.Take(folder, id));
    }

    private async Task<(int ExitCode, string Output)> Status() =>
        await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, ["status"]);

    private static string[] Lines(string output) => output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static string LineOf(string output, string start) => Lines(output).First(line => line.TrimStart().StartsWith(start, StringComparison.Ordinal));

    private static string SectionOf(string output, string start)
    {
        var lines = Lines(output);
        var at = Array.FindIndex(lines, line => line.TrimStart().StartsWith(start, StringComparison.Ordinal));
        return lines[..at].Last(line => !line.StartsWith(' '));
    }

    private string[] DataFiles() =>
        [.. Directory.EnumerateFiles(_data.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => $"{file}: {File.ReadAllText(file)}")];

    [Fact]
    public async Task The_command_and_the_page_give_one_queue_and_those_behind_its_head_wait_on_nobody()
    {
        Plan(new BranchConflicted { Tip = "1111111111", From = "2222222222", Paths = ["src/a.txt"] });
        Task("one", new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "1111111111" });
        Task("two", new TaskFinished { Outcome = TaskOutcome.Approved }, new MergeHeld { Into = "main", Reason = "The checkout has changes." });
        foreach (var holder in new[] { "one", PlanAddress, "two" })
        {
            Queues.Join(Repository, "main", holder, null);
        }

        var before = DataFiles();

        var (exit, output) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.Equal(before, DataFiles());
        var lines = Lines(output);
        var at = Array.IndexOf(lines, "Merge queue into main:");
        Assert.Equal(["  1. TST-TK-1  head · checking", $"  2. {PlanAddress}", "  3. TST-TK-2"], lines[(at + 1)..(at + 4)]);
        Assert.EndsWith(": Waiting: a turn to merge · into main, place 2 of 3", LineOf(output, PlanAddress));
        Assert.EndsWith("Do two: Waiting: a turn to merge · into main, place 3 of 3", LineOf(output, "TST-TK-2"));
        Assert.Equal("Under way:", SectionOf(output, PlanAddress));
        Assert.DoesNotContain("Waiting on you", output);

        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository(Key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
            TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), TimeProvider.System, _data.Path,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(_repo.Source), TestEngine.Of<TaskRecordsFactory>(_repo.Source), isRepository: Directory.Exists);
        Assert.True(
            SpinWait.SpinUntil(() => { feed.Refresh(); return feed.Tasks.Count == 2 && feed.Plans.Count == 1 && feed.Repositories is [{ Queues.Count: 1 }]; }, TimeSpan.FromSeconds(30)),
            "The queue was not read.");
        var queue = feed.Repositories[0].Queues[0];
        Assert.Equal(["one", PlanAddress, "two"], queue.Holders);
        Assert.Equal("checking", queue.Doing);
        Assert.Equal(MergeWait.Waiting, feed.Plans[0].Plan.Doing?.State);
        var world = WorldView.Of(feed.Repositories.Select(r => r.World), feed.Tasks, feed.Plans);
        Assert.False(world.Find(WorldView.PlanNodeId(Key, new Address("TST", "PL", 1)))!.WaitsOnHuman);
        Assert.False(world.Find(WorldView.TaskNodeId(Key, "two"))!.WaitsOnHuman);
    }

    [Fact]
    public async Task A_refused_landing_that_waits_in_a_queue_again_is_not_waiting_on_you()
    {
        Plan(
            new LandingApproved { Gate = "b", Commit = "1111111111" },
            new LandingRefused { Gate = "b", Reason = "The checkout has changes.", Paths = ["src/a.txt"] });
        Queues.Join(Repository, "main", "one", null);
        Queues.Join(Repository, "main", PlanAddress, null);

        var (_, output) = await Status();

        Assert.EndsWith(": Waiting: a turn to merge · into main, place 2 of 2", LineOf(output, PlanAddress));
        Assert.DoesNotContain("Waiting on you", output);
    }

    [Fact]
    public async Task A_queue_of_one_is_not_told()
    {
        Task("one");
        Queues.Join(Repository, "main", "one", null);

        var (_, output) = await Status();

        Assert.DoesNotContain("Merge queue", output);
        Assert.DoesNotContain("Waiting to merge", output);
    }

    [Fact]
    public async Task Queues_that_cannot_be_read_are_told_and_fail()
    {
        Task("one");
        Queues.Join(Repository, "main", "one", null);
        using var locked = new FileStream(Path.Combine(_data.Path, MergeQueueFile.FileName), FileMode.Open, FileAccess.Read, FileShare.None);

        var (exit, output) = await Status();
        var (ofOne, _) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, ["status", "TST-TK-1"]);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal(Program.SetupFailed, ofOne);
        Assert.Contains("The merge queues", output);
        Assert.Contains("TST-TK-1  Do one", output);
    }
}
