using System.Text;
using System.Text.RegularExpressions;

namespace Salon.UI.Tests;

public partial class StyleVariableTests
{
    private const string Guide = "docs/salon/styles/visual.md, \"Choose a variable, never write a value\"";
    private const string OlderList = "tests/Salon.UI.Tests/older-styles.txt";

    private static readonly string Css = CommentPattern().Replace(Sources.Wwwroot("salon.css"), "");

    // Variables are given their values in :root, so only what stands outside it is held to them.
    private static readonly List<Declaration> Declarations = Read(RootPattern().Replace(Css, ""));

    // The first :root is the light scheme, which gives every variable.
    private static readonly List<(string Name, string Value)> Variables =
        [.. Regex.Matches(RootPattern().Match(Css).Value, @"(--[\w-]+)\s*:\s*([^;]+);").Select(m => (m.Groups[1].Value, m.Groups[2].Value.Trim()))];

    private static readonly Kind[] Kinds =
    [
        new("size", "^font-size$", v => IsOfVariables(v, "size")),
        new("weight", "^font-weight$", v => IsOfVariables(v, "weight")),
        new("leading", "^line-height$", v => IsOfVariables(v, "leading")),
        new("tracking", "^letter-spacing$", v => IsOfVariables(v, "tracking")),
        new("space", "^(?:margin|padding)(?:-[a-z]+)*$|^(?:row-|column-)?gap$", v => IsOfVariables(v, "space")),
        new("corner", "^border(?:-[a-z]+)*-radius$", v => IsOfVariables(v, "corner")),
        new("shadow", "^box-shadow$", v => v == "none" || Regex.IsMatch(v, @"^var\(--shadow-[a-z]+\)$") || RingPattern().IsMatch(v)),
        new("family", "^font-family$", v => v is "inherit" or "var(--sans)" or "var(--mono)"),
        new("font", "^font$", v => v == "inherit"),
        new("colour", ".", v => !ColourLiteralPattern().IsMatch(v)),
        new("colour", "^(?:color|fill|stroke|(?:background|border|outline|text-decoration|caret|accent|column-rule)(?:-[a-z]+)*|text-shadow)$", v => !ColourNamePattern().IsMatch(Regex.Replace(v, @"var\([^)]*\)", ""))),
    ];

    private sealed record Declaration(string Selector, string Property, string Value)
    {
        public override string ToString() => $"{Selector} {{ {Property}: {Value} }}";
    }

    private sealed record Kind(string Name, string Property, Func<string, bool> Allows);

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@":root\s*\{[^}]*\}")]
    private static partial Regex RootPattern();

    [GeneratedRegex(@"([^{};]+)\{([^{}]*)\}")]
    private static partial Regex RulePattern();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(")]
    private static partial Regex ColourLiteralPattern();

    [GeneratedRegex(@"\b(?:black|white|silver|gr[ae]y|red|maroon|yellow|olive|lime|green|aqua|cyan|teal|blue|navy|fuchsia|magenta|purple|orange|pink|brown|gold|indigo|violet|crimson|tomato|(?:dark|light|medium|pale|deep|hot)[a-z]+)\b")]
    private static partial Regex ColourNamePattern();

    [GeneratedRegex(@"^(?:inset )?0 0 0 \d+px var\(--[\w-]+\)(?:, (?:inset )?0 0 0 \d+px var\(--[\w-]+\))*$")]
    private static partial Regex RingPattern();

    [Fact]
    public void A_rule_names_a_variable_and_writes_no_value_of_its_own()
    {
        var older = Older().ToHashSet();
        var broken = Breaches().Where(b => !older.Contains(b.Declaration.ToString())).ToList();
        if (broken.Count == 0)
        {
            return;
        }

        var said = new StringBuilder("salon.css writes a value where it must name a variable. To fix each line below, replace the value with the nearest variable listed under it.\n");
        foreach (var group in broken.GroupBy(b => b.Kind.Name))
        {
            said.Append('\n');
            foreach (var (declaration, _) in group)
            {
                said.Append($"  {declaration}\n");
            }

            said.Append($"    {Choices(group.Key)}\n");
        }

        said.Append($"\nDo not add the line to {OlderList}: that list is of older rules and only gets shorter. If a rule on it was edited or renamed, give it variables now.");
        said.Append($"\nThe rule: {Guide}.");
        Assert.Fail(said.ToString());
    }

    [Fact]
    public void The_list_of_older_rules_holds_none_that_is_mended()
    {
        var breaches = Breaches().Select(b => b.Declaration.ToString()).ToHashSet();
        var mended = Older().Where(line => !breaches.Contains(line)).ToList();

        Assert.True(mended.Count == 0, $"These rules of salon.css no longer write a value of their own. To fix this, delete these lines from {OlderList}:\n  {string.Join("\n  ", mended)}");
    }

    [Fact]
    public void Every_variable_a_rule_uses_is_given_a_value()
    {
        var given = Regex.Matches(Css, @"(--[\w-]+)\s*:").Select(m => m.Groups[1].Value).ToHashSet();
        var unknown = Declarations
            .Where(d => Regex.Matches(d.Value, @"var\((--[\w-]+)").Any(m => !given.Contains(m.Groups[1].Value)))
            .ToList();

        Assert.True(unknown.Count == 0, $"These rules of salon.css use a variable that does not exist, so the browser ignores them. To fix this, use one that :root gives:\n  {string.Join("\n  ", unknown)}\n\nThose there are: {string.Join(", ", Variables.Select(v => v.Name))}.\nThe rule: {Guide}.");
    }

    [Fact]
    public void A_style_attribute_holds_only_a_value_worked_out_at_run_time()
    {
        var offenders = Source.Files(".razor")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\sstyle=""([^""]*)""").Select(m => (File: Path.GetFileName(f), Style: m.Groups[1].Value)))
            .Where(a => a.Style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(part => !part.Contains('@')))
            .Select(a => $"{a.File}: style=\"{a.Style}\"")
            .ToList();

        Assert.True(offenders.Count == 0, $"A style attribute may hold only what is worked out at run time, such as a meter's width. To fix this, give the element a class and write its style in salon.css, with variables:\n  {string.Join("\n  ", offenders)}\nThe rule: docs/salon/styles/visual.md, rule 3.");
    }

    private static string Choices(string kind) => kind switch
    {
        "font" => "Write `font: inherit`, or set font-family, font-size and font-weight apart, each from a variable.",
        "family" => "Use var(--sans), or var(--mono) for what is typed or copied.",
        "colour" => $"Use one of: {string.Join(", ", Variables.Where(IsColour).Select(v => v.Name))}. For a tint, use color-mix on one of them.",
        "shadow" => $"Use one of: {Listed(kind)}. For a focus ring, write `0 0 0 2px` and a colour variable.",
        _ => $"Use one of: {Listed(kind)}.",
    };

    private static string Listed(string kind) =>
        string.Join(", ", Variables.Where(v => Regex.IsMatch(v.Name, $"^--{kind}(?:-|$)")).Select(v => $"var({v.Name}) = {v.Value}"));

    private static bool IsColour((string Name, string Value) variable) =>
        !variable.Name.StartsWith("--shadow", StringComparison.Ordinal) && !variable.Name.StartsWith("--layer", StringComparison.Ordinal) &&
        (ColourLiteralPattern().IsMatch(variable.Value) || variable.Value.StartsWith("color-mix", StringComparison.Ordinal) || variable.Value.StartsWith("var(--layer", StringComparison.Ordinal));

    private static IEnumerable<(Declaration Declaration, Kind Kind)> Breaches() =>
        Declarations.SelectMany(d => Kinds.Where(k => Regex.IsMatch(d.Property, k.Property) && !k.Allows(d.Value)).Take(1).Select(k => (d, k)));

    private static IEnumerable<string> Older() =>
        File.ReadLines(Path.Combine(Source.UI, "..", "..", "tests", "Salon.UI.Tests", "older-styles.txt")).Where(line => line.Length > 0);

    private static List<Declaration> Read(string css) =>
        [.. RulePattern().Matches(css).SelectMany(rule => Regex.Matches(rule.Groups[2].Value, @"(?<=^|;)\s*([\w-]+)\s*:\s*([^;]+)")
            .Select(m => new Declaration(OneLine(rule.Groups[1].Value), m.Groups[1].Value, OneLine(m.Groups[2].Value))))];

    private static string OneLine(string text) => Regex.Replace(text.Trim(), @"\s+", " ");

    private static bool IsOfVariables(string value, string kind)
    {
        // A calc may multiply, add and subtract the variables, and hold no length of its own.
        var left = Regex.Replace(value, $@"var\(--{kind}(?:-[a-z0-9]+)*\)", "");
        left = Regex.Replace(left, @"calc\(\s*(?:-?\d+(?:\.\d+)?\s*\*\s*|[-+]\s*)*\s*\)", "");
        return left.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(part => part is "0" or "auto" or "inherit");
    }
}
