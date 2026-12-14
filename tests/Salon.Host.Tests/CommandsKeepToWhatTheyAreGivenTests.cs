namespace Salon.Host.Tests;

public class CommandsKeepToWhatTheyAreGivenTests
{
    [Fact]
    public void No_command_reads_the_processes_working_folder_or_writes_to_its_console()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "Salon.slnx")))
        {
            root = root.Parent;
        }

        // Composition.cs is where the process's own are handed to a command that is started from a shell.
        // The program's own files are at the top of its folder; those below it are what a build put there.
        var found = Directory.EnumerateFiles(Path.Combine(root.FullName, "src", "Salon.Cli"), "*.cs")
            .Where(file => Path.GetFileName(file) != "Composition.cs")
            .SelectMany(file => File.ReadLines(file).Select((line, at) => (File: Path.GetFileName(file), At: at + 1, Line: line.Trim())))
            .Where(l => new[] { "Console.", "GetCurrentDirectory", "Environment.CurrentDirectory" }.Any(l.Line.Contains))
            .Select(l => $"{l.File}:{l.At} {l.Line}");

        Assert.Empty(found);
    }
}
