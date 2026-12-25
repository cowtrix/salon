using System.Text.RegularExpressions;

namespace Salon.Engine.Tests;

/// <summary>
/// A command runner that answers from a table and starts no process. Answers are keyed by the exact command line,
/// or by a pattern when no line matches exactly. Every request is recorded. A command with no answer throws.
/// </summary>
internal sealed class TableCommandRunner : ICommandRunner
{
    private sealed class Answer(ToolProcessResult result, TaskCompletionSource? gate)
    {
        public ToolProcessResult Result { get; } = result;

        public TaskCompletionSource? Gate { get; } = gate;

        /// <summary>Whether a stop of the caller is answered with <see cref="Result"/>, not thrown.</summary>
        public bool AnswersAStop { get; init; }

        public Action<string>? InFolder { get; init; }
    }

    /// <summary>An answer held back until <see cref="Release"/>.</summary>
    public sealed class Held
    {
        internal Held(TaskCompletionSource gate) => Gate = gate;

        internal TaskCompletionSource Gate { get; }

        /// <summary>Lets the held command answer.</summary>
        public void Release() => Gate.TrySetResult();
    }

    private readonly object _lock = new();
    private readonly Dictionary<string, Answer> _exact = new(StringComparer.Ordinal);
    private readonly List<(Regex Pattern, Answer Answer)> _patterns = [];
    private readonly Dictionary<string, Queue<Answer>> _once = new(StringComparer.Ordinal);
    private readonly List<CommandRequest> _requests = [];
    private readonly SemaphoreSlim _arrived = new(0);

    /// <summary>Every request given, in order. The started callback of none was ever called.</summary>
    public IReadOnlyList<CommandRequest> Requests
    {
        get
        {
            lock (_lock)
            {
                return [.. _requests];
            }
        }
    }

    /// <summary>The command lines given, in order.</summary>
    public IReadOnlyList<string> CommandLines => [.. Requests.Select(r => r.CommandLine)];

    /// <summary>Waits until a request has arrived that was not yet waited for; for a test that must queue behind a held answer.</summary>
    public async Task ArrivedAsync(TimeSpan within) =>
        Assert.True(await _arrived.WaitAsync(within), $"No command arrived in {within}. Given so far: {string.Join(", ", CommandLines)}");

    public TableCommandRunner Answers(string commandLine, int exitCode = 0, string output = "", TimeSpan? duration = null, CommandUsage? usage = null) =>
        Put(commandLine, Result(exitCode, output, duration, ToolProcessEnd.Completed) with { Usage = usage }, null);

    public TableCommandRunner AnswersMatching(string pattern, int exitCode = 0, string output = "", TimeSpan? duration = null) =>
        PutPattern(pattern, Result(exitCode, output, duration, ToolProcessEnd.Completed), null);

    /// <summary>Answers that the command ran past its timeout, as a real runner ends one.</summary>
    public TableCommandRunner TimesOut(string commandLine, string output = "", TimeSpan? duration = null) =>
        Put(commandLine, Result(-1, output, duration, ToolProcessEnd.TimedOut), null);

    /// <summary>Answers that the command was stopped from outside.</summary>
    public TableCommandRunner Stops(string commandLine, string output = "", TimeSpan? duration = null) =>
        Put(commandLine, Result(-1, output, duration, ToolProcessEnd.Stopped), null);

    /// <summary>Answers once released; until then the request waits, and a stop of the caller ends the wait.</summary>
    public Held Holds(string commandLine, int exitCode = 0, string output = "", TimeSpan? duration = null)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Put(commandLine, Result(exitCode, output, duration, ToolProcessEnd.Completed), gate);
        return new Held(gate);
    }

    /// <summary>
    /// Runs until the caller stops it, then answers as the real runner does for a command it ended: with a result,
    /// not an exception.
    /// </summary>
    public TableCommandRunner HoldsUntilStopped(string commandLine)
    {
        var never = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _exact[commandLine] = new Answer(Result(-1, "", null, ToolProcessEnd.Stopped), never) { AnswersAStop = true };
        }

        return this;
    }

    /// <summary>Answers after doing in the working folder what the command would have done there.</summary>
    public TableCommandRunner Does(string commandLine, Action<string> inFolder, int exitCode = 0, string output = "")
    {
        lock (_lock)
        {
            _exact[commandLine] = new Answer(Result(exitCode, output, null, ToolProcessEnd.Completed), null) { InFolder = inFolder };
        }

        return this;
    }

    /// <summary>Answers one request of the line, before its standing answer; several are given in the order added.</summary>
    public TableCommandRunner AnswersOnce(string commandLine, int exitCode = 0, string output = "") =>
        InTurn(commandLine, Result(exitCode, output, null, ToolProcessEnd.Completed));

    /// <summary>As <see cref="AnswersOnce"/>, of a command that ran past its timeout.</summary>
    public TableCommandRunner TimesOutOnce(string commandLine, string output = "") =>
        InTurn(commandLine, Result(-1, output, null, ToolProcessEnd.TimedOut));

    private TableCommandRunner InTurn(string commandLine, ToolProcessResult result)
    {
        lock (_lock)
        {
            if (!_once.TryGetValue(commandLine, out var waiting))
            {
                _once[commandLine] = waiting = new Queue<Answer>();
            }

            waiting.Enqueue(new Answer(result, null));
        }

        return this;
    }

    public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
    {
        Answer? answer;
        lock (_lock)
        {
            _requests.Add(request);
            answer = _once.TryGetValue(request.CommandLine, out var waiting) && waiting.Count > 0
                ? waiting.Dequeue()
                : _exact.GetValueOrDefault(request.CommandLine)
                    ?? _patterns.FirstOrDefault(p => p.Pattern.IsMatch(request.CommandLine)).Answer;
        }

        _arrived.Release();
        if (answer is null)
        {
            throw new InvalidOperationException($"The command table has no answer for '{request.CommandLine}'.");
        }

        if (answer.Gate is not null)
        {
            try
            {
                await answer.Gate.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (answer.AnswersAStop)
            {
                return answer.Result;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        answer.InFolder?.Invoke(request.WorkingDirectory);
        return answer.Result;
    }

    private static ToolProcessResult Result(int exitCode, string output, TimeSpan? duration, ToolProcessEnd end) =>
        new(exitCode, output, duration ?? TimeSpan.Zero, end);

    private TableCommandRunner Put(string commandLine, ToolProcessResult result, TaskCompletionSource? gate)
    {
        lock (_lock)
        {
            _exact[commandLine] = new Answer(result, gate);
        }

        return this;
    }

    private TableCommandRunner PutPattern(string pattern, ToolProcessResult result, TaskCompletionSource? gate)
    {
        lock (_lock)
        {
            _patterns.Add((new Regex(pattern, RegexOptions.CultureInvariant), new Answer(result, gate)));
        }

        return this;
    }
}
