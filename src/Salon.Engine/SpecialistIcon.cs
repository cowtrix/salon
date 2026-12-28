using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// The emoji a Specialist set to stand for it on the page, kept in its folder. It is this machine's alone: no part of
/// the definition, and nothing to merge or confirm.
/// </summary>
internal static class SpecialistIcon
{
    public const string FileName = "icon.txt";

    /// <summary>The icon kept in a Specialist's folder; null where there is none, or the file cannot be read or holds no one emoji.</summary>
    public static string? Read(string folder)
    {
        try
        {
            var path = Path.Combine(folder, FileName);
            if (!File.Exists(path))
            {
                return null;
            }

            var icon = File.ReadAllText(path).Trim();
            return TaskNames.IsOneEmoji(icon) ? icon : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Keeps the icon in place of any before. The page reads the folder during a turn, so the file is never half written.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    public static void Write(string folder, string icon)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileName);
        var pending = path + ".pending";
        File.WriteAllText(pending, icon + "\n");
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(pending, path, overwrite: true);
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < DeskNotes.MoveAttempts)
            {
                // A reader has the file open for a moment.
                Thread.Sleep(DeskNotes.RetryStep);
            }
        }
    }
}
