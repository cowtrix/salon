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

    /// <summary>
    /// What <see cref="AddEnded"/> wrote. A branch of each task and plan is named, and none is made: the caller's to make
    /// at <paramref name="Commit"/>, which holds each ended plan's document where its log says it is.
    /// </summary>
    public sealed record EndedWork(IReadOnlyList<string> Tasks, IReadOnlyList<Address> Plans, IReadOnlyList<string> Branches, string Commit);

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

    /// <summary>
    /// Adds work that has ended, as it would be left: folders of merged and rejected tasks, and logs and finished
    /// documents of landed and declined plans. It serves real git as the simulated repository.
    /// </summary>
    /// <remarks>
    /// The first <paramref name="plans"/> tasks are each a plan's, where there are as many. Numbers in addresses start at
    /// 101, clear of the world's own. Call it once.
    /// </remarks>
    /// <param name="commit">
    /// Called once, where there are plans, with their documents written as they were while open. What is written after
    /// that, the documents' move to where finished ones are kept among it, is the caller's to commit.
    /// </param>
    /// <param name="head">Asked after that commit: every ended task and plan was cut from it and merged at it.</param>
    public static EndedWork AddEnded(string root, Action<string, string> write, Action<string> commit, Func<string> head, IReadOnlyDictionary<string, string> models, int tasks, int plans)
    {
        var documents = Enumerable.Range(0, plans)
            .Select(i => (Name: $"{new Address("TST", "PL", 101 + i)}-ended.md", Text: $"# Ended plan {i + 1}\n\nTerritory: ended/{i + 1}/**\n\n- [x] [[a]] One.\n- [x] [[b]] {{after a; gate}} Two.\n"))
            .ToList();
        foreach (var (name, text) in documents)
        {
            write($"docs/salon/plans/{name}", text);
        }

        if (plans > 0)
        {
            commit("Ended plans, still open");
        }

        var cut = head();
        var workflow = new Workflow
        {
            Id = "small",
            Steps =
            [
                new() { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
                new() { Id = "approve", Kind = StepKind.HumanGate },
            ],
        };
        var taskIds = new List<string>();
        var branches = new List<string>();
        var ofPlans = new List<Address>();
        for (var i = 0; i < tasks; i++)
        {
            var id = $"ended-{i + 1:D4}";
            Address? plan = i < plans ? new("TST", "PL", 101 + i) : null;
            var minted = new Address("TST", "TK", 101 + i);
            var (address, branch) = (minted.ToString(), minted.Branch);
            var rejected = plan is null && i % 10 == 9;
            var at = DateTimeOffset.UnixEpoch.AddDays(-1).AddSeconds(i * 10);
            TaskEvent[] events =
            [
                new TaskStarted
                {
                    TaskId = id,
                    WorkflowId = workflow.Id,
                    BaseCommit = cut,
                    TaskBranch = branch,
                    Description = $"Ended task {i + 1} of a large world.\n{Words(200)}",
                    Models = models,
                    Address = address,
                    Plan = plan?.ToString(),
                    Steps = plan is null ? null : [$"{plan}a"],
                },
                new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = cut, Model = models["strong"] },
                new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = Words(300) },
                new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 20_000, OutputTokens = 500, CachedInputTokens = 15_000 },
                new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = cut },
                new GateOpened { StepId = "approve" },
                new GateDecided { StepId = "approve", Approved = !rejected, By = "person" },
                new TaskFinished { Outcome = rejected ? TaskOutcome.Rejected : TaskOutcome.Approved },
                new SummaryRecorded { Commit = cut },
                .. rejected ? Array.Empty<TaskEvent>() : [new Merged { Into = "main", Commit = cut }],
            ];

            write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(workflow));
            write($"docs/salon/tasks/{id}/task.json", TaskInfoJson.Write(new TaskInfo { TaskId = id, WorkflowId = workflow.Id, TaskBranch = branch, Address = address }));
            write($"docs/salon/tasks/{id}/events.jsonl", string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = at.AddSeconds(n) }) + "\n")));
            taskIds.Add(id);
            branches.Add(branch);
        }

        for (var i = 0; i < plans; i++)
        {
            var plan = new Address("TST", "PL", 101 + i);
            var declined = i % 8 == 7;
            var (name, text) = documents[i];
            File.Delete(Path.Combine(root, "docs", "salon", "plans", name));
            write($"docs/salon/plans/{(declined ? "declined" : "done")}/{name}", text);

            var log = new PlanLog(root, plan);
            void Record(PlanEvent e) => log.Append(TimeProvider.System, _ => e);
            Record(new PlanApproved
            {
                Plan = plan.ToString(),
                Branch = plan.Branch,
                Document = $"docs/salon/plans/{name}",
                Base = cut,
                Into = "main",
                Steps =
                [
                    new ApprovedStep { Letter = "a", Text = "One." },
                    new ApprovedStep { Letter = "b", Text = "Two.", After = [$"{plan}a"], Gate = true },
                ],
                Budget = 1_000_000,
                Territory = [$"ended/{i + 1}/**"],
                By = "person",
            });
            if (i < tasks)
            {
                Record(new TaskDispatched { TaskId = taskIds[i], Address = new Address("TST", "TK", 101 + i).ToString(), Steps = ["a"] });
                Record(new TaskMerged { TaskId = taskIds[i], Commit = cut });
            }

            if (declined)
            {
                Record(new PlanDeclined { By = "person", Reason = "Not wanted.", Commit = cut, Tag = $"salon/declined/{plan}" });
            }
            else
            {
                Record(new LandingApproved { Gate = "b", Commit = cut, By = "person" });
                Record(new LandingMerged { Gate = "b", Commit = cut, From = cut });
            }

            ofPlans.Add(plan);
            branches.Add(plan.Branch);
        }

        return new EndedWork(taskIds, ofPlans, branches, cut);
    }

    /// <param name="Head">Where the repository's branch is to be moved.</param>
    /// <param name="Tasks">The merged tasks, each by its address and the commit its log says it merged.</param>
    /// <param name="Ids">
    /// Every commit by name. <c>d</c> was merged into the branch. <c>m</c> was merged into a plan's branch, and <c>s</c> is a
    /// task of no plan squashed onto it, both carried by the plan's squash. <c>w</c> is what that task built, so its squash
    /// is inside the plan's. <c>J</c> joins the plan's squash to its branch. <c>x</c> came after and never landed.
    /// </param>
    public sealed record MergedWork(string Head, IReadOnlyList<(string Address, string Commit)> Tasks, IReadOnlyDictionary<string, string> Ids);

    /// <summary>
    /// Adds merged tasks with commits of their own, and the landings of the plans that carried them: <paramref name="direct"/>
    /// tasks merged into the branch, and then <paramref name="landings"/> squashed landings of
    /// <paramref name="tasksEach"/> + 4 tasks each.
    /// </summary>
    /// <param name="start">The repository's head, which the commits are built on.</param>
    /// <param name="make">
    /// Makes the commits, given by name with their parents' names, parents first, and returns the id of each and of
    /// <c>start</c>. Numbers in addresses start at 1001.
    /// </param>
    public static MergedWork AddMerged(
        string root, Action<string, string> write, IReadOnlyDictionary<string, string> models, string start,
        Func<string, IReadOnlyList<(string Name, string[] Parents)>, IReadOnlyDictionary<string, string>> make,
        int direct, int landings, int tasksEach)
    {
        var commits = new List<(string Name, string[] Parents)>();
        var tasks = new List<(string Work, string Merge, bool Squashed)>();
        var landed = new List<(string From, string Stretch, string Squash, string Join)>();
        string On(string name, params string[] parents)
        {
            commits.Add((name, parents));
            return name;
        }

        var main = "start";
        for (var i = 0; i < direct; i++)
        {
            main = On($"d{i}", main);
            tasks.Add((main, main, false));
        }

        for (var l = 0; l < landings; l++)
        {
            var tip = main;
            for (var t = 0; t < tasksEach; t++)
            {
                tip = On($"m{l}.{t}", tip);
                tasks.Add((tip, tip, false));
            }

            var work = On($"w{l}", tip);
            tip = On($"s{l}", tip);
            tasks.Add((work, tip, true));
            tasks.Add((work, work, false));
            var squash = On($"S{l}", main);
            var join = On($"J{l}", tip, squash);
            landed.Add((main, tip, squash, join));
            main = squash;
            tasks.Add((join, join, false));
            var after = On($"x{l}", join);
            tasks.Add((after, after, false));
        }

        var ids = make(start, commits);
        var merged = tasks
            .Select((task, i) => (WriteMerged(write, models, 1001 + i, ids["start"], ids[task.Work], ids[task.Merge], task.Squashed), ids[task.Merge]))
            .ToList();
        for (var l = 0; l < landed.Count; l++)
        {
            var (from, stretch, squash, join) = landed[l];
            new PlanLog(root, new Address("TST", "PL", 201 + l)).Append(
                TimeProvider.System, _ => new LandingMerged { Gate = "b", Commit = ids[squash], From = ids[from], Stretch = ids[stretch], Join = ids[join] });
        }

        return new MergedWork(ids[main], merged, ids);
    }

    /// <summary>Writes the folder of one merged task of no plan, and returns its address.</summary>
    public static string WriteMerged(
        Action<string, string> write, IReadOnlyDictionary<string, string> models, int number, string cut, string work, string merge, bool squashed)
    {
        var id = $"merged-{number}";
        var address = $"TST-TK-{number}";
        var workflow = new Workflow { Id = "small", Steps = [new() { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] }] };
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = id, WorkflowId = workflow.Id, BaseCommit = cut, TaskBranch = $"salon/{id}", Description = $"Merged task {number}.", Models = models, Address = address },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = cut, Model = models["strong"] },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = work },
            new TaskFinished { Outcome = TaskOutcome.Approved },
            new Merged { Into = "main", Commit = merge, Squashed = squashed },
        ];

        write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(workflow));
        write($"docs/salon/tasks/{id}/events.jsonl", string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UnixEpoch.AddSeconds((number * 10) + n) }) + "\n")));
        return address;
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
