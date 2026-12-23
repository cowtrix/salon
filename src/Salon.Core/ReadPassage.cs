using System.Globalization;

namespace Salon.Core;

/// <summary>What a logged <c>read_file</c> selection says was read of a file.</summary>
public enum PassageKind
{
    /// <summary>A part of the file, or of the file given whole. The first read of a large file is part 1 of many, and counts as the file.</summary>
    Whole,

    /// <summary>The lines <see cref="ReadPassage.First"/> to <see cref="ReadPassage.Last"/>, as asked for: the file may end sooner.</summary>
    Lines,

    /// <summary>An <c>after</c> anchor or an <c>offset</c>. The log holds no file text, so no line range can be worked out.</summary>
    Unknown,
}

/// <param name="Path">The path as the agent gave it, with forward slashes.</param>
/// <param name="First">From 1 for <see cref="PassageKind.Lines"/>; 0 for any other.</param>
/// <param name="Last">0 for a kind that is not <see cref="PassageKind.Lines"/>.</param>
public sealed record ReadPassage(string Path, PassageKind Kind, int First = 0, int Last = 0)
{
    /// <summary>
    /// The passage a <c>read_file</c> selection asked for. Null where the selection names no path. A range that is
    /// not a whole file is never <see cref="PassageKind.Whole"/>: what cannot be told is <see cref="PassageKind.Unknown"/>.
    /// </summary>
    public static ReadPassage? Of(IReadOnlyList<string> select)
    {
        if (select.Count == 0 || string.IsNullOrWhiteSpace(select[0]))
        {
            return null;
        }

        var path = Normal(select[0]);
        return select switch
        {
            [_, var part] when Number(part, out _) => new(path, PassageKind.Whole),
            [_, "whole", var part] when Number(part, out _) => new(path, PassageKind.Whole),
            [_, "line", var first, var lines] when Number(first, out var at) && Number(lines, out var count) && at >= 1 && count >= 1
                => new(path, PassageKind.Lines, at, (int)Math.Min(int.MaxValue, (long)at + count - 1)),
            _ => new(path, PassageKind.Unknown),
        };
    }

    /// <summary>A path as one spelling: forward slashes and no leading <c>./</c>.</summary>
    public static string Normal(string path)
    {
        var slashed = path.Trim().Replace('\\', '/');
        while (slashed.StartsWith("./", StringComparison.Ordinal))
        {
            slashed = slashed[2..];
        }

        return slashed;
    }

    private static bool Number(string value, out int number) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
