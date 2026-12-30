using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>A task is continued by the build in use, which may be a later one than wrote its log and files.</summary>
public class OlderTaskTests
{
    private const string Old = "3bf3be5cf145";
    private const string New = "aaaaaaaaaaaa";

    private static readonly Workflow Writing = new()
    {
        Id = "writing",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["docs/notes/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review it.", Model = "verifier", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private static FakeProvider Provider() => new(new FakeScript
    {
        Steps =
        {
            ["implement"] = [new FakeAttempt { Files = { ["docs/notes/a.txt"] = "a" } }, new FakeAttempt { Files = { ["docs/notes/a.txt"] = "b" } }],
        },
    });

    // Each line gives its event no more than the event must have, as a build from before any of the rest wrote it.
    [Fact]
    public void Each_kind_of_event_a_task_s_log_holds_is_read_with_only_what_it_must_have()
    {
        const string Step = "\"stepId\":\"s\",\"attempt\":1";
        (Type Kind, string Line)[] log =
        [
            (typeof(TaskStarted), """{"type":"taskStarted","taskId":"t","workflowId":"w","baseCommit":"1","taskBranch":"salon/t"}"""),
            (typeof(TaskNamed), """{"type":"taskNamed","name":"n","icon":"i"}"""),
            (typeof(ConceptAddressed), $$"""{"type":"conceptAddressed",{{Step}},"address":"TST-CN-1"}"""),
            (typeof(ChangeDescribed), $$"""{"type":"changeDescribed",{{Step}},"text":"x"}"""),
            (typeof(ReportSent), $$"""{"type":"reportSent",{{Step}},"findings":[{"kind":"Note","title":"a","detail":""}]}"""),
            (typeof(FrictionReported), $$"""{"type":"frictionReported",{{Step}},"text":"x"}"""),
            (typeof(StepStarted), $$"""{"type":"stepStarted",{{Step}},"baseCommit":"1"}"""),
            (typeof(RightsGranted), $$"""{"type":"rightsGranted",{{Step}},"rights":[{"name":"search"}]}"""),
            (typeof(AgentOutput), $$"""{"type":"agentOutput",{{Step}},"kind":"text","text":"x"}"""),
            (typeof(FileChanged), $$"""{"type":"fileChanged",{{Step}},"path":"a"}"""),
            (typeof(ModelsReported), $$"""{"type":"modelsReported",{{Step}}}"""),
            (typeof(ProviderVersionReported), $$"""{"type":"providerVersionReported",{{Step}},"version":"2.1.356"}"""),
            (typeof(UsageReported), $$"""{"type":"usageReported",{{Step}}}"""),
            (typeof(ToolCallStarted), $$"""{"type":"toolCallStarted",{{Step}},"tool":"build"}"""),
            (typeof(ToolCallFinished), $$"""{"type":"toolCallFinished",{{Step}},"call":1,"exitCode":0}"""),
            (typeof(ToolCallRefused), $$"""{"type":"toolCallRefused",{{Step}},"tool":"build","reason":"r"}"""),
            (typeof(ResourceQueued), $$"""{"type":"resourceQueued",{{Step}}}"""),
            (typeof(ResourceGranted), $$"""{"type":"resourceGranted",{{Step}}}"""),
            (typeof(StartQueued), """{"type":"startQueued"}"""),
            (typeof(StartAdmitted), """{"type":"startAdmitted"}"""),
            (typeof(MergeQueued), """{"type":"mergeQueued","branch":"main"}"""),
            (typeof(MergeTurnCame), """{"type":"mergeTurnCame"}"""),
            (typeof(ScopeViolation), $$"""{"type":"scopeViolation",{{Step}}}"""),
            (typeof(FilesPutBack), $$"""{"type":"filesPutBack",{{Step}}}"""),
            (typeof(CheckResult), $$"""{"type":"checkResult",{{Step}},"name":"build","exitCode":0}"""),
            (typeof(CheckSkipped), $$"""{"type":"checkSkipped",{{Step}},"name":"build"}"""),
            (typeof(SessionCompressed), $$"""{"type":"sessionCompressed",{{Step}},"trigger":"auto"}"""),
            (typeof(SessionCompressionFailed), $$"""{"type":"sessionCompressionFailed",{{Step}},"reason":"the run compressed nothing"}"""),
            (typeof(StepFinished), $$"""{"type":"stepFinished",{{Step}},"succeeded":true}"""),
            (typeof(LoopIteration), """{"type":"loopIteration","from":"a","backTo":"b","count":1}"""),
            (typeof(Escalated), """{"type":"escalated","stepId":"s","reason":"r"}"""),
            (typeof(GateOpened), """{"type":"gateOpened","stepId":"s"}"""),
            (typeof(GateDecided), """{"type":"gateDecided","stepId":"s","approved":true}"""),
            (typeof(GateSentBack), """{"type":"gateSentBack","stepId":"s","backTo":"b"}"""),
            (typeof(Retried), """{"type":"retried","stepId":"s","from":"s"}"""),
            (typeof(WaitSet), """{"type":"waitSet","address":"TST-TK-1"}"""),
            (typeof(WaitEnded), """{"type":"waitEnded","address":"TST-TK-1","reason":"r"}"""),
            (typeof(BudgetRaised), """{"type":"budgetRaised","tokens":1}"""),
            (typeof(GivenUp), """{"type":"givenUp"}"""),
            (typeof(BudgetExceeded), """{"type":"budgetExceeded","used":2,"budget":1}"""),
            (typeof(ProviderLimitReached), $$"""{"type":"providerLimitReached",{{Step}}}"""),
            (typeof(ProviderLimitResumed), """{"type":"providerLimitResumed"}"""),
            (typeof(DriverDied), """{"type":"driverDied"}"""),
            (typeof(TaskFinished), """{"type":"taskFinished","outcome":"Approved"}"""),
            (typeof(SummaryRecorded), """{"type":"summaryRecorded"}"""),
            (typeof(OutcomeRecorded), """{"type":"outcomeRecorded"}"""),
            (typeof(Merged), """{"type":"merged","into":"main","commit":"1"}"""),
            (typeof(MergeHeld), """{"type":"mergeHeld","reason":"r"}"""),
             (typeof(MergeReopened), """{"type":"mergeReopened"}"""),
            (typeof(BroughtUpToDate), """{"type":"broughtUpToDate","base":"1","head":"2"}"""),
            (typeof(ConflictBegun), """{"type":"conflictBegun","stepId":"s","with":"b","base":"1","head":"2","files":[],"marked":[]}"""),
            (typeof(UpToDateHeld), """{"type":"upToDateHeld","reason":"r"}"""),
            (typeof(BranchTagged), """{"type":"branchTagged","tag":"v","commit":"1"}"""),
            (typeof(QuestionAsked), $$"""{"type":"questionAsked",{{Step}},"question":"q","blocks":"all"}"""),
            (typeof(ChoicesOffered), $$"""{"type":"choicesOffered",{{Step}},"fork":"f","options":[{"id":"a","label":"l","leadsTo":"t","costToUndo":"c"}]}"""),
            (typeof(QuestionReplied), """{"type":"questionReplied","question":1}"""),
            (typeof(QuestionWithdrawn), """{"type":"questionWithdrawn","question":1}"""),
            (typeof(QuestionRecorded), """{"type":"questionRecorded","question":1,"commit":"1"}"""),
        ];
        using var repo = new SimulatedTestRepo();
        var path = Path.Combine(repo.Root, "events.jsonl");
        File.WriteAllText(path, string.Concat(log.Select(e => e.Line + "\n")));

        var read = new EventStore(path).ReadFrom(0);

        Assert.Null(read.Problem);
        Assert.Equal(log.Select(e => e.Kind), read.Events.Select(e => e.GetType()));
        // A put-back recorded without saying which files a command left is one of files outside the scope.
        Assert.Empty(Assert.Single(read.Events.OfType<FilesPutBack>()).ByCommand);
        // What a usage report did not record is unknown, not zero.
        var usage = Assert.Single(read.Events.OfType<UsageReported>());
        Assert.Equal((null, null, null, null, null), (usage.SessionTokens, usage.KeptFor, usage.FirstCallFresh, usage.FiveMinuteWriteTokens, usage.HourWriteTokens));
    }

    [Fact]
    public async Task A_task_an_older_build_wrote_is_continued_and_each_attempt_names_the_build_that_ran_it()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Driver(Provider());
        first.BuildVersion = Old;
        await first.StartAsync(Writing, new TaskOptions { TaskId = "t", Version = Old });

        var folder = Path.Combine(repo.TasksDirectory, "t");
        var log = Path.Combine(folder, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log).Select(line =>
        {
            var e = JsonNode.Parse(line)!.AsObject();
            foreach (var later in (string[])["provider", "model", "roleMark", "textsMark", "files"])
            {
                e.Remove(later);
            }

            return e.ToJsonString();
        }).ToList());
        var info = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "task.json")))!.AsObject();
        // What builds that handed tasks over wrote, and this one has no member for.
        info["knowsDecline"] = true;
        File.WriteAllText(Path.Combine(folder, "task.json"), info.ToJsonString());

        var second = repo.Driver(Provider());
        second.BuildVersion = New;
        var result = await second.SendBackAsync("t", "again");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([Old, Old, New, New], repo.Events("t").OfType<StepStarted>().Select(s => s.BuildVersion));
        Assert.Equal(Old, Driver.ReadTaskInfo(repo.Root, "t", repo.Source).Version);
    }

    [Theory]
    [InlineData("approve", "events.jsonl")]
    [InlineData("answer", "events.jsonl")]
    [InlineData("decline", "events.jsonl")]
    [InlineData("approve", "workflow.json")]
    [InlineData("read", "task.json")]
    public async Task A_task_this_build_cannot_read_is_refused_by_name_and_left_as_it_is(string move, string file)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(Provider());
        driver.BuildVersion = Old;
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        var path = Path.Combine(repo.TasksDirectory, "t", file);
        if (file == "events.jsonl")
        {
            File.AppendAllText(path, "{\"type\":\"somethingElse\"}\n");
        }
        else
        {
            File.WriteAllText(path, "{");
        }

        var log = Path.Combine(repo.TasksDirectory, "t", "events.jsonl");
        var before = File.ReadAllText(log);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => move switch
        {
            "approve" => driver.DecideAsync("t", approve: true),
            "answer" => driver.AnswerAsync("t", 1, "yes"),
            "decline" => driver.GiveUpAsync("t"),
            _ => Task.FromResult(Driver.ReadTaskInfo(repo.Root, "t", repo.Source)),
        });

        Assert.Equal(SetupError.TaskUnreadable, refused.Error);
        Assert.Contains($"Task 't' was written by salon {Old}", refused.Message);
        Assert.Contains($"cannot read its {file}", refused.Message);
        // The person types it.
        Assert.Contains($"salon install {Old}", refused.Message);
        Assert.Equal(before, File.ReadAllText(log));
    }

    [Theory]
    [InlineData(Old, $"salon install {Old}")]
    // What names no commit is not repeated as a command.
    [InlineData("x; rm -rf .", "a build of salon it does not name")]
    public async Task The_build_that_started_a_task_is_named_where_no_attempt_names_one(string started, string told)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(Provider());
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t", Version = started });
        File.AppendAllText(Path.Combine(repo.TasksDirectory, "t", "events.jsonl"), "not json\n");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("t"));

        Assert.Contains(told, refused.Message);
        Assert.DoesNotContain("rm -rf", refused.Message);
    }
}
