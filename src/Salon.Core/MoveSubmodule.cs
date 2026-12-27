namespace Salon.Core;

/// <summary>How an author moves a submodule's pointer: what it may give to the tool <c>move_submodule</c>.</summary>
public static class MoveSubmodule
{
    public const string Tool = "move_submodule";

    /// <summary>Why the path and commit are not taken, or null when they are. Whether they name anything is source control's to say.</summary>
    public static string? Refusal(string path, string commit) =>
        string.IsNullOrWhiteSpace(path) ? "Give the submodule's path, relative to the worktree."
        : string.IsNullOrWhiteSpace(commit) ? "Give the commit: an id, a tag or a branch such as origin/main."
        : null;
}
