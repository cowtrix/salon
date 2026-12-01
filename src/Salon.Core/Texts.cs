using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>A template and the values given for it do not match, or there is no such template.</summary>
public sealed class TextException(string message) : Exception(message);

/// <summary>
/// The Markdown templates built into an assembly as resources, each named by its file's name without <c>.md</c>.
/// A value is written <c>{{name}}</c> in a template. A file's last line break is not part of its text.
/// </summary>
public sealed partial class TextLibrary
{
    private readonly Dictionary<string, string> _templates;

    /// <param name="prefix">What the resources' names begin with, before the file's name.</param>
    public TextLibrary(System.Reflection.Assembly assembly, string prefix)
    {
        _templates = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".md", StringComparison.Ordinal))
            .ToDictionary(n => n[prefix.Length..^".md".Length], n => Read(assembly, n), StringComparer.Ordinal);
    }

    public IReadOnlyList<string> Names => [.. _templates.Keys.Order(StringComparer.Ordinal)];

    public string Template(string name) =>
        _templates.TryGetValue(name, out var text) ? text
        : throw new TextException($"There is no template '{name}'. There are: {string.Join(", ", Names)}.");

    public string Fill(string name, IReadOnlyDictionary<string, string> values) => Fill(name, Template(name), values);

    /// <summary>The names of the values a template takes, each once, in the order first written.</summary>
    public static IReadOnlyList<string> Placeholders(string name, string template)
    {
        var rest = Placeholder().Replace(template, "");
        if (Unplaced().Match(rest) is { Success: true } stray)
        {
            var near = rest.Substring(Math.Max(0, stray.Index - 10), Math.Min(rest.Length, stray.Index + 12) - Math.Max(0, stray.Index - 10));
            throw new TextException($"The template '{name}' has braces that are not a placeholder, near '{near}': one is written {{{{name}}}}, a letter and then letters or digits.");
        }

        return [.. Placeholder().Matches(template).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal)];
    }

    /// <summary>The template with each placeholder given its value. A value is put in as it is, and not read for placeholders.</summary>
    public static string Fill(string name, string template, IReadOnlyDictionary<string, string> values)
    {
        var wanted = Placeholders(name, template);
        var missing = wanted.Where(p => !values.TryGetValue(p, out var v) || v is null).ToList();
        if (missing.Count > 0)
        {
            throw new TextException($"The template '{name}' was given no value for {string.Join(", ", missing)}.");
        }

        var unused = values.Keys.Where(k => !wanted.Contains(k, StringComparer.Ordinal)).Order(StringComparer.Ordinal).ToList();
        if (unused.Count > 0)
        {
            throw new TextException($"The template '{name}' has no placeholder for {string.Join(", ", unused)}.");
        }

        return Placeholder().Replace(template, m => values[m.Groups[1].Value]);
    }

    internal static string Normalise(string text)
    {
        text = text.TrimStart('﻿').Replace("\r\n", "\n", StringComparison.Ordinal);
        return text.EndsWith('\n') ? text[..^1] : text;
    }

    private static string Read(System.Reflection.Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return Normalise(Encoding.UTF8.GetString(bytes.ToArray()));
    }

    [GeneratedRegex(@"\{\{([A-Za-z][A-Za-z0-9]*)\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\{\{|\}\}")]
    private static partial Regex Unplaced();
}

/// <summary>Salon's own templates, the <c>.md</c> files of <c>Salon.Core/Texts/</c>.</summary>
public static class Texts
{
    private static readonly TextLibrary Library = new(typeof(Texts).Assembly, "Salon.Core.Texts.");

    public static IReadOnlyList<string> Names => Library.Names;

    public static string Template(string name) => Library.Template(name);

    public static string Fill(string name, IReadOnlyDictionary<string, string> values) => Library.Fill(name, values);
}
