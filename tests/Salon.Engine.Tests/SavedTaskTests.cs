using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>Apart from <see cref="SavedTaskTests"/>, so that the test tier scan does not count that class as one that starts a process.</summary>
internal static class SimulatedTestRepoSaved
{
    public static SavedTask Saved(this SimulatedTestRepo repo, string task) => new TaskArchive(repo.Root, repo.Source).Saved(task);
}

public sealed class SavedTaskTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();

    private string Folder => Path.Combine(_repo.TasksDirectory, "t");

    public SavedTaskTests()
    {
        Put("workflow.json", SalonJson.Serialize(new Workflow { Id = "w", Steps = [new Step { Id = "implement", Kind = StepKind.Author }] }));
        Put("task.json", """{ "taskId": "t", "workflowId": "w", "taskBranch": "salon/t", "address": "TST-TK-1" }""");
        Put("events.jsonl", SalonJson.SerializeEvent(new TaskStarted { Seq = 1, TaskId = "t", WorkflowId = "w", BaseCommit = "abc", TaskBranch = "salon/t" }) + "\n");
    }

    public void Dispose() => _repo.Dispose();

    [Theory]
    [InlineData("t")]
    [InlineData("TST-TK-1")]
    public void A_task_is_read_by_id_or_address_whatever_the_configuration_now_holds(string name)
    {
        _repo.Write(SalonConfig.RelativePath, "{");

        var saved = _repo.Saved(name);

        Assert.Equal(("t", "w", "salon/t", 1L), (saved.TaskId, saved.Workflow.Id, saved.Info!.TaskBranch, Assert.Single(saved.Events).Seq));
    }

    [Fact]
    public void A_task_without_its_task_file_is_read_with_that_unknown()
    {
        File.Delete(Path.Combine(Folder, "task.json"));
        var before = Files();

        Assert.Null(_repo.Saved("t").Info);
        Assert.Equal(before, Files());
    }

    [Theory]
    [InlineData("workflow.json", null)]
    [InlineData("workflow.json", "{")]
    [InlineData("task.json", "{")]
    [InlineData("events.jsonl", null)]
    [InlineData("events.jsonl", "not json\n")]
    // Readable, and no start of a task in it.
    [InlineData("events.jsonl", "")]
    public void A_record_that_is_missing_or_unreadable_is_refused_by_task_and_file_and_left_as_it_is(string file, string? holds)
    {
        if (holds is null)
        {
            File.Delete(Path.Combine(Folder, file));
        }
        else
        {
            Put(file, holds);
        }

        var before = Files();

        var refused = Assert.Throws<SalonSetupException>(() => _repo.Saved("t"));

        Assert.Equal(SetupError.TaskUnreadable, refused.Error);
        Assert.Contains("'t'", refused.Message);
        Assert.Contains(file, refused.Message);
        Assert.Equal(before, Files());
    }

    [Theory]
    [InlineData("other")]
    [InlineData("TST-TK-9")]
    public void An_unknown_task_is_refused_by_name(string name)
    {
        var refused = Assert.Throws<SalonSetupException>(() => _repo.Saved(name));

        Assert.Equal(SetupError.TaskNotFound, refused.Error);
        Assert.Contains($"'{name}'", refused.Message);
    }

    private void Put(string file, string content) => _repo.Write($"docs/salon/tasks/t/{file}", content);

    private string[] Files() =>
        [.. Directory.GetFiles(Folder).Order(StringComparer.Ordinal).Select(f => $"{Path.GetFileName(f)} {Convert.ToHexString(File.ReadAllBytes(f))}")];
}
