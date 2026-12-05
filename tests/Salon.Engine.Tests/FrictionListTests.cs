using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>Friction listed across the tasks of a repository: the reader and `salon friction`.</summary>
public sealed class FrictionListTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private TaskArchive Archive() => new(_repo.Root, _repo.Source);

    private string Folder(string id) => Path.Combine(_repo.TasksDirectory, id);

    private void Task(string id, string? address, params (int Minute, TaskEvent Event)[] events)
    {
        Directory.CreateDirectory(Folder(id));
        File.WriteAllText(Path.Combine(Folder(id), "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(Folder(id), "events.jsonl"));
        log.Append(new TaskStarted { TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Address = address, Seq = 1, At = Noon });
        var seq = 1;
        foreach (var (minute, e) in events)
        {
            log.Append(e with { Seq = ++seq, At = Noon.AddMinutes(minute) });
        }
    }

    private static ToolCallRefused Refused(string tool, string reason = "no") => new() { StepId = "implement", Attempt = 1, Tool = tool, Reason = reason };

    [Fact]
    public void Asked_again_only_a_log_that_has_changed_is_read_again()
    {
        Task("a", "TST-TK-1", (1, Refused("build")));
        Task("b", null, (2, Refused("look")));
        var memory = new FrictionMemory();
        var first = memory.All(Archive());

        new EventStore(Path.Combine(Folder("b"), "events.jsonl")).Append(Refused("test") with { Seq = 3, At = Noon.AddMinutes(3) });
        var second = memory.All(Archive());

        Assert.Equal(["test", "look", "build"], second.Items.Select(listed => listed.Item.Tool));
        Assert.Same(first.Items.Single(listed => listed.Item.TaskId == "a"), second.Items.Single(listed => listed.Item.TaskId == "a"));
        Assert.NotSame(first.Items[0], second.Items.Single(listed => listed.Item.Tool == "look"));
    }

    [Fact]
    public void The_items_of_every_task_come_newest_first_with_their_tasks_address()
    {
        Task("a", "TST-TK-1", (1, Refused("build")), (5, Refused("test")));
        Task("b", null, (3, Refused("look")));

        var list = FrictionReader.All(Archive());

        Assert.Equal(["TST-TK-1 test", "b look", "TST-TK-1 build"], list.Items.Select(listed => $"{listed.Task} {listed.Item.Tool}"));
        Assert.Equal(["a", "b", "a"], list.Items.Select(listed => listed.Item.TaskId));
        Assert.Empty(list.Skipped);
    }

    [Theory]
    [InlineData("events.jsonl", "not a line of a log\n")]
    [InlineData("events.jsonl", "")]
    [InlineData("workflow.json", "not a workflow")]
    public void A_task_whose_log_or_workflow_cannot_be_read_is_skipped_and_named(string file, string text)
    {
        Task("a", "TST-TK-1", (1, Refused("build")));
        Task("broken", "TST-TK-2", (2, Refused("test")));
        File.WriteAllText(Path.Combine(Folder("broken"), file), text);

        var list = FrictionReader.All(Archive());

        Assert.Equal("a", Assert.Single(list.Items).Item.TaskId);
        var skipped = Assert.Single(list.Skipped);
        Assert.Equal("broken", skipped.TaskId);
        Assert.NotEmpty(skipped.Why);
    }

    [Fact]
    public void The_command_prints_each_item_with_its_task_step_kind_and_text_and_which_logs_it_skipped()
    {
        Task("a", "TST-TK-1",
            (1, Refused("test", "not\n\u001b[2Jhere")),
            (2, new BudgetExceeded { Used = 10, Budget = 5 }));
        Task("broken", null);
        File.WriteAllText(Path.Combine(Folder("broken"), "events.jsonl"), "not a line of a log\n");
        var output = new StringWriter();

        Assert.Equal(Program.Ok, FrictionCommand.Run(_repo.Root, output, _repo.Source));

        var said = output.ToString().ReplaceLineEndings("\n");
        Assert.StartsWith("Only the tasks on this machine are listed.\n", said);
        Assert.Contains("2026-12-04 12:02Z TST-TK-1 stopped: stopped at the task's budget\n", said);
        Assert.Contains("2026-12-04 12:01Z TST-TK-1 refused: implement attempt 1: `test` refused once: \"not  [2Jhere\"\n", said);
        Assert.Contains("Skipped, as their logs could not be read:\n  broken: \"", said);
    }

    [Fact]
    public void The_command_says_where_the_logs_have_no_friction()
    {
        Task("a", "TST-TK-1");
        var output = new StringWriter();

        Assert.Equal(Program.Ok, FrictionCommand.Run(_repo.Root, output, _repo.Source));

        Assert.Equal("Only the tasks on this machine are listed.\nNo friction in the logs that were read.\n", output.ToString().ReplaceLineEndings("\n"));
    }
}
