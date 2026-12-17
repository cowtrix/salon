using System.Text.RegularExpressions;
using Salon.Cli;

namespace Salon.Host.Tests;

public class DetachedCommandSourceTests
{
    [Fact]
    public void Every_command_the_launcher_starts_detached_is_one_salon_takes_that_way()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        // The launcher writes each command's arguments as a literal list, the command being the word after Detached.
        var source = File.ReadAllText(Path.Combine(directory.FullName, "src", "Salon.Cli", "TaskLauncher.cs"));
        var commands = Regex.Matches(source, "\\bDetached, \"([a-z]+)\"").Select(m => m.Groups[1].Value).Distinct().ToList();

        Assert.Contains("specialist", commands);
        Assert.All(commands, command => Assert.True(Program.TakesDetached(command), $"salon does not take --detached before '{command}'."));
    }
}
