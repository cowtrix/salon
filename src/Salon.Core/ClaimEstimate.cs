namespace Salon.Core;

/// <summary>What one run of a command was measured to take.</summary>
/// <param name="PeakMemoryMb">The most memory it and everything it started held at once.</param>
/// <param name="ProcessorMs">Their processor time, summed.</param>
/// <param name="DurationMs">How long the run took.</param>
public sealed record MeasuredRun(long PeakMemoryMb, long ProcessorMs, long DurationMs)
{
    /// <summary>The processors the run kept busy on average; zero for a run of no length.</summary>
    public double Processors => DurationMs > 0 ? (double)ProcessorMs / DurationMs : 0;
}

/// <summary>The kinds of command whose runs are kept apart, each estimated from its own.</summary>
public static class CommandKinds
{
    /// <summary>An agent's call of <paramref name="tool"/>; a test run of selected tests is a kind apart from a whole one.</summary>
    public static string Tool(string tool, bool selected = false) => selected ? $"{tool} selected" : tool;

    /// <summary>A repository's check <paramref name="name"/>; a run of selected tests is a kind apart from the whole check.</summary>
    public static string Check(string name, bool selected = false) => selected ? $"check {name} selected" : $"check {name}";
}

/// <summary>What a command claims of the machine when its claim is not declared: an estimate from its recent runs.</summary>
public static class ClaimEstimate
{
    /// <summary>How many of the most recent runs the estimate is taken from.</summary>
    public const int RunsWeighed = 5;

    /// <summary>What is added to the largest run weighed, as a part of it.</summary>
    public const double Margin = 0.25;

    /// <summary>A command with no run measured claims this part of the budget.</summary>
    public const int UnmeasuredShare = 3;

    /// <summary>
    /// The claim for a command: <paramref name="declared"/> where it is given, else the largest of the last
    /// <see cref="RunsWeighed"/> runs with <see cref="Margin"/> added, else a third of the budget. An estimate is
    /// never more than the budget, so a command once measured above it still runs.
    /// </summary>
    /// <param name="runs">The command's measured runs, oldest first.</param>
    public static IReadOnlyDictionary<string, int> Of(ResourceBudget budget, IReadOnlyList<MeasuredRun> runs, IReadOnlyDictionary<string, int>? declared = null)
    {
        if (declared is not null)
        {
            return declared;
        }

        if (runs.Count == 0)
        {
            return Claim(
                Ceiling((double)budget.Of(ResourceNames.Memory) / UnmeasuredShare),
                Ceiling((double)budget.Of(ResourceNames.Processors) / UnmeasuredShare));
        }

        var weighed = runs.TakeLast(RunsWeighed).ToList();
        var memory = Ceiling(weighed.Max(r => r.PeakMemoryMb) * (1 + Margin));
        var processors = Ceiling(weighed.Max(r => r.Processors) * (1 + Margin));
        return Claim(
            Math.Min(memory, budget.Of(ResourceNames.Memory)),
            Math.Min(processors, budget.Of(ResourceNames.Processors)));
    }

    private static Dictionary<string, int> Claim(int memoryMb, int processors) =>
        new() { [ResourceNames.Memory] = memoryMb, [ResourceNames.Processors] = processors };

    private static int Ceiling(double amount) => amount >= int.MaxValue ? int.MaxValue : (int)Math.Ceiling(amount);
}
