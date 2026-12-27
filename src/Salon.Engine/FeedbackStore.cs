using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Engine;

public sealed class FeedbackException(string message) : Exception(message);

/// <summary>
/// The machine's feedback: a folder for each piece under <c>feedback/</c>, named by its number and holding
/// <c>piece.json</c>, and beside them the last number given (<c>last-number</c>). Every change and every list is
/// made under a lock on the folder. A delete removes the piece's folder, so whatever belongs to a piece is kept
/// in it.
/// </summary>
public sealed class FeedbackStore(string dataFolder, TimeProvider time)
{
    public const string FolderName = "feedback";
    public const string PieceFileName = "piece.json";
    public const string LastNumberFileName = "last-number";
    public const string LockFileName = "feedback.lock";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    private readonly string _folder = Path.Combine(dataFolder, FolderName);

    private string PieceFolder(long number) => Path.Combine(_folder, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>Keeps a new piece, open. Throws <see cref="FeedbackException"/> for empty words.</summary>
    public Feedback Add(FeedbackDraft draft)
    {
        Refuse(FeedbackRules.Refusal(draft.Words));
        return Locked(() =>
        {
            var piece = new Feedback
            {
                Number = LastNumber() + 1,
                Kind = draft.Kind,
                Words = FeedbackRules.Clean(draft.Words),
                At = time.GetLocalNow(),
                Version = draft.Version,
                Repository = draft.Repository,
                Place = FeedbackRules.Clean(draft.Place),
                State = FeedbackState.Open,
            };

            // The number first: one that is skipped does no harm, and one given twice does.
            KeepLastNumber(piece.Number);
            Directory.CreateDirectory(PieceFolder(piece.Number));
            Write(piece);
            return piece;
        });
    }

    /// <summary>Every piece that can be read, in the order given. The others are passed over and left as they are.</summary>
    public IReadOnlyList<Feedback> List() => ReadAll().Pieces;

    /// <summary>What <see cref="List"/> gives, and the numbers of the pieces it passes over.</summary>
    public FeedbackListing ReadAll() =>
        Directory.Exists(_folder)
            ? Locked(() =>
            {
                var read = Numbers().Order().Select(number => (Number: number, Piece: Read(number))).ToList();
                return new FeedbackListing(
                    [.. read.Select(r => r.Piece).OfType<Feedback>()],
                    [.. read.Where(r => r.Piece is null).Select(r => r.Number)]);
            })
            : new FeedbackListing([], []);

    public Feedback Edit(long number, FeedbackKind kind, string words)
    {
        Refuse(FeedbackRules.Refusal(words));
        return Change(number, piece => piece with { Kind = kind, Words = FeedbackRules.Clean(words) });
    }

    public Feedback SetState(long number, FeedbackState state)
    {
        Refuse(FeedbackRules.Refusal(state));
        return Change(number, piece => piece with { State = FeedbackRules.Clean(state) });
    }

    /// <summary>
    /// Removes the piece's folder with all that is in it, also of a piece that cannot be read. Throws
    /// <see cref="FeedbackException"/> where something of it is left.
    /// </summary>
    public void Delete(long number) =>
        Locked(() =>
        {
            var folder = PieceFolder(number);
            Find(folder, number);

            // Where the record was lost, this folder may be all that says the number was given.
            KeepLastNumber(Math.Max(LastNumber(), number));
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    Directory.Delete(folder, recursive: true);
                    return true;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    if (attempt >= DeskNotes.MoveAttempts)
                    {
                        throw new FeedbackException($"Feedback {number} was not wholly deleted; what is left is in {folder}: {e.Message}");
                    }

                    // Another program has a file open for a moment.
                    Thread.Sleep(DeskNotes.RetryStep);
                }
            }
        });

    private Feedback Change(long number, Func<Feedback, Feedback> change) =>
        Locked(() =>
        {
            var folder = PieceFolder(number);
            Find(folder, number);
            var piece = change(Read(number)
                ?? throw new FeedbackException($"Feedback {number} could not be read, and is left as it is in {folder}."));
            Write(piece);
            return piece;
        });

    private static void Find(string folder, long number)
    {
        if (!Directory.Exists(folder))
        {
            throw new FeedbackException($"There is no feedback {number}.");
        }
    }

    private static void Refuse(string? why)
    {
        if (why is not null)
        {
            throw new FeedbackException(why);
        }
    }

    /// <summary>Null where the piece cannot be read, or holds a kind or a state this build does not know.</summary>
    private Feedback? Read(long number)
    {
        try
        {
            return ReadText(Path.Combine(PieceFolder(number), PieceFileName)) is { } text
                && JsonSerializer.Deserialize<Feedback>(text, Json) is { Words: not null, Version: not null, State: not null } piece
                    ? piece
                    : null;
        }
        catch (Exception e) when (e is JsonException or FeedbackException)
        {
            return null;
        }
    }

    private IEnumerable<long> Numbers()
    {
        foreach (var folder in Directory.EnumerateDirectories(_folder))
        {
            if (long.TryParse(Path.GetFileName(folder), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                yield return number;
            }
        }
    }

    /// <summary>
    /// The highest number known to be given: the recorded one, or that of a folder where the record is missing or
    /// cannot be understood.
    /// </summary>
    private long LastNumber()
    {
        var recorded = long.TryParse(
            ReadText(Path.Combine(_folder, LastNumberFileName)), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : 0;
        return Math.Max(recorded, Numbers().DefaultIfEmpty().Max());
    }

    private void KeepLastNumber(long number) =>
        WriteText(Path.Combine(_folder, LastNumberFileName), number.ToString(CultureInfo.InvariantCulture));

    private void Write(Feedback piece) =>
        WriteText(Path.Combine(PieceFolder(piece.Number), PieceFileName), JsonSerializer.Serialize(piece, Json));

    private static void WriteText(string file, string text)
    {
        var pending = file + ".pending";
        File.WriteAllText(pending, text + "\n");
        Replace(pending, file);
    }

    private static void Replace(string pending, string file)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(pending, file, overwrite: true);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < DeskNotes.MoveAttempts)
            {
                // A reader has the file open for a moment.
                Thread.Sleep(DeskNotes.RetryStep);
            }
        }
    }

    private static string? ReadText(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FeedbackException($"The feedback at {file} could not be read: {e.Message}");
        }
    }

    private T Locked<T>(Func<T> change)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            using var held = Hold();
            return change();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FeedbackException($"The feedback in {_folder} could not be read or changed: {e.Message}");
        }
    }

    private FileStream Hold()
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(Path.Combine(_folder, LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < LockWait)
            {
                Thread.Sleep(DeskNotes.RetryStep);
            }
        }
    }
}
