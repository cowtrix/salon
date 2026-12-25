using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Salon.Core;
using Salon.Mock;

namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// The built <c>salon.dll</c> serving a made-up world, <c>serve --mock</c>, with a data folder of its own. It is ended,
/// with everything it started, when the tests that share it are done.
/// </summary>
public class MockPageServer : IAsyncLifetime
{
    private static readonly TimeSpan AnswerWait = TimeSpan.FromMinutes(1);

    private readonly string _home = Directory.CreateTempSubdirectory("salon-mock-page-").FullName;
    private readonly StringBuilder _printed = new();
    private readonly string _scene;
    private Process? _process;

    public MockPageServer()
        : this("loops")
    {
    }

    /// <summary>For a server of a scene other than the usual one.</summary>
    protected MockPageServer(string scene)
    {
        _scene = scene;
        World = Scenes.Load(scene)!.World;
    }

    /// <summary>The address of the page, with no path.</summary>
    internal string Origin { get; private set; } = "";

    /// <summary>The scene as it begins, which is what the server was given too: what is on the page is named from it.</summary>
    internal WorldView World { get; }

    public async Task InitializeAsync()
    {
        try
        {
            await StartAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        await StopAsync();
        await HeadlessBrowser.DiscardAsync(_home);
    }

    /// <summary>Ends the server, and with it every page's session.</summary>
    internal async Task StopAsync()
    {
        var process = _process;
        _process = null;
        await HeadlessBrowser.EndAsync(process);
    }

    internal int Port => new Uri(Origin).Port;

    /// <summary>Starts the server, on the port it had where it has been stopped.</summary>
    internal async Task StartAsync()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        var salon = Path.Combine(root, "src", "Salon.Cli", "bin", output.Parent.Name, output.Name, "salon.dll");
        Assert.True(File.Exists(salon), $"{salon} is not built.");

        int port;
        if (Origin.Length > 0)
        {
            port = Port;
        }
        else
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        Origin = $"http://127.0.0.1:{port}";
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[] { salon, "serve", "--mock", _scene, "--port", $"{port}" })
        {
            info.ArgumentList.Add(argument);
        }

        info.Environment["SALON_HOME"] = _home;
        var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Keep(e.Data);
        process.ErrorDataReceived += (_, e) => Keep(e.Data);
        Assert.True(process.Start(), "salon could not be started.");
        _process = process;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await AnsweredAsync(process);
    }

    private async Task AnsweredAsync(Process process)
    {
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };
        var waited = Stopwatch.StartNew();
        while (waited.Elapsed < AnswerWait && !process.HasExited)
        {
            try
            {
                using var answer = await client.GetAsync(Origin + "/plane");
                if (answer.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                // Not listening yet.
            }

            await Task.Delay(100);
        }

        Assert.Fail($"salon did not answer at {Origin}{(process.HasExited ? $": it ended with code {process.ExitCode}" : "")}.\n{Printed()}");
    }

    private void Keep(string? line)
    {
        lock (_printed)
        {
            if (line is not null && _printed.Length < 4000)
            {
                _printed.AppendLine(line);
            }
        }
    }

    private string Printed()
    {
        lock (_printed)
        {
            return _printed.ToString();
        }
    }
}
