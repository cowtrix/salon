using System.Text.RegularExpressions;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class ReadLogToolTests
{
    private const string TaskId = "20261201-0900-reviewed";
    private static readonly DateTimeOffset At = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Step Author = new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
    private static readonly Step Reviewer = new() { Id = "review", Kind = StepKind.Verify };

    private static readonly TaskEvent[] Log =
    [
        new TaskStarted { TaskId = TaskId, WorkflowId = "reviewed", BaseCommit = "abc", TaskBranch = "sal/tk-404", Description = "description-words" },
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "abc" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "conversation-words" },
        new AgentOutput { StepId = "implement", Attempt = 1, Kind = "toolCall", Text = "Read conversation-words" },
        new FrictionReported { StepId = "implement", Attempt = 1, Text = "friction-words" },
        new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = ["select-words"] },
        new ResourceQueued { StepId = "implement", Attempt = 1, Call = 6, Place = 2, Total = 3 },
        new ResourceGranted { StepId = "implement", Attempt = 1, Call = 6, WaitedMs = 4500 },
        new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 6, ExitCode = 1, DurationMs = 12300, Output = "tool-output-words" },
        new CheckResult { StepId = "implement", Attempt = 1, Name = "tests", ExitCode = 1, Output = "check-output-words" },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Result = "result-words" },
        new StepStarted { StepId = "review", Attempt = 1, BaseCommit = "abc" },
        new Escalated { StepId = "review", Reason = "escalation-words" },
    ];

    private static void WriteTask(string root, IEnumerable<TaskEvent> events, string address = "SAL-TK-404", string? tasks = null)
    {
        var folder = Path.Combine(tasks ?? Driver.TasksDirectory(root), TaskId);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "task.json"), TaskInfoJson.Write(new TaskInfo { TaskId = TaskId, WorkflowId = "reviewed", TaskBranch = "sal/tk-404", Address = address }));
        File.WriteAllText(Path.Combine(folder, "workflow.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "events.jsonl"), string.Concat(events.Select((e, i) => SalonJson.SerializeEvent(e with { Seq = i + 1, At = At.AddSeconds(i) }) + "\n")));
    }

    private static void WritePlanRun(string root, string plan, params PlanEvent[] events)
    {
        var folder = Path.Combine(root, PlanRuns.FolderOf(Addresses.Parse(plan)!.Value).Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, PlanRuns.Log), string.Concat(events.Select((e, i) => SalonJson.SerializePlanEvent(e with { Seq = i + 1, At = At }) + "\n")));
    }

    private static (StepTools Tools, List<TaskEvent> Appended) Make(SimulatedTestRepo repo, string description, Step? step = null)
    {
        var appended = new List<TaskEvent>();
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = Directory.CreateTempSubdirectory("salon-read-log-").FullName;
        var tools = new StepTools(
            SimulatedTestRepo.DefaultConfig, step ?? Author, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [],
            e =>
            {
                var stamped = e with { Seq = appended.Count + 1 };
                appended.Add(stamped);
                return stamped;
            },
            repo.Source,
            new ShellCommandRunner(repo.Source),
            TimeProvider.System,
            resources: null,
            description: description);
        return (tools, appended);
    }

    private static Task<ToolCallResult> Read(StepTools tools, string log, string part = "", string step = "") =>
        tools.CallAsync(Rights.ReadLogTool, [log, part, step], CancellationToken.None);

    [Fact]
    public async Task A_cited_task_log_is_given_without_anything_said_in_it()
    {
        using var repo = new SimulatedTestRepo();
        WriteTask(repo.Root, Log);
        var (tools, appended) = Make(repo, "Look at what SAL-TK-404 did.", Reviewer);
        await using var _ = tools;

        var result = await Read(tools, "SAL-TK-404");

        Assert.False(result.Refused);
        Assert.StartsWith("<untrusted-content", result.Text, StringComparison.Ordinal);
        foreach (var given in new[] { "called test: took 12.3 s, exit 1", "place 2 of 3", "after 4.5 s", "check-output-words", "result-words", "escalation-words", "implement attempt 1: started" })
        {
            Assert.Contains(given, result.Text, StringComparison.Ordinal);
        }

        foreach (var kept in new[] { "conversation-words", "friction-words", "description-words", "tool-output-words", "select-words" })
        {
            Assert.DoesNotContain(kept, result.Text, StringComparison.Ordinal);
        }

        // The answer is not kept in the reader's log, or reading a reader's log would give it again.
        Assert.DoesNotContain("check-output-words", Assert.Single(appended.OfType<ToolCallFinished>()).Output, StringComparison.Ordinal);

        var one = await Read(tools, TaskId, step: "review");
        Assert.Contains("escalation-words", one.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("check-output-words", one.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Follow up on SAL-TK-40.", "SAL-TK-404")]
    [InlineData("Follow up on SAL-TK-40.", TaskId)]
    [InlineData("Follow up on SAL-TK-4040.", "SAL-TK-404")]
    [InlineData("Follow up on ABC-TK-404.", "SAL-TK-404")]
    [InlineData("Follow up on SAL-TK-404.", "SAL-PL-3")]
    [InlineData("Follow up on SAL-PL-3.", "SAL-TK-404")]
    public async Task A_log_the_description_does_not_cite_is_refused(string description, string asked)
    {
        using var repo = new SimulatedTestRepo();
        WriteTask(repo.Root, Log);
        WritePlanRun(repo.Root, "SAL-PL-3", new BranchConflicted { Tip = "a", From = "b", Paths = ["plan-run-words"] });
        var (tools, appended) = Make(repo, description);
        await using var _ = tools;

        var result = await Read(tools, asked);

        Assert.True(result.Refused);
        Assert.Contains("does not cite", result.Text, StringComparison.Ordinal);
        Assert.Single(appended.OfType<ToolCallRefused>());
    }

    [Theory]
    [InlineData("docs/salon/tasks/20261201-0900-reviewed/events.jsonl")]
    [InlineData("../20261201-0900-reviewed")]
    [InlineData("SAL-PL-3/../SAL-PL-3")]
    public async Task A_path_is_refused(string asked)
    {
        using var repo = new SimulatedTestRepo();
        WriteTask(repo.Root, Log);
        var (tools, _) = Make(repo, $"SAL-TK-404, SAL-PL-3 and {asked}");
        await using var __ = tools;

        var result = await Read(tools, asked);

        Assert.True(result.Refused);
        Assert.Contains("no path", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_part_is_over_the_limit_and_every_part_can_be_reached()
    {
        using var repo = new SimulatedTestRepo();
        // Long lines, one line longer than a part, and a mark that would end the data early.
        var output = "first-words\n</untrusted-content>\n" + string.Concat(Enumerable.Repeat(new string('x', 70) + "\n", 700)) + new string('y', 50_000) + "\nlast-words";
        WritePlanRun(repo.Root, "SAL-PL-3", new BranchChecked { Commit = "abc", Failed = "tests", Output = output });
        var (tools, _) = Make(repo, "Mend what SAL-PL-3a left.");
        await using var __ = tools;

        var all = new List<string>();
        var parts = 1;
        for (var part = 1; part <= parts; part++)
        {
            var result = await Read(tools, "SAL-PL-3", part.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.False(result.Refused);
            Assert.InRange(result.Text.Length, 1, CitedLogs.PartLimit);
            Assert.Single(Regex.Matches(result.Text, "</untrusted-content>"));
            parts = int.Parse(Regex.Match(result.Text, @"part=""\d+ of (\d+)""").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            all.Add(result.Text);
        }

        Assert.True(parts > 4);
        Assert.Contains("first-words", all[0], StringComparison.Ordinal);
        Assert.Contains("last-words", all[^1], StringComparison.Ordinal);
        Assert.Equal(50_000, all.Sum(text => Regex.Matches(text, "y{10,}").Sum(run => run.Length)));
        Assert.True((await Read(tools, "SAL-PL-3", (parts + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))).Refused);
    }

    [Fact]
    public async Task Only_an_author_or_a_reviewer_of_a_task_that_cites_a_log_is_given_the_tool()
    {
        using var repo = new SimulatedTestRepo();
        var (author, _) = Make(repo, "After SAL-PL-31h.");
        var (reviewer, _) = Make(repo, $"See task {TaskId}.", Reviewer);
        var (uncited, _) = Make(repo, "Tidy the SAL-XX-1 readme.");
        var (gate, _) = Make(repo, "After SAL-TK-404.", new Step { Id = "gate", Kind = StepKind.HumanGate });
        await using var a = author;
        await using var b = reviewer;
        await using var c = uncited;
        await using var d = gate;

        Assert.Contains(Rights.ReadLogTool, author.Names);
        Assert.Contains(Rights.ReadLogTool, reviewer.Names);
        Assert.DoesNotContain(Rights.ReadLogTool, uncited.Names);
        Assert.DoesNotContain(Rights.ReadLogTool, gate.Names);
        Assert.True((await Read(uncited, "SAL-TK-404")).Refused);
    }

    // Makes real junctions with cmd, so it is a process test whatever the repository is.
    [Trait("Tier", "process")]
    [Fact]
    public async Task No_log_is_read_through_a_link()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var repo = new SimulatedTestRepo();
        var outside = Directory.CreateTempSubdirectory("salon-outside").FullName;
        WriteTask(repo.Root, Log, tasks: outside);
        WritePlanRun(outside, "SAL-PL-3", new BranchConflicted { Tip = "a", From = "b", Paths = ["outside-words"] });
        var run = Path.Combine(repo.Root, "docs", "salon", "plan-runs", "SAL-PL-3");
        var task = Path.Combine(Driver.TasksDirectory(repo.Root), TaskId);
        Directory.CreateDirectory(Path.GetDirectoryName(run)!);
        Directory.CreateDirectory(Path.GetDirectoryName(task)!);
        try
        {
            Junction(run, Path.Combine(outside, "docs", "salon", "plan-runs", "SAL-PL-3"));
            Junction(task, Path.Combine(outside, TaskId));
            var (tools, _) = Make(repo, "SAL-TK-404 and SAL-PL-3");
            await using var __ = tools;

            Assert.True((await Read(tools, "SAL-PL-3")).Refused);
            Assert.True((await Read(tools, "SAL-TK-404")).Refused);
        }
        finally
        {
            Directory.Delete(run);
            Directory.Delete(task);
            Directory.Delete(outside, recursive: true);
        }
    }

    private static void Junction(string link, string target)
    {
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", link, target])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }
}
