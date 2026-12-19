using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;

namespace Salon.Core;

public enum DeclarationKind
{
    Plugin,
    Profile,
}

/// <param name="File">The trial's file, or <see cref="Builtin"/> for the shipped root. Never a position in the file.</param>
public sealed record DeclarationSource(string File, DeclarationKind Kind, string Id)
{
    public const string Builtin = "builtin:default";
}

/// <summary>The model a plugin chooses for one review step.</summary>
public sealed record ReviewChoice(string Step, string Model);

/// <param name="Requires">Plugin ids, in ordinal order.</param>
public sealed record PluginDeclaration(string Id, string Revision, ValueList<string> Requires, ReviewChoice Review, DeclarationSource Source)
{
    public string Digest => Declarations.Digest(Canonical());

    /// <summary>The declaration's own fields as compact UTF-8 JSON with sorted keys, which <see cref="Digest"/> covers.</summary>
    public byte[] Canonical() => Declarations.Write(writer =>
    {
        writer.WriteString("id", Id);
        Declarations.WriteIds(writer, "requires", Requires);
        writer.WriteStartObject("review");
        writer.WriteString("model", Review.Model);
        writer.WriteString("step", Review.Step);
        writer.WriteEndObject();
        writer.WriteString("revision", Revision);
    });
}

/// <param name="Parent">Null only for <see cref="Default"/>.</param>
/// <param name="Enable">Plugin ids, in ordinal order.</param>
/// <param name="Revision">The document's version for a trial profile; no field of the declaration, so no part of its digest.</param>
public sealed record ProfileDeclaration(string Id, string? Parent, ValueList<string> Enable, string Revision, DeclarationSource Source)
{
    public const string DefaultId = "default";

    /// <summary>The shipped root, which enables nothing.</summary>
    public static ProfileDeclaration Default { get; } =
        new(DefaultId, null, new([]), "1", new(DeclarationSource.Builtin, DeclarationKind.Profile, DefaultId));

    public string Digest => Declarations.Digest(Canonical());

    /// <inheritdoc cref="PluginDeclaration.Canonical"/>
    public byte[] Canonical() => Declarations.Write(writer =>
    {
        Declarations.WriteIds(writer, "enable", Enable);
        writer.WriteString("id", Id);
        writer.WriteString("parent", Parent);
    });
}

file static class Declarations
{
    public static byte[] Write(Action<Utf8JsonWriter> fields)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            fields(writer);
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    public static void WriteIds(Utf8JsonWriter writer, string name, IEnumerable<string> ids)
    {
        writer.WriteStartArray(name);
        foreach (var id in ids.Order(StringComparer.Ordinal))
        {
            writer.WriteStringValue(id);
        }

        writer.WriteEndArray();
    }

    public static string Digest(byte[] canonical) => Convert.ToHexStringLower(SHA256.HashData(canonical));
}
