using System.Diagnostics;
using System.Runtime.InteropServices;
using Salon.Install;

using var utf8 = Utf8Console.Use();
var version = SalonHome.Current();
if (version is null)
{
    Console.Error.WriteLine($"No version of salon is in use in {SalonHome.Root}. In salon's repository, run: dotnet run --project src/Salon.Cli -- install");
    return 4;
}

if (!SalonHome.IsInstalled(version))
{
    Console.Error.WriteLine($"salon {version} is named as the version in use and is not in {SalonHome.Versions}. In salon's repository, run: dotnet run --project src/Salon.Cli -- install");
    return 4;
}

// Ctrl+C reaches the version as well; it decides what to do, and the launcher waits for it.
Console.CancelKeyPress += (_, e) => e.Cancel = true;

var info = new ProcessStartInfo(SalonHome.Executable(version)) { UseShellExecute = false };
foreach (var argument in args)
{
    info.ArgumentList.Add(argument);
}

// Windows shows a box for a damaged executable and waits for a person to close it, unless told not to. The setting
// is this thread's alone, so the version does not inherit it.
if (OperatingSystem.IsWindows())
{
    const uint FailCriticalErrors = 0x0001;
    SetThreadErrorMode(GetThreadErrorMode() | FailCriticalErrors, out _);
}

try
{
    using var process = Process.Start(info)!;
    process.WaitForExit();
    return process.ExitCode;
}
catch (System.ComponentModel.Win32Exception e)
{
    Console.Error.WriteLine($"salon {version} could not be started from {SalonHome.Executable(version)}: {e.Message}");
    return 4;
}

[DllImport("kernel32.dll")]
static extern uint GetThreadErrorMode();

[DllImport("kernel32.dll")]
static extern bool SetThreadErrorMode(uint mode, out uint old);
