using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>
/// A repository laid out as Nova is for the migration trial, in the simulation: the two old notes, one landed concept,
/// a documentation scope and the Migration Specialist of the manual's example. Nothing here reads or writes a real Nova.
/// </summary>
internal static class NovaTrial
{
    public const string Name = "Migration";

    public const string FogOfWar = "docs/plan/fog-of-war-networking.md";

    public const string Channels = "docs/plan/observation-driven-channels.md";

    public const string Observed = "docs/salon/concepts/NOV-CN-1-observed-state.md";

    public const string NewConcept = "docs/salon/concepts/NOV-CN-2-retention-watermark.md";

    public static SalonConfig Config(SalonConfig basis) => basis with
    {
        Prefix = "NOV",
        Scopes = new Dictionary<string, ScopeConfig>(basis.Scopes)
        {
            ["concepts"] = new() { Paths = ["docs/salon/concepts/**", "docs/salon/README.md", "docs/salon/plans/nova-migration.md"] },
        },
    };

    /// <summary>
    /// Commits the notes, the concept and the definition. Besides the manual's two listeners it has one on the concepts,
    /// so that a landing of its own task matches by path as well as by outcome.
    /// </summary>
    public static void Lay(SimulatedTestRepo repo, long cap = 2_000_000)
    {
        repo.Write(FogOfWar, "Clients see only what they observe.\n");
        repo.Write(Channels, "Observed state travels on channels.\n");
        repo.Write(Observed, "Observed state is what a client last heard.\n");
        repo.Write("docs/salon/README.md", "Index.\n");
        repo.Write("docs/salon/plans/nova-migration.md", "# Migration\n");
        repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            {
              "name": "{{Name}}",
              "parent": "desk",
              "goal": "Document the observed state that the old fog-of-war notes describe.",
              "sources": ["{{FogOfWar}}", "{{Channels}}"],
              "progress": "Each claim is covered, deferred with a reason, disputed or still to do.",
              "territory": "concepts",
              "workflows": ["docs"],
              "listeners": [
                { "name": "sources", "paths": ["{{FogOfWar}}", "{{Channels}}"], "origin": "others" },
                { "name": "concepts", "paths": ["docs/salon/concepts/**"] },
                { "name": "outcomes", "assignment": ["activated", "message", "task-landed", "task-declined", "task-needs-help"] }
              ],
              "cap": {{cap}}
            }
            """);
        repo.Commit("Nova's notes and the Migration Specialist");
    }
}
