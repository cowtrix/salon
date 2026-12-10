using System.Text.RegularExpressions;

namespace Salon.Core.Tests;

/// <summary>The rules of part 3 of <c>docs/salon/styles/language.md</c> that a program can check.</summary>
public partial class TextRulesTests
{
    private static readonly string[] NotYetRewritten =
    [
        "desk", "desk-assembling", "desk-assembling-checks", "desk-assembling-no-checks", "desk-conditions", "desk-conditions-checks",
        "desk-levels", "desk-notes", "desk-plan-rewrite", "desk-rights", "desk-rights-any-host", "desk-rights-hosts", "desk-rights-no-host",
        "desk-rights-search", "desk-rights-web-read", "desk-shape-loop", "desk-shape-loop-once", "desk-shape-step", "desk-shapes",
        "desk-writes", "desk-writes-nothing",
        "mend-check", "mend-conflict", "mend-landing", "mend-sent-back",
        "owner", "owner-no-tools", "owner-tool-add-budget", "owner-tool-brief", "owner-tool-mend", "owner-tool-other", "owner-tool-pass-up",
        "owner-tool-propose-change", "owner-tool-retry-task", "owner-tool-update-task", "owner-tools",
    ];

    private const string TooLong = "a sentence has at most 25 words";
    private const string Semicolon = "no semicolon";
    private const string TheUser = "say \"the person\", never \"the user\"";
    private const string Phrasal = "name a technical act by its term, not by a phrasal verb";
    private const string Inverted = "a condition begins with \"if\", \"where\" or \"when\"";
    private const string StepByLetter = "name a plan's step by its full address";

    [Fact]
    public void Salons_templates_keep_the_rules_for_agents_texts()
    {
        var broken = Texts.Names.Except(NotYetRewritten, StringComparer.Ordinal)
            .SelectMany(name => Broken(Texts.Template(name)).Select(b => $"{name}.md: {b.Rule}: {b.Sentence}"))
            .ToList();

        Assert.True(broken.Count == 0, string.Join('\n', broken));
    }

    [Theory]
    [InlineData("One two three four five six seven eight nine ten one two three four five six seven eight nine ten one two three four five six.", TooLong)]
    [InlineData("Read the plan; change it.", Semicolon)]
    [InlineData("Ask the user.", TheUser)]
    [InlineData("It is a user's choice.", TheUser)]
    [InlineData("Salon takes in the branch.", Phrasal)]
    [InlineData("The work went up.", Phrasal)]
    [InlineData("Done. Were no gate reached, stop.", Inverted)]
    [InlineData("- Had the branch no commit, stop.", Inverted)]
    [InlineData("**Should it fail**, stop.", Inverted)]
    [InlineData("Read step f of SAL-PL-5.", StepByLetter)]
    [InlineData("Read step f of `SAL-PL-5`.", StepByLetter)]
    public void A_sentence_that_breaks_a_rule_is_found(string template, string rule) =>
        Assert.Equal(rule, Assert.Single(Broken(template)).Rule);

    [Theory]
    // 25 words: a code span, a placeholder and an address are one each.
    [InlineData("`a b; the user. c` {{files}} SAL-PL-5f1a four five six seven eight nine ten one two three four five six seven eight nine ten one two three four five.")]
    [InlineData("## One two three four five six seven eight nine ten one two three\n- one two three four five six seven eight nine ten one two three\n- one two three four five six seven eight nine ten one two three")]
    public void What_keeps_the_rules_passes(string template) => Assert.Empty(Broken(template));

    /// <summary>Each rule a template breaks, with the sentence that breaks it. A heading and a list item end their sentence.</summary>
    private static IEnumerable<(string Rule, string Sentence)> Broken(string template)
    {
        var spans = new List<string>();
        var text = CodeSpan().Replace(template, m =>
        {
            spans.Add(m.Value);
            return $"`{spans.Count - 1}`";
        });

        var blocks = new List<string>();
        var open = false;
        foreach (var line in text.Split('\n'))
        {
            var heading = line.StartsWith('#');
            if (line.Trim().Length > 0)
            {
                if (open && !heading && !ListItem().IsMatch(line))
                {
                    blocks[^1] += " " + line.Trim();
                }
                else
                {
                    blocks.Add(ListItem().Replace(line.TrimStart('#'), "").Trim());
                }
            }

            open = line.Trim().Length > 0 && !heading;
        }

        foreach (var sentence in blocks.SelectMany(b => SentenceEnd().Split(b)).Where(s => s.Length > 0))
        {
            var rules = new (bool Broken, string Rule)[]
            {
                (sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit)) > 25, TooLong),
                (sentence.Contains(';', StringComparison.Ordinal), Semicolon),
                (User().IsMatch(sentence), TheUser),
                (PhrasalVerb().IsMatch(sentence), Phrasal),
                (InvertedCondition().IsMatch(sentence), Inverted),
                (LetteredStep().IsMatch(sentence), StepByLetter),
            };
            var written = Numbered().Replace(sentence, m => spans[int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)]);
            foreach (var (_, rule) in rules.Where(r => r.Broken))
            {
                yield return (rule, written);
            }
        }
    }

    [GeneratedRegex("`[^`]*`")]
    private static partial Regex CodeSpan();

    [GeneratedRegex(@"`(\d+)`")]
    private static partial Regex Numbered();

    [GeneratedRegex(@"^\s*([-*]|\d+\.)\s+")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"(?<=[.!?][""')*]*)\s+")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\b(the|a)\s+users?\b", RegexOptions.IgnoreCase)]
    private static partial Regex User();

    [GeneratedRegex(@"\b((take|takes|taking|took|taken)\s+in|(go|goes|going|went|gone)\s+up)\b", RegexOptions.IgnoreCase)]
    private static partial Regex PhrasalVerb();

    [GeneratedRegex(@"^[""'(*]*(Had|Were|Should)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InvertedCondition();

    [GeneratedRegex(@"\b[Ss]teps?\s+[a-z](\d+[a-z]?)*(\.\d+)?\s+of\s+(plan\s+)?(`\d+`|\{\{\w+\}\}|[A-Z][A-Z0-9]*-PL-\d+)")]
    private static partial Regex LetteredStep();
}
