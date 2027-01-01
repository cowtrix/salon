// A process for the resource queue's tests to start, claim in, and kill. It ends by itself, so that a test that
// fails leaves nothing running: after a minute, or in `browser` when the test process ends.
//
//   hold   <data> <budgetMb> <budgetCpus> <claimMb> <claimCpus> <signal> <holdMs>
//          claims, writes <signal>.granted, holds for holdMs (or until <signal>.release when it is below zero),
//          lets go, writes <signal>.released and ends.
//   driver <data> <budgetMb> <budgetCpus> <claimMb> <claimCpus> <signal> <job|nojob>
//          claims, starts a command (this program in `sleep`), attaches it to the claim, writes the command's
//          process id to <signal>.granted and waits to be killed. With `job` on Windows the command ends with this
//          process, as it does with a salon driver.
//   sleep  <signal>   a command: waits for <signal>.release.
//   parent <signal>   stands for a browser: waits for <signal>.release, starts this program in `sleep`, writes that
//          one's process id to <signal>.granted and waits to be killed.
//   record <data> <repository> <kind> <count> <go>
//          waits for <go> to exist, then records <count> runs of <kind>, of 1 to <count> MB, one after another.
//   browser <executable> <profile> <signal> <owner>
//          starts a headless browser, opens a tab, writes the handle of the browser's job to <signal>.job and its
//          process id to <signal>.granted, and waits to be killed, or for the process <owner> to end: a test may need
//          its browser for longer than a minute.
//
// Times written are UTC ticks.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Salon.Core;
using Salon.Engine;

var lifetime = Stopwatch.StartNew();

if (args is ["sleep", var sleepSignal])
{
    while (!File.Exists(sleepSignal + ".release") && lifetime.Elapsed < TimeSpan.FromSeconds(60))
    {
        Thread.Sleep(25);
    }

    return 0;
}

if (args is ["parent", var parentSignal])
{
    while (!File.Exists(parentSignal + ".release") && lifetime.Elapsed < TimeSpan.FromSeconds(60))
    {
        Thread.Sleep(25);
    }

    using var child = StartSleeper(parentSignal + ".child");
    Announce(parentSignal, child.Id.ToString());
    while (lifetime.Elapsed < TimeSpan.FromSeconds(60))
    {
        Thread.Sleep(50);
    }

    return 3;
}

if (args is ["record", var runsData, var repository, var kind, var countText, var go])
{
    while (!File.Exists(go) && lifetime.Elapsed < TimeSpan.FromSeconds(60))
    {
        Thread.Sleep(5);
    }

    var runs = new CommandRuns(runsData);
    for (var i = 1; i <= int.Parse(countText); i++)
    {
        runs.Record(repository, kind, new MeasuredRun(i, 0, 1));
    }

    return 0;
}

if (args is ["browser", var executable, var profile, var browserSignal, var owner])
{
    // Held from the start, so that the id is not another process's by the time it is waited for.
    using var starter = Process.GetProcessById(int.Parse(owner));
    _ = starter.SafeHandle;
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
    var browser = await HeadlessBrowser.StartAsync(executable, profile, null, deadline.Token);
    await using var tab = await browser.OpenTabAsync(deadline.Token);
    // The job's handle as it is numbered in this process, by which a test reads the job's members.
    File.WriteAllText(browserSignal + ".job", Started(browser)!.Job.ToString());
    Announce(browserSignal, browser.ProcessId.ToString());
    starter.WaitForExit();
    return 3;
}

if (args.Length != 8)
{
    return 2;
}

var data = args[1];
var budget = ResourceBudget.Of(int.Parse(args[2]), int.Parse(args[3]));
var claim = new Dictionary<string, int> { [ResourceNames.Memory] = int.Parse(args[4]), [ResourceNames.Processors] = int.Parse(args[5]) };
var signal = args[6];
var queue = new ResourceQueue(data, budget, TimeProvider.System, poll: TimeSpan.FromMilliseconds(20));
using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));

switch (args[0])
{
    case "hold":
    {
        var holdMs = int.Parse(args[7]);
        using var held = await queue.ClaimAsync(new ResourceRequest("probe", signal, "hold", claim, () => false), stop.Token);
        Announce(signal, DateTime.UtcNow.Ticks.ToString());
        var hold = Stopwatch.StartNew();
        while (holdMs < 0 ? !File.Exists(signal + ".release") : hold.ElapsedMilliseconds < holdMs)
        {
            if (lifetime.Elapsed > TimeSpan.FromSeconds(60))
            {
                return 3;
            }

            Thread.Sleep(10);
        }

        File.WriteAllText(signal + ".released", DateTime.UtcNow.Ticks.ToString());
        return 0;
    }

    case "driver":
    {
        if (args[7] == "job")
        {
            Job.EndWithThisProcess();
        }

        using var held = await queue.ClaimAsync(new ResourceRequest("probe", signal, "driver", claim, () => false), stop.Token);
        using var command = StartSleeper(signal);
        held.Attach(command);
        Announce(signal, command.Id.ToString());
        while (lifetime.Elapsed < TimeSpan.FromSeconds(60))
        {
            Thread.Sleep(50);
        }

        return 3;
    }

    default:
        return 2;
}

static Process StartSleeper(string signal)
{
    var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
    info.ArgumentList.Add(typeof(Job).Assembly.Location);
    info.ArgumentList.Add("sleep");
    info.ArgumentList.Add(signal);
    return Process.Start(info)!;
}

[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_process")]
static extern ref BrowserProcess? Started(HeadlessBrowser browser);

// A test reads <signal>.granted as soon as it is there, so it is there only whole.
static void Announce(string signal, string text)
{
    File.WriteAllText(signal + ".writing", text);
    File.Move(signal + ".writing", signal + ".granted");
}

/// <summary>What salon's ChildProcesses does on Windows: the processes this one starts end with it.</summary>
internal static class Job
{
    private static nint _job;

    public static void EndWithThisProcess()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        _job = CreateJobObjectW(0, null);
        var limits = new ExtendedLimits { Basic = { LimitFlags = 0x2000 } };
        using var self = Process.GetCurrentProcess();
        if (_job == 0 || !SetInformationJobObject(_job, 9, ref limits, Marshal.SizeOf<ExtendedLimits>()) || !AssignProcessToJobObject(_job, self.Handle))
        {
            throw new InvalidOperationException("The job object could not be made.");
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimits info, int length);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(nint job, nint process);

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong A, B, C, D, E, F;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters Io;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }
}
