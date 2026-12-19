using System.Diagnostics;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The ending of a real process tree.</summary>
[Trait("Tier", "process")]
public sealed class ProcessEnderTests
{
    /// <summary>A shell and the one program it waits for, which ends by itself within a minute.</summary>
    private static Process StartShell()
    {
        var info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", "/c ping -n 60 127.0.0.1 > nul")
            : new ProcessStartInfo("sh", ["-c", "sleep 60; true"]);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        return Process.Start(info)!;
    }

    private static async Task<Process?> ChildOf(Process parent)
    {
        var childName = OperatingSystem.IsWindows() ? "ping" : "sleep";
        Process? child = null;
        for (var waited = 0; child is null && waited < 200; waited++)
        {
            await Task.Delay(50);
            var id = BrowserProcess.Parents().Where(p => p.Parent == parent.Id).Select(p => p.Id)
                .FirstOrDefault(found => Process.GetProcesses().Any(p => p.Id == found && p.ProcessName.Equals(childName, StringComparison.OrdinalIgnoreCase)));
            child = id == 0 ? null : Process.GetProcessById(id);
        }

        return child;
    }

    private static void End(Process parent, Process? child)
    {
        child?.Kill();
        child?.Dispose();
        if (!parent.HasExited)
        {
            parent.Kill(entireProcessTree: true);
        }
    }

    // A real tree and a real ender, as what is under test is what the abort finds of it; the repository is simulated.
    [Fact]
    public async Task A_child_that_may_not_be_opened_is_named_by_each_abort_until_one_can_end_it()
    {
        using var data = new TempFolder();
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig);
        using var parent = StartShell();
        Process? child = null;
        try
        {
            child = await ChildOf(parent);
            Assert.NotNull(child);
            var reachable = false;
            var unreachable = child.Id;
            var ender = new ProcessEnder { MayOpen = id => reachable || id != unreachable };
            var moves = TestEngine.SimulatedPauseMoves(data.Path, repo.Root, repo.Source, ender);
            var key = RepositoryList.KeyFor(Path.GetFileName(Path.GetFullPath(repo.Root)), []);
            var desk = DeskRoom.Folder(data.Path, key);
            Directory.CreateDirectory(desk);
            // Names the shell as what gives the Desk its turn, as the holder of the turn writes itself down.
            File.WriteAllText(Path.Combine(desk, TaskLock.OwnerFile),
                JsonSerializer.Serialize(new { processId = parent.Id, startedAt = ProcessIdentity.StartOf(parent) }));

            var first = moves.Abort(PauseNode.Desk);
            var second = moves.Abort(PauseNode.Desk);

            Assert.All([first, second], move =>
            {
                Assert.True(move.Failed);
                Assert.Contains($"The Desk's turn: process {unreachable} could not be ended.", move.Lines);
            });
            Assert.True(parent.HasExited);
            Assert.False(child.HasExited);

            reachable = true;
            var third = moves.Abort(PauseNode.Desk);

            Assert.False(third.Failed, string.Join('\n', third.Lines));
            Assert.True(child.HasExited);
        }
        finally
        {
            End(parent, child);
        }
    }

    [Fact]
    public void A_process_of_the_system_that_may_not_be_opened_is_seen_to_run()
    {
        // Windows' own System process, which no program may open. It is only looked at.
        if (OperatingSystem.IsWindows())
        {
            Assert.True(new ProcessEnder().Runs(new TaskOwner(4, null)));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_process_is_ended_with_what_it_started_but_for_what_is_spared(bool spare)
    {
        using var parent = StartShell();
        Process? child = null;
        try
        {
            child = await ChildOf(parent);

            Assert.NotNull(child);
            var spared = spare ? new[] { new TaskOwner(child.Id, ProcessIdentity.StartOf(child)) } : [];

            // What is spared runs on and is not counted as left.
            Assert.Empty(new ProcessEnder().End(new TaskOwner(parent.Id, ProcessIdentity.StartOf(parent)), spared));

            Assert.True(parent.HasExited);
            Assert.Equal(!spare, child.HasExited);
        }
        finally
        {
            End(parent, child);
        }
    }

    [Fact]
    public void A_reused_id_and_the_process_that_asks_are_left_alone()
    {
        using var self = Process.GetCurrentProcess();
        var ender = new ProcessEnder();

        // Another process once had this id: it is gone, and this one is not it.
        Assert.Empty(ender.End(new TaskOwner(self.Id, ProcessIdentity.StartOf(self)!.Value.AddHours(-1)), []));
        Assert.Equal(self.Id, Assert.Single(ender.End(new TaskOwner(self.Id, ProcessIdentity.StartOf(self)), [])).ProcessId);
    }
}
