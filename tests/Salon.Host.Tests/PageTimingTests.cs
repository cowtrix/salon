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
/// they vary by machine. The repository is the simulation, so the times hold salon's own work and none of git's.
/// </summary>
public class PageTimingTests(ITestOutputHelper output)
{
    private const int Tasks = LargeWorld.Tasks;
    private const int AgentsPerTask = LargeWorld.AgentsPerTask;
    private const int PlanSteps = LargeWorld.PlanSteps;
    private const int PlanTasks = LargeWorld.PlanTasks;
    private const int FirstAtGate = LargeWorld.FirstAtGate;

    private static readonly Address Plan = LargeWorld.Plan;

    [Fact]
    public void The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out()
    {
        var locks = new List<TaskLock>();
        using var repo = LargeWorld.OnSimulated((built, i) =>
        {
            // Each running task is held by a lock, as a driver holds it.
            if (i < FirstAtGate)
            {
                locks.Add(TaskLock.Take(Path.Combine(built.TasksDirectory, TaskId(i)), TaskId(i)));
            }
        });
        try
        {
            var bytes = Enumerable.Range(0, Tasks).Sum(i => new FileInfo(LogPath(repo, TaskId(i))).Length);
            var feed = new FolderTaskFeed(FixedRepositories.Of(repo.Root, repo.Source), NullLogger<FolderTaskFeed>.Instance, repo.Source,
                TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source),
                TimeProvider.System, dataFolder: null, TestEngine.Of<SpendingLimitFactory>(repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), open: repo.Source.ArchiveAt, isRepository: Directory.Exists);

            var calls = 1;
            bool Held() => feed.Tasks.Count >= Tasks && feed.Plans.Count > 0;
            var first = Time(() =>
            {
                Assert.True(feed.Refresh());
                // One refresh waits only SeekPatience for the look, which a loaded machine can outlast. Once the
                // tasks are held the look has ended, so nothing changes behind the quiet reads below.
                if (!Held())
                {
                    Until.True(() => { calls++; feed.Refresh(); return Held(); }, "the feed to read the tasks and the plan");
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

    private static string LogPath(SimulatedTestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");

    private static void Say(SimulatedTestRepo repo, string taskId)
    {
        var store = new EventStore(LogPath(repo, taskId));
        store.Append(new AgentOutput { StepId = "review-5", Attempt = 1, Kind = "text", Text = "One more line.", Seq = store.ReadAll()[^1].Seq + 1, At = DateTimeOffset.UnixEpoch });
    }
}
