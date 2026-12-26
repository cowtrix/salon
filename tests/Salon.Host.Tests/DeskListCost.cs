using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Xunit.Abstractions;

namespace Salon.Host.Tests;

/// <summary>
/// Prints what the first <c>list_tasks</c> of a new room costs on real git with about 1,000 merged tasks, most of them
/// landed in squashes. The aim is two seconds; nothing fails for a figure.
/// </summary>
[Trait("Tier", "slow")]
public sealed class DeskListCost(ITestOutputHelper output) : IDisposable
{
    private readonly TestRepo _repo = new();
    private readonly string _data = Directory.CreateTempSubdirectory("salon-desk-cost-").FullName;

    public void Dispose()
    {
        Directory.Delete(_data, recursive: true);
        _repo.Dispose();
    }

    [Fact]
    public async Task The_first_list_of_a_desk_with_a_thousand_merged_tasks()
    {
        var work = LargeWorld.AddMerged(
            _repo.Root, _repo.Write, TestRepo.DefaultConfig.Models, _repo.Git("rev-parse", "HEAD").Trim(), Import,
            direct: 40, landings: 74, tasksEach: 9);
        _repo.Git("update-ref", "HEAD", work.Head);
        var room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

        var watch = new Stopwatch();

        const string Variable = "GIT_TRACE2_EVENT";
        var traces = Directory.CreateDirectory(Path.Combine(_data, "traces")).FullName;
        var old = Environment.GetEnvironmentVariable(Variable);
        string list;
        try
        {
            Environment.SetEnvironmentVariable(Variable, traces);
            watch.Restart();
            list = (await room.Tools(TestEngine.Conversations()).CallAsync(Desk.ListTasks, [], CancellationToken.None)).Text;
            watch.Stop();
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, old);
        }

        var first = watch.Elapsed;

        // The files above were never read before. Another new room shows what is left once they have been.
        var other = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);
        watch.Restart();
        await other.Tools(TestEngine.Conversations()).CallAsync(Desk.ListTasks, [], CancellationToken.None);
        var second = watch.Elapsed;

        // Much of the call is reading the logs, so that is timed by itself too.
        watch.Restart();
        var tasks = room.Tasks();
        var logs = watch.Elapsed;

        Assert.Equal(work.Tasks.Count, tasks.Count);
        Assert.Contains("its work is NOT in the last commit", list);
        Assert.DoesNotContain("could not be checked", list);

        var (processes, time) = Traced(traces);
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{tasks.Count} merged tasks. First list_tasks: {first.TotalMilliseconds:F0} ms, {processes} git processes, {time * 1000:F0} ms in git. In another new room, the files read before: {second.TotalMilliseconds:F0} ms. Reading the task logs once: {logs.TotalMilliseconds:F0} ms."));
    }

    /// <summary>The processes git traced, without those git itself started, and the time they ran.</summary>
    private static (int Processes, double Seconds) Traced(string folder)
    {
        var (processes, seconds) = (0, 0.0);
        foreach (var file in Directory.EnumerateFiles(folder))
        {
            foreach (var line in File.ReadLines(file))
            {
                using var parsed = JsonDocument.Parse(line);
                var root = parsed.RootElement;

                // A process started by git has its parent's id before its own, with a slash between.
                if (root.GetProperty("sid").GetString()!.Contains('/', StringComparison.Ordinal))
                {
                    break;
                }

                var happened = root.GetProperty("event").GetString();
                processes += happened == "start" ? 1 : 0;
                seconds += happened == "atexit" ? root.GetProperty("t_abs").GetDouble() : 0;
            }
        }

        return (processes, seconds);
    }

    /// <summary>Makes all the commits with one git process.</summary>
    private Dictionary<string, string> Import(string start, IReadOnlyList<(string Name, string[] Parents)> commits)
    {
        var marks = Path.Combine(_data, "marks");
        var number = commits.Select((commit, i) => (commit.Name, Mark: $":{i + 1}")).ToDictionary(c => c.Name, c => c.Mark);
        number["start"] = start;
        var stream = new StringBuilder();
        foreach (var (name, parents) in commits)
        {
            stream.Append(CultureInfo.InvariantCulture, $"commit refs/heads/made\nmark {number[name]}\ncommitter a <a@localhost> 0 +0000\ndata {name.Length}\n{name}\nfrom {number[parents[0]]}\n");
            foreach (var parent in parents.Skip(1))
            {
                stream.Append(CultureInfo.InvariantCulture, $"merge {number[parent]}\n");
            }

            stream.Append('\n');
        }

        using var git = Process.Start(new ProcessStartInfo("git", ["fast-import", "--quiet", "--force", $"--export-marks={marks}"])
        {
            WorkingDirectory = _repo.Root,
            RedirectStandardInput = true,
            UseShellExecute = false,
        })!;
        git.StandardInput.Write(stream.ToString());
        git.StandardInput.Close();
        git.WaitForExit();
        Assert.Equal(0, git.ExitCode);

        // Each line is ":<mark> <id>".
        var made = File.ReadAllLines(marks).Select(line => line.Split(' ')).ToDictionary(parts => parts[0], parts => parts[1]);
        return number.ToDictionary(named => named.Key, named => made.GetValueOrDefault(named.Value, named.Value));
    }
}
