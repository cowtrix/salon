using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>What a line beneath a gate names to be shown there.</summary>
public abstract record GateRead;

/// <summary>A passage of a file: the section under a heading, or a list item by its id.</summary>
public sealed record PassageRead(string Path, string? Heading, string? Item) : GateRead;

/// <summary>What a step's task said of its work.</summary>
public sealed record AccountRead(StepAddress Step) : GateRead;

/// <summary>The lines the plan's branch adds that hold these words.</summary>
public sealed record AddedRead(string Words) : GateRead;

/// <summary>The <c>Read:</c> lines written beneath a gate of a plan.</summary>
public static partial class GateLines
{
    [GeneratedRegex("""^Read:\s+`([^`]+)`\s*,\s*(?:"(.+)"|([A-Za-z0-9]+(?:\.[0-9]+)*))\.?$""")]
    private static partial Regex Passage();

    [GeneratedRegex(@"^Read:\s+account of\s+(\S+?)\.?$")]
    private static partial Regex Account();

    [GeneratedRegex(@"^Read:\s+added lines holding\s+`([^`]+)`\.?$")]
    private static partial Regex Added();

    /// <summary>What a line names, given without its <c>- </c>; null where it is in none of the three forms.</summary>
    public static GateRead? Parse(string line)
    {
        if (Passage().Match(line) is { Success: true } passage)
        {
            var heading = passage.Groups[2];
            return new PassageRead(passage.Groups[1].Value, heading.Success ? heading.Value : null, heading.Success ? null : passage.Groups[3].Value);
        }

        if (Account().Match(line) is { Success: true } account && Addresses.ParseStep(account.Groups[1].Value) is { } step)
        {
            return new AccountRead(step);
        }

        return Added().Match(line) is { Success: true } added ? new AddedRead(added.Groups[1].Value) : null;
    }
}
