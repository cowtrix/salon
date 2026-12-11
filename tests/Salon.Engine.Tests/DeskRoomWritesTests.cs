using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class DeskRoomWritesTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "deskw-" + Guid.NewGuid().ToString("N")[..12]);

    private string WorkflowsFolder => Path.Combine(_repo.Root, "docs", "salon", "workflows");

    private string Standing(params string[] workflows) =>
        new DeskRoom(_data, "atlas", _repo.Root, workflows, "model-a", sourceControl: _repo.Source).Settings.Standing;

    private void Workflow(string file, string content)
    {
        Directory.CreateDirectory(WorkflowsFolder);
        File.WriteAllText(Path.Combine(WorkflowsFolder, file), content);
    }

    private static string Json(params string[] steps) => $$"""{"id":"w","steps":[{{string.Join(",", steps)}}],"loops":[]}""";

    private static string Author(string id, params string[] scope) =>
        $$"""{"id":"{{id}}","kind":"Author","role":"r","model":"cheap","writeScope":[{{string.Join(",", scope.Select(s => $"\"{s}\""))}}]}""";

    private static string VerifyStep(string id, string verifies) =>
        $$"""{"id":"{{id}}","kind":"Verify","role":"r","model":"verifier","verifies":["{{verifies}}"]}""";

    [Fact]
    public void The_desks_session_is_compressed_at_the_size_the_repository_sets_and_left_to_the_provider_where_it_sets_none()
    {
        Assert.Equal(150_000, new DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", new SalonConfig { CompressAt = 150_000 }, _repo.Source).Settings.CompressAt);
        Assert.Null(new DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", new SalonConfig(), _repo.Source).Settings.CompressAt);
        Assert.Null(new DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source).Settings.CompressAt);
    }

    [Theory]
    [InlineData("direct")]
    [InlineData("light")]
    [InlineData("reviewed")]
    public void A_built_in_workflow_shows_src_and_tests_in_the_standing(string name)
    {
        var standing = Standing(name);

        Assert.Contains($"`{name}` (writes ", standing);
        Assert.Contains("`src/**`", standing);
        Assert.Contains("`tests/**`", standing);
        Assert.Contains($"- `{name}`: `implement` by `", standing);
    }

    [Fact]
    public void The_docs_workflow_shows_the_documentation_it_writes_and_not_src()
    {
        var standing = Standing("docs");

        Assert.Contains("`docs` (writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md`, `docs/salon/README.md`)", standing);
        Assert.DoesNotContain("`src/**`", standing);
    }

    [Fact]
    public void A_repository_workflow_with_overlapping_scopes_shows_the_distinct_union_in_order()
    {
        Workflow("two.json", Json(Author("a", "src/**", "docs/**"), Author("b", "docs/**", "lib/**")));

        Assert.Contains("`two.json` (writes `src/**`, `docs/**`, `lib/**`)", Standing("two.json"));
    }

    [Fact]
    public void A_repository_workflow_that_only_verifies_writes_nothing()
    {
        Workflow("look.json", Json(VerifyStep("v", "v")));

        Assert.Contains("`look.json` (writes nothing)", Standing("look.json"));
    }

    [Fact]
    public void Only_author_steps_count_toward_what_a_workflow_writes()
    {
        Workflow("mixed.json", Json(Author("a", "src/**"), VerifyStep("v", "a")));

        Assert.Contains("`mixed.json` (writes `src/**`)", Standing("mixed.json"));
    }

    [Fact]
    public void A_missing_workflow_file_leaves_the_name_bare()
    {
        var standing = Standing("absent.json");

        Assert.Contains("`absent.json`.", standing);
        Assert.DoesNotContain("`absent.json` (", standing);
    }

    [Theory]
    [InlineData("not json at all {")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"id\":\"w\",\"steps\":[{\"id\":\"a\",\"kind\":\"Nonsense\"}]}")]
    [InlineData("{\"id\":\"w\",\"steps\":[null]}")]
    public void A_file_that_is_invalid_or_not_a_workflow_leaves_the_name_bare_and_does_not_throw(string content)
    {
        Workflow("bad.json", content);

        var standing = Standing("bad.json", "direct");

        Assert.Contains("`bad.json`, `direct` (writes ", standing);
    }

    [Fact]
    public void A_valid_workflow_with_no_steps_writes_nothing()
    {
        Workflow("empty.json", "{\"id\":\"w\"}");

        Assert.Contains("`empty.json` (writes nothing)", Standing("empty.json"));
    }

    [Fact]
    public void A_workflow_name_that_is_a_folder_leaves_the_name_bare_and_does_not_throw()
    {
        Directory.CreateDirectory(Path.Combine(WorkflowsFolder, "dir.json"));

        Assert.Contains("`dir.json`.", Standing("dir.json"));
    }

    [Fact]
    public void One_unreadable_workflow_does_not_hide_the_others()
    {
        Workflow("good.json", Json(Author("a", "x/**")));
        Workflow("bad.json", "{");

        Assert.Contains("`bad.json`, `good.json` (writes `x/**`)", Standing("bad.json", "good.json"));
    }

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }
}
