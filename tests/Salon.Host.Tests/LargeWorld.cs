using System.Globalization;
using System.Text;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>
/// A large world's task folders and approved plan, as drivers would leave them, without starting one: to drive so many
/// tasks would start thousands of processes. What a repository is, is left to the caller of <see cref="Build"/>.
/// </summary>
internal static class LargeWorld
{
    public const int Tasks = 50;
    public const int AgentsPerTask = 6;
    public const int PlanSteps = 40;

    /// <summary>The first tasks are the plan's, each on a step of its own, and are running.</summary>
    public const int PlanTasks = 30;

    /// <summary>The tasks from here on wait at their gate; those before are running, each held as a driver holds it.</summary>
    public const int FirstAtGate = 40;

    public static readonly Address Plan = new("TST", "PL", 1);

    public static string TaskId(int number) => $"task-{number:D2}";

    /// <summary>The world on a simulated repository, its plan approved, with no task held by a driver.</summary>
    /// <param name="placed">Told of each task once its folder is written.</param>
    public static Engine.Tests.SimulatedTestRepo OnSimulated(Action<Engine.Tests.SimulatedTestRepo, int>? placed = null)
    {
        var repo = new Engine.Tests.SimulatedTestRepo();
        Build(
            repo.Root,
            (path, text) => repo.Write(path, text),
            message => repo.Commit(message),
            () => repo.Head(),
            () => PlanApprovals.Approve(repo.Root, repo.Source, Plan, 1_000_000_000, ["src/**"], TimeProvider.System),
            Engine.Tests.SimulatedTestRepo.DefaultConfig.Models,
            i => placed?.Invoke(repo, i));
        return repo;
    }

    /// <summary>
    /// Commits and approves the plan, and writes the task folders. <paramref name="placed"/> is told of each task once its
    /// folder is written. Returns the size of the task logs.
    /// </summary>
    public static long Build(string root, Action<string, string> write, Action<string> commit, Func<string> head, Action approve, IReadOnlyDictionary<string, string> models, Action<int> placed)
    {
        var letters = Enumerable.Range(0, PlanSteps).Select(i => i < 26 ? $"{(char)('a' + i)}" : $"a{(char)('a' + i - 26)}").ToList();
        var document = new StringBuilder("# A large plan\n\nTerritory: src/**\n\n");
        for (var i = 0; i < PlanSteps; i++)
        {
            var marks = i == PlanSteps - 1 ? $"{{after {string.Join(", ", letters[(i - 4)..i])}; gate}} " : i >= 4 ? $"{{after {letters[i - 4]}}} " : "";
            document.Append(CultureInfo.InvariantCulture, $"- [ ] [[{letters[i]}]] {marks}**Step {i + 1} is done.** What the step asks for, in a line of the length a plan's lines tend to have.\n");
        }

        write($"docs/salon/plans/{Plan}-large.md", document.ToString());
        commit("A large plan");
        approve();
        var log = new PlanLog(root, Plan);
        var tip = head();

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
                BaseCommit = tip,
                TaskBranch = $"salon/{id}",
                Description = $"Task {i + 1} of a large world.\n{Words(1000)}",
                Models = models,
                Address = address,
                Plan = step is null ? null : Plan.ToString(),
                Steps = step is null ? null : [$"{Plan}{step}"],
            };
            var lines = Events(started, workflow, tip, models, atGate: i >= FirstAtGate)
                .Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UnixEpoch.AddSeconds((i * 10_000) + n) }) + "\n");

            write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(workflow));
            var text = string.Concat(lines);
            write($"docs/salon/tasks/{id}/events.jsonl", text);
            bytes += Encoding.UTF8.GetByteCount(text);
            placed(i);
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
    private static IEnumerable<TaskEvent> Events(TaskStarted started, Workflow workflow, string head, IReadOnlyDictionary<string, string> models, bool atGate)
    {
        yield return started;
        var last = workflow.Steps.Last(s => s.RunsOnProvider).Id;
        foreach (var step in workflow.Steps.Where(s => s.Kind != StepKind.HumanGate))
        {
            yield return new StepStarted { StepId = step.Id, Attempt = 1, BaseCommit = head, Model = step.RunsOnProvider ? models[step.Model] : null };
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
