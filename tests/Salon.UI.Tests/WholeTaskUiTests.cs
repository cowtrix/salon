using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class WholeTaskUiTests : BunitContext
{
    /// <summary>Lists hold tasks without transcripts and checks' output; only <see cref="WholeAsync"/> gives them.</summary>
    private sealed class LightFeed(TaskView whole) : ITaskFeed
    {
        private readonly TaskView _light = whole with
        {
            Steps = [.. whole.Steps.Select(s => s with
            {
                Attempts = [.. s.Attempts.Select(a => a with { Transcript = [], Checks = [], CheckReports = [] })],
            })],
        };

        public IReadOnlyList<RepositoryView> Repositories => [new(FakeFeed.Demo, FakeFeed.DemoPath)];

        public string? Problem => null;

        public IReadOnlyList<TaskView> Tasks => [_light];

        public TaskView? Find(string repository, string taskId) => _light;

        public Task<TaskView?> WholeAsync(string repository, string taskId) => Task.FromResult<TaskView?>(whole);

        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public TaskView Light => _light;
    }

    private static TaskView Made() => TaskView.Build(
        "r",
        Samples.Reviewed,
        [
            new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "said-in-the-transcript", Seq = 3 },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "done", Seq = 4 },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = 5 },
            new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 1, Output = "said-in-the-check", Seq = 6 },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "check failed: build", Seq = 7 },
        ]) with { Repository = FakeFeed.Demo };

    private IRenderedComponent<TaskDetail> Open(string step)
    {
        var feed = new LightFeed(Made());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<TaskDetail>(p => p.Add(x => x.Task, feed.Light).Add(x => x.Folder, FakeFeed.DemoPath).Add(x => x.Step, step));
    }

    [Fact]
    public async System.Threading.Tasks.Task The_mock_world_gives_a_task_whole_and_null_for_one_it_does_not_hold()
    {
        var world = Salon.Mock.Scenes.Load("failing-checks")!;
        var task = world.Tasks[0];

        Assert.Same(task, await world.WholeAsync(task.Repository, task.TaskId));
        Assert.Null(await world.WholeAsync(task.Repository, "nothing"));
    }

    [Fact]
    public void A_task_opened_shows_the_transcript_its_list_does_not_hold()
    {
        var detail = Open("implement");

        Assert.Contains("said-in-the-transcript", detail.Find(".transcript-scroll").TextContent);
    }

    [Fact]
    public void A_task_opened_shows_the_output_of_a_check_its_list_does_not_hold()
    {
        var detail = Open("check");

        Assert.Contains("said-in-the-check", detail.Find("pre.output").TextContent);
    }
}
