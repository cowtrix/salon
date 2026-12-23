using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public sealed class PlanCheckTests : IDisposable
{
    private readonly SimulatedTestRepo _repository = new();
    private readonly DataFolder _home = new();

    public void Dispose()
    {
        _repository.Dispose();
        _home.Dispose();
    }

    private void Plan(string name, string text) => _repository.Write($"docs/salon/plans/{name}", text);

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments) =>
        InProcessSalon.RunAsync(_repository.Root, _home.Path, _repository.Source, arguments);

    [Fact]
    public async Task Plans_with_addresses_are_read_and_others_left_alone()
    {
        Plan("SAL-PL-1-first.md", "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        Plan("SAL-PL-2-second.md", "- [ ] [[a]] {after SAL-PL-1a} One.\r\n- [ ] [[b]] {gate} Land.\r\n");
        Plan("old_plan.md", "- [ ] [[P1. An old step.]]\n");

        var (code, said) = await Salon("plan", "check");

        Assert.Equal(Program.Ok, code);
        Assert.Contains("2 plans read, nothing refused.", said);
        Assert.Contains("SAL-PL-1 and SAL-PL-2: 1 of their steps", said);
    }

    [Fact]
    public async Task A_plan_declined_before_approval_gets_no_budget_or_approval_lines()
    {
        Plan("declined/SAL-PL-1-first.md", "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        Plan("SAL-PL-2-second.md", "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");

        var (_, said) = await Salon("plan", "check");

        Assert.Contains("SAL-PL-2 names no territory", said);
        Assert.DoesNotContain("SAL-PL-1 names no territory", said);
        Assert.DoesNotContain("SAL-PL-1, budget worked out", said);
    }

    [Fact]
    public async Task Declining_a_plan_not_approved_prints_its_new_path_the_commit_of_the_move_and_the_tasks_ended()
    {
        Plan("SAL-PL-1-first.md", "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repository.Commit("A plan");
        var writing = Path.Combine(_repository.TasksDirectory, "writing");
        Directory.CreateDirectory(writing);
        File.WriteAllText(Path.Combine(writing, "workflow.json"), "{}");
        new EventStore(Path.Combine(writing, "events.jsonl")).Append(
            new TaskStarted { TaskId = "writing", WorkflowId = "plan", BaseCommit = "c", TaskBranch = "salon/writing", WritesPlan = "SAL-PL-1", Seq = 1 });

        var (code, said) = await Salon("plan", "decline", "SAL-PL-1", "--reason", "not wanted");

        Assert.Equal(Program.SetupFailed, code);
        Assert.Contains("SAL-PL-1 declined. Its document is moved to docs/salon/plans/declined/SAL-PL-1-first.md.", said);
        Assert.Matches("The move is committed at [0-9a-f]{12}\\.", said);
        Assert.Contains("No task ended.", said);
        Assert.Contains("Not ended: writing.", said);
    }

    [Fact]
    public async Task What_is_refused_is_printed_with_its_plan_and_the_command_fails()
    {
        Plan("SAL-PL-1-first.md", "- [ ] [[a]] {after c} One.\n- [ ] [[b]] {after SAL-PL-7a} Two.\n");

        var (code, said) = await Salon("plan", "check");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("SAL-PL-1: Step a on line 1 comes after c", said);
        Assert.Contains("there is no plan SAL-PL-7", said);
        Assert.Contains("must be a gate", said);
        Assert.Contains("1 plan read, 3 refused.", said);
    }

    [Theory]
    [InlineData("SAL-PL-1", "--budget")]
    [InlineData("SAL-PL-1", "--budget", "ten")]
    [InlineData("SAL-PL-1", "--budget", "10", "--budget", "20")]
    [InlineData("SAL-PL-1", "--budget", "10", "--more", "x")]
    [InlineData("SAL-TK-1", "--budget", "10")]
    [InlineData("SAL-PL-1a", "--budget", "10")]
    public async Task Approving_with_arguments_that_make_no_sense_says_how_and_touches_nothing(params string[] args)
    {
        var (code, said) = await Salon(["plan", "approve", .. args]);

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("salon plan approve SAL-PL-1 [--budget", said);
        Assert.False(Directory.Exists(Path.Combine(_repository.Root, "docs", "salon", "plan-runs")));
    }

    [Fact]
    public async Task A_repository_with_no_plans_folder_has_nothing_refused()
    {
        var (code, said) = await Salon("plan", "check");

        Assert.True(code == Program.Ok, said);
    }
}
