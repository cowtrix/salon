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
    private readonly string _home = Directory.CreateTempSubdirectory("salon-notices-").FullName;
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
        Directory.Delete(_home, recursive: true);
    }

    private DeskFeed Feed() =>
        new(_tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));

    private Reach Reach => new(_home, TimeProvider.System);

    private PhoneNotices Server(DeskFeed? feed = null) => new(
        feed ?? _feed, _tasks, new NoticeRecord(_home), new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);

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
        var server = new PhoneNotices(
            feed, tasks, new NoticeRecord(_home), new WebPush(_home, Reach, TimeProvider.System, _service), NullLogger<PhoneNotices>.Instance);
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
            ("Usage limit", Told([Work(TaskOutcome.ProviderLimit)])),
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
        var record = new NoticeRecord(_home);
        ReadSource[] read = [new(Key, [])];
        record.Take([], read);
        PlanDocument Written(string question) => Plans.Read(One,
            $"- [x] [[a]] One.\n- [ ] [[m]] {{{(atGate ? "at k" : "after a")}; choice}} {question}\n- [ ] [[k]] {{after {(atGate ? "a" : "m")}; gate}} Land.");
        var answer = new ChoiceAnswered
        {
            Seq = 2, Gate = atGate ? "k" : null, Choice = GateChoice.Of(Written("Which way?").Find("m")!), Words = "Left.", By = "you",
        };
        int Sent(string question, params PlanEvent[] then)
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
            return record.Take([.. waiting.Select(notice => new WaitingThing(notice.Id, notice.Source, notice.Of))], read).Count;
        }

        Assert.Equal(1, Sent("Which way?"));
        Assert.Equal(0, Sent("Which way?", answer));
        Assert.Equal(1, Sent("Which way now?", answer));
        Assert.Equal(0, Sent("Which way now?", answer));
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

    [Fact]
    public void A_step_is_told_again_after_its_failure_is_mended()
    {
        var failure = new StepFailure("a", "No.", "you", "", 5, default);
        string[] Ids(PlanStepView step) => [.. Told([], Running with { Steps = [step] }).Select(notice => notice.Id)];
        var step = new PlanStepView { Letter = "a", Text = "Do it.", Human = true, YourTurn = true };

        var first = Assert.Single(Ids(step));
        Assert.Empty(Ids(step with { YourTurn = false, Standing = failure }));
        var mended = step with { Standing = failure, Mend = new StepMended { Step = "a", Failure = 5, Task = "t", Commit = "abc" } };
        var second = Assert.Single(Ids(mended));

        Assert.NotEqual(first, second);
        Assert.Equal(second, Assert.Single(Ids(mended)));
        Assert.NotEqual(second, Assert.Single(Ids(mended with { Standing = failure with { Seq = 9 } })));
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
        Until.True(() => File.Exists(new NoticeRecord(_home).FilePath), "the first look");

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
