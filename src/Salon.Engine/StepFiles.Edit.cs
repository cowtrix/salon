using System.Text;
using Salon.Providers;

namespace Salon.Engine;

public sealed partial class StepFiles
{
    internal void Deleted(string path)
    {
        _large.Remove(path);
        _unread.Remove(path);
        _cut.Remove(path);
        if (_texts.Remove(path, out var text))
        {
            _left += Utf8.GetByteCount(text);
        }
    }

    /// <summary>Everything under <paramref name="folder"/> was replaced, so what was held of it is dropped and its files are taken again.</summary>
    internal void Replaced(string folder)
    {
        var prefix = folder + "/";
        bool Under(string path) => path.StartsWith(prefix, StringComparison.Ordinal);
        foreach (var path in _texts.Keys.Where(Under).ToList())
        {
            Deleted(path);
        }

        _large.RemoveWhere(Under);
        _unread.RemoveWhere(Under);
        _cut.RemoveAll(Under);
        Collect(Path.Combine(_working, folder), prefix, _privateEntry, CancellationToken.None);
    }

    /// <summary>A file that was copied or moved to <paramref name="path"/> is listed as the others are: where it is text.</summary>
    internal void Written(string path)
    {
        Deleted(path);
        Add(Path.Combine(_working, path), path);
    }

    public ToolCallResult Edit(IReadOnlyList<string> given, Func<string, bool> writable)
    {
        static ToolCallResult Refused(string why) => new(why, null, Refused: true);

        if (!_author || given is not [string path, string before, string after]
            || path.Length > 4096 || path.Contains('\\') || path.Contains(':') || path.Any(char.IsControl)
            || path.Split('/').Any(p => p.Length == 0 || p.EndsWith('.') || p.EndsWith(' ')
                || p.Equals(_privateEntry, StringComparison.OrdinalIgnoreCase) || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            return Refused("Give a relative project path, before and after.");
        }

        if (before.Length > FileLimit || after.Length > FileLimit || after.Contains('\0'))
        {
            return Refused("Give text that fits in a 2 MiB file.");
        }

        try
        {
            if (!Plain(_working))
            {
                return Refused("This path is outside where the step may write, or protected.");
            }

            var full = _working;
            foreach (var segment in path.Split('/'))
            {
                var parent = full;
                full = Path.Combine(parent, segment);
                if (!Path.Exists(full))
                {
                    if (new FileInfo(full).LinkTarget is not null)
                    {
                        return Refused("A link cannot be edited.");
                    }

                    continue;
                }

                if (!Plain(full) || !Directory.EnumerateFileSystemEntries(parent).Contains(full, StringComparer.Ordinal))
                {
                    return Refused("Use the spelling listed by list_files. Links cannot be edited.");
                }
            }

            if (!writable(path))
            {
                return Refused("This path is outside where the step may write, or protected.");
            }

            var create = before.Length == 0;
            var text = after;
            var bom = false;
            // A command may have removed a listed file, which is then there to be created.
            if (create && !Path.Exists(full))
            {
                Deleted(path);
            }

            var available = _left;
            if (create)
            {
                if (Path.Exists(full) || _texts.Count >= 50_000)
                {
                    return Refused("Cannot create this file. To change an existing file, give the text to replace.");
                }
            }
            else
            {
                if (!_texts.TryGetValue(path, out var previous) || !File.Exists(full) || new FileInfo(full).Length > FileLimit)
                {
                    return Refused("Give a text file from list_files.");
                }

                var bytes = File.ReadAllBytes(full);
                bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
                if (Utf8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0)) != previous)
                {
                    return Refused("The file changed since the step read it.");
                }

                if (previous.Contains("\r\n", StringComparison.Ordinal) && !before.Contains('\r'))
                {
                    before = before.ReplaceLineEndings("\r\n");
                    after = after.ReplaceLineEndings("\r\n");
                }

                var at = previous.IndexOf(before, StringComparison.Ordinal);
                if (at < 0 || previous.LastIndexOf(before, StringComparison.Ordinal) != at)
                {
                    return Refused("Give text that occurs exactly once in this file.");
                }

                text = previous[..at] + after + previous[(at + before.Length)..];
                available += bytes.Length;
            }

            var size = Utf8.GetByteCount(text) + (bom ? 3 : 0);
            if (size > FileLimit || size > available)
            {
                return Refused("This edit would exceed the file or step text limit.");
            }

            Replace(full, text, create, bom);
            _texts[path] = text;
            _left = available - size;
            return new($"Wrote {path}.", 0);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return Refused("The file could not be read or written.");
        }
    }

    // Replace the entry rather than writing through a hard link. Keep executable files executable.
    private static void Replace(string path, string text, bool create, bool bom)
    {
        var parent = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = Path.Combine(parent.FullName, Path.GetRandomFileName());
        var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (file)
            {
                if (bom)
                {
                    file.Write(Encoding.UTF8.Preamble);
                }

                file.Write(Utf8.GetBytes(text));
            }

            if (!create && !OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(temporary, File.GetUnixFileMode(path));
            }

            File.Move(temporary, path, overwrite: !create);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
