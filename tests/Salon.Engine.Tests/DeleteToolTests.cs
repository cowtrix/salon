using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DeleteToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static FakeAttempt Calling(params FakeToolCall[] calls) => Passing with { ToolCalls = [.. calls] };

    private static FakeToolCall Delete(params string[] paths) => new() { Tool = DeleteFiles.Tool, Select = [.. paths] };

    private static async Task<(SimulatedTestRepo Repo, TaskResult Result)> Run(FakeAttempt attempt, Action<SimulatedTestRepo>? prepare = null)
    {
        var repo = new SimulatedTestRepo();
        prepare?.Invoke(repo);
        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions());
        return (repo, result);
    }

    [Fact]
    public async Task A_deleted_file_is_gone_from_the_tasks_commit_and_the_call_is_in_the_log()
    {
        var (repo, result) = await Run(Calling(Delete("src/existing.txt")));
        using var _ = repo;

        Assert.False(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
        var events = repo.Events(result.TaskId);
        var started = Assert.Single(events.OfType<ToolCallStarted>());
        Assert.Equal(DeleteFiles.Tool, started.Tool);
        Assert.Equal(["src/existing.txt"], started.Select);
        Assert.Equal(0, Assert.Single(events.OfType<ToolCallFinished>()).ExitCode);
        Assert.Empty(events.OfType<ToolCallRefused>());
        Assert.Empty(events.OfType<ScopeViolation>());
    }

    [Fact]
    public async Task A_folder_goes_with_its_last_file_and_its_path_is_a_target_again()
    {
        var (repo, result) = await CopyToolTests.Run(async bench =>
        {
            bench.Write("src/folder/one.log", "ignored");

            var deleted = await bench.Call(DeleteFiles.Tool, "src/art/a.txt", "src/art/deep/b.txt", "src/folder/a.txt", "src/folder/kept.md");

            Assert.Equal(0, deleted.ExitCode);
            Assert.False(Directory.Exists(bench.Full("src/art")));
            Assert.True(bench.Has("src/folder/one.log"));
            var copied = await bench.Call(CopyFiles.Copy, "src/existing.txt", "src/art");
            Assert.False(copied.Refused, copied.Text);
        });
        using var _ = repo;

        Assert.Equal("existing", repo.Show(result.TaskBranch, "src/art"));
    }

    [Fact]
    public async Task A_later_build_is_not_refused_because_of_the_deletion_and_does_not_leave_it_behind()
    {
        var (repo, result) = await Run(Calling(Delete("src/existing.txt"), new FakeToolCall { Tool = "build" }));
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<ToolCallRefused>());
        Assert.Equal(0, events.OfType<ToolCallFinished>().Single(f => f.Output.Contains("ok", StringComparison.Ordinal)).ExitCode);
        Assert.All(events.OfType<ToolCallFinished>(), f => Assert.Empty(f.ChangedPaths));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData("docs/salon/salon.json", "protected")]
    [InlineData("src/../docs/salon/salon.json", "protected")]
    [InlineData("src/../README.md", "outside where this step may write")]
    [InlineData("README.md", "outside where this step may write")]
    [InlineData("src", "is a folder")]
    [InlineData("src/missing.txt", "is not a file")]
    [InlineData("src/ignored.log", "is ignored by git")]
    public async Task A_path_that_may_not_be_deleted_refuses_the_call_and_the_file_stays(string path, string reason)
    {
        var attempt = Calling(Delete(path)) with { Files = new Dictionary<string, string> { ["src/ok.txt"] = "pass", ["src/ignored.log"] = "log" } };
        var (repo, result) = await Run(attempt, r =>
        {
            r.Write(".gitignore", "*.log\n");
            r.Commit("ignore logs");
        });
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Equal(DeleteFiles.Tool, refused.Tool);
        Assert.Contains(reason, refused.Reason);
        Assert.Contains("Nothing was deleted.", refused.Reason);
        Assert.Empty(events.OfType<ToolCallStarted>());
        Assert.True(repo.BranchHas(result.TaskBranch, "README.md"));
        Assert.True(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "docs/salon/salon.json"));
    }

    [Fact]
    public async Task One_bad_path_in_a_call_deletes_none_of_the_others()
    {
        var (repo, result) = await Run(Calling(Delete("src/existing.txt", "README.md")));
        using var _ = repo;

        var refused = Assert.Single(repo.Events(result.TaskId).OfType<ToolCallRefused>());
        Assert.Contains("'README.md'", refused.Reason);
        Assert.True(repo.BranchHas(result.TaskBranch, "src/existing.txt"));
        Assert.True(repo.BranchHas(result.TaskBranch, "README.md"));
    }
}
