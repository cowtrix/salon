using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers;

namespace Salon.Host.Tests;

public sealed class StepRefusalTests : IDisposable
{
    private readonly SimulatedDesk _world = new();

    public void Dispose() => _world.Dispose();

    private Task<(int ExitCode, string Output)> InStep(params string[] args) => InProcessSalon.RunAsync(
        _world.Repo.Root, _world.Home, _world.Repo.Source,
        salon => salon.AddSingleton<Variables>(new Variables(name => name == StepMark.Variable ? StepMark.Value : null)), args);

    private async Task Refused(string named, params string[] line)
    {
        var (exit, output) = await InStep(line);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal($"salon {named} is the person's to run, and this is inside a task's step: SALON_STEP is set.", output.Trim());
    }

    /// <summary>The line as it is, and with what says how it is to run in front.</summary>
    private async Task RefusedHoweverItIsToRun(string named, params string[] line)
    {
        await Refused(named, line);
        await Refused(named, ["--detached", .. line]);
        await Refused(named, ["--wait", .. line]);
    }

    [Fact]
    public async Task A_step_may_not_approve_at_a_tasks_gate()
    {
        // A task of documents needs no check, and so starts nothing.
        var direct = Templates.Load("direct");
        var workflow = _world.Outside("documents.json", SalonJson.Serialize(direct with
        {
            Steps = [.. direct.Steps.Where(s => s.Kind != StepKind.Check).Select(s => s.Id == "implement" ? s with { WriteScope = ["docs/notes/**"] } : s)],
        }));
        var script = _world.Outside("task-script.json", SimulatedTestRepo.Script(SimulatedTestRepo.Writes("docs/notes/ok.txt", "pass")).ToJson());
        var started = await _world.RunAsync("task", workflow, "--provider", "fake", "--script", script, "--task-id", "mine", "--wait");
        Assert.True(started.ExitCode == Program.Ok, started.Output);
        var log = Path.Combine(_world.Repo.TasksDirectory, "mine", "events.jsonl");
        var before = File.ReadAllText(log);

        await RefusedHoweverItIsToRun("decide", "decide", "mine", "approve");

        Assert.Equal(before, File.ReadAllText(log));
        var approved = await _world.RunAsync("decide", "mine", "approve", "--wait");
        Assert.True(approved.ExitCode == Program.Ok, approved.Output);
    }

    [Fact]
    public async Task A_step_may_not_approve_or_decide_a_plan()
    {
        _world.Repo.Write("docs/salon/plans/TST-PL-1-first.md", "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _world.Repo.Commit("A plan");
        var runs = Path.Combine(_world.Repo.Root, "docs", "salon", "plan-runs");

        await RefusedHoweverItIsToRun("plan approve", "plan", "approve", "TST-PL-1", "--budget", "1000000");

        Assert.False(Directory.Exists(runs));
        var approved = await _world.RunAsync("plan", "approve", "TST-PL-1", "--budget", "1000000");
        Assert.True(approved.ExitCode == Program.Ok, approved.Output);
        var log = Assert.Single(Directory.GetFiles(runs, "*.jsonl", SearchOption.AllDirectories));
        var before = File.ReadAllText(log);

        await RefusedHoweverItIsToRun("plan decide", "plan", "decide", "TST-PL-1", "approve");
        await RefusedHoweverItIsToRun("plan change", "plan", "change", "TST-PL-1", "approve", "1");

        Assert.Equal(before, File.ReadAllText(log));
    }

    [Theory]
    // A word nobody listed, as a command added later is.
    [InlineData("frobnicate", "frobnicate")]
    // It only shows, but brings the Specialist's record up to date as it does.
    [InlineData("specialist show", "specialist", "show", ".", "writer")]
    // The same, for a task that a Specialist delegated.
    [InlineData("explain", "explain", "no-such-task", "implement")]
    [InlineData("serve", "serve", "--port", "70000")]
    [InlineData("repos add", "repos", "add")]
    [InlineData("eval probes", "eval", "probes", "--provider", "fake", "--model", "model-a", "--budget", "1000")]
    [InlineData("eval tasks", "eval", "tasks", "--provider", "fake", "--budget", "1000")]
    [InlineData("eval pin", "eval", "pin", "20261205-120000")]
    public async Task What_is_not_listed_as_open_is_refused_inside_a_step(string named, params string[] line)
    {
        await Refused(named, line);

        Assert.False(Directory.Exists(Path.Combine(_world.Repo.Root, "evals")));
    }

    [Theory]
    [InlineData("validate", "direct")]
    [InlineData("status")]
    [InlineData("friction")]
    [InlineData("measure")]
    [InlineData("profile", "preview", "direct")]
    [InlineData("version")]
    [InlineData("plan", "check")]
    [InlineData("plan", "show", "TST-PL-1")]
    [InlineData("repos")]
    [InlineData("reach", "devices")]
    // What the look tool starts; a scene there is none of ends it at once.
    [InlineData("serve", "--mock", "no-such-scene")]
    public async Task What_only_reads_runs_inside_a_step(params string[] line)
    {
        var (_, output) = await InStep(line);

        Assert.DoesNotContain("the person's to run", output);
    }
}
