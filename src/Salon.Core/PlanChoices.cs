using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>One option of a choice, as its line gives it.</summary>
public sealed record PlanOption(string Letter, bool Recommended, string Label, string LeadsTo, string CostToUndo);

/// <summary>What a <c>Does:</c> line names: a step by its address, or steps by their ids in a plan that has no address.</summary>
public sealed record DoesLine(StepAddress? Step, IReadOnlyList<string> Ids, string? Path);

public sealed partial record PlanStep
{
    /// <summary>Something the person decides, which no task does.</summary>
    public bool Choice { get; init; }

    /// <summary>The letter of the gate a choice is written at.</summary>
    public string? At { get; init; }

    /// <summary>Marked <c>unawaited</c>: nothing waits on the choice.</summary>
    public bool Unawaited { get; init; }

    /// <summary>
    /// The indented lines beneath it that are not words of its text: a choice's options, <c>Why:</c> and <c>Does:</c>
    /// lines, and <c>Read:</c> lines. Each is as written, without its <c>- </c>, and they are written back as they are.
    /// </summary>
    public IReadOnlyList<string> Beneath { get; init; } = [];

    public IReadOnlyList<PlanOption> Options => [.. Beneath.Select(Plans.OptionOf).OfType<PlanOption>()];

    /// <summary>Why the recommended option is recommended; null where no line says.</summary>
    public string? Why => Beneath.FirstOrDefault(l => l.StartsWith("Why:", StringComparison.Ordinal))?[4..].Trim();

    /// <summary>The paths its <c>Files:</c> items list, as written; empty where it has none.</summary>
    public IReadOnlyList<string> Files => [.. Beneath.Where(l => l.StartsWith("Files:", StringComparison.Ordinal))
        .SelectMany(l => l[6..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        .Select(p => p.Trim('`', ' '))];

    /// <summary>Whether a <c>Files:</c> item is written, empty or not.</summary>
    public bool HasFilesItem => Beneath.Any(l => l.StartsWith("Files:", StringComparison.Ordinal));

    /// <summary>Why it may share a file with a step it does not come after, from its <c>Same file:</c> item; null where it has none.</summary>
    public string? SameFile => Beneath.FirstOrDefault(l => l.StartsWith("Same file:", StringComparison.Ordinal))?[10..].Trim();

    /// <summary>How the person tells good from bad, from its <c>Tell:</c> items; null where they say nothing.</summary>
    public string? Tell => string.Join(' ', Beneath.Where(l => l.StartsWith("Tell:", StringComparison.Ordinal)).Select(l => l[5..].Trim()).Where(said => said.Length > 0)) is { Length: > 0 } tell ? tell : null;

    /// <summary>Whether a <c>Tell:</c> or <c>Due:</c> item is written, empty or not: only a follow-up takes them.</summary>
    public bool HasFollowUpItem => HasTellItem || Beneath.Any(l => l.StartsWith("Due:", StringComparison.Ordinal));

    /// <summary>Whether a <c>Tell:</c> item is written, empty or not.</summary>
    public bool HasTellItem => Beneath.Any(l => l.StartsWith("Tell:", StringComparison.Ordinal));

    /// <summary>
    /// The days until a follow-up is due, from its <c>Due:</c> item: nought where it has none, and null where what is
    /// written is no one whole number from 0 to <see cref="LeaveFollowUp.MostDays"/>.
    /// </summary>
    public int? Due => Beneath.Where(l => l.StartsWith("Due:", StringComparison.Ordinal)).ToList() switch
    {
        [] => 0,
        [var one] when int.TryParse(one.AsSpan(4).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var days) && days <= LeaveFollowUp.MostDays => days,
        _ => null,
    };

    public IReadOnlyList<DoesLine> Does => [.. Beneath.Select(Plans.DoesOf).OfType<DoesLine>()];

    public IReadOnlyList<GateRead> Reads => [.. Beneath.Select(GateLines.Parse).OfType<GateRead>()];
}

public static partial class Plans
{
    [GeneratedRegex(@"^([a-z])\)\s*(\(recommended\))?\s*(.*)$")]
    private static partial Regex OptionLine();

    [GeneratedRegex(@"^Does:\s+(.+?)\s+of\s+`([^`]+)`\.?$")]
    private static partial Regex DoesInFile();

    [GeneratedRegex(@"^Does:\s+(\S+?)\.?$")]
    private static partial Regex DoesStep();

    [GeneratedRegex(@"\[\[([a-z][a-z0-9]*(?:\.[0-9]+)?)\]\]")]
    private static partial Regex LinkedStep();

    [GeneratedRegex(@"\b[A-Z0-9]{3}-PL-[0-9]+[a-z][a-z0-9]*(?:\.[0-9]+)?\b")]
    private static partial Regex StepNamed();

    internal static PlanOption? OptionOf(string line)
    {
        if (OptionLine().Match(line) is not { Success: true } option)
        {
            return null;
        }

        var cells = option.Groups[3].Value.Split('|', 3, StringSplitOptions.TrimEntries);
        return new PlanOption(option.Groups[1].Value, option.Groups[2].Success, cells[0], cells.ElementAtOrDefault(1) ?? "", cells.ElementAtOrDefault(2) ?? "");
    }

    internal static DoesLine? DoesOf(string line)
    {
        if (DoesInFile().Match(line) is { Success: true } inFile)
        {
            var ids = inFile.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return new DoesLine(null, ids, inFile.Groups[2].Value);
        }

        return DoesStep().Match(line) is { Success: true } one && Addresses.ParseStep(one.Groups[1].Value) is { } step
            ? new DoesLine(step, [], null)
            : null;
    }

    /// <summary>Whether an indented line beneath a step, given without its <c>- </c>, is one salon reads apart from the step's words.</summary>
    private static bool ReadApart(string line, bool choice) =>
        GateLines.Parse(line) is not null
        || line.StartsWith("Files:", StringComparison.Ordinal)
        || line.StartsWith("Same file:", StringComparison.Ordinal)
        || line.StartsWith("Tell:", StringComparison.Ordinal)
        || line.StartsWith("Due:", StringComparison.Ordinal)
        || (choice && (OptionLine().IsMatch(line) || line.StartsWith("Why:", StringComparison.Ordinal) || line.StartsWith("Does:", StringComparison.Ordinal)));

    /// <summary>
    /// The step written with an id in a plan that has no address, <c>- [ ] R9.</c> or <c>- [ ] **A1**</c>: its line
    /// from 1 and whether it is ticked. Null where the text has no such step. None is read inside a fenced block.
    /// </summary>
    public static (int Line, bool Ticked)? StepById(string text, string id)
    {
        var written = new Regex($@"^\s*[-*] \[([ xX])\]\s+(?:\*\*{Regex.Escape(id)}\.?\*\*|{Regex.Escape(id)}\.)(?=\s|$)");
        var lines = text.Split('\n');
        string? fence = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (Fence().Match(line) is { Success: true } marks && (fence is not null || marks.Groups[1].Value[0] != '`' || !marks.Groups[2].Value.Contains('`')))
            {
                var mark = marks.Groups[1].Value;
                fence = fence is null ? mark
                    : mark[0] == fence[0] && mark.Length >= fence.Length && marks.Groups[2].Value.Trim().Length == 0 ? null
                    : fence;
            }
            else if (fence is null && written.Match(line) is { Success: true } found)
            {
                return (i + 1, found.Groups[1].Value != " ");
            }
        }

        return null;
    }

    /// <summary>
    /// The plan with the text of each file its <c>Does:</c> lines name, as <paramref name="text"/> gives it, which
    /// gives null for a file that is not there. Without it the steps those lines name by id are not checked.
    /// </summary>
    public static PlanDocument WithNamed(PlanDocument plan, Func<string, string?> text)
    {
        var paths = plan.Steps.SelectMany(s => s.Does).Select(d => d.Path).OfType<string>().Distinct().ToList();
        return paths.Count == 0 ? plan : plan with { Named = paths.ToDictionary(p => p, text) };
    }

    /// <summary>
    /// What is refused of the <c>Does:</c> lines a change adds, whether or not the plan is approved: each must name
    /// steps that are there, unticked and of a plan not approved. <paramref name="plans"/> is the other plans.
    /// </summary>
    public static IReadOnlyList<PlanProblem> DoesAdded(PlanDocument was, PlanDocument now, IReadOnlyList<PlanDocument> plans)
    {
        var all = ByAddress([now, .. plans]);
        return
        [
            .. now.Steps.Where(s => s is { Choice: true, Dropped: false }).SelectMany(choice =>
            {
                var stood = was.Find(choice.Letter)?.Beneath ?? [];
                return choice.Beneath.Except(stood).Select(DoesOf).OfType<DoesLine>()
                    .SelectMany(does => DoesRefusals(now, choice, does, all));
            }),
        ];
    }

    /// <summary>
    /// What is refused of the steps a change adds or rewrites, whether or not the plan is approved: a step that names a
    /// step of another plan beside words of order and does not wait on it, a step that lists a file another step
    /// lists with neither coming after the other, and a step given a wait on what an approved plan since declined had
    /// not landed. The plan's other steps are not held to any of these. A file shared with a step of a plan not
    /// approved is left to that plan's approval to refuse. <paramref name="plans"/> is the other plans.
    /// </summary>
    public static IReadOnlyList<PlanProblem> TogetherAdded(PlanDocument was, PlanDocument now, IReadOnlyList<PlanDocument> plans)
    {
        var held = now.Steps.Where(s => was.Find(s.Letter) is not { } stood || !Same(stood, s))
            .Select(s => new StepAddress(now.Address, s.Letter)).ToHashSet();
        var all = ByAddress([now, .. plans]);
        var problems = new List<PlanProblem>();
        CheckUnwrittenWaits(all, problems, held);
        CheckSharedFiles(all, problems, held);
        CheckAddedDeclinedWaits(was, now, all, problems);
        return [.. problems.Where(p => p.Plan == now.Address && p.Letter is not null && held.Contains(new StepAddress(p.Plan, p.Letter)))];
    }

    // CheckTogether passes over an approved plan's waits on an approved one since declined, so those a change adds are refused here.
    private static void CheckAddedDeclinedWaits(PlanDocument was, PlanDocument now, Dictionary<Address, PlanDocument> plans, List<PlanProblem> problems)
    {
        foreach (var step in now.Steps.Where(s => s is { Ticked: false, Dropped: false }))
        {
            var stood = was.Find(step.Letter)?.After ?? [];
            problems.AddRange(step.After.Except(stood)
                .Where(after => now.Approved && plans.TryGetValue(after.Thing, out var other)
                    && other is { Approved: true, Declined: true } && !HadLanded(other, after))
                .Select(after => WaitsOnDeclined(now, step, after)));
        }
    }

    private static bool Same(PlanStep one, PlanStep other) =>
        one.Text == other.Text && one.After.SequenceEqual(other.After) && one.Beneath.SequenceEqual(other.Beneath);

    private static Dictionary<Address, PlanDocument> ByAddress(IEnumerable<PlanDocument> plans)
    {
        var found = new Dictionary<Address, PlanDocument>();
        foreach (var plan in plans)
        {
            found.TryAdd(plan.Address, plan);
        }

        return found;
    }

    private static string Called(PlanStep step) => $"{(step.Choice ? "Choice" : "Step")} {step.Letter} on line {step.Line}";

    private static PlanProblem Refused(PlanProblemCode code, PlanDocument plan, PlanStep step, string message) =>
        new(code, plan.Address, step.Letter, step.Line, message);

    /// <summary>What one plan's follow-ups, and its <c>Tell:</c> and <c>Due:</c> items, are refused for.</summary>
    private static void CheckFollowUps(PlanDocument plan, List<PlanProblem> problems)
    {
        foreach (var step in plan.Steps)
        {
            if (!plan.IsFollowUp(step))
            {
                if (step.HasFollowUpItem)
                {
                    problems.Add(Refused(PlanProblemCode.BadTell, plan, step, $"{Called(step)} has a `Tell:` or `Due:` item and is no follow-up. Only a `human` step or part after the last gate, that no step waits on and that has no parts, takes them."));
                }

                continue;
            }

            if (step.Tell is null)
            {
                problems.Add(Refused(PlanProblemCode.NoTell, plan, step, $"{Called(step)} is a follow-up: the person's, after the last gate, and no step waits on it. Give it an indented `- Tell:` item that says how to tell good from bad."));
            }

            if (step.Due is null)
            {
                problems.Add(Refused(PlanProblemCode.BadDue, plan, step, $"{Called(step)} has a `Due:` item that is not one whole number of days from 0 to {LeaveFollowUp.MostDays}."));
            }
        }
    }

    /// <summary>What one plan's choices and <c>Read:</c> lines are refused for, as far as the plan alone can tell.</summary>
    private static void CheckChoices(PlanDocument plan, List<PlanProblem> problems)
    {
        var alone = ByAddress([plan]);
        foreach (var step in plan.Steps)
        {
            if (!step.Gate && step.Reads.Count > 0)
            {
                problems.Add(Refused(PlanProblemCode.BadRead, plan, step, $"{Called(step)} has a `Read:` line beneath it, and is not a gate."));
            }

            if (step.HasFilesItem)
            {
                if (step.Gate || step.Human || step.Choice || step.Dropped)
                {
                    problems.Add(Refused(PlanProblemCode.BadFiles, plan, step, $"{Called(step)} has a `Files:` item, and is a gate, a step for the person, a choice or dropped. Only a step that salon runs lists files."));
                }
                else if (step.Files.Count == 0)
                {
                    problems.Add(Refused(PlanProblemCode.BadFiles, plan, step, $"{Called(step)} has an empty `Files:` item."));
                }
                else if (step.Files.FirstOrDefault(IsBadPath) is { } bad)
                {
                    problems.Add(Refused(PlanProblemCode.BadFiles, plan, step, $"{Called(step)} lists `{bad}` in `Files:`, which is absolute or holds `..`. Paths are relative to the repository, with forward slashes."));
                }
            }

            if (!step.Choice)
            {
                if (step.At is not null || step.Unawaited)
                {
                    problems.Add(Refused(PlanProblemCode.BadChoice, plan, step,
                        $"{Called(step)} is marked `{(step.At is null ? "unawaited" : "at")}`, which only a choice is."));
                }

                continue;
            }

            if (step.Human || step.Spends || step.Gate || step.Planning || step.Small || step.Large || step.Of is not null || plan.PartsOf(step.Letter).Count > 0)
            {
                problems.Add(Refused(PlanProblemCode.BadChoice, plan, step,
                    $"{Called(step)} is marked as a step is, or has parts. A choice is never run and takes no size: its marks are `after`, `at`, `choice`, `unawaited` and `dropped`."));
            }

            if (step.Dropped)
            {
                continue;
            }

            if (step.After.Count == 0 && step.At is null)
            {
                problems.Add(Refused(PlanProblemCode.BadChoice, plan, step, $"{Called(step)} has no `after` and no `at`."));
            }
            else if (step.After.Count > 0 && step.At is not null)
            {
                problems.Add(Refused(PlanProblemCode.BadChoice, plan, step, $"{Called(step)} has both `after` and `at`. A choice at a gate waits on what the gate waits on."));
            }

            if (step.At is { } at && plan.Find(at) is not { Gate: true, Choice: false, Dropped: false })
            {
                problems.Add(Refused(PlanProblemCode.BadChoice, plan, step, $"{Called(step)} is written at {at}, which is not a gate of this plan."));
            }

            if (step.Unawaited)
            {
                if (step.At is null)
                {
                    problems.Add(Refused(PlanProblemCode.BadChoice, plan, step, $"{Called(step)} is marked `unawaited` and is not written `at` a gate."));
                }

                if (Waiter(plan, step, plan) is { } waiter)
                {
                    problems.Add(Refused(PlanProblemCode.BadChoice, plan, step, $"{Called(step)} is marked `unawaited`, and {waiter.Letter} waits on it."));
                }
            }
            else if (plan.GateCarrying(step.Letter) is null)
            {
                problems.Add(Refused(PlanProblemCode.NoGateLands, plan, step, $"{Called(step)} is landed by no gate of its plan, and is not marked `unawaited`."));
            }

            CheckOptions(plan, step, problems);
            foreach (var does in step.Does)
            {
                if (does.Step is { } named && named.Plan == plan.Address)
                {
                    problems.AddRange(HeldByDoes(plan, step, named, alone));
                }

                if (!plan.Approved && !plan.Finished && !plan.Declined && (does.Path is not null || does.Step?.Plan == plan.Address))
                {
                    problems.AddRange(DoesRefusals(plan, step, does, alone));
                }
            }

            if (!plan.Approved && !plan.Finished && !plan.Declined && !step.Ticked && (step.After.Count > 0 || step.At is not null))
            {
                var cross = false;
                if (Stands(new StepAddress(plan.Address, step.Letter), alone, [], ref cross) && !cross)
                {
                    problems.Add(Settled(plan, step));
                }
            }
        }

        foreach (var step in plan.Steps.Where(s => s is { Choice: false, Dropped: false }))
        {
            // Walking what a step waits on is costly, so it is done only for one that names a choice.
            if (Named(plan, step, alone) is not { Count: > 0 } named)
            {
                continue;
            }

            var cross = false;
            var waits = WaitedOn(new StepAddress(plan.Address, step.Letter), alone, ref cross);
            if (!cross)
            {
                problems.AddRange(named.Where(n => !waits.Contains(n)).Select(n => NotWaitedOn(plan, step, n)));
            }
        }
    }

    /// <summary>What choices are refused for that only the plans together can tell.</summary>
    private static void CheckChoicesTogether(Dictionary<Address, PlanDocument> plans, List<PlanProblem> problems)
    {
        foreach (var plan in plans.Values)
        {
            var held = !plan.Approved && !plan.Finished && !plan.Declined;
            foreach (var step in plan.Steps.Where(s => !s.Dropped))
            {
                var at = new StepAddress(plan.Address, step.Letter);
                var cross = false;
                if (!step.Choice)
                {
                    if (Named(plan, step, plans) is { Count: > 0 } named)
                    {
                        var waits = WaitedOn(at, plans, ref cross);

                        // Check has said this of its own choices where the step's waits stay in its plan.
                        problems.AddRange(named.Where(n => !waits.Contains(n) && (cross || n.Plan != plan.Address))
                            .Select(n => NotWaitedOn(plan, step, n) with { Others = CanMend(n, plans) }));
                    }

                    continue;
                }

                var others = plans.Values.Where(p => p.Address != plan.Address).ToList();
                var elsewhere = others.Select(p => (p.Address, Step: Waiter(p, step, plan))).Where(w => w.Step is not null).ToList();
                if (step.Unawaited && elsewhere.Count > 0)
                {
                    problems.Add(Refused(PlanProblemCode.BadChoice, plan, step,
                        $"{Called(step)} is marked `unawaited`, and {elsewhere[0].Address}{elsewhere[0].Step!.Letter} waits on it.")
                        with { Others = [.. elsewhere.Select(w => w.Address)] });
                }
                else if (!step.Unawaited && elsewhere.Count == 0 && Waiter(plan, step, plan) is null)
                {
                    problems.Add(Refused(PlanProblemCode.NothingWaits, plan, step, $"Nothing waits on {Lower(Called(step))}, and it is not marked `unawaited`."));
                }

                foreach (var does in step.Does.Where(d => d.Step is { } s && s.Plan != plan.Address))
                {
                    problems.AddRange(HeldByDoes(plan, step, does.Step!.Value, plans).Select(p => p with { Others = [does.Step!.Value.Plan] }));
                    if (held)
                    {
                        problems.AddRange(DoesRefusals(plan, step, does, plans));
                    }
                }

                if (held && !step.Ticked && (step.After.Count > 0 || step.At is not null) && Stands(at, plans, [], ref cross) && cross)
                {
                    problems.Add(Settled(plan, step));
                }
            }
        }
    }

    /// <summary>
    /// What steps are refused for that name a step of another plan beside words of order, and do not wait on it:
    /// an order written only in words. Where the named step waits on the step, the order is written the other way.
    /// </summary>
    private static void CheckUnwrittenWaits(Dictionary<Address, PlanDocument> plans, List<PlanProblem> problems, IReadOnlySet<StepAddress> held)
    {
        foreach (var plan in plans.Values.Where(p => !p.Finished && !p.Declined))
        {
            foreach (var step in plan.Steps.Where(s => s is { Ticked: false, Dropped: false } && (!plan.Approved || held.Contains(new StepAddress(plan.Address, s.Letter)))))
            {
                var ordered = new List<(string Words, StepAddress Name)>();
                foreach (var sentence in SentencesOf(step.Text))
                {
                    var words = Plans.WordsOfOrder.FirstOrDefault(w => sentence.Contains(w, StringComparison.OrdinalIgnoreCase));
                    if (words is null)
                    {
                        continue;
                    }

                    var names = Named(plan, sentence, plans, found => !found.Dropped).Where(n => n.Plan != plan.Address);
                    ordered.AddRange(names.Where(n => ordered.All(o => o.Name != n)).Select(n => (words, n)));
                }

                if (ordered.Count == 0)
                {
                    continue;
                }

                var at = new StepAddress(plan.Address, step.Letter);
                var cross = false;
                var waits = WaitedOn(at, plans, ref cross);
                foreach (var (words, name) in ordered.Where(o => !waits.Contains(o.Name)))
                {
                    if (!WaitedOn(name, plans, ref cross).Contains(at))
                    {
                        problems.Add(Refused(PlanProblemCode.UnwrittenWait, plan, step,
                            $"{Called(step)} names {name} beside the words \"{words}\", and does not wait on it. Add {name} to its braces as `after {name}`, or reword the step so that it does not name {name} beside words of order.")
                            with { Others = CanMend(name, plans) });
                    }
                }
            }
        }
    }

    private static bool IsBadPath(string path) =>
        path.StartsWith('/') || path.StartsWith('\\') || (path.Length > 1 && path[1] == ':')
        || path.Split('/', '\\').Contains("..");

    /// <summary>Whether two listed paths are the same: equal, or one is <c>folder/**</c> and the other lies in <c>folder</c>.</summary>
    public static bool SameFilePath(string one, string other) =>
        one == other || Within(one, other) || Within(other, one);

    private static bool Within(string folder, string path) =>
        folder.EndsWith("/**", StringComparison.Ordinal) && path.StartsWith(folder[..^2], StringComparison.Ordinal);

    /// <summary>
    /// What steps are refused for that list a file another step lists, with neither coming after the other. Where one
    /// of the two plans is approved and the other is not, the step of the one not approved is refused. Otherwise the
    /// later step is, or the earlier one where only that is in <paramref name="held"/>. A step of an approved plan that
    /// is not held is never refused, nor is one ticked or one with a <c>Same file:</c> item.
    /// </summary>
    private static void CheckSharedFiles(Dictionary<Address, PlanDocument> plans, List<PlanProblem> problems, IReadOnlySet<StepAddress> held)
    {
        var listed = plans.Values.Where(p => !p.Finished && !p.Declined)
            .SelectMany(p => p.Steps.Select((s, i) => (Plan: p, Step: s, Index: i)))
            .Where(l => l is { Step: { Ticked: false, Dropped: false, Choice: false, Human: false, Gate: false } } && l.Step.Files.Count > 0)
            .ToList();
        var waits = new Dictionary<StepAddress, HashSet<StepAddress>>();
        HashSet<StepAddress> WaitsOf(StepAddress at)
        {
            if (!waits.TryGetValue(at, out var found))
            {
                var cross = false;
                waits[at] = found = WaitedOn(at, plans, ref cross);
            }

            return found;
        }

        foreach (var later in listed)
        {
            var at = new StepAddress(later.Plan.Address, later.Step.Letter);
            var laterChecked = !later.Plan.Approved || held.Contains(at);
            foreach (var earlier in listed.Where(e => e.Plan.Address == later.Plan.Address ? e.Index < later.Index : Before(e.Plan.Address, later.Plan.Address)))
            {
                var other = new StepAddress(earlier.Plan.Address, earlier.Step.Letter);

                // Between an approved plan and one that is not, only the latter is still free to change.
                var mixed = later.Plan.Approved != earlier.Plan.Approved;
                var onLater = mixed ? !later.Plan.Approved : laterChecked;
                if (!mixed && !onLater && !held.Contains(other))
                {
                    continue;
                }

                // The item of the step refused excuses it. Unless mixed, the later step's item excuses the pair too.
                var (on, step) = onLater ? (later.Plan, later.Step) : (earlier.Plan, earlier.Step);
                if (step.SameFile is not null || (!mixed && later.Step.SameFile is not null))
                {
                    continue;
                }

                var path = later.Step.Files.SelectMany(l => earlier.Step.Files.Where(e => SameFilePath(l, e)).Select(e => l == e ? l : $"{l}` and `{e}")).FirstOrDefault();
                if (path is null || WaitsOf(at).Contains(other) || WaitsOf(other).Contains(at))
                {
                    continue;
                }

                var (refused, beside) = onLater ? (at, other) : (other, at);
                problems.Add(Refused(PlanProblemCode.SharedFile, on, step,
                    $"Step {refused} on line {step.Line} and step {beside} both list `{path}` in `Files:`, and neither comes after the other. Add a wait, `after {beside}`, or a `Same file:` item giving the reason they may share it.")
                    with { Others = [beside.Plan] });
            }
        }
    }

    private static IEnumerable<string> SentencesOf(string text) => Regex.Split(text, @"(?<=[.!?])\s+|\r?\n");

    private static string Lower(string called) => char.ToLowerInvariant(called[0]) + called[1..];

    private static PlanProblem Settled(PlanDocument plan, PlanStep step) => Refused(PlanProblemCode.SettledChoice, plan, step,
        $"{Called(step)} waits on nothing still to be done: what it comes after is ticked, or is a choice that waits on nothing still to be done.");

    /// <summary>The first step or choice of <paramref name="plan"/> written after a choice, not counting the gate the choice is written at.</summary>
    private static PlanStep? Waiter(PlanDocument plan, PlanStep choice, PlanDocument of) =>
        plan.Steps.FirstOrDefault(s => !s.Dropped
            && !(plan.Address == of.Address && (s.Letter == choice.At || s.Letter == choice.Letter))
            && s.After.Contains(new After(of.Address, choice.Letter)));

    /// <summary>
    /// The steps of a choice's plan that wait on a step one of its <c>Does:</c> lines names, directly or through
    /// others: answered with none, the choice would leave them waiting. The last gate's wait on every step of its
    /// plan is not counted as its own, or no such line could name a step of that plan.
    /// </summary>
    private static IEnumerable<PlanProblem> HeldByDoes(PlanDocument plan, PlanStep choice, StepAddress named, Dictionary<Address, PlanDocument> plans)
    {
        // Once the step is ticked, every wait on it is met.
        if (plans.GetValueOrDefault(named.Plan)?.Find(named.Letter) is { Ticked: true })
        {
            return [];
        }

        bool Reaches(After after)
        {
            var other = after.Thing.Kind == Addresses.Plan ? plans.GetValueOrDefault(after.Thing) : null;
            if ((after.Letter is null ? other?.LastGate?.Letter : after.Letter) is not { } letter)
            {
                return false;
            }

            // A plan that is not given is CheckTogether's to refuse, and Check is given none but the choice's own.
            var gate = other is not null && after.Thing != plan.Address && other.Find(letter) is { } waited ? Landing(other, waited) : null;
            var targets = WithParts(new StepAddress(after.Thing, letter), plans);
            return (gate is null ? targets : targets.Append(new StepAddress(after.Thing, gate.Letter))).Any(target =>
            {
                var cross = false;
                return target == named || WaitedOn(target, plans, ref cross).Contains(named);
            });
        }

        return plan.Steps
            .Where(step => !step.Dropped && !step.Ticked && step.Letter != choice.Letter)
            .Where(step => new[] { plan.GateOfChoice(step) ?? step, step.Of is null ? null : plan.Find(step.Of) }
                .OfType<PlanStep>().SelectMany(s => s.After).Any(Reaches))
            .Select(step => Refused(PlanProblemCode.WaitsOnDoes, plan, step,
                $"{Called(step)} waits on {named}, which choice {choice.Letter} on line {choice.Line} names in a `Does:` line. It waits on the choice instead."));
    }

    /// <summary>A step, and its parts: what waits on a split step waits on each.</summary>
    private static IEnumerable<StepAddress> WithParts(StepAddress at, Dictionary<Address, PlanDocument> plans) =>
        [at, .. plans.GetValueOrDefault(at.Plan)?.PartsOf(at.Letter).Where(p => !p.Dropped).Select(p => new StepAddress(at.Plan, p.Letter)) ?? []];

    private static void CheckOptions(PlanDocument plan, PlanStep step, List<PlanProblem> problems)
    {
        void Refuse(PlanProblemCode code, string why) => problems.Add(Refused(code, plan, step, $"{Called(step)}: {why}"));

        var options = step.Options;
        if (step.Beneath.Where(l => l.StartsWith("Does:", StringComparison.Ordinal)).ToList() is { Count: > 0 } ticks)
        {
            if (options.Count > 0 || step.Why is not null)
            {
                Refuse(PlanProblemCode.BadDoes, "a choice of ticks has `Does:` lines in place of options, and no `Why:` line.");
            }

            foreach (var line in ticks.Where(l => DoesOf(l) is null))
            {
                Refuse(PlanProblemCode.BadDoes, $"'{line}' is neither `Does: <step address>` nor ``Does: <id>, <id> of `<path>` ``.");
            }

            return;
        }

        if (options.Count is < Questions.FewestOptions or > Questions.MostOptions)
        {
            Refuse(PlanProblemCode.BadOptions, $"it needs {Questions.FewestOptions} to {Questions.MostOptions} options, each `- a) <label> | <what it leads to> | <cost to undo>`, or `Does:` lines.");
            return;
        }

        if (options.Where((o, i) => o.Letter != ((char)('a' + i)).ToString()).Any())
        {
            Refuse(PlanProblemCode.BadOptions, "its options are lettered a, b and on, in order.");
            return;
        }

        if (options.Count(o => o.Recommended) > 1 || step.Beneath.Count(l => l.StartsWith("Why:", StringComparison.Ordinal)) > 1)
        {
            Refuse(PlanProblemCode.BadOptions, "at most one option is `(recommended)`, with one `Why:` line.");
            return;
        }

        var json = JsonSerializer.Serialize(options.Select(o => new { label = o.Label, leadsTo = o.LeadsTo, costToUndo = o.CostToUndo }));
        if (Questions.Fork(step.Letter, json, options.FirstOrDefault(o => o.Recommended)?.Letter, step.Why ?? "", "").Refusal is { } refusal)
        {
            Refuse(PlanProblemCode.BadOptions, refusal);
        }
    }

    /// <summary>Why a <c>Does:</c> line may not name what it names.</summary>
    private static IEnumerable<PlanProblem> DoesRefusals(PlanDocument plan, PlanStep choice, DoesLine does, Dictionary<Address, PlanDocument> plans)
    {
        PlanProblem Refuse(string why) => Refused(PlanProblemCode.BadDoes, plan, choice, $"{Called(choice)} names {why}");

        if (does.Step is { } named)
        {
            var other = plans.GetValueOrDefault(named.Plan);
            var found = other?.Find(named.Letter);
            // The named plan's document can mend what follows, and not a tick or an approval.
            if (other is null || found is null)
            {
                yield return Refuse($"{named} in a `Does:` line, which does not exist.") with { Others = [named.Plan] };
            }
            else if (found.Dropped || found.Choice)
            {
                yield return Refuse($"{named} in a `Does:` line, which is {(found.Dropped ? "dropped" : "a choice")}.") with { Others = [named.Plan] };
            }
            else if (found.Ticked)
            {
                yield return Refuse($"{named} in a `Does:` line, which is ticked.");
            }
            else if (other.Approved)
            {
                yield return Refuse($"{named} in a `Does:` line, which is of an approved plan.");
            }
        }
        else if (plan.Named.TryGetValue(does.Path!, out var text))
        {
            if (text is null)
            {
                yield return Refuse($"steps of `{does.Path}`, and there is no such file.");
                yield break;
            }

            foreach (var id in does.Ids)
            {
                if (StepById(text, id) is not { } step)
                {
                    yield return Refuse($"{id} of `{does.Path}`, which does not exist.");
                }
                else if (step.Ticked)
                {
                    yield return Refuse($"{id} of `{does.Path}`, which is ticked.");
                }
            }
        }
    }

    /// <summary>The plan of a step that a refusal names, where its document can mend it: a ticked step is kept as it is.</summary>
    private static IReadOnlyList<Address> CanMend(StepAddress named, Dictionary<Address, PlanDocument> plans) =>
        plans.GetValueOrDefault(named.Plan)?.Find(named.Letter) is { Ticked: true } ? [] : [named.Plan];

    /// <summary>
    /// The gate of another plan that must have landed before what waits on one of its steps starts: the one that
    /// carries the step, unless it is ticked. A choice written at a gate is that gate's.
    /// </summary>
    private static PlanStep? Landing(PlanDocument other, PlanStep target) =>
        target.Ticked ? null : other.GateCarrying(target.Letter);

    /// <summary>
    /// What a step or choice comes after directly, across the plans given. What names a plan that is not among them,
    /// or nothing in one, is added to <paramref name="unmet"/>. With <paramref name="landing"/>, a step of another
    /// plan brings the gate that lands it.
    /// </summary>
    private static IEnumerable<StepAddress> Next(StepAddress at, Dictionary<Address, PlanDocument> plans, List<After> unmet, bool landing)
    {
        if (!plans.TryGetValue(at.Plan, out var plan) || plan.Find(at.Letter) is not { } step)
        {
            yield break;
        }

        // A part comes after what its step does as well as its own.
        foreach (var waiting in new[] { step, step.Of is null ? null : plan.Find(step.Of) }.OfType<PlanStep>())
        {
            foreach (var letter in plan.WaitsOn(waiting))
            {
                yield return new StepAddress(at.Plan, letter);
            }

            foreach (var after in (plan.GateOfChoice(waiting) ?? waiting).After.Where(a => a.Thing != at.Plan))
            {
                var other = after.Thing.Kind == Addresses.Plan ? plans.GetValueOrDefault(after.Thing) : null;
                var target = after.Letter is null ? other?.LastGate : other?.Find(after.Letter);
                if (target is null)
                {
                    unmet.Add(after);
                    continue;
                }

                yield return new StepAddress(after.Thing, target.Letter);
                if ((landing ? Landing(other!, target) : other!.GateOfChoice(target)) is { } gate)
                {
                    yield return new StepAddress(after.Thing, gate.Letter);
                }
            }
        }
    }

    /// <summary>Everything a step waits on, the choices written at a gate it waits on among them.</summary>
    private static HashSet<StepAddress> WaitedOn(StepAddress from, Dictionary<Address, PlanDocument> plans, ref bool cross)
    {
        var found = new HashSet<StepAddress>();
        var unmet = new List<After>();
        var open = new Stack<StepAddress>([from]);
        while (open.TryPop(out var at))
        {
            // A gate is passed only once the choices written at it are answered.
            if (plans.GetValueOrDefault(at.Plan) is { } plan)
            {
                found.UnionWith(plan.Steps.Where(s => s.Choice && s.At == at.Letter).Select(s => new StepAddress(at.Plan, s.Letter)));
            }

            foreach (var next in Next(at, plans, unmet, landing: true).SelectMany(n => WithParts(n, plans)))
            {
                if (found.Add(next))
                {
                    open.Push(next);
                }
            }
        }

        cross = found.Any(s => s.Plan != from.Plan) || unmet.Any(a => a.Thing.Kind == Addresses.Plan);
        return found;
    }

    /// <summary>Whether everything a choice comes after is ticked, or is a choice of which the same holds.</summary>
    private static bool Stands(StepAddress choice, Dictionary<Address, PlanDocument> plans, HashSet<StepAddress> path, ref bool cross)
    {
        if (!path.Add(choice))
        {
            return false;
        }

        var unmet = new List<After>();
        var waits = Next(choice, plans, unmet, landing: false).ToList();
        cross |= waits.Any(s => s.Plan != choice.Plan) || unmet.Any(a => a.Thing.Kind == Addresses.Plan);
        var stands = unmet.Count == 0;
        var from = plans.GetValueOrDefault(choice.Plan) is { } own && own.Find(choice.Letter) is { } self ? own.GateOfChoice(self) ?? self : null;
        foreach (var next in waits)
        {
            var step = plans.GetValueOrDefault(next.Plan)?.Find(next.Letter);

            // A gate waited on only because a choice is written at it is that choice's to answer for.
            if (step is { Choice: false, Gate: true }
                && from?.After.Contains(new After(next.Plan, next.Letter)) != true
                && waits.Any(w => w.Plan == next.Plan && plans[w.Plan].Find(w.Letter) is { Choice: true, At: { } at } && at == next.Letter))
            {
                continue;
            }

            stands &= step is { Ticked: true } || (step is { Choice: true, Dropped: false } && Stands(next, plans, path, ref cross));
        }

        path.Remove(choice);
        return stands;
    }

    /// <summary>The choices, among the plans given, that a step's words name.</summary>
    private static List<StepAddress> Named(PlanDocument plan, PlanStep step, Dictionary<Address, PlanDocument> plans) =>
        Named(plan, step.Text, plans, found => found is { Choice: true, Dropped: false });

    /// <summary>The steps, among the plans given, that a text names and <paramref name="keep"/> holds of.</summary>
    private static List<StepAddress> Named(PlanDocument plan, string text, Dictionary<Address, PlanDocument> plans, Func<PlanStep, bool> keep) =>
        [.. LinkedStep().Matches(text).Select(m => new StepAddress(plan.Address, m.Groups[1].Value))
            .Concat(StepNamed().Matches(text).Select(m => Addresses.ParseStep(m.Value)).OfType<StepAddress>())
            .Distinct()
            .Where(name => plans.GetValueOrDefault(name.Plan)?.Find(name.Letter) is { } found && keep(found))];

    private static PlanProblem NotWaitedOn(PlanDocument plan, PlanStep step, StepAddress name) => Refused(PlanProblemCode.NotWaitedOn, plan, step,
        $"{Called(step)} names choice {(name.Plan == plan.Address ? name.Letter : name.ToString())} in its words, and does not wait on it.");
}
