namespace Salon.Providers.ClaudeCode;

/// <summary>
/// The sessions Claude Code keeps under a user's profile. Each is a file <c>&lt;id&gt;.jsonl</c> in a folder of
/// <c>.claude/projects</c> named after the directory it was run in, and one that was compressed also has a folder
/// <c>&lt;id&gt;</c> beside that file.
/// </summary>
internal sealed class ClaudeSessions(string userProfile)
{
    private const int Tries = 5;

    private readonly string _projects = Path.Combine(userProfile, ".claude", "projects");

    /// <summary>Removes the session's file and folder from whichever project folders hold them.</summary>
    public async Task RemoveAsync(string sessionId, CancellationToken cancellationToken)
    {
        // The id is joined to paths that are deleted: an empty one would name a whole project folder.
        if (!Guid.TryParseExact(sessionId, "D", out var id) || !string.Equals(id.ToString("D"), sessionId, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"'{sessionId}' is not a session id: it is not a UUID.", nameof(sessionId));
        }

        if (!Directory.Exists(_projects))
        {
            return;
        }

        foreach (var project in Directory.GetDirectories(_projects))
        {
            var kept = Path.Combine(project, sessionId);
            await DeleteAsync(() => File.Delete(kept + ".jsonl"), cancellationToken);
            await DeleteAsync(() => Directory.Delete(kept, recursive: true), cancellationToken);
        }
    }

    /// <summary>A harness that has not let go of a file yet is waited for; one that never does is the caller's to hear of.</summary>
    private static async Task DeleteAsync(Action delete, CancellationToken cancellationToken)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                delete();
                return;
            }
            catch (DirectoryNotFoundException)
            {
                return;
            }
            catch (Exception e) when (tries < Tries && e is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(100, cancellationToken);
            }
        }
    }
}
