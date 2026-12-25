using System.Net;
using System.Net.Sockets;

namespace Salon.Engine.Tests.Scripts;

/// <summary>
/// The line between a browser and a server, which a test can cut or leave silent: it passes on every byte of each
/// connection made to it. A browser that asks it instead of the server takes it for the server.
/// </summary>
internal sealed class LostLink : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _done = new();
    private readonly List<TcpClient> _open = [];
    private readonly int _to;
    private volatile TaskCompletionSource? _silent;
    private volatile TaskCompletionSource? _held;
    private volatile bool _answersOnly;
    private volatile bool _cut;

    public LostLink(int to)
    {
        _to = to;
        _listener.Start();
        Origin = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        _ = AcceptAsync();
    }

    public string Origin { get; }

    /// <summary>Closes every connection, and each one made until <see cref="Restore"/>.</summary>
    public void Cut()
    {
        _cut = true;
        lock (_open)
        {
            _open.ForEach(one => one.Close());
            _open.Clear();
        }
    }

    /// <summary>Passes nothing on and closes nothing, as a network that has gone away does.</summary>
    public void Silence() => _silent ??= new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Holds back only what the server says. The task ends when there is something it said to hold.</summary>
    public Task SilenceAnswers()
    {
        _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _answersOnly = true;
        Silence();
        return _held.Task;
    }

    public void Restore()
    {
        _cut = false;
        _answersOnly = false;
        var silent = _silent;
        _silent = null;
        silent?.TrySetResult();
    }

    public async ValueTask DisposeAsync()
    {
        await _done.CancelAsync();
        _listener.Stop();
        Cut();
        _done.Dispose();
    }

    private async Task AcceptAsync()
    {
        var token = _done.Token;
        try
        {
            while (true)
            {
                var browser = await _listener.AcceptTcpClientAsync(token);
                _ = CarryAsync(browser, token);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }
    }

    private async Task CarryAsync(TcpClient browser, CancellationToken token)
    {
        var server = new TcpClient();
        lock (_open)
        {
            if (_cut)
            {
                browser.Close();
                return;
            }

            _open.Add(browser);
            _open.Add(server);
        }

        try
        {
            await server.ConnectAsync(IPAddress.Loopback, _to, token);
            await Task.WhenAny(PassAsync(browser, server, false, token), PassAsync(server, browser, true, token));
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
        finally
        {
            browser.Close();
            server.Close();
        }
    }

    private async Task PassAsync(TcpClient from, TcpClient to, bool answer, CancellationToken token)
    {
        var buffer = new byte[16384];
        int read;
        while ((read = await from.GetStream().ReadAsync(buffer, token)) > 0)
        {
            if (_silent is { } silent && (answer || !_answersOnly))
            {
                if (answer)
                {
                    _held?.TrySetResult();
                }

                await silent.Task.WaitAsync(token);
            }

            await to.GetStream().WriteAsync(buffer.AsMemory(0, read), token);
        }
    }
}
