using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Host;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>Runs a <c>salon</c> command line inside the test, on the source control the test hands it.</summary>
internal static class InProcessSalon
{
    public static Task<(int ExitCode, string Output)> RunAsync(string folder, string dataFolder, ISourceControl sourceControl, params string[] arguments) =>
        RunAsync(folder, dataFolder, sourceControl, _ => { }, arguments);

    /// <param name="register">Replaces what the run is made of.</param>
    public static async Task<(int ExitCode, string Output)> RunAsync(
        string folder, string dataFolder, ISourceControl sourceControl, Action<IServiceCollection> register, params string[] arguments)
    {
        var written = new Written();
        var salon = Salon(folder, dataFolder, sourceControl, written);
        register(salon);
        var exitCode = await Composition.RunAsync(salon, arguments);
        return (exitCode, written.ToString());
    }

    private static IServiceCollection Salon(string folder, string dataFolder, ISourceControl sourceControl, Written written)
    {
        var output = TextWriter.Synchronized(written);
        return Composition.Inside(folder, dataFolder, output, output)
            .AddSingleton(sourceControl)
            // A simulated repository has no `.git`.
            .AddSingleton<RepositoryMark>(_ => at => RepositoryList.IsPresent(at, sourceControl));
    }

    /// <summary>A server run inside the test, until it is disposed of.</summary>
    public sealed class Server : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly Written _written = new();
        private readonly Task<int> _run;

        private Server(string folder, string dataFolder, ISourceControl sourceControl, string[] options)
        {
            var salon = Salon(folder, dataFolder, sourceControl, _written).AddSingleton(new StopSignal(_stop.Token));
            _run = Task.Run(() => Composition.RunAsync(salon, ["serve", .. options, "--port", "0"]));
        }

        public string Address { get; private set; } = "";

        /// <summary>What it wrote before it said where it listens.</summary>
        public string[] Before { get; private set; } = [];

        /// <param name="options">What `serve` is given besides the port, which is any free one.</param>
        public static async Task<Server> StartAsync(string folder, string dataFolder, ISourceControl sourceControl, params string[] options)
        {
            var server = new Server(folder, dataFolder, sourceControl, options);
            const string Listening = "listening on ";
            for (var waited = 0; waited < 600 && !server._run.IsCompleted; waited++)
            {
                var lines = server._written.ToString().Split('\n');
                // The last is not yet a whole line.
                var at = Array.FindIndex(lines, 0, lines.Length - 1, l => l.StartsWith(Listening, StringComparison.Ordinal));
                if (at >= 0)
                {
                    server.Address = lines[at][Listening.Length..].Trim();
                    server.Before = [.. lines[..at].Select(l => l.Trim())];
                    return server;
                }

                await Task.Delay(50);
            }

            await server.DisposeAsync();
            throw new InvalidOperationException($"The server did not start: {server._written}");
        }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _run.WaitAsync(TimeSpan.FromSeconds(30));
        }
    }

    private sealed class Written : TextWriter
    {
        private readonly StringBuilder _text = new();

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            lock (_text)
            {
                _text.Append(value);
            }
        }

        public override string ToString()
        {
            lock (_text)
            {
                return _text.ToString();
            }
        }
    }
}
