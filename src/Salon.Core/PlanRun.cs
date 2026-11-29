using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>Something that happened to a plan, one line of its log.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PlanApproved), "planApproved")]
public abstract record PlanEvent
{
    public long Seq { get; init; }
    public DateTimeOffset At { get; init; }
}

/// <summary>A step as the person approved it.</summary>
public sealed record ApprovedStep
{
    public required string Letter { get; init; }
    public string Text { get; init; } = "";

    /// <summary>What it comes after, each an address: a step of this or another plan, a plan, or a task.</summary>
    public IReadOnlyList<string> After { get; init; } = [];
    public bool Human { get; init; }
    public bool Spends { get; init; }
    public bool Gate { get; init; }
    public bool Planning { get; init; }
    public bool Dropped { get; init; }

    /// <summary>It was ticked in the document when the plan was approved.</summary>
    public bool Ticked { get; init; }

    public static ApprovedStep Of(PlanStep step) => new()
    {
        Letter = step.Letter,
        Text = step.Text,
        After = [.. step.After.Select(a => a.ToString())],
        Human = step.Human,
        Spends = step.Spends,
        Gate = step.Gate,
        Planning = step.Planning,
        Dropped = step.Dropped,
        Ticked = step.Ticked,
    };
}

/// <summary>The person approved the plan, and its branch was cut.</summary>
public sealed record PlanApproved : PlanEvent
{
    public required string Plan { get; init; }
    public required string Branch { get; init; }

    /// <summary>The commit the branch was cut at.</summary>
    public required string Base { get; init; }

    /// <summary>The branch the repository was on, which the plan lands in.</summary>
    public required string Into { get; init; }
    public required IReadOnlyList<ApprovedStep> Steps { get; init; }

    /// <summary>In tokens.</summary>
    public required long Budget { get; init; }

    /// <summary>The paths the plan's tasks may write, as globs.</summary>
    public required IReadOnlyList<string> Territory { get; init; }
    public string By { get; init; } = "";
}

/// <summary>The state of a plan, rebuilt by folding its log in order.</summary>
public sealed record PlanState
{
    public static PlanState Initial { get; } = new();

    public string? Plan { get; init; }
    public string? Branch { get; init; }
    public string? Base { get; init; }
    public string? Into { get; init; }
    public IReadOnlyList<ApprovedStep> Steps { get; init; } = [];
    public long Budget { get; init; }
    public IReadOnlyList<string> Territory { get; init; } = [];
    public string ApprovedBy { get; init; } = "";
    public DateTimeOffset? ApprovedAt { get; init; }
    public long LastSeq { get; init; }

    public bool Approved => ApprovedAt is not null;

    public static PlanState Fold(IEnumerable<PlanEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    public PlanState Apply(PlanEvent e)
    {
        var next = e switch
        {
            PlanApproved x => this with
            {
                Plan = x.Plan,
                Branch = x.Branch,
                Base = x.Base,
                Into = x.Into,
                Steps = x.Steps,
                Budget = x.Budget,
                Territory = x.Territory,
                ApprovedBy = x.By,
                ApprovedAt = x.At,
            },
            _ => this,
        };

        return next with { LastSeq = e.Seq };
    }
}

/// <summary>Where a repository keeps what happened to its plans.</summary>
public static class PlanRuns
{
    /// <summary>One folder for each plan, named by its address. Only salon writes under it.</summary>
    public const string Folder = "docs/salon/plan-runs";

    public const string Log = "events.jsonl";

    public static string FolderOf(Address plan) => $"{Folder}/{plan}";

    /// <summary>A plan and every plan its steps come after, and theirs in turn.</summary>
    public static IReadOnlySet<Address> Needed(Address plan, IReadOnlyList<PlanDocument> plans)
    {
        var needed = new HashSet<Address>();
        var left = new Stack<Address>([plan]);
        while (left.TryPop(out var next))
        {
            if (!needed.Add(next))
            {
                continue;
            }

            foreach (var after in plans.Where(p => p.Address == next).SelectMany(p => p.Steps).Where(s => !s.Dropped).SelectMany(s => s.After))
            {
                if (after.Thing.Kind == Addresses.Plan)
                {
                    left.Push(after.Thing);
                }
            }
        }

        return needed;
    }

    /// <summary>
    /// What stands in the way of approving a plan, each in words; empty when nothing does. The plan is one of
    /// <paramref name="plans"/>, which are every plan of the repository as committed.
    /// </summary>
    public static IReadOnlyList<string> Refusals(Address plan, IReadOnlyList<PlanDocument> plans, long budget, IReadOnlyList<string> territory, IReadOnlyList<string> protectedPaths)
    {
        var refusals = new List<string>();
        var named = plans.Where(p => p.Address == plan).ToList();
        if (named.Count == 0)
        {
            return [$"There is no plan {plan} in {Plans.Folder}."];
        }

        // A plan that waits on one that is refused could never finish.
        var needed = Needed(plan, plans);
        refusals.AddRange(plans.Where(p => needed.Contains(p.Address)).SelectMany(Plans.Check)
            .Concat(Plans.CheckTogether(plans).Problems.Where(p => needed.Contains(p.Plan)))
            .Select(p => p.Plan == plan ? p.Message : $"{p.Plan}: {p.Message}")
            .Distinct());
        if (named.Count == 1 && !named[0].Steps.Any(s => s.Runs && !s.Ticked))
        {
            refusals.Add($"Plan {plan} has no step left to run.");
        }

        if (budget <= 0)
        {
            refusals.Add("A plan is approved with a budget in tokens, more than none.");
        }

        if (territory.Count == 0 || territory.Any(string.IsNullOrWhiteSpace))
        {
            refusals.Add("A plan is approved with a territory: the paths its tasks may write.");
        }

        refusals.AddRange(
            from path in territory
            where !string.IsNullOrWhiteSpace(path)
            from guarded in protectedPaths
            where Globs.Overlaps(path, guarded)
            select $"The territory '{path}' overlaps the protected path '{guarded}'.");
        return refusals;
    }
}
