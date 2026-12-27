using Salon.Cli;
using Salon.Core;

namespace Salon.Engine.Tests;

public class PlanPricingTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Steps = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private static readonly Address One = new("TST", "PL", 1);

    private static SimulatedTestRepo Written(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        Commit(repo, Document, text);
        return repo;
    }

    private static void Commit(SimulatedTestRepo repo, string path, string text)
    {
        repo.Write(path, text);
        repo.CommitPath(path, "Write " + path);
    }

    private static string Summary(long tokens, string workflow = "reviewed", string? steps = null) =>
        Headed($"by-model: model-b={tokens}\n", workflow, steps);

    /// <summary>A summary whose head has these lines for its tokens, after an unweighted figure that is never to be read.</summary>
    private static string Headed(string lines, string workflow = "reviewed", string? steps = null) =>
        $"---\ntask: t\nworkflow: {workflow}\n{(steps is null ? "" : $"steps: {steps}\n")}ended: 2026-12-01T10:00:00Z\ntokens: 999999\n{lines}---\n\n# Task t\n";

    private static void Weigh(SimulatedTestRepo repo, double weight) =>
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["strong"] = weight } });

    private static void Break(SimulatedTestRepo repo) => repo.Write(SalonConfig.RelativePath, "{ not json");

    /// <summary>The log of a task, not committed, whose one attempt ran on a model and used these tokens.</summary>
    private static void Log(SimulatedTestRepo repo, string id, string model, long tokens, string after = "")
    {
        TaskEvent[] events =
        [
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = model },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = tokens, OutputTokens = 0 },
        ];
        repo.Write($"docs/salon/tasks/{id}/events.jsonl", string.Concat(events.Select(e => SalonJson.SerializeEvent(e) + "\n")) + after);
    }

    private static long[] Past(SimulatedTestRepo repo) => [.. PlanPricing.Read(repo.Root, repo.Source).Past.Select(t => t.Tokens)];

    private static string SummaryOf(string id) => $"docs/salon/tasks/{id}/summary.md";

    /// <summary>Four past reviewed tasks, of 100 to 400 tokens: a step with no size is 200, and the owner's share 34.</summary>
    private static SimulatedTestRepo WithPast(string text)
    {
        var repo = Written(text);
        foreach (var tokens in new[] { 100, 200, 300, 400 })
        {
            Commit(repo, SummaryOf($"t{tokens}"), Summary(tokens));
        }

        return repo;
    }

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static string Approve(SimulatedTestRepo repo, params string[] flags)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Approve("TST-PL-1", flags));
        return output.ToString().ReplaceLineEndings("\n");
    }

    private static string Check(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Run());
        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public void A_plan_given_no_budget_and_naming_none_is_approved_with_the_one_worked_out_which_is_said()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);

        var said = Approve(repo);

        Assert.Equal(234, State(repo).Budget);
        Assert.Contains("TST-PL-1 approved: 2 steps, 234 weighted tokens", said);
        Assert.Contains("Small step: 100 weighted tokens", said);
        Assert.Contains("a quarter of 4 past `reviewed` tasks", said);
        Assert.Contains("  Budget: 234 weighted tokens.\n", said);
    }

    [Theory]
    [InlineData("", "70", 70, "The budget is the one given at the approval.")]
    [InlineData("Budget: 900\n", "70", 70, "The budget is the one given at the approval.")]
    [InlineData("Budget: 900\n", null, 900, "The budget is the one the document's `Budget:` line names.")]
    public void A_budget_given_or_named_is_used_in_place_of_the_worked_out_one_which_is_said_beside_it(string line, string? given, long used, string whose)
    {
        using var repo = WithPast("Territory: src/**\n" + line + "\n" + Steps);

        var said = Approve(repo, given is null ? [] : ["--budget", given]);

        Assert.Equal(used, State(repo).Budget);
        Assert.Contains($"{used} weighted tokens, on branch", said);
        Assert.Contains(whose, said);
        Assert.Contains("  Budget: 234 weighted tokens.\n", said);
    }

    [Fact]
    public void A_budget_named_where_none_can_be_worked_out_is_used_and_why_there_is_none_is_said()
    {
        using var repo = Written("Territory: src/**\nBudget: 900\n\n" + Steps);

        var said = Approve(repo);

        Assert.Equal(900, State(repo).Budget);
        Assert.Contains("  No budget is worked out. There is no figure for unmarked steps", said);
    }

    [Fact]
    public void A_plan_with_none_of_the_three_budgets_is_refused_saying_why_none_was_worked_out_and_how_to_give_one()
    {
        using var repo = Written("Territory: src/**\n\n" + Steps);

        var refused = Assert.Throws<SalonSetupException>(() => Approve(repo)).Message;

        Assert.Contains("TST-PL-1 has no budget", refused);
        Assert.Contains("No budget is worked out. There is no figure for unmarked steps", refused);
        Assert.Contains("--budget <weighted tokens>", refused);
        Assert.Contains("`Budget: 2,000,000`", refused);
        Assert.False(State(repo).Approved);
    }

    [Fact]
    public void The_past_tasks_are_those_whose_committed_summaries_give_what_is_needed()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);
        Commit(repo, SummaryOf("built"), Summary(500, "fix", "TST-PL-9a, TST-PL-9b.1"));
        Commit(repo, SummaryOf("no-head"), "# Task\n\nby-model: model-b=5\n");
        Commit(repo, SummaryOf("no-end"), "---\nworkflow: reviewed\nended: \nby-model: model-b=5\n---\n");
        Commit(repo, SummaryOf("bad-step"), Summary(5, steps: "nonsense"));
        repo.Write(SummaryOf("not-committed"), Summary(5));

        var past = PlanPricing.Read(repo.Root, repo.Source).Past;

        Assert.Equal([500, 100, 200, 300, 400], past.Select(t => t.Tokens));
        Assert.Equal(["TST-PL-9a", "TST-PL-9b.1"], past[0].Steps.Select(s => s.ToString()));
        Assert.Equal(("fix", new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)), (past[0].Workflow, past[0].Ended));
    }

    [Fact]
    public void A_past_task_is_weighed_from_its_summarys_line_of_models_and_not_from_its_log()
    {
        using var repo = Written(Steps);
        Commit(repo, SummaryOf("t"), Headed("by-model: =3, model-a=10, model-b=101\n"));
        Log(repo, "t", "model-b", 7000);
        Weigh(repo, 2);

        Assert.Equal([215L], Past(repo));
    }

    [Fact]
    public void A_past_task_whose_summary_has_no_line_of_models_is_weighed_from_its_log()
    {
        using var repo = Written(Steps);
        Commit(repo, SummaryOf("t"), Headed(""));
        Log(repo, "t", "model-b", 70);
        Weigh(repo, 2);

        Assert.Equal([140L], Past(repo));
    }

    [Fact]
    public void A_past_task_with_a_record_is_weighed_from_it_and_its_log_is_not_opened()
    {
        using var repo = Written(Steps);
        Commit(repo, SummaryOf("t"), Headed(""));
        repo.Write("docs/salon/tasks/t/workflow.json", SalonJson.Serialize(Templates.Load("reviewed")));
        Log(repo, "t", "model-b", 70, SalonJson.SerializeEvent(new TaskFinished { Outcome = TaskOutcome.Approved }) + "\n");
        TestEngine.Of<TaskRecordsFactory>(repo.Source).For(repo.Root).Keep("t");
        Weigh(repo, 2);
        var folder = Path.Combine(repo.TasksDirectory, "t");
        var opened = EventStore.LogsOpened(folder);

        Assert.Equal([140L], Past(repo));
        Assert.Equal(opened, EventStore.LogsOpened(folder));
    }

    [Fact]
    public void A_past_task_that_cannot_be_weighed_is_left_out()
    {
        using var repo = Written(Steps);
        Commit(repo, SummaryOf("no-log"), Headed(""));
        Commit(repo, SummaryOf("bad-log"), Headed(""));
        Log(repo, "bad-log", "model-b", 70, "not an event\n");
        Commit(repo, SummaryOf("empty-line"), Headed("by-model: \n"));
        Log(repo, "empty-line", "model-b", 70);
        Commit(repo, SummaryOf("garbled-line"), Headed("by-model: lots\n"));
        Log(repo, "garbled-line", "model-b", 70);
        Commit(repo, SummaryOf("none-used"), Headed("by-model: none\n"));

        Assert.Equal([0L], Past(repo));
    }

    [Fact]
    public void A_changed_weight_changes_the_worked_out_budget()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);
        var before = Check(repo);

        Weigh(repo, 2);

        Assert.Contains("  Budget: 234 weighted tokens.\n", before);
        Assert.Contains("  Budget: 467 weighted tokens.\n", Check(repo));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Budget: 900\n")]
    public void While_salon_json_cannot_be_read_no_figure_is_worked_out_and_check_and_approval_give_the_files_error(string line)
    {
        using var repo = WithPast("Territory: src/**\n" + line + "\n" + Steps);
        Break(repo);

        var read = Assert.Throws<SalonSetupException>(() => PlanPricing.Read(repo.Root, repo.Source));
        var check = Assert.Throws<SalonSetupException>(() => Check(repo));
        var approval = Assert.Throws<SalonSetupException>(() => Approve(repo, "--budget", "70"));

        Assert.All([read, check, approval], refused => Assert.Contains("docs/salon/salon.json is not valid", refused.Message));
        Assert.False(State(repo).Approved);
    }

    [Fact]
    public void A_finished_plan_moved_to_done_still_says_what_size_its_tasks_steps_were()
    {
        using var repo = Written("Territory: src/**\n\n- [ ] [[a]] {small} One.\n- [ ] [[b]] {after a; gate} Land.\n");
        var letters = Enumerable.Range(1, PlanBudget.SizedTasksWeighed).Select(StepLetters.At).ToList();
        Commit(repo, "docs/salon/plans/done/TST-PL-2-finished.md", string.Concat(letters.Select(l => $"- [x] [[{l}]] {{small}} Done.\n")));
        foreach (var letter in letters)
        {
            Commit(repo, SummaryOf($"t-{letter}"), Summary(800, "fix", $"TST-PL-2{letter}"));
        }

        var said = Approve(repo);

        // 800 and a quarter more, and a sixth of that for the owner.
        Assert.Equal(1167, State(repo).Budget);
        Assert.Contains("Small step: 1,000 weighted tokens", said);
        Assert.Contains("the last 10 tasks", said);
    }

    [Fact]
    public void The_check_says_the_worked_out_budget_of_each_plan_not_approved()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);
        Commit(repo, "docs/salon/plans/TST-PL-2-another.md", "Territory: src/**\n\n" + Steps);

        var before = Check(repo);
        Approve(repo);
        var after = Check(repo);

        Assert.Contains("TST-PL-1, budget worked out from its steps:\n  Small step:", before);
        Assert.Contains("TST-PL-2, budget worked out from its steps:\n", before);
        Assert.Contains("  Budget: 234 weighted tokens.\n", before);
        Assert.DoesNotContain("TST-PL-1, budget", after);
        Assert.Contains("TST-PL-2, budget worked out from its steps:\n", after);
    }

    [Fact]
    public void The_check_says_why_no_budget_is_worked_out_and_counts_it_as_no_problem()
    {
        using var repo = Written("Territory: src/**\n\n" + Steps);

        var said = Check(repo);

        Assert.Contains("  No budget is worked out. There is no figure for unmarked steps", said);
        Assert.Contains("1 plan read, nothing refused.", said);
    }
}
