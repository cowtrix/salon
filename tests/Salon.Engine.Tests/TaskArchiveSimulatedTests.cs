using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The archive of a repository's tasks over the in-memory source control: its folders and what it reads as committed.</summary>
public sealed class TaskArchiveSimulatedTests : IDisposable
{
    private const string Alpha = "20261129-1000-alpha";
    private const string Beta = "20261129-1000-beta";
    private const string Bare = "20261129-1000-bare";

    private readonly SimulatedWorld _world = new(new Dictionary<string, string>
    {
        ["README.md"] = "hello",
        [Path(Alpha, "task.json")] = Info(Alpha, "SAL-TK-3"),
        [Path(Alpha, "workflow.json")] = "{}",
        [Path(Alpha, "events.jsonl")] = "{}\n",
        [Path(Alpha, "summary.md")] = "alpha summary",
        [Path(Beta, "task.json")] = Info(Beta, "SAL-TK-7"),
        [Path(Beta, "workflow.json")] = "{}",
        [Path(Beta, "events.jsonl")] = "{}\n",
        [Path(Bare, "task.json")] = Info(Bare, "SAL-TK-9"),
    });

    public void Dispose() => _world.Dispose();

    private static string Path(string id, string file) => $"docs/salon/tasks/{id}/{file}";

    private static string Info(string id, string address) =>
        $$"""{"taskId":"{{id}}","workflowId":"direct","taskBranch":"sal/x","address":"{{address}}"}""";

    private TaskArchive Archive() => new(_world.Root, _world.Source);

    [Fact]
    public void Its_root_is_the_checkout_the_source_control_gives()
    {
        var inside = System.IO.Path.Combine(_world.Root, "docs");
        Directory.CreateDirectory(inside);

        TaskArchive archive = new(inside, _world.Source);

        Assert.Equal(_world.Root, archive.Root);
    }

    [Fact]
    public void A_folder_in_no_repository_throws_as_it_always_has()
    {
        Assert.Throws<GitException>(() =>
        {
            TaskArchive archive = new(_world.Outside(), _world.Source);
            return archive;
        });
    }

    [Fact]
    public void It_lists_the_tasks_that_have_a_workflow_and_a_log()
    {
        Assert.Equal([Alpha, Beta], Archive().TaskIds());
    }

    [Fact]
    public void It_finds_a_task_by_its_address_and_the_highest_number_of_a_kind()
    {
        var archive = Archive();

        Assert.Equal(Beta, archive.TaskIdOf(Addresses.Parse("SAL-TK-7")!.Value));
        Assert.Null(archive.TaskIdOf(Addresses.Parse("SAL-TK-9")!.Value));
        Assert.Equal(7, archive.HighestAddress("SAL", Addresses.Task));
        Assert.Equal(0, archive.HighestAddress("SAL", "ZZ"));
    }

    [Fact]
    public void A_record_is_read_from_the_folder_first_and_otherwise_as_committed()
    {
        var archive = Archive();
        var head = _world.Open().Head();

        File.WriteAllText(System.IO.Path.Combine(_world.Root, "docs", "salon", "tasks", Alpha, "summary.md"), "edited");
        Assert.Equal("edited", archive.Record(Alpha, "summary.md", head));

        File.Delete(System.IO.Path.Combine(_world.Root, "docs", "salon", "tasks", Alpha, "summary.md"));
        Assert.Equal("alpha summary", archive.Record(Alpha, "summary.md", head));
        Assert.Null(archive.Record(Alpha, "outcome.md", head));
        Assert.Null(archive.Record(Alpha, "summary.md", null));
        Assert.Null(archive.Record(Alpha, "summary.md", "main"));
        Assert.Null(archive.Record(Alpha, "summary.md", "0000000000000000000000000000000000000000"));
    }

    [Fact]
    public void Only_a_task_record_may_be_asked_for()
    {
        Assert.Throws<ArgumentException>(() => Archive().Record(Alpha, "task.json", _world.Open().Head()));
    }

    [Fact]
    public void A_change_is_the_diff_between_two_commits()
    {
        var from = _world.Open().Head();
        var to = _world.CommitInCopy("change", "src/new.txt", "fresh");

        var text = Archive().Change(from, to);

        Assert.Contains("src/new.txt", text);
        Assert.Null(Archive().Change(from, "main"));
        Assert.Null(Archive().Change(from, "0000000000000000000000000000000000000000"));
    }

    [Fact]
    public void A_task_folder_is_where_the_root_puts_it()
    {
        Assert.Equal(Driver.WorktreeRootOf(_world.Root, Alpha), Archive().Worktree(Alpha));
        Assert.Throws<ArgumentException>(() => Archive().Events("../x"));
    }
}
