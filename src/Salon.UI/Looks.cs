using Salon.Core;

namespace Salon.UI;

/// <summary>A recorded picture as a page shows it: where it is asked for, and the attempt it was taken in.</summary>
/// <param name="Address">Not asked for where the picture was not kept.</param>
/// <param name="Attempt">The attempt as the page numbers it.</param>
/// <param name="Commit">The attempt's commit; null where it has none.</param>
public sealed record ShownPicture(LookPicture Look, string Address, int Attempt, string? Commit);

/// <summary>Where the server answers with a picture a task's <c>look</c> call kept.</summary>
public static class LookPlace
{
    public const string PictureRoute = "looks/{repository}/{taskId}/{name}";

    /// <summary>Relative, as salon may be served under a path.</summary>
    public static string Picture(string repository, string taskId, string name) =>
        $"looks/{Uri.EscapeDataString(repository)}/{Uri.EscapeDataString(taskId)}/{Uri.EscapeDataString(name)}";
}
