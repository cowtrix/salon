using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class DocsWorkflowTests
{
    private static readonly Workflow Docs = Templates.Load("docs");

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "docs", "salon", "salon.json")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("The repository was not found above the test output.");
    }

    private static FakeScript WriteScript(string path) =>
        new() { Steps = { ["write"] = [new FakeAttempt { Files = { [path] = "# A concept\n" } }] } };

    [Fact]
    public void The_docs_workflow_is_a_built_in_with_its_own_id()
    {
        Assert.Contains("docs", Templates.Names);
        Assert.Equal("docs", Docs.Id);
    }

    [Fact]
    public void The_docs_workflow_writes_only_the_documentation_folders()
    {
        var write = Docs.Steps.Single(s => s.Kind == StepKind.Author);

        Assert.Equal("write", write.Id);
        Assert.Equal(
            ["docs/salon/concepts/**", "docs/salon/plans/**", "docs/salon/design.md", "docs/salon/README.md"],
            write.WriteScope);
    }

    [Fact]
    public void The_docs_workflow_has_no_check_and_is_valid()
    {
        Assert.Empty(Validator.Validate(Docs));
        Assert.DoesNotContain(Docs.Steps, s => s.Kind == StepKind.Check);
    }

    [Fact]
    public void The_docs_workflow_reviews_then_waits_at_a_gate()
    {
        Assert.Equal(["write", "review", "approve"], Docs.Steps.Select(s => s.Id));
        Assert.Equal(["write"], Docs.Steps.Single(s => s.Id == "review").Verifies);
        Assert.Equal([new Loop("review", "write", 2)], Docs.Loops);
    }

    [Theory]
    [InlineData("direct")]
    [InlineData("light")]
    [InlineData("reviewed")]
    [InlineData("docs")]
    [InlineData("plan")]
    public void Every_built_in_passes_the_validator_and_this_repositorys_configuration(string name)
    {
        var workflow = Templates.Load(name);

        Assert.Empty(Validator.Validate(workflow));
        ConfigLoader.Require(workflow, ConfigLoader.Load(RepositoryRoot()));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_docs_task_that_writes_a_concept_reaches_its_gate()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(WriteScript("docs/salon/concepts/SAL-CN-1.md"));

        var result = await repo.Driver(provider).StartAsync(Docs, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Equal("# A concept\n", repo.Show(result.TaskBranch, "docs/salon/concepts/SAL-CN-1.md").Replace("\r\n", "\n") + "\n");
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task Neither_step_of_a_docs_task_is_offered_build_or_test_and_a_call_to_one_is_refused()
    {
        using var repo = new TestRepo();
        var script = WriteScript("docs/salon/concepts/SAL-CN-1.md");
        script.Steps["write"] = [script.Steps["write"][0] with { ToolCalls = [new FakeToolCall { Tool = "test", Select = [] }] }];
        var provider = new FakeProvider(script);

        var result = await repo.Driver(provider).StartAsync(Docs, new TaskOptions { TaskId = "t" });

        Assert.Equal([DeleteFiles.Tool, "name_task", "cannot_do", "describe_change", "plan_note", "report_friction"], provider.Requests.Single(r => r.StepId == "write").Tools!.Names);
        Assert.Equal(["report_friction"], provider.Requests.Single(r => r.StepId == "review").Tools!.Names);
        Assert.DoesNotContain("- `build`", provider.Requests[0].Prompt);
        Assert.DoesNotContain("- `test`", provider.Requests[0].Prompt);
        Assert.Contains("is given no build or test", Assert.Single(repo.Events("t").OfType<ToolCallRefused>()).Reason);
        Assert.Empty(repo.Events("t").OfType<ToolCallStarted>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public void A_step_that_writes_code_or_reviews_it_is_offered_build_and_test()
    {
        var reviewed = Templates.Load("reviewed");

        Assert.All(reviewed.Steps, step => Assert.True(ToolCommands.OfferedTo(step, reviewed)));
        Assert.All(Docs.Steps.Where(s => s.RunsOnProvider), step => Assert.False(ToolCommands.OfferedTo(step, Docs)));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_docs_task_that_writes_only_under_src_has_it_put_back_and_has_changed_nothing()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(WriteScript("src/x.cs"));

        var result = await repo.Driver(provider).StartAsync(Docs, new TaskOptions { TaskId = "t" });

        var put = repo.Events("t").OfType<FilesPutBack>().First();
        Assert.Equal(["src/x.cs"], put.Paths);
        Assert.Equal("write", put.StepId);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/x.cs"));
    }
}
