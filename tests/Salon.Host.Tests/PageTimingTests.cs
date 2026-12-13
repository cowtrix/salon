using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI.Plane;
using Xunit.Abstractions;

namespace Salon.Host.Tests;

/// <summary>
/// Times the page's work over a large world and writes the times to the test's output. No time makes it fail:
/// they vary by machine.
/// </summary>
// On git: what is timed is the feed over a real repository as a person has it, to be read beside times taken on git.
[Trait("Tier", "process")]
public class PageTimingTests(ITestOutputHelper output)
{
    private const int Tasks = LargeWorld.Tasks;
    private const int AgentsPerTask = LargeWorld.AgentsPerTask;
    private const int PlanSteps = LargeWorld.PlanSteps;
    private const int PlanTasks = LargeWorld.PlanTasks;
    private const int FirstAtGate = LargeWorld.FirstAtGate;

    private static readonly Address Plan = LargeWorld.Plan;

    /// <summary>
    /// What SAL-PL-23a (SAL-TK-251) measured over the same world before the mends of SAL-PL-23, one Windows machine,
    /// which the times below are to be read beside. SAL-PL-19a's older figures (quiet about 175 ms, after a line
    /// about 185 and 228 ms, first read over 1000 ms) were taken on older code and are given only as an extra.
    /// </summary>
    private const string Before = "Before the mends (SAL-PL-23a): first read 1885 ms (Identity 553, RefreshUnapproved 303, branch resolves 136, ReadEscalations 110); quiet refresh median 122.5 ms (113.6 to 242.0; RefreshUnapproved 154, branch resolves 40); after a line in a task of no plan median 124.6 ms; after a line in a task of the plan median 162.9 ms; WorldView.Of 0.42 ms; PlaneLayout.Of 0.01 ms at the top and 1.60 ms for the plan's scene. (SAL-PL-19a, older code: quiet about 175 ms, 185 and 228 ms after a line, first read over 1000 ms.)";

    [Fact]
    public void The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out()
    {
        using var repo = new TestRepo();
        var locks = new List<TaskLock>();
        try
        {
            var bytes = Build(repo, locks);
            var feed = new FolderTaskFeed(FixedRepositories.Of(repo.Root, RealGit.Source), NullLogger<FolderTaskFeed>.Instance, RealGit.Source);

            var calls = 1;
            bool Held() => feed.Tasks.Count >= Tasks && feed.Plans.Count > 0;
            var first = Time(() =>
            {
                Assert.True(feed.Refresh());
                // One refresh waits only SeekPatience for the look, which a loaded machine can outlast. Once the
                // tasks are held the look has ended, so nothing changes behind the quiet reads below.
                if (!Held())
                {
                    HeldTask.WaitFor(() => { calls++; feed.Refresh(); return Held(); }, "the feed to read the tasks and the plan");
                }
            });
            var firstPhases = feed.LastTimes;

            Assert.Equal(Tasks, feed.Tasks.Count);
            Assert.All(feed.Tasks, task => Assert.Null(task.Problem));
            Assert.Equal(locks.Count, feed.Tasks.Count(task => task.DrivenBy is not null));
            var plan = Assert.Single(feed.Plans).Plan;
            Assert.NotNull(plan.Spent);

            var quiet = Times(10, () => { }, () => Assert.False(feed.Refresh()));
            var quietPhases = feed.LastTimes;
            var alone = Times(5, () => Say(repo, TaskId(PlanTasks)), () => Assert.True(feed.Refresh()));
            var alonePhases = feed.LastTimes;
            var ofPlan = Times(5, () => Say(repo, TaskId(0)), () => Assert.True(feed.Refresh()));
            var ofPlanPhases = feed.LastTimes;

            var repositories = feed.Repositories.Select(r => new WorldRepository(r.Key, r.Missing)).ToList();
            WorldView Map() => WorldView.Of(repositories, feed.Tasks, feed.Plans);
            var world = Map();

            Assert.Equal(Tasks, world.Nodes.Count(n => n.Kind == NodeKind.Task && n.Live));
            Assert.Equal(Tasks * AgentsPerTask, world.Nodes.Count(n => n.Kind == NodeKind.Agent));
            Assert.Equal(PlanSteps, world.Nodes.Count(n => n.Kind == NodeKind.PlanStep));
            var planId = Assert.Single(world.Nodes, n => n.Kind == NodeKind.Plan).Id;
            Assert.Equal(PlanTasks, world.Nodes.Count(n => n.Kind == NodeKind.Task && world.Find(n.Parent!)!.Kind == NodeKind.PlanStep));
            Assert.Null(PlaneLayout.Of(world).Scope);
            Assert.Equal(planId, PlaneLayout.Of(world, planId).Scope);

            var mapping = Times(30, () => { }, () => Map());
            var top = Times(30, () => { }, () => PlaneLayout.Of(world));
            var scene = Times(30, () => { }, () => PlaneLayout.Of(world, planId));

            var events = feed.Tasks.Sum(task => task.EventCount);
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"World: {Tasks} live tasks, {Tasks * AgentsPerTask} agents, a plan of {PlanSteps} steps; {world.Nodes.Count} nodes, {world.Links.Count} links; {events} events, {bytes / 1e6:F1} MB of task logs."));
            output.WriteLine(Before);
            output.WriteLine($"FolderTaskFeed.Refresh, first read by a new feed (opens the repository, reads every log and the plan; once, code not yet compiled): {Milliseconds(first)}");
            output.WriteLine($"FolderTaskFeed.Refresh, later read with nothing changed: {quiet}");
            output.WriteLine($"FolderTaskFeed.Refresh, later read after one line in the log of a task of no plan: {alone}");
            output.WriteLine($"FolderTaskFeed.Refresh, later read after one line in the log of a task of the plan: {ofPlan}");
            var ofWhich = calls == 1 ? "" : $" (of call {calls} alone, the one that found the tasks; the time of the first read above covers all {calls})";
            output.WriteLine($"Phases of the first read{ofWhich}: {Phases(firstPhases)}");
            output.WriteLine($"Phases of the last quiet read: {Phases(quietPhases)}");
            output.WriteLine($"Phases of the last read after a line in a task of no plan: {Phases(alonePhases)}");
            output.WriteLine($"Phases of the last read after a line in a task of the plan: {Phases(ofPlanPhases)}");
            output.WriteLine($"WorldView.Of, the whole world from what the feed holds: {mapping}");
            output.WriteLine($"PlaneLayout.Of, the top ({PlaneLayout.Of(world).Marks.Count} marks): {top}");
            output.WriteLine($"PlaneLayout.Of, the plan's scene ({PlaneLayout.Of(world, planId).Marks.Count} marks): {scene}");
        }
        finally
        {
            locks.ForEach(held => held.Dispose());
        }
    }

    private static double Time(Action work)
    {
        var started = Stopwatch.GetTimestamp();
        work();
        return Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    /// <summary>The median and the range of <paramref name="count"/> timings, after one untimed; <paramref name="before"/> is not timed.</summary>
    private static string Times(int count, Action before, Action work)
    {
        before();
        work();
        var times = new List<double>();
        for (var i = 0; i < count; i++)
        {
            before();
            times.Add(Time(work));
        }

        times.Sort();
        var median = (times[(count - 1) / 2] + times[count / 2]) / 2;
        return $"median {Milliseconds(median)} (from {Milliseconds(times[0])} to {Milliseconds(times[^1])}, {count} runs)";
    }

    private static string Phases(FolderTaskFeed.RefreshTimes t) =>
        string.Join(", ", new (string, TimeSpan)[]
        {
            ("total", t.Total), ("wait for seek", t.Wait), ("icon", t.Icon), ("DrivenBy", t.DrivenBy), ("Identity", t.Identity),
            ("workflow", t.Workflow), ("log read", t.LogRead), ("Kept", t.Kept), ("view build", t.Build), ("open repository", t.Open),
            ("branch resolves", t.Resolves), ("ReadEscalations", t.Escalations), ("RefreshUnapproved", t.Unapproved), ("of it Head", t.Head),
        }.Select(p => $"{p.Item1} {Milliseconds(p.Item2.TotalMilliseconds)}"));

    private static string Milliseconds(double time) => string.Create(CultureInfo.InvariantCulture, $"{time:F2} ms");

    private static string TaskId(int number) => LargeWorld.TaskId(number);

    private static string LogPath(TestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");

    private static void Say(TestRepo repo, string taskId)
    {
        var store = new EventStore(LogPath(repo, taskId));
        store.Append(new AgentOutput { StepId = "review-5", Attempt = 1, Kind = "text", Text = "One more line.", Seq = store.ReadAll()[^1].Seq + 1, At = DateTimeOffset.UnixEpoch });
    }

    /// <summary>The large world on real git, each running task held by a lock as a driver holds it. Returns the size of the task logs.</summary>
    private static long Build(TestRepo repo, List<TaskLock> locks) => LargeWorld.Build(
        repo.Root,
        (path, text) => repo.Write(path, text),
        message => repo.Commit(message),
        () => repo.Git("rev-parse", "HEAD"),
        () => PlanApprovals.Approve(repo.Root, RealGit.Source, Plan, 1_000_000_000, ["src/**"], TimeProvider.System),
        TestRepo.DefaultConfig.Models,
        i =>
        {
            if (i < FirstAtGate)
            {
                locks.Add(TaskLock.Take(Path.Combine(repo.TasksDirectory, TaskId(i)), TaskId(i)));
            }
        });
}
