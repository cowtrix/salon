using Salon.Core;

namespace Salon.Engine.Tests;

public sealed class CopyToolLinkTests
{
    // Makes a real junction with cmd on Windows: a process test.
    [Trait("Tier", "process")]
    [Fact]
    public async Task A_link_at_on_the_way_to_or_inside_a_named_path_refuses_the_call()
    {
        var outside = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "kept.txt"), "kept");
        try
        {
            var (repo, _) = await CopyToolTests.Run(async bench =>
            {
                // With the system's separators: mklink takes a forward slash for the start of a switch.
                var link = Path.GetFullPath(bench.Full("src/art/link"));
                Link(link, outside);
                string[][] pairs =
                [
                    ["src/art/link", "src/taken"],
                    ["src/art/link/kept.txt", "src/taken.txt"],
                    ["src/art", "src/taken"],
                    ["src/existing.txt", "src/art/link/new.txt"],
                    ["src/existing.txt", "src/art/link"],
                ];
                foreach (var tool in new[] { CopyFiles.Copy, CopyFiles.Move })
                {
                    foreach (var pair in pairs)
                    {
                        var answer = await bench.Call(tool, pair);

                        Assert.True(answer.Refused, answer.Text);
                        Assert.Contains("link", answer.Text);
                        Assert.False(Path.Exists(bench.Full("src/taken")));
                        Assert.False(File.Exists(bench.Full("src/taken.txt")));
                        Assert.True(File.Exists(bench.Full("src/existing.txt")));
                        Assert.True(File.Exists(bench.Full("src/art/a.txt")));
                        Assert.Equal(["kept.txt"], Directory.EnumerateFileSystemEntries(outside).Select(Path.GetFileName));
                    }
                }

                Directory.Delete(link);
            });
            repo.Dispose();
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    private static void Link(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", ["/c", "mklink", "/J", link, target])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }
}
