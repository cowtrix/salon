using System.Diagnostics;
using System.Text.RegularExpressions;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>A data folder for one test, so that a server it starts has a lock and a list of its own.</summary>
internal sealed class TestHome : DataFolder
{
    public const string Variable = "SALON_HOME";

    public (string Name, string Value) Setting => (Variable, Path);

    public TestHome Listing(params TestRepo[] repositories)
    {
        foreach (var repository in repositories)
        {
            List.Add(repository.Root);
        }

        return this;
    }

    /// <summary>Starts `salon serve` under this data folder, in a folder that is no repository unless one is given.</summary>
    public Process Serve(string? directory = null, int port = 0, params (string Name, string Value)[] environment) =>
        Start(directory, ["serve", "--port", port.ToString(System.Globalization.CultureInfo.InvariantCulture)], environment);

    /// <summary>Starts `salon serve --mock` under this data folder, on any free port.</summary>
    public Process ServeMock(string scene) => Start(null, ["serve", "--mock", scene, "--port", "0"], []);

    private Process Start(string? directory, string[] arguments, (string Name, string Value)[] environment)
    {
        Directory.CreateDirectory(Path);
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory ?? Path,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in (string[])[HeldTask.Cli, .. arguments])
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment[Variable] = Path;
        foreach (var (name, value) in environment)
        {
            info.Environment[name] = value;
        }

        return Process.Start(info)!;
    }

    /// <summary>Reads a server's output up to the line that says where it listens, and gives that address and the lines before.</summary>
    public static async Task<(string Address, List<string> Before)> ListeningAsync(Process server)
    {
        List<string> before = [];
        while (await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60)) is { } line)
        {
            if (Regex.Match(line, @"^listening on (http://127\.0\.0\.1:\d+)$") is { Success: true } listening)
            {
                return (listening.Groups[1].Value, before);
            }

            before.Add(line);
        }

        throw new InvalidOperationException($"The server stopped without listening.\n{string.Join('\n', before)}\n{await server.StandardError.ReadToEndAsync()}");
    }

    public static async Task StopAsync(Process server)
    {
        if (!server.HasExited)
        {
            server.Kill(entireProcessTree: true);
        }

        await server.WaitForExitAsync();
    }
}

/// <summary>A data folder for one test that runs nothing against it.</summary>
internal class DataFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);

    public RepositoryList List => new(Path, RealGit.Source);

    public string OwnerFile => System.IO.Path.Combine(Path, "serve.owner");

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
