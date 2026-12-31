using Salon.Core;

namespace Salon.UI;

/// <summary>A recorded picture as a page shows it: where it is asked for, and the attempt it was taken in.</summary>
/// <param name="Address">Not asked for where the picture was not kept.</param>
/// <param name="Attempt">The attempt as the page numbers it.</param>
/// <param name="Commit">The attempt's commit; null where it has none.</param>
public sealed record ShownPicture(LookPicture Look, string Address, int Attempt, string? Commit)
{
    /// <summary>Set where an agent chose the picture to show; null for one a <c>look</c> call's own grid shows.</summary>
    public ChosenNote? Chosen { get; init; }

    /// <summary>A picture that an attempt of a task chose.</summary>
    public static ShownPicture Of(SummaryPicture picture, string repository, string taskId) => new(
        picture.Look ?? new LookPicture(picture.Name, "", "", 0, 0, false) { NotKept = "No look call records it." },
        LookPlace.Picture(repository, taskId, picture.Name),
        picture.Attempt,
        picture.Commit)
    {
        Chosen = new ChosenNote(picture.Caption, picture.StepId, picture.WorkChanged),
    };
}

/// <summary>What is said beside a picture an agent chose.</summary>
/// <param name="WorkChanged">Null where the commit the picture shows, or the work's end, is not known.</param>
public sealed record ChosenNote(string Caption, string StepId, bool? WorkChanged);

/// <summary>Where the server answers with a picture a task's <c>look</c> call kept.</summary>
public static class LookPlace
{
    public const string PictureRoute = "looks/{repository}/{taskId}/{name}";

    /// <summary>Relative, as salon may be served under a path.</summary>
    public static string Picture(string repository, string taskId, string name) =>
        $"looks/{Uri.EscapeDataString(repository)}/{Uri.EscapeDataString(taskId)}/{Uri.EscapeDataString(name)}";
}
