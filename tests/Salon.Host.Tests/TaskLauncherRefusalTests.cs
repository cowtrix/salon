using Salon.Core;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

// Each test here starts the stand-in.
[Trait("Tier", "process")]
public class TaskLauncherRefusalTests
{
    [Fact]
    public async Task A_codex_task_started_from_the_page_with_a_claude_model_id_is_refused_and_nothing_is_launched_or_written()
    {
        using var launch = new SimulatedLaunch(provider: "codex");
        launch.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "codex",
            Models = new Dictionary<string, string> { ["cheap"] = "claude-haiku", ["strong"] = "claude-opus-4", ["verifier"] = "claude-sonnet" },
        });

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        Assert.Contains("claude-opus-4", outcome.Message);
        Assert.Contains("'codex'", outcome.Message);
        Assert.Contains("'claude-code'", outcome.Message);
        Assert.Empty(launch.StandIn.Launches);
        Assert.False(Directory.Exists(launch.Repo.TasksDirectory) && Directory.GetFileSystemEntries(launch.Repo.TasksDirectory).Length > 0);
    }
}
