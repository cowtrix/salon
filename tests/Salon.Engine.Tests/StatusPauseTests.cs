using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Host;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What <c>salon status</c> says of what a pause holds.</summary>
public sealed class StatusPauseTests : IDisposable
{
    private const string PlanAddress = "TST-PL-1";

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        Running = 1,
    });
    private readonly List<TaskLock> _driven = [];
    private int _number;

    public StatusPauseTests() => _repo.ConfigureUserName("test");

    public void Dispose()
    {
        _driven.ForEach(held => held.Dispose());
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    // The command keys a repository that is on no list by its folder's name.
    private string Key => Path.GetFileName(_repo.Root);

    private void Pause(params PauseNode[] nodes)
    {
        foreach (var node in nodes)
        {
            new PauseFile(_data.Path).Pause(Repository, node);
        }
    }

    private void Plan()
    {
        const string document = $"docs/salon/plans/{PlanAddress}-a-plan.md";
        _repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
    }

    private void CommitSpecialist()
    {
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
    }

    private void Specialist()
    {
        CommitSpecialist();
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, "migration", activations.Look(Repository, "migration").Difference!).Refusal);
    }

    private void Task(string id, bool ofPlan, bool driven, string? specialist, params TaskEvent[] events)
    {
        if (ofPlan)
        {
            new PlanLog(_repo.Root, new Address("TST", "PL", 1))
                .Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = $"TST-TK-{_number + 1}", Steps = ["a"] });
        }

        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = $"Do {id}",
            Address = $"TST-TK-{++_number}", Plan = ofPlan ? PlanAddress : null, Specialist = specialist, Seq = seq,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }

        if (driven)
        {
            _driven.Add(TaskLock.Take(folder, id));
        }
    }

    private void Task(string id, bool ofPlan = false, bool driven = false) => Task(id, ofPlan, driven, specialist: null);

    /// <param name="given">A process still gives the turn: here the test itself.</param>
    private void OpenTurn(string folder, bool given = true)
    {
        Directory.CreateDirectory(folder);
        new EventStore(Path.Combine(folder, ConversationHost.LogFile))
            .Append(new TurnStarted { Turn = 1, SessionId = Guid.NewGuid().ToString(), Fresh = true, UpTo = 0, Seq = 1 });
        if (given)
        {
            _driven.Add(TaskLock.Take(folder, "conversation"));
        }
    }

    private async Task<(int ExitCode, string Output)> Status(params string[] args) =>
        await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, ["status", .. args]);

    private static string[] Lines(string output) => output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static string LineOf(string output, string start) => Lines(output).Single(line => line.TrimStart().StartsWith(start, StringComparison.Ordinal));

    private static string SectionOf(string output, string start)
    {
        var lines = Lines(output);
        var at = Array.FindIndex(lines, line => line.TrimStart().StartsWith(start, StringComparison.Ordinal));
        return lines[..at].Last(line => !line.StartsWith(' '));
    }

    [Theory]
    [InlineData("repository", false, "Paused")]
    [InlineData("repository", true, "Pausing")]
    [InlineData("plan", false, "Paused")]
    [InlineData("plan", true, "Pausing")]
    [InlineData("task", false, "Paused")]
    [InlineData("task", true, "Pausing")]
    public async Task What_is_paused_is_paused_or_pausing_while_a_task_under_it_runs_and_never_stalled(string paused, bool driven, string state)
    {
        Plan();
        Task("one", ofPlan: true, driven);
        Pause(paused switch { "repository" => PauseNode.Repository, "plan" => PauseNode.Plan(PlanAddress), _ => PauseNode.Task("one") });

        var (exit, output) = await Status();

        Assert.Equal(Program.Ok, exit);
        var start = paused switch { "repository" => "Repository:", "plan" => PlanAddress, _ => "TST-TK-1" };
        Assert.EndsWith($": {state} · its own pause", LineOf(output, start));
        Assert.DoesNotContain("Stalled", output);
    }

    [Fact]
    public async Task What_only_a_parent_holds_names_each_parent()
    {
        Plan();
        Specialist();
        Task("one", ofPlan: true, driven: false, "migration");
        Assert.Null(new SpecialistControls(_data.Path, Key, TestEngine.Of<LandedWork>(_repo.Source)).Pause(Repository, "migration").Refusal);
        Pause(PauseNode.Repository, PauseNode.Plan(PlanAddress));

        var (_, output) = await Status();
        var (_, one) = await Status("TST-TK-1");

        Assert.EndsWith(": Paused · its own pause, held by the repository", LineOf(output, PlanAddress));
        const string held = ": Paused · held by plan TST-PL-1, held by the Specialist migration, held by the repository";
        Assert.EndsWith(held, LineOf(output, "TST-TK-1"));
        Assert.EndsWith(held, LineOf(one, "TST-TK-1"));
    }

    [Theory]
    [InlineData("desk", true, "Pausing", "Paused")]
    [InlineData("owner", true, "Pausing", "Pausing")]
    [InlineData("specialist", true, "Pausing", "Paused")]
    [InlineData("desk", false, "Paused", "Paused")]
    [InlineData("owner", false, "Paused", "Paused")]
    [InlineData("specialist", false, "Paused", "Paused")]
    public async Task A_turn_that_a_process_gives_under_a_held_repository_or_plan_makes_it_pausing(string agent, bool given, string repository, string plan)
    {
        Plan();
        Specialist();
        OpenTurn(agent switch
        {
            "desk" => DeskRoom.Folder(_data.Path, Key),
            "owner" => OwnerRoom.Folder(_data.Path, Key, new Address("TST", "PL", 1)),
            _ => SpecialistRoom.Folder(_data.Path, Key, "migration"),
        }, given);
        Pause(PauseNode.Repository);

        var (_, output) = await Status();

        Assert.StartsWith($"Repository: {repository} · ", LineOf(output, "Repository:"));
        Assert.Contains($": {plan} · held by the repository", LineOf(output, PlanAddress));
    }

    [Theory]
    [InlineData(false, false, ": Waiting: a free place · next: a ")]
    // The owner's turn is work, so no wait is said; what the plan starts next or stopped on still is.
    [InlineData(true, false, ": Running · next: a ")]
    [InlineData(true, true, ": Running · main conflicts with the plan's branch")]
    public async Task A_plan_whose_owner_takes_a_turn_reads_running_and_says_no_wait(bool turning, bool conflicted, string said)
    {
        Plan();
        // A task of no plan takes the one place, so the plan waits.
        Task("other", ofPlan: false, driven: true);
        if (conflicted)
        {
            new PlanLog(_repo.Root, new Address("TST", "PL", 1))
                .Append(TimeProvider.System, _ => new BranchConflicted { Tip = "1111111111", From = "2222222222", Paths = ["src/a.txt"] });
        }

        if (turning)
        {
            OpenTurn(OwnerRoom.Folder(_data.Path, Key, new Address("TST", "PL", 1)));
        }

        var (exit, output) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.Contains(said, LineOf(output, PlanAddress));
        Assert.Equal("Under way:", SectionOf(output, PlanAddress));
    }

    [Fact]
    public async Task A_held_task_or_plan_still_says_what_waits_on_the_person()
    {
        Plan();
        new PlanLog(_repo.Root, new Address("TST", "PL", 1))
            .Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "- [ ] [[c]] More." });
        Task("gate", ofPlan: false, driven: false, null, new GateOpened { StepId = "approve" });
        Task("escalated", ofPlan: false, driven: false, null, new Escalated { StepId = "implement", Reason = "The checks keep failing." });
        Task("asking", ofPlan: false, driven: false, null,
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "1111111111" },
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Which?", Background = "Two ways.", Blocks = "All." },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Asking = true, Result = "Asked." });
        Pause(PauseNode.Repository);

        var (_, output) = await Status();

        foreach (var (start, waits) in new[]
        {
            (PlanAddress, "Change 1 waits on you"), ("TST-TK-1", "Waiting on you · gate approve"),
            ("TST-TK-2", "Escalated · The checks keep failing."), ("TST-TK-3", "Waiting on you · a question"),
        })
        {
            Assert.EndsWith($"{waits} · Paused · held by the repository", LineOf(output, start));
            Assert.Equal("Waiting on you:", SectionOf(output, start));
        }
    }

    [Fact]
    public async Task A_paused_desk_or_owner_changes_nothing_and_neither_does_a_pause_since_lifted()
    {
        Plan();
        Task("one", ofPlan: true);
        Task("two", ofPlan: false, driven: false, null, new TaskPaused { Held = ["held by the repository"] });
        var (_, before) = await Status();

        Pause(PauseNode.Desk, PauseNode.Owner(PlanAddress));
        var (_, after) = await Status();

        Assert.Equal(before, after);
        Assert.EndsWith("Do two: Paused", LineOf(after, "TST-TK-2"));
    }

    [Fact]
    public async Task A_paused_repository_with_nothing_open_is_still_told()
    {
        Pause(PauseNode.Repository);

        var (_, output) = await Status();

        Assert.Equal("Repository: Paused · its own pause", Lines(output)[0]);
    }

    [Fact]
    public async Task A_damaged_pauses_file_is_told_with_its_reason_and_fails()
    {
        Task("one");
        File.WriteAllText(Path.Combine(_data.Path, PauseFile.FileName), "{ broken");

        var (exit, output) = await Status();
        var (oneExit, one) = await Status("TST-TK-1");

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal(Program.SetupFailed, oneExit);
        foreach (var said in new[] { output, one })
        {
            Assert.Contains("cannot be understood", said);
            Assert.Contains("TST-TK-1  Do one", said);
        }

        Assert.Contains("taskStarted", one);
    }

    [Fact]
    public async Task Damaged_activations_are_told_and_the_tasks_plans_and_pauses_are_still_printed()
    {
        Plan();
        Task("one", ofPlan: true, driven: false, "migration");
        Pause(PauseNode.Repository);
        File.WriteAllText(Path.Combine(_data.Path, SpecialistActivations.FileName), "{ broken");
        var before = DataFiles();

        var (exit, output) = await Status();

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("activations of Specialists", output);
        Assert.Contains("Repository: Paused · its own pause", output);
        Assert.EndsWith(": Paused · held by the repository", LineOf(output, "TST-TK-1"));
        Assert.Contains(PlanAddress, output);
        Assert.Equal(before, DataFiles());
    }

    [Fact]
    public async Task A_conversation_that_cannot_be_read_under_a_held_repository_is_told_and_the_rest_is_still_printed()
    {
        Task("one");
        var folder = SpecialistRoom.Folder(_data.Path, Key, "migration");
        OpenTurn(folder);
        Pause(PauseNode.Repository);
        using var locked = new FileStream(Path.Combine(folder, ConversationHost.LogFile), FileMode.Open, FileAccess.Read, FileShare.None);

        var (exit, output) = await Status();

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("Whether an agent is taking a turn could not be read", output);
        Assert.Contains("Repository: Paused · its own pause", output);
        Assert.Contains("TST-TK-1  Do one", output);
    }

    [Fact]
    public async Task Status_of_a_held_repository_leaves_the_data_folder_as_it_was()
    {
        CommitSpecialist();
        Pause(PauseNode.Repository);
        var before = DataFiles();

        var (exit, _) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.Equal(before, DataFiles());
    }

    private string[] DataFiles() =>
        [.. Directory.EnumerateFiles(_data.Path, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => $"{file}: {File.ReadAllText(file)}")];

    [Fact]
    public async Task The_command_and_the_pages_world_give_the_same_state_of_the_same_files()
    {
        Plan();
        Task("one", ofPlan: true, driven: true);
        Task("two");
        OpenTurn(DeskRoom.Folder(_data.Path, Key));
        Pause(PauseNode.Repository);

        var (_, output) = await Status();

        var tasks = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository(Key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
            TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), TimeProvider.System, _data.Path,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(_repo.Source), TestEngine.Of<TaskRecordsFactory>(_repo.Source), isRepository: Directory.Exists);
        Assert.True(SpinWait.SpinUntil(() => { tasks.Refresh(); return tasks.Tasks.Count == 2; }, TimeSpan.FromSeconds(30)), "The tasks were not read.");
        var page = new DeskFeed(
            tasks, _data.Path, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source)).World;

        foreach (var (start, node) in new[]
        {
            ("Repository:", Key), (PlanAddress, WorldView.PlanNodeId(Key, new Address("TST", "PL", 1))),
            ("TST-TK-1", WorldView.TaskNodeId(Key, "one")), ("TST-TK-2", WorldView.TaskNodeId(Key, "two")),
        })
        {
            Assert.Contains($": {page.Find(node)!.State} · ", LineOf(output, start));
        }
    }
}
