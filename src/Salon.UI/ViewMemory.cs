namespace Salon.UI;

/// <summary>
/// How the reader left the steps they looked at, held apart from the components that draw them: a tab or a selection
/// takes those away, and coming back shows the same attempt, search and open calls.
/// </summary>
public sealed class ViewMemory
{
    private readonly Dictionary<(string Repository, string Task, string Step, int? Asked), int> _attempts = [];
    private readonly Dictionary<(string Repository, string Task, string Step, int Attempt), TranscriptMemory> _transcripts = [];

    /// <summary>The place in the step's attempts the reader picked, under the attempt that was asked for; null until they pick one.</summary>
    public int? Picked((string Repository, string Task, string Step, int? Asked) key) => _attempts.TryGetValue(key, out var index) ? index : null;

    public void Pick((string Repository, string Task, string Step, int? Asked) key, int index) => _attempts[key] = index;

    public TranscriptMemory Transcript((string Repository, string Task, string Step, int Attempt) key)
    {
        if (!_transcripts.TryGetValue(key, out var kept))
        {
            _transcripts[key] = kept = new TranscriptMemory();
        }

        return kept;
    }
}

public sealed class TranscriptMemory
{
    public string Search { get; set; } = "";

    public bool Whole { get; set; }

    /// <summary>The places in the transcript of the calls the reader has opened.</summary>
    public HashSet<int> Open { get; } = [];
}
