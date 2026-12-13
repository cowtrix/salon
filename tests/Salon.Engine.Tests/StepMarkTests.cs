using Salon.Providers;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class StepMarkTests
{
    [Fact]
    public async Task A_command_salon_runs_for_a_step_is_marked_as_inside_one()
    {
        var line = OperatingSystem.IsWindows() ? $"echo %{StepMark.Variable}%" : $"echo ${StepMark.Variable}";

        var result = await new ShellCommandRunner(new Salon.SourceControl.Simulated.SimulatedSourceControl()).RunAsync(new CommandRequest(line, Path.GetTempPath(), TimeSpan.FromMinutes(1)), CancellationToken.None);

        Assert.Equal(StepMark.Value, result.Output.Trim());
    }
}
