using System.Globalization;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary>The <c>salon followup</c> commands, over the records of the repository the command is run in.</summary>
/// <param name="build">Says whether the build that runs the command holds a record's work; null where its commit is not known.</param>
internal sealed class FollowUpCommand(
    string folder, TextWriter output, ISourceControl sourceControl, FollowUpMarks marks, TimeProvider time, BuildWork? build)
{
    /// <summary><c>salon followup list</c>: the records that nobody has ended, or the one whose address is given, in full.</summary>
    public int List(string? address)
    {
        var one = Parse(address);
        if (address is not null && one is null)
        {
            output.WriteLine("A follow-up is read by its address: salon followup list SAL-FU-1");
            return Program.Invalid;
        }

        try
        {
            var repository = PlanLandings.Open(folder, sourceControl);
            var (records, unread) = FollowUpRecords.Read(repository, repository.Head());
            var now = time.GetUtcNow();
            if (address is not null)
            {
                if (records.FirstOrDefault(read => read.Record.Address == one) is not { } found)
                {
                    output.WriteLine(unread.Contains(one!.Value) ? $"{one}'s record cannot be read." : $"{one} has no record here.");
                    return Program.Invalid;
                }

                Show(repository, found, now);
                return Program.Ok;
            }

            var open = records.Select(read => FollowUps.Of(read.Record, read.Arrived, now)).OfType<FollowUp>()
                .Select(followUp => Told(repository, followUp))
                .ToList();
            foreach (var followUp in open)
            {
                output.WriteLine($"{followUp.Address}  {State(followUp)}  {followUp.Title} (follows {followUp.Follows})");
                if (followUp.Build is { } holding)
                {
                    output.WriteLine($"    {holding.Said}");
                }
            }

            foreach (var damaged in unread)
            {
                output.WriteLine($"{damaged}  cannot be read");
            }

            if (open.Count == 0 && unread.Count == 0)
            {
                output.WriteLine("No follow-up record is open.");
            }

            return Program.Ok;
        }
        catch (SalonSetupException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }
    }

    /// <summary><c>salon followup done|fail|drop</c>: the person marks a record.</summary>
    public int Mark(string address, FollowUpMarkKind kind, string note)
    {
        if (Parse(address) is not { } record)
        {
            output.WriteLine("A follow-up is marked by its address, as in: salon followup done SAL-FU-1");
            return Program.Invalid;
        }

        try
        {
            var marked = marks.Mark(PlanLandings.Open(folder, sourceControl), record, kind, PlanMarksDone.ByCommand, note);
            output.WriteLine($"{record} is marked {FollowUpRecord.Word(kind)}, in a commit on {marked.Branch} at {marked.Commit[..Math.Min(12, marked.Commit.Length)]}.");
            return Program.Ok;
        }
        catch (SalonSetupException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }
    }

    /// <summary>A follow-up that a task leaves, as the person reads it before approving.</summary>
    internal static void Write(TextWriter output, FollowUpLeft left)
    {
        output.WriteLine($"Follow-up it leaves: {left.Title}");
        output.WriteLine($"  Due: {LeaveFollowUp.Due(left.Days)}");
        foreach (var (what, text) in new[] { ("What to try or measure", left.Try), ("How to tell good from bad", left.Judge) })
        {
            output.WriteLine($"  {what}:");
            foreach (var line in text.Split('\n'))
            {
                output.WriteLine($"    {line}");
            }
        }
    }

    private FollowUp Told(IRepository repository, FollowUp followUp) => build?.With(repository, followUp) ?? followUp;

    private void Show(IRepository repository, ReadFollowUp read, DateTimeOffset now)
    {
        var record = read.Record;
        var open = FollowUps.Of(record, read.Arrived, now) is { } followUp ? Told(repository, followUp) : null;
        var state = open is not null ? State(open) : FollowUpRecord.Word(record.Ended!.Kind);
        output.WriteLine($"{record.Address}  {state}  {record.Title} (follows {record.Follows})");
        if (open?.Build is { } holding)
        {
            output.WriteLine(holding.Said);
        }

        if (record.Commits.Count > 0)
        {
            output.WriteLine($"Commits: {string.Join(", ", record.Commits)}");
        }

        output.WriteLine();
        output.WriteLine("What to try or measure:");
        output.WriteLine(record.Try);
        output.WriteLine();
        output.WriteLine("How to tell good from bad:");
        output.WriteLine(record.Judge);
        var tasks = record.Mends.Count == 0 ? null : new TaskArchive(repository.MainRootFolder, sourceControl);
        for (var i = 0; i < record.Marks.Count; i++)
        {
            var mark = record.Marks[i];
            output.WriteLine();
            output.WriteLine($"Marked {FollowUpRecord.Word(mark.Kind)} on {Day(mark.At)} by {mark.By}{(mark.Note.Length > 0 ? $": {mark.Note}" : "")}");
            if (record.MendOf(i) is { } mend)
            {
                var task = tasks!.AddressOf(mend.Task)?.ToString() ?? mend.Task;
                output.WriteLine($"Mended on {Day(mend.At)} by task {task}, commit {mend.Commit[..Math.Min(12, mend.Commit.Length)]}");
            }
        }
    }

    private static string State(FollowUp followUp) => followUp.State switch
    {
        FollowUpState.Failed => "failed",
        FollowUpState.NotYetDue => followUp.Due is { } due ? $"due {Day(due)}" : "not yet due",
        _ => followUp.Said ?? "waiting on you",
    };

    private static string Day(DateTimeOffset at) => at.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Address? Parse(string? text) => Addresses.Parse(text) is { Kind: Addresses.FollowUp } address ? address : null;
}
