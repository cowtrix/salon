using System.Globalization;
using System.Text;

namespace Salon.Core;

/// <summary>What the person said of a follow-up record.</summary>
public enum FollowUpMarkKind
{
    Done,
    Failed,
    Dropped,
}

/// <param name="How">The command or the page.</param>
public sealed record FollowUpMark(FollowUpMarkKind Kind, string Note, string By, string How, DateTimeOffset At);

/// <summary>A merged task that mended one failure. Salon alone writes one.</summary>
/// <param name="Failure">The place of the failure it mends among the record's marks, the first being 0.</param>
/// <param name="Task">The task, by id.</param>
/// <param name="Commit">The commit that brought the task's work into the repository's branch.</param>
public sealed record FollowUpMend(int Failure, string Task, string Commit, DateTimeOffset At);

/// <summary>
/// A follow-up recorded in a file of its own, <c>docs/salon/follow-ups/SAL-FU-1.md</c>, with its marks in it: what
/// the person is left to try or measure after a task or a plan.
/// </summary>
public sealed record FollowUpRecord
{
    public const string Folder = "docs/salon/follow-ups";

    private const string TryHeading = "## What to try or measure";
    private const string JudgeHeading = "## How to tell good from bad";
    private const string MarksHeading = "## Marks";
    private const string FollowsLine = "Follows: ";
    private const string CommitsLine = "Commits: ";
    private const string DaysLine = "Due after days: ";
    private const string MendWord = "mended";

    public required Address Address { get; init; }

    public required string Title { get; init; }

    /// <summary>The task or plan whose work it follows.</summary>
    public required Address Follows { get; init; }

    public IReadOnlyList<string> Commits { get; init; } = [];

    public string Try { get; init; } = "";

    public string Judge { get; init; } = "";

    /// <summary>The days after the work reaches the repository's branch until it is due.</summary>
    public required int Days { get; init; }

    public IReadOnlyList<FollowUpMark> Marks { get; init; } = [];

    /// <summary>What mended its failures. They are no marks: none ends a record.</summary>
    public IReadOnlyList<FollowUpMend> Mends { get; init; } = [];

    /// <summary>The mark that ended it, done or dropped; null while it is open.</summary>
    public FollowUpMark? Ended => Marks.FirstOrDefault(mark => mark.Kind != FollowUpMarkKind.Failed);

    /// <summary>
    /// The place among the marks of the failure that stands, its latest, mended or not; null where it is ended or was
    /// never marked failed.
    /// </summary>
    public int? Standing => Ended is null && Marks.Count > 0 ? Marks.Count - 1 : null;

    /// <summary>A failure stands: it is open and was marked failed.</summary>
    public bool Failing => Standing is not null;

    /// <summary>The mend of the failure at this place among the marks; null where it has none.</summary>
    public FollowUpMend? MendOf(int failure) => Mends.FirstOrDefault(mend => mend.Failure == failure);

    public static string PathOf(Address address) => $"{Folder}/{address}.md";

    /// <summary>The address a file's path names; null where it is not a record's.</summary>
    public static Address? AddressOf(string path) =>
        path.EndsWith(".md", StringComparison.Ordinal)
        && Addresses.Parse(path[(path.LastIndexOf('/') + 1)..^3]) is { Kind: Addresses.FollowUp } address
        && PathOf(address) == path
            ? address
            : null;

    public string Write()
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"# {Address} {Escalations.OneLine(Title)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"{FollowsLine}{Follows}\n");
        text.Append(CultureInfo.InvariantCulture, $"{CommitsLine}{string.Join(", ", Commits)}\n");
        text.Append(CultureInfo.InvariantCulture, $"{DaysLine}{Days}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"{TryHeading}\n\n{Section(Try)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"{JudgeHeading}\n\n{Section(Judge)}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"{MarksHeading}\n");
        return Marks.Select((mark, i) => (mark, i)).Aggregate(text.ToString(), (written, one) =>
            MendOf(one.i) is { } mend ? Mended(Marked(written, one.mark), mend) : Marked(written, one.mark));
    }

    /// <summary>A record's text with one more mark at its end, and the rest of it as it was.</summary>
    public static string Marked(string text, FollowUpMark mark)
    {
        var entry = new StringBuilder($"- {Word(mark.Kind)} {mark.At.ToString("O", CultureInfo.InvariantCulture)} {mark.How} {Escalations.OneLine(mark.By)}".TrimEnd());
        if (mark.Note.Trim() is { Length: > 0 } note)
        {
            foreach (var line in Lines(note))
            {
                entry.Append($"\n  > {line}".TrimEnd());
            }
        }

        return Added(text, entry.ToString());
    }

    /// <summary>A record's text with one more mend at its end, which is of the failure marked last before it.</summary>
    public static string Mended(string text, FollowUpMend mend) =>
        Added(text, $"- {MendWord} {mend.At.ToString("O", CultureInfo.InvariantCulture)} {mend.Task} {mend.Commit}");

    private static string Added(string text, string entry)
    {
        var lines = Lines(text);
        var written = new StringBuilder(string.Join('\n', lines).TrimEnd());
        if (!lines.Contains(MarksHeading))
        {
            written.Append(CultureInfo.InvariantCulture, $"\n\n{MarksHeading}");
        }

        return written.Append("\n\n").Append(entry).Append('\n').ToString();
    }

    public static string Word(FollowUpMarkKind kind) => kind switch
    {
        FollowUpMarkKind.Done => "done",
        FollowUpMarkKind.Failed => "failed",
        _ => "dropped",
    };

    /// <summary>The record a file holds; null where the text is not one.</summary>
    public static FollowUpRecord? Read(Address address, string text)
    {
        var lines = Lines(text.TrimStart('\uFEFF'));
        var heading = $"# {address} ";
        var marksAt = Array.LastIndexOf(lines, MarksHeading);
        var body = marksAt < 0 ? lines : lines[..marksAt];
        var tryAt = Array.IndexOf(body, TryHeading);
        var judgeAt = Array.IndexOf(body, JudgeHeading);
        var head = body[..(tryAt < 0 ? body.Length : tryAt)];
        string? Field(string name) => head.FirstOrDefault(line => line.StartsWith(name, StringComparison.Ordinal))?[name.Length..].Trim();

        if (lines.FirstOrDefault(line => line.StartsWith(heading, StringComparison.Ordinal))?[heading.Length..].Trim() is not { Length: > 0 } title
            || Addresses.Parse(Field(FollowsLine) ?? "") is not { Kind: Addresses.Task or Addresses.Plan } follows
            || !int.TryParse(Field(DaysLine), NumberStyles.None, CultureInfo.InvariantCulture, out var days)
            || days > LeaveFollowUp.MostDays
            || tryAt < 0
            || judgeAt < tryAt)
        {
            return null;
        }

        var marks = new List<FollowUpMark>();
        var mends = new List<FollowUpMend>();
        for (var i = marksAt < 0 ? lines.Length : marksAt + 1; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            // A mark that cannot be read leaves the whole record unread, so that a closed one is never taken for open.
            if (lines[i].Split(' ', 5) is not ["-", var word, var at, var how, .. var by]
                || !DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when))
            {
                return null;
            }

            if (word == MendWord)
            {
                if (by is not [var commit] || marks is not [.., { Kind: FollowUpMarkKind.Failed }])
                {
                    return null;
                }

                mends.Add(new FollowUpMend(marks.Count - 1, how, commit, when));
                continue;
            }

            if (Kind(word) is not { } kind)
            {
                return null;
            }

            var note = new List<string>();
            while (i + 1 < lines.Length && lines[i + 1].StartsWith("  >", StringComparison.Ordinal))
            {
                var line = lines[++i][3..];
                note.Add(line.StartsWith(' ') ? line[1..] : line);
            }

            marks.Add(new FollowUpMark(kind, string.Join('\n', note), by is [var name] ? name : "", how, when));
        }

        return new FollowUpRecord
        {
            Address = address,
            Title = title,
            Follows = follows,
            Commits = (Field(CommitsLine) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Days = days,
            Try = string.Join('\n', body[(tryAt + 1)..judgeAt]).Trim(),
            Judge = string.Join('\n', body[(judgeAt + 1)..]).Trim(),
            Marks = marks,
            Mends = mends,
        };
    }

    private static FollowUpMarkKind? Kind(string word) =>
        Enum.GetValues<FollowUpMarkKind>().Cast<FollowUpMarkKind?>().FirstOrDefault(kind => Word(kind!.Value) == word);

    // A heading of the text's own would read as one of the record's.
    private static string Section(string text) =>
        string.Join('\n', Lines(text.Trim()).Select(line => line.StartsWith("# ", StringComparison.Ordinal) || line.StartsWith("## ", StringComparison.Ordinal)
            ? $"###{line.TrimStart('#')}"
            : line));

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');
}
