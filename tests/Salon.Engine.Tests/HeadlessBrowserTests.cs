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
        var held = HeldTree(id);
        Assert.True(held.Count > 1, "The browser was expected to have started processes of its own.");

        await browser.DisposeAsync();

        var alive = Running(held);
        held.ForEach(p => p.Process.Dispose());
        Assert.Empty(alive);
    }

    [Fact]
    public async Task A_disposed_browser_leaves_nothing_it_started_outside_its_job()
    {
        // Elsewhere there is no job.
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        // A probe stands for the browser: what a real one starts outside the job, and for how long, goes by which it is.
        await using var browser = BrowserProcess.Start("dotnet", [QueueProbes.ProbePath(), "parent", Probes.Signal("outside")]);
        Tracked.Add((browser.Process.Id, ProcessIdentity.StartOf(browser.Process.Id)));
        Assert.NotEqual(0, browser.Job);
        LetBreakAway(browser.Job);

        Probes.LetGo("outside");
        Probes.WaitForFile("outside", "granted");
        var id = int.Parse(File.ReadAllText(Probes.Signal("outside") + ".granted"), CultureInfo.InvariantCulture);
        Tracked.Add((id, ProcessIdentity.StartOf(id)));
        using var outside = Process.GetProcessById(id);
        Assert.True(IsProcessInJob(outside.SafeHandle.DangerousGetHandle(), browser.Job, out var inJob));
        Assert.False(inJob, "The process was to be outside the browser's job.");
        Assert.False(outside.HasExited, "The process outside the job ended before the browser was disposed.");

        await browser.DisposeAsync();

        Assert.True(outside.WaitForExit(0), $"The process {id}, outside the browser's job, is left.");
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

    [Fact]
    public async Task A_profile_left_by_a_killed_starter_is_removed_at_the_next_start_and_a_living_browsers_is_not()
    {
        var (starter, browser, left) = StartElsewhere("left");
        var (other, _, living) = StartElsewhere("living");
        await using var own = await StartAsync(NewProfile());

        Assert.True(Directory.Exists(left));
        KillAndAwaitTree(starter, browser);

        await using var next = await StartAsync(NewProfile());

        AwaitRemoval(left);
        Assert.False(other.HasExited, $"The starter of the living browser, of {living}, has ended.");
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
        var held = HeldTree(browser);
        QueueProbes.Kill(starter);
        AwaitEnd(held);
    }

    /// <summary>
    /// Has what the job's members start from now on stay out of it, as Windows keeps Edge's identity helper out of the
    /// browser's. The job still ends its members with its last handle.
    /// </summary>
    private static void LetBreakAway(nint job)
    {
        const int extendedLimitInformation = 9, flagsAt = 16;
        const uint silentBreakaway = 0x1000, killOnJobClose = 0x2000;
        // The system's JOBOBJECT_EXTENDED_LIMIT_INFORMATION, of which only the flags are set.
        var limits = new byte[IntPtr.Size == 8 ? 144 : 112];
        BitConverter.GetBytes(silentBreakaway | killOnJobClose).CopyTo(limits, flagsAt);
        Assert.True(SetInformationJobObject(job, extendedLimitInformation, limits, limits.Length), "The job's limits were not set.");
    }

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(nint job, int infoClass, byte[] info, int length);

    private static void AwaitRemoval(string profile)
    {
        try
        {
            QueueProbes.WaitFor(() => !Directory.Exists(profile), $"{profile} to be removed");
        }
        catch (TimeoutException e) when (Directory.Exists(profile))
        {
            var left = Directory.EnumerateFileSystemEntries(profile).Select(Path.GetFileName);
            throw new TimeoutException($"{e.Message} Left in it: {string.Join(", ", left)}.");
        }
    }
}

[Trait("Tier", "process")]
public sealed class HeadlessBrowserKilledStarterTests : BrowsersStarted
{
    [Fact]
    public void A_browser_whose_starter_is_killed_leaves_no_process_in_its_job()
    {
        var (starter, browser, _) = StartElsewhere("killed");
        // What Windows keeps out of the job, as it does Edge's identity helper, is left to end by itself. Elsewhere
        // there is no job, and the whole tree is ended.
        var held = OperatingSystem.IsWindows() ? HeldMembers(starter, "killed") : HeldTree(browser);
        Assert.True(held.Count > 1, "The browser was expected to have started processes of its own.");

        QueueProbes.Kill(starter);

        AwaitEnd(held);
    }

    /// <summary>
    /// The processes in the browser's job, each held. The job is the starter's: its handle, which the probe writes
    /// down, is copied here to ask by, and closed again before this returns, since the job ends with its last handle.
    /// </summary>
    private List<(Process Process, string Name)> HeldMembers(Process starter, string signal)
    {
        const uint sameAccess = 2;
        var theirs = nint.Parse(File.ReadAllText(Probes.Signal(signal) + ".job"), CultureInfo.InvariantCulture);
        using var self = Process.GetCurrentProcess();
        Assert.True(DuplicateHandle(starter.Handle, theirs, self.Handle, out var job, 0, false, sameAccess), "The starter's job was not reached.");
        try
        {
            var members = new List<(Process Process, string Name)>();
            // Of every process, since one whose parent has ended is in the job and not in the tree.
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    if (Held(process.Id) is { } held && IsProcessInJob(held.SafeHandle.DangerousGetHandle(), job, out var inJob) && inJob)
                    {
                        members.Add((held, Name(held)));
                        Tracked.Add((held.Id, ProcessIdentity.StartOf(held.Id)));
                    }
                }
            }

            return members;
        }
        finally
        {
            CloseHandle(job);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern bool DuplicateHandle(nint fromProcess, nint handle, nint toProcess, out nint copy, uint access, bool inherit, uint options);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}

/// <summary>The browsers a test starts, itself or by a probe, and what is cleared away after it.</summary>
public abstract class BrowsersStarted : IAsyncLifetime
{
    private readonly List<string> _profiles = [];

    private protected QueueProbes Probes { get; } = new();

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
        Probes.Dispose();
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
        var owner = Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
        foreach (var argument in new[] { QueueProbes.ProbePath(), "browser", Executable, profile, Probes.Signal(signal), owner })
        {
            info.ArgumentList.Add(argument);
        }

        var starter = Probes.Track(Process.Start(info)!);
        Probes.WaitForFile(signal, "granted");
        var browser = int.Parse(File.ReadAllText(Probes.Signal(signal) + ".granted"), CultureInfo.InvariantCulture);
        Tracked.Add((browser, ProcessIdentity.StartOf(browser)));
        return (starter, browser, profile);
    }

    protected static Process? Held(int id)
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

    protected static string Name(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch (InvalidOperationException)
        {
            return "(ended)";
        }
    }

    /// <summary>The tree's processes, each held by its handle, with its name while it still has one.</summary>
    protected List<(Process Process, string Name)> HeldTree(int root) =>
        // A short-lived one may have ended since it was found.
        [.. Tree(root).Select(p => Held(p.Id)).OfType<Process>().Select(p => (p, Name(p)))];

    /// <summary>Waits for processes whose starter has been killed, and names those left when the wait runs out.</summary>
    protected static void AwaitEnd(List<(Process Process, string Name)> held)
    {
        try
        {
            // With its starter gone, nothing hurries the browser's end, and on busy processors it has taken over a minute.
            QueueProbes.WaitFor(() => Running(held).Count == 0, "the browser's processes to end", 180);
        }
        catch (TimeoutException e)
        {
            throw new TimeoutException($"{e.Message} Left: {string.Join(", ", Running(held))}.");
        }

        held.ForEach(p => p.Process.Dispose());
    }

    /// <summary>By the handle: a process that has its exit code may not yet have closed its files.</summary>
    protected static List<string> Running(List<(Process Process, string Name)> held) =>
        [.. held.Where(p => !p.Process.WaitForExit(0)).Select(p => $"{p.Name} {p.Process.Id}")];

    [DllImport("kernel32.dll")]
    protected static extern bool IsProcessInJob(nint process, nint job, out bool result);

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
