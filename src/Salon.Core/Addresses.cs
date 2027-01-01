using System.Globalization;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// The one agreed way to refer to a thing: a project's prefix, the kind of thing, and its number among that
/// kind, written <c>SAL-TK-7</c> with no leading zeroes.
/// </summary>
public readonly record struct Address(string Prefix, string Kind, long Number)
{
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{Kind}-{Number}");

    /// <summary>The branch of what the address names: <c>sal/tk-5</c> for SAL-TK-5.</summary>
    public string Branch => string.Create(CultureInfo.InvariantCulture, $"{Prefix.ToLowerInvariant()}/{Kind.ToLowerInvariant()}-{Number}");
}

/// <summary>A step of a plan, or a part of one: the plan's address and the letter, written <c>SAL-PL-1a</c> or <c>SAL-PL-1a.2</c>.</summary>
public readonly record struct StepAddress(Address Plan, string Letter)
{
    public override string ToString() => $"{Plan}{Letter}";
}

/// <summary>What something comes after: a task or a whole plan, or with a letter one step of a plan.</summary>
public readonly record struct After(Address Thing, string? Letter)
{
    public StepAddress? Step => Letter is null ? null : new StepAddress(Thing, Letter);

    public override string ToString() => $"{Thing}{Letter}";
}

/// <summary>The letters salon gives a plan's steps: <c>a</c> to <c>z</c> without <c>i</c>, <c>l</c> and <c>o</c>, then <c>aa</c>.</summary>
public static class StepLetters
{
    public const string Alphabet = "abcdefghjkmnpqrstuvwxyz";

    public static bool IsLetter(string? text) => text is { Length: > 0 and <= 4 } && text.All(Alphabet.Contains);

    /// <summary>
    /// What a plan may write as a step's letter: a small letter, then small letters and digits, so that a step may
    /// carry its group (<c>f2c</c>). Every letter salon gives is one.
    /// </summary>
    public static bool IsLabel(string? text) =>
        text is { Length: > 0 and <= 8 } && char.IsAsciiLetterLower(text[0]) && text.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c));

    /// <summary>A step's letter, or a part's: its step's letter and its number from 1, <c>f2c.1</c>.</summary>
    public static bool IsStepOrPart(string? text) => text?.Split('.') switch
    {
        [var step] => IsLabel(step),
        [var step, var number] => IsLabel(step) && number is { Length: > 0 and <= 2 } && number[0] != '0' && number.All(char.IsAsciiDigit),
        _ => false,
    };

    /// <summary>The letter of the step a part is of; null for a step.</summary>
    public static string? StepOf(string letter) => letter.IndexOf('.') is var dot and >= 0 ? letter[..dot] : null;

    /// <summary>Where a letter stands in the order they are given, from 1. Nought for what is not one.</summary>
    public static int Index(string? letter)
    {
        if (!IsLetter(letter))
        {
            return 0;
        }

        var index = 0;
        foreach (var c in letter!)
        {
            index = (index * Alphabet.Length) + Alphabet.IndexOf(c) + 1;
        }

        return index;
    }

    /// <summary>The letter that stands at a place in the order, from 1.</summary>
    public static string At(int index)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, 1);
        var letters = new Stack<char>();
        for (; index > 0; index = (index - 1) / Alphabet.Length)
        {
            letters.Push(Alphabet[(index - 1) % Alphabet.Length]);
        }

        return new string([.. letters]);
    }

    /// <summary>The letter a plan gives next: the one after the furthest of those it has used, so that none comes back.</summary>
    public static string Next(IEnumerable<string> used) => At(used.Select(Index).DefaultIfEmpty(0).Max() + 1);
}

/// <summary>An address as a text writes it: where it stands there, and the address it means, in full.</summary>
public readonly record struct Mention(int Start, int Length, string Address);

/// <summary>What is and is not an address. Nothing here knows what any kind is, but that a plan has steps.</summary>
public static partial class Addresses
{
    // Not inside a longer word, a path, a branch or a file name: nothing that joins words stands before or after.
    // The prefix may be left out of a task's and a plan's address only, since PR-12 is how a pull request is written.
    [GeneratedRegex(@"(?<![\p{L}\p{Nd}_\-/\\#]|[\p{L}\p{Nd}_]\.)(?:(?<prefix>[A-Z0-9]{3})-(?:TK|PL|PR)|TK|PL)-[0-9]+(?:[a-z][a-z0-9]*(?:\.[1-9][0-9]?)?)?(?![\p{L}\p{Nd}_\-/\\]|\.[\p{L}\p{Nd}_])")]
    private static partial Regex Written();

    /// <summary>
    /// The addresses of tasks, plans, plan steps and proposals that a text mentions, in the repository whose prefix
    /// is given. A short form, <c>PL-34d</c> or <c>TK-7</c>, means that repository's. Another repository's address
    /// is not found, nor is one inside a URL.
    /// </summary>
    public static IReadOnlyList<Mention> In(string text, string prefix)
    {
        List<Mention>? found = null;
        foreach (Match match in Written().Matches(text))
        {
            var given = match.Groups["prefix"];
            if (given.Success && given.Value != prefix)
            {
                continue;
            }

            var from = match.Index;
            while (from > 0 && !char.IsWhiteSpace(text[from - 1]))
            {
                from--;
            }

            if (!text.AsSpan(from, match.Index - from).Contains("://", StringComparison.Ordinal)
                && ParseAfter(given.Success ? match.Value : $"{prefix}-{match.Value}") is { } read)
            {
                (found ??= []).Add(new Mention(match.Index, match.Length, read.ToString()));
            }
        }

        return found ?? (IReadOnlyList<Mention>)[];
    }

    /// <summary>The kind of a request made to salon.</summary>
    public const string Task = "TK";

    /// <summary>The kind of a plan.</summary>
    public const string Plan = "PL";
    public const string Concept = "CN";

    /// <summary>The kind of a Desk's proposal.</summary>
    public const string Proposal = "PR";

    /// <summary>The kind of a follow-up record.</summary>
    public const string FollowUp = "FU";

    public const int PrefixLength = 3;
    public const int KindLength = 2;

    /// <summary>Three capital letters or digits.</summary>
    public static bool IsPrefix(string? text) => text is { Length: PrefixLength } && text.All(c => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9'));

    /// <summary>Two capital letters.</summary>
    public static bool IsKind(string? text) => text is { Length: KindLength } && text.All(c => c is >= 'A' and <= 'Z');

    /// <summary>
    /// Reads an address. One written with leading zeroes is read as the same address. Null for anything else,
    /// a number of nought among it.
    /// </summary>
    public static Address? Parse(string? text)
    {
        if (text?.Split('-') is not [var prefix, var kind, var digits] || !IsPrefix(prefix) || !IsKind(kind)
            || digits.Length is 0 or > 18 || !digits.All(char.IsAsciiDigit)
            || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
        {
            return null;
        }

        return new Address(prefix, kind, number);
    }

    /// <summary>Reads a step of a plan, <c>SAL-PL-1a</c>, written in either case. Null for anything else.</summary>
    public static StepAddress? ParseStep(string? text) => ParseAfter(text) is { Letter: not null, Thing.Kind: Plan } read ? read.Step : null;

    /// <summary>
    /// Reads what something may come after, written in either case: an address, or a plan's address with a
    /// step's letter after its number's digits. Null for anything else, a letter after what is not a plan among it.
    /// </summary>
    public static After? ParseAfter(string? text)
    {
        if (text?.Split('-') is not [var prefix, var kind, var rest])
        {
            return null;
        }

        var digits = 0;
        while (digits < rest.Length && char.IsAsciiDigit(rest[digits]))
        {
            digits++;
        }

        if (Parse($"{prefix}-{kind}-{rest[..digits]}".ToUpperInvariant()) is not { } thing)
        {
            return null;
        }

        if (digits == rest.Length)
        {
            return new After(thing, null);
        }

        var letter = rest[digits..].ToLowerInvariant();
        return thing.Kind == Plan && StepLetters.IsStepOrPart(letter) ? new After(thing, letter) : null;
    }

    /// <summary>
    /// What the subject of a commit of salon's names: the first task, plan or step of a plan in the bracket that
    /// follows <c>salon: </c>. Null where it names none, and for a subject that does not begin so.
    /// </summary>
    public static After? InSubject(string subject)
    {
        const string Start = "salon: [";
        if (!subject.StartsWith(Start, StringComparison.Ordinal) || subject.IndexOf(']', Start.Length) is var end && end < 0)
        {
            return null;
        }

        return subject[Start.Length..end].Split(' ').Select(ParseAfter).FirstOrDefault(read => read is { Thing.Kind: Task or Plan });
    }

    /// <summary>
    /// The prefix of a project: the one its settings give, or else the first three letters and digits of the
    /// name it goes by, in capitals, filled out with X where the name is shorter.
    /// </summary>
    public static string PrefixFor(string? configured, string name)
    {
        if (IsPrefix(configured))
        {
            return configured!;
        }

        var letters = new string([.. name.ToUpperInvariant().Where(c => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9')).Take(PrefixLength)]);
        return letters.PadRight(PrefixLength, 'X');
    }
}
