using Salon.Core;

namespace Salon.Core.Tests;

internal static class ForbiddenFixture
{
    public static object[] Clock() =>
        [DateTime.UtcNow, DateTime.Now, DateTimeOffset.UtcNow, DateTimeOffset.Now, Environment.TickCount, Environment.TickCount64, TimeProvider.System];

    public static object?[] Variables() => [Environment.GetEnvironmentVariable("PATH"), Environment.GetEnvironmentVariables()];

    public static bool Network() => System.Net.IPAddress.TryParse("127.0.0.1", out _);

    public static object[] Files(string path) =>
    [
        File.Exists(path), Directory.Exists(path), new FileStream(path, FileMode.Open), new FileInfo(path),
        new DirectoryInfo(path), new StreamReader(path), new StreamWriter(path), Path.GetTempPath(),
    ];

    public static object[] Processes() => [System.Diagnostics.Process.GetCurrentProcess(), new System.Diagnostics.Stopwatch()];

    public static object[] Chance() => [Guid.NewGuid(), new Random(1), Task.Delay(0), new Timer(_ => { }), new PeriodicTimer(TimeSpan.FromSeconds(1))];
}

public class ArchitectureTests
{
    [Fact]
    public void Core_references_no_other_salon_project()
    {
        var references = typeof(Workflow).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.DoesNotContain(references, name => name.StartsWith("Salon", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Core_does_no_io_and_reads_no_clock()
    {
        Assert.Empty(ForbiddenApiScanner.Scan(typeof(Workflow).Assembly.Location));
    }

    [Fact]
    public void The_scanner_finds_forbidden_calls_in_this_test_assembly()
    {
        var hits = ForbiddenApiScanner.Scan(typeof(ArchitectureTests).Assembly.Location);

        string[] expected =
        [
            "System.DateTime::get_Now", "System.DateTime::get_UtcNow",
            "System.DateTimeOffset::get_Now", "System.DateTimeOffset::get_UtcNow",
            "System.Environment::GetEnvironmentVariable", "System.Environment::GetEnvironmentVariables",
            "System.Environment::get_TickCount", "System.Environment::get_TickCount64",
            "System.IO.Path::GetTempPath",
            "System.IO.File", "System.IO.Directory", "System.IO.FileStream", "System.IO.FileInfo", "System.IO.DirectoryInfo",
            "System.IO.StreamReader", "System.IO.StreamWriter",
            "System.Diagnostics.Process", "System.Diagnostics.Stopwatch", "System.TimeProvider",
            "System.Net.IPAddress",
            "System.Guid::NewGuid", "System.Random", "System.Threading.Tasks.Task::Delay",
            "System.Threading.Timer", "System.Threading.PeriodicTimer",
        ];

        Assert.All(expected, name => Assert.Contains(name, hits));
    }
}
