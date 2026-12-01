using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class PlanAddressStartTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly Workflow Planning = Direct with { Id = Plans.Workflow };

    private static async Task<(TaskResult Result, FakeProvider Provider)> Start(SimulatedTestRepo repo, Workflow workflow, string id)
    {
        var provider = new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing));
        var result = await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = id });
        return (result, provider);
    }

    private static TaskStarted Started(SimulatedTestRepo repo, string taskId) => Assert.IsType<TaskStarted>(repo.Events(taskId)[0]);

    private static JsonElement Next(SimulatedTestRepo repo) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(repo.Root, "docs", "salon", "catalogue.json"))).RootElement.GetProperty("next");

    private static void Make(SimulatedTestRepo repo, string path)
    {
        var full = Path.Combine(repo.Root, path.Replace('/', Path.DirectorySeparatorChar));
        if (path.EndsWith('/'))
        {
            Directory.CreateDirectory(full);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, "# A plan\n");
    }

    [Fact]
    public async Task A_task_of_the_plan_workflow_is_given_a_plan_address_beside_its_own()
    {
        using var repo = new SimulatedTestRepo();

        var (result, _) = await Start(repo, Planning, "planning");

        var started = Started(repo, result.TaskId);
        Assert.Equal("TST-TK-1", started.Address);
        Assert.Equal("TST-PL-1", started.WritesPlan);
        Assert.Equal("TST-PL-1", TaskState.Fold(repo.Events(result.TaskId)).WritesPlan);
        Assert.Equal("TST-PL-1", Driver.ReadTaskInfo(repo.Root, result.TaskId, repo.Source).WritesPlan);
        Assert.Equal("tst/tk-1", result.TaskBranch);
        Assert.Equal(2, Next(repo).GetProperty("PL").GetInt64());
    }

    [Fact]
    public async Task A_task_of_any_other_workflow_is_given_no_plan_address()
    {
        using var repo = new SimulatedTestRepo();

        var (result, _) = await Start(repo, Direct, "building");

        Assert.Null(Started(repo, result.TaskId).WritesPlan);
        Assert.Null(Driver.ReadTaskInfo(repo.Root, result.TaskId, repo.Source).WritesPlan);
        Assert.DoesNotContain("writesPlan", File.ReadAllText(Path.Combine(repo.TasksDirectory, result.TaskId, "task.json")), StringComparison.Ordinal);
        Assert.False(Next(repo).TryGetProperty("PL", out _));
    }

    [Theory]
    [InlineData("docs/salon/plans/TST-PL-4-a-plan.md")]
    [InlineData("docs/salon/plans/done/TST-PL-4-a-plan.md")]
    [InlineData("docs/salon/plan-runs/TST-PL-4/")]
    public async Task A_plan_address_passes_the_plans_the_repository_already_has(string made)
    {
        using var repo = new SimulatedTestRepo();
        Make(repo, made);
        Make(repo, "docs/salon/plans/OTH-PL-9-another-prefix.md");

        var (result, _) = await Start(repo, Planning, "planning");

        Assert.Equal("TST-PL-5", Started(repo, result.TaskId).WritesPlan);
    }

    [Fact]
    public async Task A_plan_address_given_to_a_task_is_not_given_again_when_the_catalogue_is_lost()
    {
        using var repo = new SimulatedTestRepo();
        await Start(repo, Planning, "first");
        File.Delete(Path.Combine(repo.Root, "docs", "salon", "catalogue.json"));
        repo.DeleteCatalogueMark();

        var (second, _) = await Start(repo, Planning, "second");

        Assert.Equal("TST-PL-2", Started(repo, second.TaskId).WritesPlan);
        Assert.Equal("TST-TK-2", Started(repo, second.TaskId).Address);
    }

    [Fact]
    public async Task The_author_is_told_the_plans_address_and_where_its_document_goes_and_the_reviewer_is_not()
    {
        using var repo = new SimulatedTestRepo();

        var (_, provider) = await Start(repo, Planning, "planning");

        var author = Assert.Single(provider.Requests, r => r.Kind == AgentStepKind.Author);
        Assert.Contains("The plan this task writes is `TST-PL-1`", author.Prompt, StringComparison.Ordinal);
        Assert.Contains("`docs/salon/plans/TST-PL-1-<a few words>.md`", author.Prompt, StringComparison.Ordinal);
        Assert.All(provider.Requests.Where(r => r.Kind != AgentStepKind.Author), r => Assert.DoesNotContain("TST-PL-1", r.Prompt, StringComparison.Ordinal));
    }
}
