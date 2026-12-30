using System.Collections.Concurrent;
using Salon.Core;

namespace Salon.Engine;

/// <summary>Conversations for one who asks over and over: each is folded again only where its log's length or last write time has moved.</summary>
public sealed class HeardConversations
{
    private readonly ConcurrentDictionary<string, ((long, DateTime) Stamp, ConversationState State)> _heard = new();
    private int _folds;

    /// <summary>How many conversations it has folded, for the tests.</summary>
    internal int Folds => _folds;

    /// <summary>The conversation as <see cref="ConversationHost.Read"/> gives it, throwing as that does.</summary>
    public ConversationState Read(string directory)
    {
        var log = new FileInfo(Path.Combine(directory, ConversationHost.LogFile));
        // Taken before the read, so that a line written meanwhile is seen at the next ask.
        (long, DateTime)? stamp = log.Exists ? (log.Length, log.LastWriteTimeUtc) : null;
        if (stamp is not null && _heard.TryGetValue(directory, out var kept) && kept.Stamp == stamp)
        {
            return kept.State;
        }

        Interlocked.Increment(ref _folds);
        var state = ConversationHost.Read(directory);
        if (stamp is { } taken)
        {
            _heard[directory] = (taken, state);
        }

        return state;
    }
}
