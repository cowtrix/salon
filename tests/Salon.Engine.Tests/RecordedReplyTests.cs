using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Host;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class RecordedReplyTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Id = "asking";
    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

    private static FakeToolCall Choice(string fork) => new() { Tool = Questions.Choose, Select = [fork, Options, "a", "smaller", ""] };

    private static string Plan(params string[] sections) =>
        $"# A plan\n\nTerritory: src/**\nBudget: 5\n\n{string.Concat(sections)}## Steps\n\n- [ ] [[a]] Do a thing.\n- [ ] [[b]] {{after a; gate}} It lands.\n";

    private static string Section(string name, params string[] entries) => $"## {name}\n\n{string.Join('\n', entries)}\n\n";

    private sealed record Planning(SimulatedTestRepo Repo, FakeProvider Provider, List<FakeAttempt> Attempts, Address Task, IReadOnlyList<long> Numbers) : IDisposable
    {
        public Driver Driver => Repo.DriverWithChecks(Provider);

        public IReadOnlyList<TaskEvent> Events => Repo.Events(Id);

        public TaskState State => TaskState.Fold(Events);

        public int AuthorRuns => Provider.Requests.Count(r => r.Kind == AgentStepKind.Author);

        public string Branch => Repo.Branch(Id);

        public string Written => Repo.Show(Branch, Document);

        public string OpenEntry(int i) => $"- **Choice {Numbers[i]} of {Task}: Which {i}.** Written on option a. It holds up {i}.";

        public string DecidedEntry(int i) => $"- **Choice {Numbers[i]} of {Task}: Which {i}.** Option b: \"Two\".";

        public string OpenPlan => Plan(Section("Open", [.. Enumerable.Range(0, Numbers.Count).Select(OpenEntry)]));

        public Task<TaskResult> TakeAsync(int i, string option, string words = "") => Driver.AnswerAsync(Id, Numbers[i], words, option: option);

        public async Task<TaskResult> RetryWithAsync(FakeAttempt attempt)
        {
            Attempts.Add(attempt);
            return await Driver.RetryAsync(Id);
        }

        public void Dispose() => Repo.Dispose();
    }

    /// <summary>A planning task whose plan went on past its choices and lists none, and so ends escalated by the check.</summary>
    private static async Task<Planning> EscalatedAsync(int choices = 1)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var bare = new FakeAttempt { Files = { [Document] = "# A plan\n" } };
        List<FakeAttempt> attempts = [bare with { ToolCalls = [.. Enumerable.Range(0, choices).Select(i => Choice($"Which {i}"))] }, bare];
        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = attempts } });
        await repo.DriverWithChecks(provider).StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = Id });
        repo.WentOnPastItsChoices(Id);
        var result = await repo.DriverWithChecks(provider).ResumeAsync(Id);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        var events = repo.Events(Id);
        return new Planning(repo, provider, attempts, Addresses.Parse(TaskState.Fold(events).Address)!.Value, [.. events.OfType<QuestionPut>().Select(q => q.Seq)]);
    }

    private static async Task<Planning> AtGateAsync(int choices = 1)
    {
        var planning = await EscalatedAsync(choices);
        var result = await planning.RetryWithAsync(new FakeAttempt { Files = { [Document] = planning.OpenPlan } });
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        return planning;
    }

    /// <summary>What the page is given to read of the plan the task is to have approved.</summary>
    private static async Task<WrittenPlan?> PlanToApproveAsync(Planning planning)
    {
        using var data = new TempFolder();
        var repo = planning.Repo;
        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository("sim", repo.Root)), NullLogger<FolderTaskFeed>.Instance, repo.Source,
            TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, data.Path,
            TestEngine.Of<SpendingLimitFactory>(repo.Source), folder => new PauseFile(folder), folder => new MergeQueueFile(folder), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), isRepository: Directory.Exists);
        Assert.True(SpinWait.SpinUntil(() => { feed.Refresh(); return feed.Find("sim", Id) is not null; }, TimeSpan.FromSeconds(30)));
        return await feed.PlanAsync("sim", Id);
    }

    [Fact]
    public async Task The_plan_read_for_approval_holds_a_reply_given_at_the_gate()
    {
        using var planning = await AtGateAsync();
        Assert.DoesNotContain("## Decided", (await PlanToApproveAsync(planning))!.Text, StringComparison.Ordinal);

        await planning.TakeAsync(0, "a");

        var read = (await PlanToApproveAsync(planning))!;
        Assert.Equal((Document, planning.Repo.Rev(planning.Branch)), (read.Path, read.Commit));
        Assert.Contains("## Decided", read.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_bare_reply_at_the_gate_is_committed_to_the_plan_and_the_task_is_then_approved()
    {
        using var planning = await AtGateAsync();
        var runs = planning.AuthorRuns;

        var answered = await planning.TakeAsync(0, "a");

        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
        var recorded = Assert.Single(planning.Events.OfType<QuestionRecorded>());
        Assert.Equal(planning.Numbers[0], recorded.Question);
        Assert.Equal(recorded.Commit, planning.Repo.Rev(planning.Branch));
        Assert.Equal(recorded.Commit, planning.State.Head);
        Assert.Equal(
            $"salon: [{planning.Task} TST-PL-1 record] choice {planning.Numbers[0]}, option a",
            planning.Repo.SubjectsAhead(planning.Branch, "main")[0]);
        Assert.Contains($"## Decided\n\n- **Choice {planning.Numbers[0]} of {planning.Task}: Which 0.** Option a (test, ", planning.Written, StringComparison.Ordinal);
        Assert.Empty(planning.State.NotInPlan);
        Assert.Empty(planning.Events.OfType<GateSentBack>());
        Assert.Equal(runs, planning.AuthorRuns);

        var approved = await planning.Driver.DecideAsync(Id, approve: true);

        Assert.Equal(TaskOutcome.Approved, approved.Outcome);
    }

    [Fact]
    public async Task A_withdrawal_is_committed_under_the_authors_choices()
    {
        using var planning = await AtGateAsync();

        await planning.Driver.AnswerAsync(Id, planning.Numbers[0], "", withdraw: true);

        Assert.Single(planning.Events.OfType<QuestionRecorded>());
        Assert.Contains("## The author's choices", planning.Written, StringComparison.Ordinal);
        Assert.Contains("Option a, as written; withdrawn by test, ", planning.Written, StringComparison.Ordinal);
        Assert.Empty(planning.State.NotInPlan);
        Assert.Equal(TaskOutcome.Approved, (await planning.Driver.DecideAsync(Id, approve: true)).Outcome);
    }

    [Fact]
    public async Task A_reply_while_the_task_waits_on_another_answer_is_committed()
    {
        using var planning = await EscalatedAsync();
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        await planning.RetryWithAsync(new FakeAttempt { Files = { [Document] = planning.OpenPlan }, ToolCalls = [ask] });
        Assert.True(planning.State.WaitsOnAnswers);
        var runs = planning.AuthorRuns;

        await planning.TakeAsync(0, "a");

        Assert.Single(planning.Events.OfType<QuestionRecorded>());
        Assert.Contains("## Decided", planning.Written, StringComparison.Ordinal);
        Assert.True(planning.State.WaitsOnAnswers);
        Assert.Equal(runs, planning.AuthorRuns);
    }

    [Fact]
    public async Task A_reply_to_an_escalated_task_is_committed_and_the_task_stays_escalated()
    {
        using var planning = await EscalatedAsync();
        var unfit = planning.OpenPlan.Replace("Territory: src/**\n", "", StringComparison.Ordinal);
        Assert.Equal(TaskOutcome.Escalated, (await planning.RetryWithAsync(new FakeAttempt { Files = { [Document] = unfit } })).Outcome);

        var answered = await planning.TakeAsync(0, "a");

        Assert.Equal(TaskOutcome.Escalated, answered.Outcome);
        Assert.Equal(planning.Repo.Rev(planning.Branch), Assert.Single(planning.Events.OfType<QuestionRecorded>()).Commit);
        Assert.Contains("## Decided", planning.Written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("b", "", "Took option b, \"Two\".")]
    [InlineData("a", "But smaller.", "Took option a, \"One\". In words: \"But smaller.\"")]
    public async Task A_reply_code_cannot_write_sends_the_work_back_once_the_last_choice_is_answered_and_not_before(string option, string words, string said)
    {
        using var planning = await AtGateAsync(choices: 2);
        var runs = planning.AuthorRuns;

        await planning.TakeAsync(0, option, words);

        Assert.Empty(planning.Events.OfType<GateSentBack>());
        Assert.Equal(runs, planning.AuthorRuns);
        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => planning.Driver.DecideAsync(Id, approve: true));
        // The open choice is named first.
        Assert.StartsWith($"Not approved: question {planning.Numbers[1]} is unanswered.", refused.Message, StringComparison.Ordinal);
        Assert.Empty(planning.Events.OfType<GateDecided>());

        planning.Attempts.Add(new FakeAttempt { Files = { [Document] = Plan(Section("Decided", planning.DecidedEntry(0), planning.DecidedEntry(1))) } });
        var opened = planning.Events.OfType<GateOpened>().Count();
        var answered = await planning.TakeAsync(1, "a");

        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
        Assert.Equal(runs + 1, planning.AuthorRuns);
        var back = Assert.Single(planning.Events.OfType<GateSentBack>());
        Assert.Equal(("plan", "test"), (back.BackTo, back.By));
        Assert.Contains($"- Choice {planning.Numbers[0]}: Which 0\n  {said}", back.Note, StringComparison.Ordinal);
        Assert.DoesNotContain("Which 1", back.Note, StringComparison.Ordinal);
        Assert.Equal(opened + 1, planning.Events.OfType<GateOpened>().Count());
        Assert.Empty(planning.State.NotInPlan);
    }

    [Fact]
    public async Task A_reply_that_cannot_be_committed_stays_in_the_log_and_is_committed_before_a_later_approval()
    {
        using var planning = await AtGateAsync();
        var branch = planning.Branch;
        planning.Repo.RenameBranch(branch, "kept");
        planning.Repo.CreateBranch(branch);

        await planning.TakeAsync(0, "a");

        Assert.Single(planning.Events.OfType<QuestionReplied>());
        Assert.Empty(planning.Events.OfType<QuestionRecorded>());
        var refused = await Assert.ThrowsAsync<GitException>(() => planning.Driver.DecideAsync(Id, approve: true));
        Assert.Contains("was moved outside salon", refused.Message, StringComparison.Ordinal);
        Assert.Empty(planning.Events.OfType<GateDecided>());

        planning.Repo.RenameBranch(branch, "moved");
        planning.Repo.RenameBranch("kept", branch);

        Assert.Equal(TaskOutcome.Approved, (await planning.Driver.DecideAsync(Id, approve: true)).Outcome);
        Assert.Single(planning.Events.OfType<QuestionRecorded>());
    }

    [Fact]
    public async Task A_resumed_task_takes_up_a_commit_cut_off_before_its_event()
    {
        using var planning = await AtGateAsync();
        var interrupted = planning.Driver;
        interrupted.Probe = (point, _, _) => point == DriverPoint.AfterRecordCommit;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => interrupted.AnswerAsync(Id, planning.Numbers[0], "", option: "a"));
        Assert.Empty(planning.Events.OfType<QuestionRecorded>());
        var tip = planning.Repo.Rev(planning.Branch);

        var resumed = await planning.Driver.ResumeAsync(Id);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(tip, Assert.Single(planning.Events.OfType<QuestionRecorded>()).Commit);
        Assert.Equal(tip, planning.Repo.Rev(planning.Branch));
        // The driver was stopped before it drove anything, and is recorded all the same.
        Assert.Single(planning.Events.OfType<DriverDied>());
        Assert.Equal(TaskOutcome.Approved, (await planning.Driver.DecideAsync(Id, approve: true)).Outcome);
    }

    [Fact]
    public async Task A_reply_to_a_task_that_writes_no_plan_is_recorded_alone()
    {
        using var planning = await AtGateAsync();
        var log = Path.Combine(planning.Repo.TasksDirectory, Id, "events.jsonl");
        File.WriteAllText(log, File.ReadAllText(log).Replace("\"writesPlan\":\"TST-PL-1\",", "", StringComparison.Ordinal));
        Assert.Null(planning.State.WritesPlan);
        var head = planning.Repo.Rev(planning.Branch);
        var runs = planning.AuthorRuns;

        var answered = await planning.TakeAsync(0, "b");

        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
        Assert.Equal(head, planning.Repo.Rev(planning.Branch));
        Assert.Equal(runs, planning.AuthorRuns);
        Assert.Empty(planning.Events.OfType<GateSentBack>());
        Assert.Empty(planning.State.NotInPlan);
    }
}
