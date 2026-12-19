using System.Text.Json;
using System.Text.Unicode;

namespace Salon.Core;

/// <summary>Why a trial document was not read. It quotes nothing from the document but ids that passed the pattern.</summary>
/// <param name="Path">The JSON path of the fault; null where the file as a whole is at fault.</param>
public sealed record TrialDiagnostic(string File, string? Path, string Problem)
{
    public override string ToString() => Path is null ? $"{File}: {Problem}" : $"{File}: {Path}: {Problem}";
}

/// <summary>Either the document or the diagnostic; never both.</summary>
public sealed record TrialReading(TrialDocument? Document, TrialDiagnostic? Diagnostic);

/// <summary>
/// The declarations of one trial, each list in ordinal order by id. They are valid each by itself; a reference
/// may name an id the document does not declare.
/// </summary>
public sealed record TrialDocument(ValueList<PluginDeclaration> Plugins, ValueList<ProfileDeclaration> Profiles)
{
    private const int Version = 1;

    private static readonly string[] RootFields = ["version", "plugins", "profiles"];
    private static readonly string[] PluginFields = ["id", "revision", "requires", "review"];
    private static readonly string[] ReviewFields = ["step", "model"];
    private static readonly string[] ProfileFields = ["id", "parent", "enable"];
    private static readonly HashSet<string> KnownFields = [.. RootFields, .. PluginFields, .. ReviewFields, .. ProfileFields];

    /// <param name="utf8">The file's bytes as they are; a leading byte order mark is passed over.</param>
    /// <param name="file">The name the file is reported and recorded by.</param>
    public static TrialReading Parse(ReadOnlyMemory<byte> utf8, string file)
    {
        if (utf8.Span.StartsWith("\uFEFF"u8))
        {
            utf8 = utf8[3..];
        }

        try
        {
            CheckSyntax(utf8.Span);
            using var json = JsonDocument.Parse(utf8);
            return new(Read(json.RootElement, file), null);
        }
        catch (Fault fault)
        {
            return new(null, new(file, fault.Path, fault.Message));
        }
    }

    /// <summary>
    /// JSON syntax, text that can be decoded, and keys that are unique once decoded, at every depth. Nothing after
    /// this can fail to read a string.
    /// </summary>
    private static void CheckSyntax(ReadOnlySpan<byte> utf8)
    {
        if (!Utf8.IsValid(utf8))
        {
            throw new Fault("$", "is not valid UTF-8");
        }

        var reader = new Utf8JsonReader(utf8);
        var open = new Stack<Container>();
        try
        {
            while (reader.Read())
            {
                if (reader.TokenType is JsonTokenType.EndObject or JsonTokenType.EndArray)
                {
                    open.Pop();
                    continue;
                }

                var parent = open.Count > 0 ? open.Peek() : null;
                if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    var key = Decode(ref reader, parent!.Path);
                    if (!parent.Keys!.Add(key))
                    {
                        throw new Fault(parent.Path, KnownFields.Contains(key) ? $"repeats the key '{key}'" : "repeats a key");
                    }

                    parent.Key = key;
                    continue;
                }

                // A path goes no further than the first key that is not one of the format's own, so as not to quote it.
                var path = parent is null ? "$"
                    : parent.Keys is null ? (parent.Frozen ? parent.Path : $"{parent.Path}[{parent.Index++}]")
                    : parent.Frozen || !KnownFields.Contains(parent.Key!) ? parent.Path
                    : $"{parent.Path}.{parent.Key}";
                var frozen = parent is not null && (parent.Frozen || (parent.Keys is not null && !KnownFields.Contains(parent.Key!)));
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                        open.Push(new(path, frozen, new(StringComparer.Ordinal)));
                        break;
                    case JsonTokenType.StartArray:
                        open.Push(new(path, frozen, null));
                        break;
                    case JsonTokenType.String:
                        Decode(ref reader, path);
                        break;
                }
            }
        }
        catch (JsonException e)
        {
            // The exception's message can quote the input.
            throw new Fault("$", $"is not valid JSON at line {e.LineNumber + 1}, byte {e.BytePositionInLine + 1}");
        }
    }

    private static string Decode(ref Utf8JsonReader reader, string path)
    {
        try
        {
            return reader.GetString()!;
        }
        catch (InvalidOperationException)
        {
            throw new Fault(path, "holds text that is not valid Unicode, such as an unpaired surrogate escape");
        }
    }

    private static TrialDocument Read(JsonElement root, string file)
    {
        RequireObject(root, "$");
        if (!root.TryGetProperty("version", out var version))
        {
            throw new Fault("$.version", "is required");
        }

        if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != Version)
        {
            throw new Fault("$.version", $"is not supported; only the integer {Version} is");
        }

        RequireFields(root, "$", RootFields);
        var plugins = Entries(root.GetProperty("plugins"), "$.plugins", (entry, path) => ReadPlugin(entry, path, file));
        var profiles = Entries(root.GetProperty("profiles"), "$.profiles", (entry, path) => ReadProfile(entry, path, file));

        RequireUniqueIds(plugins.Select(p => p.Id), "$.plugins");
        RequireUniqueIds(profiles.Select(p => p.Id), "$.profiles");
        var redefined = profiles.FindIndex(p => p.Id == ProfileDeclaration.DefaultId);
        if (redefined >= 0)
        {
            throw new Fault($"$.profiles[{redefined}].id", $"'{ProfileDeclaration.DefaultId}' is the shipped profile and cannot be redefined");
        }

        return new(
            new(plugins.OrderBy(p => p.Id, StringComparer.Ordinal)),
            new(profiles.OrderBy(p => p.Id, StringComparer.Ordinal)));
    }

    private static PluginDeclaration ReadPlugin(JsonElement entry, string path, string file)
    {
        RequireObject(entry, path);
        RequireFields(entry, path, PluginFields);
        var id = Id(entry.GetProperty("id"), $"{path}.id");
        var revision = Text(entry.GetProperty("revision"), $"{path}.revision");
        var requires = Ids(entry.GetProperty("requires"), $"{path}.requires");
        var review = entry.GetProperty("review");
        RequireObject(review, $"{path}.review");
        RequireFields(review, $"{path}.review", ReviewFields);
        var choice = new ReviewChoice(
            Text(review.GetProperty("step"), $"{path}.review.step"),
            Text(review.GetProperty("model"), $"{path}.review.model"));
        return new(id, revision, requires, choice, new(file, DeclarationKind.Plugin, id));
    }

    private static ProfileDeclaration ReadProfile(JsonElement entry, string path, string file)
    {
        RequireObject(entry, path);
        RequireFields(entry, path, ProfileFields);
        var id = Id(entry.GetProperty("id"), $"{path}.id");
        var parent = Id(entry.GetProperty("parent"), $"{path}.parent");
        var enable = Ids(entry.GetProperty("enable"), $"{path}.enable");
        return new(id, parent, enable, $"{Version}", new(file, DeclarationKind.Profile, id));
    }

    private static void RequireObject(JsonElement value, string path)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new Fault(path, "must be an object");
        }
    }

    /// <summary>Exactly these fields: an unknown one is refused before a missing one is.</summary>
    private static void RequireFields(JsonElement value, string path, string[] fields)
    {
        if (value.EnumerateObject().Any(property => !fields.Contains(property.Name, StringComparer.Ordinal)))
        {
            throw new Fault(path, $"has an unknown field; the fields allowed here are {string.Join(", ", fields)}");
        }

        foreach (var field in fields)
        {
            if (!value.TryGetProperty(field, out _))
            {
                throw new Fault($"{path}.{field}", "is required");
            }
        }
    }

    private static List<T> Entries<T>(JsonElement value, string path, Func<JsonElement, string, T> read) =>
        value.ValueKind == JsonValueKind.Array
            ? [.. value.EnumerateArray().Select((entry, index) => read(entry, $"{path}[{index}]"))]
            : throw new Fault(path, "must be an array");

    private static string Text(JsonElement value, string path)
    {
        var text = value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new Fault(path, "must be a string");
        return string.IsNullOrWhiteSpace(text) ? throw new Fault(path, "must not be blank") : text;
    }

    private static string Id(JsonElement value, string path)
    {
        var id = value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new Fault(path, "must be a string");
        return id.Length > 0 && char.IsAsciiLetter(id[0]) && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
            ? id
            : throw new Fault(path, "must be an id: a letter, then letters, digits, '_' or '-'");
    }

    private static ValueList<string> Ids(JsonElement value, string path)
    {
        var ids = Entries(value, path, Id);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < ids.Count; i++)
        {
            if (!seen.Add(ids[i]))
            {
                throw new Fault($"{path}[{i}]", $"repeats '{ids[i]}'");
            }
        }

        return new(ids.Order(StringComparer.Ordinal));
    }

    private static void RequireUniqueIds(IEnumerable<string> ids, string path)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (index, id) in ids.Index())
        {
            if (!seen.Add(id))
            {
                throw new Fault($"{path}[{index}].id", $"'{id}' is declared more than once");
            }
        }
    }

    private sealed class Container(string path, bool frozen, HashSet<string>? keys)
    {
        public string Path { get; } = path;

        public bool Frozen { get; } = frozen;

        /// <summary>The keys of an object so far; null for an array.</summary>
        public HashSet<string>? Keys { get; } = keys;

        public string? Key { get; set; }

        public int Index { get; set; }
    }

    private sealed class Fault(string path, string problem) : Exception(problem)
    {
        public string Path { get; } = path;
    }
}
