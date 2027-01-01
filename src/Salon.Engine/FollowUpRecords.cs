using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A record as a commit has it.</summary>
/// <param name="Arrived">When the commit that brought its file to that history was made.</param>
public sealed record ReadFollowUp(FollowUpRecord Record, DateTimeOffset? Arrived);

/// <summary>The follow-up records of a repository: their addresses, and how they are written and read.</summary>
public static class FollowUpRecords
{
    /// <summary>The address of a new record. A repeated ask with the same <paramref name="claim"/> gives the same.</summary>
    public static Address Mint(Catalogue catalogue, IRepository repository, string? claim = null) =>
        catalogue.Mint(
            Addresses.FollowUp,
            Addressed(repository, repository.Head()).Select(address => address.Number).DefaultIfEmpty(0).Max(),
            claim);

    /// <summary>
    /// Writes a record into a checkout, for whoever commits its work to commit with it, and answers its path from the top.
    /// </summary>
    public static string Write(string checkout, FollowUpRecord record)
    {
        var path = FollowUpRecord.PathOf(record.Address);
        var file = Path.Combine(checkout, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, record.Write());
        return path;
    }

    /// <summary>The records a commit holds, by number, and those of them that are no record to read.</summary>
    /// <param name="arrived">
    /// What is already known of when each arrived, which is added to. Used only while <paramref name="commit"/> is the
    /// one checked out.
    /// </param>
    public static (IReadOnlyList<ReadFollowUp> Records, IReadOnlyList<Address> Unread) Read(
        IRepository repository, string commit, Dictionary<Address, (string Branch, string Commit, DateTimeOffset At)>? arrived = null)
    {
        var addresses = Addressed(repository, commit);
        var branch = arrived is null || addresses.Count == 0 ? null : repository.CheckedOutBranch();
        // A checkout switched since the commit was read names a branch that is not the commit's.
        if (branch is not null && repository.Head() != commit)
        {
            branch = null;
        }

        var texts = repository.ReadFilesAt([.. addresses.Select(address => (commit, FollowUpRecord.PathOf(address)))]);
        var records = new List<ReadFollowUp>();
        var unread = new List<Address>();
        for (var i = 0; i < addresses.Count; i++)
        {
            if (texts[i] is not { } text || FollowUpRecord.Read(addresses[i], text) is not { } record)
            {
                unread.Add(addresses[i]);
                continue;
            }

            records.Add(new ReadFollowUp(record, ArrivedAt(repository, commit, addresses[i], branch, arrived)));
        }

        return (records, unread);
    }

    private static List<Address> Addressed(IRepository repository, string commit) =>
    [
        .. repository.ListFilesAt(commit, FollowUpRecord.Folder).Select(FollowUpRecord.AddressOf).OfType<Address>().OrderBy(address => address.Number),
    ];

    // The history is that of first parents, so a record that came with a merge arrives at the merge, and a later
    // commit of a mark changes the file without bringing it again. What was found on another branch is not reused: that
    // branch's commit can lie behind this one by a merge, and this history then got the record later.
    private static DateTimeOffset? ArrivedAt(
        IRepository repository, string commit, Address address, string? branch, Dictionary<Address, (string Branch, string Commit, DateTimeOffset At)>? known)
    {
        if (known is not null && known.TryGetValue(address, out var was) && was.Branch == branch && repository.IsAncestor(was.Commit, commit))
        {
            return was.At;
        }

        var path = FollowUpRecord.PathOf(address);
        for (var count = 32; ; count *= 8)
        {
            var log = repository.Log(commit, count);
            var holding = repository.ReadFilesAt([.. log.Select(entry => (entry.Commit, path))]).TakeWhile(text => text is not null).Count();
            if (holding == log.Count && log.Count == count)
            {
                continue;
            }

            if (holding == 0)
            {
                return null;
            }

            var first = log[holding - 1];
            if (known is not null && branch is not null)
            {
                known[address] = (branch, first.Commit, first.Info.Time);
            }

            return first.Info.Time;
        }
    }
}

/// <summary>A mark made of a record.</summary>
public sealed record FollowUpMarked(Address Address, FollowUpMarkKind Kind, string Branch, string Commit);

/// <summary>
/// What is written into a follow-up record: what the person says of it, by <c>salon followup</c> and the page, and the
/// mends salon records. Each is one commit on the repository's branch. No agent has a way to make one.
/// </summary>
public sealed class FollowUpMarks(TimeProvider time)
{
    /// <summary>
    /// Writes the mark into the record's file, commits that file alone and brings the repository's branch up to it.
    /// Throws <see cref="SalonSetupException"/>, with nothing committed or written, where the mark cannot be made.
    /// </summary>
    /// <param name="how"><see cref="PlanMarksDone.ByCommand"/> or <see cref="PlanMarksDone.ByPage"/>.</param>
    public FollowUpMarked Mark(IRepository repository, Address address, FollowUpMarkKind kind, string how, string note)
    {
        if (address.Kind != Addresses.FollowUp)
        {
            throw Refused($"{address} is not the address of a follow-up.");
        }

        if (kind != FollowUpMarkKind.Done && string.IsNullOrWhiteSpace(note))
        {
            throw Refused(kind == FollowUpMarkKind.Failed
                ? "A failed follow-up needs a note that says what did not work."
                : "A dropped follow-up needs a note that says why it is given up.");
        }

        var word = FollowUpRecord.Word(kind);
        var branch = Write(repository, address, "mark", word, (record, text, _) =>
        {
            if (record.Ended is { } ended)
            {
                throw Refused($"{address} is already marked {FollowUpRecord.Word(ended.Kind)}.");
            }

            if (kind == FollowUpMarkKind.Dropped && !record.Failing)
            {
                throw Refused($"{address} has no failure that stands, and only a failed follow-up is dropped. `salon followup fail {address} --note <text>` records one.");
            }

            return FollowUpRecord.Marked(text, new FollowUpMark(kind, note.Trim(), repository.UserName(), how, time.GetUtcNow()));
        });

        return new FollowUpMarked(address, kind, branch!, repository.Head());
    }

    /// <summary>
    /// Writes into a record the task that mended one of its failures, for salon alone: nothing a person or an agent
    /// calls comes here. Writes nothing where that failure no longer stands, as the record was ended or failed again
    /// since, where its mend is already written, or where the checkout's branch does not hold
    /// <paramref name="commit"/>. Throws <see cref="SalonSetupException"/> where the checkout refuses a commit now,
    /// for the caller to try again later.
    /// </summary>
    /// <param name="failure">The place of the failure among the record's marks.</param>
    public void Mend(IRepository repository, Address address, int failure, string task, string commit) =>
        Write(repository, address, "mend", "mended", (record, text, head) =>
            record.Standing == failure && record.MendOf(failure) is null && repository.IsAncestor(commit, head)
                ? FollowUpRecord.Mended(text, new FollowUpMend(failure, task, commit, time.GetUtcNow()))
                : null);

    /// <summary>
    /// Commits what <paramref name="change"/> makes of the record's text, that file alone, and brings the repository's
    /// branch up to it. Answers the branch; null where the change was to write nothing.
    /// </summary>
    private static string? Write(
        IRepository repository, Address address, string entry, string word, Func<FollowUpRecord, string, string, string?> change)
    {
        var branch = repository.CheckedOutBranch()
            ?? throw Refused($"The repository is on no branch, so the {entry} cannot be committed. Switch to the repository's branch.");
        if (Catalogue.IsOfAnAddress(address.Prefix, branch))
        {
            throw Refused($"Branch {branch} is checked out, and a {entry} is committed on the repository's branch. Switch to it.");
        }

        if (repository.UnderWay() is { } under)
        {
            throw Refused($"The repository has {under} under way, so the {entry} cannot be committed. Conclude or abort that first.");
        }

        var path = FollowUpRecord.PathOf(address);
        var head = repository.Head();
        if (repository.ReadFileAt(head, path) is not { } text)
        {
            throw Refused($"{address} has no record on {branch}.");
        }

        if (FollowUpRecord.Read(address, text) is not { } record)
        {
            throw Refused($"{path} on {branch} cannot be read as a record. Put it right by hand.");
        }

        if (change(record, text, head) is not { } marked)
        {
            return null;
        }

        var file = Path.Combine(repository.MainRootFolder, path);
        if (PlanDocumentMoves.Uncommitted(repository, head, path, File.Exists(file) ? File.ReadAllText(file) : "") is { } changed)
        {
            throw Refused(changed);
        }

        var message = CommitLines.Message(CommitKind.Tick, $"{address} {word}");
        var commit = PlanLandings.Written(repository, address, head, path, marked, message);
        if (repository.Head() != head)
        {
            throw Refused($"{branch} moved while {address} was being marked {word}. Mark it again.");
        }

        // Where landings are squashed the branch is kept linear, so it is moved up to the commit and never merged.
        if ((ConfigLoader.Load(repository.MainRootFolder).SquashesLandings ? repository.FastForward(commit) : repository.Merge(commit, message)) is { } said)
        {
            throw Refused($"{address} could not be marked {word} on {branch} without touching other work: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}");
        }

        return branch;
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
