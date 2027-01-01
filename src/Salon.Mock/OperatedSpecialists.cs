using Salon.Core;

namespace Salon.Mock;

/// <summary>The scene of Specialists the person operates from the page.</summary>
internal static class OperatedSpecialists
{
    public const string Repository = "demo";

    private static Specialist Defined(string name, long cap, params string[] workflows) =>
        new($"docs/salon/specialists/{name.ToLowerInvariant()}.json",
            new SpecialistDefinition
            {
                Name = name.ToLowerInvariant(),
                Parent = SpecialistDefinition.DeskParent,
                Goal = $"{name} keep their part of the repository in order.",
                Progress = "Nothing in its part is left undone.",
                Territory = "docs",
                Workflows = workflows,
                Sources = ["docs/**"],
                Cap = cap,
                Listeners = [new SpecialistListener { Name = "docs-changed", Paths = ["docs/**"], Origin = "others" }],
            },
            ["docs/**"]);

    public static void Build(MockWorld world)
    {
        world.AddRepository(Repository);
        world.AddDesk(Repository, "Idle.");

        // Not yet activated. Its committed cap is raised once the person has been shown the difference.
        var dormant = Defined("Dormant", 200_000, "light");
        Add(world, dormant, SpecialistPhase.Inactive, held => held.Meanwhile = _ => held.Committed = Defined("Dormant", 300_000, "light"));

        // Accepted with a narrower cap and fewer workflows than are committed: the cap is already reduced, the rest waits,
        // as does a goal too long to show where it stands.
        var mixed = Defined("Mixed", 150_000, "light", "reviewed");
        mixed = mixed with
        {
            Definition = mixed.Definition with
            {
                Goal = "Mixed keep the documents true to what salon does.\n\nEach page of the manual says what the code does now, and a change that makes a page wrong is followed by one that mends it.",
            },
        };
        Add(world, mixed, SpecialistPhase.Active, held =>
        {
            held.Active = true;
            held.Accepted = Defined("Mixed", 300_000, "light");
        });

        var busy = Defined("Busy", 100_000, "light");
        Add(world, busy, SpecialistPhase.Active, held =>
        {
            held.Active = true;
            held.Accepted = busy;
            held.Running = new SpecialistWork(true, ["DEM-TK-4 Tidy the docs"]);
        });

        var quiet = Defined("Quiet", 100_000, "light");
        Add(world, quiet, SpecialistPhase.Active, held =>
        {
            held.Active = true;
            held.Accepted = quiet;
            held.Edits =
            [
                .. SpecialistListening.Set(quiet, held.Edits, new SpecialistListener { Name = "notes", Paths = ["docs/notes/**"], Origin = "any" },
                    SpecialistListening.Person, MockWorld.Start),
            ];
        });

        // Quiet when the person asks to archive, and at work by the time they confirm.
        var racing = Defined("Racing", 100_000, "light");
        Add(world, racing, SpecialistPhase.Active, held =>
        {
            held.Active = true;
            held.Accepted = racing;
            held.Meanwhile = _ => held.Running = new SpecialistWork(false, ["DEM-TK-5 Index the notes"]);
        });
    }

    private static void Add(MockWorld world, Specialist committed, SpecialistPhase phase, Action<MockOperated> set)
    {
        var name = committed.Definition.Name;
        var title = char.ToUpperInvariant(name[0]) + name[1..];
        var node = world.AddSpecialist(Repository, new SpecialistPicture(title, phase) { Goal = committed.Definition.Goal, Progress = committed.Definition.Progress });
        var held = new MockOperated(node, name, committed);
        set(held);
        world.Operate(Repository, held);
    }
}
