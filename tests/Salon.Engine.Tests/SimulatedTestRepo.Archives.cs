using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>
/// A TaskArchive given the simulation as its source control. An extension in a type of its own, as the one that gives a
/// Driver is, so that TestTierTests does not count the repository's tests as process starters.
/// </summary>
internal static class SimulatedTestRepoArchives
{
    public static TaskArchive Archive(this SimulatedTestRepo repo) => new(repo.Root, repo.Source);
}
