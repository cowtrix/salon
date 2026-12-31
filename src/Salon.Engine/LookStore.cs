using System.Globalization;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The pictures of a task's looks, kept in <c>looks/</c> of its folder. A <c>.gitignore</c> there keeps them all out of
/// git, itself among them.
/// </summary>
/// <param name="taskFolder">The task's folder in the main checkout.</param>
internal sealed class LookStore(string taskFolder)
{
    private string Folder => Path.Combine(taskFolder, "looks");

    /// <summary>Whether the folder is there.</summary>
    internal bool IsThere => Directory.Exists(Folder);

    /// <summary>
    /// The bytes of a kept picture; null where it is gone, cannot be read, is too large or is no PNG, and where
    /// <c>looks/</c> or the file is a link. The name is one a log records, never one from a request.
    /// </summary>
    internal byte[]? Read(string name)
    {
        if (name != Path.GetFileName(name))
        {
            return null;
        }

        try
        {
            var file = new FileInfo(Path.Combine(Folder, name));
            if (TaskArchive.IsLink(new DirectoryInfo(Folder)) || !TaskArchive.IsPlainFile(file) || file.Length > FeedbackRules.PictureLimit)
            {
                return null;
            }

            var bytes = File.ReadAllBytes(file.FullName);
            return bytes.Length <= FeedbackRules.PictureLimit && FeedbackRules.PictureType(bytes) == "image/png" ? bytes : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Removes the folder with all in it. What cannot be removed now stays for a later sweep.</summary>
    internal void Remove()
    {
        try
        {
            // The .gitignore goes last, so that pictures that stay are still kept out of git.
            foreach (var file in Directory.GetFiles(Folder).Where(file => Path.GetFileName(file) != ".gitignore"))
            {
                File.Delete(file);
            }

            Directory.Delete(Folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Whether a picture of this name is still in the folder.</summary>
    internal bool Has(string name) => File.Exists(Path.Combine(Folder, name));

    /// <summary>
    /// Copies the pictures of one look under the names they have, then removes the oldest beyond <see cref="LookPicture.MostKept"/>,
    /// passing over those named in <paramref name="spared"/>. Gives an entry for each picture, kept or not. No failure of a
    /// file is thrown.
    /// </summary>
    public IReadOnlyList<LookPicture> Keep(IReadOnlyList<LookedPage> pages, string view, LookRequest request, IReadOnlySet<string> spared)
    {
        var pictures = pages
            .SelectMany(page => page.Files.Select(file => new LookPicture(Path.GetFileName(file), page.Path, view, request.Width, request.Height, request.Dark)
            {
                NotKept = Copy(file),
            }))
            .ToList();
        if (pictures.Any(picture => picture.NotKept is null))
        {
            RemoveOldest(spared);
        }

        return pictures;
    }

    /// <summary>Null once the file is kept; else why it is not.</summary>
    private string? Copy(string from)
    {
        const string TooLarge = "It is more than 5 MB.";
        byte[] bytes;
        try
        {
            if (new FileInfo(from).Length > FeedbackRules.PictureLimit)
            {
                return TooLarge;
            }

            bytes = File.ReadAllBytes(from);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"It could not be read: {e.Message}";
        }

        if (bytes.Length > FeedbackRules.PictureLimit)
        {
            return TooLarge;
        }

        if (FeedbackRules.PictureType(bytes) != "image/png")
        {
            return "It is not a PNG picture.";
        }

        string? pending = null;
        try
        {
            Directory.CreateDirectory(Folder);
            var ignore = new FileInfo(Path.Combine(Folder, ".gitignore"));
            if (!ignore.Exists || ignore.Length == 0)
            {
                File.WriteAllText(ignore.FullName, "*\n");
            }

            // Written beside and then moved, so that a write cut off leaves nothing under the picture's name.
            var to = Path.Combine(Folder, Path.GetFileName(from));
            pending = to + ".pending";
            File.WriteAllBytes(pending, bytes);
            File.Move(pending, to);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Delete(pending);
            return $"It could not be copied: {e.Message}";
        }
    }

    private void RemoveOldest(IReadOnlySet<string> spared)
    {
        try
        {
            // By the numbers of the name, which tell the order taken: as text, 10-1 comes before 9-1.
            var kept = Directory.GetFiles(Folder, "*.png")
                .Select(file => (File: file, Taken: Taken(Path.GetFileNameWithoutExtension(file))))
                .Where(picture => picture.Taken is not null)
                .OrderBy(picture => picture.Taken!.Value)
                .ToList();
            // A spared picture counts toward the most kept, and another goes in its place.
            foreach (var (file, _) in kept.Where(picture => !spared.Contains(Path.GetFileName(picture.File))).Take(kept.Count - LookPicture.MostKept))
            {
                Delete(file);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The next look removes what this one could not.
        }
    }

    /// <summary>The call, page and picture of a name as <see cref="PageLooker"/> gives it; null for any other.</summary>
    private static (long Call, long Page, long Picture)? Taken(string stem)
    {
        var parts = stem.Split('-');
        long picture = 0;
        return parts.Length is 2 or 3 && Number(parts[0], out var call) && Number(parts[1], out var page) && (parts.Length == 2 || Number(parts[2], out picture))
            ? (call, page, picture)
            : null;

        static bool Number(string text, out long number) => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }

    private static void Delete(string? file)
    {
        if (file is null)
        {
            return;
        }

        try
        {
            File.Delete(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
