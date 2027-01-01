using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>One step of a plan, as its line in the plan's document gives it.</summary>
public sealed partial record PlanStep
{
    public required string Letter { get; init; }

    /// <summary>The letter of the step this is a part of; null for a step.</summary>
    public string? Of { get; init; }

    /// <summary>For a step with parts, whether every part is ticked.</summary>
    public bool Ticked { get; init; }

    /// <summary>The task that ticked it, where salon wrote one.</summary>
    public Address? By { get; init; }

    /// <summary>What the step comes after. A step of its own plan carries the plan's address like any other.</summary>
    public IReadOnlyList<After> After { get; init; } = [];

    /// <summary>Only the person can do it.</summary>
    public bool Human { get; init; }

    /// <summary>It spends tokens on a real provider.</summary>
    public bool Spends { get; init; }

    /// <summary>The plan's branch lands in the repository's branch here.</summary>
    public bool Gate { get; init; }

    /// <summary>Its task writes a plan.</summary>
    public bool Planning { get; init; }

    public bool Dropped { get; init; }

    /// <summary>Marked <c>small</c>. A step with neither this nor <see cref="Large"/> is of the size between.</summary>
    public bool Small { get; init; }

    /// <summary>Marked <c>large</c>.</summary>
    public bool Large { get; init; }

    /// <summary>The size its marks give. A step marked both, which the check refuses, is taken as large.</summary>
    public StepSize Size => Large ? StepSize.Large : Small ? StepSize.Small : StepSize.Between;

    public string Text { get; init; } = "";

    /// <summary>The title written first in <see cref="Text"/>, or its first words: see <see cref="StepTitles"/>.</summary>
    public string Title => StepTitles.Of(Text);

    /// <summary>The line of the document it is written on, from 1.</summary>
    public int Line { get; init; }

    /// <summary>The last line it runs on, from 1.</summary>
    public int Last { get; init; }

    /// <summary>Whether salon is to see it done: not the person's, not a choice and not dropped.</summary>
    public bool Runs => !Human && !Dropped && !Choice;
}

public enum PlanProblemCode
{
    NotAStep,
    OpenFence,
    BadLetter,
    UnknownMark,
    BadAfter,
    LetterTwice,
    UnknownStep,
    DroppedStep,
    Itself,
    Circle,
    TickedAndDropped,
    GateMarks,
    NoLastGate,
    PlanTwice,
    UnknownPlan,
    DeclinedPlan,
    UnknownTask,
    NoGateAfter,
    BadAsking,
    BadPart,
    BadBy,
    PartsUnticked,
    BadSize,
    TwoSizes,
    BadTitle,
    NoText,
    BadChoice,
    NothingWaits,
    NoGateLands,
    NotWaitedOn,
    BadOptions,
    BadDoes,
    WaitsOnDoes,
    SettledChoice,
    BadRead,
    RedundantWait,
    UnwrittenWait,
    SharedFile,
    BadFiles,
    /// <summary>A follow-up with no <c>Tell:</c> item.</summary>
    NoTell,
    /// <summary>A <c>Tell:</c> or <c>Due:</c> item on a step that is no follow-up.</summary>
    BadTell,
    BadDue,
    /// <summary>A wait on another plan's step that has a <c>Tell:</c> item: no gate lands it.</summary>
    WaitOnTell,
    NoAddress,
}

/// <summary>Something a plan is refused for. The letter is null where no one step is at fault; the line is nought likewise.</summary>
public sealed record PlanProblem(PlanProblemCode Code, Address Plan, string? Letter, int Line, string Message)
{
    /// <summary>The other plans a problem between plans involves. Whoever writes one of them is refused for it too.</summary>
    public IReadOnlyList<Address> Others { get; init; } = [];

    public bool Involves(Address plan) => Plan == plan || Others.Contains(plan);
}

/// <summary>A plan as salon reads it: its steps in the order written, and what could not be read.</summary>
public sealed record PlanDocument(Address Address, IReadOnlyList<PlanStep> Steps, IReadOnlyList<PlanProblem> Problems)
{
    /// <summary>The paths the plan asks to write within, from its <c>Territory:</c> line; null where it has none.</summary>
    public IReadOnlyList<string>? Territory { get; init; }

    /// <summary>The short title the page shows in place of the heading, from its <c>Display title:</c> line; null where it has none or a blank one.</summary>
    public string? DisplayTitle { get; init; }

    /// <summary>The emoji the page shows before the plan's title, from its <c>Icon:</c> line; null where it has none.</summary>
    public string? Icon { get; init; }

    /// <summary>The weighted tokens the plan asks for, from its <c>Budget:</c> line; null where it has none.</summary>
    public long? Budget { get; init; }

    /// <summary>
    /// Whether the plan's approval is recorded, ended since or not: <see cref="Plans.Binding"/> then holds nothing
    /// against it. False where its reader did not look.
    /// </summary>
    public bool Approved { get; init; }

    /// <summary>Whether its document is in <c>done/</c>, where <see cref="Plans.Binding"/> holds nothing against it either.</summary>
    public bool Finished { get; init; }

    /// <summary>Whether its document is in <c>declined/</c>, where <see cref="Plans.Binding"/> holds nothing against it either.</summary>
    public bool Declined { get; init; }

    /// <summary>The log's state of an approved plan since declined, which tells what it had landed; null for any other, and where its reader did not look.</summary>
    public PlanState? DeclinedRun { get; init; }

    /// <summary>
    /// The text of each file a <c>Does:</c> line names, null for one that is not there: see <see cref="Plans.WithNamed"/>.
    /// A path that is not a key was not looked for.
    /// </summary>
    public IReadOnlyDictionary<string, string?> Named { get; init; } = new Dictionary<string, string?>();

    public PlanStep? Find(string letter) => Steps.FirstOrDefault(s => s.Letter == letter);

    public IReadOnlyList<PlanStep> PartsOf(string letter) => [.. Steps.Where(s => s.Of == letter)];

    /// <summary>The gate the plan finishes at: the last that is not dropped.</summary>
    public PlanStep? LastGate => Steps.LastOrDefault(s => s.Gate && !s.Dropped);

    /// <summary>The letters of the steps and parts that are neither ticked nor dropped; a step with parts is read by its parts.</summary>
    public IReadOnlyList<string> Open() =>
    [
        .. Steps
            .Where(step => PartsOf(step.Letter).Count == 0 && !step.Ticked && !step.Dropped && (step.Of is null || Find(step.Of) is not { Dropped: true }))
            .Select(step => step.Letter),
    ];

    /// <summary>The gate a choice is written at; null for a step, and for a choice not written at a gate of the plan.</summary>
    public PlanStep? GateOfChoice(PlanStep step) =>
        step is { Choice: true, At: { } at } && Find(at) is { Gate: true, Choice: false, Dropped: false } gate ? gate : null;

    /// <summary>
    /// The gate whose landing carries a step: the first written that is the step or waits on it, by what it is
    /// written after or through other steps. A choice written at a gate is that gate's. Null when no gate waits on it.
    /// </summary>
    public PlanStep? GateCarrying(string letter) => Find(letter) switch
    {
        null => null,
        { Choice: true, At: not null } choice => GateOfChoice(choice),
        _ => Steps.FirstOrDefault(gate => gate.Gate && !gate.Choice && !gate.Dropped && Reaches(gate, letter, [])),
    };

    private bool Reaches(PlanStep from, string letter, HashSet<string> seen) =>
        from.Letter == letter
        || (seen.Add(from.Letter) && WaitsOn(from).Select(Find).Any(next => next is not null && Reaches(next, letter, seen)));

    /// <summary>
    /// The steps and choices of its own plan a step waits on: those it is written after, and for the plan's last gate
    /// every other step salon is to see done, so that the plan does not finish with work unrun. A choice written at a
    /// gate waits on what the gate waits on, and whatever waits on such a choice waits on its gate too.
    /// </summary>
    public IReadOnlyList<string> WaitsOn(PlanStep step)
    {
        var from = GateOfChoice(step) ?? step;
        var written = from.After.Where(a => a.Thing == Address && a.Letter is not null).Select(a => a.Letter!);
        var all = ReferenceEquals(from, LastGate) ? Steps.Where(s => s.Runs && !ReferenceEquals(s, from)).Select(s => s.Letter) : [];

        if (!Steps.Any(s => s.Choice))
        {
            return [.. written.Concat(all).Distinct()];
        }

        // The gate a choice is written at does not wait on it: it is passed once the choice is answered.
        var on = written.Concat(all).Where(letter => Find(letter) is not { Choice: true } choice || choice.At != from.Letter).ToList();
        var gates = on.Select(Find).OfType<PlanStep>().Select(GateOfChoice).OfType<PlanStep>()
            .Where(gate => gate.Letter != from.Letter).Select(gate => gate.Letter);
        return [.. on.Concat(gates).Distinct()];
    }

    /// <summary>
    /// The choices a step or part waits on, a part's step's among them, directly or through other steps, their
    /// steps and their parts, in the order written. Those written at a gate it comes after are among them.
    /// </summary>
    public IReadOnlyList<PlanStep> ChoicesBefore(PlanStep step)
    {
        if (!Steps.Any(s => s.Choice))
        {
            return [];
        }

        return ChoicesAmong(Before(step).Letters);
    }

    /// <summary>
    /// <see cref="ChoicesBefore(PlanStep)"/>, and the choices of other plans waited on through what comes after
    /// them, each with its plan. What comes after another plan's step waits for the gate that lands it, and so for
    /// what that gate waits on. <paramref name="other"/> gives another plan's document; null where there is none.
    /// </summary>
    public IReadOnlyList<(PlanDocument Plan, PlanStep Choice)> ChoicesBefore(PlanStep step, Func<Address, PlanDocument?> other)
    {
        var plans = new Dictionary<Address, PlanDocument?> { [Address] = this };
        var found = new List<(PlanDocument, PlanStep)>();
        var choices = new HashSet<(Address, string)>();
        var visited = new HashSet<(Address, string)>();
        var next = new Queue<(PlanDocument Plan, PlanStep Step)>([(this, step)]);
        while (next.TryDequeue(out var one))
        {
            var (letters, through) = one.Plan.Before(one.Step);
            // What another plan's step or choice is waited on for counts it too.
            if (!ReferenceEquals(one.Step, step))
            {
                letters.Add(one.Step.Letter);
                through.AddRange(one.Plan.PartsOf(one.Step.Letter));
            }

            found.AddRange(one.Plan.ChoicesAmong(letters).Where(choice => choices.Add((one.Plan.Address, choice.Letter))).Select(choice => (one.Plan, choice)));
            foreach (var after in through.SelectMany(s => s.After).Where(a => a.Thing != one.Plan.Address && a.Thing.Kind == Addresses.Plan))
            {
                if (!plans.TryGetValue(after.Thing, out var plan))
                {
                    plans[after.Thing] = plan = other(after.Thing);
                }

                if (plan is null || (after.Letter is { } letter ? plan.Find(letter) : plan.LastGate) is not { } on)
                {
                    continue;
                }

                // What was done without its gate's landing does not wait for one.
                var gate = plan.GateCarrying(on.Letter) is { } carrying && (carrying.Ticked || !on.Ticked) ? carrying : null;
                foreach (var waited in new[] { on, gate }.OfType<PlanStep>().Where(s => visited.Add((plan.Address, s.Letter))))
                {
                    next.Enqueue((plan, waited));
                }
            }
        }

        return found;
    }

    // A gate waited on brings the choices written at it. One added at a gate already passed is never asked, and so
    // holds nothing.
    private IReadOnlyList<PlanStep> ChoicesAmong(HashSet<string> letters) =>
        [.. Steps.Where(s => s.Choice && !s.Dropped
            && (letters.Contains(s.Letter) || (GateOfChoice(s) is { } gate && letters.Contains(gate.Letter) && (s.Ticked || !gate.Ticked))))];

    /// <summary>The letters of its own plan a step or part comes after, directly or through other steps.</summary>
    public IReadOnlySet<string> ComesAfter(PlanStep step) => Before(step).Letters;

    /// <summary>
    /// Whether a step or part is a follow-up, which the landing of the last gate hands to a record: the person's,
    /// without parts, after that gate, and waited on by no step or choice of the plan.
    /// </summary>
    public bool IsFollowUp(PlanStep step) =>
        LastGate is { } gate && HumanSteps.IsHuman(this, step) && step is { Gate: false, Choice: false, Dropped: false }
        && (step.Of is null || Find(step.Of) is not { Dropped: true })
        && PartsOf(step.Letter).Count == 0
        && ComesAfter(step).Contains(gate.Letter)
        && !Steps.Any(other => !other.Dropped && other.After.Any(after => after.Thing == Address && (after.Letter == step.Letter || (step.Of is not null && after.Letter == step.Of))));

    /// <summary>
    /// The letters a step or part waits on in its own plan, and the steps whose own waits are therefore its too,
    /// itself among them.
    /// </summary>
    private (HashSet<string> Letters, List<PlanStep> Through) Before(PlanStep step)
    {
        var letters = new HashSet<string>();
        var visited = new HashSet<string>();
        var through = new List<PlanStep>();
        var next = new Stack<PlanStep>();
        next.Push(step);
        while (next.TryPop(out var one))
        {
            if (!visited.Add(one.Letter))
            {
                continue;
            }

            through.Add(one);
            if (one.Of is { } of && Find(of) is { } whole)
            {
                next.Push(whole);
            }

            foreach (var letter in WaitsOn(one))
            {
                if (Find(letter) is { } on)
                {
                    letters.Add(letter);
                    next.Push(on);
                    foreach (var part in PartsOf(letter))
                    {
                        next.Push(part);
                    }
                }
            }
        }

        return (letters, through);
    }
}

/// <summary>How many times the steps of two plans come after one another's.</summary>
public sealed record PlanEdges(Address One, Address Other, int Count);

/// <param name="Notes">What is said of a plan that is not refused: a step of it waits on a drafted plan. Each opens with the plan's address.</param>
public sealed record PlansChecked(IReadOnlyList<PlanProblem> Problems, IReadOnlyList<PlanEdges> Edges, IReadOnlyList<string> Notes);

/// <summary>A plan a task rewrites, as it stood where the task began.</summary>
/// <param name="Plan">Its address.</param>
/// <param name="Document">Its document's path in the repository.</param>
/// <param name="Before">The document's text there; null where it is not there.</param>
public sealed record RewrittenPlan(Address Plan, string Document, string? Before);

/// <summary>What a task that writes a plan has put to the person, with that plan's document as it stands.</summary>
/// <param name="Document">The document's text.</param>
/// <param name="Task">The task's own address.</param>
public sealed record AskedOfPlan(string Document, Address Task, IReadOnlyList<QuestionThread> Threads);

/// <summary>Reading and checking plans. A plan is checked as a workflow is: by code, before anyone is asked to approve it.</summary>
public static partial class Plans
{
    public const string Folder = "docs/salon/plans";

    /// <summary>The workflow whose task writes a new plan, and is given the plan's address when it starts.</summary>
    public const string Workflow = "plan";

    /// <summary>Salon's own check, which a check step may name with no command in <c>salon.json</c>: what <c>salon plan check</c> says of a worktree's plans.</summary>
    public const string CheckName = "plans";

    /// <summary>
    /// The parts of a comma-separated list, each trimmed and upper-cased, with empty parts and repeats dropped, in the order
    /// first seen. A part is not checked to be a plan's address.
    /// </summary>
    public static IReadOnlyList<string> Named(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. text.Split(',').Select(part => part.Trim().ToUpperInvariant()).Where(part => part.Length > 0).Distinct(StringComparer.Ordinal)];

    public static IReadOnlyList<string> Marks { get; } = ["human", "spends", "gate", "plan", "dropped", "small", "large", "choice", "unawaited"];

    [GeneratedRegex(@"^([A-Z0-9]{3}-PL-[0-9]+)(?:-.+)?\.md$")]
    private static partial Regex FileName();

    [GeneratedRegex(@"^\s*[-*] \[([ xX])\]\s+(.*)$")]
    private static partial Regex Checkbox();

    [GeneratedRegex(@"^Territory:(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex TerritoryLine();

    [GeneratedRegex(@"^Budget:\s*(.*?)(?:\s*tokens)?\.?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex BudgetLine();

    [GeneratedRegex(@"^Display title:(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex DisplayTitleLine();

    [GeneratedRegex(@"^Icon:(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex IconLine();

    /// <summary>Anything that looks like a list item with a box, however it is spaced or marked.</summary>
    [GeneratedRegex(@"^\s*(?:>\s*)*(?:[-*+]|[0-9]+[.)])\s*\[\s*[xX\-]?\s*\](?![(\[])")]
    private static partial Regex AnyBox();

    /// <summary>Marks written at the end of a step's text, where they are not read.</summary>
    [GeneratedRegex(@"\{(?:after [^{}]*|by [^{}]*|at [a-z][a-z0-9]*(?:\s*;[^{}]*)?|(?:human|spends|gate|plan|dropped|small|large|choice|unawaited)(?:\s*[,;]\s*(?:human|spends|gate|plan|dropped|small|large|choice|unawaited))*)\}[.\s]*$")]
    private static partial Regex TrailingMarks();

    /// <summary>The line that opens or closes a fenced block: up to three spaces, then three or more of one mark.</summary>
    [GeneratedRegex(@"^ {0,3}(`{3,}|~{3,})(.*)$")]
    private static partial Regex Fence();

    /// <summary>
    /// Follows a document's fenced blocks line by line: <paramref name="fence"/> is the mark that opened the block the
    /// reading is in, null outside one. True where the line is a fence's mark. A block is closed only by its own mark,
    /// at least as long as the one that opened it, alone on its line. A line of backticks with more backticks after it
    /// is a span of code, and opens nothing.
    /// </summary>
    private static bool FenceMark(string line, ref string? fence)
    {
        if (Fence().Match(line) is not { Success: true } marks
            || (fence is null && marks.Groups[1].Value[0] == '`' && marks.Groups[2].Value.Contains('`')))
        {
            return false;
        }

        var mark = marks.Groups[1].Value;
        fence = fence is null ? mark
            : mark[0] == fence[0] && mark.Length >= fence.Length && marks.Groups[2].Value.Trim().Length == 0 ? null
            : fence;
        return true;
    }

    /// <summary>A step's line after its box: its label in <c>[[ ]]</c>, its marks in <c>{ }</c>, then its text.</summary>
    [GeneratedRegex(@"^\[\[([^\[\]]*)\]\]\s*(?:\{([^}]*)\})?\s*(.*)$")]
    private static partial Regex StepLine();

    /// <summary>A step as plans were once written, its label in bold.</summary>
    [GeneratedRegex(@"^\*\*[a-zA-Z0-9.]+\.?\*\*")]
    private static partial Regex BoldStep();

    /// <summary>The address of the plan a file holds, from its name: <c>SAL-PL-1-a-slug.md</c>, or <c>SAL-PL-1.md</c>. Null for any other file.</summary>
    public static Address? AddressOf(string fileName) =>
        FileName().Match(fileName) is { Success: true } match ? Addresses.Parse(match.Groups[1].Value) : null;

    /// <summary>Whether a path is the document of a plan.</summary>
    public static bool IsDocumentOf(Address plan, string path) =>
        path.StartsWith($"{Folder}/", StringComparison.Ordinal) && AddressOf(path[(Folder.Length + 1)..]) == plan;

    /// <summary>
    /// The paths of a territory written in one line, separated by commas, each as written or in backticks. A full
    /// stop that ends the line is not part of the last.
    /// </summary>
    public static IReadOnlyList<string> TerritoryOf(string line)
    {
        line = line.Trim();
        return [.. (line.EndsWith('.') ? line[..^1] : line).Split(',').Select(path => path.Trim().Trim('`').Trim()).Where(path => path.Length > 0)];
    }

    /// <summary>
    /// The document with its <c>Territory:</c> line naming these paths. A document that has no such line is
    /// given back as it is.
    /// </summary>
    public static string WithTerritory(string text, IReadOnlyList<string> territory)
    {
        var lines = text.Split('\n');
        string? fence = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (!FenceMark(line, ref fence) && fence is null && TerritoryLine().IsMatch(line))
            {
                lines[i] = $"Territory: {string.Join(", ", territory)}{(lines[i].EndsWith('\r') ? "\r" : "")}";
                return string.Join('\n', lines);
            }
        }

        return text;
    }

    /// <summary>Reads a plan's steps from its document, its display title, and the territory and budget it asks for. A line inside a fenced block is not read.</summary>
    public static PlanDocument Read(Address address, string text)
    {
        var steps = new List<PlanStep>();
        var problems = new List<PlanProblem>();
        var lines = text.Split('\n');
        string? fence = null;
        var fenceLine = 0;

        // The checkbox being read: a step's marks and text may run on over the indented lines beneath it.
        (int Line, int Last, bool Ticked, string Content, List<(int Indent, string Text)> More)? item = null;
        IReadOnlyList<string>? territory = null;
        long? budget = null;
        string? displayTitle = null;
        string? icon = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');

            var outside = fence is null;
            if (FenceMark(line, ref fence))
            {
                if (outside)
                {
                    End();
                    fenceLine = i + 1;
                }

                continue;
            }

            if (fence is not null)
            {
                continue;
            }

            if (Checkbox().Match(line) is { Success: true } box)
            {
                End();
                item = (i + 1, i + 1, box.Groups[1].Value != " ", box.Groups[2].Value.Trim(), []);
            }
            else if (AnyBox().IsMatch(line))
            {
                End();
                NotAStep(i + 1);
            }
            else if (item is { } begun && line.Length > 0 && char.IsWhiteSpace(line[0]) && line.Trim().Length > 0)
            {
                begun.More.Add((line.Length - line.TrimStart().Length, line.Trim()));
                item = begun with { Last = i + 1 };
            }
            else
            {
                End();
                Asked(line, i + 1);
            }
        }

        End();
        if (fence is not null)
        {
            problems.Add(new(PlanProblemCode.OpenFence, address, null, fenceLine,
                $"The block opened with {fence} on line {fenceLine} is never closed, so nothing after it is read."));
        }

        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i] is not { Of: null } step || steps.Where(s => s.Of == step.Letter).ToList() is not { Count: > 0 } parts)
            {
                continue;
            }

            if (step.Gate || step.Planning || step.Dropped)
            {
                problems.Add(new(PlanProblemCode.BadPart, address, step.Letter, step.Line,
                    $"Step {step.Letter} is a gate, a plan or dropped, and has parts. Only a step a task does is split."));
            }

            if (step.Ticked && parts.FirstOrDefault(p => !p.Ticked) is { } open)
            {
                problems.Add(new(PlanProblemCode.PartsUnticked, address, step.Letter, step.Line,
                    $"Step {step.Letter} is ticked, and its part {open.Letter} is not. A step with parts is ticked when they all are."));
            }

            steps[i] = step with { Ticked = parts.TrueForAll(p => p.Ticked) };
        }

        return new PlanDocument(address, steps, problems) { Territory = territory, Budget = budget, DisplayTitle = displayTitle, Icon = icon };

        void Asked(string line, int at)
        {
            if (TerritoryLine().Match(line) is { Success: true } paths)
            {
                var given = TerritoryOf(paths.Groups[1].Value);
                if (territory is not null || given.Count == 0)
                {
                    problems.Add(new(PlanProblemCode.BadAsking, address, null, at, territory is not null
                        ? $"Line {at} gives the plan's territory a second time."
                        : $"Line {at} gives a territory with no path in it. It is written `Territory: src/**, tests/**`."));
                }

                territory ??= given;
            }
            else if (DisplayTitleLine().Match(line) is { Success: true } shown && shown.Groups[1].Value.Trim() is { Length: > 0 } title)
            {
                if (displayTitle is not null)
                {
                    problems.Add(new(PlanProblemCode.BadAsking, address, null, at, $"Line {at} gives the plan's display title a second time."));
                }

                displayTitle ??= title;
            }
            else if (IconLine().Match(line) is { Success: true } drawn)
            {
                var given = drawn.Groups[1].Value.Trim();
                if (icon is not null || !TaskNames.IsOneEmoji(given))
                {
                    problems.Add(new(PlanProblemCode.BadAsking, address, null, at, icon is not null
                        ? $"Line {at} gives the plan's icon a second time."
                        : $"Line {at} gives an icon that is not one emoji. It is written `Icon: 🧭`."));
                }

                icon ??= TaskNames.IsOneEmoji(given) ? given : null;
            }
            else if (BudgetLine().Match(line) is { Success: true } tokens)
            {
                var digits = tokens.Groups[1].Value.Replace(",", "").Replace("_", "").Replace(" ", "");
                if (budget is not null || !long.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var asked) || asked <= 0)
                {
                    problems.Add(new(PlanProblemCode.BadAsking, address, null, at, budget is not null
                        ? $"Line {at} gives the plan's budget a second time."
                        : $"Line {at} gives a budget that is not a number of weighted tokens. It is written `Budget: 2,000,000`."));
                }
                else
                {
                    budget = asked;
                }
            }
        }

        void NotAStep(int at, bool bold = false) => problems.Add(new(PlanProblemCode.NotAStep, address, null, at,
            $"Line {at} is a checkbox that is not a step{(bold ? ": its label is in bold" : "")}. A step is written `- [ ] [[a]] {{after b; human}} text`."));

        void End()
        {
            if (item is not { } read)
            {
                return;
            }

            item = null;
            var (content, beneath) = Apart(read.Content, read.More);
            if (StepLine().Match(content) is not { Success: true } written)
            {
                NotAStep(read.Line, BoldStep().IsMatch(content));
                return;
            }

            var letter = written.Groups[1].Value;
            var of = StepLetters.StepOf(letter);
            if (!StepLetters.IsStepOrPart(letter) || Marks.Contains(of ?? letter))
            {
                problems.Add(new(PlanProblemCode.BadLetter, address, letter, read.Line,
                    $"Line {read.Line} has the letter '{letter}', which is not a step's: a step's letter is a small letter, then small letters and digits, at most eight, and not a mark. A part's is its step's, a full stop and its number: `c.2`."));
                return;
            }

            if (of is not null && (steps.LastOrDefault() is not { } before || (before.Of ?? before.Letter) != of))
            {
                problems.Add(new(PlanProblemCode.BadPart, address, letter, read.Line,
                    $"Line {read.Line} is part {letter}, and is not written beneath step {of} and its other parts."));
                return;
            }

            var step = new PlanStep { Letter = letter, Of = of, Ticked = read.Ticked, Text = written.Groups[3].Value.Trim(), Line = read.Line, Last = read.Last, Beneath = beneath };
            if (!written.Groups[2].Success && step.Text.StartsWith('{'))
            {
                problems.Add(new(PlanProblemCode.UnknownMark, address, letter, read.Line,
                    $"Step {letter} opens its marks with '{{' and never closes them."));
            }
            else if (!written.Groups[2].Success && TrailingMarks().IsMatch(step.Text))
            {
                problems.Add(new(PlanProblemCode.UnknownMark, address, letter, read.Line,
                    $"Step {letter} has its marks after its text, where they are not read. They are written before it: `[[{letter}]] {{after b; gate}} text`."));
            }

            step = ReadMarks(step, written.Groups[2].Value, address, problems);
            var givenUp = step.Dropped && (step.Human || steps.LastOrDefault(s => s.Letter == of) is { Human: true });
            if (of is not null && (step.Gate || step.Planning || (step.Dropped && !givenUp)))
            {
                problems.Add(new(PlanProblemCode.BadPart, address, letter, read.Line,
                    $"Part {letter} is marked gate, plan or dropped. A part is a section of its step's work, and is none of those; only a `human` one may be dropped."));
            }

            steps.Add(step);
        }
    }

    /// <summary>
    /// A step's words, from the lines beneath its box, and the items among them that are read apart. An item runs
    /// over the lines indented further than it.
    /// </summary>
    private static (string Content, IReadOnlyList<string> Beneath) Apart(string first, List<(int Indent, string Text)> more)
    {
        var words = new List<string> { first };
        var beneath = new List<string>();
        var head = string.Join(' ', words.Concat(more.TakeWhile(l => !l.Text.StartsWith("- ", StringComparison.Ordinal)).Select(l => l.Text)));
        var choice = StepLine().Match(head) is { Success: true } marked
            && marked.Groups[2].Value.Split([';', ','], StringSplitOptions.TrimEntries).Contains("choice");
        for (var i = 0; i < more.Count; i++)
        {
            var (indent, text) = more[i];
            if (!text.StartsWith("- ", StringComparison.Ordinal))
            {
                words.Add(text);
                continue;
            }

            var lines = new List<string> { text };
            while (i + 1 < more.Count && more[i + 1].Indent > indent && !more[i + 1].Text.StartsWith("- ", StringComparison.Ordinal))
            {
                lines.Add(more[++i].Text);
            }

            var item = string.Join(' ', lines)[2..].Trim();
            if (ReadApart(item, choice))
            {
                beneath.Add(item);
            }
            else
            {
                words.AddRange(lines);
            }
        }

        return (string.Join(' ', words), beneath.Count == 0 ? [] : beneath);
    }

    /// <summary>
    /// The document with the boxes of those steps and parts ticked, and of each step whose parts are then all
    /// ticked; nothing else changed. A step with parts is ticked only by its parts. A letter that is no step of
    /// it, or one ticked already, changes nothing.
    /// </summary>
    public static string Tick(Address address, string text, IReadOnlyCollection<string> letters)
    {
        var plan = Read(address, text);
        var lines = text.Split('\n');
        foreach (var step in plan.Steps.Where(Done))
        {
            var line = lines[step.Line - 1];
            var box = line.IndexOf('[');
            if (line.AsSpan(box).StartsWith("[ ]", StringComparison.Ordinal))
            {
                lines[step.Line - 1] = $"{line[..box]}[x]{line[(box + 3)..]}";
            }
        }

        return string.Join('\n', lines);

        bool Ticking(PlanStep step) => step.Ticked || letters.Contains(step.Letter);

        bool Done(PlanStep step) => plan.PartsOf(step.Letter) is { Count: > 0 } parts ? parts.All(Ticking) : Ticking(step);
    }

    /// <summary>
    /// The document with those steps and parts ticked, each naming the task, and each step whose parts are then all
    /// ticked. The rest of a step's lines is left as written. A step with parts, one ticked already and a letter
    /// that is no step of it change nothing.
    /// </summary>
    public static string TickBy(Address address, string text, IReadOnlyCollection<string> letters, Address by)
    {
        var plan = Read(address, text);
        var lines = text.Split('\n').ToList();

        // From the last, since a step written again whole may take fewer lines.
        foreach (var step in plan.Steps.Where(s => letters.Contains(s.Letter) && !s.Ticked && plan.PartsOf(s.Letter).Count == 0).OrderByDescending(s => s.Line))
        {
            Remark(address, lines, step, step with { Ticked = true, By = by });
        }

        return Tick(address, string.Join('\n', lines), []);
    }

    /// <summary>
    /// The document with one ticked step or part unticked, and its <c>by</c> taken away. The rest of its lines is
    /// left as written. A step with parts, one not ticked and a letter that is no step of it change nothing.
    /// </summary>
    public static string UntickBy(Address address, string text, string letter)
    {
        var plan = Read(address, text);
        if (plan.Find(letter) is not { Ticked: true } step || plan.PartsOf(letter).Count > 0)
        {
            return text;
        }

        var lines = text.Split('\n').ToList();
        Remark(address, lines, step, step with { Ticked = false, By = null });
        return string.Join('\n', lines);
    }

    /// <summary>
    /// The document with one step or part marked <c>dropped</c>, its box left unticked. The rest of its lines is left
    /// as written. A step with parts, one ticked or dropped already and a letter that is no step of it change nothing.
    /// </summary>
    public static string Drop(Address address, string text, string letter)
    {
        var plan = Read(address, text);
        if (plan.Find(letter) is not { Ticked: false, Dropped: false } step || plan.PartsOf(letter).Count > 0)
        {
            return text;
        }

        var lines = text.Split('\n').ToList();
        Remark(address, lines, step, step with { Dropped = true });
        return string.Join('\n', lines);
    }

    /// <summary>Writes a step's box and marks as <paramref name="now"/> has them over those <paramref name="was"/> was read from.</summary>
    private static void Remark(Address address, List<string> lines, PlanStep was, PlanStep now)
    {
        var eol = lines[was.Line - 1].EndsWith('\r') ? "\r" : "";
        var line = FirstLine().Match(lines[was.Line - 1].TrimEnd('\r'));
        if (line.Groups[4].Success || MarksOf(address, was).Length == 0)
        {
            var rest = line.Groups[5].Value;
            var marks = MarksOf(address, now);
            lines[was.Line - 1] = $"{line.Groups[1].Value}[{(now.Ticked ? 'x' : ' ')}]{line.Groups[2].Value}[[{was.Letter}]] {(marks.Length == 0 ? rest.TrimStart() : $"{{{marks}}}{(rest.Length == 0 || char.IsWhiteSpace(rest[0]) ? rest : $" {rest}")}")}{eol}";
        }
        else
        {
            // Its marks are on a line beneath its label, so the step is written again whole.
            lines.RemoveRange(was.Line - 1, was.Last - was.Line + 1);
            lines.InsertRange(was.Line - 1, Render(address, now).Split('\n').Select(written => written + eol));
        }
    }

    /// <summary>The box, the label and the marks of a step's first line, and what follows them.</summary>
    [GeneratedRegex(@"^(\s*[-*] )\[[ xX]\](\s+)\[\[([^\[\]]*)\]\]\s*(\{[^}]*\})?(.*)$")]
    private static partial Regex FirstLine();

    private static PlanStep ReadMarks(PlanStep step, string marks, Address plan, List<PlanProblem> problems)
    {
        var after = new List<After>();
        foreach (var part in marks.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("after ", StringComparison.Ordinal))
            {
                foreach (var named in part[6..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    if (Marks.Contains(named))
                    {
                        problems.Add(new(PlanProblemCode.BadAfter, plan, step.Letter, step.Line,
                            $"Step {step.Letter} comes after '{named}', which is a mark. Marks are written after a ';': `{{after b; {named}}}`."));
                        continue;
                    }

                    var read = StepLetters.IsStepOrPart(named) ? new After(plan, named) : Addresses.ParseAfter(named);
                    if (read is null || read == new After(plan, null))
                    {
                        problems.Add(new(PlanProblemCode.BadAfter, plan, step.Letter, step.Line,
                            $"Step {step.Letter} comes after '{named}', which is not a step's letter, a step, a task or another plan."));
                    }
                    else if (!after.Contains(read.Value))
                    {
                        after.Add(read.Value);
                    }
                }

                continue;
            }

            if (part.StartsWith("by ", StringComparison.Ordinal))
            {
                if (Addresses.Parse(part[3..].Trim()) is { Kind: Addresses.Task } by && step.By is null)
                {
                    step = step with { By = by };
                }
                else
                {
                    problems.Add(new(PlanProblemCode.BadBy, plan, step.Letter, step.Line,
                        $"Step {step.Letter} is marked '{part}'. `by` names once the task that ticked it: `by SAL-TK-7`."));
                }

                continue;
            }

            if (part.StartsWith("at ", StringComparison.Ordinal))
            {
                var gate = part[3..].Trim();
                if (StepLetters.IsStepOrPart(gate) && step.At is null)
                {
                    step = step with { At = gate };
                }
                else
                {
                    problems.Add(new(PlanProblemCode.UnknownMark, plan, step.Letter, step.Line,
                        $"Step {step.Letter} is marked '{part}'. `at` names once the gate a choice is written at, by its letter: `{{at k; choice}}`."));
                }

                continue;
            }

            foreach (var mark in part.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                switch (mark)
                {
                    case "choice": step = step with { Choice = true }; break;
                    case "unawaited": step = step with { Unawaited = true }; break;
                    case "human": step = step with { Human = true }; break;
                    case "spends": step = step with { Spends = true }; break;
                    case "gate": step = step with { Gate = true }; break;
                    case "plan": step = step with { Planning = true }; break;
                    case "dropped": step = step with { Dropped = true }; break;
                    case "small": step = step with { Small = true }; break;
                    case "large": step = step with { Large = true }; break;
                    default:
                        problems.Add(new(PlanProblemCode.UnknownMark, plan, step.Letter, step.Line,
                            $"Step {step.Letter} is marked '{mark}'. The marks are: {string.Join(", ", Marks)}; what it comes after is written `after` and the addresses, and the task that ticked it `by` and its address."));
                        break;
                }
            }
        }

        return step with { After = after };
    }

    /// <summary>
    /// Reads the steps a task is started for, as they were given, and says why it may not be: each must be a step
    /// of one plan of the repository that salon is still to see done, and wait on no choice without an answer.
    /// The steps come back written one way. <paramref name="answered"/> says of a choice of the steps' plan whether
    /// it has an answer; where not given, and of another plan's choice, only a ticked one has.
    /// </summary>
    /// <remarks><paramref name="other"/> gives the document of a plan the steps' plan comes after; where not given, it is looked for in <paramref name="plans"/>.</remarks>
    public static (IReadOnlyList<string> Steps, string? Refusal) ForTask(IReadOnlyList<string> given, string prefix, IReadOnlyList<PlanDocument> plans, Func<PlanStep, bool>? answered = null, Func<Address, PlanDocument?>? other = null)
    {
        answered ??= choice => choice.Ticked;
        other ??= address => plans.FirstOrDefault(p => p.Address == address);
        var steps = new List<StepAddress>();
        foreach (var text in given)
        {
            if (Addresses.ParseStep(text) is not { } step)
            {
                return ([], $"'{text}' is not a step of a plan. A step is written as SAL-PL-1a, and a part of one as SAL-PL-1a.2.");
            }

            if (!steps.Contains(step))
            {
                steps.Add(step);
            }
        }

        if (steps.Count == 0)
        {
            return ([], null);
        }

        var at = steps[0].Plan;
        if (steps.Any(s => s.Plan != at))
        {
            return ([], $"{steps[0]} and {steps.First(s => s.Plan != at)} are steps of two plans. A task is for steps of one.");
        }

        if (at.Prefix != prefix || plans.FirstOrDefault(p => p.Address == at) is not { } plan)
        {
            return ([], $"This repository has no plan {at}.");
        }

        foreach (var step in steps)
        {
            var refusal = plan.Find(step.Letter) switch
            {
                null => $"{step} is not a step of {at}.",
                { Dropped: true } => $"{step} is dropped.",
                { Ticked: true } => $"{step} is done already.",
                { Human: true } => $"{step} is the person's to do.",
                { Gate: true } => $"{step} is a gate, which no task does.",
                { Choice: true } => $"{step} is a choice, which no task does.",
                _ when plan.PartsOf(step.Letter).Count > 0 => $"{step} is split into parts, and a task is for its parts.",
                { } found when plan.ChoicesBefore(found, other)
                    .FirstOrDefault(one => !(one.Plan.Address == at ? answered(one.Choice) : one.Choice.Ticked)) is { Choice: { } open } waited =>
                    $"{step} waits on {waited.Plan.Address}{open.Letter}, a choice that has no answer.",
                _ => null,
            };
            if (refusal is not null)
            {
                return ([], refusal);
            }
        }

        return ([.. steps.Select(s => s.ToString())], null);
    }

    /// <summary>
    /// What <see cref="CheckName"/> says of a worktree's plans, and whether it passes. Given the plans a task writes, only the
    /// refusals that involve one of them count, and each is refused too where it has no document or names no territory; given none, every refusal counts.
    /// By itself a plan is refused only for what <see cref="Binding"/> holds against it. Each plan the task writes is also refused where it is
    /// <see cref="Oversize"/> or its letters are out of order. Given as well how a plan stood before the task rewrote it, it is refused where what was ticked is not kept;
    /// and given what the task asked, the first plan, which leads, is refused where its document does not list the questions as they stand.
    /// What is in <paramref name="further"/>, which takes more than the documents to find, is counted with the rest as it is written.
    /// </summary>
    public static (bool Passed, string Output) Report(IReadOnlyList<PlanDocument> plans, IReadOnlyList<Address>? writes, IReadOnlyList<RewrittenPlan>? rewritten = null, AskedOfPlan? asked = null, IReadOnlySet<Address>? drafted = null, IReadOnlyList<string>? further = null)
    {
        var counted = writes is { Count: > 0 } ? writes : null;
        var refused = plans.SelectMany(Binding).Concat(CheckTogether(plans, drafted: drafted).Problems)
            .Where(p => counted is null || counted.Any(p.Involves))
            .Select(p => $"{p.Plan}: {p.Message}")
            .ToList();
        foreach (var own in counted ?? [])
        {
            var plan = rewritten?.FirstOrDefault(r => r.Plan == own);
            if (plans.FirstOrDefault(p => p.Address == own) is not { } written)
            {
                refused.Add($"{own} has no document. Write it as {Folder}/{own}-<a few words>.md.");
            }
            else
            {
                if (written.Territory is null)
                {
                    refused.Add($"{own} names no territory, and cannot be approved until its document has a line for it: Territory: src/**, tests/**");
                }

                var was = plan is { Before: { } before } ? Read(own, before) : null;
                if (was is not null)
                {
                    refused.AddRange(TaskPlanChanges.Unkept(was, written).Select(why => $"{own}: {why}"));
                }

                var size = Oversize(was, written);
                refused.AddRange((size.Count > 0 ? size : OutOfOrder(written, plans)).Select(why => $"{own}: {why}"));

                if (asked is not null && own == counted![0])
                {
                    refused.AddRange(PlanQuestions.Refusals(asked.Document, asked.Task, asked.Threads).Select(why => $"{own}: {why}"));
                }
            }

            if (plan is { Before: null })
            {
                refused.Add($"{own}: {plan.Document} is not at the task's base commit, so what was ticked in it cannot be compared.");
            }
        }

        refused.AddRange(further ?? []);
        var read = $"{plans.Count} {(plans.Count == 1 ? "plan" : "plans")} read";
        return (refused.Count == 0, string.Join('\n', [.. refused, refused.Count == 0 ? $"{read}, nothing refused." : $"{read}, {refused.Count} refused."]));
    }

    /// <summary>
    /// What <see cref="Check"/> holds against a plan as it stands: nothing once it is approved or finished, so that a
    /// rule added since binds only new approvals and changes.
    /// </summary>
    public static IReadOnlyList<PlanProblem> Binding(PlanDocument plan) => plan.Approved || plan.Finished || plan.Declined ? [] : Check(plan);

    /// <summary>
    /// What <see cref="Check"/> says of a plan as changed that it did not say before, told apart by code and letter.
    /// Both are held as of an approved plan: the change is to work under way, whose ticks settle what choices wait on.
    /// A follow-up's want of <c>Tell:</c> is held against the steps the change adds or rewrites, and no others:
    /// one written before may become a follow-up by a change of gates or waits alone.
    /// </summary>
    public static IReadOnlyList<PlanProblem> Brought(PlanDocument was, PlanDocument now)
    {
        var stood = Check(was with { Approved = true }).Select(p => (p.Code, p.Letter)).ToHashSet();
        // Marked human, a step is new to the person though its words are not.
        bool Rewritten(string letter) =>
            was.Find(letter) is not { } before || before.Human != now.Find(letter)!.Human || !Same(before, now.Find(letter)!);
        return [.. Check(now with { Approved = true }).Where(p => p.Code == PlanProblemCode.NoTell ? Rewritten(p.Letter!) : !stood.Contains((p.Code, p.Letter)))];
    }

    /// <summary>What one plan is refused for, by itself: what could not be read, and what its steps say that cannot hold.</summary>
    public static IReadOnlyList<PlanProblem> Check(PlanDocument plan)
    {
        var problems = new List<PlanProblem>(plan.Problems);
        var at = plan.Address;
        foreach (var twice in plan.Steps.GroupBy(s => s.Letter).Where(g => g.Count() > 1))
        {
            var second = twice.ElementAt(1);
            problems.Add(new(PlanProblemCode.LetterTwice, at, twice.Key, second.Line, $"The letter {twice.Key} is given to more than one step."));
        }

        foreach (var step in plan.Steps)
        {
            if (step.Ticked && step.Dropped)
            {
                problems.Add(new(PlanProblemCode.TickedAndDropped, at, step.Letter, step.Line, $"Step {step.Letter} is ticked and dropped. A ticked step is not dropped."));
            }

            if (step.Gate && (step.Human || step.Planning))
            {
                problems.Add(new(PlanProblemCode.GateMarks, at, step.Letter, step.Line, $"Step {step.Letter} is a gate and also marked human or plan. A gate is neither."));
            }

            if ((step.Small || step.Large) && (step.Gate || step.Human || step.Planning || step.Dropped || step.Of is not null))
            {
                problems.Add(new(PlanProblemCode.BadSize, at, step.Letter, step.Line,
                    $"{(step.Of is null ? "Step" : "Part")} {step.Letter} is marked small or large. Only a step a task does has a size: not a gate, a human, plan or dropped step, or a part."));
            }

            if (step is { Small: true, Large: true })
            {
                problems.Add(new(PlanProblemCode.TwoSizes, at, step.Letter, step.Line, $"Step {step.Letter} is marked both small and large. A step has one size."));
            }

            if (StepTitles.Written(step.Text) is { Length: > StepTitles.Longest } title)
            {
                problems.Add(new(PlanProblemCode.BadTitle, at, step.Letter, step.Line,
                    $"{(step.Of is null ? "Step" : "Part")} {step.Letter}'s title is {title.Length} characters long, and the most is {StepTitles.Longest}. {StepTitles.Form}"));
            }

            // A gate and a choice are only read by the person, so a title alone says enough of one.
            var titleAlone = !step.Gate && !step.Choice && StepTitles.RunOf(step.Text) is { } run && step.Text[run.Length..].Trim().Length == 0;
            if (!step.Dropped && (step.Text.Length == 0 || titleAlone))
            {
                var called = step.Choice ? "Choice" : step.Gate ? "Gate" : step.Of is null ? "Step" : "Part";
                problems.Add(new(PlanProblemCode.NoText, at, step.Letter, step.Line,
                    $"{called} {step.Letter} has {(titleAlone ? "no text beneath its title" : "no title and no text")}. {(step.Of is null ? "A step that is to be dropped is marked `dropped`." : "A part says what it is to do.")}"));
            }

            if (step.By is { } by && !step.Ticked)
            {
                problems.Add(new(PlanProblemCode.BadBy, at, step.Letter, step.Line, $"Step {step.Letter} is marked as ticked by {by}, and is not ticked."));
            }

            foreach (var letter in step.After.Where(a => a.Thing == at).Select(a => a.Letter!))
            {
                if (letter == step.Letter || letter == step.Of)
                {
                    problems.Add(new(PlanProblemCode.Itself, at, step.Letter, step.Line, letter == step.Letter ? $"{Called(step)} comes after itself." : $"Part {step.Letter} comes after its own step."));
                }
                else if (plan.Find(letter) is not { } named)
                {
                    problems.Add(new(PlanProblemCode.UnknownStep, at, step.Letter, step.Line, $"{Called(step)} comes after {letter}, which is not a step of this plan."));
                }
                // A dropped human step holds nothing, so what waits on it may go on.
                else if (named.Dropped && !step.Dropped && !HumanSteps.IsHuman(plan, named))
                {
                    problems.Add(new(PlanProblemCode.DroppedStep, at, step.Letter, step.Line, named.Choice
                        ? $"{Called(step)} comes after {letter}, a choice on line {named.Line}, which is dropped."
                        : $"{Called(step)} comes after {letter}, which is dropped."));
                }
            }
        }

        if (plan.Steps.LastOrDefault(s => s.Runs) is not { Gate: true })
        {
            problems.Add(new(PlanProblemCode.NoLastGate, at, null, 0,
                "The last step of the plan that is not the person's must be a gate, so that everything in it lands."));
        }

        var steps = plan.Steps.DistinctBy(s => s.Letter).Where(s => !s.Dropped).ToDictionary(s => new StepAddress(at, s.Letter));
        foreach (var circle in Circles(steps.Keys, s => plan.WaitsOn(steps[s]).Select(l => new StepAddress(at, l)).Where(n => n != s && steps.ContainsKey(n))))
        {
            problems.Add(new(PlanProblemCode.Circle, at, circle[0].Letter, steps[circle[0]].Line,
                $"These steps come after one another in a circle: {string.Join(", ", circle.Select(s => steps[s].Choice ? $"{s.Letter} (a choice on line {steps[s].Line})" : s.Letter))}."));
        }

        CheckRedundantWaits(plan, problems);
        CheckChoices(plan, problems);
        CheckFollowUps(plan, problems);
        return problems;
    }

    /// <summary>
    /// A wait of a step on a letter of its own plan that the step also reaches through another of its written
    /// waits. Only written waits between steps that are not gates, choices or dropped are examined; implied waits
    /// are not, and a circle is left to <see cref="Circles"/>.
    /// </summary>
    private static void CheckRedundantWaits(PlanDocument plan, List<PlanProblem> problems)
    {
        var at = plan.Address;
        var examined = plan.Steps.DistinctBy(s => s.Letter).Where(s => s is { Gate: false, Choice: false, Dropped: false }).ToDictionary(s => s.Letter);
        List<string> WrittenWaits(PlanStep step) => [.. step.After.Where(a => a.Thing == at).Select(a => a.Letter!)
            .Where(l => l != step.Letter && examined.ContainsKey(l)).Distinct()];

        foreach (var step in examined.Values)
        {
            var waits = WrittenWaits(step);
            foreach (var letter in waits)
            {
                var parents = new Dictionary<string, string?> { [step.Letter] = null };
                var queue = new Queue<string>();
                foreach (var other in waits.Where(w => w != letter))
                {
                    parents[other] = step.Letter;
                    queue.Enqueue(other);
                }

                var found = false;
                while (queue.Count > 0 && !found)
                {
                    var current = queue.Dequeue();
                    foreach (var next in WrittenWaits(examined[current]))
                    {
                        if (next == letter)
                        {
                            found = true;
                            break;
                        }

                        if (parents.TryAdd(next, current))
                        {
                            queue.Enqueue(next);
                        }
                    }

                    if (found)
                    {
                        var path = new List<string> { letter };
                        for (var n = current; n != step.Letter; n = parents[n]!)
                        {
                            path.Insert(0, n);
                        }

                        var named = path[0] + string.Concat(path.Skip(1).Select(n => $", which comes after {n}"));
                        problems.Add(new(PlanProblemCode.RedundantWait, at, step.Letter, step.Line,
                            $"{(step.Of is null ? Called(step) : $"Part {step.Letter}")} comes after {letter}, and also after {named}. Remove {step.Letter}'s wait on {letter}."));
                    }
                }
            }
        }
    }

    /// <summary>
    /// What plans are refused for together, beyond what each is refused for alone: what a step comes after in
    /// another plan must be there, have a gate to land it, and not come back round. <paramref name="tasks"/> is
    /// the tasks a step may come after; null leaves them unchecked. <paramref name="drafted"/> is the plans that have an
    /// address and no document yet: a step may come after one, with or without a letter, and the result says
    /// that the plan is a draft. Such a wait is not checked for a gate or a circle.
    /// </summary>
    public static PlansChecked CheckTogether(IReadOnlyList<PlanDocument> plans, IReadOnlySet<Address>? tasks = null, IReadOnlySet<Address>? drafted = null)
    {
        var problems = new List<PlanProblem>();
        var notes = new List<string>();
        var byAddress = new Dictionary<Address, PlanDocument>();
        foreach (var plan in plans)
        {
            if (!byAddress.TryAdd(plan.Address, plan))
            {
                problems.Add(new(PlanProblemCode.PlanTwice, plan.Address, null, 0, $"More than one document is the plan {plan.Address}."));
            }
        }

        var edges = new Dictionary<(Address, Address), int>();
        var waits = new Dictionary<StepAddress, List<StepAddress>>();
        foreach (var plan in byAddress.Values)
        {
            foreach (var step in plan.Steps.DistinctBy(s => s.Letter).Where(s => !s.Dropped))
            {
                var on = waits[new StepAddress(plan.Address, step.Letter)] = [.. plan.WaitsOn(step).Select(l => new StepAddress(plan.Address, l))];
                if (tasks is not null && step.By is { } by && !tasks.Contains(by))
                {
                    problems.Add(new(PlanProblemCode.UnknownTask, plan.Address, step.Letter, step.Line, $"Step {step.Letter} is marked as ticked by {by}, which is not a task of the repository."));
                }

                foreach (var after in step.After.Where(a => a.Thing != plan.Address))
                {
                    if (after.Thing.Kind != Addresses.Plan)
                    {
                        if (tasks is not null && !tasks.Contains(after.Thing))
                        {
                            problems.Add(new(PlanProblemCode.UnknownTask, plan.Address, step.Letter, step.Line, $"Step {step.Letter} comes after {after}, which is not a task of the repository."));
                        }

                        continue;
                    }

                    if (!byAddress.TryGetValue(after.Thing, out var other))
                    {
                        if (drafted is not null && drafted.Contains(after.Thing))
                        {
                            notes.Add($"{plan.Address}: {Called(step)} comes after {after}, and the plan {after.Thing} is a draft: its document is not written yet.");
                            continue;
                        }

                        problems.Add(new(PlanProblemCode.UnknownPlan, plan.Address, step.Letter, step.Line, $"{Called(step)} comes after {after}, and there is no plan {after.Thing}."));
                        continue;
                    }

                    // An approved plan's waits on an approved one since declined are recorded stranded in its log, and hold
                    // only their steps: refusing them here would refuse its landings and changes too.
                    if (other.Declined && !(other.Approved && (plan.Approved || HadLanded(other, after))))
                    {
                        if (!step.Ticked)
                        {
                            problems.Add(WaitsOnDeclined(plan, step, after));
                        }

                        continue;
                    }

                    if (after.Letter is { } letter && other.Find(letter) is null)
                    {
                        problems.Add(new(PlanProblemCode.UnknownStep, plan.Address, step.Letter, step.Line, $"{Called(step)} comes after {after}, which is not a step of {other.Address}.") { Others = [other.Address] });
                    }
                    else if (after.Letter is not null && other.Find(after.Letter) is { Dropped: true } gone && !HumanSteps.IsHuman(other, gone))
                    {
                        problems.Add(new(PlanProblemCode.DroppedStep, plan.Address, step.Letter, step.Line, gone.Choice
                            ? $"{Called(step)} comes after {after}, a choice on line {gone.Line} of {other.Address}, which is dropped."
                            : $"{Called(step)} comes after {after}, which is dropped.") { Others = [other.Address] });
                    }
                    // Put against the plan that has the wait, and in place of the refusal below: the step is a follow-up.
                    else if (after.Letter is { } told && (other.Find(told) is { HasTellItem: true } || other.PartsOf(told).Any(part => part.HasTellItem)))
                    {
                        problems.Add(new(PlanProblemCode.WaitOnTell, plan.Address, step.Letter, step.Line,
                            $"{Called(step)} comes after {after}, which has a `Tell:` item: a follow-up lands with no gate, and nothing waits on it.") { Others = [other.Address] });
                    }
                    else if ((after.Letter is null ? other.LastGate : other.GateCarrying(after.Letter)) is not { } gate)
                    {
                        var wanted = after.Letter is null ? null : other.Find(after.Letter);
                        problems.Add(new(PlanProblemCode.NoGateAfter, other.Address, wanted?.Letter, wanted?.Line ?? 0,
                            $"{plan.Address}{step.Letter} comes after {after}, and {other.Address} has no gate that waits on it to land it.") { Others = [plan.Address] });
                    }
                    else
                    {
                        var pair = Before(plan.Address, other.Address) ? (plan.Address, other.Address) : (other.Address, plan.Address);
                        edges[pair] = edges.GetValueOrDefault(pair) + 1;
                        on.Add(new StepAddress(other.Address, gate.Letter));
                        if (after.Letter is not null)
                        {
                            on.Add(new StepAddress(other.Address, after.Letter));
                        }
                    }
                }
            }
        }

        // A choice written at a gate waits on what the gate waits on, in other plans too.
        foreach (var (at, on) in waits)
        {
            var plan = byAddress[at.Plan];
            if (plan.GateOfChoice(plan.Find(at.Letter)!) is { } gate && waits.TryGetValue(new StepAddress(at.Plan, gate.Letter), out var gated))
            {
                on.AddRange(gated.Where(n => n.Plan != at.Plan));
            }
        }

        foreach (var circle in Circles(waits.Keys, s => waits[s].Where(waits.ContainsKey)).Where(c => c.Select(s => s.Plan).Distinct().Count() > 1))
        {
            var first = circle[0];
            var round = circle.Select(s => byAddress[s.Plan].Find(s.Letter) is { Choice: true } choice ? $"{s} (a choice on line {choice.Line})" : s.ToString());
            problems.Add(new(PlanProblemCode.Circle, first.Plan, first.Letter, byAddress[first.Plan].Find(first.Letter)!.Line,
                $"These steps come after one another in a circle through more than one plan: {string.Join(", ", round)}.")
            {
                Others = [.. circle.Select(s => s.Plan).Distinct().Where(plan => plan != first.Plan)],
            });
        }

        CheckChoicesTogether(byAddress, problems);
        CheckUnwrittenWaits(byAddress, problems, new HashSet<StepAddress>());
        CheckSharedFiles(byAddress, problems, new HashSet<StepAddress>());
        return new PlansChecked(problems, [.. edges.OrderBy(e => e.Key.Item1.Prefix, StringComparer.Ordinal).ThenBy(e => e.Key.Item1.Number).ThenBy(e => e.Key.Item2.Prefix, StringComparer.Ordinal).ThenBy(e => e.Key.Item2.Number).Select(e => new PlanEdges(e.Key.Item1, e.Key.Item2, e.Value))], notes);
    }

    /// <summary>The words that say, in a step's text, that it comes after another step. Matched without regard to case.</summary>
    internal static readonly IReadOnlyList<string> WordsOfOrder = ["only after", "must wait", "starts after", "waits for", "comes after"];

    /// <summary>Whether an approved plan that was declined had landed what <paramref name="after"/> names.</summary>
    private static bool HadLanded(PlanDocument declined, After after) => declined.DeclinedRun?.HasLanded(after, declined) is true;

    private static PlanProblem WaitsOnDeclined(PlanDocument plan, PlanStep step, After after) =>
        new(PlanProblemCode.DeclinedPlan, plan.Address, step.Letter, step.Line, $"{Called(step)} comes after {after}, which was declined.");

    private static bool Before(Address one, Address other) =>
        string.CompareOrdinal(one.Prefix, other.Prefix) is var prefix && (prefix < 0 || (prefix == 0 && one.Number < other.Number));

    /// <summary>The circles among steps, each given once, as the steps round it.</summary>
    private static List<List<StepAddress>> Circles(IEnumerable<StepAddress> steps, Func<StepAddress, IEnumerable<StepAddress>> waitsOn)
    {
        var found = new List<List<StepAddress>>();
        var done = new HashSet<StepAddress>();
        var path = new List<StepAddress>();
        foreach (var step in steps)
        {
            Walk(step);
        }

        return found;

        void Walk(StepAddress step)
        {
            var at = path.IndexOf(step);
            if (at >= 0)
            {
                found.Add(path[at..]);
                return;
            }

            if (!done.Add(step))
            {
                return;
            }

            path.Add(step);
            foreach (var next in waitsOn(step))
            {
                Walk(next);
            }

            path.RemoveAt(path.Count - 1);
        }
    }
}
