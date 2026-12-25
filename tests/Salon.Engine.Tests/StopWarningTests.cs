using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>What <c>salon decline</c> and <c>salon plan decline</c> do where they would stop a task that runs.</summary>
public class StopWarningTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    /// <summary>Ends nothing, and keeps what it was asked to end.</summary>
    private sealed class Ender : IProcessEnder
    {
        public List<TaskOwner> Asked { get; } = [];

        public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
        {
            Asked.Add(process);
            return [];
        }

        public bool Runs(TaskOwner process) => false;
    }

    private static Task<(int ExitCode, string Output)> Salon(CommandedRepo commanded, Ender ender, params string[] arguments) =>
        commanded.Salon(services => services.AddSingleton<IProcessEnder>(ender), arguments);

    /// <summary>Leaves the task as it was while its first step was under way, with this process written down as its driver.</summary>
    private static void LeaveRunning(SimulatedTestRepo repo, string taskId)
    {
        var folder = Path.Combine(repo.TasksDirectory, taskId);
        var log = Path.Combine(folder, "events.jsonl");
        var kept = repo.Events(taskId).TakeWhile(e => e is not StepStarted).Count() + 1;
        File.WriteAllText(log, string.Concat(File.ReadAllLines(log).Take(kept).Select(line => line + "\n")));
        File.WriteAllText(Path.Combine(folder, TaskLock.OwnerFile), $$"""{"processId":{{Environment.ProcessId}}}""");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_that_runs_is_stopped_and_declined_only_once_yes_is_given(bool withReason)
    {
        string[] reason = withReason ? ["--reason", "not wanted"] : [];
        using var commanded = new CommandedRepo();
        var (_, _, taskId) = await commanded.Start(SimulatedTestRepo.Script(CommandedRepo.Passing));
        LeaveRunning(commanded.Repo, taskId);
        var before = commanded.Repo.Events(taskId).Count;
        var step = Assert.IsType<StepStarted>(commanded.Repo.Events(taskId)[^1]).StepId;
        var ender = new Ender();

        var (warned, warning) = await Salon(commanded, ender, ["decline", taskId, .. reason]);

        Assert.Equal(Program.NotConfirmed, warned);
        Assert.Matches($"its step {step}, which started .+ ago", warning);
        Assert.Contains("--yes", warning);
        Assert.Empty(ender.Asked);
        Assert.Equal(before, commanded.Repo.Events(taskId).Count);

        var (exitCode, output) = await Salon(commanded, ender, ["decline", taskId, .. reason, "--yes"]);

        Assert.True(exitCode == Program.Escalated, output);
        Assert.Single(ender.Asked);
        Assert.Single(commanded.Repo.Events(taskId).OfType<GivenUp>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_plan_whose_task_runs_is_declined_only_once_yes_is_given_and_the_task_ends_with_it(bool approved)
    {
        using var commanded = new CommandedRepo();
        var repo = commanded.Repo;
        var plan = new Address("TST", "PL", 1);
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        if (approved)
        {
            PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        }

        // A task that passed would merge into an approved plan's branch, and the decline would have nothing to end.
        var script = SimulatedTestRepo.Script(SimulatedTestRepo.Failing);
        var options = new TaskOptions { TaskId = "t", ProviderName = "fake", ProviderOptions = new Dictionary<string, string> { ["script"] = commanded.Script(script) } };
        options = approved ? options with { Steps = ["TST-PL-1a"] } : options with { Builds = ["TST-PL-1a"] };
        await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Templates.Load("direct"), options);
        LeaveRunning(repo, "t");
        var before = repo.Events("t").Count;
        var ender = new Ender();
        bool Declined() => approved ? new PlanLog(repo.Root, plan).State().Declined is not null : !File.Exists(Path.Combine(repo.Root, Document));

        var (warned, warning) = await Salon(commanded, ender, "plan", "decline", "TST-PL-1");

        Assert.True(warned == Program.NotConfirmed, warning);
        Assert.Contains("its step ", warning);
        Assert.False(Declined());
        Assert.Empty(ender.Asked);
        Assert.Equal(before, repo.Events("t").Count);

        var (exitCode, output) = await Salon(commanded, ender, "plan", "decline", "TST-PL-1", "--yes");

        Assert.True(exitCode == Program.Ok, output);
        Assert.True(Declined());
        Assert.Single(repo.Events("t").OfType<GivenUp>());
    }
}
