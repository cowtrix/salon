using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public class SummaryTests
{
    private static IReadOnlyList<RunEvent> RecordedLog()
    {
        var at = new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);
        RunEvent[] events =
        [
            new RunStarted { RunId = "20261124-0900-reviewed", WorkflowId = "reviewed", BaseCommit = "1111111111", RunBranch = "salon/20261124-0900-reviewed", Budget = 1000 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "1111111111", Model = "model-b" },
            new FileChanged { StepId = "implement", Attempt = 1, Path = "src/ok.txt" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, OutputTokens = 20 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "2222222222", Result = "wrote | the file" },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "2222222222" },
            new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 0 },
            new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = 1, Output = "1 failed" },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "check failed: test" },
            new LoopIteration { From = "check", BackTo = "implement", Count = 1 },
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "2222222222", Model = "model-b" },
            new FileChanged { StepId = "implement", Attempt = 2, Path = "notes.txt" },
            new ScopeViolation { StepId = "implement", Attempt = 2, Paths = ["notes.txt"] },
            new StepFinished { StepId = "implement", Attempt = 2, Succeeded = false, Result = "scope violation: notes.txt" },
            new Escalated { StepId = "implement", Reason = "Step 'implement' failed and has no loop." },
            new RunFinished { Outcome = RunOutcome.Escalated },
        ];
        return [.. events.Select((e, i) => e with { Seq = i + 1, At = at.AddSeconds(i * 10) })];
    }

    [Fact]
    public void A_recorded_log_gives_the_approved_summary()
    {
        var approved = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "summary.md")).ReplaceLineEndings("\n");

        var actual = SummaryWriter.Write(RecordedLog());
        if (actual != approved)
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "summary.received.md"), actual);
        }

        Assert.Equal(approved, actual);
    }

    [Fact]
    public void The_same_log_always_gives_the_same_summary()
    {
        Assert.Equal(SummaryWriter.Write(RecordedLog()), SummaryWriter.Write(RecordedLog()));
    }

    [Fact]
    public async Task A_run_writes_its_summary_from_its_own_log()
    {
        using var repo = new TestRepo();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new RunOptions());

        var written = File.ReadAllText(Path.Combine(result.RunDirectory, "summary.md"));
        Assert.Equal(SummaryWriter.Write(repo.Events(result.RunId)), written);
        Assert.Contains("outcome: AwaitingGate", written);
    }
}

public class CliTests
{
    private static string CliPath()
    {
        var beside = Path.Combine(AppContext.BaseDirectory, "salon.dll");
        if (File.Exists(Path.ChangeExtension(beside, ".runtimeconfig.json")))
        {
            return beside;
        }

        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var configuration = output.Parent!.Name;
        var root = output.Parent.Parent!.Parent!.Parent!.Parent!.FullName;
        return Path.Combine(root, "src", "Salon.Cli", "bin", configuration, output.Name, "salon.dll");
    }

    private static (int ExitCode, string Output) Salon(TestRepo repo, params string[] arguments)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        info.ArgumentList.Add(CliPath());
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    private static string WriteScript(TestRepo repo, FakeScript script)
    {
        var path = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(path, script.ToJson());
        return path;
    }

    private static string RunIdFrom(string output) =>
        output.Split('\n').First(l => l.StartsWith("run ", StringComparison.Ordinal)).Split(' ')[1].TrimEnd(':');

    [Fact]
    public void Validate_accepts_the_built_in_workflows()
    {
        using var repo = new TestRepo();

        Assert.Equal(0, Salon(repo, "validate", "direct").ExitCode);
        Assert.Equal(0, Salon(repo, "validate", "reviewed").ExitCode);
    }

    [Fact]
    public void An_invalid_workflow_exits_1_from_validate_and_from_run()
    {
        using var repo = new TestRepo();
        var direct = Templates.Load("direct");
        var path = Path.Combine(repo.Root, "no-gate.json");
        File.WriteAllText(path, SalonJson.Serialize(direct with { Steps = [.. direct.Steps.Take(3)] }));
        var script = WriteScript(repo, Script(Passing));

        var validate = Salon(repo, "validate", path);
        var run = Salon(repo, "run", path, "--provider", "fake", "--script", script);

        Assert.Equal(1, validate.ExitCode);
        Assert.Contains("SAL007", validate.Output);
        Assert.Equal(1, run.ExitCode);
        Assert.Contains("SAL007", run.Output);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public void A_run_to_the_gate_exits_0_and_decide_finishes_it()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script);
        var runId = RunIdFrom(run.Output);
        var resume = Salon(repo, "resume", runId);
        var decide = Salon(repo, "decide", runId, "approve");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("AwaitingGate", run.Output);
        Assert.Equal(0, resume.ExitCode);
        Assert.Contains("AwaitingGate", resume.Output);
        Assert.Equal(0, decide.ExitCode);
        Assert.Contains("Approved", decide.Output);
        Assert.Equal("pass", repo.Show($"salon/{runId}", "src/ok.txt"));
    }

    [Fact]
    public void An_escalated_run_exits_2()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Failing));

        var run = Salon(repo, "run", "reviewed", "--provider", "fake", "--script", script);

        Assert.Equal(2, run.ExitCode);
        Assert.Contains("Escalated", run.Output);
    }

    [Fact]
    public void A_run_past_its_budget_exits_3()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing with { InputTokens = 500 }));

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script, "--budget", "100");

        Assert.Equal(3, run.ExitCode);
        Assert.Contains("BudgetExceeded", run.Output);
    }

    [Theory]
    [InlineData("--budget", "abc")]
    [InlineData("--budget", "-5")]
    [InlineData("--budjet", "100")]
    public void A_bad_flag_exits_1_and_starts_nothing(string flag, string value)
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script, flag, value);

        Assert.Equal(1, run.ExitCode);
        Assert.DoesNotContain("   at ", run.Output);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public void A_workflow_file_with_a_null_list_exits_1_without_a_stack_trace()
    {
        using var repo = new TestRepo();
        var path = Path.Combine(repo.Root, "null.json");
        File.WriteAllText(path, """{ "id": "w", "steps": [ { "id": "a", "kind": "Author", "writeScope": null } ] }""");

        var validate = Salon(repo, "validate", path);

        Assert.Equal(1, validate.ExitCode);
        Assert.DoesNotContain("   at ", validate.Output);
    }

    [Fact]
    public void A_broken_script_file_exits_4_not_1()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));
        File.WriteAllText(script, "{ not json");

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script);

        Assert.Equal(4, run.ExitCode);
        Assert.DoesNotContain("   at ", run.Output);
    }

    [Fact]
    public void A_missing_configuration_exits_4()
    {
        using var repo = new TestRepo();
        File.Delete(Path.Combine(repo.Root, SalonConfig.RelativePath));
        var script = WriteScript(repo, Script(Passing));

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script);

        Assert.Equal(4, run.ExitCode);
        Assert.Contains("salon.json", run.Output);
    }

    [Fact]
    public void Only_the_summary_of_a_run_is_visible_to_git()
    {
        using var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        var script = WriteScript(repo, Script(Passing));

        var run = Salon(repo, "run", "direct", "--provider", "fake", "--script", script);
        var runId = RunIdFrom(run.Output);

        var directory = Path.Combine(repo.RunsDirectory, runId);
        Assert.True(File.Exists(Path.Combine(directory, "workflow.json")));
        Assert.True(File.Exists(Path.Combine(directory, "events.jsonl")));
        Assert.True(File.Exists(Path.Combine(directory, "summary.md")));
        Assert.Equal([$"?? docs/salon/runs/{runId}/summary.md"], repo.Status());
    }
}
