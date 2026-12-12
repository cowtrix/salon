using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class StepFilesTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static StepFinished Finished(SimulatedTestRepo repo, string step) =>
        repo.Events("t").OfType<StepFinished>().First(f => f.StepId == step);

    [Fact]
    public async Task A_file_written_by_no_file_tool_is_listed_once_the_attempt_has_committed_it()
    {
        using var repo = new SimulatedTestRepo();
        var attempt = new FakeAttempt
        {
            Files = { ["src/b.txt"] = "b" },
            UnannouncedFiles = { ["src/a.txt"] = "a", ["src/deep/c.txt"] = "c" },
        };

        await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "implement");
        Assert.NotNull(finished.Commit);
        Assert.Contains("src/a.txt", finished.Files!);
        Assert.Contains("src/b.txt", finished.Files!);
        Assert.Equal([.. finished.Files!.Order(StringComparer.Ordinal)], finished.Files);

        var view = TaskView.Build("t", Direct, repo.Events("t"));
        Assert.Contains("src/a.txt", view.Steps.Single(s => s.Step.Id == "implement").Attempts[0].Files);
    }

    [Fact]
    public async Task A_step_that_made_no_commit_records_an_empty_list_of_files()
    {
        using var repo = new SimulatedTestRepo();

        await repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt()))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "implement");
        Assert.Null(finished.Commit);
        Assert.Empty(finished.Files!);
    }

    [Fact]
    public async Task An_attempts_files_are_its_own_commits_when_the_branch_holds_an_earlier_attempts_commit()
    {
        using var repo = new SimulatedTestRepo();
        var prep = Reviewed.Steps.Single(s => s.Id == "implement") with { Id = "prep" };
        var steps = Reviewed.Steps.Select(s => s.Kind == StepKind.Verify ? s with { Verifies = ["prep", .. s.Verifies] } : s);
        var workflow = Reviewed with { Steps = [prep, .. steps] };
        var script = Script(Writes("src/implement.txt", "i"));
        script.Steps["prep"] = [Writes("src/prep.txt", "p")];

        await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(workflow, new TaskOptions { TaskId = "t" });

        Assert.Equal(["src/prep.txt"], Finished(repo, "prep").Files);
        Assert.Equal(["src/implement.txt"], Finished(repo, "implement").Files);
    }
}
