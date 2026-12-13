using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// Two splits far apart in a plan's document, which git merges with no conflict. It takes git itself, since the
/// simulated repository merges by whole file and so always says they conflict.
/// </summary>
[Trait("Tier", "process")]
public class PlanSplitMergeTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static TestRepo Approved()
    {
        var repo = new TestRepo();
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n" + string.Concat(Enumerable.Range(1, 6).Select(n => $"  - [ ] [[a.{n}]] Part {n}.\n")) + "- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source,new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>A driver whose task splits a part into what it built and what it left.</summary>
    private static Driver Splitting(TestRepo repo, string part, string name, string check = "pass") => repo.Driver(new FakeProvider(Script(new FakeAttempt
    {
        Files = { [$"src/{name}.txt"] = "work", ["src/ok.txt"] = check },
        ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Split, part, $$"""[{ "text": "{{name}}, built.", "built": true }, { "text": "{{name}}, left." }]"""] }],
    })));

    private static Task<TaskResult> Start(Driver driver, string id, string part) =>
        driver.StartAsync(Reviewed, new TaskOptions { TaskId = id, Steps = [$"TST-PL-1{part}"] });

    private static void NumberedOnce(TestRepo repo)
    {
        var document = repo.Show("tst/pl-1", Document);
        var letters = Plans.Read(new Address("TST", "PL", 1), document).Steps.Select(s => s.Letter).ToList();
        Assert.Equal(letters.Distinct(), letters);
        Assert.Contains("[[a.8]] one, left.", document);
        Assert.Contains("[[a.7]] six, left.", document);
    }

    [Fact]
    public async Task Two_splits_that_git_merges_cleanly_do_not_leave_one_number_on_two_parts()
    {
        using var repo = Approved();
        TaskResult? other = null;
        var first = Splitting(repo, "a.1", "one");
        first.Probe = (point, id, _) =>
        {
            if (point == DriverPoint.AfterProvider && id == "implement" && other is null)
            {
                other = Task.Run(() => Start(Splitting(repo, "a.6", "six"), "u", "a.6")).GetAwaiter().GetResult();
            }

            return false;
        };

        var result = await Start(first, "t", "a.1");

        Assert.True(other!.Merge!.Done);
        Assert.True(result.Merge!.Done);
        NumberedOnce(repo);
    }

    [Fact]
    public async Task A_task_brought_up_to_date_with_such_a_split_has_its_own_part_renumbered()
    {
        using var repo = Approved();
        Assert.Equal(TaskOutcome.Escalated, (await Start(Splitting(repo, "a.1", "one", check: "nope"), "t", "a.1")).Outcome);
        Assert.True((await Start(Splitting(repo, "a.6", "six"), "u", "a.6")).Merge!.Done);

        await repo.Driver(new FakeProvider(Script(Passing))).BringUpToDateAsync("t");
        var result = await repo.Driver(new FakeProvider(Script(Passing))).RetryAsync("t");

        Assert.True(result.Merge!.Done);
        NumberedOnce(repo);
    }
}
