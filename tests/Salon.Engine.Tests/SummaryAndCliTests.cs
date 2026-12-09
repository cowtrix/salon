using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public class SummaryTests
{
    private static Workflow Reviewed => Templates.Load("reviewed");

    private static IReadOnlyList<TaskEvent> RecordedLog()
    {
        var at = new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "20261124-0900-reviewed", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/20261124-0900-reviewed", Budget = 1000 },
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
            new Escalated { StepId = "implement", Reason = "No loop to retry" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ];
        return [.. events.Select((e, i) => e with { Seq = i + 1, At = at.AddSeconds(i * 10) })];
    }

    [Fact]
    public void A_recorded_log_gives_the_approved_summary()
    {
        var approved = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "summary.md")).ReplaceLineEndings("\n");

        var actual = SummaryWriter.Write(RecordedLog(), Reviewed, new SalonConfig());
        if (actual != approved)
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "Approved", "summary.received.md"), actual);
        }

        Assert.Equal(approved, actual);
    }

    [Fact]
    public void A_step_total_leaves_out_input_read_from_the_providers_cache()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = "salon/r" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "1111111111", Model = "model-b" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, OutputTokens = 20, CachedInputTokens = 90 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "2222222222", Result = "done" },
        ];

        Assert.Contains("| 30 | 22222222", SummaryWriter.Write(events, Reviewed, new SalonConfig()));
    }

    /// <summary>Two finished attempts on two models, and one that never finished on a model no role level names.</summary>
    private static IReadOnlyList<TaskEvent> OnSeveralModels() =>
    [
        new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/r" },
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "1111111111", Model = "model-b" },
        new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 100, OutputTokens = 1 },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "2222222222", Result = "done" },
        new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "2222222222", Model = "model-a" },
        new UsageReported { StepId = "review", Attempt = 1, InputTokens = 200, OutputTokens = 10 },
        new StepFinished { StepId = "review", Attempt = 1, Succeeded = false, Result = "no" },
        new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "2222222222", Model = "model-z" },
        new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 7, OutputTokens = 0 },
        new UsageReported { StepId = "elsewhere", Attempt = 1, InputTokens = 3, OutputTokens = 0 },
    ];

    private static readonly SalonConfig Weighing = new()
    {
        Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b" },
        Weights = new Dictionary<string, double> { ["cheap"] = 0.05, ["strong"] = 2 },
    };

    [Fact]
    public void A_summary_gives_its_tokens_weighted_and_each_models_unweighted()
    {
        var summary = SummaryWriter.Write(OnSeveralModels(), Reviewed, Weighing);

        // 101 doubled, 210 at a twentieth, and 7 and 3 as they are: 222.5, rounded up once.
        Assert.Contains("\ntokens: 223\nby-model: =3, model-a=210, model-b=101, model-z=7\n", summary);
        Assert.Contains("| implement | 1 | model-b | passed: done | 202 |", summary);
        Assert.Contains("| review | 1 | model-a | failed: no | 11 |", summary);
        Assert.Equal(summary, SummaryWriter.Write(OnSeveralModels(), Reviewed, Weighing));
    }

    [Fact]
    public void A_summary_written_without_weights_leaves_its_tokens_unsaid_and_still_gives_each_models()
    {
        var summary = SummaryWriter.Write(OnSeveralModels(), Reviewed, null);

        Assert.Contains("\ntokens: \nby-model: =3, model-a=210, model-b=101, model-z=7\n", summary);
        Assert.Contains("| implement | 1 | model-b | passed: done |  | 22222222 |", summary);
        Assert.Contains("| review | 1 | model-a | failed: no |  |  |", summary);
    }

    [Theory]
    [InlineData(true, "=3, model-a=210, model-b=101, model-z=7")]
    [InlineData(false, "none")]
    public void What_a_summary_writes_of_its_models_is_read_back(bool used, string line)
    {
        IReadOnlyList<TaskEvent> log = used ? OnSeveralModels() : [OnSeveralModels()[0]];

        var summary = SummaryWriter.Write(log, Reviewed, Weighing);

        Assert.Contains($"\nby-model: {line}\n", summary);
        Assert.Equal(TaskState.Fold(log).TokensByModel.OrderBy(m => m.Key, StringComparer.Ordinal), SummaryWriter.ReadByModel(line)!.OrderBy(m => m.Key, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("many")]
    [InlineData("model-a")]
    [InlineData("model-a=")]
    [InlineData("model-a=-1")]
    [InlineData("model-a=1,")]
    [InlineData("model-a=1, model-a=2")]
    public void A_garbled_line_of_models_is_not_read(string line) => Assert.Null(SummaryWriter.ReadByModel(line));

    [Fact]
    public async Task A_tasks_summary_is_weighted_as_the_main_checkouts_salon_json_says_when_it_is_written()
    {
        using var repo = new SimulatedTestRepo();
        using var main = new TempFolder();
        var driver = repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { InputTokens = 100 })));
        Directory.CreateDirectory(Path.Combine(main.Path, "docs", "salon"));
        var config = SimulatedTestRepo.DefaultConfig;
        File.WriteAllText(Path.Combine(main.Path, SalonConfig.RelativePath), SalonJson.Serialize(config with { Weights = config.Models.Keys.ToDictionary(level => level, _ => 3.0) }));
        driver.Limit = new SpendingLimit(repo.Root, sourceControl: repo.Source) { MainRoot = main.Path };

        var result = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());

        var written = repo.Show(result.TaskBranch, Driver.RecordPath(result.TaskId, "summary.md"));
        Assert.Contains("\ntokens: 300\nby-model: model-b=100\n", written);
    }

    [Fact]
    public async Task A_task_ends_with_its_summary_while_salon_json_cannot_be_read()
    {
        using var repo = new SimulatedTestRepo();
        using var main = new TempFolder();
        var driver = repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { InputTokens = 100 })));
        Directory.CreateDirectory(Path.Combine(main.Path, "docs", "salon"));
        File.WriteAllText(Path.Combine(main.Path, SalonConfig.RelativePath), "{ not json");
        driver.Limit = new SpendingLimit(repo.Root, sourceControl: repo.Source) { MainRoot = main.Path };

        var result = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var written = repo.Show(result.TaskBranch, Driver.RecordPath(result.TaskId, "summary.md"));
        Assert.Contains("\ntokens: \nby-model: model-b=100\n", written);
    }

    [Fact]
    public void A_task_with_an_address_has_it_in_the_front_matter_right_after_the_task_line()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = "salon/r", Address = "SAL-TK-7" },
            new TaskFinished { Outcome = TaskOutcome.AwaitingGate },
        ];

        var lines = SummaryWriter.Write(events, Reviewed, new SalonConfig()).Split('\n');

        Assert.Equal(["---", "task: r", "address: SAL-TK-7", "workflow: direct"], lines.Take(4));
    }

    [Fact]
    public void A_task_without_an_address_has_no_address_line()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = "salon/r" },
            new TaskFinished { Outcome = TaskOutcome.AwaitingGate },
        ];

        var summary = SummaryWriter.Write(events, Reviewed, new SalonConfig());

        Assert.DoesNotContain("address:", summary);
        Assert.Equal(["---", "task: r", "workflow: direct"], summary.Split('\n').Take(3));
    }

    [Fact]
    public async Task A_started_tasks_written_summary_names_its_address()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).StartAsync(Templates.Load("direct"), new TaskOptions());

        var written = repo.Show(result.TaskBranch, Driver.RecordPath(result.TaskId, "summary.md"));
        Assert.Contains($"task: {result.TaskId}\naddress: TST-TK-1\nworkflow: direct", written.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void The_same_log_always_gives_the_same_summary()
    {
        Assert.Equal(SummaryWriter.Write(RecordedLog(), Reviewed, new SalonConfig()), SummaryWriter.Write(RecordedLog(), Reviewed, new SalonConfig()));
    }

    [Fact]
    public async Task A_task_writes_its_summary_from_its_own_log()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).StartAsync(Templates.Load("direct"), new TaskOptions());

        var written = repo.Show(result.TaskBranch, Driver.RecordPath(result.TaskId, "summary.md"));
        Assert.Equal(SummaryWriter.Write(repo.Events(result.TaskId), Templates.Load("direct"), SimulatedTestRepo.DefaultConfig, SimulatedTestRepo.DefaultConfig).Trim(), written);
        Assert.Contains("stopped: gate", written);
    }
}

[Trait("Tier", "process")]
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

    /// <summary>Runs salon, and waits for a command that drives a task until the task stops.</summary>
    private static (int ExitCode, string Output) Salon(TestRepo repo, params string[] arguments) =>
        Run(repo, arguments is ["task" or "resume" or "retry" or "decide" or "budget" or "answer", ..] ? [.. arguments, "--wait"] : arguments);

    private static (int ExitCode, string Output) Run(TestRepo repo, params string[] arguments)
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

    private static string TaskIdFrom(string output) =>
        output.Split('\n').First(l => l.StartsWith("task ", StringComparison.Ordinal)).Split(' ')[1].TrimEnd(':');

    [Fact]
    public void Validate_accepts_the_built_in_workflows()
    {
        using var repo = new TestRepo();

        Assert.Equal(0, Salon(repo, "validate", "direct").ExitCode);
        Assert.Equal(0, Salon(repo, "validate", "reviewed").ExitCode);
        Assert.Equal("valid", Salon(repo, "validate", "light").Output.Trim());
    }

    [Fact]
    public async Task Validate_warns_of_a_claim_the_machines_budget_could_never_grant_and_still_passes()
    {
        using var repo = new TestRepo(DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = "b", ["test"] = PassingTest },
            CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>> { ["test"] = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 } },
        });
        var home = Directory.CreateTempSubdirectory("salon-validate-home").FullName;
        File.WriteAllText(Path.Combine(home, MachineBudget.FileName), """{ "memoryMb": 1000, "cpus": 4 }""");
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = repo.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.ArgumentList.Add(CliPath());
        info.ArgumentList.Add("validate");
        info.ArgumentList.Add("direct");
        info.Environment["SALON_HOME"] = home;

        string output;
        string error;
        int exitCode;
        try
        {
            using var process = Process.Start(info)!;
            var errors = process.StandardError.ReadToEndAsync();
            output = await process.StandardOutput.ReadToEndAsync();
            error = await errors;
            await process.WaitForExitAsync();
            exitCode = process.ExitCode;
        }
        finally
        {
            Directory.Delete(home, recursive: true);
        }

        Assert.Equal(0, exitCode);
        Assert.Equal("valid", output.Trim());
        Assert.Contains("warning: The check 'test':", error);
        Assert.Contains("5000", error);
    }

    [Fact]
    public void An_invalid_workflow_exits_1_from_validate_and_from_task()
    {
        using var repo = new TestRepo();
        var direct = Templates.Load("direct");
        var path = Path.Combine(repo.Root, "no-gate.json");
        File.WriteAllText(path, SalonJson.Serialize(direct with { Steps = [.. direct.Steps.Take(3)] }));
        var script = WriteScript(repo, Script(Passing));

        var validate = Salon(repo, "validate", path);
        var task = Salon(repo, "task", path, "--provider", "fake", "--script", script);

        Assert.Equal(1, validate.ExitCode);
        Assert.Contains("SAL007", validate.Output);
        Assert.Equal(1, task.ExitCode);
        Assert.Contains("SAL007", task.Output);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public void A_task_to_the_gate_exits_0_and_decide_finishes_it()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script);
        var taskId = TaskIdFrom(task.Output);
        var resume = Salon(repo, "resume", taskId);
        var decide = Salon(repo, "decide", taskId, "approve");

        Assert.Equal(0, task.ExitCode);
        Assert.Contains("AwaitingGate", task.Output);
        Assert.Equal(0, resume.ExitCode);
        Assert.Contains("AwaitingGate", resume.Output);
        Assert.Equal(0, decide.ExitCode);
        Assert.Contains("Approved", decide.Output);
        Assert.Equal("pass", repo.Show(repo.Branch(taskId), "src/ok.txt"));
        // This build is of a git checkout, so it knows the commit it was built at.
        Assert.All(repo.Events(taskId).OfType<StepStarted>(), s => Assert.StartsWith("dev ", s.BuildVersion));
    }

    [Fact]
    public void A_question_of_a_planning_task_is_answered_by_its_number_and_the_step_that_asked_runs_again()
    {
        using var repo = new TestRepo();
        var workflow = Path.Combine(repo.Root, ".git", "plan.json");
        File.WriteAllText(workflow, SalonJson.Serialize(Templates.Load("direct") with { Id = Plans.Workflow }));
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        var script = WriteScript(repo, Script(Passing with { ToolCalls = [ask] }, Passing));
        var task = Salon(repo, "task", workflow, "--provider", "fake", "--script", script);
        var taskId = TaskIdFrom(task.Output);
        var number = repo.Events(taskId).OfType<QuestionAsked>().Single().Seq.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var refused = Salon(repo, "answer", taskId, "99", "Me.");
        var answered = Salon(repo, "answer", taskId, number, "The team.");
        var withdrawn = Salon(repo, "answer", taskId, number, "--withdraw");

        Assert.Equal(0, task.ExitCode);
        Assert.Contains("Running", task.Output);
        Assert.Equal(4, refused.ExitCode);
        Assert.Contains("no question 99", refused.Output);
        Assert.Equal(0, answered.ExitCode);
        Assert.Contains($"question {number}: replied to", answered.Output);
        Assert.Contains("AwaitingGate", answered.Output);
        Assert.Equal("The team.", Assert.Single(repo.Events(taskId).OfType<QuestionReplied>()).Text);
        Assert.Equal(4, withdrawn.ExitCode);
        Assert.Contains("is answered", withdrawn.Output);
    }

    [Fact]
    public void A_detached_answer_says_it_drives_the_task_only_when_the_last_question_that_blocks_is_answered()
    {
        using var repo = new TestRepo();
        var workflow = Path.Combine(repo.Root, ".git", "plan.json");
        File.WriteAllText(workflow, SalonJson.Serialize(Templates.Load("direct") with { Id = Plans.Workflow }));
        FakeToolCall Ask(string question) => new() { Tool = Questions.Ask, Select = [question, "", "Step b"] };
        var script = WriteScript(repo, Script(Passing with { ToolCalls = [Ask("Who?"), Ask("When?")] }, Passing));
        var taskId = TaskIdFrom(Salon(repo, "task", workflow, "--provider", "fake", "--script", script).Output);
        var numbers = repo.Events(taskId).OfType<QuestionAsked>().Select(q => q.Seq.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();

        var first = Salon(repo, "--detached", "answer", taskId, numbers[0], "Me.");
        var last = Salon(repo, "--detached", "answer", taskId, numbers[1], "--withdraw");

        Assert.Equal(0, first.ExitCode);
        Assert.DoesNotContain("driving ", first.Output);
        Assert.Contains($"driving {taskId}", last.Output);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(repo.Events(taskId)).Outcome);
    }

    [Fact]
    public void An_answer_to_a_task_another_process_holds_ends_saying_it_is_kept_and_the_next_holder_records_it_once()
    {
        using var repo = new TestRepo();
        var workflow = Path.Combine(repo.Root, ".git", "plan.json");
        File.WriteAllText(workflow, SalonJson.Serialize(Templates.Load("direct") with { Id = Plans.Workflow }));
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        var script = WriteScript(repo, Script(Passing with { ToolCalls = [ask] }, Passing));
        var taskId = TaskIdFrom(Salon(repo, "task", workflow, "--provider", "fake", "--script", script).Output);
        var number = repo.Events(taskId).OfType<QuestionAsked>().Single().Seq.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var directory = Path.Combine(Driver.TasksDirectory(repo.Root), taskId);

        using (TaskLock.Take(directory, taskId))
        {
            var kept = Salon(repo, "--detached", "answer", taskId, number, "Me.");
            var second = Salon(repo, "answer", taskId, number, "--withdraw");

            Assert.Equal(0, kept.ExitCode);
            Assert.Contains("Kept, and not yet recorded.", kept.Output);
            Assert.Equal(4, second.ExitCode);
            Assert.Empty(repo.Events(taskId).OfType<QuestionMove>());
        }

        Salon(repo, "resume", taskId);

        Assert.Equal("Me.", Assert.Single(repo.Events(taskId).OfType<QuestionReplied>()).Text);
    }

    [Fact]
    public void The_usage_lists_every_move_of_the_human()
    {
        using var repo = new TestRepo();

        var shown = Salon(repo, "decide", "r", "maybe");

        Assert.Equal(1, shown.ExitCode);
        Assert.Contains("salon decide <task-id> revise --reason <text> [--to <step>]", shown.Output);
        Assert.Contains("salon retry <task-id> [--note <text>]", shown.Output);
        Assert.Contains("salon budget <task-id> <weighted tokens>", shown.Output);
        Assert.Contains("salon update <task-id>", shown.Output);
        Assert.Contains("salon abandon <task-id> [--reason <text>]", shown.Output);
        Assert.Contains("salon answer <task-id> <question> --option <letter> [<text>]", shown.Output);
    }

    [Fact]
    public void An_escalated_task_is_brought_up_to_date_by_its_id_and_a_second_asking_is_refused()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Failing));
        var taskId = TaskIdFrom(Salon(repo, "task", "reviewed", "--provider", "fake", "--script", script).Output);
        repo.Write("src/since.txt", "since\n");
        repo.Commit("Since the task started");

        var updated = Salon(repo, "update", taskId);
        var again = Salon(repo, "update", taskId);

        Assert.Equal(0, updated.ExitCode);
        Assert.Contains($"task {taskId}: brought up to date", updated.Output);
        Assert.Single(repo.Events(taskId).OfType<BroughtUpToDate>());
        Assert.Equal(4, again.ExitCode);
        Assert.Contains("already", again.Output);
    }

    [Fact]
    public void An_escalated_task_is_tried_again_with_a_note_and_then_given_up()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Failing));
        var taskId = TaskIdFrom(Salon(repo, "task", "reviewed", "--provider", "fake", "--script", script).Output);

        var retried = Salon(repo, "retry", taskId, "--note", "use the other way");
        var plain = Salon(repo, "retry", taskId);
        var gaveUp = Salon(repo, "abandon", taskId, "--reason", "not worth it");
        var again = Salon(repo, "abandon", taskId);

        Assert.Equal(2, retried.ExitCode);
        Assert.Contains("Escalated", retried.Output);
        Assert.Equal(2, plain.ExitCode);
        Assert.Equal(2, gaveUp.ExitCode);
        Assert.Contains("summary ", gaveUp.Output);
        var events = repo.Events(taskId);
        Assert.Equal(["use the other way", ""], events.OfType<Retried>().Select(r => r.Note));
        Assert.Equal("not worth it", Assert.Single(events.OfType<GivenUp>()).Reason);
        Assert.Single(events.OfType<TaskFinished>());
        Assert.Equal(4, again.ExitCode);
        Assert.Contains("does not wait on anyone", again.Output);
        Assert.Single(repo.Events(taskId).OfType<GivenUp>());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("")]
    [InlineData("99999999999999999999")]
    public void Tokens_that_are_not_a_number_are_a_usage_error_and_change_nothing(string tokens)
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing with { InputTokens = 500 }));
        var taskId = TaskIdFrom(Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--budget", "100").Output);
        var before = repo.Events(taskId).Count;

        var raised = Salon(repo, "budget", taskId, tokens);

        Assert.Equal(1, raised.ExitCode);
        Assert.Contains("salon budget <task-id> <weighted tokens>", raised.Output);
        Assert.Equal(before, repo.Events(taskId).Count);
    }

    [Fact]
    public void A_budget_is_raised_only_by_enough_and_then_the_task_goes_on()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing with { InputTokens = 500 }));
        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--budget", "100");
        var taskId = TaskIdFrom(task.Output);

        var zero = Salon(repo, "budget", taskId, "0");
        var negative = Salon(repo, "budget", taskId, "-5");
        var small = Salon(repo, "budget", taskId, "100");
        var enough = Salon(repo, "budget", taskId, "1000");

        Assert.Equal(3, task.ExitCode);
        Assert.Equal([4, 4, 4], [zero.ExitCode, negative.ExitCode, small.ExitCode]);
        Assert.Contains("Raise it by more than 400", small.Output);
        Assert.Equal(0, enough.ExitCode);
        Assert.Contains("AwaitingGate", enough.Output);
        Assert.Equal(1000, Assert.Single(repo.Events(taskId).OfType<BudgetRaised>()).Tokens);
    }

    [Fact]
    public void A_gate_sends_the_work_back_with_a_reason_and_may_be_told_where_to()
    {
        using var repo = new TestRepo();
        var direct = Templates.Load("direct");
        var path = Path.Combine(repo.Root, "late.json");
        File.WriteAllText(path, SalonJson.Serialize(direct with { Id = "late", Steps = [.. direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, direct.Steps[3]] }));
        var script = WriteScript(repo, Script(Passing));
        var taskId = TaskIdFrom(Salon(repo, "task", path, "--provider", "fake", "--script", script).Output);

        var noReason = Salon(repo, "decide", taskId, "revise");
        var emptyReason = Salon(repo, "decide", taskId, "revise", "--reason", "  ");
        var nowhere = Salon(repo, "decide", taskId, "revise", "--reason", "x", "--to", "nowhere");
        var sent = Salon(repo, "decide", taskId, "revise", "--reason", "smaller please", "--to", "implement");

        Assert.Equal(1, noReason.ExitCode);
        Assert.Equal(4, emptyReason.ExitCode);
        Assert.Equal(4, nowhere.ExitCode);
        Assert.Contains("'nowhere'", nowhere.Output);
        Assert.Equal(0, sent.ExitCode);
        Assert.Contains("AwaitingGate", sent.Output);
        var back = Assert.Single(repo.Events(taskId).OfType<GateSentBack>());
        Assert.Equal(("mid", "implement", "smaller please"), (back.StepId, back.BackTo, back.Note));
    }

    [Fact]
    public void An_escalated_task_exits_2()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Failing));

        var task = Salon(repo, "task", "reviewed", "--provider", "fake", "--script", script);

        Assert.Equal(2, task.ExitCode);
        Assert.Contains("Escalated", task.Output);
    }

    [Fact]
    public void A_task_past_its_budget_exits_3()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing with { InputTokens = 500 }));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--budget", "100");

        Assert.Equal(3, task.ExitCode);
        Assert.Contains("BudgetExceeded", task.Output);
    }

    [Theory]
    [InlineData("--budget", "abc")]
    [InlineData("--budget", "-5")]
    [InlineData("--budjet", "100")]
    public void A_bad_flag_exits_1_and_starts_nothing(string flag, string value)
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, flag, value);

        Assert.Equal(1, task.ExitCode);
        Assert.DoesNotContain("   at ", task.Output);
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

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script);

        Assert.Equal(4, task.ExitCode);
        Assert.DoesNotContain("   at ", task.Output);
    }

    [Fact]
    public void A_missing_configuration_exits_4()
    {
        using var repo = new TestRepo();
        File.Delete(Path.Combine(repo.Root, SalonConfig.RelativePath));
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script);

        Assert.Equal(4, task.ExitCode);
        Assert.Contains("salon.json", task.Output);
    }

    [Fact]
    public void A_task_waiting_at_its_gate_leaves_nothing_visible_to_git()
    {
        using var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script);
        var taskId = TaskIdFrom(task.Output);

        var directory = Path.Combine(repo.TasksDirectory, taskId);
        Assert.True(File.Exists(Path.Combine(directory, "workflow.json")));
        Assert.True(File.Exists(Path.Combine(directory, "events.jsonl")));
        Assert.False(File.Exists(Path.Combine(directory, "summary.md")));
        Assert.Empty(repo.StatusBesidesCatalogue());
        Assert.Contains($"summary git show {repo.Branch(taskId)}:docs/salon/tasks/{taskId}/summary.md", task.Output);
    }

    [Fact]
    public void A_description_given_on_the_command_line_is_recorded_and_quoted_in_the_summary()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--description", "Add the greeting.");
        var taskId = TaskIdFrom(task.Output);

        Assert.Equal(0, task.ExitCode);
        Assert.Equal("Add the greeting.", repo.Events(taskId).OfType<TaskStarted>().Single().Description);
        Assert.Contains("> Add the greeting.", repo.Show(repo.Branch(taskId), Driver.RecordPath(taskId, "summary.md")));
    }

    [Fact]
    public void A_description_can_be_read_from_a_file()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));
        var description = Path.Combine(repo.Root, ".git", "description.md");
        File.WriteAllText(description, "Add the greeting.\n\nKeep it short.\n");

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--description-file", description);

        Assert.Equal(0, task.ExitCode);
        Assert.Equal("Add the greeting.\n\nKeep it short.", repo.Events(TaskIdFrom(task.Output)).OfType<TaskStarted>().Single().Description);
    }

    [Fact]
    public void Giving_the_description_twice_is_refused()
    {
        using var repo = new TestRepo();
        var script = WriteScript(repo, Script(Passing));

        var task = Salon(repo, "task", "direct", "--provider", "fake", "--script", script, "--description", "a", "--description-file", script);

        Assert.Equal(1, task.ExitCode);
        Assert.Contains("not both", task.Output);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public void Only_the_fake_provider_runs_without_a_description()
    {
        using var repo = new TestRepo();

        var task = Salon(repo, "task", "direct", "--provider", "claude-code");

        Assert.Equal(1, task.ExitCode);
        Assert.Contains("needs a description", task.Output);
        Assert.Empty(repo.SalonBranches());
    }

    private static string StubPath()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var tests = output.Parent!.Parent!.Parent!.Parent!.FullName;
        var name = OperatingSystem.IsWindows() ? "stub-claude.exe" : "stub-claude";
        return Path.Combine(tests, "StubClaude", "bin", output.Parent.Name, output.Name, name);
    }

    /// <summary>The stub chooses what to do from a marker in the prompt, so the marker goes in a step's role.</summary>
    private static string WriteWorkflow(TestRepo repo, string template, string stepId, string marker)
    {
        var workflow = Templates.Load(template);
        workflow = workflow with
        {
            Steps = [.. workflow.Steps.Select(s => s.Id == stepId ? s with { Role = $"{s.Role}\n[stub:{marker}]" } : s)],
        };
        var path = Path.Combine(repo.Root, ".git", "workflow.json");
        File.WriteAllText(path, SalonJson.Serialize(workflow));
        return path;
    }

    [Fact]
    public void The_claude_code_provider_takes_a_reviewed_task_through_a_failed_review_and_a_retry_to_the_gate()
    {
        using var repo = new TestRepo();
        var workflow = WriteWorkflow(repo, "reviewed", "review", "review");

        var task = Salon(repo, "task", workflow, "--provider", "claude-code", "--claude-path", StubPath(), "--description", "Make it pass.");
        var taskId = TaskIdFrom(task.Output);
        var events = repo.Events(taskId);

        Assert.Equal(0, task.ExitCode);
        Assert.Contains("AwaitingGate", task.Output);
        Assert.Equal(
            [("implement", 1, true), ("check", 1, true), ("review", 1, false), ("implement", 2, true), ("check", 2, true), ("review", 2, true)],
            events.OfType<StepFinished>().Select(f => (f.StepId, f.Attempt, f.Succeeded)));
        Assert.Equal("- src/ok.txt must say v2", events.OfType<StepFinished>().First(f => f.StepId == "review").Result);
        Assert.Equal("review", Assert.Single(events.OfType<LoopIteration>()).From);
        Assert.Equal("pass v2", repo.Show(repo.Branch(taskId), "src/ok.txt"));
        Assert.Equal(4 * 65, events.OfType<UsageReported>().Sum(u => u.InputTokens + u.OutputTokens));
        Assert.Empty(repo.Events(taskId).OfType<ScopeViolation>());
    }

    [Fact]
    public void A_harness_reaches_the_tools_while_the_command_runs_and_nothing_listens_afterwards()
    {
        using var repo = new TestRepo();
        var workflow = WriteWorkflow(repo, "direct", "implement", "usetools");

        var task = Salon(repo, "task", workflow, "--provider", "claude-code", "--claude-path", StubPath(), "--description", "Make it pass.");
        var events = repo.Events(TaskIdFrom(task.Output));

        var started = Assert.Single(events.OfType<ToolCallStarted>());
        var finished = Assert.Single(events.OfType<ToolCallFinished>());
        Assert.Equal(("implement", "test", started.Seq, 0), (started.StepId, started.Tool, finished.Call, finished.ExitCode));
        var said = events.OfType<AgentOutput>().Single(o => o.Text.StartsWith("endpoint ", StringComparison.Ordinal)).Text;
        Assert.Contains("status 200", said);
        Assert.Contains("test exited with code 0", said);
        Assert.DoesNotContain(events.OfType<AgentOutput>(), o => o.Kind == "toolCall" && o.Text.Contains("mcp__salon__"));

        var url = new Uri(said.Split(' ')[1]);
        Assert.Equal("127.0.0.1", url.Host);
        using var socket = new System.Net.Sockets.TcpClient();
        Assert.ThrowsAny<System.Net.Sockets.SocketException>(() => socket.Connect(url.Host, url.Port));
    }

    [Fact]
    public void Resume_and_decide_rebuild_the_claude_code_provider_from_the_task()
    {
        using var repo = new TestRepo();
        var workflow = WriteWorkflow(repo, "reviewed", "review", "review");

        var task = Salon(repo, "task", workflow, "--provider", "claude-code", "--claude-path", StubPath(), "--description", "Make it pass.");
        var taskId = TaskIdFrom(task.Output);
        var info = Driver.ReadTaskInfo(repo.Root, taskId);
        var resume = Salon(repo, "resume", taskId);
        var decide = Salon(repo, "decide", taskId, "approve");

        Assert.Equal("claude-code", info.ProviderName);
        Assert.Equal(StubPath(), info.ProviderOptions["claude-path"]);
        Assert.Equal(0, resume.ExitCode);
        Assert.Contains("AwaitingGate", resume.Output);
        Assert.Equal(0, decide.ExitCode);
        Assert.Contains("Approved", decide.Output);
    }

    [Fact]
    public void A_step_that_ends_without_a_usable_result_commits_nothing()
    {
        using var repo = new TestRepo();
        var workflow = WriteWorkflow(repo, "direct", "implement", "writethenstop");

        var task = Salon(repo, "task", workflow, "--provider", "claude-code", "--claude-path", StubPath(), "--description", "Make it pass.");
        var taskId = TaskIdFrom(task.Output);

        Assert.Equal(2, task.ExitCode);
        Assert.Equal("claude ended without a result (exit code 0).", repo.Events(taskId).OfType<StepFinished>().Single().Result);
        Assert.Equal("0", repo.Git("rev-list", "--count", $"main..{repo.Branch(taskId)}"));
    }

    [Fact]
    public void A_claude_executable_that_does_not_exist_fails_the_step_and_says_why()
    {
        using var repo = new TestRepo();

        var task = Salon(repo, "task", "direct", "--provider", "claude-code", "--claude-path", Path.Combine(repo.Root, "no-such-claude"), "--description", "x");

        Assert.Equal(2, task.ExitCode);
        Assert.Contains("the provider failed", repo.Events(TaskIdFrom(task.Output)).OfType<StepFinished>().Single().Result);
    }

    /// <summary>Runs the real claude executable, which costs money, so it returns at once unless SALON_LIVE is set.</summary>
    [Fact]
    public void A_real_agent_uses_the_test_tool_to_see_a_failure_and_then_a_pass()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SALON_LIVE")))
        {
            return;
        }

        var check = OperatingSystem.IsWindows() ? "findstr /c:hello src\\greeting.txt" : "grep -q hello src/greeting.txt";
        using var repo = new TestRepo(new SalonConfig
        {
            Models = new Dictionary<string, string> { ["strong"] = "claude-haiku-5-5", ["verifier"] = "claude-sonnet-5-5" },
            Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = check },
            StepTimeoutMinutes = 10,
        });
        repo.Write("src/greeting.txt", "goodbye\n");
        repo.Commit("a greeting the test check rejects");

        var task = Salon(repo, "task", "reviewed", "--provider", "claude-code", "--description",
            "The project's test passes only when src/greeting.txt contains the word hello. First run the test tool and see it fail. "
            + "Then make the test pass, and run the test tool again to confirm before you finish.");
        var taskId = TaskIdFrom(task.Output);
        var events = repo.Events(taskId);

        var said = string.Join("\n", events.Where(e => e is StepFinished or ToolCallFinished or ToolCallRefused).Select(e => SalonJson.SerializeEvent(e)));
        Assert.True(task.ExitCode == 0, task.Output + said);
        Assert.Contains("AwaitingGate", task.Output);
        var calls = events.OfType<ToolCallFinished>().Where(c => c.StepId == "implement").ToList();
        var failed = calls.FindIndex(c => c.End == ToolCallFinished.Completed && c.ExitCode != 0);
        var passed = calls.FindLastIndex(c => c.End == ToolCallFinished.Completed && c.ExitCode == 0);
        Assert.True(failed >= 0 && passed > failed, said);
        Assert.Equal(["test"], events.OfType<ToolCallStarted>().Where(c => c.StepId == "implement").Select(c => c.Tool).Distinct());
        Assert.DoesNotContain(events.OfType<AgentOutput>(), o => o.Kind == "toolCall" && o.Text.StartsWith("Bash", StringComparison.Ordinal));
        Assert.Contains("hello", repo.Show(repo.Branch(taskId), "src/greeting.txt"));
    }

    /// <summary>Runs the real claude executable, which costs money, so it returns at once unless SALON_LIVE is set.</summary>
    [Fact]
    public void A_real_agent_takes_a_reviewed_task_from_a_failing_check_to_the_gate()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SALON_LIVE")))
        {
            return;
        }

        var check = OperatingSystem.IsWindows() ? "findstr /c:hello src\\greeting.txt" : "grep -q hello src/greeting.txt";
        using var repo = new TestRepo(new SalonConfig
        {
            Models = new Dictionary<string, string> { ["strong"] = "claude-haiku-5-5", ["verifier"] = "claude-sonnet-5-5" },
            Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = check },
            StepTimeoutMinutes = 10,
        });
        repo.Write("src/greeting.txt", "goodbye\n");
        repo.Commit("a greeting the test check rejects");
        Assert.NotEqual(0, repo.TryGit("grep", "--quiet", "hello", "--", "src/greeting.txt").ExitCode);

        var task = Salon(repo, "task", "reviewed", "--provider", "claude-code", "--description",
            "The test check passes only when src/greeting.txt contains the word hello. Make the test pass.");
        var taskId = TaskIdFrom(task.Output);
        var events = repo.Events(taskId);

        Assert.True(task.ExitCode == 0, task.Output + string.Join("\n", events.OfType<StepFinished>().Select(f => $"{f.StepId} {f.Attempt} {f.Succeeded}: {f.Result}")));
        Assert.Contains("AwaitingGate", task.Output);
        Assert.Contains("hello", repo.Show(repo.Branch(taskId), "src/greeting.txt"));
        Assert.Equal(0, events.OfType<CheckResult>().Last(c => c.Name == "test").ExitCode);
        Assert.True(events.OfType<StepFinished>().Last(f => f.StepId == "review").Succeeded);
        Assert.True(events.OfType<UsageReported>().Sum(u => u.InputTokens + u.OutputTokens) > 0);
    }
}
