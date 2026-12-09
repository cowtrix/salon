using System.Diagnostics;
using System.Globalization;
using System.Text;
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
[Trait("Tier", "process")]
public class PageTimingTests(ITestOutputHelper output)
{
    private const int Tasks = 50;
    private const int AgentsPerTask = 6;
    private const int PlanSteps = 40;

    /// <summary>The first tasks are the plan's, each on a step of its own, and are running.</summary>
    private const int PlanTasks = 30;

    /// <summary>The tasks from here on wait at their gate; those before are running, each held as a driver holds it.</summary>
    private const int FirstAtGate = 40;

    private static readonly Address Plan = new("TST", "PL", 1);

    [Fact]
    public void The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out()
    {
        using var repo = new TestRepo();
        var locks = new List<TaskLock>();
        try
        {
            var bytes = Build(repo, locks);
            var feed = new FolderTaskFeed(FixedRepositories.Of(repo.Root), NullLogger<FolderTaskFeed>.Instance);

            var first = Time(() => Assert.True(feed.Refresh()));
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
            output.WriteLine($"Phases of the first read: {Phases(firstPhases)}");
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

    private static string TaskId(int number) => $"task-{number:D2}";

    private static string LogPath(TestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");

    private static void Say(TestRepo repo, string taskId)
    {
        var store = new EventStore(LogPath(repo, taskId));
        store.Append(new AgentOutput { StepId = "review-5", Attempt = 1, Kind = "text", Text = "One more line.", Seq = store.ReadAll()[^1].Seq + 1, At = DateTimeOffset.UnixEpoch });
    }

    /// <summary>
    /// Commits and approves the plan, and writes the task folders as drivers would leave them, without starting
    /// one: to drive so many tasks would start thousands of processes. Returns the size of the task logs.
    /// </summary>
    private static long Build(TestRepo repo, List<TaskLock> locks)
    {
        var letters = Enumerable.Range(0, PlanSteps).Select(i => i < 26 ? $"{(char)('a' + i)}" : $"a{(char)('a' + i - 26)}").ToList();
        var document = new StringBuilder("# A large plan\n\nTerritory: src/**\n\n");
        for (var i = 0; i < PlanSteps; i++)
        {
            var marks = i == PlanSteps - 1 ? $"{{after {string.Join(", ", letters[(i - 4)..i])}; gate}} " : i >= 4 ? $"{{after {letters[i - 4]}}} " : "";
            document.Append(CultureInfo.InvariantCulture, $"- [ ] [[{letters[i]}]] {marks}**Step {i + 1} is done.** What the step asks for, in a line of the length a plan's lines tend to have.\n");
        }

        repo.Write($"docs/salon/plans/{Plan}-large.md", document.ToString());
        repo.Commit("A large plan");
        PlanApprovals.Approve(repo.Root, null, Plan, 1_000_000_000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, Plan);
        var head = repo.Git("rev-parse", "HEAD");

        var bytes = 0L;
        for (var i = 0; i < Tasks; i++)
        {
            var id = TaskId(i);
            var step = i < PlanTasks ? letters[i] : null;
            var workflow = LargeWorkflow(gate: step is null);
            var address = step is null ? $"TST-TK-{i + 1}" : $"{Plan}-{i + 1}";
            if (step is not null)
            {
                log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = address, Steps = [step] });
            }

            var started = new TaskStarted
            {
                TaskId = id,
                WorkflowId = workflow.Id,
                BaseCommit = head,
                TaskBranch = $"salon/{id}",
                Description = $"Task {i + 1} of a large world.\n{Words(1000)}",
                Models = TestRepo.DefaultConfig.Models,
                Address = address,
                Plan = step is null ? null : Plan.ToString(),
                Steps = step is null ? null : [$"{Plan}{step}"],
            };
            var lines = Events(started, workflow, head, atGate: i >= FirstAtGate)
                .Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UnixEpoch.AddSeconds((i * 10_000) + n) }) + "\n");

            repo.Write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(workflow));
            repo.Write($"docs/salon/tasks/{id}/events.jsonl", string.Concat(lines));
            bytes += new FileInfo(LogPath(repo, id)).Length;
            if (i < FirstAtGate)
            {
                locks.Add(TaskLock.Take(Path.Combine(repo.TasksDirectory, id), id));
            }
        }

        return bytes;
    }

    private static Workflow LargeWorkflow(bool gate)
    {
        List<Step> steps =
        [
            new() { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
            new() { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            .. Enumerable.Range(1, AgentsPerTask - 1).Select(n => new Step { Id = $"review-{n}", Kind = StepKind.Verify, Model = "verifier", Verifies = ["implement"] }),
        ];
        if (gate)
        {
            steps.Add(new() { Id = "approve", Kind = StepKind.HumanGate });
        }

        return new Workflow { Id = "large", Steps = steps };
    }

    /// <summary>A task's log with one attempt at each step: all ended and the gate open, or the last agent still at work.</summary>
    private static IEnumerable<TaskEvent> Events(TaskStarted started, Workflow workflow, string head, bool atGate)
    {
        yield return started;
        var last = workflow.Steps.Last(s => s.RunsOnProvider).Id;
        foreach (var step in workflow.Steps.Where(s => s.Kind != StepKind.HumanGate))
        {
            yield return new StepStarted { StepId = step.Id, Attempt = 1, BaseCommit = head, Model = step.RunsOnProvider ? TestRepo.DefaultConfig.Models[step.Model] : null };
            if (step.RunsOnProvider)
            {
                for (var turn = 0; turn < 10; turn++)
                {
                    yield return new AgentOutput { StepId = step.Id, Attempt = 1, Kind = "text", Text = Words(300) };
                    yield return new AgentOutput { StepId = step.Id, Attempt = 1, Kind = "toolCall", Text = $"Read {{\"file_path\":\"src/File{turn}.cs\"}}" };
                    yield return new UsageReported { StepId = step.Id, Attempt = 1, InputTokens = 20_000, OutputTokens = 500, CachedInputTokens = 15_000 };
                }

                yield return new FileChanged { StepId = step.Id, Attempt = 1, Path = "src/File.cs" };
            }
            else
            {
                foreach (var check in step.Checks)
                {
                    yield return new CheckResult { StepId = step.Id, Attempt = 1, Name = check, ExitCode = 0, Output = Words(4000) };
                }
            }

            if (atGate || step.Id != last)
            {
                yield return new StepFinished { StepId = step.Id, Attempt = 1, Succeeded = true, Commit = head, Result = Words(1000) };
            }
        }

        if (atGate)
        {
            yield return new GateOpened { StepId = "approve" };
        }
    }

    private static string Words(int length) => string.Concat(Enumerable.Repeat("some words ", (length / 11) + 1))[..length];
}
