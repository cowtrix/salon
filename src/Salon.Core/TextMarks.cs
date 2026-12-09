using System.Security.Cryptography;
using System.Text;

namespace Salon.Core;

/// <summary>Short names for a text, by which two things are told to have been given by the same one.</summary>
public static class TextMarks
{
    /// <summary>The mark of the templates built into this assembly, those of <see cref="Texts"/>.</summary>
    public static string OfBuiltInTemplates { get; } = OfTemplates(Texts.Names.Select(name => KeyValuePair.Create(name, Texts.Template(name))));

    /// <summary>A shortened SHA-256. Line endings are made alike first, since a checkout may change them.</summary>
    public static string Of(string text) => OfAsWritten(text.ReplaceLineEndings("\n"));

    /// <summary>The mark of a text with its line endings as they are, for marks that were recorded so.</summary>
    public static string OfAsWritten(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];

    /// <summary>The mark of a role's instructions, <see cref="Step.Role"/>, as a prompt holds them.</summary>
    public static string OfRole(string role) => Of(role.Trim());

    /// <summary>The mark of a set of templates, each with its name. The order they are given in does not count.</summary>
    public static string OfTemplates(IEnumerable<KeyValuePair<string, string>> templates) =>
        Of(string.Concat(templates.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => $"{t.Key} {Of(t.Value)}\n")));
}
