using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary><c>salon status</c>: where a repository's work stands.</summary>
public class StatusCommandTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Resets = Now.AddHours(3);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { Running = 1 });
    private readonly TempFolder _data = new();
    private int _number;

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private void Task(string id, int hoursAgo, params TaskEvent[] events)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var address = $"TST-TK-{++_number}";
        // What a wait on the task's address is looked up in.
        File.WriteAllText(
            Path.Combine(folder, "task.json"),
            TaskInfoJson.Write(new TaskInfo { TaskId = id, WorkflowId = "reviewed", TaskBranch = $"salon/{id}", Address = address }));
        var at = Now.AddHours(-hoursAgo);
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = $"Do {id}",
            Address = address, Seq = seq, At = at,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq, At = at });
        }
    }

    private Task<(int ExitCode, string Output)> Status(params string[] args) => StatusIn(_repo.Root, args);

    [Fact]
    public async Task A_task_waiting_at_its_gate_shows_the_follow_up_it_leaves()
    {
        Task("waits", 1,
            new FollowUpLeft { StepId = "implement", Attempt = 1, Title = "Watch the import", Try = "Read the log.", Judge = "No row is skipped.", Days = 3 },
            new GateOpened { StepId = "approve" });

        var (_, all) = await Status();
        var (_, one) = await Status("TST-TK-1");

        Assert.Contains("gate approve, with a follow-up: Watch the import", all);
        Assert.All(["Watch the import", "3 days after the work lands", "Read the log.", "No row is skipped."], part => Assert.Contains(part, one));
    }

    [Fact]
    public async Task A_due_follow_up_record_and_a_failed_one_are_listed_as_waiting()
    {
        _repo.ConfigureUserName("test");
        foreach (var (number, title) in new[] { (1, "Watch the import"), (2, "Watch the export") })
        {
            var address = new Address("TST", "FU", number);
            FollowUpRecords.Write(_repo.Root, new FollowUpRecord
            {
                Address = address, Title = title, Follows = new Address("TST", "TK", 1), Commits = [], Try = "Read the log.", Judge = "No row is skipped.", Days = 0,
            });
            _repo.CommitPath(FollowUpRecord.PathOf(address), "A record");
        }

        new FollowUpMarks(TimeProvider.System).Mark(
            PlanLandings.Open(_repo.Root, _repo.Source), new Address("TST", "FU", 2), FollowUpMarkKind.Failed, PlanMarksDone.ByCommand, "Rows are skipped.");

        var (_, output) = await InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, ["status"]);

        Assert.Contains("TST-FU-1  Watch the import: Follow-up is due", output);
        Assert.Contains("TST-FU-2  Watch the export: Follow-up failed", output);
    }

    private Task<(int ExitCode, string Output)> StatusIn(string folder, params string[] args) => InProcessSalon.RunAsync(
        folder, _data.Path, _repo.Source, salon => salon.AddSingleton<TimeProvider>(new HardeningTests.FixedTime(Now)), ["status", .. args]);

    private static string LineOf(string output, string holds) => output.ReplaceLineEndings("\n").Split('\n').Single(line => line.Contains(holds, StringComparison.Ordinal));

    private static TaskEvent[] Merge(string into) => [new TaskFinished { Outcome = TaskOutcome.Approved }, new Merged { Into = into, Commit = "2222222222" }];

    private static readonly Address Pointing = new("TST", "PL", 1);

    /// <summary>A commit on no branch, so behind no tip, which only the squash of the task <c>squashed</c> carried.</summary>
    private string CarriedCommit() =>
        _repo.Source.Open(_repo.Root, new("test", "test@localhost")).CommitAs(_repo.Head(), [_repo.Head()], new CommitMessage(CommitKind.Change, "work"));

    /// <summary>
    /// Ended tasks, one merged by a squash, one rejected after two attempts on two models, one given up, one approved
    /// with nothing to merge and one that mended, itself squash-merged into the first's branch. They are pointed at by
    /// an approved plan, by its wait on the mending task, which only the first's squash meets, and by the mend of its
    /// failed step. Returns the repository's key on the machine's list.
    /// </summary>
    private string EndedWork()
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.ConfigureUserName("test");
        _repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a, TST-TK-5; gate} Land.\n");
        _repo.Commit("Plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, Pointing, 1_000_000, ["src/**"], TimeProvider.System);
        var head = _repo.Head();
        var work = CarriedCommit();
        TaskEvent[] Worked(string commit, params string[] models) =>
        [
            .. models.SelectMany((model, i) => new TaskEvent[]
            {
                new StepStarted { StepId = "implement", Attempt = i + 1, BaseCommit = head, Model = model },
                new UsageReported { StepId = "implement", Attempt = i + 1, InputTokens = 1000, OutputTokens = 100 },
                new StepFinished { StepId = "implement", Attempt = i + 1, Succeeded = true, Commit = commit },
            }),
        ];
        TaskEvent[] approved = [new TaskFinished { Outcome = TaskOutcome.Approved }];
        var models = SimulatedTestRepo.DefaultConfig.Models;

        Task("squashed", 5, [.. Worked(work, models["strong"]), .. approved, new Merged { Into = "main", Commit = head, Squashed = true }]);
        Task("rejected", 4, [.. Worked(head, models["strong"], models["verifier"]), new TaskFinished { Outcome = TaskOutcome.Rejected }]);
        Task("dropped", 3, [.. Worked(head, models["strong"]), new GivenUp { By = "Sam", Reason = "Not wanted." }]);
        Task("nothing", 2, [.. Worked(head, models["strong"]), .. approved]);
        Task("mended", 1, [.. Worked(work, models["strong"]), .. approved, new Merged { Into = "salon/squashed", Commit = work, Squashed = true }]);

        var log = new PlanLog(_repo.Root, Pointing);
        foreach (var (id, number) in new[] { ("squashed", 1), ("rejected", 2), ("dropped", 3), ("nothing", 4) })
        {
            log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = $"TST-TK-{number}", Steps = ["b"] });
        }

        log.Append(TimeProvider.System, _ => new TaskMerged { TaskId = "squashed", Commit = head });
        PlanMarksDone.Fail(PlanLandings.Open(_repo.Root, _repo.Source), _repo.Source, Pointing, "a", PlanMarksDone.ByCommand, "It broke.", TimeProvider.System);

        var key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
        var desk = new ConversationSettings(DeskRoom.Folder(_data.Path, key), _repo.Root, "model", "prompt");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var failure = Assert.Single(log.State().Failures).Seq;
        host.Record(desk, new TaskProposed { Id = "TST-PR-1", Name = "Mend it", Description = "Mend.", Workflow = "direct", Mends = new("TST-PL-1a", failure) });
        host.Record(desk, new ProposalDecided { Id = "TST-PR-1", Approved = true, TaskId = "mended" });
        return key;
    }

    [Fact]
    public async Task A_proposal_that_a_fork_holds_names_the_fork_whether_it_is_open_or_approved()
    {
        var key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
        var desk = new ConversationSettings(DeskRoom.Folder(_data.Path, key), _repo.Root, "model", "prompt");
        Directory.CreateDirectory(desk.Directory);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(desk, new TaskProposed { Id = "TST-PR-1", Name = "Open one", Description = "d", Workflow = "direct" });
        host.Record(desk, new TaskProposed { Id = "TST-PR-2", Name = "Approved one", Description = "d", Workflow = "direct", After = ["TST-TK-7"] });
        host.Record(desk, new ProposalDecided { Id = "TST-PR-2", Approved = true, Waiting = true });
        host.Record(desk, new ForkPut
        {
            Id = "TST-PR-3",
            Fork = "Which way?",
            Options = [new ForkOption("a", "one", "x", "none"), new ForkOption("b", "two", "y", "none")],
            Holds = ["TST-PR-1", "TST-PR-2"],
        });

        var (_, output) = await Status();

        Assert.EndsWith("Waiting on you; held by TST-PR-3", LineOf(output, "TST-PR-1  "));
        Assert.EndsWith("Waiting on TST-TK-7, TST-PR-3", LineOf(output, "TST-PR-2  "));
    }

    private string RecordOf(string id) => Path.Combine(_repo.TasksDirectory, id, TaskRecords.FileName);

    private int Opened() => EventStore.LogsOpened(_repo.TasksDirectory);

    private static readonly string[] Ended = ["squashed", "rejected", "dropped", "nothing", "mended"];

    private int[] RecordsOpened() => [.. Ended.Select(id => TaskRecords.Opened(Path.Combine(_repo.TasksDirectory, id)))];

    private FolderTaskFeed Feed(string key) => new(
        new FixedRepositories(new ListedRepository(key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
        TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), new HardeningTests.FixedTime(Now), _data.Path,
        TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(_repo.Source),
        TestEngine.Of<TaskRecordsFactory>(_repo.Source), isRepository: Directory.Exists);

    [Fact]
    public async Task Once_ended_tasks_have_records_status_and_a_new_page_open_no_log_of_theirs_and_say_the_same()
    {
        var key = EndedWork();
        var spending = TestEngine.Of<SpendingLimitFactory>(_repo.Source).For(_repo.Root);
        var plan = new PlanLog(_repo.Root, Pointing).State();
        var fromLogs = spending.Plan(Pointing, plan);

        var (exit, first) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.All(Ended, id => Assert.True(File.Exists(RecordOf(id)), id));
        var opened = Opened();
        var read = RecordsOpened();

        var (_, second) = await Status();

        Assert.Equal(first, second);
        Assert.Equal(opened, Opened());
        // The plan, its wait, its spending and the list each ask of these tasks, and share one reading.
        Assert.Equal(read.Select(count => count + 1), RecordsOpened());
        Assert.Equal(fromLogs, spending.Plan(Pointing, plan));

        var unmet = false;
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        Assert.True(TestEngine.Of<OutsideMet>(_repo.Source).Holds(repository, repository.Head(), new After(new Address("TST", "TK", 5), null), ref unmet));
        Assert.Equal(opened, Opened());

        using var feed = Feed(key);
        read = RecordsOpened();
        feed.Refresh();

        Assert.Equal(Ended.Length, feed.Tasks.Count);
        Assert.Contains(feed.Plans, p => p.Plan.EscalationsRead);
        Assert.Equal(read.Select(count => count + 1), RecordsOpened());
        Assert.Equal(opened, Opened());

        // A task whose record is there is retried: the append removes the record, and the running page sees it open.
        new EventStore(Path.Combine(_repo.TasksDirectory, "dropped", "events.jsonl")).Append(new Retried { StepId = "implement", From = "implement", Seq = 100, At = Now });
        feed.Refresh();

        Assert.False(File.Exists(RecordOf("dropped")));
        var retried = feed.Tasks.Single(task => task.TaskId == "dropped");
        Assert.False(retried.GivenUp);
        Assert.False(retried.Stripped);
    }

    [Fact]
    public void A_new_page_reads_a_log_with_no_record_once_to_show_it_and_once_to_write_the_record()
    {
        Task("merged", 2, Merge("main"));
        var key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
        var opened = Opened();
        using var feed = Feed(key);

        Assert.True(SpinWait.SpinUntil(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, TimeSpan.FromSeconds(30)));

        Assert.True(File.Exists(RecordOf("merged")));
        Assert.Equal(opened + 2, Opened());
    }

    [Fact]
    public async Task Inside_a_step_status_says_the_same_and_writes_no_record()
    {
        EndedWork();
        var inside = await InProcessSalon.RunAsync(
            _repo.Root, _data.Path, _repo.Source,
            salon => salon.AddSingleton<TimeProvider>(new HardeningTests.FixedTime(Now))
                .AddSingleton<Variables>(_ => name => name == StepMark.Variable ? StepMark.Value : null),
            ["status"]);

        Assert.Equal(Program.Ok, inside.ExitCode);
        Assert.All(Ended, id => Assert.False(File.Exists(RecordOf(id)), id));

        var (_, outside) = await Status();

        Assert.Equal(outside, inside.Output);
    }

    [Fact]
    public async Task What_waits_on_the_person_comes_first_each_in_the_pages_words()
    {
        Task("left", 5);
        Task("gate", 4, new GateOpened { StepId = "approve" });
        Task("escalated", 3, new Escalated { StepId = "implement", Reason = "The checks keep failing." });
        Task("limited", 2, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = Resets });
        Task("held", 1, new TaskFinished { Outcome = TaskOutcome.Approved }, new MergeHeld { Into = "main", Reason = "main is checked out with changes." });
        Task("capped", 1, new BudgetExceeded { Used = 2, Budget = 1, Until = Resets });

        var (exit, output) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("TST-TK-2  Do gate: Waiting on you · gate approve", output);
        Assert.Contains("TST-TK-3  Do escalated: Escalated · The checks keep failing.", output);
        Assert.Contains($"TST-TK-4  Do limited: Provider limit · resets {Resets.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}", output);
        Assert.Contains("TST-TK-5  Do held: Not merged · main is checked out with changes.", output);
        Assert.Contains($"TST-TK-6  Do capped: At limit · resets {Resets.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}", output);
        Assert.Contains("TST-TK-1  Do left: Stalled", output);
        Assert.StartsWith("Waiting on you:", output);
        Assert.True(output.IndexOf("TST-TK-5", StringComparison.Ordinal) < output.IndexOf("Under way:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_ended_is_listed_since_twelve_hours_ago_or_since_when_asked()
    {
        Task("merged", 2, Merge("main"));
        Task("dropped", 3, new GivenUp { By = "Sam", Reason = "Not wanted." });
        Task("old", 40, Merge("main"));

        var (_, recent) = await Status();
        var (_, longer) = await Status("--since", "2d");
        var (refused, _) = await Status("--since", "lately");

        Assert.Contains("TST-TK-1  Do merged: Merged · into main", recent);
        Assert.Contains("TST-TK-2  Do dropped: Declined · Not wanted.", recent);
        Assert.DoesNotContain("Do old", recent);
        Assert.Contains("Do old", longer);
        Assert.Equal(Program.Invalid, refused);
    }

    [Fact]
    public async Task A_plan_not_finished_has_its_line_and_is_pointed_to_plan_show()
    {
        var plan = new Address("TST", "PL", 1);
        _repo.Write("docs/salon/plans/TST-PL-1-one.md", "# Tidy the house\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("Plan");

        var (_, overview) = await Status();
        var (exit, one) = await Status(plan.ToString());

        var line = LineOf(overview, "TST-PL-1");
        Assert.Contains("Tidy the house", line);
        Assert.Contains("to be approved", line);
        Assert.Equal(Program.Ok, exit);
        Assert.Contains("salon plan show TST-PL-1", one);
    }

    [Theory]
    [InlineData("gate shown", "Waiting on you", "Gate b waits on you")]
    [InlineData("change proposed", "Waiting on you", "Change 1 waits on you")]
    [InlineData("change overtaken", "Waiting on you", "Change 1 waits on you and can no longer be approved")]
    [InlineData("running", "Under way", "Running a")]
    [InlineData("no free place", "Under way", "Waiting: a free place")]
    [InlineData("task stalled", "Under way", "Waiting: a stalled task")]
    [InlineData("over budget, with the owner", "Under way", "Running a")]
    [InlineData("over budget, with the Desk", "Under way", "Running a")]
    [InlineData("over budget, passed to the user", "Waiting on you", "Budget used up")]
    public async Task An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them(string standing, string section, string said)
    {
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-one.md";
        // The gate is reached only where the step before it is done.
        var text = $"# Tidy the house\n\nTerritory: src/**\n\n- [{(standing == "gate shown" ? "x" : " ")}] [[a]] One.\n- [ ] [[b]] {{after a; gate}} Land.\n";
        _repo.Write(document, text);
        _repo.Commit("Plan");
        _repo.CreateBranch(plan.Branch);
        var log = new PlanLog(_repo.Root, plan);
        void Append(PlanEvent e) => log.Append(new HardeningTests.FixedTime(Now), _ => e);
        Append(new PlanApproved
        {
            Plan = plan.ToString(), Branch = plan.Branch, Document = document, Base = _repo.Head(), Into = _repo.CheckedOutBranch()!,
            Steps = [.. Plans.Read(plan, text).Steps.Select(ApprovedStep.Of)], Budget = 1000, Territory = ["src/**"],
        });

        TaskLock? driven = null;
        if (standing == "gate shown")
        {
            Append(new LandingChecked { Gate = "b", Commit = _repo.Resolve(plan.Branch) });
        }
        else if (standing == "change proposed")
        {
            Append(new ChangeProposed { Change = 1, Lines = "- [ ] [[c]] More." });
        }
        else if (standing == "change overtaken")
        {
            // It alters a step that a task has since taken up.
            Append(new ChangeProposed { Change = 1, Lines = "- [ ] [[a]] One, again." });
            Task("one", 1);
            Append(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
        }
        else if (standing == "no free place")
        {
            Task("other", 1);
            driven = TaskLock.Take(Path.Combine(_repo.TasksDirectory, "other"), "other");
        }
        else
        {
            var over = standing.StartsWith("over budget", StringComparison.Ordinal);
            Task("one", 1, over ? [new UsageReported { StepId = "implement", Attempt = 1, OutputTokens = 5000 }] : []);
            Append(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
            var passes = standing.EndsWith("the Desk", StringComparison.Ordinal) ? new[] { Escalations.Owner }
                : standing.EndsWith("the user", StringComparison.Ordinal) ? [Escalations.Owner, Escalations.Desk]
                : [];
            foreach (var from in passes)
            {
                Append(new EscalationPassed { Key = Owner.BudgetKey(1000), About = Escalations.Budget, Text = "Used up.", From = from, Line = "Not mine." });
            }

            if (standing != "task stalled")
            {
                driven = TaskLock.Take(Path.Combine(_repo.TasksDirectory, "one"), "one");
            }
        }

        using (driven)
        {
            var (_, output) = await Status();

            var lines = output.ReplaceLineEndings("\n").Split('\n');
            var at = Array.FindIndex(lines, line => line.StartsWith("  TST-PL-1  ", StringComparison.Ordinal));
            Assert.Contains(said, lines[at]);
            Assert.Equal($"{section}:", lines[..at].Last(line => !line.StartsWith(' ')));
        }
    }

    [Fact]
    public async Task A_landed_plan_lists_each_step_left_to_the_person_once_as_waiting_on_them()
    {
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-one.md";
        const string text = "# Tidy the house\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [x] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Try.\n- [ ] [[d]] {after b; human} Look.\n";
        _repo.ConfigureUserName("test");
        _repo.Write(document, text);
        _repo.Commit("Plan");
        _repo.CreateBranch(plan.Branch);
        var log = new PlanLog(_repo.Root, plan);
        log.Append(new HardeningTests.FixedTime(Now), _ => new PlanApproved
        {
            Plan = plan.ToString(), Branch = plan.Branch, Document = document, Base = _repo.Head(), Into = _repo.CheckedOutBranch()!,
            Steps = [.. Plans.Read(plan, text).Steps.Select(ApprovedStep.Of)], Budget = 1000, Territory = ["src/**"],
        });
        log.Append(new HardeningTests.FixedTime(Now), _ => new LandingMerged { Gate = "b", Commit = _repo.Head(), From = _repo.Head() });
        PlanMarksDone.Fail(PlanLandings.Open(_repo.Root, _repo.Source), _repo.Source, plan, "d", PlanMarksDone.ByCommand, "It broke.", TimeProvider.System);

        var (_, output) = await Status();

        var line = LineOf(output, "TST-PL-1  ");
        Assert.EndsWith(": Your step c is next; Your step d failed", line);
        Assert.StartsWith("Waiting on you:", output);
    }

    [Fact]
    public async Task A_task_asked_for_by_address_gives_its_line_and_last_events()
    {
        Task("gate", 4, new GateOpened { StepId = "approve" });

        var (exit, output) = await Status("TST-TK-1");
        var (unknown, said) = await Status("TST-TK-9");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("Waiting on you · gate approve", output);
        Assert.Contains("gateOpened approve", output);
        Assert.Equal(Program.SetupFailed, unknown);
        Assert.Contains("TST-TK-9", said);
    }

    [Fact]
    public async Task A_task_asked_for_from_a_linked_working_copy_gives_the_events_of_the_main_checkout()
    {
        var (_, copy) = _repo.AddCopy();
        Task("gate", 4, new GateOpened { StepId = "approve" });

        var (exit, output) = await StatusIn(copy.Folder, "TST-TK-1");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("gateOpened approve", output);
    }
}
