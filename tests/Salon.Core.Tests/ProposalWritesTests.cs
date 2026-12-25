using Salon.Core;

namespace Salon.Core.Tests;

public class ProposalWritesTests
{
    private static readonly string[] Guarded = ["docs/salon/workflows/**"];

    private static Writers Writing(params string[] scopes) => new("direct", scopes, Guarded);

    private static ProposalFacts Facts(string writes, params string[] scopes) => new()
    {
        Writes = writes.Split(' '),
        Description = "Do the thing",
        Workflow = Writing(scopes),
        Uncommitted = [],
        Committed = [],
    };

    private static ProposalCheck Check(string writes, params string[] scopes) => ProposalWrites.Check(Facts(writes, scopes));

    [Theory]
    [InlineData("src/a.cs", "src/a.cs", "all")]
    [InlineData("content/new/**", "content/**", "all")]
    [InlineData("src/*.cs", "src/**", "all")]
    [InlineData("app/[id]/page.tsx", "app/**", "all")]
    // Held by the two scopes together, and by neither alone.
    [InlineData("data/**", "data/* data/*/**", "all")]
    [InlineData("src/** notes/a.md", "src/** notes/**", "all")]
    [InlineData("docs\\x\\", "docs/x/**", "all")]
    [InlineData("src//a.cs", "src/**", "all")]
    [InlineData("docs/salon/plans/**", "docs/salon/plans/**", "all")]
    [InlineData("src/** tests/a.cs", "src/**", "outside")]
    [InlineData("docs/a.md", "src/**", "outside")]
    // Case counts for a write scope.
    [InlineData("SRC/a.cs", "src/**", "outside")]
    [InlineData("**/*.sln", "docs/*.md", "outside")]
    [InlineData("docs/salon/workflows/a.json", "docs/**", "protected")]
    [InlineData("docs/salon/workflows/**", "docs/**", "protected")]
    // And does not count for a protected path.
    [InlineData("DOCS/Salon/Workflows/**", "DOCS/**", "protected")]
    [InlineData("src/**", "src/a/**", "part")]
    [InlineData("**/*.cs", "src/**", "part")]
    // Within the scope, and meeting a protected path.
    [InlineData("docs/**", "docs/**", "part")]
    [InlineData("**", "**", "badly given")]
    [InlineData("**/*", "**", "badly given")]
    [InlineData("*", "**", "badly given")]
    [InlineData("./", "**", "badly given")]
    [InlineData("/src/a.cs", "src/**", "badly given")]
    [InlineData("C:\\src\\a.cs", "src/**", "badly given")]
    [InlineData("src/../a.cs", "src/**", "badly given")]
    public void An_entry_is_judged_by_what_the_authors_can_write_of_it(string writes, string scopes, string verdict)
    {
        var check = Check(writes, scopes.Split(' '));

        var found = check.Outside.Count > 0 ? "outside"
            : check.Protected.Count > 0 ? "protected"
            : check.Refusal is not null ? "badly given"
            : check.Notes.Count > 0 ? "part"
            : "all";
        Assert.Equal(verdict, found);
    }

    [Fact]
    public void A_refusal_says_what_can_be_written_and_who_else_reaches_each_entry()
    {
        var check = ProposalWrites.Check(Facts("notes/a.md docs/plans other/x", "src/**") with
        {
            Workflows = [Writing("src/**"), new("plan", ["docs/plans/**", "notes/*.txt"], Guarded)],
            Territories = [new("docs", ["notes/**", "docs/**"], Guarded)],
        });

        Assert.Contains("`notes/a.md` is outside what the workflow writes: the authors of 'direct' can write `src/**`. It is reached by territory 'docs' (wholly).", check.Refusal);
        Assert.Contains("`docs/plans` is outside", check.Refusal);
        Assert.Contains("`other/x` is outside what the workflow writes: the authors of 'direct' can write `src/**`. No workflow or territory reaches it.", check.Refusal);
        Assert.Equal(["notes/a.md", "docs/plans", "other/x"], check.Outside);
    }

    [Fact]
    public void A_folder_named_without_its_contents_is_said_how_to_write()
    {
        var check = Check("docs/plans", "docs/plans/**");

        Assert.Contains("write it as `docs/plans/**`", check.Refusal);
    }

    [Fact]
    public void A_partly_writable_entry_goes_through_naming_the_committed_files_out_of_reach()
    {
        string[] committed = ["src/a.cs", "src/AGENTS.md", .. Enumerable.Range(10, 11).Select(i => $"lib/f{i}.cs"), "lib/readme.md"];

        var check = ProposalWrites.Check(Facts("**/*.cs src/**", "src/**") with { Workflow = new("direct", ["src/**"], ["**/AGENTS.md"]), Committed = committed });

        Assert.Null(check.Refusal);
        Assert.Contains("Only part of `**/*.cs` can be written: the authors of 'direct' can write `src/**`.", check.Notes[0]);
        Assert.Contains("`lib/f19.cs` and 1 more.", check.Notes[0]);
        Assert.DoesNotContain("readme", check.Notes[0]);
        Assert.Equal("Only part of `src/**` can be written: the authors of 'direct' can write `src/**`. It meets the protected `**/AGENTS.md`. Committed files it matches that cannot be written: `src/AGENTS.md`.", check.Notes[1]);
    }

    [Theory]
    [InlineData("", "src/**", false)]
    [InlineData(" ", "src/**", false)]
    [InlineData("", "", true)]
    public void Writes_may_be_left_out_only_for_a_workflow_that_writes_nothing(string writes, string scopes, bool goes)
    {
        var check = Check(writes, scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(goes, check.Refusal is null);
        if (!goes)
        {
            Assert.Contains("Give `writes`", check.Refusal);
        }
    }

    [Theory]
    [InlineData("Change docs/a.md.", true)]
    [InlineData("See `docs/a.md:12`", true)]
    [InlineData("Read \"docs\\a.md\" first", true)]
    [InlineData("docs/a.md", true)]
    [InlineData("Not x/docs/a.md but docs/a.md", true)]
    [InlineData("Change x/docs/a.md", false)]
    [InlineData("Change docs/a.md.bak", false)]
    [InlineData("Change docs/a.mdx", false)]
    [InlineData("Change docs/a.md/b", false)]
    [InlineData("Change .docs/a.md", false)]
    [InlineData("Change old-docs/a.md", false)]
    [InlineData("Change Docs/a.md", false)]
    [InlineData("Change docs/b.md", false)]
    public void A_description_that_names_an_uncommitted_path_is_refused(string description, bool refused)
    {
        var check = ProposalWrites.Check(Facts("src/a.cs", "src/**") with { Description = description, Uncommitted = ["docs/a.md"] });

        Assert.Equal(refused, check.Refusal is not null);
        Assert.Equal(refused ? ["docs/a.md"] : [], check.Uncommitted);
    }

    [Fact]
    public void An_uncommitted_file_that_writes_matches_is_mentioned_and_not_refused()
    {
        var check = ProposalWrites.Check(Facts("src/**", "src/**") with { Uncommitted = ["notes/n.md", "src/new.cs"] });

        Assert.Null(check.Refusal);
        Assert.Contains("The task will not see these uncommitted files that `writes` matches: `src/new.cs`.", check.Notes);
    }

    [Fact]
    public void One_refusal_names_everything_that_was_found()
    {
        var check = ProposalWrites.Check(Facts("** docs/a.md docs/salon/workflows/x.json", "docs/*.txt", "docs/salon/**") with
        {
            Description = "As notes.md says",
            Uncommitted = ["notes.md"],
        });

        Assert.Contains("`**` names nothing", check.Refusal);
        Assert.Contains("`docs/a.md` is outside", check.Refusal);
        Assert.Contains("`docs/salon/workflows/x.json` is protected", check.Refusal);
        Assert.Contains("`notes.md`", check.Refusal);
    }

    [Fact]
    public void What_could_not_be_read_refuses_nothing_and_is_said()
    {
        var check = ProposalWrites.Check(Facts("anywhere/a.cs", "src/**") with
        {
            Description = "As notes.md says",
            Workflow = null,
            Uncommitted = null,
            Committed = null,
        });

        Assert.Null(check.Refusal);
        Assert.Equal(["anywhere/a.cs"], check.Entries);
        Assert.Contains(check.Notes, n => n.Contains("was not checked against what it can write"));
        Assert.Contains(check.Notes, n => n.Contains("not compared with the uncommitted paths"));

        var unconfigured = ProposalWrites.Check(Facts("src/a.cs", "src/**") with { Configured = false });
        Assert.Contains("protected paths of the configuration were not checked", Assert.Single(unconfigured.Notes));
    }
}
