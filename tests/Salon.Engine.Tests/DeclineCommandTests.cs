using Salon.Core;

namespace Salon.Engine.Tests;

public class DeclineCommandTests
{
    [Fact]
    public async Task The_commands_from_before_decline_are_refused_as_an_unknown_one_is_and_nothing_is_done()
    {
        using var commanded = new CommandedRepo();
        var repo = commanded.Repo;
        var taskId = (await commanded.Start(SimulatedTestRepo.Script(CommandedRepo.Passing))).TaskId;
        var before = repo.Events(taskId).Count;
        var unknown = await commanded.Salon("nonsense");

        string[][] old =
        [
            ["abandon", taskId],
            ["abandon", taskId, "--reason", "no"],
            ["decide", taskId, "reject"],
            ["decide", taskId, "reject", "--reason", "no"],
            ["plan", "change", "TST-PL-1", "reject", "1"],
            ["plan", "decide", "TST-PL-1", "reject"],
            ["plan", "decide", "TST-PL-1", "reject", "--reason", "no"],
        ];
        foreach (var command in old)
        {
            var (exitCode, output) = await commanded.Salon(command);

            Assert.NotEqual(0, unknown.ExitCode);
            Assert.Equal(unknown.ExitCode, exitCode);
            Assert.Equal(unknown.Output, output);
        }

        Assert.Equal(before, repo.Events(taskId).Count);
    }

    // There is no such plan here, so it is refused for that and not as an unknown command.
    [Fact]
    public async Task A_plan_change_is_declined_by_a_command_salon_knows()
    {
        using var commanded = new CommandedRepo();
        var unknown = await commanded.Salon("nonsense");

        var (_, output) = await commanded.Salon("plan", "change", "TST-PL-1", "decline", "1", "--reason", "no");

        Assert.NotEqual(unknown.Output, output);
    }
}
