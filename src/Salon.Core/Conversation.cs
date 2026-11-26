using System.Collections.Immutable;
using System.Text;

namespace Salon.Core;

/// <summary>
/// Something was said in a conversation that outlives the processes that run its turns. <see cref="From"/> is
/// <see cref="ConversationState.Human"/>, <see cref="ConversationState.Agent"/> or
/// <see cref="ConversationState.Salon"/>, which is salon telling the agent something itself.
/// </summary>
public sealed record Said : TaskEvent
{
    public required string From { get; init; }
    public required string Text { get; init; }
}

/// <summary>
/// The agent was given a turn. <see cref="Fresh"/> says a session was begun for it; <see cref="UpTo"/> is the
/// number of the last thing said that the turn was told of.
/// </summary>
public sealed record TurnStarted : TaskEvent
{
    public required int Turn { get; init; }
    public required string SessionId { get; init; }
    public bool Fresh { get; init; }
    public long UpTo { get; init; }
}

public sealed record TurnFinished : TaskEvent
{
    public required int Turn { get; init; }
    public required bool Succeeded { get; init; }

    /// <summary>Why a turn failed. Empty for one that succeeded: what the agent said is in what was said.</summary>
    public string Problem { get; init; } = "";
}

public sealed record TurnUsage : TaskEvent
{
    public required int Turn { get; init; }
    public long InputTokens { get; init; }
    public long OutputTokens { get; init; }
    public long CachedInputTokens { get; init; }
}

/// <summary>The agent used one of its harness's own tools in a turn. Salon's tools record their own calls.</summary>
public sealed record TurnToolCall : TaskEvent
{
    public required int Turn { get; init; }
    public required string Name { get; init; }
    public string Input { get; init; } = "";
}

/// <summary>The session was compressed during a turn: earlier turns were replaced by a summary of them.</summary>
public sealed record TurnCompressed : TaskEvent
{
    public required int Turn { get; init; }
    public long TokensBefore { get; init; }

    /// <summary>Salon asked for it, where otherwise the session had grown to its limit.</summary>
    public bool Requested { get; init; }
}

/// <summary>The provider no longer held the session, so the next turn begins a new one.</summary>
public sealed record SessionLost : TaskEvent
{
    public required string SessionId { get; init; }
}

/// <summary>One thing said, as a conversation's log holds it.</summary>
public sealed record Line(long Seq, DateTimeOffset At, string From, string Text);

/// <summary>The state of a conversation, rebuilt by folding its log in order. The log is salon's record; a provider's kept session is a copy of it.</summary>
public sealed record ConversationState
{
    public const string Human = "human";
    public const string Agent = "agent";
    public const string Salon = "salon";

    /// <summary>How much of what was said before is given to a session that has to begin again, in characters.</summary>
    public const int RecapLimit = 12_000;

    public static ConversationState Initial { get; } = new();

    public ImmutableList<Line> Lines { get; init; } = [];

    /// <summary>The session the provider is thought to hold. Null before the first turn and after the session was lost.</summary>
    public string? SessionId { get; init; }

    public int Turns { get; init; }

    /// <summary>The turn that was started and has not finished: under way, or cut off.</summary>
    public int? OpenTurn { get; init; }

    /// <summary>The number of the last thing said that a turn which succeeded was told of.</summary>
    public long AnsweredUpTo { get; init; }

    /// <summary>What the turn under way was told of.</summary>
    public long OpenUpTo { get; init; }

    /// <summary>The number of the last thing said that the session now held was told of, by a turn that finished or not.</summary>
    public long ToldUpTo { get; init; }

    public int Compressions { get; init; }

    public string? LastProblem { get; init; }
    public long TokensUsed { get; init; }
    public long LastSeq { get; init; }

    /// <summary>What was said to the agent that no turn has yet answered, oldest first.</summary>
    public IEnumerable<Line> Pending => Lines.Where(l => l.From != Agent && l.Seq > AnsweredUpTo);

    public static ConversationState Fold(IEnumerable<TaskEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    public ConversationState Apply(TaskEvent e)
    {
        var next = e switch
        {
            Said x => this with { Lines = Lines.Add(new Line(x.Seq, x.At, x.From, x.Text)) },
            TurnStarted x => this with
            {
                Turns = Math.Max(Turns, x.Turn),
                OpenTurn = x.Turn,
                OpenUpTo = x.UpTo,
                SessionId = x.SessionId,
                ToldUpTo = x.Fresh ? x.UpTo : Math.Max(ToldUpTo, x.UpTo),
            },
            TurnFinished x when x.Turn == OpenTurn => this with
            {
                OpenTurn = null,
                AnsweredUpTo = x.Succeeded ? Math.Max(AnsweredUpTo, OpenUpTo) : AnsweredUpTo,
                LastProblem = x.Succeeded ? null : x.Problem,
            },
            TurnUsage x => this with { TokensUsed = TokensUsed + x.InputTokens + x.OutputTokens },
            TurnCompressed => this with { Compressions = Compressions + 1 },
            SessionLost x when x.SessionId == SessionId => this with { SessionId = null, ToldUpTo = 0 },
            _ => this,
        };

        return next with { LastSeq = e.Seq };
    }

    /// <summary>
    /// What a turn is told: the pending things said, each marked with who said it when salon said any of them.
    /// A session that begins is first told what the agent is, and, where the conversation is older than the
    /// session, the end of what was said before. A session that may already have been told some of it, by a
    /// turn that did not finish, is told so. Whatever is under a mark of who said it is set in from the
    /// margin, so that nothing said can pass for a mark.
    /// </summary>
    /// <param name="standing">What the agent is and how it is to behave, told once to each session.</param>
    public string Message(bool first, string standing)
    {
        var pending = Pending.ToList();
        var sb = new StringBuilder();
        if (first)
        {
            sb.Append(standing.Trim()).Append('\n');
            // What the agent said comes after what it was answering, so it is never pending and always before.
            var before = Lines.Where(l => l.From == Agent || l.Seq <= AnsweredUpTo).ToList();
            if (before.Count > 0)
            {
                var recap = string.Join('\n', before.Select(l => $"{Who(l.From)}:\n{SetIn(l.Text)}"));
                sb.Append("\n## What was said before\n\nThis conversation is older than your memory of it. It ended like this:\n\n");
                sb.Append(Fenced(Clip.Tail(recap, RecapLimit))).Append('\n');
                sb.Append("\n## Now\n");
            }

            sb.Append('\n');
        }

        var retold = !first && pending.Any(l => l.Seq <= ToldUpTo);
        if (retold)
        {
            sb.Append("[Salon]\n  The turn before this one did not finish. You may already have been told some of what follows; answer it once.\n\n");
        }

        var marked = retold || pending.Any(l => l.From == Salon);
        foreach (var line in pending)
        {
            sb.Append(marked ? $"[{Who(line.From)}]\n{SetIn(line.Text)}\n\n" : $"{line.Text}\n\n");
        }

        return sb.ToString().TrimEnd('\n') + "\n";
    }

    private static string SetIn(string text) =>
        string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').Select(line => "  " + line));

    private static string Who(string from) => from switch
    {
        Human => "The person",
        Agent => "You",
        _ => "Salon",
    };

    private static string Fenced(string text)
    {
        var longest = 0;
        var streak = 0;
        foreach (var c in text)
        {
            streak = c == '~' ? streak + 1 : 0;
            longest = Math.Max(longest, streak);
        }

        var fence = new string('~', Math.Max(3, longest + 1));
        return $"{fence}\n{text}\n{fence}";
    }
}
