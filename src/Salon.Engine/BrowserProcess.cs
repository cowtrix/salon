using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Salon.Engine;

/// <summary>
/// A browser's process, tied to this one: however this one ends, the browser ends too, with what it started.
/// On Windows it is born in a job of its own that ends its members when this process, which alone holds it, is gone;
/// the job nests in any this process is in. Where the system refuses that, the browser is started untied.
/// Elsewhere a shell watches a pipe from this process and, once it closes, kills the browser and its descendants.
/// A descendant that has left the browser's tree by then is not found.
/// Disposing waits, at most <see cref="EndWait"/>, until what it ends has gone, so that no file is still held: the
/// job's members, where there is one, and the browser and the descendants it has when disposing begins.
/// Windows keeps some of those out of the job, as it does Edge's identity helper; where this process ends without
/// disposing, such a one is left to end by itself.
/// </summary>
internal sealed class BrowserProcess : IAsyncDisposable
{
    private const int BasicAccounting = 1;
    private const int ProcessIdList = 3;
    private const int ExtendedLimitInformation = 9;
    private const int SystemProcessInformation = 5;
    private const int InfoLengthMismatch = unchecked((int)0xC0000004);
    private const uint Synchronize = 0x00100000;
    private const uint QueryInformation = 0x0400;
    private const uint SetInformation = 0x0020;
    private const int TimeCritical = 15;
    private const uint KillOnJobClose = 0x2000;
    private const uint ExtendedStartupInfoPresent = 0x00080000;
    private const uint CreateNoWindow = 0x08000000;
    private const int UseStandardHandles = 0x100;
    private const nint JobList = 0x0002000D;
    private static readonly TimeSpan EndWait = TimeSpan.FromSeconds(30);

    /// <summary>Starts the watcher, which is given the shell's id, and then becomes the browser under that id.</summary>
    private const string Launch = """
        watch=$1; shift
        exec 3<&0
        /bin/sh -c "$watch" sh $$ <&3 3<&- >/dev/null 2>&1 &
        exec 3<&- </dev/null
        exec "$@"
        """;

    /// <summary>The start time tells the browser from a later process of its id. What is found is stopped first, so that it starts no more.</summary>
    private const string Watch = """
        began=$(ps -o lstart= -p "$1")
        cat >/dev/null
        [ -n "$began" ] && [ "$(ps -o lstart= -p "$1")" = "$began" ] || exit 0
        found=; next=$1
        while [ -n "$next" ]; do
            kill -STOP $next 2>/dev/null
            found="$found $next"
            next=$(ps -A -o pid= -o ppid= | awk -v of=" $(echo $next) " -v me=$$ '$1 != me && index(of, " " $2 " ") { print $1 }')
        done
        kill -KILL $found 2>/dev/null
        """;

    private readonly StreamWriter? _watched;
    private readonly nint _job;
    private bool _disposed;

    private BrowserProcess(Process process, nint job, StreamWriter? watched) => (Process, _job, _watched) = (process, job, watched);

    internal Process Process { get; }

    /// <summary>The job the browser was born in; 0 where it was started untied.</summary>
    internal nint Job => _job;

    /// <summary>Whether the browser was born in the job it was to be measured in.</summary>
    internal bool Measured { get; private init; }

    /// <summary>Starts the browser. What it prints is not read for anything.</summary>
    /// <param name="inJob">False starts it as where the system refuses the job.</param>
    /// <param name="within">
    /// A job that the browser's own is to be nested in, so that what the browser takes is counted there; 0 for none.
    /// Where the system refuses that, the browser is started in its own job alone.
    /// </param>
    internal static BrowserProcess Start(string executable, IReadOnlyList<string> arguments, bool inJob = true, nint within = 0)
    {
        if (inJob && OperatingSystem.IsWindows()
            && ((within != 0 ? StartInJob(executable, arguments, within) : null) ?? StartInJob(executable, arguments, 0)) is { } tied)
        {
            return tied;
        }

        var watching = !OperatingSystem.IsWindows();
        var info = new ProcessStartInfo(watching ? "/bin/sh" : executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in watching ? ["-c", Launch, "sh", Watch, executable, .. arguments] : arguments)
        {
            info.ArgumentList.Add(argument);
        }

        var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{executable}'.");
        _ = DrainAsync(process.StandardOutput);
        _ = DrainAsync(process.StandardError);
        if (!watching)
        {
            process.StandardInput.Close();
        }

        return new BrowserProcess(process, 0, watching ? process.StandardInput : null);
    }

    /// <summary>Ends the browser with everything it started.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_job != 0)
        {
            // Found while their parents live.
            var tree = Tree(Process);
            // The job's members are held before this first yields, so before any is ended one by one.
            var job = EndJobAsync(_job);
            tree.ForEach(Kill);
            await Task.WhenAll(job, GoneAsync(tree));
            tree.ForEach(member => member.Dispose());
            Process.Dispose();
        }
        else
        {
            await HeadlessBrowser.EndAsync(Process);
        }

        _watched?.Dispose();
        if (_job != 0)
        {
            CloseHandle(_job);
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            // It has ended, or may not be stopped.
        }
    }

    /// <summary>
    /// Ends the job's members and waits for them. A member is waited for by its handle, which is signalled only once
    /// its files are closed; its exit code is set, and the job may count it no longer, before that.
    /// </summary>
    private static async Task EndJobAsync(nint job)
    {
        var members = new Dictionary<int, nint>();
        await UntilAsync(() =>
        {
            Hold();
            TerminateJobObject(job, 1);
            // Again at once, for one started since the members were read.
            Hold();
            var ending = members.Values.Where(member => WaitForSingleObject(member, 0) != 0).ToList();
            ending.ForEach(Hurry);
            return ending.Count == 0 && Active(job) == 0;
        });
        foreach (var member in members.Values)
        {
            CloseHandle(member);
        }

        void Hold()
        {
            foreach (var id in Members(job).Where(id => !members.ContainsKey(id)))
            {
                // Its threads are reached only through a handle that may query it.
                var member = OpenProcess(Synchronize | QueryInformation, false, id);
                if (member != 0 || (member = OpenProcess(Synchronize, false, id)) != 0)
                {
                    members.Add(id, member);
                }
            }
        }
    }

    private static int[] Members(nint job)
    {
        // Two counts, and then the ids, each of a pointer's size. A browser has far fewer processes than this holds.
        var length = 8 + 1024 * IntPtr.Size;
        var list = Marshal.AllocHGlobal(length);
        try
        {
            Marshal.WriteInt64(list, 0);
            QueryInformationJobObject(job, ProcessIdList, list, length, 0);
            return [.. Enumerable.Range(0, Marshal.ReadInt32(list, 4)).Select(i => (int)Marshal.ReadIntPtr(list, 8 + i * IntPtr.Size))];
        }
        finally
        {
            Marshal.FreeHGlobal(list);
        }
    }

    private static int Active(nint job)
    {
        // Four times and a count of page faults and of processes come before the count of those still running.
        const int length = 48, active = 40;
        var accounting = Marshal.AllocHGlobal(length);
        try
        {
            return QueryInformationJobObject(job, BasicAccounting, accounting, length, 0) ? Marshal.ReadInt32(accounting, active) : 0;
        }
        finally
        {
            Marshal.FreeHGlobal(accounting);
        }
    }

    /// <summary>
    /// Returns once every one of processes that have been told to end has gone, or after <see cref="EndWait"/>.
    /// Disposes none of them.
    /// </summary>
    internal static Task GoneAsync(IReadOnlyList<Process> processes) => UntilAsync(() =>
    {
        var ending = processes.Where(process => !HasGone(process)).ToList();
        if (OperatingSystem.IsWindows())
        {
            // One with no exit code could not be stopped, and is not to be raised.
            ending.Where(process => process.HasExited).ToList().ForEach(process => Hurry(process.SafeHandle.DangerousGetHandle()));
        }

        return ending.Count == 0;
    });

    /// <summary>
    /// Raises the threads of an ending process. A browser runs some at a background priority, and where the processors
    /// are busy the last of them, which closes the process's files, can wait tens of seconds for its turn.
    /// </summary>
    private static void Hurry(nint process)
    {
        nint thread = 0;
        while (NtGetNextThread(process, thread, SetInformation, 0, 0, out var next) == 0)
        {
            if (thread != 0)
            {
                CloseHandle(thread);
            }

            thread = next;
            SetThreadPriority(thread, TimeCritical);
        }

        if (thread != 0)
        {
            CloseHandle(thread);
        }
    }

    /// <summary>Returns once <paramref name="ended"/> says so, or after <see cref="EndWait"/> whatever it says.</summary>
    private static async Task UntilAsync(Func<bool> ended)
    {
        var waited = Stopwatch.StartNew();
        while (!ended() && waited.Elapsed < EndWait)
        {
            await Task.Delay(10, CancellationToken.None);
        }
    }

    /// <summary>The process's descendants and, where it has not ended, itself, each held so that its id stays its own.</summary>
    internal static List<Process> Tree(Process root)
    {
        var parents = Parents();
        var tree = new List<Process>();
        var next = new Queue<(int Id, DateTimeOffset? Started)>([(root.Id, ProcessIdentity.StartOf(root))]);
        if (Held(root.Id) is { } itself)
        {
            tree.Add(itself);
        }

        while (next.TryDequeue(out var parent))
        {
            foreach (var (id, _) in parents.Where(p => p.Parent == parent.Id))
            {
                // One older than its parent was started by an earlier process of the parent's id.
                if (Held(id) is { } child && ProcessIdentity.StartOf(child) is var started && !(started < parent.Started)
                    && !tree.Exists(p => p.Id == id))
                {
                    tree.Add(child);
                    next.Enqueue((id, started));
                }
            }
        }

        return tree;
    }

    /// <summary>Null where the process has gone or may not be reached.</summary>
    private static Process? Held(int id)
    {
        try
        {
            var process = Process.GetProcessById(id);
            _ = process.SafeHandle;
            return process;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static bool HasGone(Process process)
    {
        try
        {
            // Unlike HasExited, this waits on Windows for the handle's signal.
            return process.WaitForExit(0);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            return true;
        }
    }

    /// <summary>Every process of the system, with the id of the one that started it.</summary>
    internal static List<(int Id, int Parent)> Parents() => [.. Listed().Select(p => (p.Id, p.Parent))];

    /// <summary>
    /// <see cref="Parents"/>, with when each started where the listing says, which only that of Windows does. Nothing
    /// is opened there, so a process that may not be reached is listed as any other is.
    /// </summary>
    internal static List<(int Id, int Parent, DateTimeOffset? Started)> Listed()
    {
        if (OperatingSystem.IsWindows())
        {
            return SystemListing();
        }

        var listed = new List<(int Id, int Parent, DateTimeOffset? Started)>();
        try
        {
            var info = new ProcessStartInfo("ps") { RedirectStandardOutput = true, UseShellExecute = false };
            foreach (var argument in new[] { "-A", "-o", "pid=", "-o", "ppid=" })
            {
                info.ArgumentList.Add(argument);
            }

            using var ps = Process.Start(info)!;
            while (ps.StandardOutput.ReadLine() is { } line)
            {
                var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                listed.Add((int.Parse(fields[0], CultureInfo.InvariantCulture), int.Parse(fields[1], CultureInfo.InvariantCulture), null));
            }

            ps.WaitForExit();
        }
        catch (Win32Exception)
        {
            // Without ps only the browser itself is waited for.
        }

        return listed;
    }

    /// <summary>Read from the system's SYSTEM_PROCESS_INFORMATION entries, each of which says how far on the next is.</summary>
    private static List<(int Id, int Parent, DateTimeOffset? Started)> SystemListing()
    {
        const int threadsAt = 4, createdAt = 0x20;
        // What comes before the id holds a name and a priority, whose sizes go by the pointer's.
        var idAt = 0x38 + 3 * IntPtr.Size;
        var listed = new List<(int Id, int Parent, DateTimeOffset? Started)>();
        var length = 1 << 20;
        while (true)
        {
            var buffer = Marshal.AllocHGlobal(length);
            try
            {
                var status = NtQuerySystemInformation(SystemProcessInformation, buffer, length, out var needed);
                if (status == InfoLengthMismatch)
                {
                    // More may have started by the next call.
                    length = Math.Max(needed, length) + (1 << 16);
                    continue;
                }

                if (status != 0)
                {
                    return listed;
                }

                for (var at = buffer; ; at += Marshal.ReadInt32(at))
                {
                    var id = (int)Marshal.ReadIntPtr(at, idAt);
                    if (id != 0 && Marshal.ReadInt32(at, threadsAt) > 0)
                    {
                        var created = Marshal.ReadInt64(at, createdAt);
                        listed.Add((id, (int)Marshal.ReadIntPtr(at, idAt + IntPtr.Size),
                            created > 0 ? new DateTimeOffset(DateTime.FromFileTimeUtc(created)) : null));
                    }

                    if (Marshal.ReadInt32(at) == 0)
                    {
                        return listed;
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }

    /// <summary>Null where the system would not make the job, or would not start the program in it.</summary>
    private static BrowserProcess? StartInJob(string executable, IReadOnlyList<string> arguments, nint within)
    {
        var job = CreateJobObjectW(0, null);
        if (job == 0)
        {
            return null;
        }

        var limits = new ExtendedLimits { Basic = { LimitFlags = KillOnJobClose } };
        nint size = 0;
        InitializeProcThreadAttributeList(0, 1, 0, ref size);
        var attributes = Marshal.AllocHGlobal(size);
        // The process joins the jobs in the order listed, so the one that is to hold the other's comes first.
        nint[] listed = within == 0 ? [job] : [within, job];
        var jobs = Marshal.AllocHGlobal(listed.Length * IntPtr.Size);
        var initialized = false;
        ProcessInformation made = default;
        try
        {
            Marshal.Copy(listed, 0, jobs, listed.Length);
            initialized = InitializeProcThreadAttributeList(attributes, 1, 0, ref size);
            // The handles are given as none: the browser is handed nothing of this process's.
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Flags = UseStandardHandles, Attributes = attributes };
            var line = new StringBuilder(CommandLine([executable, .. arguments]));
            // Named in the attributes, the job holds the process from its first instant, before it can start any other.
            if (!initialized
                || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>())
                || !UpdateProcThreadAttribute(attributes, 0, JobList, jobs, listed.Length * IntPtr.Size, 0, 0)
                || !CreateProcessW(null, line, 0, 0, false, ExtendedStartupInfoPresent | CreateNoWindow, 0, null, ref startup, out made))
            {
                CloseHandle(job);
                return null;
            }

            try
            {
                // While the handle from its start is open, the id is no other process's.
                var process = Process.GetProcessById(made.ProcessId);
                _ = process.SafeHandle;
                return new BrowserProcess(process, job, null) { Measured = within != 0 };
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
            {
                CloseHandle(job);
                GetExitCodeProcess(made.Process, out var code);
                throw new InvalidOperationException($"The browser ended with code {code} before it could be reached.", e);
            }
        }
        finally
        {
            if (made.Process != 0)
            {
                CloseHandle(made.Thread);
                CloseHandle(made.Process);
            }

            if (initialized)
            {
                DeleteProcThreadAttributeList(attributes);
            }

            Marshal.FreeHGlobal(attributes);
            Marshal.FreeHGlobal(jobs);
        }
    }

    /// <summary>The arguments as one line that a Windows program splits back into them.</summary>
    internal static string CommandLine(IEnumerable<string> arguments)
    {
        var line = new StringBuilder();
        foreach (var argument in arguments)
        {
            if (line.Length > 0)
            {
                line.Append(' ');
            }

            if (argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c == '"'))
            {
                line.Append(argument);
                continue;
            }

            line.Append('"');
            var slashes = 0;
            foreach (var c in argument)
            {
                // Backslashes are themselves except before a quote, where each is written twice.
                if (c == '"')
                {
                    line.Append('\\', slashes + 1);
                }

                slashes = c == '\\' ? slashes + 1 : 0;
                line.Append(c);
            }

            line.Append('\\', slashes).Append('"');
        }

        return line.ToString();
    }

    /// <summary>Unread, what the browser prints would fill the pipe and hold it.</summary>
    private static async Task DrainAsync(StreamReader reader)
    {
        try
        {
            await reader.BaseStream.CopyToAsync(Stream.Null);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateJobObjectW(nint attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimits info, int length);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(nint job, int infoClass, nint info, int length, nint returned);

    [DllImport("kernel32.dll")]
    private static extern bool TerminateJobObject(nint job, uint exitCode);

    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("ntdll.dll")]
    private static extern int NtGetNextThread(nint process, nint thread, uint access, uint attributes, uint flags, out nint next);

    [DllImport("kernel32.dll")]
    private static extern bool SetThreadPriority(nint thread, int priority);

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int infoClass, nint info, int length, out int needed);

    [DllImport("kernel32.dll")]
    private static extern bool InitializeProcThreadAttributeList(nint list, int count, int flags, ref nint size);

    [DllImport("kernel32.dll")]
    private static extern bool UpdateProcThreadAttribute(nint list, uint flags, nint attribute, nint value, nint size, nint previous, nint returned);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(nint list);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessW(
        string? application, StringBuilder commandLine, nint processAttributes, nint threadAttributes, bool inheritHandles,
        uint flags, nint environment, string? directory, ref StartupInfo startup, out ProcessInformation made);

    [DllImport("kernel32.dll")]
    private static extern bool GetExitCodeProcess(nint process, out int code);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    /// <summary>The system's STARTUPINFOEXW.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public int X;
        public int Y;
        public int XSize;
        public int YSize;
        public int XCountChars;
        public int YCountChars;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short ReservedLength;
        public nint ReservedBytes;
        public nint StandardInput;
        public nint StandardOutput;
        public nint StandardError;
        public nint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }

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
        public ulong ReadOperations;
        public ulong WriteOperations;
        public ulong OtherOperations;
        public ulong ReadBytes;
        public ulong WriteBytes;
        public ulong OtherBytes;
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
