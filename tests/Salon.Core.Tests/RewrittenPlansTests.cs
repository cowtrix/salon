namespace Salon.Core.Tests;

public class RewrittenPlansTests
{
    private static readonly Step Author = new() { Id = "plan", Kind = StepKind.Author, Role = "Write the plan.", WriteScope = ["docs/salon/plans/**"] };

    private static TaskState Fold(TaskStarted started) => TaskState.Fold([started with { Seq = 1 }]);

    private static string Prompt(TaskState state) => PromptBuilder.Build(Author, 1, state, [], tools: []);

    private static TaskStarted Started() =>
        new() { TaskId = "t", WorkflowId = Plans.Workflow, BaseCommit = "c", TaskBranch = "sal/tk-1" };

    private static TaskProposed Proposed(string rewrites, string[]? reshapes) =>
        new() { Id = "SAL-PR-1", Name = "n", Description = "d", Workflow = "plan", Rewrites = rewrites, Reshapes = reshapes };

    [Fact]
    public void A_log_written_before_several_plans_could_be_rewritten_folds_to_one_rewritten_plan()
    {
        var json = """{"type":"taskStarted","taskId":"t","workflowId":"plan","baseCommit":"c","taskBranch":"sal/tk-1","writesPlan":"SAL-PL-3","rewrittenDocument":"docs/salon/plans/SAL-PL-3-x.md","seq":1}""";
        var started = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(json));

        Assert.Equal([new RewrittenPlanStart("SAL-PL-3", "docs/salon/plans/SAL-PL-3-x.md")], Fold(started).RewrittenPlans);
    }

    [Fact]
    public void Several_rewritten_plans_fold_in_order_and_a_task_that_rewrites_none_has_none()
    {
        RewrittenPlanStart[] two = [new("SAL-PL-60", "docs/salon/plans/SAL-PL-60-a.md"), new("SAL-PL-61", "docs/salon/plans/SAL-PL-61-b.md")];

        Assert.Equal(two, Fold(Started() with { WritesPlan = "SAL-PL-60", RewrittenDocument = two[0].Document, RewrittenPlans = two }).RewrittenPlans);
        Assert.Empty(Fold(Started() with { WritesPlan = "SAL-PL-62" }).RewrittenPlans);
    }

    [Theory]
    [InlineData("SAL-PL-3", new[] { "SAL-PL-3" })]
    [InlineData("SAL-PL-60, SAL-PL-61", new[] { "SAL-PL-60", "SAL-PL-61" })]
    [InlineData("sal-pl-60,SAL-PL-60 , SAL-PL-61", new[] { "SAL-PL-60", "SAL-PL-61" })]
    [InlineData(" , ", new string[0])]
    [InlineData(null, new string[0])]
    public void Plans_named_in_a_list_are_trimmed_upper_cased_and_each_once(string? text, string[] expected)
    {
        Assert.Equal(expected, Plans.Named(text));
    }

    [Theory]
    [InlineData("SAL-PL-3", new[] { "SAL-PL-3" })]
    [InlineData("SAL-PL-60, SAL-PL-61", new[] { "SAL-PL-60", "SAL-PL-61" })]
    [InlineData("sal-pl-60,SAL-PL-60 , SAL-PL-61", new[] { "SAL-PL-60", "SAL-PL-61" })]
    public void A_proposal_reshapes_each_plan_it_rewrites_once_after_those_it_reshapes(string rewrites, string[] expected)
    {
        Assert.Equal(expected, Proposed(rewrites, null).Reshaped);
        Assert.Equal(["SAL-PL-9", .. expected], Proposed(rewrites, ["SAL-PL-9"]).Reshaped);
    }

    [Fact]
    public void The_prompt_of_a_rewrite_of_several_plans_names_each_plan_and_document()
    {
        var prompt = Prompt(Fold(Started() with
        {
            WritesPlan = "SAL-PL-60",
            RewrittenDocument = "docs/salon/plans/SAL-PL-60-a.md",
            RewrittenPlans = [new("SAL-PL-60", "docs/salon/plans/SAL-PL-60-a.md"), new("SAL-PL-61", "docs/salon/plans/SAL-PL-61-b.md")],
        }));

        foreach (var text in new[] { "`SAL-PL-60`", "`SAL-PL-61`", "docs/salon/plans/SAL-PL-60-a.md", "docs/salon/plans/SAL-PL-61-b.md" })
        {
            Assert.Contains(text, prompt, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_prompt_of_a_rewrite_of_one_plan_is_as_it_was()
    {
        var prompt = Prompt(Fold(Started() with { WritesPlan = "SAL-PL-3", RewrittenDocument = "docs/salon/plans/SAL-PL-3-x.md" }));

        Assert.Contains("The plan this task writes is `SAL-PL-3`, which is there already, and its document is `docs/salon/plans/SAL-PL-3-x.md`.", prompt, StringComparison.Ordinal);
        Assert.Contains("Its ticked steps and parts are kept as they are, with their letters. Its steps are `SAL-PL-3a`, `SAL-PL-3b` and on. Give no other plan an address.\n", prompt, StringComparison.Ordinal);
    }
}
