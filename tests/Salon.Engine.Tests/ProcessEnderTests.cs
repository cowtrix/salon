using System.Diagnostics;

namespace Salon.Engine.Tests;

/// <summary>The ending of a real process tree.</summary>
[Trait("Tier", "process")]
public sealed class ProcessEnderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_process_is_ended_with_what_it_started_but_for_what_is_spared(bool spare)
    {
        var info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", "/c ping -n 60 127.0.0.1 > nul")
            : new ProcessStartInfo("sh", ["-c", "sleep 60; true"]);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        using var parent = Process.Start(info)!;
        var childName = OperatingSystem.IsWindows() ? "ping" : "sleep";
        Process? child = null;
        try
        {
            for (var waited = 0; child is null && waited < 200; waited++)
            {
                await Task.Delay(50);
                var id = BrowserProcess.Parents().Where(p => p.Parent == parent.Id).Select(p => p.Id)
                    .FirstOrDefault(found => Process.GetProcesses().Any(p => p.Id == found && p.ProcessName.Equals(childName, StringComparison.OrdinalIgnoreCase)));
                child = id == 0 ? null : Process.GetProcessById(id);
            }

            Assert.NotNull(child);
            var spared = spare ? new[] { new TaskOwner(child.Id, ProcessIdentity.StartOf(child)) } : [];

            // What is spared runs on and is not counted as left.
            Assert.Empty(new ProcessEnder().End(new TaskOwner(parent.Id, ProcessIdentity.StartOf(parent)), spared));

            Assert.True(parent.HasExited);
            Assert.Equal(!spare, child.HasExited);
        }
        finally
        {
            child?.Kill();
            child?.Dispose();
            if (!parent.HasExited)
            {
                parent.Kill(entireProcessTree: true);
            }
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
