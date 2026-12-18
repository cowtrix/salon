using System.Globalization;
using System.Text;
using Salon.Core;
using Salon.Providers;

namespace Salon.Engine;

/// <summary>Text at the start of the attempt, updated by the author's own edits. Reads only consult this copy.</summary>
public sealed partial class StepFiles
{
    private const int Part = 16_000;
    private const int FileLimit = 2 * 1024 * 1024;
    private const int TotalLimit = 64 * 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly SortedDictionary<string, string> _texts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pictures = new(StringComparer.Ordinal);
    private int _left = TotalLimit;
    private bool _partial;

    private readonly string _working;
    private readonly string? _privateEntry;
    private readonly bool _author;

    private StepFiles(string working, string? privateEntry, bool author)
    {
        _working = working;
        _privateEntry = privateEntry;
        _author = author;
    }

    public static StepFiles? For(ProviderCapabilities capabilities, StepKind kind, string working, string? diff, string? since,
        string? privateEntry = null, CancellationToken cancellationToken = default)
    {
        if (kind is not (StepKind.Verify or StepKind.Author) || !capabilities.HasFlag(ProviderCapabilities.NeedsFileTools))
        {
            return null;
        }

        var files = new StepFiles(working, privateEntry, kind == StepKind.Author);
        foreach (var path in new[] { diff, since })
        {
            if (path is not null)
            {
                files.Add(path, path);
            }
        }

        files.Collect(working, "", privateEntry, cancellationToken);
        return files;
    }

    private static bool Plain(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

    private void Collect(string folder, string prefix, string? privateEntry, CancellationToken token)
    {
        try
        {
            if (!Plain(folder))
            {
                return;
            }

            foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos().OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                token.ThrowIfCancellationRequested();
                if (_texts.Count >= 50_000 || _left == 0)
                {
                    _partial = true;
                    return;
                }

                if (entry.Name.Equals(privateEntry, StringComparison.OrdinalIgnoreCase) || entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue;
                }

                if (entry is DirectoryInfo directory)
                {
                    Collect(directory.FullName, prefix + entry.Name + "/", privateEntry, token);
                }
                else
                {
                    Add(entry.FullName, prefix + entry.Name);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _partial = true;
        }
    }

    private void Add(string path, string name)
    {
        try
        {
            if (!Plain(Path.GetDirectoryName(path)!) || !Plain(path))
            {
                return;
            }

            using var file = File.OpenRead(path);
            if (file.Length > Math.Min(_left, FileLimit))
            {
                _partial = true;
                return;
            }

            var bytes = new byte[file.Length];
            file.ReadExactly(bytes);
            if (!bytes.Contains((byte)0))
            {
                _texts.Add(name, Utf8.GetString(bytes).TrimStart('\uFEFF'));
                _left -= bytes.Length;
            }
        }
        catch (DecoderFallbackException)
        {
            // Only UTF-8 text is offered.
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _partial = true;
        }
    }

    internal void RememberPictures(IEnumerable<string> paths) => _pictures.UnionWith(paths);

    public ToolCallResult Read(string tool, IReadOnlyList<string> given, CancellationToken token)
    {
        if (tool == ToolCommands.ReadFile && given is [string path, string number]
            && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var part) && part > 0)
        {
            if (part == 1 && _pictures.Contains(path))
            {
                try
                {
                    if (Plain(Path.GetDirectoryName(path)!) && Plain(path))
                    {
                        return new("Picture", 0) { Picture = File.ReadAllBytes(path) };
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    return new("The picture could not be read.", null, Refused: true);
                }
            }

            // As given first: a diff is listed by its full path, which the other spelling would not match.
            if (!_texts.TryGetValue(path, out var text) && !_texts.TryGetValue(Listed(path), out text))
            {
                return new("Give a path listed by list_files.", null, Refused: true);
            }

            var count = Math.Max(1, (text.Length + Part - 1) / Part);
            if (part > count)
            {
                return new($"This file has {count} part(s).", null, Refused: true);
            }

            var start = (part - 1) * Part;
            var end = Math.Min(text.Length, start + Part);
            if (start > 0 && char.IsLowSurrogate(text[start]))
            {
                start--;
            }

            if (end < text.Length && char.IsLowSurrogate(text[end]))
            {
                end--;
            }
            return new($"Part {part} of {count}\n{text[start..end]}", 0);
        }

        if (tool == ToolCommands.ListFiles && given is [string prefix])
        {
            return Matches(prefix, null, token);
        }

        if (tool == ToolCommands.SearchFiles && given is [{ Length: > 0 and <= 500 } query, string under])
        {
            return Matches(under, query, token);
        }

        return new("Give a path and part from 1, a prefix, or a query of 1 to 500 characters and a prefix.", null, Refused: true);
    }

    /// <summary>A project file's path as it is listed, given with backslashes or a leading <c>./</c>.</summary>
    private static string Listed(string path)
    {
        var slashed = path.Replace('\\', '/');
        return slashed.StartsWith("./", StringComparison.Ordinal) ? slashed[2..] : slashed;
    }

    private ToolCallResult Matches(string prefix, string? query, CancellationToken token)
    {
        var answer = new StringBuilder();
        if (_partial)
        {
            answer.AppendLine("Some files were too large or could not be read.");
        }

        foreach (var (path, text) in _texts)
        {
            token.ThrowIfCancellationRequested();
            if (!path.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (query is null)
            {
                answer.AppendLine(path);
            }
            else
            {
                var number = 0;
                foreach (var line in text.AsSpan().EnumerateLines())
                {
                    number++;
                    var at = line.IndexOf(query, StringComparison.Ordinal);
                    if (at >= 0)
                    {
                        answer.Append(path).Append(':').Append(number).Append(": ")
                            .Append(line[Math.Max(0, at - 100)..Math.Min(line.Length, at + query.Length + 100)]).AppendLine();
                        if (answer.Length >= Part)
                        {
                            break;
                        }
                    }
                }
            }

            if (answer.Length >= Part)
            {
                answer.AppendLine("More may match. Narrow the prefix or query.");
                break;
            }
        }

        return new(answer.Length == 0 ? "No matches." : answer.ToString(), 0);
    }
}
