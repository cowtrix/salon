using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>Two real `salon task` processes over one data folder, so over one queue file.</summary>
[Trait("Tier", "process")]
public class TwoDriverQueueTests
{
    private static Process StartTask(TestRepo repo, string home, string script, string id)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in (string[])[HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", id, "--wait"])
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment[TestHome.Variable] = home;
        return Process.Start(info)!;
    }

    private static string[] ReadLog(string log)
    {
        try
        {
            using var stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    [Fact]
    public Task Two_driver_processes_with_whole_budget_checks_run_them_one_after_the_other() =>
        RunOneAfterTheOther(
            new Dictionary<string, int> { [ResourceNames.Memory] = 500, [ResourceNames.Processors] = 2 },
            (_, _, _) => { });

    [Fact]
    public Task Two_driver_processes_whose_checks_claim_nothing_declared_wait_for_each_others_measured_memory() =>
        RunOneAfterTheOther(
            null,
            (home, one, two) =>
            {
                // Each is estimated at 350 and a quarter, so two do not fit in a budget of 500.
                var runs = new CommandRuns(home);
                runs.Record(one.Root, CommandKinds.Check("build"), new MeasuredRun(350, 0, 1_000));
                runs.Record(two.Root, CommandKinds.Check("build"), new MeasuredRun(350, 0, 1_000));
            });

    /// <summary>Two tasks whose build checks may not run together, the budget being 500 MB and 2 processors.</summary>
    /// <param name="claim">What the build check declares; null for nothing declared.</param>
    /// <param name="before">Prepares the data folder and the two repositories before the tasks start.</param>
    private static async Task RunOneAfterTheOther(Dictionary<string, int>? claim, Action<string, TestRepo, TestRepo> before)
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(Path.Combine(home.Path, MachineBudget.FileName), "{ \"memoryMb\": 500, \"cpus\": 2 }");
        var log = Path.Combine(home.Path, "marks.txt");

        // The command's own lines say what order things happened in; the test notes when it first sees each one.
        var command = OperatingSystem.IsWindows()
            ? $"echo start>>\"{log}\" & ping -n 3 127.0.0.1 > nul & echo end>>\"{log}\""
            : $"echo start>>'{log}'; sleep 2; echo end>>'{log}'";
        var claims = new Dictionary<string, IReadOnlyDictionary<string, int>> { ["test"] = new Dictionary<string, int>() };
        if (claim is not null)
        {
            claims["build"] = claim;
        }

        var config = DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = command, ["test"] = PassingTest },
            CheckClaims = claims,
        };
        using var one = new TestRepo(config);
        using var two = new TestRepo(config);
        before(home.Path, one, two);
        var scriptOne = Path.Combine(one.Root, ".git", "fake-script.json");
        var scriptTwo = Path.Combine(two.Root, ".git", "fake-script.json");
        File.WriteAllText(scriptOne, Script(Passing).ToJson());
        File.WriteAllText(scriptTwo, Script(Passing).ToJson());

        var watch = Stopwatch.StartNew();
        List<Process> started = [];
        try
        {
            started.Add(StartTask(one, home.Path, scriptOne, "one"));
            started.Add(StartTask(two, home.Path, scriptTwo, "two"));
            var outputs = started.Select(p => Task.Run(async () => await p.StandardOutput.ReadToEndAsync() + await p.StandardError.ReadToEndAsync())).ToArray();

            var seenAt = new List<(string Line, TimeSpan At)>();
            var exits = Task.WhenAll(started.Select(p => p.WaitForExitAsync()));
            while (!exits.IsCompleted)
            {
                if (watch.Elapsed > TimeSpan.FromSeconds(120))
                {
                    throw new TimeoutException("The tasks did not end in two minutes.");
                }

                var lines = ReadLog(log);
                while (seenAt.Count < lines.Length)
                {
                    seenAt.Add((lines[seenAt.Count], watch.Elapsed));
                }

                await Task.Delay(20);
            }

            var text = await Task.WhenAll(outputs);
            var final = ReadLog(log);
            while (seenAt.Count < final.Length)
            {
                seenAt.Add((final[seenAt.Count], watch.Elapsed));
            }

            for (var i = 0; i < 2; i++)
            {
                Assert.True(started[i].ExitCode == 0, text[i]);
            }

            var report = string.Join(" | ", seenAt.Select(s => $"{s.Line}@{s.At.TotalSeconds:F2}"));
            Console.WriteLine($"log: {report}; both ended at {watch.Elapsed.TotalSeconds:F1}s");

            // No overlap: a second start before the first end would put two starts together.
            Assert.True(seenAt.Select(s => s.Line).SequenceEqual(["start", "end", "start", "end"]), report);

            // The command waits about two seconds, and the second began no sooner than the first ended.
            Assert.True((seenAt[1].At - seenAt[0].At).TotalSeconds >= 1.5, $"The first check did not wait: {report}");
            Assert.True((seenAt[2].At - seenAt[1].At).TotalSeconds >= -0.1, $"The second began before the first ended: {report}");
            Assert.True((seenAt[3].At - seenAt[2].At).TotalSeconds >= 1.5, $"The second check did not wait: {report}");

            foreach (var (repo, id) in new[] { (one, "one"), (two, "two") })
            {
                var checks = repo.Events(id).OfType<CheckResult>().Where(c => c.Name == "build").ToList();
                Assert.Single(checks);
                Assert.All(checks, c => Assert.Equal(0, c.ExitCode));
            }
        }
        finally
        {
            foreach (var process in started)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                process.WaitForExit(10_000);
                process.Dispose();
            }
        }
    }
}
