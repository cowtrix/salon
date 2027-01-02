using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The notices of what waits, over a repository of the simulation.</summary>
public sealed class PhoneNoticeTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Key = "repo";
    private const string Question = "Which database holds the zanzibar ledger?";
    private const string Description = "Repaint the quokka enclosure";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = TempFolder.Make();
    private readonly PushService _service = new();
    private readonly FolderTaskFeed _tasks;
    private readonly DeskFeed _feed;

    public PhoneNoticeTests()
    {
        _repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        _tasks = _repo.Source.FeedOf(new FixedRepositories(new ListedRepository(Key, _repo.Root)), dataFolder: _home);
        Until.True(
            () =>
            {
                _tasks.Refresh();
                return _tasks.Plans.Any(p => p.Repository == Key);
            },
            "the plan to be read");
        _feed = Feed();
    }

    public void Dispose()
    {
        _tasks.Dispose();
        _repo.Dispose();
        TempFolder.Remove(_home);
    }

    private DeskFeed Feed() =>
        new(_tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));

    private Reach Reach => new(_home, TimeProvider.System);

    private PhoneNotices Server(DeskFeed? feed = null) => new(
        feed ?? _feed, _tasks, Kept, new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);

    private NoticeRecord Kept => new(_home, TimeProvider.System);

    /// <summary>What is sent at a look over these things, with all of the source read.</summary>
    private int Sent(IEnumerable<PhoneNotices.Notice> waiting) =>
        Kept.Take([.. waiting.Select(notice => new WaitingThing(notice.Id, notice.Source, notice.On, notice.Keeps))], [new(Key, [])]).Count;

    /// <summary>What a server sends that starts while a file is held open, so that it cannot read it.</summary>
    private IReadOnlyList<string> DueWhileHeld(string file, string unread)
    {
        using var held = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using var tasks = _repo.Source.FeedOf(new FixedRepositories(new ListedRepository(Key, _repo.Root)), dataFolder: _home);
        Until.True(
            () =>
            {
                tasks.Refresh();
                return tasks.Found.ContainsKey(Key);
            },
            "the repository to be found");
        var feed = new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        Assert.Contains(feed.ReadSources(), source => source.Unread.Contains(unread));
        return new PhoneNotices(feed, tasks, Kept, new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance).Due();
    }

    [Fact]
    public void A_chat_that_cannot_be_read_ends_no_wait_and_what_began_in_it_is_sent_once_it_is_read()
    {
        Assert.Empty(Server().Due());
        Ask("TST-PR-1");
        Assert.Single(Server().Due());
        Ask("TST-PR-2");

        Assert.Empty(DueWhileHeld(
            Path.Combine(OwnerRoom.Folder(_home, Key, One), ConversationHost.LogFile), DeskFeed.TalkOf(WorldView.PlanNodeId(Key, One))));

        Assert.Single(Server().Due());
        Assert.Empty(Server().Due());
    }

    [Fact]
    public void A_plan_that_cannot_be_read_ends_no_wait()
    {
        Assert.Empty(Server().Due());
        ShowGate();
        Assert.Single(Server().Due());

        Assert.Empty(DueWhileHeld(new PlanLog(_repo.Root, One).File, WorldView.PlanNodeId(Key, One)));

        Assert.Empty(Server().Due());
    }

    [Fact]
    public void Another_plan_that_cannot_be_read_ends_no_wait_of_a_step_that_comes_after_it()
    {
        Assert.Empty(Server().Due());
        var other = new Address("TST", "PL", 2);
        var waits = new Address("TST", "PL", 3);
        _repo.Write($"docs/salon/plans/{other}-another.md", "# Another\n\n- [x] [[a]] Done.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Write($"docs/salon/plans/{waits}-waits.md", $"# Waits\n\n- [ ] [[a]] {{after {other}a; human}} Look.\n- [ ] [[b]] {{after a; gate}} Land.\n");
        _repo.Commit("Two plans");
        PlanApprovals.Approve(_repo.Root, _repo.Source, other, 100_000, ["src/**"], TimeProvider.System);
        PlanApprovals.Approve(_repo.Root, _repo.Source, waits, 100_000, ["tests/**"], TimeProvider.System);
        Until.True(
            () =>
            {
                _tasks.Refresh();
                return _tasks.Plans.Count(p => !p.Plan.Unapproved) == 3;
            },
            "the plans to be read");
        _feed.Refresh();
        Assert.Equal("Your step", Read(Assert.Single(Server().Due())).Title);

        Assert.Empty(DueWhileHeld(new PlanLog(_repo.Root, other).File, FolderTaskFeed.AfterOf(WorldView.PlanNodeId(Key, waits))));

        Assert.Empty(Server().Due());
    }

    [Fact]
    public void A_plan_to_approve_that_cannot_be_read_ends_no_wait()
    {
        Assert.Empty(Server().Due());
        const string Draft = "docs/salon/plans/TST-PL-2-a-draft.md";
        _repo.Write(Draft, "# A draft\n\n- [ ] [[a]] {after -; gate} Land.\n");
        Until.True(
            () =>
            {
                _tasks.Refresh();
                return _tasks.Plans.Any(p => p.Plan.Unapproved);
            },
            "the draft to be read");
        _feed.Refresh();
        Assert.Equal("Plan to approve", Read(Assert.Single(Server().Due())).Title);

        Assert.Empty(DueWhileHeld(Path.Combine(_repo.Root, Draft), FolderTaskFeed.UnapprovedOf(Key)));

        Assert.Empty(Server().Due());
    }

    [Fact]
    public async Task A_task_that_cannot_be_read_ends_no_wait_of_a_step_that_comes_after_it()
    {
        Assert.Empty(Server().Due());
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "awaited", Description = Description });
        _tasks.Refresh();
        _feed.Refresh();
        Assert.Equal("Gate", Read(Assert.Single(Server().Due())).Title);
        await _repo.DriverWithChecks(new FakeProvider(Script())).DecideAsync("awaited", approve: true);
        _tasks.Refresh();
        var awaited = Assert.Single(_tasks.Tasks).Reference;

        var waits = new Address("TST", "PL", 2);
        _repo.Write($"docs/salon/plans/{waits}-waits.md", $"# Waits\n\n- [ ] [[a]] {{after {awaited}; human}} Look.\n- [ ] [[b]] {{after a; gate}} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, waits, 100_000, ["tests/**"], TimeProvider.System);
        Until.True(
            () =>
            {
                _tasks.Refresh();
                return _tasks.Plans.Count(p => !p.Plan.Unapproved) == 2;
            },
            "the plan to be read");
        _feed.Refresh();
        Assert.Equal("Your step", Read(Assert.Single(Server().Due())).Title);

        // Written again, so that nothing kept from an earlier read of it stands in for the read that fails.
        var info = Path.Combine(Driver.TasksDirectory(_repo.Root), "awaited", "task.json");
        File.SetLastWriteTimeUtc(info, DateTime.UtcNow);
        Assert.Empty(DueWhileHeld(info, FolderTaskFeed.AfterOf(WorldView.PlanNodeId(Key, waits))));

        Assert.Empty(Server().Due());
    }

    private static readonly FollowUpRecord Recorded = new()
    {
        Address = new("TST", "FU", 1), Title = "Watch the import", Follows = new("TST", "TK", 1),
        Try = "Read the log.", Judge = "No row is skipped.", Days = 14,
    };

    [Fact]
    public void A_follow_up_record_is_told_once_it_comes_due_with_no_file_written()
    {
        var clock = new HandTime { From = DateTimeOffset.UtcNow };
        CommitRecord(Recorded.Write());
        using var tasks = Watching(clock);
        var feed = new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        var server = new PhoneNotices(feed, tasks, Kept, new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);
        tasks.Refresh();
        feed.Refresh();
        Assert.Empty(server.Due());

        clock.Advance(TimeSpan.FromDays(15));
        var told = 0;
        tasks.Changed += () => told++;
        tasks.Refresh();
        feed.Refresh();

        Assert.Equal("Follow-up", Read(Assert.Single(server.Due())).Title);
        Assert.Equal(1, told);
    }

    [Fact]
    public void A_due_record_that_cannot_be_read_for_a_while_is_not_told_again()
    {
        var clock = new HandTime { From = DateTimeOffset.UtcNow };
        CommitRecord(Recorded.Write());
        using var tasks = Watching(clock);
        var feed = new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        var server = new PhoneNotices(feed, tasks, Kept, new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);
        IReadOnlyList<string> Looked()
        {
            tasks.Refresh();
            feed.Refresh();
            return server.Due();
        }

        Assert.Empty(Looked());
        clock.Advance(TimeSpan.FromDays(15));
        Assert.Single(Looked());
        CommitRecord("Not a record.\n");
        Assert.Empty(Looked());
        CommitRecord(Recorded.Write());

        Assert.Empty(Looked());
    }

    private void CommitRecord(string text)
    {
        var path = FollowUpRecord.PathOf(Recorded.Address);
        _repo.Write(path, text);
        _repo.CommitPath(path, "The record");
    }

    private FolderTaskFeed Watching(TimeProvider clock) => new(
            new FixedRepositories(new ListedRepository(Key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
            TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), clock, _home,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data),
            TestEngine.Of<ReadingRepositoryFactory>(_repo.Source), TestEngine.Of<TaskRecordsFactory>(_repo.Source), _repo.Source.ArchiveAt, null, Directory.Exists);

    [Fact]
    public void A_record_of_the_earlier_form_is_begun_again_and_sends_nothing_that_waits()
    {
        Ask("TST-PR-1");
        File.WriteAllText(Kept.FilePath, $$$"""{"Read":["{{{Key}}}"],"Seen":[],"Held":{}}""");

        Assert.Empty(Server().Due());
    }

    private void Ask(string id)
    {
        var settings = new ConversationSettings(OwnerRoom.Folder(_home, Key, One), _repo.Root, "m", "s");
        new ConversationHost(provider: null, TimeProvider.System).Record(settings, new ForkPut { Id = id, Fork = Question, Options = [] });
        _feed.Refresh();
    }

    private void Record(TaskEvent happened)
    {
        var settings = new ConversationSettings(OwnerRoom.Folder(_home, Key, One), _repo.Root, "m", "s");
        new ConversationHost(provider: null, TimeProvider.System).Record(settings, happened);
        _feed.Refresh();
    }

    [Fact]
    public void A_proposal_that_is_held_after_it_was_approved_to_wait_is_told_again()
    {
        var server = Server();
        Assert.Empty(server.Due());

        Record(new TaskProposed { Id = "TST-PR-1", Name = "Waits", Description = Description, Workflow = "direct" });
        Assert.Single(server.Due());
        Record(new ProposalDecided { Id = "TST-PR-1", Approved = true, Waiting = true });
        Assert.Empty(server.Due());
        Record(new ProposalHeld { Id = "TST-PR-1", Awaited = "TST-TK-1", Why = "It ended with nothing merged." });

        Assert.Single(server.Due());
        Assert.Empty(server.Due());
    }

    [Fact]
    public void A_gate_whose_branch_moves_is_not_told_again_until_it_is_shown_again()
    {
        var server = Server();
        Assert.Empty(server.Due());

        ShowGate();
        Assert.Single(server.Due());

        _repo.MoveBranch(One.Branch, _repo.MakeCommit(One.Branch, new Dictionary<string, string?> { ["src/notes.md"] = "By hand." }, "By hand"));
        _tasks.Refresh();
        _feed.Refresh();
        Assert.Null(Assert.Single(_tasks.Plans).Plan.Landing);
        Assert.Empty(server.Due());

        ShowGate();
        Assert.Single(server.Due());
    }

    /// <summary>The plan's gate shown at its branch's tip, as checks that passed there leave it.</summary>
    private void ShowGate()
    {
        var tip = _repo.Source.Open(_repo.Root, new("test", "test@localhost")).ResolveBranch(One.Branch);
        new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        _tasks.Refresh();
        _feed.Refresh();
    }

    [Fact]
    public void What_already_waits_in_a_repository_that_is_not_yet_found_is_not_sent_once_it_is()
    {
        Ask("TST-PR-1");
        using var tasks = _repo.Source.FeedOf(new FixedRepositories(new ListedRepository(Key, _repo.Root)), dataFolder: _home);
        var feed = new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        var server = new PhoneNotices(feed, tasks, Kept, new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);
        Assert.Empty(server.Due());

        Until.True(
            () =>
            {
                tasks.Refresh();
                return tasks.Plans.Any(p => p.Repository == Key);
            },
            "the plan to be read");
        feed.Refresh();

        Assert.Empty(server.Due());
    }

    [Fact]
    public void What_waits_in_a_conversation_that_cannot_be_read_at_first_is_not_sent_once_it_is()
    {
        Ask("TST-PR-1");
        var log = Path.Combine(OwnerRoom.Folder(_home, Key, One), ConversationHost.LogFile);
        DeskFeed feed;
        PhoneNotices server;
        using (new FileStream(log, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            feed = Feed();
            feed.Refresh();
            server = Server(feed);
            Assert.Contains(feed.ReadSources(), source => source.Unread.Contains(DeskFeed.TalkOf(WorldView.PlanNodeId(Key, One))));
            Assert.Empty(server.Due());
        }

        feed.Refresh();
        Assert.Empty(server.Due());

        Ask("TST-PR-2");
        feed.Refresh();
        Assert.Single(server.Due());
    }

    private static List<PhoneNotices.Notice> Told(TaskView[] tasks, PlanView? plan = null, Func<string, Conversation?>? talk = null)
    {
        RepositoryPlan[] plans = plan is null ? [] : [new(Key, plan)];
        return PhoneNotices.Waiting(WorldView.Of([new(Key)], tasks, plans), tasks, plans, talk ?? (_ => null));
    }

    private static TaskView Work(TaskOutcome outcome) => new() { TaskId = "t", Repository = Key, Name = "Work", Outcome = outcome };

    private static PlanView Running => new() { Address = One, Title = "A plan", Runs = true };

    [Fact]
    public void Each_kind_of_thing_that_waits_is_told()
    {
        PlanStepView step = new() { Letter = "a", Text = "One." };
        var refused = new PlanLandingView("a", "Land.", "abc", false, true) { Refused = new LandingRefusal("a", "The checkout is dirty.", []) };
        (string Kind, List<PhoneNotices.Notice> Told)[] cases =
        [
            ("Gate", Told([Work(TaskOutcome.AwaitingGate)])),
            ("Merge", Told([Work(TaskOutcome.Approved) with { Merge = new MergeStanding(null, null, null) }])),
            ("Stalled task", Told([Work(TaskOutcome.Running) with { DiedSinceStep = true }])),
            ("Escalation", Told([Work(TaskOutcome.Escalated)])),
            ("Out of budget", Told([Work(TaskOutcome.BudgetExceeded)])),
            ("Usage limit", Told([Work(TaskOutcome.ProviderLimit) with { LimitRecord = 1 }])),
            ("Plan to approve", Told([], Running with { Unapproved = true })),
            ("Plan change", Told([], Running with { Change = new PlanChangeView(1, "Why.", []) })),
            ("Gate", Told([], Running with { Steps = [step with { State = PlanStepState.AtGate }], Landing = new PlanLandingView("a", "Land.", "abc", true, false) })),
            ("Landing", Told([], Running with { Steps = [step], Landing = refused })),
            ("Your step", Told([], Running with { Steps = [step with { YourTurn = true }] })),
            ("Your step", Told([], Running with { Steps = [step with { Parts = [new() { Letter = "a.1", Text = "Part.", YourTurn = true }] }] })),
        ];

        Assert.All(cases, one => Assert.Equal(one.Kind, Assert.Single(one.Told).Kind));
    }

    [Fact]
    public void A_choice_that_is_also_an_item_of_its_owners_chat_is_told_once()
    {
        var choice = new PlanChoiceView(new GateChoice("b", "Which way?", []), null, true);
        var plan = Running with { Choices = [choice] };
        var widget = QuestionWidgets.Of(choice, One);
        var owner = WorldView.PlanNodeId(Key, One);

        Assert.Single(Told([], plan));
        Assert.Single(Told([], plan, id => id == owner ? new Conversation([new ConversationItem(widget.From, Widget: widget)]) : null));
    }

    // Away from a gate the owner's chat is left unread, so that the plan's own notice is the one looked at.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_choice_changed_after_its_answer_is_told_again(bool atGate)
    {
        Sent([]);
        PlanDocument Written(string question) => Plans.Read(One,
            $"- [x] [[a]] One.\n- [ ] [[m]] {{{(atGate ? "at k" : "after a")}; choice}} {question}\n- [ ] [[k]] {{after {(atGate ? "a" : "m")}; gate}} Land.");
        var answer = new ChoiceAnswered
        {
            Seq = 2, Gate = atGate ? "k" : null, Choice = GateChoice.Of(Written("Which way?").Find("m")!), Words = "Left.", By = "you",
        };
        int Look(string question, params PlanEvent[] then)
        {
            var document = Written(question);
            var state = PlanState.Fold([new PlanApproved
            {
                Seq = 1, Plan = One.ToString(), Branch = One.Branch, Document = "docs/salon/plans/TST-PL-1-a-plan.md", Base = "c0",
                Into = "main", Steps = [.. document.Steps.Select(ApprovedStep.Of)], Budget = 1000, Territory = ["src/**"],
            }, .. then]);
            if (atGate)
            {
                var quoted = new GateQuoted { Gate = "k", Commit = "abc", Quotes = [], Choices = [GateChoice.Of(document.Find("m")!)] };
                state = state with { Landing = new PlanLanding("k", "abc"), Quoted = [quoted] };
            }

            var view = PlanView.Of(document, state, "A plan", tip: "abc");
            var chat = new Conversation([.. view.Choices.Concat(view.Landing?.Choices ?? [])
                .Select(choice => QuestionWidgets.Of(choice, One))
                .Select(widget => new ConversationItem(widget.From, Widget: widget))]);
            var owner = WorldView.PlanNodeId(Key, One);
            var waiting = Told([], view, id => atGate && id == owner ? chat : null).Where(notice => notice.Kind == "Choice");
            return Sent(waiting);
        }

        // Asked, answered, the answer taken back, answered again, then changed so that the answer no longer fits.
        int[] sent =
        [
            Look("Which way?"), Look("Which way?", answer), Look("Which way?"), Look("Which way?", answer),
            Look("Which way now?", answer), Look("Which way now?", answer),
        ];
        Assert.Equal([1, 0, 1, 0, 1, 0], sent);
    }

    [Fact]
    public void A_stopped_tasks_escalation_passed_up_to_the_person_is_not_told_twice()
    {
        var escalation = new PlanEscalationView("escalated:1", "task", "It cannot go on.", Escalations.User) { Open = true, TaskId = "t" };
        var plan = Running with { Escalations = [escalation] };
        var desk = new Conversation(EscalationWidgets.Items(Key, [new(Key, plan)], [], DateTimeOffset.UnixEpoch));

        var told = Told([Work(TaskOutcome.Escalated)], plan, id => id == WorldView.DeskNodeId(Key) ? desk : null);

        Assert.Equal(2, told.Count);
        Assert.Single(told, notice => !notice.Silent);
    }

    [Fact]
    public void A_second_gate_of_one_task_is_a_new_thing()
    {
        var first = Assert.Single(Told([Work(TaskOutcome.AwaitingGate) with { GateRecord = 1 }]));
        var second = Assert.Single(Told([Work(TaskOutcome.AwaitingGate) with { GateRecord = 2 }]));

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void A_second_budget_stop_at_the_same_bound_is_a_new_thing()
    {
        var first = Assert.Single(Told([Work(TaskOutcome.BudgetExceeded) with { Budget = 100, BudgetRecord = 1 }]));
        var second = Assert.Single(Told([Work(TaskOutcome.BudgetExceeded) with { Budget = 100, BudgetRecord = 2 }]));

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void A_merge_of_a_second_approval_is_a_new_thing()
    {
        TaskView Held(long approval) => Work(TaskOutcome.Approved) with { Merge = new MergeStanding("main", null, "Conflicts."), ApprovedRecord = approval };

        Assert.NotEqual(Assert.Single(Told([Held(1)])).Id, Assert.Single(Told([Held(2)])).Id);
    }

    private static PlanView Landed(params PlanStepView[] steps) => Running with
    {
        Runs = false,
        Landed = true,
        LeftToYou = [.. steps.SelectMany(s => s.Parts.Count > 0 ? s.Parts : [s]).Select(s => s.Letter)],
        Steps = steps,
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_step_is_told_again_after_its_failure_is_mended(bool landed)
    {
        var failure = new StepFailure("a", "No.", "you", "", 5, default);
        var turn = new PlanStepView { Letter = "a", Text = "Do it.", Human = true, YourTurn = true, MayMark = true };
        var failed = turn with { YourTurn = false, Standing = failure };
        var mended = turn with { Standing = failure, Mend = new StepMended { Step = "a", Failure = 5, Task = "t", Commit = "abc" } };
        Sent([]);

        int[] sent = [.. new[] { turn, failed, mended, mended }.Select(step => Sent(Told([], landed ? Landed(step) : Running with { Steps = [step] })))];

        Assert.Equal([1, 0, 1, 0], sent);
    }

    [Fact]
    public void A_step_or_part_told_while_its_plan_runs_is_not_told_again_when_the_plan_lands()
    {
        var turn = new PlanStepView { Letter = "a", Text = "Do it.", Human = true, YourTurn = true, MayMark = true };
        var split = new PlanStepView { Letter = "b", Text = "Both.", Parts = [turn with { Letter = "b.1" }] };
        Sent([]);

        int[] sent = [Sent(Told([], Running with { Steps = [turn, split] })), Sent(Told([], Landed(turn, split)))];

        Assert.Equal([2, 0], sent);
    }

    [Fact]
    public void A_stopped_tasks_log_that_grows_does_not_make_it_a_new_thing()
    {
        TaskView[] stopped =
        [
            Work(TaskOutcome.BudgetExceeded) with { Budget = 100, BudgetRecord = 3 },
            Work(TaskOutcome.ProviderLimit) with { LimitRecord = 3 },
            Work(TaskOutcome.Running) with { DiedSinceStep = true, DiedRecord = 3 },
        ];

        Assert.All(stopped, task => Assert.Equal(
            Assert.Single(Told([task with { EventCount = 3 }])).Id, Assert.Single(Told([task with { EventCount = 4 }])).Id));
    }

    private static (string Title, string Body, string Url) Read(string notice)
    {
        using var read = JsonDocument.Parse(notice);
        string Of(string name) => read.RootElement.GetProperty(name).GetString()!;
        return (Of("title"), Of("body"), Of("url"));
    }

    [Fact]
    public void What_waited_before_any_record_is_not_sent_and_each_thing_after_is_sent_once_over_a_restart()
    {
        Ask("TST-PR-1");
        var server = Server();
        Assert.Empty(server.Due());

        Ask("TST-PR-2");
        var notice = Assert.Single(server.Due());

        var (title, body, url) = Read(notice);
        Assert.Equal("Question", title);
        Assert.EndsWith(" · A plan", body);
        Assert.Equal($"/plane?talk={Uri.EscapeDataString(WorldView.PlanNodeId(Key, One))}", url);
        Assert.DoesNotContain("zanzibar", notice);
        Assert.Empty(server.Due());
        Assert.Empty(Server(Feed()).Due());
    }

    [Fact]
    public async Task A_task_that_meets_the_limit_again_on_the_same_attempt_is_not_told_again()
    {
        var server = Server();
        Assert.Empty(server.Due());
        Driver Limited() => _repo.Driver(new FakeProvider(Script(Passing with { Limit = new FakeLimit() })));
        IReadOnlyList<string> Look()
        {
            _tasks.Refresh();
            _feed.Refresh();
            return server.Due();
        }

        await Limited().StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "limited", Description = Description });
        Assert.Single(Look());

        // Looked at while the resumed attempt runs, when the task waits on nobody.
        new EventStore(Path.Combine(Driver.TasksDirectory(_repo.Root), "limited", "events.jsonl"))
            .Append(new ProviderLimitResumed { Seq = _repo.Events("limited")[^1].Seq + 1, At = DateTimeOffset.UtcNow });
        Assert.Empty(Look());

        await Limited().ResumeAsync("limited");
        Assert.Equal([1, 1], _repo.Events("limited").OfType<ProviderLimitReached>().Select(stop => stop.Attempt));
        Assert.Empty(Look());
    }

    [Fact]
    public async Task A_task_that_comes_to_its_gate_is_told_once_by_name_or_address_and_leads_to_its_node()
    {
        var server = Server();
        Assert.Empty(server.Due());

        await _repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "at-gate", Description = Description });
        _tasks.Refresh();
        _feed.Refresh();
        var notice = Assert.Single(server.Due());

        var (title, body, url) = Read(notice);
        Assert.Equal("Gate", title);
        Assert.EndsWith($" · {Assert.Single(_tasks.Tasks).Reference}", body);
        Assert.Equal($"/plane?at={Uri.EscapeDataString(WorldView.TaskNodeId(Key, "at-gate"))}", url);
        Assert.DoesNotContain("quokka", notice);
        Assert.Empty(server.Due());

        // Its log cannot be read at one look, and can at the next.
        var log = Path.Combine(Driver.TasksDirectory(_repo.Root), "at-gate", "events.jsonl");
        Assert.Empty(DueWhileHeld(log, WorldView.TaskNodeId(Key, "at-gate")));
        Assert.Empty(server.Due());
    }

    [Fact]
    public async Task A_send_that_fails_stops_neither_the_next_one_nor_the_server()
    {
        using var phone = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var point = phone.ExportParameters(false).Q;
        Reach.On("https://phone.example.ts.net");
        var device = Reach.Take(Reach.Pair())!.Device.Id;
        Assert.True(Reach.Subscribe(device, new PushSubscription(
            "https://push.example.net/send/abc", Base64Url.EncodeToString([4, .. point.X!, .. point.Y!]), Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16)))));
        using var server = Server();
        await server.StartAsync(CancellationToken.None);
        Until.True(() => File.Exists(Kept.FilePath), "the first look");

        Ask("TST-PR-1");
        Until.True(() => _service.Asked == 1, "the first send");
        Ask("TST-PR-2");
        Until.True(() => _service.Asked == 2, "the send after a failed one");

        await server.StopAsync(CancellationToken.None);
    }

    private sealed class PushService : HttpMessageHandler
    {
        private int _asked;

        public int Asked => Volatile.Read(ref _asked);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _asked);
            throw new HttpRequestException("The push service is away.");
        }
    }
}
