using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Engine;

public sealed class BoardException(string message) : Exception(message);

public enum PostStanding
{
    Active,

    /// <summary>Expired or withdrawn, and not yet archived.</summary>
    Expired,
    Archived,
}

public sealed record StandingPost(BoardPost Post, PostStanding Standing);

/// <summary>
/// One repository's board on this machine: an append-only log of posts and withdrawals (<c>board.jsonl</c>), one
/// JSON line each, and beside it each lasting reader's mark (<c>marks.json</c>). Every change is made under a lock
/// on the folder. Lists are in the order posted. A line that cannot be read is passed over.
/// </summary>
/// <param name="repository">The repository's key on the machine's list.</param>
public sealed class ProjectBoard(string dataFolder, string repository, BoardConfig config, TimeProvider time)
{
    public const string FolderName = "boards";
    public const string LogFileName = "board.jsonl";
    public const string MarksFileName = "marks.json";
    public const string LockFileName = "board.lock";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Folder(string dataFolder, string repository) => Path.Combine(dataFolder, FolderName, repository);

    private readonly string _folder = Folder(dataFolder, repository);

    private string LogPath => Path.Combine(_folder, LogFileName);

    private string MarksPath => Path.Combine(_folder, MarksFileName);

    /// <summary>Adds a post. Throws <see cref="BoardException"/> for what <see cref="BoardRules.Refusal"/> refuses.</summary>
    public BoardPost Post(BoardDraft draft) =>
        Locked(() =>
        {
            var now = time.GetUtcNow();
            if (BoardRules.Refusal(draft, now, config) is { } why)
            {
                throw new BoardException(why);
            }

            var post = BoardRules.Make(draft, Read().LastId + 1, now, config);
            Append(new Line(post, null));
            return post;
        });

    /// <summary>Withdraws a post, which stays in the log. Only its author and the person may.</summary>
    public BoardPost Withdraw(long id, BoardAgent by) =>
        Locked(() =>
        {
            var post = Find(Read().Posts, id);
            if (BoardRules.WithdrawalRefusal(post, by) is { } why)
            {
                throw new BoardException(why);
            }

            var withdrawal = new BoardWithdrawal(by, time.GetUtcNow());
            Append(new Line(null, new Withdrawal(id, withdrawal.By, withdrawal.At)));
            return post with { Withdrawn = withdrawal };
        });

    /// <summary>
    /// Every post, each once, with its standing: from one read of the log, at one time. <see cref="Active"/>,
    /// <see cref="Expired"/> and <see cref="Archived"/> called one after another can each give the same post.
    /// </summary>
    public IReadOnlyList<StandingPost> All()
    {
        var posts = Read().Posts;
        var now = time.GetUtcNow();
        return [.. posts.Select(p => new StandingPost(p,
            BoardRules.IsActive(p, now) ? PostStanding.Active
            : BoardRules.IsArchived(p, now, config) ? PostStanding.Archived
            : PostStanding.Expired))];
    }

    public IReadOnlyList<BoardPost> Active()
    {
        var now = time.GetUtcNow();
        return [.. Read().Posts.Where(p => BoardRules.IsActive(p, now))];
    }

    /// <summary>The posts that expired or were withdrawn and are not yet archived.</summary>
    public IReadOnlyList<BoardPost> Expired()
    {
        var now = time.GetUtcNow();
        return [.. Read().Posts.Where(p => BoardRules.IsExpired(p, now, config))];
    }

    public IReadOnlyList<BoardPost> Archived()
    {
        var now = time.GetUtcNow();
        return [.. Read().Posts.Where(p => BoardRules.IsArchived(p, now, config))];
    }

    /// <summary>
    /// The active posts by others that the reader has not been given. A step has no mark, so all of them are unread
    /// to it. Reading marks nothing: <see cref="MarkGiven"/> does, once the reader is known to have them.
    /// </summary>
    public IReadOnlyList<BoardPost> Unread(BoardAgent reader)
    {
        // The mark first: a post that arrives between the two reads is then unread, not skipped.
        var mark = reader.Lasts ? Marks().GetValueOrDefault(MarkKey(reader), BoardMark.None) : BoardMark.None;
        return BoardRules.Unread(Read().Posts, reader, mark, time.GetUtcNow());
    }

    /// <summary>Records that a lasting reader has been given this post. A post given stays given.</summary>
    public void MarkGiven(BoardAgent reader, long id) => MarkGiven(reader, [id]);

    /// <summary>Records that a lasting reader has been given these posts, and no others with them.</summary>
    public void MarkGiven(BoardAgent reader, IReadOnlyList<long> ids)
    {
        if (!reader.Lasts)
        {
            throw new ArgumentException($"No mark is kept for {reader}.", nameof(reader));
        }

        Locked(() =>
        {
            var posts = Read().Posts;
            foreach (var id in ids)
            {
                Find(posts, id);
            }

            var marks = Marks();
            var key = MarkKey(reader);
            marks[key] = BoardRules.Marked(marks.GetValueOrDefault(key, BoardMark.None), ids, posts, reader, time.GetUtcNow());
            var pending = MarksPath + ".pending";
            File.WriteAllText(pending, JsonSerializer.Serialize(marks, Json) + "\n");
            Replace(pending, MarksPath);
            return true;
        });
    }

    private static string MarkKey(BoardAgent reader) => reader.Kind switch
    {
        BoardAgentKind.Specialist => $"specialist:{reader.Name!.ToLowerInvariant()}",
        BoardAgentKind.Owner => $"owner:{reader.Name}",
        _ => "desk",
    };

    private static BoardPost Find(IReadOnlyList<BoardPost> posts, long id) =>
        posts.FirstOrDefault(p => p.Id == id) ?? throw new BoardException($"The board has no post {id}.");

    /// <summary>A file of marks that cannot be understood counts as none: posts are then given again, and none is lost.</summary>
    private Dictionary<string, BoardMark> Marks()
    {
        try
        {
            var read = ReadText(MarksPath) is { } text ? JsonSerializer.Deserialize<Dictionary<string, BoardMark>>(text, Json) ?? [] : [];
            return read.Where(m => m.Value?.Above is not null).ToDictionary();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>The posts, and the highest id any line holds, also a line this build cannot read as a post.</summary>
    private (IReadOnlyList<BoardPost> Posts, long LastId) Read()
    {
        var posts = new SortedDictionary<long, BoardPost>();
        long last = 0;
        foreach (var text in (ReadText(LogPath) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                using var document = JsonDocument.Parse(text);
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("post", out var written) && written.ValueKind == JsonValueKind.Object
                    && written.TryGetProperty("id", out var number) && number.ValueKind == JsonValueKind.Number && number.TryGetInt64(out var id))
                {
                    last = Math.Max(last, id);
                }

                switch (document.RootElement.Deserialize<Line>(Json))
                {
                    case { Post: { Author: not null, Text: not null, Tags: not null, Plans: not null, Tasks: not null, Paths: not null } post }:
                        posts[post.Id] = post;
                        break;
                    case { Withdrawal: { By: not null } gone } when posts.TryGetValue(gone.Id, out var post) && post.Withdrawn is null:
                        posts[gone.Id] = post with { Withdrawn = new(gone.By, gone.At) };
                        break;
                }
            }
            catch (JsonException)
            {
                // A line cut short by a crash or a write under way, or one of a kind this build does not know.
            }
        }

        return ([.. posts.Values], last);
    }

    private void Append(Line line)
    {
        using var stream = new FileStream(LogPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        var cut = false;
        if (stream.Length > 0)
        {
            stream.Seek(-1, SeekOrigin.End);
            cut = stream.ReadByte() != '\n';
        }

        // A line cut short is closed off, so that it takes no later line with it.
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Utf8.GetBytes((cut ? "\n" : "") + JsonSerializer.Serialize(line, Json) + "\n"));
        stream.Flush(flushToDisk: true);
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

    private string? ReadText(string file)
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
            throw new BoardException($"The board at {file} could not be read: {e.Message}");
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
            throw new BoardException($"The board in {_folder} could not be changed: {e.Message}");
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

    private sealed record Line(BoardPost? Post, Withdrawal? Withdrawal);

    private sealed record Withdrawal(long Id, BoardAgent By, DateTimeOffset At);
}
