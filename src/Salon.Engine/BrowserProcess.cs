using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Salon.Engine;

/// <summary>
/// A browser's process, tied to this one: however this one ends, the browser ends too, with what it started.
/// On Windows it is born in a job of its own that ends its members when this process, which alone holds it, is gone;
/// the job nests in any this process is in. Where the system refuses that, the browser is started untied.
/// Elsewhere a shell watches a pipe from this process and, once it closes, kills the browser and its descendants.
/// A descendant that has left the browser's tree by then is not found.
/// </summary>
internal sealed class BrowserProcess : IAsyncDisposable
{
    private const int ExtendedLimitInformation = 9;
    private const uint KillOnJobClose = 0x2000;
    private const uint ExtendedStartupInfoPresent = 0x00080000;
    private const uint CreateNoWindow = 0x08000000;
    private const int UseStandardHandles = 0x100;
    private const nint JobList = 0x0002000D;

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
    private nint _job;

    private BrowserProcess(Process process, nint job, StreamWriter? watched) => (Process, _job, _watched) = (process, job, watched);

    internal Process Process { get; }

    /// <summary>Starts the browser. What it prints is not read for anything.</summary>
    internal static BrowserProcess Start(string executable, IReadOnlyList<string> arguments)
    {
        if (OperatingSystem.IsWindows() && StartInJob(executable, arguments) is { } tied)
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
        await HeadlessBrowser.EndAsync(Process);
        _watched?.Dispose();
        if (_job != 0)
        {
            CloseHandle(_job);
            _job = 0;
        }
    }

    /// <summary>Null where the system would not make the job, or would not start the program in it.</summary>
    private static BrowserProcess? StartInJob(string executable, IReadOnlyList<string> arguments)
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
        var jobs = Marshal.AllocHGlobal(IntPtr.Size);
        var initialized = false;
        ProcessInformation made = default;
        try
        {
            Marshal.WriteIntPtr(jobs, job);
            initialized = InitializeProcThreadAttributeList(attributes, 1, 0, ref size);
            // The handles are given as none: the browser is handed nothing of this process's.
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Flags = UseStandardHandles, Attributes = attributes };
            var line = new StringBuilder(CommandLine([executable, .. arguments]));
            // Named in the attributes, the job holds the process from its first instant, so nothing it starts is outside.
            if (!initialized
                || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>())
                || !UpdateProcThreadAttribute(attributes, 0, JobList, jobs, IntPtr.Size, 0, 0)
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
                return new BrowserProcess(process, job, null);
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
