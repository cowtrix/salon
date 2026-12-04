using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The person's replies and withdrawals on a task, kept the moment they are made, since only the holder of the task's
/// lock appends to its log. The file is only added to: a move is pending until the log holds one with its
/// <see cref="QuestionMove.KeptAs"/>, so it is recorded once however its holder ends. Whoever looks at what is
/// pending in order to act on it holds the <see cref="Gate"/>.
/// </summary>
public sealed class KeptReplies(string taskDirectory)
{
    public const string File = "replies.jsonl";
    private const string GateFile = "replies.lock";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly EventStore _store = new(Path.Combine(taskDirectory, File));

    /// <summary>Every move kept so far, in the order made, recorded or not. Safe to read without the gate.</summary>
    public IReadOnlyList<QuestionMove> All() => [.. _store.ReadFrom(0).Events.OfType<QuestionMove>()];

    /// <summary>The moves kept that <paramref name="state"/>, folded from the task's log, does not hold.</summary>
    public IReadOnlyList<QuestionMove> Pending(TaskState state) => state.NotRecordedOf(All());

    public void Keep(QuestionMove move) => _store.Append(move);

    /// <summary>
    /// Held for a moment only: while a move is checked and kept, and while the task's holder decides something that a
    /// move kept an instant before would change, letting the task go among them.
    /// </summary>
    public IDisposable Gate()
    {
        var path = Path.Combine(taskDirectory, GateFile);
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < Patience)
            {
                Thread.Sleep(10);
            }
        }
    }
}
