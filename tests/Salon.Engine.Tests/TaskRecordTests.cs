using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>An ended task has a record beside its log, which reads as the log does and goes when the log is written to.</summary>
public class TaskRecordTests
{
    private static readonly JsonSerializerOptions Everything = new() { IncludeFields = true, Converters = { new AsItsOwnType() } };

    private const string Checked = "table-test";
    private const string Called = "table-tool";
    private const string Passed = "Passed!  - Failed: 0, Passed: 4, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";
    private const string Failed = "  Failed A.T [1 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private static Workflow Direct => Templates.Load("direct");

    private static Workflow Reviewed => Templates.Load("reviewed");

    private static SalonConfig ReadingTests => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = Checked },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        Tools = new ToolsConfig { Test = new ToolCommand { Command = Called } },
    };

    private static SimulatedTestRepo RepoWithIgnoreRules(SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        // The simulation reads only the top .gitignore and has no negation: the run state docs/salon/.gitignore ignores,
        // named file by file, with the summary and the outcome left out as that file leaves them.
        repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/record.json\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/replies.jsonl\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        repo.Commit("ignore run state");
        return repo;
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(SimulatedTestRepo repo)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass", tokens: 1000))));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static TaskRecords Records(SimulatedTestRepo repo) => TestEngine.Of<TaskRecordsFactory>(repo.Source).For(repo.Root);

    private static string LogOf(TaskResult task) => Path.Combine(task.TaskDirectory, "events.jsonl");

    private static string RecordOf(TaskResult task) => Path.Combine(task.TaskDirectory, TaskRecords.FileName);

    [Theory]
    [InlineData("merged")]
    [InlineData("approved with no merge")]
    [InlineData("rejected at its gate")]
    [InlineData("given up at its gate")]
    [InlineData("given up where it escalated")]
    [InlineData("given up with a merge waiting")]
    [InlineData("merged after its merge was reopened")]
    [InlineData("with tests run by a call and a check")]
    [InlineData("with a question and a fork replied to")]
    public async Task The_record_of_an_ended_task_says_what_its_log_says(string ended)
    {
        using var repo = RepoWithIgnoreRules(ended == "with tests run by a call and a check" ? ReadingTests : null);
        var workflow = Direct;
        TaskResult task;
        if (ended == "merged after its merge was reopened")
        {
            workflow = Reviewed;
            var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
            task = await driver.StartAsync(workflow, new TaskOptions());
            repo.DetachHead();
            await driver.DecideAsync(task.TaskId, approve: true);
            repo.CheckOutBranch("main");
            repo.Write("src/ok.txt", "pass, their way\n");
            repo.CommitPath("src/ok.txt", "the other ok.txt");
            Assert.False(File.Exists(RecordOf(task)));

            var merged = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways")))).ResumeAsync(task.TaskId);

            Assert.True(merged.Merge!.Done);
            Assert.Single(repo.Events(task.TaskId).OfType<MergeReopened>());
        }
        else if (ended == "with tests run by a call and a check")
        {
            workflow = Reviewed;
            var commands = new TableCommandRunner().Answers(Checked, 0, Passed).Answers(Called, 1, Failed);
            var driver = repo.DriverWithChecks(
                new FakeProvider(Script(Passing with { ToolCalls = [new FakeToolCall { Tool = "test" }] })), new SimulatedChecks(commands));
            task = await driver.StartAsync(workflow, new TaskOptions());
            await driver.DecideAsync(task.TaskId, approve: true);
        }
        else if (ended == "with a question and a fork replied to")
        {
            workflow = Direct with { Id = Plans.Workflow };
            const string options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";
            var asking = Passing with
            {
                ToolCalls =
                [
                    new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] },
                    new FakeToolCall { Tool = Questions.Choose, Select = ["Which", options, "a", "smaller", ""] },
                ],
            };
            var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [asking, Passing] } });
            task = await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions());
            var asked = repo.Events(task.TaskId).OfType<QuestionAsked>().Single().Seq;
            var fork = repo.Events(task.TaskId).OfType<ChoicesOffered>().Single().Seq;
            await repo.DriverWithChecks(provider).AnswerAsync(task.TaskId, asked, "The team.");
            await repo.DriverWithChecks(provider).AnswerAsync(task.TaskId, fork, "", option: "b");
            await repo.DriverWithChecks(provider).DecideAsync(task.TaskId, approve: false);
        }
        else if (ended == "given up where it escalated")
        {
            workflow = Reviewed;
            var failing = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
            task = await failing.StartAsync(workflow, new TaskOptions());
            await failing.GiveUpAsync(task.TaskId, "not wanted");
        }
        else
        {
            (var driver, task) = await AtGate(repo);
            Assert.False(File.Exists(RecordOf(task)));
            switch (ended)
            {
                case "merged":
                    await driver.DecideAsync(task.TaskId, approve: true);
                    break;
                case "approved with no merge":
                    await driver.DecideAsync(task.TaskId, approve: true);
                    var merged = repo.Events(task.TaskId).ToList().FindIndex(e => e is Merged);
                    File.WriteAllLines(LogOf(task), File.ReadAllLines(LogOf(task)).Where((_, line) => line != merged));
                    File.Delete(RecordOf(task));
                    Assert.NotNull(Records(repo).Read(task.TaskId));
                    break;
                case "rejected at its gate":
                    await driver.DecideAsync(task.TaskId, approve: false);
                    break;
                case "given up at its gate":
                    await driver.GiveUpAsync(task.TaskId, "not wanted");
                    break;
                default:
                    repo.DetachHead();
                    await driver.DecideAsync(task.TaskId, approve: true);
                    repo.CheckOutBranch("main");
                    Assert.False(File.Exists(RecordOf(task)));
                    await driver.GiveUpAsync(task.TaskId, "not wanted");
                    break;
            }
        }

        Assert.True(File.Exists(RecordOf(task)));
        var weights = ConfigLoader.Load(repo.Root);
        var events = repo.Events(task.TaskId);
        var state = TaskState.Fold(events);
        var fromLog = TaskView.Build(task.TaskId, workflow, events, weights, weights).WithoutLogs();
        var opened = EventStore.LogsOpened(task.TaskDirectory);

        var record = Records(repo).Read(task.TaskId)!;
        var fromRecord = record.ViewWith(weights);

        // So that the members these cases are for are not compared empty.
        if (ended == "with tests run by a call and a check")
        {
            Assert.NotNull(fromLog.LatestTests);
            Assert.Contains(fromLog.Steps.SelectMany(step => step.Attempts), attempt => attempt.LatestTests is not null);
        }
        else if (ended == "with a question and a fork replied to")
        {
            Assert.Equal(2, fromLog.Questions.Count(thread => thread.Replies.Count > 0));
        }

        Assert.Equal(opened, EventStore.LogsOpened(task.TaskDirectory));
        Assert.True(fromRecord.Stripped);
        foreach (var member in typeof(TaskView).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            Assert.Equal(
                (member.Name, JsonSerializer.Serialize(member.GetValue(fromLog), Everything)),
                (member.Name, JsonSerializer.Serialize(member.GetValue(fromRecord), Everything)));
        }

        Assert.Equal(StatusCommand.Line(fromLog, null, null), StatusCommand.Line(fromRecord, null, null));
        Assert.Equal(Desk.Line(fromLog), Desk.Line(fromRecord));
        Assert.Equal(Desk.Status(fromLog, workflow), Desk.Status(fromRecord, workflow));
        Assert.Equal(
            (state.Finished, state.EndedUnmerged, state.Merge, state.LastSeq),
            (record.Finished, record.EndedUnmerged, record.Merge, record.LastSeq));
    }

    [Theory]
    [InlineData(200, 120)]
    [InlineData(201, 121)]
    [InlineData(300, 300)]
    public void Lists_show_the_cut_words_of_an_ended_task_as_they_show_the_whole_ones(int description, int reason)
    {
        var seq = 0;
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "t", WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = "salon/t", Description = new string('d', description) },
            new GivenUp { By = "me", Reason = new string('r', reason) },
        ];
        var whole = TaskView.Build("t", Direct, [.. events.Select(e => e with { Seq = ++seq })]);

        var cut = whole.WithoutLogs();

        Assert.Equal(Salon.UI.Format.Title(whole), Salon.UI.Format.Title(cut));
        Assert.Equal(StatusCommand.Line(whole, null, null), StatusCommand.Line(cut, null, null));
        Assert.Equal(Desk.Line(whole), Desk.Line(cut));
    }

    [Fact]
    public void A_record_is_small_and_does_not_grow_with_the_length_of_its_words()
    {
        using var repo = RepoWithIgnoreRules();

        long RecordSize(string id, int length)
        {
            var folder = Path.Combine(repo.TasksDirectory, id);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Direct));
            var words = new string('w', length);
            var at = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
            var seq = 0;
            var log = new EventStore(Path.Combine(folder, "events.jsonl"));
            void Append(TaskEvent e) => log.Append(e with { Seq = ++seq, At = at });

            Append(new TaskStarted
            {
                TaskId = id, WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = $"{words}\n{words}",
            });
            for (var attempt = 1; attempt <= 5; attempt++)
            {
                Append(new StepStarted { StepId = "implement", Attempt = attempt, BaseCommit = "1111111111", Model = "model-a" });
                Append(new ReportSent
                {
                    StepId = "implement",
                    Attempt = attempt,
                    Findings = [.. Enumerable.Range(0, 5).Select(_ => new Finding(FindingKind.FollowUp, words, words))],
                });
                Append(new StepFinished { StepId = "implement", Attempt = attempt, Succeeded = attempt == 5, Result = words });
            }

            Append(new TaskFinished { Outcome = TaskOutcome.Approved });
            var record = Records(repo).Read(id)!;
            Assert.All(record.View.Steps.SelectMany(step => step.Attempts), made => Assert.Equal(5, made.Report!.Count));
            return new FileInfo(Path.Combine(folder, TaskRecords.FileName)).Length;
        }

        var size = RecordSize("long", 1_000);

        Assert.InRange(size, 1, 16 * 1024 - 1);
        Assert.Equal(size, RecordSize("more", 20_000));
    }

    [Fact]
    public async Task A_record_of_the_version_before_is_written_again()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var record = JsonNode.Parse(File.ReadAllText(RecordOf(task)))!.AsObject();
        Assert.Equal(TaskRecord.CurrentVersion, (int)record["version"]!);
        record["version"] = TaskRecord.CurrentVersion - 1;
        File.WriteAllText(RecordOf(task), record.ToJsonString());

        Assert.NotNull(Records(repo).Read(task.TaskId));

        Assert.Equal(TaskRecord.CurrentVersion, (int)JsonNode.Parse(File.ReadAllText(RecordOf(task)))!["version"]!);
    }

    [Fact]
    public async Task A_task_whose_merge_waits_has_no_record_and_still_reads()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);

        var record = Records(repo).Read(task.TaskId);

        Assert.True(record!.Finished);
        Assert.False(File.Exists(RecordOf(task)));
    }

    [Fact]
    public async Task A_line_written_to_the_log_removes_the_record_and_a_kept_reply_does_not()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var opened = EventStore.LogsOpened(task.TaskDirectory);

        var replies = new KeptReplies(task.TaskDirectory);
        replies.Keep(new QuestionReplied { Question = 1, Text = "late", By = "test" });
        replies.Pending(TaskState.Initial);

        Assert.True(File.Exists(RecordOf(task)));
        Assert.Equal(opened, EventStore.LogsOpened(task.TaskDirectory));

        new EventStore(LogOf(task)).Append(new MergeReopened());

        Assert.False(File.Exists(RecordOf(task)));
        Assert.False(Records(repo).Read(task.TaskId)!.Finished);
        Assert.False(File.Exists(RecordOf(task)));
    }

    [Fact]
    public async Task A_reader_with_the_record_open_does_not_stop_a_line_being_written_to_the_log()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var lines = File.ReadAllLines(LogOf(task)).Length;

        using (new FileStream(RecordOf(task), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            new EventStore(LogOf(task)).Append(new MergeReopened());
        }

        Assert.False(File.Exists(RecordOf(task)));
        Assert.Equal(lines + 1, File.ReadAllLines(LogOf(task)).Length);
    }

    [Fact]
    public async Task No_line_is_written_to_the_log_where_the_record_cannot_be_removed()
    {
        // Elsewhere an open file can be deleted.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var before = File.ReadAllBytes(LogOf(task));

        using (new FileStream(RecordOf(task), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<IOException>(() => new EventStore(LogOf(task)).Append(new MergeReopened()));
        }

        Assert.Equal(before, File.ReadAllBytes(LogOf(task)));
    }

    [Fact]
    public async Task A_record_is_weighted_by_the_readers_weights_with_no_log_opened()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var config = ConfigLoader.Load(repo.Root);
        var opened = EventStore.LogsOpened(task.TaskDirectory);

        var record = Records(repo).Read(task.TaskId)!;
        var model = record.View.TokensByModel.MaxBy(tokens => tokens.Value).Key;
        var before = record.ViewWith(config);
        var after = record.ViewWith(config with
        {
            Models = new Dictionary<string, string> { ["heavy"] = model },
            Weights = new Dictionary<string, double> { ["heavy"] = 5 },
        });

        Assert.True(before.WeightedTokens > 0);
        Assert.Equal(before.WeightedTokens * 5, after.WeightedTokens);
        Assert.Equal(before.WeightedByModel![model] * 5, after.WeightedByModel![model]);
        Assert.Equal(before.Steps.Sum(step => step.WeightedTokens) * 5, after.Steps.Sum(step => step.WeightedTokens));
        Assert.Equal(opened, EventStore.LogsOpened(task.TaskDirectory));
    }

    [Fact]
    public async Task Inside_a_step_a_missing_record_is_read_from_the_log_and_not_written()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        File.Delete(RecordOf(task));
        var data = Path.Combine(repo.Root, "data");
        using var salon = Composition.Inside(repo.Root, data, TextWriter.Null, TextWriter.Null)
            .AddSingleton(repo.Source)
            .AddSingleton<Variables>(_ => name => name == StepMark.Variable ? StepMark.Value : null)
            .BuildServiceProvider();

        var record = salon.GetRequiredService<TaskRecordsFactory>().For(repo.Root).Read(task.TaskId);

        Assert.True(record!.HasEnded);
        Assert.False(File.Exists(RecordOf(task)));

        Records(repo).Read(task.TaskId);

        Assert.True(File.Exists(RecordOf(task)));
    }

    [Fact]
    public async Task The_task_is_taken_once_a_records_writer_lets_go_also_beside_a_dead_drivers_name()
    {
        using var repo = RepoWithIgnoreRules();
        var (_, task) = await AtGate(repo);
        File.WriteAllText(Path.Combine(task.TaskDirectory, TaskLock.OwnerFile), $$"""{"processId":{{int.MaxValue}}}""");
        var writer = TaskLock.TryTakeForRecord(task.TaskDirectory)!;
        var letGo = Task.Run(async () =>
        {
            await Task.Delay(300);
            writer.Dispose();
        });

        using var taken = TaskLock.Take(task.TaskDirectory, task.TaskId);
        await letGo;

        // The holder is now a driver that lives.
        var refused = Assert.Throws<SalonSetupException>(() => TaskLock.Take(task.TaskDirectory, task.TaskId));
        Assert.Equal(SetupError.TaskBusy, refused.Error);
        Assert.Null(TaskLock.TryTakeForRecord(task.TaskDirectory));
    }

    // A question is held by its abstract form, which would be written without what a fork or a question adds to it.
    private sealed class AsItsOwnType : JsonConverter<QuestionPut>
    {
        public override QuestionPut Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, QuestionPut value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            writer.WriteStringValue(value.GetType().Name);
            JsonSerializer.Serialize(writer, value, value.GetType(), options);
            writer.WriteEndArray();
        }
    }
}
