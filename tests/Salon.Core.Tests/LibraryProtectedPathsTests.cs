using Salon.Core;

namespace Salon.Core.Tests;

public class LibraryProtectedPathsTests
{
    private const string Library = """{ "protectedPaths": ["secrets/**"] }""";

    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["Modules/X/**"] };

    private static IReadOnlyList<string> Guarded(string? library, IReadOnlyList<string>? consumer = null) =>
        Policy.ProtectedPathsWithLibrary(consumer ?? TestProviders.Protected, "Modules/X", library, TestProviders.Registered);

    private static IReadOnlyList<string> Refused(string? library, params string[] changed) =>
        WriteDecision.OutsideScope(Implement, Guarded(library), changed);

    // The text is the starting one, so a task that unprotects a path by changing the library's salon.json is refused both.
    [Fact]
    public void A_write_inside_a_library_is_held_to_the_protected_paths_of_both_repositories()
    {
        string[] held =
        [
            "Modules/X/docs/salon/salon.json",
            "Modules/X/docs/salon/workflows/a.json",
            "Modules/X/.claude/a",
            "Modules/X/secrets/key",
            "Modules/X/frozen/a",
        ];
        var guarded = Guarded(Library, [.. TestProviders.Protected, "Modules/X/frozen/**"]);

        var refused = WriteDecision.OutsideScope(Implement, guarded, [.. held, "Modules/X/src/a.cs"]);

        Assert.Equal(held, refused);
    }

    [Theory]
    [InlineData("""{ "protectedPaths": ["/secrets/**"] }""")]
    [InlineData("""{ "protectedPaths": ["./secrets/**"] }""")]
    [InlineData("""{ "protectedPaths": ["secrets\\**"] }""")]
    public void A_library_salon_json_protects_the_same_paths_however_it_is_written(string library)
    {
        Assert.Equal(["Modules/X/secrets/key"], Refused(library, "Modules/X/secrets/key", "Modules/X/src/a.cs"));
    }

    [Fact]
    public void A_librarys_pattern_reaches_nothing_outside_the_library()
    {
        var implement = Implement with { WriteScope = ["Modules/X/**", "a.key"] };
        var guarded = Guarded("""{ "protectedPaths": ["**/*.key"] }""");

        var refused = WriteDecision.OutsideScope(implement, guarded, ["Modules/X/a.key", "Modules/X/deep/a.key", "a.key"]);

        Assert.Equal(["Modules/X/a.key", "Modules/X/deep/a.key"], refused);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{")]
    [InlineData("""{ "running": 0 }""")]
    [InlineData("""{ "checks": { "build": "a", "build": "b" } }""")]
    public void A_library_whose_salon_json_cannot_be_read_is_protected_whole_but_for_its_pointer(string? library)
    {
        var implement = Implement with { WriteScope = ["Modules/X", "Modules/X/**"] };

        var refused = WriteDecision.OutsideScope(implement, Guarded(library), ["Modules/X/src/a.cs", "Modules/X"]);

        Assert.Equal(["Modules/X/src/a.cs"], refused);
    }

    [Fact]
    public void The_drafting_workflow_opens_the_consumers_definitions_and_not_the_librarys()
    {
        var draft = Implement with { WriteScope = ["Modules/X/**", SpecialistDrafting.WriteScope] };
        var guarded = SpecialistDrafting.Guarding(Guarded(Library), drafting: true);

        var refused = WriteDecision.OutsideScope(draft, guarded, ["docs/salon/specialists/a.json", "Modules/X/docs/salon/specialists/a.json"]);

        Assert.Equal(["Modules/X/docs/salon/specialists/a.json"], refused);
    }
}
