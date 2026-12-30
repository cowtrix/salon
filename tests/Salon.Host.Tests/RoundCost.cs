using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Xunit.Abstractions;

namespace Salon.Host.Tests;

/// <summary>
/// What one look costs on a large world on real git: printed, and never judged. It must not depend on how the product
/// reads, so that the same harness gives the figures from before a change and from after it.
/// </summary>
[Trait("Tier", "slow")]
public sealed class RoundCost(ITestOutputHelper output) : IDisposable
{
    private const int EndedTasks = 950;
    private const int EndedPlans = 80;
    private const int MorePlans = 3;
    private const int Proposals = 5;

    /// <summary>The plan's task that is merged between two rounds, on step `aa`; step `ae` comes after it.</summary>
    private const int MergedTask = 26;

    /// <summary>A task of no plan, at its gate, that is merged into main between the same two rounds.</summary>
    private const int LandedTask = LargeWorld.FirstAtGate;

    private readonly TestRepo _repo = new();
    private readonly TestHome _data = new();
    private readonly Starts _commands = new();
    private readonly NoChecks _checks = new();
    private readonly List<TaskLock?> _drivers = [];

    public void Dispose()
    {
        foreach (var driver in _drivers)
        {
            driver?.Dispose();
        }

        _data.Dispose();
        _repo.Dispose();
    }

    [Fact]
    public async System.Threading.Tasks.Task What_one_look_costs_on_a_large_world_on_real_git_is_printed()
    {
        var whole = Stopwatch.StartNew();
        Build();
        var source = _repo.Source;
        var listed = _data.List.Add(_repo.Root);
        Propose(listed.Key);
        // Nothing else has read the made-up repository yet: AssertTheWorld and the rounds come after.
        var reading = Stopwatch.StartNew();
        var (firstAtStart, memoryAtStart) = await ReadAndDrop(listed);
        reading.Stop();
        AssertTheWorld(listed.Key);
        Say($"World built in {(whole.Elapsed - reading.Elapsed).TotalSeconds:F1} s: {Tasks} task folders, {EndedPlans + MorePlans + 1} plan-runs folders, {Branches().Count} branches.");

        var runner = Runner(listed);
        await Settle(runner, listed.Key);
        var askedBefore = _commands.Asked.Count;
        var quiet = await Measure(async () =>
        {
            await runner.RunOnceAsync();
            await runner.Checks;
        });

        var (tasks, firstAfterRounds) = await FirstRead(listed);
        var memoryAfterRounds = Collected();
        GC.KeepAlive(tasks);
        var feed = await Measure(() => Done(() => tasks.Refresh()));

        var desk = new DeskFeed(
            tasks, _data.Path, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(source),
            wake: null, specialists: TestEngine.Of<SpecialistPictures>(source));
        desk.Refresh();
        var deskFeed = await Measure(() => Done(() => desk.Refresh()));
        Assert.Equal(askedBefore, _commands.Asked.Count);

        Merge();
        Land();
        var merged = await Measure(async () =>
        {
            await runner.RunOnceAsync();
            await runner.Checks;
        });

        var status = await Measure(() => Done(() =>
        {
            var (exit, text) = Commands.Run(
                "dotnet", _repo.Root, [(TestHome.Variable, _data.Path)], Path.Combine(AppContext.BaseDirectory, "salon.dll"), "status");
            Assert.True(exit == 0, text);
        }));

        Assert.False(_checks.Ran, "A check of the made-up repository ran.");

        // Both are sure to start git: one merges branches, the other is a process that has read nothing yet. No trace
        // would mean git was not counted, and a zero would read as a gain.
        Assert.True(merged.Processes > 0, "Git left no trace of the round after a merge.");
        Assert.True(status.Processes > 0, "Git left no trace of salon status.");

        Say("");
        Say("Processor time is of the measuring process only: it has none of git's, nor of the salon process that `salon status` is.");
        Say("Git processes: every one that left a trace, those git started itself among them (in brackets).");
        Say("Git time: the running times of the processes that were not started by git, added up; each holds the time of");
        Say("what it started. Processes that overlap can make it more than the elapsed time.");
        Say("");
        Say($"{"measurement",-34}{"elapsed ms",12}{"processor ms",14}{"git processes",18}{"git time ms",13}");
        Print("first read of feed, at the start", firstAtStart);
        Print("first read of feed, after rounds", firstAfterRounds);
        Print("quiet round of PlanRunner", quiet);
        Print("quiet refresh of FolderTaskFeed", feed);
        Print("quiet refresh of DeskFeed", deskFeed);
        Print("round after a merge", merged);
        Print("salon status (built)", status);
        Say($"Before the round after a merge, {LargeWorld.TaskId(MergedTask)} was merged into {LargeWorld.Plan.Branch}, the branch of");
        Say($"{LargeWorld.Plan}, and {LargeWorld.TaskId(LandedTask)}, a task of no plan, into main.");
        var after = _commands.Asked.Skip(askedBefore).ToList();
        Say($"Asked of the server's commands since, and not done: {(after.Count == 0 ? "nothing" : string.Join(", ", after))}.");
        Say("");
        Say("A first read makes a new FolderTaskFeed and refreshes it until it holds every task and a plan. The two differ in");
        Say("more than what is on disk: the second runs in a process that has already compiled the code and holds");
        Say("process-wide caches, such as the task.json cache in TaskArchive.");
        Say("");
        Say("Memory of the measuring process with that feed, after a full, blocking collection and the finalizers. Managed heap");
        Say("is GC.GetTotalMemory. Private memory is Process.PrivateMemorySize64, and holds the runtime and the test host too.");
        Say("At the second reading the process also holds the PlanRunner and what its rounds kept; the first feed is let go.");
        Say("");
        Say($"{"memory",-34}{"managed heap MiB",18}{"private MiB",14}");
        Print("first read of feed, at the start", memoryAtStart);
        Print("first read of feed, after rounds", memoryAfterRounds);
        Say($"The whole run took {whole.Elapsed.TotalSeconds:F0} s.");
    }

    private static int Tasks => LargeWorld.Tasks + EndedTasks;

    private void Build()
    {
        LargeWorld.Build(
            _repo.Root,
            (path, text) => _repo.Write(path, text),
            message => _repo.Commit(message),
            Head,
            () => PlanApprovals.Approve(_repo.Root, _repo.Source, LargeWorld.Plan, 1_000_000_000, ["src/**"], TimeProvider.System),
            TestRepo.DefaultConfig.Models,
            i =>
            {
                var id = LargeWorld.TaskId(i);
                _drivers.Add(i < LargeWorld.FirstAtGate ? TaskLock.Take(Path.Combine(_repo.Root, "docs", "salon", "tasks", id), id) : null);
            });

        MakeBranches([.. Enumerable.Range(0, LargeWorld.Tasks).Select(i => $"salon/{LargeWorld.TaskId(i)}")], Head());
        var ended = LargeWorld.AddEnded(
            _repo.Root, (path, text) => _repo.Write(path, text), message => Commit(message, "docs/salon/plans"), Head,
            TestRepo.DefaultConfig.Models, EndedTasks, EndedPlans);
        Commit("Ended work", "docs/salon/tasks/ended-*", "docs/salon/plans", "docs/salon/plan-runs");
        MakeBranches(ended.Branches, ended.Commit);

        // They wait on a step of the large plan, so they run and have nothing to start.
        var more = Enumerable.Range(2, MorePlans).Select(n => new Address("TST", "PL", n)).ToList();
        foreach (var plan in more)
        {
            _repo.Write(
                $"docs/salon/plans/{plan}-more.md",
                $"# Plan {plan.Number}\n\nTerritory: more/{plan.Number}/**\n\n- [ ] [[a]] {{after {LargeWorld.Plan}a}} One.\n- [ ] [[b]] {{after a; gate}} Two.\n");
        }

        Commit("More plans", "docs/salon/plans");
        foreach (var plan in more)
        {
            PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1_000_000, [$"more/{plan.Number}/**"], TimeProvider.System);
        }
    }

    private string Head() => _repo.Git("rev-parse", "HEAD").Trim();

    /// <summary>Commits those paths alone: the folders of the tasks that run stay uncommitted, as salon leaves them.</summary>
    private void Commit(string message, params string[] paths)
    {
        _repo.Git(["add", "--", .. paths]);
        _repo.Git("commit", "-q", "-m", message);
    }

    private List<string> Branches() =>
        [.. _repo.Git("for-each-ref", "--format=%(refname:short)", "refs/heads").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private void MakeBranches(IReadOnlyList<string> names, string commit)
    {
        using var git = Process.Start(new ProcessStartInfo("git", ["update-ref", "--stdin"])
        {
            WorkingDirectory = _repo.Root,
            RedirectStandardInput = true,
            UseShellExecute = false,
        })!;
        foreach (var name in names)
        {
            git.StandardInput.Write($"create refs/heads/{name} {commit}\n");
        }

        git.StandardInput.Close();
        git.WaitForExit();
        Assert.Equal(0, git.ExitCode);
    }

    /// <summary>Proposals approved and waiting on a task that runs, so that none is due and none is held.</summary>
    private void Propose(string key)
    {
        var settings = new ConversationSettings(DeskRoom.Folder(_data.Path, key), _repo.Root, "model", "");
        for (var i = 1; i <= Proposals; i++)
        {
            var id = $"TST-PR-{i}";
            TestEngine.Conversations().Record(settings, new TaskProposed { Id = id, Name = $"Waiting {i}", Description = "Waits.", Workflow = "reviewed", After = [$"{LargeWorld.Plan}a"] });
            TestEngine.Conversations().Record(settings, new ProposalDecided { Id = id, Approved = true, Waiting = true });
        }
    }

    private void AssertTheWorld(string key)
    {
        Assert.Equal(Tasks, Directory.GetDirectories(Path.Combine(_repo.Root, "docs", "salon", "tasks")).Length);

        var plans = Directory.GetDirectories(Path.Combine(_repo.Root, "docs", "salon", "plan-runs"));
        Assert.Equal(EndedPlans + MorePlans + 1, plans.Length);
        var running = plans.Count(folder =>
        {
            var plan = Addresses.Parse(Path.GetFileName(folder));
            Assert.True(plan is not null, folder);
            var state = new PlanLog(_repo.Root, plan.Value).State();

            // A scheduler that finds no document on a plan's branch reads no further, and nothing else would show it.
            Assert.True(_repo.BranchHas(state.Branch!, state.Document!), $"The branch of {plan} does not hold its document.");
            return !PlanSideBySide.Ended(state);
        });
        Assert.Equal(MorePlans + 1, running);

        // The ended tasks and plans, the world's tasks and the running plans, each with a branch, and main.
        Assert.Equal(EndedTasks + EndedPlans + LargeWorld.Tasks + MorePlans + 1 + 1, Branches().Count);

        Assert.Equal(Proposals, ConversationHost.Read(DeskRoom.Folder(_data.Path, key)).Proposals.Count);
        var waits = TestEngine.ProposalWaits(_data.Path, key, _repo.Root, _repo.Source);
        Assert.Empty(waits.Due());
        Assert.Empty(waits.Held());
    }

    private PlanRunner Runner(ListedRepository listed) => new(
        new FixedRepositories(listed), _commands,
        TestEngine.Of<PlanSchedulerFactory>(_repo.Source),
        TestEngine.Of<RetryWaitsFactory>(_repo.Source),
        TestEngine.Of<LimitResetsFactory>(_repo.Source),
        TestEngine.Of<StalledTasksFactory>(_repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_repo.Source),
        TestEngine.Of<PauseChecksFactory>(_repo.Source),
        TimeProvider.System, resources: null, _data.Path,
        owners: repository => TestEngine.OwnerNews(_data.Path, repository.Key, repository.Path, _repo.Source))
    {
        Scheduling = scheduler => scheduler.Commands = _checks,
    };

    /// <summary>The first looks of a server do what is left to do. Runs until a round writes nothing and moves nothing.</summary>
    private async System.Threading.Tasks.Task Settle(PlanRunner runner, string key)
    {
        var before = "";
        for (var round = 1; round <= 10; round++)
        {
            await runner.RunOnceAsync();
            await runner.Checks;
            var after = Standing(key);
            if (after == before)
            {
                Say($"The server was quiet after {round} rounds.");
                return;
            }

            before = after;
        }

        Assert.Fail("The server was not quiet after 10 rounds.");
    }

    private string Standing(string key)
    {
        string[] folders = [Path.Combine(_repo.Root, "docs", "salon", "plan-runs"), _data.Path, DeskRoom.Folder(_data.Path, key)];
        var written = folders
            .Where(Directory.Exists)
            .SelectMany(folder => new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories))
            .Sum(file => file.Length);
        return $"{written} {_commands.Asked.Count} {_repo.Git("for-each-ref", "refs/heads")}";
    }

    /// <summary>Makes a new feed and reads it until it holds everything, measured as one.</summary>
    private async System.Threading.Tasks.Task<(FolderTaskFeed, Figure)> FirstRead(ListedRepository listed)
    {
        FolderTaskFeed? feed = null;
        var source = _repo.Source;
        var figure = await Measure(() => Done(() =>
        {
            feed = new FolderTaskFeed(
                new FixedRepositories(listed), NullLogger<FolderTaskFeed>.Instance, source,
                TestEngine.Of<OutsideMet>(source), TestEngine.Of<PlanActivityReading>(source), TimeProvider.System, _data.Path,
                TestEngine.Of<SpendingLimitFactory>(source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(source), TestEngine.Of<TaskRecordsFactory>(source));
            Read(feed);
        }));
        return (feed!, figure);
    }

    /// <summary>A first read whose feed nothing holds once this returns, so that a later figure of memory is without it.</summary>
    private async System.Threading.Tasks.Task<(Figure, Memory)> ReadAndDrop(ListedRepository listed)
    {
        var (feed, figure) = await FirstRead(listed);
        var memory = Collected();
        GC.KeepAlive(feed);
        return (figure, memory);
    }

    private static Memory Collected()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var process = Process.GetCurrentProcess();
        return new Memory(GC.GetTotalMemory(forceFullCollection: false), process.PrivateMemorySize64);
    }

    private static void Read(FolderTaskFeed feed)
    {
        var waited = Stopwatch.StartNew();
        while (feed.Tasks.Count < Tasks || feed.Plans.Count == 0)
        {
            Assert.True(waited.Elapsed < TimeSpan.FromMinutes(5), $"The feed had {feed.Tasks.Count} tasks and {feed.Plans.Count} plans after 5 minutes.");
            feed.Refresh();
        }

        feed.Refresh();
    }

    /// <summary>A task of the plan is merged into the plan's branch, as its driver and the server would leave it.</summary>
    private void Merge()
    {
        var id = LargeWorld.TaskId(MergedTask);
        var worktree = Path.Combine(_data.Path, "merging");
        _repo.Git("worktree", "add", "-q", worktree, LargeWorld.Plan.Branch);
        var document = Path.Combine(worktree, "docs", "salon", "plans", $"{LargeWorld.Plan}-large.md");
        var text = File.ReadAllText(document);
        var ticked = text.Replace("- [ ] [[aa]]", "- [x] [[aa]]", StringComparison.Ordinal);
        Assert.NotEqual(text, ticked);
        File.WriteAllText(document, ticked);
        Directory.CreateDirectory(Path.Combine(worktree, "src"));
        File.WriteAllText(Path.Combine(worktree, "src", "merged.txt"), "The task's work.\n");
        _repo.Git("-C", worktree, "add", "--all");
        _repo.Git("-C", worktree, "commit", "-q", "-m", "Merge a task");
        var commit = _repo.Git("-C", worktree, "rev-parse", "HEAD").Trim();
        _repo.Git("worktree", "remove", "--force", worktree);

        _drivers[MergedTask]!.Dispose();
        _drivers[MergedTask] = null;
        Record(id, new TaskFinished { Outcome = TaskOutcome.Approved }, new Merged { Into = LargeWorld.Plan.Branch, Commit = commit });
        new PlanLog(_repo.Root, LargeWorld.Plan).Append(TimeProvider.System, _ => new TaskMerged { TaskId = id, Commit = commit });
    }

    /// <summary>A task of no plan is approved at its gate and its work merged into main, so that main moves.</summary>
    private void Land()
    {
        _repo.Write("src/landed.txt", "The work of a task of no plan.\n");
        Commit("Merge a task of no plan", "src/landed.txt");
        Record(
            LargeWorld.TaskId(LandedTask),
            new GateDecided { StepId = "approve", Approved = true, By = "person" },
            new TaskFinished { Outcome = TaskOutcome.Approved },
            new Merged { Into = "main", Commit = Head() });
    }

    private void Record(string taskId, params TaskEvent[] events)
    {
        var log = Path.Combine(_repo.Root, "docs", "salon", "tasks", taskId, "events.jsonl");
        var seq = File.ReadLines(log).Count();
        File.AppendAllText(log, string.Concat(events.Select(e => SalonJson.SerializeEvent(e with { Seq = ++seq, At = DateTimeOffset.UtcNow }) + "\n")));
    }

    private static System.Threading.Tasks.Task Done(Action action)
    {
        action();
        return System.Threading.Tasks.Task.CompletedTask;
    }

    private sealed record Figure(double Elapsed, double Processor, int Processes, int OfGit, int Unended, double GitTime);

    private sealed record Memory(long ManagedHeap, long Private);

    /// <summary>
    /// Runs <paramref name="look"/> with git tracing into a folder of its own, where git writes a file for each process.
    /// The variable is set for this alone, so that nothing the test does itself is counted.
    /// </summary>
    private async System.Threading.Tasks.Task<Figure> Measure(Func<System.Threading.Tasks.Task> look)
    {
        const string Variable = "GIT_TRACE2_EVENT";
        var traces = Directory.CreateDirectory(Path.Combine(_data.Path, "traces", Guid.NewGuid().ToString("N"))).FullName;
        var old = Environment.GetEnvironmentVariable(Variable);
        TimeSpan processor, elapsed;
        try
        {
            Environment.SetEnvironmentVariable(Variable, traces);
            var before = Processor();
            var watch = Stopwatch.StartNew();
            await look();
            elapsed = watch.Elapsed;
            processor = Processor() - before;
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, old);
        }

        var (processes, ofGit, unended, time) = (0, 0, 0, 0.0);
        foreach (var file in Directory.EnumerateFiles(traces))
        {
            processes++;
            var (child, seconds) = Trace(file);
            ofGit += child ? 1 : 0;
            unended += seconds is null ? 1 : 0;
            time += child ? 0 : seconds ?? 0;
        }

        return new Figure(elapsed.TotalMilliseconds, processor.TotalMilliseconds, processes, ofGit, unended, time * 1000);
    }

    private static TimeSpan Processor()
    {
        using var process = Process.GetCurrentProcess();
        return process.TotalProcessorTime;
    }

    /// <summary>Whether git started the process of a trace, and how long it ran; null where the trace has no end.</summary>
    private static (bool Child, double? Seconds) Trace(string file)
    {
        var (child, seconds) = (false, (double?)null);
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            using var parsed = JsonDocument.Parse(line);
            var root = parsed.RootElement;

            // A process started by git has its parent's id before its own, with a slash between.
            child = root.GetProperty("sid").GetString()!.Contains('/', StringComparison.Ordinal);
            if (root.GetProperty("event").GetString() is "exit" or "atexit")
            {
                seconds = root.GetProperty("t_abs").GetDouble();
            }
        }

        return (child, seconds);
    }

    private void Print(string name, Figure figure)
    {
        var processes = string.Create(CultureInfo.InvariantCulture, $"{figure.Processes} ({figure.OfGit})");
        Say(string.Create(CultureInfo.InvariantCulture, $"{name,-34}{figure.Elapsed,12:F0}{figure.Processor,14:F0}{processes,18}{figure.GitTime,13:F0}"));
        if (figure.Unended > 0)
        {
            Say($"  {figure.Unended} of its git processes had not ended, and their time is not in the sum.");
        }
    }

    private void Print(string name, Memory memory)
    {
        const double MiB = 1024 * 1024;
        Say(string.Create(CultureInfo.InvariantCulture, $"{name,-34}{memory.ManagedHeap / MiB,18:F1}{memory.Private / MiB,14:F1}"));
    }

    private void Say(string line) => output.WriteLine(line);

    /// <summary>A server's commands that do nothing, so that no agent is ever called. Keeps the name of each asked for.</summary>
    private sealed class Starts : IPlanCommands
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> FollowWaitAsync(string repository, string taskId, string after) => Refuse();

        public Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId) => Refuse();

        public Task<CommandOutcome> HoldWaitingProposalAsync(string repository, string proposalId, string awaited, string why) => Refuse();

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Refuse();

        public Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) => Refuse();

        public Task<CommandOutcome> UpdateTaskAsync(string repository, string taskId) => Refuse();

        public Task<CommandOutcome> AddBudgetAsync(string repository, string taskId, long tokens) => Refuse();

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId) => Refuse();

        public Task<CommandOutcome> DeskTurnAsync(string repository) => Refuse();

        public Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Refuse();

        public Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) => Refuse();

        public Task<CommandOutcome> SpecialistRetryAsync(string repository, string name) => Refuse();

        private Task<CommandOutcome> Refuse([CallerMemberName] string asked = "")
        {
            Asked.Add(asked);
            return System.Threading.Tasks.Task.FromResult(new CommandOutcome(false, "The measurement starts nothing."));
        }
    }

    private sealed class NoChecks : ICommandRunner
    {
        public bool Ran { get; private set; }

        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            Ran = true;
            return System.Threading.Tasks.Task.FromResult(new ToolProcessResult(0, "", TimeSpan.Zero, ToolProcessEnd.Completed));
        }
    }
}
