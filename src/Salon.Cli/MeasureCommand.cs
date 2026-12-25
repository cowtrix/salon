using System.Globalization;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Cli;

/// <summary>
/// `salon measure`: what <see cref="CompressionMeasure"/> counts over this repository's task archive, and with
/// `--turns` what <see cref="TurnMeasure"/> counts over the logs of its conversations in salon's data folder. It
/// writes only to the terminal. It takes no provider.
/// </summary>
internal sealed class MeasureCommand(TaskArchive archive, ISourceControl sourceControl, string working, string data, TextWriter output)
{
    public sealed record Request(DateTimeOffset? Since, DateTimeOffset? Until, IReadOnlyList<string> Builds, bool Turns);

    private const string Usage = "measure takes --turns, --since <date>, --until <date> and --build <id>, which may be repeated.";

    /// <summary>What the options ask; null where they are not understood, which <paramref name="refusal"/> then says.</summary>
    public static Request? Options(string[] options, out string? refusal)
    {
        refusal = null;
        DateTimeOffset? since = null;
        DateTimeOffset? until = null;
        var builds = new List<string>();
        var turns = false;
        for (var i = 0; i < options.Length; i++)
        {
            var name = options[i];
            if (name == "--turns")
            {
                turns = true;
                continue;
            }

            if (name is not ("--since" or "--until" or "--build"))
            {
                refusal = $"measure has no option '{name}'. {Usage}";
                return null;
            }

            if (i + 1 >= options.Length || options[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                refusal = $"{name} takes a value. {Usage}";
                return null;
            }

            var value = options[++i];
            if (name == "--build")
            {
                if (!builds.Contains(value, StringComparer.Ordinal))
                {
                    builds.Add(value);
                }

                continue;
            }

            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
            {
                refusal = $"{name} takes a date such as 2026-12-18, not '{value}'.";
                return null;
            }

            if (name == "--since" ? since is not null : until is not null)
            {
                refusal = $"{name} is given twice.";
                return null;
            }

            if (name == "--since")
            {
                since = date;
            }
            else
            {
                until = date;
            }
        }

        if (since is { } from && until is { } to && to <= from)
        {
            refusal = "--until must be later than --since.";
            return null;
        }

        if (turns && builds.Count > 0)
        {
            refusal = "--build selects builds of tasks, and --turns measures conversations: give one of them.";
            return null;
        }

        return new Request(since, until, builds, turns);
    }

    public int Run(Request range)
    {
        if (range.Turns)
        {
            return RunTurns(range);
        }

        var tasks = new List<MeasuredTask>();
        var unreadable = new List<string>();
        foreach (var id in archive.TaskIds())
        {
            try
            {
                tasks.Add(MeasuredTask.Of(archive.Saved(id)));
            }
            catch (SalonSetupException)
            {
                unreadable.Add(id);
            }
        }

        var whole = CompressionMeasure.Of(tasks);
        var report = new CompressionReport([.. whole.Attempts.Where(a => (range.Since is not { } s || a.Started >= s) && (range.Until is not { } u || a.Started < u))]);

        Line($"Measure of the first implement attempts of tasks of the 'reviewed' workflow, {report.Attempts.Count} in range.");
        Line("Time used for the dates: when the task's first implement attempt started, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");
        Line($"Builds: {(range.Builds.Count == 0 ? "every recorded build, each apart" : string.Join(", ", range.Builds))}");
        Line($"Overview consumption: {CompressionMeasure.OverviewConsumption}");

        Heading("Left out of every comparison");
        Tasks("Unfinished attempts (the log holds no finish)", report.Unfinished.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Attempts of no single known build", report.Excluded.Select(a => $"{a.TaskId} ({Build(a)})"));
        Tasks("Tasks whose records could not be read", unreadable);

        Heading("Missing evidence");
        var missing = report.Attempts
            .Select(a => (a.TaskId, Gaps: Gaps(a)))
            .Where(m => m.Gaps.Count > 0)
            .Select(m => $"{m.TaskId}: {string.Join("; ", m.Gaps)}")
            .ToList();
        Tasks("Attempts with a gap in the log", missing);

        var byBuild = report.ByBuild;
        IReadOnlyList<string> shown = range.Builds.Count == 0 ? [.. byBuild.Keys] : range.Builds;
        foreach (var build in shown)
        {
            Heading($"Build {Printable(build)}");
            if (byBuild.TryGetValue(build, out var split))
            {
                Figures(split);
            }
            else
            {
                Line("No finished attempt of this build records it as its one build.");
            }
        }

        if (range.Builds.Count > 0)
        {
            Heading($"Combined: {Printable(string.Join(", ", range.Builds))}");
            Figures(report.Combined(range.Builds));
        }

        Definitions();
        return Program.Ok;
    }

    private int RunTurns(Request range)
    {
        // The list holds main checkouts, and this may be run from a worktree.
        var mainRoot = PlanLandings.Open(working, sourceControl).MainRootFolder;
        var key = ListedKey(mainRoot);
        var weights = ConfigLoader.Weights(mainRoot);

        var conversations = new List<MeasuredConversation>();
        var unreadable = new List<(ConversationRole Role, string Name)>();
        var owners = new List<string>();
        Read(ConversationRole.Desk, "", DeskRoom.Folder(data, key));
        var plans = PlanNoteFile.Folder(data, key);
        foreach (var folder in Directory.Exists(plans) ? Directory.EnumerateDirectories(plans).Order(StringComparer.Ordinal) : Enumerable.Empty<string>())
        {
            Read(ConversationRole.Owner, Path.GetFileName(folder), folder);
        }

        foreach (var folder in SpecialistRoom.Folders(data, key).Order(StringComparer.Ordinal))
        {
            Read(ConversationRole.Specialist, Path.GetFileName(folder), folder);
        }

        var turns = TurnMeasure.Of(conversations, range.Since, range.Until);
        var givenUp = TurnMeasure.GivenUp(conversations, range.Since, range.Until);

        Line($"Measure of the turns of this repository's conversations, {turns.Count} in range.");
        Line("Time used for the dates: when the turn began, in UTC.");
        Line($"Dates: since {Date(range.Since, "the beginning")} (inclusive), until {Date(range.Until, "now")} (exclusive).");

        Heading("Left out of every figure");
        Tasks("Conversations whose log could not be read to its end", unreadable.Select(u => Conversation(u.Role, u.Name)));

        Role("Owners", ConversationRole.Owner);
        foreach (var plan in owners)
        {
            Heading($"Owner of {Printable(plan)}");
            if (unreadable.Contains((ConversationRole.Owner, plan)))
            {
                Line("Unknown: its log could not be read to its end.");
            }
            else
            {
                Turned(
                    TurnFigures.Of(turns.Where(t => t.Role == ConversationRole.Owner && t.Name == plan), weights),
                    givenUp.Count(c => c.Role == ConversationRole.Owner && c.Name == plan));
            }
        }

        Role("Desk", ConversationRole.Desk);
        Role("Specialists", ConversationRole.Specialist);

        foreach (var provider in turns.GroupBy(t => t.Provider).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            Heading($"Turns by length of break: {(provider.Key.Length == 0 ? "no recorded provider" : Printable(provider.Key))}");
            ByBreak([.. provider]);
        }

        foreach (var (label, role) in Roles)
        {
            Heading($"Split of fresh tokens: {label}");
            if (Unknown(role))
            {
                Line("Unknown: no log of these could be read to its end.");
            }
            else
            {
                Split([.. turns.Where(t => t.Role == role)], weights);
            }
        }

        Heading("Estimate of the saving");
        foreach (var (label, role) in Roles)
        {
            if (Unknown(role))
            {
                Line($"{label}: unknown, as no log of these could be read to its end.");
                continue;
            }

            var e = SavingEstimate.Of(turns.Where(t => t.Role == role));
            Line($"{label}: median fresh tokens of a turn that began a session {Median(e.BeganMedian)} ({e.Began} turns), "
                + $"of a turn after a break {Median(e.AfterBreakMedian)} ({e.AfterBreak} turns). "
                + $"Estimate of the saving: {Median(e.Saving)}.");
        }

        TurnDefinitions();
        return Program.Ok;

        void Read(ConversationRole role, string name, string folder)
        {
            var log = Path.Combine(folder, ConversationHost.LogFile);
            if (!File.Exists(log))
            {
                return;
            }

            if (role == ConversationRole.Owner)
            {
                owners.Add(name);
            }

            try
            {
                var read = new EventStore(log).ReadFrom(0);
                if (read.Problem is null)
                {
                    conversations.Add(new(role, name, read.Events));
                    return;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }

            unreadable.Add((role, name));
        }

        // Every log there is of the role was unreadable, so its figures are not nothing.
        bool Unknown(ConversationRole role) => unreadable.Any(u => u.Role == role) && conversations.All(c => c.Role != role);

        void Role(string label, ConversationRole role)
        {
            Heading(label);
            if (Unknown(role))
            {
                Line("Unknown: no log of these could be read to its end.");
                return;
            }

            if (unreadable.Count(u => u.Role == role) is var lost and > 0)
            {
                Line($"Without {lost} that could not be read.");
            }

            Turned(TurnFigures.Of(turns.Where(t => t.Role == role), weights), givenUp.Count(c => c.Role == role));
        }
    }

    private static readonly (string Label, ConversationRole Role)[] Roles =
        [("Owners", ConversationRole.Owner), ("Desk", ConversationRole.Desk), ("Specialists", ConversationRole.Specialist)];

    private string ListedKey(string mainRoot)
    {
        var root = Path.GetFullPath(mainRoot);
        try
        {
            return new RepositoryList(data, sourceControl).Read()
                    .FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase))?.Key
                ?? throw new SalonSetupException(SetupError.NothingToActOn,
                    $"{root} is not on this machine's list of repositories, so salon keeps no conversations of it to measure. 'salon repos add' lists it.");
        }
        catch (RepositoryListException e)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, e.Message);
        }
    }

    private static string Conversation(ConversationRole role, string name) => role switch
    {
        ConversationRole.Desk => "the Desk",
        ConversationRole.Owner => $"the owner of {name}",
        _ => $"the Specialist {name}",
    };

    private void Turned(TurnFigures f, int givenUp)
    {
        var sums = f.Turns == 0 || f.Unrecorded < f.Turns;
        var judged = f.AfterBreak > 0 || f.Unjudged == 0;
        Line($"Turns: {f.Turns}.{(f.Unrecorded > 0 ? $" No recorded usage: {f.Unrecorded}, in no sum." : "")}");
        Line($"Fresh tokens: {Known(f.Fresh, sums)}. Weighted tokens: {Known(f.Weighted, sums)}.");
        Line($"Turns after a break: {Known(f.AfterBreak, judged)}."
            + (f.Unjudged > 0 ? $" Over an hour and cannot be judged: {f.Unjudged}." : ""));
        Line($"Fresh tokens in turns after a break: {Known(f.FreshAfterBreak, judged)}.");
        Line($"Old session read again: {Known(f.ReadAgain, judged)}.");
        Line($"Turns after a break told only of a merge, an expected cost passed or an unchanged check: {Known(f.AfterBreakAskedNothing, judged)}.");
        Line($"Sessions given up for age: {givenUp}.");
    }

    private void ByBreak(IReadOnlyList<MeasuredTurn> turns)
    {
        Line($"Began a session, with no break: {turns.Count(t => t.Fresh)} turns.");
        foreach (var length in Enum.GetValues<BreakLength>())
        {
            var these = turns.Where(t => !t.Fresh && t.Length == length).ToList();
            if (length == BreakLength.Unknown)
            {
                if (these.Count > 0)
                {
                    Line($"{Sentence(Length(length))}: {these.Count} turns.");
                    FirstCalls(these);
                }

                continue;
            }

            var unsized = these.Count(t => t.Recorded && t.SessionBefore is null);
            var unrecorded = these.Count(t => !t.Recorded);
            var judged = these.Count == 0 || unsized + unrecorded < these.Count;
            Line($"{Sentence(Length(length))}: {these.Count} turns, {Known(these.Count(t => t.ReachedShare == true), judged)} reached 80% of the earlier session."
                + (unsized + unrecorded > 0 ? $" Cannot be judged: {unsized} with no known size of the session, {unrecorded} with no recorded usage." : ""));
            if (these.Count > 0)
            {
                FirstCalls(these);
            }
        }
    }

    private void FirstCalls(IReadOnlyList<MeasuredTurn> turns)
    {
        var both = turns.Where(t => t.FirstCallFresh is not null && t.SessionBefore is not null).ToList();
        Line(both.Count > 0
            ? $"  First call: {both.Sum(t => t.FirstCallFresh!.Value)} fresh tokens, beside {both.Sum(t => t.SessionBefore!.Value)} of the earlier session, in {both.Count} turns that record both."
            : "  First call's fresh tokens beside the earlier session's size: unknown.");
    }

    private void Split(IReadOnlyList<MeasuredTurn> turns, SalonConfig weights)
    {
        foreach (var place in Enum.GetValues<TurnPlace>())
        {
            var these = turns.Where(t => t.Place == place).ToList();
            var label = place switch
            {
                TurnPlace.AfterBreak => "After a break",
                TurnPlace.Began => "Began a session",
                TurnPlace.Compressed => "Compressed",
                _ => "The rest",
            };
            Line($"{label}: {Part(TurnFigures.Of(these, weights))}");
            if (place != TurnPlace.Rest)
            {
                continue;
            }

            foreach (var group in these.GroupBy(t => (t.Cause, t.Length)).OrderBy(g => g.Key.Cause, StringComparer.Ordinal).ThenBy(g => g.Key.Length))
            {
                Line($"  {group.Key.Cause}, {Length(group.Key.Length)}: {Part(TurnFigures.Of(group, weights))}");
            }
        }
    }

    private static string Part(TurnFigures f)
    {
        var sums = f.Turns == 0 || f.Unrecorded < f.Turns;
        return $"{f.Turns} turns{(f.Unrecorded > 0 ? $" ({f.Unrecorded} with no recorded usage)" : "")}, "
            + $"fresh tokens {Known(f.Fresh, sums)}, output tokens {Known(f.Output, sums)}, tool calls {Known(f.ToolCalls, sums)}.";
    }

    private static string Length(BreakLength length) => length switch
    {
        BreakLength.UnderFive => "break under 5 minutes",
        BreakLength.FiveToFifteen => "break of 5 to 15 minutes",
        BreakLength.FifteenToSixty => "break of 15 to 60 minutes",
        BreakLength.OverSixty => "break over 60 minutes",
        _ => "break not known",
    };

    private static string Sentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Known(long value, bool known) => known ? value.ToString(CultureInfo.InvariantCulture) : "unknown";

    private static string Median(double? value) => value is { } known ? known.ToString("0.#", CultureInfo.InvariantCulture) : "n/a";

    private void TurnDefinitions()
    {
        Heading("Definitions");
        Line("Fresh tokens: input less cached, output left out. Weighted tokens: fresh and output, times the model's weight in salon.json.");
        Line("Began a session: the turn's start is marked as beginning one, whatever ended the session before.");
        Line("Break: from the end of the last turn of the same session to the turn's start. A turn that began a session has none.");
        Line("After a break: began over an hour after that end, and its fresh tokens came to 80% or more of the session's size before it.");
        Line("Size before: the last size above zero the log records in the session before the turn. A size from before a compression does not count.");
        Line("Cannot be judged: over an hour, with no known size or no recorded usage. It is not counted as below 80%.");
        Line("Old session read again: of a turn after a break, the smaller of its fresh tokens and the earlier session's size.");
        Line("No recorded usage: the turn is counted as a turn, and is in no median and no sum.");
        Line("Split: each turn is in one place: after a break, else began a session, else compressed, else the rest.");
        Line("The rest is by the cause salon recorded, else by whether the turn was told of the person's words or of salon's lines only.");
        Line("Tool calls: every call the log records in the turn, of the harness's own tools and of salon's.");
        Line("Told only of a merge, an expected cost passed or an unchanged check: every line the turn was told of is salon's telling of one.");
        Line("Estimate: median fresh tokens of turns after a break, less the median of turns that began a session, times the turns after a break.");
        Line("It is an estimate and no measured saving. The median of an even number is the mean of the middle two; n/a where a median has no turns.");
        Line("Several model calls in one turn add up, so a long turn can reach 80% without the session having been read again. The log cannot tell these apart.");
        Line("A turn that was cut off is ended in the log only when salon next looks at the conversation, so the break after it reads short.");
        Line("Given up for age: a session salon ended as large and no longer kept by the provider, counted by when it ended.");
        Line("A session the provider lost, or one left for another provider, is not given up for age.");
        Line("First call: the fresh tokens of a turn's first model call, summed beside the size before, over the turns that record both.");
    }

    private static List<string> Gaps(MeasuredAttempt a)
    {
        var gaps = new List<string>();
        if (a.UnsizedReads > 0)
        {
            gaps.Add($"{a.UnsizedReads} of {a.Reads} reads have no recorded size");
        }

        if (a.CutReadPaths.Count > 0)
        {
            gaps.Add($"{a.CutReadPaths.Count} read paths were likely cut by the log and match no brief and no changed file");
        }

        return gaps;
    }

    private void Figures(CompressionSplit split)
    {
        Block("All attempts", split.All);
        Block("Compressed", split.Compressed);
        Block("Not compressed", split.NotCompressed);
        foreach (var (band, figures) in split.Bands)
        {
            Block($"Changed {Band(band)}", figures);
        }
    }

    private void Block(string label, CompressionFigures f)
    {
        var weak = f.Weak ? $" WEAK EVIDENCE: fewer than {CompressionFigures.Enough} attempts." : "";
        Line();
        Line($"{label}: {f.Attempts} attempts, {f.Compressed} compressed.{weak}");
        if (f.Attempts == 0)
        {
            return;
        }

        Line($"  Reads: {f.Reads} of {f.ReadFiles} read files, {f.WholeReads} whole-file reads, {f.UnsizedReads} with no recorded size.");
        Line($"  Whole-file share: {Share(f.WholeShare)} ({f.WholeChars} of {f.TextChars} characters, from the attempts' sized reads).");
        Line($"  Characters per attempt: {(f.CharsPerAttempt is { } per ? per.ToString("0", CultureInfo.InvariantCulture) : "n/a")} ({f.CompleteAttempts} attempts give every size).");
        Line($"  Rereading share: {Share(f.RereadShare)} ({f.RereadChars} of {f.AfterChars} characters read after compression; "
            + $"{f.RereadReads} of {f.AfterReads} reads, {f.UnsizedAfterReads} unsized).");
        Line($"  Read files named in the brief: {Share(f.NamedReadShare)} ({f.NamedReadFiles} of {f.ReadFiles}).");
        Line($"  Changed files named in the brief: {Share(f.NamedChangedShare)} ({f.NamedChangedFiles} of {f.ChangedFiles}).");
    }

    private void Definitions()
    {
        Heading("Definitions");
        Line("Sample: the first implement attempt of each task of the 'reviewed' workflow, counted once however often it restarted.");
        Line("Compressed: the attempt's log holds a session compression.");
        Line("Read file: a distinct path of a successful textual read. Whole-file read: a read by part or 'whole'. Shares divide sums, not averages.");
        Line("Rereading: after the first compression, characters read of a path read before it. Revisiting a path does not prove the same passage was read.");
        Line("Changed file: a distinct path the log says changed. Named in the brief: its path from the root appears in the task's description.");
        Line($"Size bands: by the number of changed files, none, 1 to 2, 3 to 5, 6 or more. Fewer than {CompressionFigures.Enough} attempts is weak evidence.");
        Line("Builds: the build recorded when the first attempt started. Shown apart: unfinished, no recorded build, unidentifiable and mixed builds.");
        Line("These figures show association. They do not show that one thing causes another.");
    }

    private static string Band(SizeBand band) => band switch
    {
        SizeBand.None => "no files",
        SizeBand.OneOrTwo => "1 to 2 files",
        SizeBand.ThreeToFive => "3 to 5 files",
        _ => "6 or more files",
    };

    private static string Build(MeasuredAttempt a) => a.BuildState switch
    {
        BuildState.Known => $"build {Printable(a.Build!)}",
        BuildState.Missing => "no recorded build",
        BuildState.Unidentifiable => "unidentifiable build",
        _ => "mixed builds",
    };

    private static string Share(double? share) => share is { } value ? $"{(value * 100).ToString("0.#", CultureInfo.InvariantCulture)}%" : "n/a";

    private static string Date(DateTimeOffset? date, string none) => date is { } value ? $"{value.ToUniversalTime():yyyy-MM-dd HH:mm}Z" : none;

    private static string Printable(string text) => FrictionCommand.Printable(text);

    private void Tasks(string what, IEnumerable<string> items)
    {
        var list = items.ToList();
        Line($"{what}: {(list.Count == 0 ? "none" : list.Count.ToString(CultureInfo.InvariantCulture))}");
        foreach (var item in list)
        {
            Line($"  {item}");
        }
    }

    private void Line(string text = "") => output.WriteLine(Printable(text));

    private void Heading(string text)
    {
        Line();
        Line($"== {text} ==");
    }
}
