using System.Globalization;
using System.Text.RegularExpressions;

namespace Salon.UI.Tests;

public partial class LayerTests
{
    private const string Dark = "@media (prefers-color-scheme: dark)";
    private const string Raised = ".bar-panel, .skins ul, .plane-key";

    private static readonly List<(string Selector, string Body)> Rules = Split(CommentPattern().Replace(Sources.Wwwroot("salon.css"), ""));

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexPattern();

    private static List<(string Selector, string Body)> Split(string css)
    {
        var rules = new List<(string, string)>();
        var depth = 0;
        var start = 0;
        var open = -1;
        for (var i = 0; i < css.Length; i++)
        {
            if (css[i] == '{')
            {
                if (depth++ == 0)
                {
                    open = i;
                }
            }
            else if (css[i] == '}' && --depth == 0)
            {
                rules.Add((Regex.Replace(css[start..open].Trim(), @"\s+", " "), css[(open + 1)..i]));
                start = i + 1;
            }
        }

        return rules;
    }

    private static string Body(string selector, string declaring = "") => Rules.Single(r => r.Selector == selector && r.Body.Contains(declaring, StringComparison.Ordinal)).Body;

    private static string Declared(string block, string name)
    {
        var match = Regex.Matches(block, @"(?<![\w-])" + Regex.Escape(name) + @"\s*:\s*([^;]+);").SingleOrDefault();
        Assert.True(match is not null, $"{name} is not declared exactly once");
        return match.Groups[1].Value.Trim();
    }

    private static double Luminance(string hex)
    {
        Assert.Matches(HexPattern(), hex);
        double Channel(int at)
        {
            var c = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    private static string DarkRoot()
    {
        var block = Body(Dark);
        var rule = Split(block).Single(r => r.Selector == ":root");
        return rule.Body;
    }

    [Fact]
    public void Layers_one_to_three_are_hex_colours_in_each_scheme_and_layer_zero_is_the_plane()
    {
        var light = Body(":root");
        var dark = DarkRoot();

        Assert.Equal("var(--plane)", Declared(light, "--layer-0"));
        Assert.DoesNotContain("--layer-0", dark);
        foreach (var name in new[] { "--layer-1", "--layer-2", "--layer-3" })
        {
            Assert.Matches(HexPattern(), Declared(light, name));
            Assert.Matches(HexPattern(), Declared(dark, name));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Each_layer_is_lighter_than_the_one_under_it(bool dark)
    {
        var block = dark ? DarkRoot() : Body(":root");
        var plane = Declared(dark ? DarkRoot() : Body(":root"), "--plane");

        var steps = new[] { plane, Declared(block, "--layer-1"), Declared(block, "--layer-2"), Declared(block, "--layer-3") }.Select(Luminance).ToList();

        Assert.True(steps[0] < steps[1] && steps[1] < steps[2] && steps[2] < steps[3], string.Join(" < ", steps));
    }

    [Fact]
    public void The_frame_and_the_page_ground_are_layers_and_the_dark_scheme_leaves_them_alone()
    {
        Assert.Equal("var(--layer-1)", Declared(Body(":root"), "--panel"));
        Assert.Equal("var(--layer-0)", Declared(Body(":root"), "--bg"));
        Assert.DoesNotContain("--panel", Body(Dark));
        Assert.DoesNotContain("--bg", Body(Dark));
    }

    [Fact]
    public void Raised_things_and_dialogs_read_one_layer_higher_and_derive_their_soft_and_line_colours()
    {
        var raised = Body(Raised);
        Assert.Equal("var(--layer-2)", Declared(raised, "--panel"));
        Assert.Equal("var(--layer-1)", Declared(raised, "--bg"));

        var modal = Body(".modal", "--panel:");
        Assert.Equal("var(--layer-3)", Declared(modal, "--panel"));
        Assert.Equal("var(--layer-2)", Declared(modal, "--bg"));

        var all = Body($"{Raised}, .modal");
        Assert.Matches(@"^color-mix\(in srgb, var\(--panel\) \d+%, var\(--text\)\)$", Declared(all, "--soft"));
        Assert.Matches(@"^color-mix\(in srgb, var\(--panel\) \d+%, var\(--text\)\)$", Declared(all, "--line"));
    }

    [Fact]
    public void The_body_paints_layer_zero()
    {
        Assert.Equal("var(--layer-0)", Declared(Body("body"), "background"));
    }

    [Fact]
    public void No_rule_but_the_definitions_and_the_body_names_a_layer()
    {
        string[] allowed = [":root", Dark, "body", Raised, ".modal"];

        var offenders = Rules.Where(r => !allowed.Contains(r.Selector) && r.Body.Contains("--layer-", StringComparison.Ordinal)).Select(r => r.Selector);

        Assert.Empty(offenders);
        Assert.DoesNotContain("--layer-", string.Concat(Split(Body(Dark)).Where(r => r.Selector != ":root").Select(r => r.Body)));
    }

    [Fact]
    public void Soft_and_line_are_never_a_fixed_colour()
    {
        var fixedColour = Rules.Concat(Split(Body(Dark))).SelectMany(r => Regex.Matches(r.Body, @"(?<![\w-])--(soft|line)\s*:\s*[^;]*#[0-9a-fA-F]{3,8}")).Select(m => m.Value);

        Assert.Empty(fixedColour);
    }
}
