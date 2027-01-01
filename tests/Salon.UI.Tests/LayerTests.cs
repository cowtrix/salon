using System.Globalization;
using System.Text.RegularExpressions;

namespace Salon.UI.Tests;

public partial class LayerTests
{
    private const string Dark = "@media (prefers-color-scheme: dark)";
    // The contrasts here are worked out from the layers, so they hold only while each surface paints the layer read for it.
    private const string Raised = ".bar-panel, .machine-panel, .skins ul, .plane-key";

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
    public void Each_layer_is_lighter_than_the_one_under_it_and_can_be_told_from_it(bool dark)
    {
        var layers = Scheme(dark).Layers.Select(Luminance).ToList();

        for (var i = 1; i < layers.Count; i++)
        {
            Assert.True(layers[i] > layers[i - 1], string.Join(" < ", layers));
            Assert.True(Contrast(layers[i], layers[i - 1]) >= 1.08, $"layer {i} on layer {i - 1}: {Contrast(layers[i], layers[i - 1]):0.000}");
        }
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
    public void Raised_things_and_dialogs_read_one_layer_higher()
    {
        var raised = Body(Raised);
        Assert.Equal("var(--layer-2)", Declared(raised, "--panel"));
        Assert.Equal("var(--layer-1)", Declared(raised, "--bg"));

        var modal = Body(".modal", "--panel:");
        Assert.Equal("var(--layer-3)", Declared(modal, "--panel"));
        Assert.Equal("var(--layer-2)", Declared(modal, "--bg"));
    }

    [Fact]
    public void Nothing_else_sets_the_surface_or_the_well()
    {
        var setters = Rules.Concat(Split(Body(Dark)))
            .Where(r => Regex.IsMatch(r.Body, @"(?<![\w-])--(panel|bg)\s*:"))
            .Select(r => r.Selector);

        Assert.Equal([":root", Raised, ".modal"], setters);
    }

    [Fact]
    public void Soft_and_line_are_washes_of_the_text_colour_set_once()
    {
        var root = Body(":root");
        Assert.Matches(@"^color-mix\(in srgb, var\(--text\) \d+%, transparent\)$", Declared(root, "--soft"));
        Assert.Matches(@"^color-mix\(in srgb, var\(--text\) \d+%, transparent\)$", Declared(root, "--line"));

        var setters = Rules.Concat(Split(Body(Dark)))
            .Where(r => Regex.IsMatch(r.Body, @"(?<![\w-])--(soft|line)\s*:"))
            .Select(r => r.Selector);
        Assert.Equal([":root"], setters);
    }

    [Theory]
    [InlineData(".top")]
    [InlineData(".side")]
    [InlineData(".column")]
    [InlineData(".panel")]
    [InlineData(".task-list")]
    [InlineData(".bar-panel")]
    [InlineData(".machine-panel")]
    [InlineData(".skins ul")]
    [InlineData(".modal")]
    [InlineData(".plane-key")]
    public void A_surface_paints_the_colour_of_its_layer(string selector)
    {
        Assert.Equal("var(--panel)", Declared(Body(selector, "background:"), "background"));
    }

    private static double Contrast(double a, double b) => (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

    private static double Washed(string surface, string text, double share)
    {
        double Channel(int at)
        {
            var over = int.Parse(text.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var under = int.Parse(surface.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var c = ((over * share) + (under * (1 - share))) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }

    private static (string Root, string[] Layers) Scheme(bool dark)
    {
        var light = Body(":root");
        var block = dark ? DarkRoot() : light;
        return (block, [Declared(block, "--plane"), Declared(block, "--layer-1"), Declared(block, "--layer-2"), Declared(block, "--layer-3")]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Muted_text_can_be_read_on_every_layer_and_on_its_hover(bool dark)
    {
        var (root, layers) = Scheme(dark);
        var share = double.Parse(Regex.Match(Declared(Body(":root"), "--soft"), @"(\d+)%").Groups[1].Value, CultureInfo.InvariantCulture) / 100;
        var muted = Luminance(Declared(root, "--muted"));
        var text = Declared(root, "--text");

        foreach (var layer in layers)
        {
            Assert.True(Contrast(muted, Luminance(layer)) >= 4.5, $"muted on {layer}");
            Assert.True(Contrast(muted, Washed(layer, text, share)) >= 4.5, $"muted on the hover of {layer}: {Contrast(muted, Washed(layer, text, share)):0.00}");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_state_colour_can_be_read_on_every_layer(bool dark)
    {
        var (root, layers) = Scheme(dark);

        foreach (var name in new[] { "--accent", "--waiting", "--running", "--awaiting", "--passed", "--failed", "--escalated", "--paused" })
        {
            foreach (var layer in layers)
            {
                var contrast = Contrast(Luminance(Declared(root, name)), Luminance(layer));
                Assert.True(contrast >= 4.5, $"{name} on {layer}: {contrast:0.00}");
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Text_on_a_filled_state_colour_can_be_read(bool dark)
    {
        var (root, _) = Scheme(dark);
        Assert.Equal("var(--on-state)", Declared(Body(".count.waiting-on-you"), "color"));

        var contrast = Contrast(Luminance(Declared(root, "--on-state")), Luminance(Declared(root, "--awaiting")));
        Assert.True(contrast >= 4.5, $"--on-state on --awaiting: {contrast:0.00}");
    }

    [Fact]
    public void The_initial_on_a_repository_icon_can_be_read_on_every_hue_it_can_be_given()
    {
        var style = Regex.Match(Sources.Component("RepositoryBadge.razor"), @"hsl\(@Hue (\d+)% (\d+)%\)");
        Assert.True(style.Success);
        var saturation = double.Parse(style.Groups[1].Value, CultureInfo.InvariantCulture) / 100;
        var lightness = double.Parse(style.Groups[2].Value, CultureInfo.InvariantCulture) / 100;
        Assert.Equal("var(--on-hue)", Declared(Body(".repo-icon"), "color"));
        var ink = Declared(Body(":root"), "--on-hue");
        Assert.Matches(HexPattern(), ink);

        for (var hue = 0; hue < 360; hue++)
        {
            var contrast = Contrast(Luminance(ink), Luminance(HslToHex(hue, saturation, lightness)));
            Assert.True(contrast >= 4.5, $"hue {hue}: {contrast:0.00}");
        }
    }

    private static string HslToHex(int hue, double saturation, double lightness)
    {
        var chroma = (1 - Math.Abs((2 * lightness) - 1)) * saturation;
        double Channel(int offset)
        {
            var k = (offset + (hue / 30.0)) % 12;
            var value = lightness - (chroma / 2 * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)));
            return Math.Round(value * 255);
        }

        return $"#{(int)Channel(0):x2}{(int)Channel(8):x2}{(int)Channel(4):x2}";
    }

    [Fact]
    public void The_body_paints_layer_zero()
    {
        Assert.Equal("var(--layer-0)", Declared(Body("body"), "background"));
    }

    [Fact]
    public void A_plane_icon_is_filled_with_the_text_colour_and_not_stroked()
    {
        // The general .icon rule sets fill: none and a stroke, which leaves a text emoji with no fill; some browsers then draw no emoji.
        var mark = Body(".mark .icon");
        Assert.Equal("var(--text)", Declared(mark, "fill"));
        Assert.Equal("none", Declared(mark, "stroke"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_badge_can_be_read_on_its_own_tint_on_every_layer(bool dark)
    {
        var (root, layers) = Scheme(dark);
        var badge = Body(".badge");
        var ink = Regex.Match(Declared(badge, "color"), @"^color-mix\(in srgb, var\(--status\) (\d+)%, var\(--text\)\)$");
        var tint = Regex.Match(Declared(badge, "background"), @"^color-mix\(in srgb, var\(--status\) (\d+)%, transparent\)$");
        Assert.True(ink.Success && tint.Success);
        var text = Declared(root, "--text");

        foreach (var name in new[] { "--muted", "--waiting", "--running", "--awaiting", "--passed", "--failed", "--escalated", "--paused" })
        {
            var status = Declared(root, name);
            foreach (var layer in layers)
            {
                var contrast = Contrast(Washed(text, status, Share(ink)), Washed(layer, status, Share(tint)));
                Assert.True(contrast >= 4.5, $"{name} badge on {layer}: {contrast:0.00}");
            }
        }

        static double Share(Match match) => double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / 100;
    }

    [Fact]
    public void No_rule_but_the_definitions_and_the_body_names_a_layer()
    {
        string[] allowed = [":root", Dark, "body", Raised];

        var offenders = Rules
            .Where(r => !allowed.Contains(r.Selector) && !(r.Selector == ".modal" && r.Body.Contains("--panel:", StringComparison.Ordinal)))
            .Where(r => r.Body.Contains("--layer-", StringComparison.Ordinal))
            .Select(r => r.Selector);

        Assert.Empty(offenders);
        Assert.DoesNotContain("--layer-", string.Concat(Split(Body(Dark)).Where(r => r.Selector != ":root").Select(r => r.Body)));
    }
}
