using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class QuestionToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly Workflow Planning = Direct with { Id = Plans.Workflow };

    private const string Options = """[{"label":"One file","leadsTo":"a plan in one document","costToUndo":"little"},{"label":"Two files","leadsTo":"a plan and a concept","costToUndo":"a rename"}]""";

    private static FakeAttempt Asking => SimulatedTestRepo.Passing with
    {
        ToolCalls =
        [
            new FakeToolCall { Tool = Questions.Ask, Select = ["Should a withdrawn question stay on the page?", "The design says nothing of it.", "Step c"] },
            new FakeToolCall { Tool = Questions.Choose, Select = ["How many documents", Options, "B", "A concept outlives the plan.", "", "true"] },
        ],
    };

    private static async Task<(TaskResult Result, FakeProvider Provider)> Start(SimulatedTestRepo repo, Workflow workflow)
    {
        var provider = new FakeProvider(SimulatedTestRepo.Script(Asking));
        var result = await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "asking" });
        return (result, provider);
    }

    [Fact]
    public async Task The_author_of_a_planning_task_puts_a_question_and_a_choice_and_each_is_recorded_with_its_number()
    {
        using var repo = new SimulatedTestRepo();

        var (result, _) = await Start(repo, Planning);

        var events = repo.Events(result.TaskId);
        var asked = Assert.Single(events.OfType<QuestionAsked>());
        Assert.Equal("Should a withdrawn question stay on the page?", asked.Question);
        Assert.Equal("The design says nothing of it.", asked.Background);
        Assert.Equal("Step c", asked.Blocks);
        Assert.Equal("implement", asked.StepId);
        Assert.Equal(1, asked.Attempt);

        var offered = Assert.Single(events.OfType<ChoicesOffered>());
        Assert.Equal(["a", "b"], offered.Options.Select(o => o.Id));
        Assert.Equal("Two files", offered.Options[1].Label);
        Assert.Equal("a rename", offered.Options[1].CostToUndo);
        Assert.Equal("b", offered.Elevated);
        Assert.Equal("A concept outlives the plan.", offered.Why);
        Assert.True(offered.ProceedsMeanwhile);
        Assert.True(offered.Seq > asked.Seq);

        Assert.Equal([asked.Seq, offered.Seq], TaskState.Fold(events).Questions.Select(q => q.Seq));
        Assert.Empty(events.OfType<ToolCallRefused>());
    }

    [Fact]
    public async Task The_planning_author_is_told_how_to_ask_and_the_tools_are_not_listed_among_the_running_ones()
    {
        using var repo = new SimulatedTestRepo();

        var (_, provider) = await Start(repo, Planning);

        var author = Assert.Single(provider.Requests, r => r.Kind == AgentStepKind.Author);
        Assert.Contains("## Asking the person", author.Prompt, StringComparison.Ordinal);
        Assert.Contains("call `ask`", author.Prompt, StringComparison.Ordinal);
        Assert.Contains("call `choose`", author.Prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("{{", author.Prompt, StringComparison.Ordinal);
        Assert.Contains(Questions.Ask, author.Tools!.Names);
        Assert.Contains(Questions.Choose, author.Tools.Names);
        Assert.DoesNotContain("- `ask`", author.Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_author_of_any_other_workflow_is_not_offered_them_and_its_calls_are_refused_and_record_no_question()
    {
        using var repo = new SimulatedTestRepo();

        var (result, provider) = await Start(repo, Direct);

        var author = Assert.Single(provider.Requests, r => r.Kind == AgentStepKind.Author);
        Assert.DoesNotContain(Questions.Ask, author.Tools?.Names ?? []);
        Assert.DoesNotContain("Asking the person", author.Prompt, StringComparison.Ordinal);
        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<QuestionPut>());
        Assert.Equal([Questions.Ask, Questions.Choose], events.OfType<ToolCallRefused>().Select(r => r.Tool));
    }

    [Fact]
    public void A_verifier_of_a_planning_task_is_offered_neither()
    {
        var review = new Step { Id = "review", Kind = StepKind.Verify };

        Assert.False(Questions.OfferedTo(review, Planning));
        Assert.DoesNotContain(Questions.Ask, Rights.ToolsOf(SimulatedTestRepo.DefaultConfig, review, checks: false, naming: false, asking: true));
    }

    [Theory]
    [InlineData(Questions.Ask, new[] { "What is it for?", "", "" }, "what the question blocks")]
    [InlineData(Questions.Ask, new[] { "What is it for?" }, "Give the question, its background")]
    [InlineData(Questions.Choose, new[] { "Which", "[]", "", "", "", "" }, "Give 2 to 6 options")]
    [InlineData(Questions.Choose, new[] { "Which", "not json", "", "", "", "" }, "as an array")]
    [InlineData(Questions.Choose, new[] { "Which", Options, "c", "why", "", "" }, "'c' is not an option")]
    [InlineData(Questions.Choose, new[] { "Which", Options, "", "", "", "true" }, "only on an elevated option")]
    public async Task A_call_that_is_not_well_formed_is_refused_and_records_no_question(string tool, string[] select, string said)
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { ToolCalls = [new FakeToolCall { Tool = tool, Select = [.. select] }] }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Planning, new TaskOptions { TaskId = "asking" });

        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<QuestionPut>());
        Assert.Contains(said, Assert.Single(events.OfType<ToolCallRefused>()).Reason, StringComparison.Ordinal);
    }
}
