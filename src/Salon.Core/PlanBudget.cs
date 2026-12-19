using System.Globalization;

namespace Salon.Core;

/// <summary>How large a step is: what it is marked, or the size between where it is marked neither.</summary>
public enum StepSize
{
    Small,
    Between,
    Large,
}

/// <summary>What the record of a task whose summary is committed gives of it that a budget is worked out from.</summary>
/// <param name="Workflow">The name of the workflow it ran.</param>
/// <param name="Tokens">What it used, in weighted tokens.</param>
/// <param name="Ended">When it ended.</param>
/// <param name="Steps">The steps of plans, or parts of them, that it was to build; empty where it built none.</param>
public sealed record PastTask(string Workflow, long Tokens, DateTimeOffset Ended, IReadOnlyList<StepAddress> Steps);

/// <summary>The rule that gave a size its figure.</summary>
public enum FigureRule
{
    /// <summary>Neither rule had tasks to take one from.</summary>
    None,

    /// <summary>A quarter, half or three quarters of the tokens of the past <see cref="PlanBudget.Workflow"/> tasks.</summary>
    PastTasks,

    /// <summary>Three quarters of the last <see cref="PlanBudget.SizedTasksWeighed"/> tasks of the size, and a quarter more.</summary>
    SizedTasks,
}

/// <summary>The figure for one size of step, and how it was reached.</summary>
/// <param name="Tokens">The figure; null where the rule is <see cref="FigureRule.None"/>.</param>
/// <param name="From">How many tasks the figure was taken from.</param>
/// <param name="Steps">How many of the plan's steps of this size were summed.</param>
public sealed record SizeFigure(StepSize Size, FigureRule Rule, long? Tokens, int From, int Steps);

/// <summary>
/// A plan's budget as worked out from its steps: a figure for each size, summed over the steps a task is still to
/// do, and the owner's share added.
/// <para>
/// The steps summed are those not marked human, gate, plan or dropped, and not ticked. A step split into parts
/// counts once, by its own size, and is ticked when its parts all are.
/// </para>
/// <para>
/// A quarter, half and three quarters of some tasks' tokens are by nearest rank: the smallest figure that at least
/// that fraction of the tasks used or less. A figure that does not come out whole is rounded up.
/// </para>
/// <para>
/// A past task counts for a size when it was to build exactly one step, a whole step rather than a part and one not
/// since split into parts, of a plan in which at least one step is marked small or large. It counts for the size
/// that step is marked, whatever the task's workflow. The unmarked steps of a plan with no mark of size count for
/// none.
/// </para>
/// <para>
/// A size with <see cref="SizedTasksWeighed"/> such tasks takes its figure from the last of them to end. A size
/// with fewer takes it from the past <see cref="Workflow"/> tasks. Each size is judged by its own count.
/// </para>
/// </summary>
/// <param name="Sizes">The figure of each size, in the order of <see cref="StepSize"/>.</param>
/// <param name="Summed">What the steps sum to; null where no budget is worked out.</param>
/// <param name="OwnerShare">What is added for the plan's owner; null where no budget is worked out.</param>
/// <param name="Refusal">Why no budget is worked out; null where one is.</param>
public sealed record PlanBudget(IReadOnlyList<SizeFigure> Sizes, long? Summed, long? OwnerShare, string? Refusal)
{
    /// <summary>The workflow whose past tasks give the figures of sizes with too few tasks of their own.</summary>
    public const string Workflow = "reviewed";

    /// <summary>How many tasks a size needs before its figure is its own, and how many of the latest are weighed.</summary>
    public const int SizedTasksWeighed = 10;

    /// <summary>The owner's share is one of this many parts of what the steps sum to.</summary>
    public const int OwnerPart = 6;

    /// <summary>The budget in weighted tokens; null where none is worked out.</summary>
    public long? Total => Summed + OwnerShare;

    public SizeFigure Of(StepSize size) => Sizes[(int)size];

    /// <summary>
    /// What a task of an approved plan is expected to cost, in weighted tokens: the figures of the sizes of the steps
    /// it builds, without the owner's share. Parts count as the step they are of, once. Null where it builds no step
    /// or one of them has no figure, whether or not a budget is worked out for the plan.
    /// </summary>
    /// <param name="plan">The plan's document, which says what size each step is.</param>
    /// <param name="built">The steps of that plan the task builds, or parts of them.</param>
    public long? ExpectedCost(PlanDocument plan, IReadOnlyList<StepAddress> built)
    {
        var figures = built
            .Select(step => StepLetters.StepOf(step.Letter) ?? step.Letter)
            .Distinct()
            .Select(letter => plan.Find(letter) is { } step ? Of(step.Size).Tokens : null)
            .ToList();
        return figures.Count == 0 || figures.Contains(null) ? null : figures.Sum();
    }

    /// <param name="plans">The documents of the plans past tasks built steps of, which say what size those steps carried.</param>
    /// <param name="past">The repository's past tasks, of every workflow.</param>
    public static PlanBudget Of(PlanDocument plan, IReadOnlyList<PlanDocument> plans, IReadOnlyList<PastTask> past)
    {
        var reviewed = past.Where(t => t.Workflow == Workflow).Select(t => t.Tokens).Order().ToList();
        var sized = past
            .Select(t => (Task: t, Size: SizeBuilt(t, plans)))
            .Where(t => t.Size is not null)
            .ToLookup(t => t.Size!.Value, t => t.Task);
        var summed = plan.Steps.Where(s => s is { Of: null, Human: false, Gate: false, Planning: false, Choice: false, Dropped: false, Ticked: false }).ToList();
        List<SizeFigure> sizes = [.. Enum.GetValues<StepSize>().Select(size => Figure(size, [.. sized[size]], reviewed, summed.Count(s => s.Size == size)))];

        if (summed.Count == 0)
        {
            return new(sizes, null, null, "The plan has no step that a task is still to do.");
        }

        var wanting = sizes.Where(f => f.Steps > 0 && f.Tokens is null).Select(f => Name(f.Size)).ToList();
        if (wanting.Count > 0)
        {
            return new(sizes, null, null,
                $"There is no figure for {string.Join(" or ", wanting)} steps: fewer than {SizedTasksWeighed} tasks of plans carried the size, and the repository has no past `{Workflow}` task.");
        }

        var sum = sizes.Sum(f => f.Steps * (f.Tokens ?? 0));
        return new(sizes, sum, Up(sum, OwnerPart), null);
    }

    /// <summary>How the budget was reached, or why there is none, as lines to say to the person.</summary>
    public IReadOnlyList<string> Account()
    {
        var lines = Sizes.Select(Said).ToList();
        if (Refusal is not null)
        {
            lines.Add($"No budget is worked out. {Refusal}");
            return lines;
        }

        var counted = string.Join(", ", Sizes.Select(f => $"{f.Steps} {Name(f.Size)}"));
        lines.Add($"Steps summed: {counted}, which is {Number(Summed!.Value)} weighted tokens.");
        lines.Add($"The owner's share, a sixth of that: {Number(OwnerShare!.Value)} weighted tokens.");
        lines.Add($"Budget: {Number(Total!.Value)} weighted tokens.");
        return lines;
    }

    private static string Said(SizeFigure figure)
    {
        var name = Name(figure.Size);
        var said = figure.Rule switch
        {
            FigureRule.SizedTasks =>
                $"{Number(figure.Tokens!.Value)} weighted tokens, a quarter more than what three quarters of the last {figure.From} tasks of the size used or less.",
            FigureRule.PastTasks =>
                $"{Number(figure.Tokens!.Value)} weighted tokens, which {Fraction(figure.Size)} of {figure.From} past `{Workflow}` {(figure.From == 1 ? "task" : "tasks")} used or less.",
            _ => "no figure, with no task to take one from.",
        };
        return $"{char.ToUpperInvariant(name[0])}{name[1..]} step: {said}";
    }

    private static SizeFigure Figure(StepSize size, List<PastTask> sized, List<long> reviewed, int steps)
    {
        if (sized.Count >= SizedTasksWeighed)
        {
            var last = sized.OrderBy(t => t.Ended).TakeLast(SizedTasksWeighed).Select(t => t.Tokens).Order().ToList();
            var used = Quarters(last, 3);
            return new(size, FigureRule.SizedTasks, used + Up(used, 4), last.Count, steps);
        }

        return reviewed.Count == 0
            ? new(size, FigureRule.None, null, 0, steps)
            : new(size, FigureRule.PastTasks, Quarters(reviewed, QuartersFor(size)), reviewed.Count, steps);
    }

    private static StepSize? SizeBuilt(PastTask task, IReadOnlyList<PlanDocument> plans)
    {
        if (task.Steps is not [var built] || StepLetters.StepOf(built.Letter) is not null
            || plans.FirstOrDefault(p => p.Address == built.Plan) is not { } plan
            || !plan.Steps.Any(s => s.Small || s.Large)
            || plan.PartsOf(built.Letter).Count > 0)
        {
            return null;
        }

        return plan.Find(built.Letter)?.Size;
    }

    private static int QuartersFor(StepSize size) => size switch
    {
        StepSize.Small => 1,
        StepSize.Between => 2,
        _ => 3,
    };

    private static string Fraction(StepSize size) => size switch
    {
        StepSize.Small => "a quarter",
        StepSize.Between => "half",
        _ => "three quarters",
    };

    internal static string Name(StepSize size) => size switch
    {
        StepSize.Small => "small",
        StepSize.Between => "unmarked",
        _ => "large",
    };

    /// <param name="ascending">At least one figure, smallest first.</param>
    private static long Quarters(List<long> ascending, int quarters) => ascending[(int)Up((long)ascending.Count * quarters, 4) - 1];

    private static long Up(long amount, int parts) => (amount / parts) + (amount % parts > 0 ? 1 : 0);

    private static string Number(long tokens) => tokens.ToString("N0", CultureInfo.InvariantCulture);
}
