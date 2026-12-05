using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Eval.Tests;

public enum MadeTag
{
    [JsonStringEnumMemberName("regression")]
    Regression,

    [JsonStringEnumMemberName("failure-mode")]
    FailureMode,
}

public sealed record MadeProbe : EvalCase
{
    public required string Pair { get; init; }
    public required bool Act { get; init; }
}

public sealed record MadeReview : EvalCase
{
    public required string Task { get; init; }
    public string? Fault { get; init; }
}

public sealed record MadeTask : EvalCase
{
    public required MadeTag Tag { get; init; }
}

public sealed class CaseReaderTests : IDisposable
{
    private readonly TempFolder _cases = new();

    private readonly CaseReader _reader = new CaseReader().Knowing<MadeProbe>("probe").Knowing<MadeReview>("review").Knowing<MadeTask>("task");

    public void Dispose() => _cases.Dispose();

    [Fact]
    public void A_case_is_read_as_its_kind_and_named_by_its_path()
    {
        _cases.Write("owner/brief.case.json", """
            {
              // comments are allowed
              "kind": "probe", "tokens": 40000, "pair": "brief", "act": true,
            }
            """);
        _cases.Write("review/logic.case.json", """{ "kind": "review", "tokens": 5, "task": "Add a sum.", "fault": "wrong logic" }""");
        _cases.Write("tasks/crash.case.json", """{ "kind": "task", "tokens": 5, "tag": "failure-mode" }""");
        _cases.Write("tasks/other.json", "not a case");

        var read = _reader.ReadAll(_cases.Path);

        Assert.Equal(["owner/brief", "review/logic", "tasks/crash"], read.Select(c => c.Name));
        var probe = Assert.IsType<MadeProbe>(read[0]);
        Assert.Equal(("probe", 40000L, "brief", true), (probe.Kind, probe.Tokens, probe.Pair, probe.Act));
        Assert.Equal("wrong logic", Assert.IsType<MadeReview>(read[1]).Fault);
        Assert.Equal(MadeTag.FailureMode, Assert.IsType<MadeTask>(read[2]).Tag);
    }

    [Theory]
    [InlineData("""[1]""", "names its kind")]
    [InlineData("""{ "tokens": 5 }""", "names its kind")]
    [InlineData("""{ "kind": "poem", "tokens": 5 }""", "not a kind of case")]
    [InlineData("""{ "kind": "task", "tag": "regression" }""", "tokens")]
    [InlineData("""{ "kind": "task", "tokens": 0, "tag": "regression" }""", "greater than zero")]
    [InlineData("""{ "kind": "task", "tokens": 5 }""", "tag")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tag": "regression", "tokns": 6 }""", "tokns")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tokens": 6, "tag": "regression" }""", "tokens")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tag": "regression", "uses": null }""", "uses")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tag": "regression", "uses": [""] }""", "empty or null")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tag": "regression", "uses": ["missing"] }""", "does not exist")]
    [InlineData("""{ "kind": "task", "tokens": 5, "tag": "regression", "uses": [".."] }""", "outside the folder")]
    public void A_case_file_that_is_not_in_form_is_refused_by_name(string json, string why)
    {
        _cases.Write("broken.case.json", json);

        var refused = Assert.Throws<JsonException>(() => _reader.ReadAll(_cases.Path));

        Assert.Contains("'broken'", refused.Message);
        Assert.Contains(why, refused.Message);
    }

    [Fact]
    public void A_cases_mark_changes_with_its_file_and_with_what_it_uses()
    {
        const string json = """{ "kind": "task", "tokens": 5, "tag": "regression", "uses": ["../repository"] }""";
        _cases.Write("tasks/one.case.json", json);
        _cases.Write("repository/src/a.cs", "one\n");
        var first = Mark();

        _cases.Write("repository/src/a.cs", "one\r\n");
        Assert.Equal(first, Mark());

        _cases.Write("repository/src/a.cs", "two\n");
        var used = Mark();
        Assert.NotEqual(first, used);

        _cases.Write("repository/src/b.cs", "");
        var added = Mark();
        Assert.NotEqual(used, added);

        _cases.Write("tasks/one.case.json", json.Replace("5", "6"));
        Assert.NotEqual(added, Mark());

        string Mark() => Assert.Single(_reader.ReadAll(_cases.Path)).Mark;
    }

    [Fact]
    public void A_folder_that_does_not_exist_holds_no_case() =>
        Assert.Empty(_reader.ReadAll(Path.Combine(_cases.Path, "none")));
}
