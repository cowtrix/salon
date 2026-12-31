using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class OwnerMendTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[d]] Three.\n- [ ] [[c]] {after a, b, d; gate} Land.\n";
    private const string Failed = "1111111111111111";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly FakeAttempt Mending = Passing with { Files = new() { ["src/ok.txt"] = "pass", ["src/mend.txt"] = "mended" } };

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private string[] Said(string tool) =>
        [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains($"{tool} said", StringComparison.Ordinal)).Select(l => l.Text)];

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static FakeToolCall Mend(string text) => new() { Tool = Owner.Mend, Select = [text] };

    private Task<bool> OwnerTurn(SimulatedTestRepo repo, string when = "", params FakeToolCall[] calls) =>
        Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = when, ToolCalls = [.. calls] })));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt attempt) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    /// <summary>A plan whose step a is merged by task t, with its owner told and answered, and then a check failed on its branch after that merge.</summary>
    private async Task<(SimulatedTestRepo Repo, OwnerNews News)> CheckFailed()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a", Passing)).Outcome);
        Assert.Single(news.Due());
        await OwnerTurn(repo);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = Failed, TaskId = "t", Failed = "build", Output = "error CS1002: ; expected" });
        Assert.Single(news.Due());
        return (repo, news);
    }

    [Fact]
    public async Task The_owner_is_told_the_first_errors_and_then_the_end()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = "0123456789ab", TaskId = "u", Failed = "build", Output = "the end", Errors = "the first error" });
        Assert.Single(news.Due());

        await OwnerTurn(repo);

        Assert.EndsWith("\n\nThe first errors it found:\n\n~~~\nthe first error\n~~~\n\nWhat it printed:\n\n~~~\nthe end\n~~~", SaidBySalon[^1]);
    }

    [Fact]
    public async Task The_owner_and_the_mend_are_told_a_failed_test_and_the_start_of_a_long_output()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        var output = $"The first line of the run\n{new string('\n', 20_000)}  Failed T.Broken [1 ms]\n  Error Message:\n   bad\n{new string('\n', 20_000)}Failed!  - Failed:     1, Passed:    1, Skipped:     0, Total:     2, Duration: 1 s - T.dll (net10.0)";
        var config = new SalonConfig { CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName } };
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = "0123456789ab", TaskId = "u", Failed = "test", Output = CheckOutput.Kept(output), Report = FailureReport.Of(config, "test", output) });
        Assert.Single(news.Due());

        await OwnerTurn(repo, "failed on the plan's branch", Mend("Mend the test."));
        var (plan, ask) = Assert.Single(news.Asks());

        Assert.All([SaidBySalon[^1], news.MendStep(plan, ask)!.Description], told =>
        {
            Assert.Contains("T.Broken", told);
            Assert.Contains("The first line of the run", told);
        });
    }

    [Fact]
    public async Task The_owner_dispatches_a_mend_for_a_check_that_fails_on_the_plans_branch_and_its_merge_ends_the_escalation()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        Assert.EndsWith(Owner.MayMend + Escalations.OwnerEnding("branch") + "\n\nWhat it printed:\n\n~~~\nerror CS1002: ; expected\n~~~", SaidBySalon[^1]);

        await OwnerTurn(repo, "failed on the plan's branch",
            Mend("  "),
            Mend(new string('x', Owner.BriefLimit + 1)),
            new FakeToolCall { Tool = Owner.Mend, Select = [] },
            Mend("The semicolon is missing in src/a.cs."),
            Mend("Again."),
            new FakeToolCall { Tool = Escalations.Tool, Select = ["branch", "No."] });

        var answers = Said(Owner.Mend);
        Assert.Equal(5, answers.Length);
        Assert.Contains("Say what the mend's task is to be told.", answers[0]);
        Assert.Contains($"The text is {Owner.BriefLimit + 1} characters", answers[1]);
        Assert.Contains("not how this tool is called", answers[2]);
        Assert.Contains("Recorded.", answers[3]);
        Assert.Contains("still to start the mend", answers[4]);
        Assert.Contains("You have asked salon to do something about that", Assert.Single(Said(Escalations.Tool)));
        Assert.Equal(1, Conversation.Acts[Owner.MendSubject]);
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);

        var (plan, ask) = Assert.Single(news.Asks());
        var step = news.MendStep(plan, ask)!;
        Assert.True(step.Mend);
        Assert.Equal((One, "TST-PL-1", "reviewed"), (step.Plan, step.Step, step.Workflow));
        Assert.Contains("`build`", step.Description);
        Assert.Contains("111111111111", step.Description);
        Assert.Contains("error CS1002: ; expected", step.Description);
        Assert.EndsWith("From the plan's owner:\n\nThe semicolon is missing in src/a.cs.", step.Description);

        var mended = await repo.DriverWithChecks(new FakeProvider(Script(Mending))).StartAsync(Direct, new TaskOptions { TaskId = "m", Mend = "TST-PL-1", Description = step.Description });
        news.Settled(plan, ask, true, "");

        Assert.Equal(TaskOutcome.Approved, mended.Outcome);
        var state = State(repo);
        var task = state.Tasks.Single(t => t.TaskId == "m");
        Assert.True(task is { Merged: not null, Steps.Count: 0, Mend: null });
        Assert.Null(state.TaskEscalation);
        Assert.Null(state.Fixing);
        Assert.Single(news.Due());
        Assert.Contains("for no step, passed its review and was merged into the plan's branch.", SaidBySalon[^1]);
        Assert.False(Conversation.Acts.ContainsKey(Owner.MendSubject));
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);
    }

    [Fact]
    public async Task A_failing_check_does_not_go_up_for_an_hour_after_a_mend_is_merged_and_then_does()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        await OwnerTurn(repo, "failed on the plan's branch", Mend("Fix the build."));
        var (plan, ask) = Assert.Single(news.Asks());
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-9", Steps = [] });
        news.Settled(plan, ask, true, "");
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("Under way: TST-TK-9, for a mend of the branch.", shown.ToString());

        log.Append(TimeProvider.System, _ => new TaskMerged { TaskId = "m", Commit = "3333" });
        var state = State(repo);
        Assert.Equal(("m", Failed), (state.Mended?.TaskId, state.Mended?.Task));
        Assert.NotNull(state.TaskEscalation);
        Assert.Null(state.Fixing);
        shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.DoesNotContain("Under way", shown.ToString());
        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "How is it going?");
        await OwnerTurn(repo, "How is it going");

        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);

        var later = TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source, new HardeningTests.FixedTime(DateTimeOffset.UtcNow + Escalations.Rechecked + TimeSpan.FromMinutes(1)));
        Assert.NotNull(later.Pass());
        Assert.Equal(Escalations.Unanswered, Assert.Single(State(repo).Passes).How);
    }

    [Fact]
    public void A_failing_check_is_being_rechecked_only_where_it_stood_when_the_last_mend_was_merged()
    {
        var at = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var failing = PlanState.Initial
            .Apply(new TaskDispatched { Seq = 1, TaskId = "s", Address = "TST-TK-1", Steps = ["a"] })
            .Apply(new TaskMerged { Seq = 2, TaskId = "s", Commit = "1111", At = at })
            .Apply(new BranchChecked { Seq = 3, Commit = "1111", TaskId = "s", Failed = "build", Output = "no" })
            .Apply(new LandingChecked { Seq = 4, Gate = "b", Commit = "1111", Failed = "process", Output = "no" });
        Assert.Null(failing.Mended);
        var ofTask = new PlanEscalation("branch:task:1111", Escalations.Branch, "");
        var ofLanding = new PlanEscalation("branch:landing:1111", Escalations.Branch, "");
        Assert.False(Escalations.Rechecking(failing, ofTask, at));

        var merged = failing
            .Apply(new TaskDispatched { Seq = 5, TaskId = "m", Address = "TST-TK-2", Steps = [] })
            .Apply(new TaskMerged { Seq = 6, TaskId = "m", Commit = "2222", At = at });
        Assert.Equal(new MendMerged("m", at, "1111", null, "1111"), merged.Mended);
        Assert.True(Escalations.Rechecking(merged, ofTask, at));
        Assert.True(Escalations.Rechecking(merged, ofLanding, at + Escalations.Rechecked - TimeSpan.FromSeconds(1)));
        Assert.False(Escalations.Rechecking(merged, ofLanding, at + Escalations.Rechecked));
        Assert.False(Escalations.Rechecking(merged, new PlanEscalation("branch:took-in:1111", Escalations.Branch, ""), at));
        Assert.False(Escalations.Rechecking(merged, new PlanEscalation("branch:task:2222", Escalations.Branch, ""), at));
        Assert.False(Escalations.Rechecking(merged, new PlanEscalation("conflict:1111", Escalations.Conflict, ""), at));

        var again = merged.Apply(new BranchChecked { Seq = 7, Commit = "2222", TaskId = "m", Failed = "build", Output = "no" });
        Assert.Equal("2222", again.TaskEscalation?.Commit);
        Assert.False(Escalations.Rechecking(again, new PlanEscalation("branch:task:2222", Escalations.Branch, ""), at));

        var step = merged.Apply(new TaskDispatched { Seq = 7, TaskId = "u", Address = "TST-TK-3", Steps = ["c"] }).Apply(new TaskMerged { Seq = 8, TaskId = "u", Commit = "3333", At = at.AddHours(5) });
        Assert.Equal(merged.Mended, step.Mended);
    }

    [Fact]
    public async Task A_mend_that_ends_unmerged_leaves_the_escalation_to_go_up_and_the_owner_may_dispatch_no_other()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        await OwnerTurn(repo, "failed on the plan's branch", Mend("Fix the build."));
        var (plan, ask) = Assert.Single(news.Asks());
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-9", Steps = [] });
        news.Settled(plan, ask, true, "");

        Assert.NotNull(State(repo).Fixing);
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);

        log.Append(TimeProvider.System, _ => new TaskDropped { TaskId = "m" });
        Assert.Single(news.Due());
        Assert.Equal(1, Conversation.Acts[Owner.MendSubject]);

        await OwnerTurn(repo, "ended and was not merged", Mend("Try another way."));

        // The refusal at the limit, as against the other refusals of a mend.
        Assert.Contains("as many mends", Said(Owner.Mend)[^1]);
        Assert.Empty(Conversation.Asks);
        Assert.NotNull(news.Pass());
        Assert.Equal((Escalations.Branch, Escalations.Owner, Escalations.Unanswered), (State(repo).Passes[0].About, State(repo).Passes[0].From, State(repo).Passes[0].How));

        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Mend it.");
        await OwnerTurn(repo, "Mend it", Mend("Once more."));
        Assert.Contains("It is no longer yours to act on.", Said(Owner.Mend)[^1]);
    }

    [Fact]
    public async Task A_mend_is_refused_where_nothing_of_the_branch_waits_or_a_conflict_is_the_users_to_merge()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new BranchChecked { Commit = "2222", TaskId = "t" });
        Assert.Null(State(repo).Failing);

        await OwnerTurn(repo, "failed on the plan's branch", Mend("Fix it."));

        Assert.Contains("Nothing of the plan's branch waits to be mended", Said(Owner.Mend)[^1]);

        log.Append(TimeProvider.System, _ => new BranchConflicted { Tip = "3333", From = "4444", Paths = ["README.md"] });
        Assert.Single(news.Due());
        await OwnerTurn(repo, "conflicts with the plan's branch", Mend("Keep both."));

        Assert.Contains("That merge is the user's to make by hand: pass it up.", Said(Owner.Mend)[^1]);
        Assert.Empty(Conversation.Asks);
        Assert.Null(news.MendStep(One, new OwnerAsk(1, Owner.Mend, Owner.MendSubject, "x", "")));
    }

    [Fact]
    public async Task The_server_starts_the_mend_an_owner_asked_for_once()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        await OwnerTurn(repo, "failed on the plan's branch", Mend("Fix the build."));
        var commands = new Starting();
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news);

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        var started = Assert.Single(commands.Started, step => step.Mend);
        Assert.EndsWith("From the plan's owner:\n\nFix the build.", started.Description);
        Assert.Empty(Conversation.Asks);
        Assert.DoesNotContain(SaidBySalon, line => line.StartsWith("No mend was started", StringComparison.Ordinal));

        commands.Outcome = new Salon.UI.CommandOutcome(false, "the plan's branch is gone.");
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAsked { Kind = Owner.Mend, Task = Owner.MendSubject, Note = "Again." });
        await runner.RunOnceAsync();

        Assert.Equal("No mend was started, as you asked: the plan's branch is gone.", SaidBySalon[^1]);
        Assert.Equal(1, Conversation.Acts[Owner.MendSubject]);
    }

    [Fact]
    public async Task An_owners_mend_of_a_held_plan_stays_asked_and_starts_once_no_fork_holds_the_plan()
    {
        var (repo, news) = await CheckFailed();
        using var _ = repo;
        await OwnerTurn(repo, "failed on the plan's branch", Mend("Fix the build."));
        var desk = new ConversationSettings(DeskRoom.Folder(_data.Path, Key), repo.Root, "model-a", "");
        Directory.CreateDirectory(desk.Directory);
        TestEngine.Conversations().Record(desk, new ForkPut
        {
            Id = "TST-PR-1",
            Fork = "Which way?",
            Options = [new ForkOption("a", "one", "x", "none"), new ForkOption("b", "two", "y", "none")],
            Holds = ["TST-PL-1"],
        });
        var commands = new Starting();
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news, dataFolder: _data.Path);

        await runner.RunOnceAsync();
        Assert.Empty(commands.Started);
        Assert.Single(Conversation.Asks);

        Assert.True(ForkAnswers.Record(
            new ConversationHost(provider: null, TimeProvider.System), desk, "TST-PR-1", "a", null, ConversationState.Human, desk: true).Done);
        await runner.RunOnceAsync();
        Assert.Empty(commands.Started);

        var log = new EventStore(Path.Combine(desk.Directory, ConversationHost.LogFile));
        var last = ConversationHost.Read(desk.Directory).LastSeq;
        log.Append(new TurnStarted { Turn = 1, SessionId = "s", UpTo = last, Seq = last + 1 });
        log.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = last + 2 });
        await runner.RunOnceAsync();
        Assert.Single(commands.Started, step => step.Mend);
    }

    [Fact]
    public async Task A_pointer_conflict_in_the_plans_territory_is_told_with_its_commits_and_no_mend_of_it_starts()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        var news = News(repo);
        news.Due();
        var log = new PlanLog(repo.Root, One);
        var (branch, into) = (log.State().Branch!, log.State().Into!);
        repo.MoveBranch(branch, repo.MakeCommit(repo.Rev(branch), new Dictionary<string, string?> { ["src/lib"] = "ours" }, "Ours"));
        repo.Write("src/lib", "theirs");
        repo.CommitPath("src/lib", "Theirs");
        var conflicted = new BranchConflicted { Tip = repo.Rev(branch), From = repo.Rev(into), Paths = ["src/lib"], Pointers = [new("src/lib", "aaaa", "bbbb")] };
        log.Append(TimeProvider.System, _ => conflicted);
        var commands = new Starting();
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news);

        await runner.RunOnceAsync();
        news.Due();
        await OwnerTurn(repo, "conflicts with the plan's branch", Mend("Keep both."));

        Assert.DoesNotContain(commands.Started, step => step.Mend);
        Assert.Contains("That merge is the user's to make by hand: pass it up.", Said(Owner.Mend)[^1]);
        Assert.Empty(Conversation.Asks);
        var told = PointerConflict.ToldOfPlan(conflicted.Pointers, branch, into);
        Assert.All(["`src/lib`", "aaaa", "bbbb", $"of {into} into {branch}, in one merge commit, and not of {branch} into {into}"], part => Assert.Contains(part, told));
        Assert.Contains(SaidBySalon, line => line.Contains(told, StringComparison.Ordinal));
        // The branches here no longer show the pointer, and the record still does.
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        Assert.Equal(told, Assert.Throws<SalonSetupException>(() => PlanTasks.ForMend(repository, "TST-PL-1")).Message);

        // The same conflict with no pointer in it is mended, so what held the mend back above was the pointer.
        log.Append(TimeProvider.System, _ => conflicted with { Pointers = [] });
        await runner.RunOnceAsync();

        Assert.Single(commands.Started, step => step.Mend);
    }

    /// <summary>An approved plan whose owner has been told nothing.</summary>
    private (SimulatedTestRepo Repo, OwnerNews News, PlanLog Log) Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        return (repo, news, new PlanLog(repo.Root, One));
    }

    private static BranchConflicted Conflicted(string from, string path = "src/a.cs") => new() { Tip = "3333", From = from, Paths = [path] };

    [Fact]
    public async Task A_conflict_whose_mend_waits_to_start_gives_no_one_anything_to_do_however_the_repositorys_branch_moves()
    {
        var (repo, news, log) = Approved();
        using var _ = repo;

        foreach (var from in new[] { "4444", "5555" })
        {
            log.Append(TimeProvider.System, _ => Conflicted(from));
            Assert.Empty(news.Due());
            Assert.Null(news.Pass());
        }

        Assert.Empty(State(repo).Passes);
        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Mend it.");
        await OwnerTurn(repo, "Mend it", Mend("Keep both."));
        Assert.Contains("Salon's own mend of this conflict is still to start", Said(Owner.Mend)[^1]);
        Assert.Empty(Conversation.Asks);
    }

    // A task's failed check keeps salon from starting its mend, so the conflict is told. A failed check of taking
    // in does not, so only the check is.
    [Theory]
    [InlineData("t", new[] { Escalations.Branch, Escalations.Conflict })]
    [InlineData("", new[] { Escalations.Branch })]
    public async Task A_check_that_fails_while_a_mend_waits_to_start_leaves_the_owner_able_to_mend(string task, string[] about)
    {
        var (repo, news, log) = Approved();
        using var _ = repo;
        log.Append(TimeProvider.System, _ => Conflicted("4444"));
        log.Append(TimeProvider.System, _ => new BranchChecked { Commit = Failed, TaskId = task, Failed = "build", Output = "error" });
        Assert.Single(news.Due());
        Assert.Equal(about, Owner.Escalations(State(repo), null, []).Select(escalation => escalation.About));

        await OwnerTurn(repo, "failed on the plan's branch", Mend("Keep both."));

        Assert.Contains("Recorded.", Said(Owner.Mend)[^1]);
        Assert.NotNull(news.MendStep(One, Assert.Single(Conversation.Asks)));
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData(Document)]
    public async Task A_conflict_no_task_may_mend_goes_up(string path)
    {
        var (repo, news, log) = Approved();
        using var _ = repo;
        log.Append(TimeProvider.System, _ => Conflicted("4444", path));
        Assert.Single(news.Due());

        await OwnerTurn(repo);

        Assert.NotNull(news.Pass());
        Assert.Equal(Escalations.Conflict, Assert.Single(State(repo).Passes).About);
    }

    [Fact]
    public async Task A_conflict_whose_mend_ended_unmerged_goes_up()
    {
        var (repo, news, log) = Approved();
        using var _ = repo;
        log.Append(TimeProvider.System, _ => Conflicted("4444"));
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-9", Steps = [], Mend = "4444" });
        log.Append(TimeProvider.System, _ => new TaskDropped { TaskId = "m" });
        Assert.Single(news.Due());

        await OwnerTurn(repo);

        Assert.NotNull(news.Pass());
        Assert.Equal("conflict:4444:unmended:1", Assert.Single(State(repo).Passes).Key);
    }

    [Fact]
    public async Task A_mend_salon_could_not_start_is_told_to_the_owner_once_and_the_owner_may_ask_for_one()
    {
        var (repo, news, log) = Approved();
        using var _ = repo;
        var (branch, into) = (log.State().Branch!, log.State().Into!);
        repo.MoveBranch(branch, repo.MakeCommit(repo.Rev(branch), new Dictionary<string, string?> { ["src/a.cs"] = "ours" }, "Ours"));
        repo.Write("src/a.cs", "theirs");
        repo.CommitPath("src/a.cs", "Theirs");
        var first = repo.Rev(into);
        log.Append(TimeProvider.System, _ => new BranchConflicted { Tip = repo.Rev(branch), From = first, Paths = ["src/a.cs"] });
        var commands = new Starting { Outcome = new Salon.UI.CommandOutcome(false, "no room on the disk."), Turn = new Salon.UI.CommandOutcome(true, "") };
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news);

        await runner.RunOnceAsync();
        news.Due();

        Assert.Single(commands.Started, step => step.Mend);
        Assert.Contains("the start failed: \"no room on the disk.\"", Assert.Single(SaidBySalon));
        var escalation = Assert.Single(Owner.Escalations(State(repo), null, []));
        Assert.Equal(Escalations.Conflict, escalation.About);

        repo.Write("src/b.cs", "more");
        repo.CommitPath("src/b.cs", "Main moves");
        await runner.RunOnceAsync();
        news.Due();

        Assert.NotEqual(first, State(repo).Conflict?.From);
        Assert.Single(SaidBySalon);
        Assert.Equal(escalation.Key, Assert.Single(Owner.Escalations(State(repo), null, [])).Key);

        await OwnerTurn(repo, "the start failed", Mend("Keep both."));
        Assert.Contains("Recorded.", Said(Owner.Mend)[^1]);
    }

    private sealed class Starting : Salon.Host.IPlanCommands
    {
        public List<StepToStart> Started { get; } = [];

        public Salon.UI.CommandOutcome Outcome { get; set; } = new(true, "");

        public Salon.UI.CommandOutcome Turn { get; set; } = new(false, "No owner can be given a turn here.");

        public Task<Salon.UI.CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Task.FromResult(Turn);

        public Task<Salon.UI.CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step);
            return Task.FromResult(Outcome);
        }
    }

    [Fact]
    public void A_mend_of_checks_that_failed_after_a_taking_in_has_every_check_owed_at_its_merge()
    {
        var failing = PlanState.Initial
            .Apply(new TaskDispatched { Seq = 1, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] })
            .Apply(new BranchChecked { Seq = 2, Commit = "1111", Failed = "test", Output = "no" });
        Assert.Equal("test", failing.Failing?.Check);
        Assert.Null(failing.Fixing);
        Assert.Null(failing.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "2222" }).Owed);

        var fixing = failing.Apply(new TaskDispatched { Seq = 3, TaskId = "m", Address = "TST-TK-2", Steps = [] });
        Assert.Equal("m", fixing.Fixing?.TaskId);
        var merged = fixing.Apply(new TaskMerged { Seq = 4, TaskId = "m", Commit = "3333" });

        Assert.Equal("3333", merged.Owed);
        Assert.Null(merged.Fixing);
        Assert.NotNull(merged.TookInEscalation);
        var passed = merged.Apply(new BranchChecked { Seq = 5, Commit = "3333" });
        Assert.Null(passed.Owed);
        Assert.Null(passed.Failing);

        var conflictMend = PlanState.Initial.Apply(new TaskDispatched { Seq = 1, TaskId = "c", Address = "TST-TK-3", Steps = [], Mend = "5555" });
        Assert.Null(conflictMend.Fixing);
    }

    [Fact]
    public void An_escalation_of_the_branch_stays_with_the_owner_while_a_mend_is_asked_for_or_under_way()
    {
        var branch = new PlanEscalation("branch:task:1111", Escalations.Branch, "x");
        var task = new PlanEscalation("task:u:escalated:1", "TST-TK-2", "x");
        var asked = ConversationState.Initial.Apply(new OwnerAsked { Seq = 1, Kind = Owner.Mend, Task = Owner.MendSubject, About = branch.Key });
        var done = asked.Apply(new OwnerAskSettled { Seq = 2, Ask = 1, Done = true });
        var fixing = PlanState.Initial.Apply(new TaskDispatched { Seq = 1, TaskId = "m", Address = "TST-TK-9", Steps = [] });

        Assert.True(Escalations.Held(asked, PlanState.Initial, branch));
        Assert.False(Escalations.Held(done, PlanState.Initial, branch));
        Assert.True(Escalations.Held(done, fixing, branch));
        Assert.False(Escalations.Held(done, fixing.Apply(new TaskDropped { Seq = 2, TaskId = "m" }), branch));
        Assert.False(Escalations.Held(asked, fixing, task));
        Assert.Equal(1, asked.Acts[Owner.MendSubject]);
        Assert.Equal(0, asked.Apply(new OwnerAskSettled { Seq = 2, Ask = 1, Done = false }).Acts[Owner.MendSubject]);
    }

    [Fact]
    public async Task After_a_cannot_do_the_owner_is_told_it_may_write_the_brief_again_and_a_retrys_note_may_be_as_long_as_a_brief()
    {
        var repo = new SimulatedTestRepo();
        using var _ = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        await Start(repo, "u", "TST-PL-1b", Failing);
        await Start(repo, "x", "TST-PL-1d", new FakeAttempt { ToolCalls = [new FakeToolCall { Tool = CannotDo.Tool, Select = ["The file is outside src."] }] });
        Assert.Single(news.Due());

        var plain = SaidBySalon.Single(line => line.Contains("TST-TK-1", StringComparison.Ordinal));
        var blocked = SaidBySalon.Single(line => line.Contains("TST-TK-2", StringComparison.Ordinal));
        Assert.DoesNotContain("write its brief again", plain);
        Assert.Contains("The file is outside src.", blocked);
        Assert.EndsWith(Owner.BriefAgain + Escalations.OwnerEnding("TST-TK-2"), blocked);

        var brief = new string('b', Owner.NoteLimit + 1);
        await OwnerTurn(repo, "escalated",
            new FakeToolCall { Tool = Owner.RetryTask, Select = ["u", brief, ""] },
            new FakeToolCall { Tool = Owner.RetryTask, Select = ["x", new string('b', Owner.BriefLimit + 1), ""] },
            new FakeToolCall { Tool = Owner.RetryTask, Select = ["x", brief, ""] });

        var answers = Said(Owner.RetryTask);
        Assert.Contains($"The note is {Owner.NoteLimit + 1} characters, and may be at most {Owner.NoteLimit}.", answers[0]);
        Assert.Contains($"The note is {Owner.BriefLimit + 1} characters, and may be at most {Owner.BriefLimit}.", answers[1]);
        Assert.Contains("Recorded.", answers[2]);
        Assert.Equal(("x", brief), (Assert.Single(Conversation.Asks).Task, Conversation.Asks[0].Note));
    }
}
