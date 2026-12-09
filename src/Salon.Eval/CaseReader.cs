using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Eval;

/// <summary>
/// Reads case files: JSON objects, comments allowed, each naming its <c>kind</c>. A property the kind does not have
/// is refused, so that a misspelt one is not passed over.
/// </summary>
public sealed class CaseReader
{
    /// <summary>Only a file ending so is a case: the other files among the cases are what cases use.</summary>
    public const string Ending = ".case.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Dictionary<string, Type> _kinds = new(StringComparer.Ordinal);

    /// <summary>The cases of this build, copied beside it.</summary>
    public static string BesideTheBuild => Path.Combine(AppContext.BaseDirectory, "Cases");

    public CaseReader Knowing<T>(string kind) where T : EvalCase
    {
        _kinds.Add(kind, typeof(T));
        return this;
    }

    /// <summary>Every case under the folder, by name. A folder that does not exist holds none.</summary>
    public IReadOnlyList<EvalCase> ReadAll(string folder) =>
        !Directory.Exists(folder) ? [] :
        [.. Directory.EnumerateFiles(folder, "*" + Ending, SearchOption.AllDirectories)
            .Select(file => Read(folder, file))
            .OrderBy(c => c.Name, StringComparer.Ordinal)];

    private EvalCase Read(string folder, string file)
    {
        var name = Slashed(Path.GetRelativePath(folder, file))[..^Ending.Length];
        var text = File.ReadAllText(file);
        var read = Parse(name, text);

        var marked = new StringBuilder(text);
        foreach (var (path, used) in read.Uses.SelectMany(use => Used(name, folder, file, use)).OrderBy(u => u.Path, StringComparer.Ordinal))
        {
            marked.Append('\0').Append(path).Append('\0').Append(File.ReadAllText(used));
        }

        return read with { Name = name, Mark = Marks.Of(marked.ToString()) };
    }

    private EvalCase Parse(string name, string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("kind", out var kind) || kind.ValueKind != JsonValueKind.String)
            {
                throw new JsonException("It must be an object that names its kind.");
            }

            if (!_kinds.TryGetValue(kind.GetString()!, out var type))
            {
                throw new JsonException($"'{kind.GetString()}' is not a kind of case. The kinds are: {string.Join(", ", _kinds.Keys.Order(StringComparer.Ordinal))}.");
            }

            var read = (EvalCase)document.RootElement.Deserialize(type, Json)!;
            if (read.Tokens <= 0)
            {
                throw new JsonException("tokens must be greater than zero.");
            }

            if (read.Uses.Any(string.IsNullOrWhiteSpace))
            {
                throw new JsonException("uses holds an empty or null path.");
            }

            return read;
        }
        catch (JsonException e)
        {
            throw new JsonException($"The case '{name}' cannot be read. {e.Message}", e);
        }
    }

    /// <summary>The files one entry of <see cref="EvalCase.Uses"/> stands for, each with its path from the folder of the cases.</summary>
    private static IEnumerable<(string Path, string File)> Used(string name, string folder, string file, string use)
    {
        var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, use));
        var within = Path.GetRelativePath(folder, full);
        if (Path.IsPathRooted(within) || Slashed(within).Split('/')[0] == "..")
        {
            throw new JsonException($"The case '{name}' uses '{use}', which is outside the folder of the cases.");
        }

        IEnumerable<string> files = Directory.Exists(full) ? Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories)
            : File.Exists(full) ? [full]
            : throw new JsonException($"The case '{name}' uses '{use}', which does not exist.");

        return files.Select(f => (Slashed(Path.GetRelativePath(folder, f)), f));
    }

    private static string Slashed(string path) => path.Replace('\\', '/');
}
