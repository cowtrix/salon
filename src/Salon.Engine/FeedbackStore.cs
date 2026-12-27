using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Engine;

public sealed class FeedbackException(string message) : Exception(message);

/// <summary>
/// The machine's feedback: a folder for each piece under <c>feedback/</c>, named by its number and holding
/// <c>piece.json</c>, and beside them the last number given (<c>last-number</c>) and the key and path of the
/// repository whose agents read feedback (<c>reading-repository</c>), where one is named. Every change and every list is
/// made under a lock on the folder. A delete removes the piece's folder, so whatever belongs to a piece is kept
/// in it.
/// </summary>
public sealed class FeedbackStore(string dataFolder, TimeProvider time)
{
    public const string FolderName = "feedback";
    public const string PieceFileName = "piece.json";
    public const string LastNumberFileName = "last-number";
    public const string LockFileName = "feedback.lock";
    public const string ReadingRepositoryFileName = "reading-repository";
    public const string PictureFileName = "picture";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    private readonly string _folder = Path.Combine(dataFolder, FolderName);

    private string PieceFolder(long number) => Path.Combine(_folder, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>A store for what reads and keeps no piece, and so has no clock to give: <see cref="Add"/> throws on it.</summary>
    internal static FeedbackStore ToRead(string dataFolder) => new(dataFolder, new NoClock());

    /// <summary>
    /// The highest number given to a piece, also to one that cannot be read or is deleted since, and 0 where none was.
    /// </summary>
    public long HighestNumber() => Directory.Exists(_folder) ? Locked(LastNumber) : 0;

    /// <summary>
    /// Keeps a new piece, open, with its picture where it has one. Throws <see cref="FeedbackException"/> for empty words
    /// and for a picture that may not be kept; then nothing of the piece is kept.
    /// </summary>
    public Feedback Add(FeedbackDraft draft)
    {
        Refuse(FeedbackRules.Refusal(draft.Words));
        Refuse(draft.Picture is { } given ? FeedbackRules.PictureRefusal(given) : null);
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
                PictureType = draft.Picture is { } bytes ? FeedbackRules.PictureType(bytes) : null,
            };

            // The number first: one that is skipped does no harm, and one given twice does.
            KeepLastNumber(piece.Number);
            var folder = PieceFolder(piece.Number);
            Directory.CreateDirectory(folder);
            var kept = false;
            try
            {
                if (draft.Picture is { } picture)
                {
                    var file = Path.Combine(folder, PictureFileName);
                    File.WriteAllBytes(file + ".pending", picture);
                    Replace(file + ".pending", file);
                }

                Write(piece);
                kept = true;
                return piece;
            }
            finally
            {
                // A folder with no record would be listed as a piece that cannot be read.
                if (!kept)
                {
                    TryDelete(folder);
                }
            }
        });
    }

    private static void TryDelete(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // What made the piece fail is what is told; what is left is listed, and can be deleted there.
        }
    }

    /// <summary>
    /// The piece's picture, or null where it has none. Throws <see cref="FeedbackException"/> where the piece says it
    /// has one that cannot be given.
    /// </summary>
    public FeedbackPicture? Picture(long number) =>
        Directory.Exists(_folder)
            ? Locked(() =>
            {
                if (Read(number)?.PictureType is not { } type)
                {
                    return null;
                }

                var file = new FileInfo(Path.Combine(PieceFolder(number), PictureFileName));
                var bytes = file.Exists && file.Length <= FeedbackRules.PictureLimit ? File.ReadAllBytes(file.FullName) : null;
                return bytes is not null && FeedbackRules.PictureType(bytes) == type
                    ? new FeedbackPicture(type, bytes)
                    : throw new FeedbackException($"The picture of feedback {number} could not be read.");
            })
            : null;

    /// <summary>
    /// Takes the piece's picture off the disk, with any copy of it still pending. Throws
    /// <see cref="FeedbackException"/> where something of it is left.
    /// </summary>
    public Feedback RemovePicture(long number) =>
        Change(number, piece =>
        {
            var file = Path.Combine(PieceFolder(number), PictureFileName);
            foreach (var one in new[] { file + ".pending", file })
            {
                Remove(one, number);
            }

            return piece with { PictureType = null };
        });

    private static void Remove(string file, long number)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Delete(file);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (attempt >= DeskNotes.MoveAttempts)
                {
                    throw new FeedbackException($"The picture of feedback {number} was not removed; it is left in {file}: {e.Message}");
                }

                // Another program has the file open for a moment.
                Thread.Sleep(DeskNotes.RetryStep);
            }
        }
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
    /// <see cref="SetState"/> for an agent, which may move only a piece that is open or taken up. The piece is judged
    /// as it is read under the lock, so that a state the person sets at the same moment is not written over.
    /// </summary>
    public Feedback Mark(long number, FeedbackState state, BoardAgent by)
    {
        Refuse(FeedbackRules.Refusal(state));
        return Change(number, piece => piece.State.Status is FeedbackStatus.Open or FeedbackStatus.TakenUp
            ? piece with { State = FeedbackRules.Clean(state) with { SetBy = by } }
            : throw new FeedbackException(NotToBeMoved(number, piece.State.Status)));
    }

    /// <summary>Why an agent may not move a piece that is done or set aside.</summary>
    internal static string NotToBeMoved(long number, FeedbackStatus status) =>
        $"Feedback {number} is {FeedbackTelling.Name(status)}. To move it would reopen it, which is the person's to do.";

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

    /// <summary>
    /// Names the one repository whose agents read feedback, in place of any named before. The store does not know the
    /// machine's list: the caller sees that the repository is on it.
    /// </summary>
    public void NameReadingRepository(ListedRepository repository) =>
        Locked(() =>
        {
            WriteText(Path.Combine(_folder, ReadingRepositoryFileName), JsonSerializer.Serialize(repository, Json));
            return true;
        });

    public void ForgetReadingRepository() =>
        Locked(() =>
        {
            File.Delete(Path.Combine(_folder, ReadingRepositoryFileName));
            return true;
        });

    /// <summary>
    /// The repository whose agents read feedback, or null where none is named. A file that holds a key alone names
    /// none: the list gives a freed key to another folder, which must not come to read the feedback. Throws
    /// <see cref="FeedbackException"/> where the name cannot be told, so that it is never taken for none.
    /// </summary>
    public ListedRepository? ReadingRepository() =>
        Directory.Exists(_folder)
            ? Locked(() =>
            {
                var file = Path.Combine(_folder, ReadingRepositoryFileName);
                var text = ReadText(file)?.Trim();
                return text is null || RepositoryList.IsKey(text)
                    ? null
                    : Named(text) ?? throw new FeedbackException($"The feedback at {file} could not be read: it names no repository.");
            })
            : null;

    private static ListedRepository? Named(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<ListedRepository>(text, Json) is { Key: { } key, Path: { } path } named
                && RepositoryList.IsKey(key) && System.IO.Path.IsPathFullyQualified(path)
                    ? named
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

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

    private sealed class NoClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => throw new InvalidOperationException("This store only reads.");
    }
}
