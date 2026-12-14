using Salon.Core;
using Salon.Engine;

namespace Salon.Cli;

/// <summary>`salon friction`: what got in the way of the repository's tasks, worked out from their logs on this machine.</summary>
/// <param name="folder">A folder in the repository.</param>
/// <param name="output">Where the list is written.</param>
/// <param name="sourceControl">How the repository is reached.</param>
public sealed class FrictionCommand(string folder, TextWriter output, Salon.SourceControl.ISourceControl sourceControl)
{
    public int Run()
    {
        var archive = new TaskArchive(folder, sourceControl);
        var friction = FrictionReader.All(archive);

        // A salon.json that cannot be read leaves tokens unsaid and failed tests unnamed, and lists everything else.
        var weights = ConfigLoader.TryWeights(PlanLandings.Open(folder, sourceControl).MainRootFolder);
        SalonConfig? config = null;
        try
        {
            config = ConfigLoader.Load(archive.Root);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
        {
        }

        output.WriteLine("Only the tasks on this machine are listed.");
        if (friction.Items.Count == 0)
        {
            output.WriteLine("No friction in the logs that were read.");
        }

        foreach (var listed in friction.Items)
        {
            output.WriteLine(Printable($"{listed.Item.At.ToUniversalTime():yyyy-MM-dd HH:mm}Z {listed.Task} {FrictionText.Line(listed.Item, weights, config)}"));
        }

        if (friction.Skipped.Count > 0)
        {
            output.WriteLine("Skipped, as their logs could not be read:");
            foreach (var skipped in friction.Skipped)
            {
                output.WriteLine(Printable($"  {skipped.TaskId}: \"{skipped.Why.ReplaceLineEndings(" ")}\""));
            }
        }

        return Program.Ok;
    }

    /// <summary>A log's text may hold what a terminal would take as a command to it.</summary>
    internal static string Printable(string line) => string.Concat(line.Select(c => char.IsControl(c) ? ' ' : c));
}
