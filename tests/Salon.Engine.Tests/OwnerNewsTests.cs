using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class OwnerNewsTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One \"thing\".\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private static SimulatedTestRepo Approved(string plan = Plan)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private static FakeReply Briefs(string when, string step, string text) =>
        new() { When = when, ToolCalls = [new FakeToolCall { Tool = Owner.Brief, Select = [step, text] }] };

    private List<string> Answers => [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.StartsWith("fake: ", StringComparison.Ordinal)).Select(l => l.Text)];

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt? attempt = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt ?? Passing))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    [Fact]
    public async Task A_ready_step_is_put_to_the_owner_once_and_held_until_its_turn_has_ended()
    {
        using var repo = Approved();
        var news = News(repo);
        var step = Scheduler(repo).Next(Noon).First(s => s.Step == "TST-PL-1a");
        Assert.Equal("One \"thing\".", step.Text);

        Assert.True(news.Holds(step));
        Assert.True(news.Holds(step));

        var said = Assert.Single(SaidBySalon);
        Assert.StartsWith("Step TST-PL-1a ", said);
        Assert.Contains("\"One 'thing'.\"", said);
        Assert.Contains("`brief`", said);
        Assert.Contains("`src/**`, `tests/**`", said);
        var due = Assert.Single(news.Due());
        Assert.Equal((One, Conversation.Pending.Last().Seq, (int?)null), (due.Plan, due.UpTo, due.OpenTurn));

        var provider = Provider();
        Assert.True(await Room(repo).RunTurnAsync(TestEngine.Conversations(provider)));

        // Told as salon's, under its mark.
        Assert.Contains("[Salon]\n  Step TST-PL-1a ", provider.Turns.Single().Message);
        Assert.Contains("- `brief`", provider.Turns.Single().Message);
        Assert.False(news.Holds(step));
        Assert.Empty(news.Due());
        Assert.Single(SaidBySalon);
        Assert.Empty(Conversation.Briefs);
        Assert.Equal(step, news.Briefed(step));
    }

    [Fact]
    public async Task A_brief_is_recorded_and_the_step_is_then_to_be_started_with_the_brief_and_its_line()
    {
        using var repo = Approved();
        var news = News(repo);
        var steps = Scheduler(repo).Next(Noon);
        Assert.All(steps, step => Assert.True(news.Holds(step)));

        var provider = Provider(Briefs("TST-PL-1a is ready", "TST-PL-1a", "  Write src/ok.txt so that it says pass.  "));
        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));

        Assert.Equal("Write src/ok.txt so that it says pass.", Assert.Single(Conversation.Briefs).Value);
        Assert.Contains("brief said: Recorded. Salon starts the task of step TST-PL-1a with this brief", Assert.Single(Answers));
        Assert.Empty(new PlanLog(repo.Root, One).State().Tasks);
        var description = news.Briefed(steps[0]).Description;
        Assert.StartsWith("Write src/ok.txt so that it says pass.\n\n", description);
        Assert.Contains(": One \"thing\".\n\n", description);
        Assert.Contains("TST-PL-1a", description);
        Assert.Contains(Document, description);
        Assert.Equal(steps[1], news.Briefed(steps[1]));
    }

    [Fact]
    public async Task A_ready_step_is_told_with_the_listed_files_that_merged_work_changed()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n  - Files: `src/ok.txt`, `src/untouched.txt`\n- [ ] [[c]] {after b; gate} Land.\n");
        await Start(repo, "t", "TST-PL-1a");
        var step = Scheduler(repo).Next(Noon).First(s => s.Step == "TST-PL-1b");

        Assert.True(News(repo).Holds(step));

        var said = Assert.Single(SaidBySalon);
        Assert.Contains("`src/ok.txt`", said);
        Assert.DoesNotContain("`src/untouched.txt`", said);
    }

    [Fact]
    public void A_ready_part_is_told_with_the_territory_as_an_approved_change_left_it()
    {
        using var repo = Approved();
        var step = Scheduler(repo).Next(Noon).First(s => s.Step == "TST-PL-1a");
        var log = new PlanLog(repo.Root, One);
        var approved = log.State();
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "", Territory = ["docs/**"] });
        log.Append(TimeProvider.System, _ => new ChangeApproved { Change = 1, Steps = approved.Steps, Territory = ["docs/**"], Budget = approved.Budget, Commit = "c1" });

        Assert.True(News(repo).Holds(step with { Step = "TST-PL-1a.1", Of = step.Text }));

        var said = Assert.Single(SaidBySalon);
        Assert.StartsWith("Part TST-PL-1a.1 ", said);
        Assert.Contains("`docs/**`", said);
        Assert.DoesNotContain("`src/**`", said);
    }

    [Fact]
    public async Task A_brief_that_names_a_path_outside_the_territory_is_accepted()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.True(news.Holds(Scheduler(repo).Next(Noon).First(s => s.Step == "TST-PL-1a")));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(Briefs("is ready", "a", "Read CLAUDE.md, then change docs/other.md."))));

        Assert.Contains("Recorded.", Assert.Single(Answers));
        Assert.Equal("Read CLAUDE.md, then change docs/other.md.", Assert.Single(Conversation.Briefs).Value);
    }

    [Fact]
    public void A_step_is_held_no_longer_once_it_is_briefed_though_the_turn_has_not_ended()
    {
        using var repo = Approved();
        var news = News(repo);
        var steps = Scheduler(repo).Next(Noon);
        Assert.All(steps, step => Assert.True(news.Holds(step)));

        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerBriefed { Step = "TST-PL-1a", Text = "Do it." });

        Assert.False(news.Holds(steps[0]));
        Assert.True(news.Holds(steps[1]));
    }

    [Fact]
    public async Task A_brief_is_refused_for_a_step_not_put_to_the_owner_and_for_a_text_out_of_bounds_and_one_given_again_replaces_the_last()
    {
        using var repo = Approved();
        var news = News(repo);
        var first = Scheduler(repo).Next(Noon).First(s => s.Step == "TST-PL-1a");
        Assert.True(news.Holds(first));
        var provider = Provider(new FakeReply
        {
            When = "is ready",
            ToolCalls =
            [
                new FakeToolCall { Tool = Owner.Brief, Select = ["b", "Not yet put to me."] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["c", "A gate."] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["zz", "No such step."] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a, b", "Two steps."] },
                new FakeToolCall { Tool = Owner.Brief, Select = [" ", "No step."] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a", "  "] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a", new string('x', Owner.BriefLimit + 1)] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a"] },
                new FakeToolCall { Tool = "propose_task", Select = ["a"] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a", "Do it."] },
                new FakeToolCall { Tool = Owner.Brief, Select = ["a", "Do it this way."] },
            ],
        });

        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));

        var answers = Answers;
        Assert.Equal(11, answers.Count);
        Assert.All(answers.Take(4), a => Assert.Contains("is not a step of TST-PL-1 that salon has told you is ready", a));
        Assert.Contains("Name the step to brief", answers[4]);
        Assert.Contains("Say what the task is to be told", answers[5]);
        Assert.Contains($"is {Owner.BriefLimit + 1} characters, and may be at most {Owner.BriefLimit}", answers[6]);
        Assert.Contains("not how this tool is called", answers[7]);
        Assert.Contains("There is no tool called 'propose_task'", answers[8]);
        Assert.Contains("Recorded.", answers[9]);
        Assert.Contains("Recorded.", answers[10]);
        Assert.Equal("Do it this way.", Assert.Single(Conversation.Briefs).Value);
        Assert.Equal(11, new EventStore(Path.Combine(OwnerRoom.Folder(_data.Path, Key, One), ConversationHost.LogFile)).ReadAll().OfType<TurnToolCall>().Count());
    }

    [Fact]
    public async Task A_brief_is_refused_for_a_step_that_is_done_or_has_a_task_or_whose_task_ended_unmerged()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await Start(repo, "t", "TST-PL-1a");
        await Start(repo, "u", "TST-PL-1b", Failing);
        var provider = Provider(
            Briefs("ended and was not merged", "b", "Again."),
            new FakeReply
            {
                When = "is ready",
                ToolCalls =
                [
                    new FakeToolCall { Tool = Owner.Brief, Select = ["a", "Done already."] },
                    new FakeToolCall { Tool = Owner.Brief, Select = ["b", "Under way."] },
                ],
            });

        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).GiveUpAsync("u");
        Scheduler(repo).Next(Noon);
        Assert.Single(news.Due());
        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));

        var answers = Answers;
        Assert.Equal(3, answers.Count);
        Assert.Contains("Refused: Step TST-PL-1a is done.", answers[0]);
        Assert.Contains("Refused: A task has already begun on step TST-PL-1b.", answers[1]);
        Assert.Contains("Refused: The task of step TST-PL-1b ended and was not merged. Salon does not start a step again by itself: only the user does.", answers[2]);
        Assert.Empty(Conversation.Briefs);
    }

    [Fact]
    public void The_owner_is_told_of_an_escalation_and_a_conflict_of_the_branch_a_landing_and_a_step_never_to_be_met()
    {
        var state = PlanState.Initial with
        {
            Plan = "TST-PL-1",
            TaskEscalation = new BranchEscalation("1111111111111111", "t", "build", "no"),
            TookInEscalation = new BranchEscalation("2222", "", "test", "no"),
            LandingEscalation = new BranchEscalation("3333", "", "process", "no"),
            Conflict = new BranchConflict("4444", "5555", ["src/a.cs", "src/b.cs"]),
            Landed = [new PlanLanding("c", "6666")],
            Stranded = [new StrandedStep("d", "TST-PL-2")],
        };

        var events = Owner.Events(state, null, [], _ => []);

        Assert.Equal(
            ["branch:task:1111111111111111", "branch:took-in:2222", "branch:landing:3333", "conflict:5555", "landed:c", "stranded:d:TST-PL-2"],
            events.Select(e => e.Key));
        Assert.Contains("The check `build` failed on the plan's branch at 111111111111, after task `t` was merged", events[0].Text);
        Assert.Contains("after it took the repository's branch in", events[1].Text);
        Assert.Contains("The landing's check `process` failed", events[2].Text);
        Assert.Contains("conflicts with the plan's branch in: src/a.cs, src/b.cs", events[3].Text);
        Assert.Contains("approved the landing at gate TST-PL-1c", events[4].Text);
        Assert.Contains("Step TST-PL-1d comes after TST-PL-2", events[5].Text);
    }

    [Theory]
    [InlineData(null, "which was declined before it landed that")]
    [InlineData(StrandReason.Declined, "which was declined before it landed that")]
    [InlineData(StrandReason.LandedWithoutLetter, "whose document landed without that step")]
    [InlineData(StrandReason.DraftEnded, "whose drafting task ended without landing it")]
    public void A_stranded_step_is_told_to_the_owner_with_the_reason_recorded(StrandReason? reason, string sentence)
    {
        var stranded = new StepsStranded { Steps = ["d"], After = "TST-PL-2", Reason = reason };
        var state = (PlanState.Initial with { Plan = "TST-PL-1" }).Apply(stranded);

        var events = Owner.Events(state, null, [], _ => []);

        Assert.Contains($"Step TST-PL-1d comes after TST-PL-2, {sentence}.", Assert.Single(events).Text);
    }

    [Fact]
    public async Task A_turn_that_fails_or_cannot_be_given_holds_the_step_no_longer()
    {
        using var repo = Approved();
        var news = News(repo);
        var steps = Scheduler(repo).Next(Noon);
        Assert.True(news.Holds(steps[0]));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "is ready", Succeeded = false })));

        Assert.False(news.Holds(steps[0]));
        Assert.True(news.Holds(steps[1]));
        news.Refused(One, "The owner could not be given a turn: no salon");
        Assert.False(news.Holds(steps[1]));
        Assert.Equal("The owner could not be given a turn: no salon", Conversation.LastProblem);
    }

    [Fact]
    public async Task The_owner_is_told_once_of_a_task_merged_a_task_ended_an_escalation_and_a_landing()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        Assert.Equal(2, SaidBySalon.Length);

        await Start(repo, "t", "TST-PL-1a");
        await Start(repo, "u", "TST-PL-1b", Failing);
        Assert.Single(news.Due());

        var said = SaidBySalon.Skip(2).ToArray();
        Assert.Equal(2, said.Length);
        Assert.Contains(said, s => s.Contains("for step TST-PL-1a, passed its review and was merged into the plan's branch.", StringComparison.Ordinal));
        Assert.Contains(said, s => s.Contains("escalated", StringComparison.Ordinal) && s.Contains("TST-TK-2", StringComparison.Ordinal));
        Assert.Single(news.Due());
        Assert.Equal(4, SaidBySalon.Length);

        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).GiveUpAsync("u");
        var scheduler = Scheduler(repo);
        scheduler.Next(Noon);
        news.Due();
        Assert.Contains("for step TST-PL-1b, ended and was not merged.", SaidBySalon[4]);
        Assert.Equal(5, SaidBySalon.Length);
    }

    [Fact]
    public async Task What_had_happened_before_the_owner_was_first_told_anything_is_not_said_to_it()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var news = News(repo);

        Assert.Empty(news.Due());

        Assert.Empty(SaidBySalon);
        Assert.Equal(["begun", "merged:t"], Conversation.Told.Keys.Order());
        Assert.True(news.Holds(Scheduler(repo).Next(Noon).Single()));
        Assert.Contains("TST-PL-1b is ready", Assert.Single(SaidBySalon));
    }

    [Fact]
    public void A_declined_plans_owner_is_told_nothing_and_holds_no_step()
    {
        using var repo = Approved();
        var news = News(repo);
        var step = Scheduler(repo).Next(Noon)[0];
        PlanDeclines.Decline(repo.Source.Open(repo.Root, new("test", "test@localhost")), One, null, TimeProvider.System);

        Assert.False(news.Holds(step));
        Assert.Empty(news.Due());
        Assert.False(Directory.Exists(OwnerRoom.Folder(_data.Path, Key, One)));
    }

    /// <summary>Starts each step's task to its end, and gives an owner its turn or refuses to.</summary>
    private sealed class Commands(SimulatedTestRepo repo, Func<Task<bool>>? turn) : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public int Turns { get; private set; }

        public List<string> Did { get; } = [];

        public CommandOutcome Update { get; set; } = new(true, "");

        public CommandOutcome Retry { get; set; } = new(true, "Task u is being driven.");

        public Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note)
        {
            Did.Add($"retry {taskId} {note}".TrimEnd());
            return Task.FromResult(Retry);
        }

        public Task<CommandOutcome> UpdateTaskAsync(string repository, string taskId)
        {
            Did.Add($"update {taskId}");
            return Task.FromResult(Update);
        }

        public async Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = $"s{Started.Count}", Steps = [step.Step], Description = step.Description });
            return new CommandOutcome(true, "");
        }

        public async Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan)
        {
            Turns++;
            return turn is null ? new CommandOutcome(false, "no salon") : new CommandOutcome(await turn(), "");
        }
    }

    private PlanRunner Runner(SimulatedTestRepo repo, IPlanCommands commands) =>
        TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => News(repo));

    [Fact]
    public async Task The_server_gives_the_owner_one_turn_for_ready_steps_and_starts_what_it_did_not_brief()
    {
        using var repo = Approved();
        var room = Room(repo);
        var provider = Provider(Briefs("TST-PL-1a is ready", "a", "The owner's brief."));
        var commands = new Commands(repo, () => room.RunTurnAsync(TestEngine.Conversations(provider)));
        var runner = Runner(repo, commands);

        Assert.Equal(0, await runner.RunOnceAsync());

        Assert.Empty(commands.Started);
        Assert.Equal(1, commands.Turns);
        Assert.Equal(["TST-PL-1a"], Conversation.Briefs.Keys);

        Assert.Equal(2, await runner.RunOnceAsync());

        Assert.Equal(["TST-PL-1a", "TST-PL-1b"], commands.Started);
        Assert.Equal(
            $"The owner's brief.\n\nThe step's line, as the user approved it: One \"thing\".\n\nThis is step TST-PL-1a of the plan in {Document}.",
            repo.Events("s1").OfType<TaskStarted>().Single().Description);
        Assert.StartsWith("Two.\n\nThis is step TST-PL-1b", repo.Events("s2").OfType<TaskStarted>().Single().Description);
        Assert.Equal(2, commands.Turns);
        Assert.Contains(SaidBySalon, s => s.Contains("for step TST-PL-1a, passed its review and was merged", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_owner_that_cannot_be_given_a_turn_is_asked_once_and_its_steps_start_with_their_lines()
    {
        using var repo = Approved();
        var commands = new Commands(repo, null);
        var runner = Runner(repo, commands);

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(1, commands.Turns);
        Assert.Equal("The owner could not be given a turn: no salon", Conversation.LastProblem);

        Assert.Equal(2, await runner.RunOnceAsync());
        Assert.Equal(["TST-PL-1a", "TST-PL-1b"], commands.Started);
        var asked = commands.Turns;

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(asked, commands.Turns);
    }

    private static FakeReply Asks(string when, params FakeToolCall[] calls) => new() { When = when, ToolCalls = [.. calls] };

    private static FakeToolCall Retry(string task, string note = "", string after = "") => new() { Tool = Owner.RetryTask, Select = [task, note, after] };

    private static FakeScript PassesWhenRetried => Script(Failing, Failing, Failing, Passing);

    /// <summary>A plan whose step a is merged by task t, or with <paramref name="both"/> has task t waiting escalated too, and whose step b has task u, which waits escalated, both told to the owner.</summary>
    private async Task<(SimulatedTestRepo Repo, OwnerNews News)> OneEscalated(bool both = false)
    {
        var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        if (both)
        {
            await repo.DriverWithChecks(new FakeProvider(PassesWhenRetried)).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        }
        else
        {
            await Start(repo, "t", "TST-PL-1a");
        }

        await Start(repo, "u", "TST-PL-1b", Failing);
        Assert.Single(news.Due());
        return (repo, news);
    }

    [Fact]
    public async Task The_owner_asks_for_an_escalated_task_to_be_retried_and_the_server_does_it_once()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(Asks("escalated", Retry("TST-TK-2", "  Use the other way.  ")))));

        Assert.Contains("retry_task said: Recorded. Salon retries task `TST-TK-2`, and tells you only if it could not.", Assert.Single(Answers));
        var ask = Assert.Single(Conversation.Asks);
        Assert.Equal((Owner.RetryTask, "u", "Use the other way.", ""), (ask.Kind, ask.Task, ask.Note, ask.After));
        var said = SaidBySalon.Length;
        var commands = new Commands(repo, null);
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Equal(["retry u Use the other way."], commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Equal(said, SaidBySalon.Length);
        Assert.Equal(0, commands.Turns);
    }

    [Fact]
    public async Task A_retry_that_cannot_be_made_is_told_to_the_owner()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(Asks("escalated", Retry("u")))));
        var commands = new Commands(repo, null) { Retry = new CommandOutcome(false, "salon could\n   not be started.") };

        await Runner(repo, commands).RunOnceAsync();

        Assert.Equal(["retry u"], commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Equal("Task `TST-TK-2` was not retried, as you asked: salon could not be started.", SaidBySalon[^1]);
        Assert.Equal(1, commands.Turns);

        // Only the beginning of a long reason is told.
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAsked { Kind = Owner.RetryTask, Task = "u", Note = "" });
        commands.Retry = new CommandOutcome(false, new string('x', Owner.SettledLimit + 50));
        await Runner(repo, commands).RunOnceAsync();

        Assert.EndsWith($": {new string('x', Owner.SettledLimit)}…", SaidBySalon[^1]);
    }

    [Fact]
    public async Task A_retry_after_another_task_waits_for_its_merge_and_is_brought_up_to_date_first()
    {
        var (repo, news) = await OneEscalated(both: true);
        using var _ = repo;
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(Asks("escalated", Retry("u", "Now with a.", "TST-TK-1")))));
        Assert.Contains("Recorded. Salon retries task `TST-TK-2` once the other is merged into the plan's branch", Assert.Single(Answers));
        var commands = new Commands(repo, null);
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();

        Assert.Empty(commands.Did);
        Assert.Single(Conversation.Asks);

        Assert.Equal(TaskOutcome.Approved, (await repo.DriverWithChecks(new FakeProvider(PassesWhenRetried)).RetryAsync("t")).Outcome);
        await runner.RunOnceAsync();

        Assert.Equal(["update u", "retry u Now with a."], commands.Did);
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task A_retry_after_a_task_that_cannot_be_brought_up_to_date_or_that_ended_is_not_made_and_the_owner_is_told()
    {
        var (repo, news) = await OneEscalated(both: true);
        using var _ = repo;
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(Asks("escalated", Retry("u", "", "t")))));
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).GiveUpAsync("t");
        Scheduler(repo).Next(Noon);
        var commands = new Commands(repo, null);

        await Runner(repo, commands).RunOnceAsync();

        Assert.Empty(commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Contains("Task `TST-TK-2` was not retried, as you asked: the task it was to come after ended and was not merged.", SaidBySalon);
    }

    [Fact]
    public async Task The_owner_asks_for_a_task_to_be_brought_up_to_date_and_is_told_how_it_went()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        var update = new FakeToolCall { Tool = Owner.UpdateTask, Select = ["u"] };
        var provider = Provider(Asks("could not be brought", update), Asks("escalated", update, update));
        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));
        Assert.Contains("Recorded. Salon brings task `TST-TK-2` up to date and tells you how it went.", Answers[0]);
        Assert.Contains("Refused: Salon has still to do what you last asked for task `TST-TK-2`.", Answers[1]);
        var commands = new Commands(repo, () => Room(repo).RunTurnAsync(TestEngine.Conversations(provider))) { Update = new CommandOutcome(false, "Conflicts with tst/pl-1 in src/a.txt.") };
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();

        // The owner's turn on that, given within the server's look, asked for it again.
        Assert.Equal("Task `TST-TK-2` could not be brought up to date with the plan's branch, as you asked: Conflicts with tst/pl-1 in src/a.txt.", SaidBySalon[^1]);
        Assert.Single(Conversation.Asks);
        commands.Update = new CommandOutcome(true, "");
        await runner.RunOnceAsync();

        Assert.Equal(["update u", "update u"], commands.Did);
        Assert.Equal("Task `TST-TK-2` was brought up to date with the plan's branch, as you asked. It still waits.", SaidBySalon[^1]);
    }

    [Fact]
    public async Task What_the_owner_asks_of_a_task_is_refused_unless_the_task_is_its_plans_and_waits_escalated()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        var provider = Provider(Asks(
            "escalated",
            Retry("TST-TK-9"),
            Retry("t"),
            new FakeToolCall { Tool = Owner.UpdateTask, Select = ["TST-TK-1"] },
            Retry("u", new string('x', Owner.NoteLimit + 1)),
            Retry("u", "", "u"),
            Retry("u", "", "nothing"),
            new FakeToolCall { Tool = Owner.RetryTask, Select = ["u"] },
            new FakeToolCall { Tool = Owner.UpdateTask, Select = ["u", "more"] }));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));

        var answers = Answers;
        Assert.Equal(8, answers.Count);
        Assert.Contains("'TST-TK-9' is not a task of TST-PL-1", answers[0]);
        Assert.Contains("Task `TST-TK-1` does not wait after escalating.", answers[1]);
        Assert.Contains("Task `TST-TK-1` does not wait after escalating.", answers[2]);
        Assert.Contains($"The note is {Owner.NoteLimit + 1} characters, and may be at most {Owner.NoteLimit}.", answers[3]);
        Assert.Contains("'u' is not another task of TST-PL-1.", answers[4]);
        Assert.Contains("'nothing' is not another task of TST-PL-1.", answers[5]);
        Assert.All(answers.Skip(6), a => Assert.Contains("not how this tool is called", a));
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task The_owner_has_no_tool_that_decides_a_review_or_a_gate()
    {
        Assert.Equal([Owner.Brief, Owner.RetryTask, Owner.UpdateTask, Owner.AddBudget, Owner.Mend, Owner.ProposeChange, Owner.WithdrawChange, Core.PlanRequests.Decline, Owner.ShowAtGate, Escalations.Tool, AgentReports.Tool, Desk.HandOver, BoardTools.Post, BoardTools.Read, BoardTools.Withdraw, BranchTools.Files, BranchTools.Read, BranchTools.Search], Owner.Tools);
        Assert.Equal(
            ["AddBudgetAsync", "DeskTurnAsync", "FollowWaitAsync", "HoldWaitingProposalAsync", "MergeTaskAsync", "OwnerTurnAsync", "ResumeTaskAsync", "RetryTaskAsync", "SpecialistRetryAsync", "SpecialistTurnAsync", "StartStepAsync", "StartWaitingProposalAsync", "UpdateTaskAsync"],
            typeof(IPlanCommands).GetMethods().Select(m => m.Name).Order(StringComparer.Ordinal));

        var (repo, news) = await OneEscalated();
        using var _ = repo;
        var plan = new PlanLog(repo.Root, One).Read().Count;
        var task = repo.Events("u").Count;
        var served = typeof(Salon.Tools.Mcp.McpToolServer).Assembly.GetTypes().SelectMany(t => t.GetMethods())
            .SelectMany(m => m.GetCustomAttributesData())
            .Where(a => a.AttributeType.Name == "McpServerToolAttribute")
            .Select(a => (string)a.NamedArguments.Single(n => n.MemberName == "Name").TypedValue.Value!)
            .ToList();
        Assert.Subset(served.ToHashSet(), Owner.Tools.ToHashSet());
        Assert.Contains(ToolCommands.Report, served);
        string[] deciding = [.. served.Except(Owner.Tools), "decide", "approve", "reject", "revise", "review", "verdict", "merge", "land", "plan_decide", "approve_landing", "approve_gate"];
        var provider = Provider(Asks("escalated", [.. deciding.SelectMany(tool => new[]
        {
            new FakeToolCall { Tool = tool, Select = ["u", "approve"] },
            new FakeToolCall { Tool = tool, Select = ["TST-PL-1", "approve"] },
            new FakeToolCall { Tool = tool, Select = ["TST-PL-1c", "approve"] },
        })]));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(provider));

        var answers = Answers;
        Assert.Equal(deciding.Length * 3, answers.Count);
        Assert.All(answers, a => Assert.Contains("There is no tool called", a));
        Assert.Equal(plan, new PlanLog(repo.Root, One).Read().Count);
        Assert.Equal(task, repo.Events("u").Count);
        Assert.DoesNotContain(repo.Events("u"), e => e is GateDecided);
        Assert.DoesNotContain(new PlanLog(repo.Root, One).Read(), e => e is LandingApproved or LandingMerged);
        Assert.Empty(Conversation.Asks);
        Assert.Empty(Conversation.Briefs);
        var commands = new Commands(repo, null);
        await Runner(repo, commands).RunOnceAsync();
        Assert.DoesNotContain(commands.Did, did => did.StartsWith("retry", StringComparison.Ordinal) || did.StartsWith("update", StringComparison.Ordinal));
    }

    [Fact]
    public async Task With_no_owners_the_server_starts_each_ready_step_at_once_as_before()
    {
        using var repo = Approved();
        var commands = new Commands(repo, null);
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source);

        Assert.Equal(2, await runner.RunOnceAsync());
        Assert.Equal(0, commands.Turns);
        Assert.False(Directory.Exists(Path.Combine(_data.Path, "plans")));
    }

    [Fact]
    public void A_step_waits_on_the_owner_only_while_its_telling_is_unanswered_and_no_turn_has_failed_since()
    {
        static TaskEvent At(long seq, TaskEvent e) => e with { Seq = seq };
        TaskEvent[] told = [At(1, new Said { From = ConversationState.Salon, Text = "ready" }), At(2, new OwnerTold { Key = "ready:x", Line = 1 })];
        TaskEvent[] turn = [At(3, new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1 })];

        Assert.False(Owner.Waits(ConversationState.Initial, "ready:x"));
        Assert.True(Owner.Waits(ConversationState.Fold(told), "ready:x"));
        Assert.True(Owner.Waits(ConversationState.Fold([.. told, .. turn]), "ready:x"));
        Assert.False(Owner.Waits(ConversationState.Fold([.. told, .. turn, At(4, new TurnFinished { Turn = 1, Succeeded = true })]), "ready:x"));
        Assert.False(Owner.Waits(ConversationState.Fold([.. told, .. turn, At(4, new TurnFinished { Turn = 1, Succeeded = false })]), "ready:x"));
        Assert.False(Owner.Waits(ConversationState.Fold([.. told, At(3, new TurnRefused { Problem = "at the limit" })]), "ready:x"));
        Assert.True(Owner.Waits(ConversationState.Fold([At(1, new TurnRefused { Problem = "earlier" }), At(2, new Said { From = ConversationState.Salon, Text = "ready" }), At(3, new OwnerTold { Key = "ready:x", Line = 2 })]), "ready:x"));
    }
}
