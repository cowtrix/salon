using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanExpectedCostTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] {small} One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {large} Three.\n  - [ ] [[c.1]] Half.\n  - [ ] [[c.2]] Rest.\n- [ ] [[d]] {gate} Land.\n";

    private static void Commit(SimulatedTestRepo repo, string path, string text)
    {
        repo.Write(path, text);
        repo.CommitPath(path, "Write " + path);
    }

    /// <summary>A repository whose plan is approved. With past tasks a small step is 100, an unmarked one 200 and a large one 300.</summary>
    private static SimulatedTestRepo Approved(bool past = true)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        Commit(repo, Document, Text);
        foreach (var tokens in past ? new[] { 100, 200, 300, 400 } : [])
        {
            Commit(repo, $"docs/salon/tasks/t{tokens}/summary.md",
                $"---\ntask: t\nworkflow: reviewed\nended: 2026-12-01T10:00:00Z\nby-model: model-b={tokens}\n---\n\n# Task t\n");
        }

        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    private static async Task<long?> Recorded(SimulatedTestRepo repo, TaskOptions options)
    {
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, options);
        return Assert.IsType<TaskStarted>(repo.Events(options.TaskId!)[0]).ExpectedCost;
    }

    private static Task<long?> Recorded(SimulatedTestRepo repo, params string[] steps) =>
        Recorded(repo, new TaskOptions { TaskId = "new", Steps = steps });

    [Theory]
    [InlineData("TST-PL-1c.1", 300L)]
    [InlineData("TST-PL-1c.1 TST-PL-1c.2", 300L)]
    [InlineData("TST-PL-1a TST-PL-1b TST-PL-1c.1", 600L)]
    public async Task A_task_of_a_plan_records_the_figures_of_its_steps_with_a_split_step_counted_once(string steps, long expected)
    {
        using var repo = Approved();

        Assert.Equal(expected, await Recorded(repo, steps.Split(' ')));
    }

    [Fact]
    public async Task The_size_is_the_one_the_tasks_base_gives_the_step_whatever_the_checkouts_document_says()
    {
        using var repo = Approved();
        Commit(repo, Document, Text.Replace("{small}", "{large}"));

        Assert.Equal(100, await Recorded(repo, "TST-PL-1a"));
    }

    [Fact]
    public async Task A_step_with_no_past_tasks_to_give_it_a_figure_records_no_expected_cost()
    {
        using var repo = Approved(past: false);

        Assert.Null(await Recorded(repo, "TST-PL-1a"));
    }

    [Fact]
    public async Task A_mend_records_no_expected_cost()
    {
        using var repo = Approved();
        await Recorded(repo, "TST-PL-1a");
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskSentBack { TaskId = "new", Note = "Change it.", By = "test" });

        Assert.Null(await Recorded(repo, new TaskOptions { TaskId = "mend", Mend = "TST-PL-1" }));
    }
}
