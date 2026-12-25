using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Salon.Engine.Tests;

/// <summary>What is left of a browser, and of its profile, when the process that started it is killed.</summary>
[Trait("Tier", "process")]
public sealed class HeadlessBrowserTests : BrowsersStarted
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_disposed_browser_leaves_no_process_it_started(bool inJob)
    {
        // Elsewhere there is no job, and the two rows are one.
        if (!inJob && !OperatingSystem.IsWindows())
        {
            return;
        }

        var profile = NewProfile();
        await using var browser = BrowserProcess.Start(
            Executable, ["--headless=new", "--remote-debugging-port=0", $"--user-data-dir={profile}", "--no-first-run", "about:blank"], inJob);
        var id = browser.Process.Id;
        Tracked.Add((id, ProcessIdentity.StartOf(id)));
        QueueProbes.WaitFor(() => File.Exists(Path.Combine(profile, "DevToolsActivePort")), "the browser to be up");

        // A short-lived one may have ended since it was found.
        var held = Tree(id).Select(p => Held(p.Id)).OfType<Process>().ToList();
        Assert.True(held.Count > 1, "The browser was expected to have started processes of its own.");

        await browser.DisposeAsync();

        // At once, and by the handle: a process that has its exit code may not yet have closed its files.
        var alive = held.Where(p => !p.WaitForExit(0)).Select(p => p.Id).ToList();
        held.ForEach(p => p.Dispose());
        Assert.Empty(alive);
    }

    [Fact]
    public async Task A_disposed_browser_leaves_no_profile()
    {
        var profile = NewProfile();
        var browser = await StartAsync(profile);
        await using var tab = await browser.OpenTabAsync(CancellationToken.None);

        await browser.DisposeAsync();

        Assert.False(Directory.Exists(profile), $"{profile} is left.");
    }

    private static Process? Held(int id)
    {
        try
        {
            var process = Process.GetProcessById(id);
            _ = process.SafeHandle;
            return process;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    [Fact]
    public async Task A_profile_left_by_a_killed_starter_is_removed_at_the_next_start_and_a_living_browsers_is_not()
    {
        var (starter, browser, left) = StartElsewhere("left");
        var (_, _, living) = StartElsewhere("living");
        await using var own = await StartAsync(NewProfile());

        Assert.True(Directory.Exists(left));
        KillAndAwaitTree(starter, browser);

        await using var next = await StartAsync(NewProfile());

        QueueProbes.WaitFor(() => !Directory.Exists(left), $"{left} to be removed");
        Assert.True(File.Exists(Path.Combine(living, BrowserProfile.Mark)), $"{living} was touched.");
        Assert.True(File.Exists(Path.Combine(living, "DevToolsActivePort")), $"{living} was touched.");
        Assert.True(File.Exists(Path.Combine(own.Profile, BrowserProfile.Mark)), $"{own.Profile} was touched.");
        Assert.True(File.Exists(Path.Combine(own.Profile, "DevToolsActivePort")), $"{own.Profile} was touched.");
    }

    [Fact]
    public async Task A_left_profile_that_cannot_be_removed_fails_no_start_and_is_removed_at_a_later_one()
    {
        // Elsewhere an open file can be deleted.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var (starter, browser, left) = StartElsewhere("held");
        var file = Path.Combine(left, "held");
        using (new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            KillAndAwaitTree(starter, browser);

            await using var during = await StartAsync(NewProfile());

            Assert.True(File.Exists(file));
        }

        await using var later = await StartAsync(NewProfile());

        QueueProbes.WaitFor(() => !Directory.Exists(left), $"{left} to be removed");
    }

    [Fact]
    public async Task A_folder_put_where_a_left_profile_was_is_not_removed()
    {
        var (starter, browser, left) = StartElsewhere("replaced");
        var file = Path.Combine(left, "another's");
        // Held meanwhile by this test, so that no other start removes the folder before it is replaced.
        using (new FileStream(Path.Combine(left, "held"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            KillAndAwaitTree(starter, browser);
            File.WriteAllText(Path.Combine(left, BrowserProfile.Mark), "another");
            File.WriteAllText(file, "kept");
        }

        await using var next = await StartAsync(NewProfile());

        Assert.True(File.Exists(file));
    }

    [Fact]
    public void A_command_line_quotes_what_a_program_would_else_split_or_lose() => Assert.Equal(
        """plain "two words" "" "say \"so\"" C:\folder\ "C:\a folder\\" """.TrimEnd(),
        BrowserProcess.CommandLine(["plain", "two words", "", "say \"so\"", @"C:\folder\", @"C:\a folder\"]));

    private async Task<HeadlessBrowser> StartAsync(string profile)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        return await HeadlessBrowser.StartAsync(Executable, profile, null, deadline.Token);
    }

    /// <summary>
    /// Kills the starter and waits until the browser's processes have closed their files, which one that has its exit
    /// code may not yet have done.
    /// </summary>
    private void KillAndAwaitTree(Process starter, int browser)
    {
        var held = Tree(browser).Select(p => Held(p.Id)).OfType<Process>().ToList();
        QueueProbes.Kill(starter);
        // With its starter gone, nothing hurries the browser's end, and on busy processors it has taken over a minute.
        QueueProbes.WaitFor(() => held.TrueForAll(p => p.WaitForExit(0)), "the browser's processes to end", 180);
        held.ForEach(p => p.Dispose());
    }
}

// Flaky: it has failed twice on a busy machine, and reading does not show at which of its ends. In a class of its own,
// since a method of a class marked process stays in that tier's run whatever else it is marked.
[Trait("Tier", "flaky")]
public sealed class HeadlessBrowserKilledStarterTests : BrowsersStarted
{
    [Fact]
    public void A_browser_whose_starter_is_killed_leaves_no_process_of_its_tree()
    {
        var (starter, browser, _) = StartElsewhere("killed");
        var tree = Tree(browser);
        Assert.True(tree.Count > 1, "The browser was expected to have started processes of its own.");

        QueueProbes.Kill(starter);

        QueueProbes.WaitFor(() => !tree.Any(p => ProcessIdentity.IsAlive(p.Id, p.Started)), "the browser's processes to end");
    }
}

/// <summary>The browsers a test starts, itself or by a probe, and what is cleared away after it.</summary>
public abstract class BrowsersStarted : IAsyncLifetime
{
    private readonly QueueProbes _probes = new();
    private readonly List<string> _profiles = [];

    protected string Executable { get; } = HeadlessBrowser.FindBrowser() ?? "";

    /// <summary>The processes to be ended, where they still run, when the test is over.</summary>
    protected List<(int Id, DateTimeOffset? Started)> Tracked { get; } = [];

    public Task InitializeAsync()
    {
        Assert.True(Executable.Length > 0, "No Edge or Chrome was found on this machine.");
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _probes.Dispose();
        // Where the browser outlived its starter, which is what these tests are against.
        foreach (var (id, started) in Tracked.Where(p => ProcessIdentity.IsAlive(p.Id, p.Started)))
        {
            try
            {
                using var left = Process.GetProcessById(id);
                left.Kill(entireProcessTree: true);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
            }
        }

        foreach (var profile in _profiles)
        {
            await HeadlessBrowser.DiscardAsync(profile);
        }
    }

    protected string NewProfile()
    {
        // With a space, as a profile under a user's folder may have.
        var profile = Path.Combine(Path.GetTempPath(), $"salon-tests browser-{Guid.NewGuid():N}");
        _profiles.Add(profile);
        return profile;
    }

    /// <summary>A browser started by a probe, which a test may kill.</summary>
    protected (Process Starter, int Browser, string Profile) StartElsewhere(string signal)
    {
        var profile = NewProfile();
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        foreach (var argument in new[] { QueueProbes.ProbePath(), "browser", Executable, profile, _probes.Signal(signal) })
        {
            info.ArgumentList.Add(argument);
        }

        var starter = _probes.Track(Process.Start(info)!);
        _probes.WaitForFile(signal, "granted");
        var browser = int.Parse(File.ReadAllText(_probes.Signal(signal) + ".granted"), CultureInfo.InvariantCulture);
        Tracked.Add((browser, ProcessIdentity.StartOf(browser)));
        return (starter, browser, profile);
    }

    /// <summary>A process and its descendants, each with when it started.</summary>
    protected List<(int Id, DateTimeOffset? Started)> Tree(int root)
    {
        var parents = Parents();
        var tree = new List<(int Id, DateTimeOffset? Started)> { (root, ProcessIdentity.StartOf(root)) };
        for (var i = 0; i < tree.Count; i++)
        {
            var (parent, since) = tree[i];
            // One older than its parent's id was started by an earlier process of that id.
            tree.AddRange(parents.Where(p => p.Parent == parent)
                .Select(p => (p.Id, Started: ProcessIdentity.StartOf(p.Id)))
                .Where(child => child.Started >= since && !tree.Any(t => t.Id == child.Id)));
        }

        Tracked.AddRange(tree);
        return tree;
    }

    private static List<(int Id, int Parent)> Parents()
    {
        var parents = new List<(int Id, int Parent)>();
        if (OperatingSystem.IsWindows())
        {
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (NtQueryInformationProcess(process.Handle, 0, out var basic, Marshal.SizeOf<BasicInformation>(), out _) == 0)
                        {
                            parents.Add((process.Id, (int)basic.Parent));
                        }
                    }
                    catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // Another user's, or gone: neither is the browser's.
                    }
                }
            }

            return parents;
        }

        var info = new ProcessStartInfo("ps") { RedirectStandardOutput = true };
        foreach (var argument in new[] { "-A", "-o", "pid=", "-o", "ppid=" })
        {
            info.ArgumentList.Add(argument);
        }

        using var ps = Process.Start(info)!;
        while (ps.StandardOutput.ReadLine() is { } line)
        {
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            parents.Add((int.Parse(fields[0], CultureInfo.InvariantCulture), int.Parse(fields[1], CultureInfo.InvariantCulture)));
        }

        ps.WaitForExit();
        return parents;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(nint process, int infoClass, out BasicInformation info, int length, out int returned);

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicInformation
    {
        public nint ExitStatus;
        public nint Environment;
        public nint Affinity;
        public nint Priority;
        public nint Id;
        public nint Parent;
    }
}
