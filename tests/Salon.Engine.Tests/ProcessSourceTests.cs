using System.Text.RegularExpressions;

namespace Salon.Engine.Tests;

public class ProcessSourceTests
{
    // A process of the system's, however it is started: by the framework or by the system's own call.
    private static readonly Regex Started =
        new(@"\bProcess\.Start\b|\bnew\s+(?:System\.Diagnostics\.)?Process\b(?!\w)|\bProcess\??\s+\w+\s*=\s*new\s*\(|\bCreateProcess\w*\s*\(");

    // What a process is started from. Made anywhere else, it is a start waiting to happen.
    private static readonly Regex StartInformation = new(@"\bnew\s+(?:System\.Diagnostics\.)?ProcessStartInfo\b|\bProcessStartInfo\??\s+\w+\s*=\s*new\s*\(");

    // What the command runner runs, called around it.
    private static readonly Regex AroundTheRunner = new(@"\bRunShellAsync\b");

    private static readonly string[] MayStart =
    [
        // What the command runner runs.
        "ToolProcess.cs",
        // The page's server: it serves while the page is looked at, so it is not a command that runs to its end.
        "PageLooker.cs",
        // The browser: salon talks to it while it runs, and ends it with a job of its own.
        "BrowserProcess.cs",
    ];

    [Fact]
    public void The_engine_starts_no_process_but_through_the_command_runner()
    {
        Assert.Empty(SalonSources.InTheEngine([Started], MayStart));
        // Shell.cs makes the start information of a project's command line, and starts nothing.
        Assert.Empty(SalonSources.InTheEngine([StartInformation], [.. MayStart, "Shell.cs"]));
        Assert.Empty(SalonSources.InTheEngine([AroundTheRunner], "ToolProcess.cs", "CommandRunner.cs"));
    }
}
