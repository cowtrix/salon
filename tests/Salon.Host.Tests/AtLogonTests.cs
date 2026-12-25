using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Engine.Tests;
using Salon.Install;

namespace Salon.Host.Tests;

/// <summary>`serve --at-logon`, run as an installed build on Windows unless a test says otherwise; no entry is the system's.</summary>
public sealed class AtLogonTests : IDisposable
{
    private const string Installed = "0123456789ab";

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _home = new();
    private readonly HeldLogonEntries _entries = new();
    private readonly string _launcher;

    public AtLogonTests()
    {
        var bin = new InstalledBuilds(_home.Path).Bin;
        Directory.CreateDirectory(bin);
        _launcher = Path.Combine(bin, SalonHome.ExecutableName);
        File.WriteAllText(_launcher, "");
    }

    public void Dispose()
    {
        _home.Dispose();
        _repo.Dispose();
    }

    private async Task<(int ExitCode, string Output)> AtLogon(string turn, string version = Installed, bool windows = true)
    {
        var ran = await InProcessSalon.RunAsync(
            _repo.Root, _home.Path, _repo.Source,
            salon => salon.AddSingleton<ILogonEntries>(_entries).AddSingleton(new ThisBuild(version, windows)),
            "serve", "--at-logon", turn);
        // A server holds its lock while it runs and leaves the file after.
        Assert.False(File.Exists(Path.Combine(_home.Path, ServerLock.LockFile)));
        return ran;
    }

    [Theory]
    [InlineData(SalonHome.Dev, true, "source tree")]
    [InlineData(Installed, false, "Windows only")]
    public async Task A_source_build_and_another_system_are_refused_with_no_entry_made(string version, bool windows, string said)
    {
        var (exitCode, output) = await AtLogon("on", version, windows);

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(said, output);
        Assert.Empty(_entries.All);
    }

    [Fact]
    public async Task Where_no_launcher_is_installed_no_entry_is_made()
    {
        File.Delete(_launcher);

        var (exitCode, output) = await AtLogon("on");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(_launcher, output);
        Assert.Empty(_entries.All);
    }

    [Fact]
    public async Task On_makes_one_entry_that_starts_the_launcher_and_off_removes_it()
    {
        Assert.Equal(Program.Ok, (await AtLogon("on")).ExitCode);
        Assert.Equal(Program.Ok, (await AtLogon("on")).ExitCode);

        var command = Assert.Single(_entries.All).Value;
        // The launcher, quoted for a path with a space, and so no folder of a version, which a later install leaves behind.
        Assert.EndsWith($" --headless \"{_launcher}\" serve", command);
        Assert.DoesNotContain("versions", command);

        Assert.Equal(Program.Ok, (await AtLogon("off")).ExitCode);
        Assert.Empty(_entries.All);
        Assert.Equal(Program.Ok, (await AtLogon("off")).ExitCode);
    }

    [Fact]
    public async Task Another_programs_entry_of_the_same_name_is_neither_replaced_nor_removed()
    {
        const string theirs = "\"C:\\Program Files\\Salon Booking\\salon.exe\" --tray";
        _entries.Write("salon", theirs);

        var on = await AtLogon("on");
        var off = await AtLogon("off");

        Assert.Equal(Program.SetupFailed, on.ExitCode);
        Assert.Equal(Program.Ok, off.ExitCode);
        Assert.Equal(theirs, Assert.Single(_entries.All).Value);
    }
}
