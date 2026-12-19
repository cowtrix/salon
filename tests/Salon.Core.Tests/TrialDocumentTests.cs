using System.Security.Cryptography;
using System.Text;

namespace Salon.Core.Tests;

public sealed class TrialDocumentTests
{
    private const string File = "trial.json";

    private const string Plugin = """{ "id": "alternative", "revision": "1", "requires": [], "review": { "step": "review", "model": "other" } }""";

    private const string Profile = """{ "id": "second", "parent": "default", "enable": ["alternative"] }""";

    private static string Document(string plugins = Plugin, string profiles = Profile) =>
        $$"""{ "version": 1, "plugins": [{{plugins}}], "profiles": [{{profiles}}] }""";

    private static TrialReading Parse(string json) => TrialDocument.Parse(Encoding.UTF8.GetBytes(json), File);

    private static TrialDocument Valid(string json)
    {
        var reading = Parse(json);
        Assert.Null(reading.Diagnostic);
        return reading.Document!;
    }

    private static string Sha256(string canonical) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();

    [Fact]
    public void The_plans_example_is_read_with_every_value_source_and_digest()
    {
        var document = Valid(Document());

        var plugin = Assert.Single(document.Plugins);
        Assert.Equal("alternative", plugin.Id);
        Assert.Equal("1", plugin.Revision);
        Assert.Empty(plugin.Requires);
        Assert.Equal(new ReviewChoice("review", "other"), plugin.Review);
        Assert.Equal(new DeclarationSource(File, DeclarationKind.Plugin, "alternative"), plugin.Source);
        Assert.Equal(Sha256("""{"id":"alternative","requires":[],"review":{"model":"other","step":"review"},"revision":"1"}"""), plugin.Digest);

        var profile = Assert.Single(document.Profiles);
        Assert.Equal("second", profile.Id);
        Assert.Equal("default", profile.Parent);
        Assert.Equal(["alternative"], profile.Enable);
        Assert.Equal("1", profile.Revision);
        Assert.Equal(new DeclarationSource(File, DeclarationKind.Profile, "second"), profile.Source);
        Assert.Equal(Sha256("""{"enable":["alternative"],"id":"second","parent":"default"}"""), profile.Digest);
    }

    [Fact]
    public void The_shipped_profile_needs_no_file()
    {
        var root = ProfileDeclaration.Default;

        Assert.Equal("default", root.Id);
        Assert.Null(root.Parent);
        Assert.Empty(root.Enable);
        Assert.Equal("1", root.Revision);
        Assert.Equal("builtin:default", root.Source.File);
        Assert.Equal("""{"enable":[],"id":"default","parent":null}""", Encoding.UTF8.GetString(root.Canonical()));
        Assert.Equal(Sha256("""{"enable":[],"id":"default","parent":null}"""), root.Digest);
    }

    [Fact]
    public void Empty_arrays_make_an_empty_trial()
    {
        var document = Valid(Document("", ""));

        Assert.Empty(document.Plugins);
        Assert.Empty(document.Profiles);
    }

    [Fact]
    public void Values_are_kept_verbatim_and_canonical_bytes_use_the_default_escaping()
    {
        var plugin = Valid(Document("""{ "id": "p", "revision": " a+b ", "requires": ["z", "A"], "review": { "step": " é ", "model": "codex/gpt<5>" } }""", "")).Plugins[0];

        Assert.Equal(" a+b ", plugin.Revision);
        Assert.Equal(new ReviewChoice(" é ", "codex/gpt<5>"), plugin.Review);
        Assert.Equal(
            """{"id":"p","requires":["A","z"],"review":{"model":"codex/gpt\u003C5\u003E","step":" \u00E9 "},"revision":" a\u002Bb "}""",
            Encoding.UTF8.GetString(plugin.Canonical()));
    }

    [Fact]
    public void A_leading_byte_order_mark_is_passed_over()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(Document())];

        Assert.NotNull(TrialDocument.Parse(bytes, File).Document);
    }

    [Fact]
    public void Digests_do_not_depend_on_key_order_reference_order_layout_or_position()
    {
        var first = Valid(Document(
            """{ "id": "a", "revision": "1", "requires": ["b", "c"], "review": { "step": "s", "model": "m" } }""",
            """{ "id": "p", "parent": "default", "enable": ["a", "b"] }"""));
        var second = Valid("""
            {"profiles":[{"id":"o","parent":"default","enable":[]},
                         {"enable":["b","a"],   "parent":"default","id":"p"}],
             "plugins":[{"id":"A","revision":"1","requires":[],"review":{"step":"s","model":"m"}},
                        {"review":{"model":"m","step":"s"},"requires":["c","b"],"revision":"1","id":"a"}],"version":1}
            """);

        Assert.Equal(first.Plugins[0].Digest, second.Plugins.Single(p => p.Id == "a").Digest);
        Assert.Equal(first.Profiles[0].Digest, second.Profiles.Single(p => p.Id == "p").Digest);
    }

    [Theory]
    [InlineData("\"alternative\", \"revision\"", "\"another\", \"revision\"")]
    [InlineData("\"revision\": \"1\"", "\"revision\": \"2\"")]
    [InlineData("\"requires\": []", "\"requires\": [\"x\"]")]
    [InlineData("\"step\": \"review\"", "\"step\": \"check\"")]
    [InlineData("\"model\": \"other\"", "\"model\": \"Other\"")]
    public void A_changed_plugin_field_changes_its_digest(string field, string changed) =>
        Assert.NotEqual(
            Valid(Document()).Plugins[0].Digest,
            Valid(Document(Plugin.Replace(field, changed, StringComparison.Ordinal))).Plugins[0].Digest);

    [Theory]
    [InlineData("\"second\"", "\"third\"")]
    [InlineData("\"default\"", "\"Default\"")]
    [InlineData("[\"alternative\"]", "[]")]
    public void A_changed_profile_field_changes_its_digest(string field, string changed) =>
        Assert.NotEqual(
            Valid(Document()).Profiles[0].Digest,
            Valid(Document(profiles: Profile.Replace(field, changed, StringComparison.Ordinal))).Profiles[0].Digest);

    [Fact]
    public void A_plugin_and_a_profile_may_share_an_id_and_ids_are_case_sensitive()
    {
        var document = Valid(Document(Plugin, """{ "id": "alternative", "parent": "nowhere", "enable": ["undeclared"] }, { "id": "Default", "parent": "default", "enable": [] }"""));

        Assert.Equal(["Default", "alternative"], document.Profiles.Select(p => p.Id));
    }

    [Theory]
    [InlineData("""{ "version": 1, "plugins": [], "plugins": [], "profiles": [] }""", "$")]
    [InlineData("""{ "version": 1, "plugins": [{ "id": "a", "\u0069d": "a" }], "profiles": [] }""", "$.plugins[0]")]
    [InlineData("""{ "version": 1, "plugins": [{ "review": { "step": "a", "step": "a" } }], "profiles": [] }""", "$.plugins[0].review")]
    [InlineData("""{ "version": 2, "Zq9MARKERzq9": [{ "Zq9MARKERzq9": 1, "Zq9MARKER\u007Aq9": 1 }] }""", "$")]
    public void A_repeated_key_is_refused_at_any_depth(string json, string path) => Refused(json, path, "repeats");

    [Theory]
    [InlineData("[]", "$", "object")]
    [InlineData("""{ "plugins": [], "profiles": [] }""", "$.version", "required")]
    [InlineData("""{ "version": "1", "plugins": [], "profiles": [] }""", "$.version", "not supported")]
    [InlineData("""{ "version": 1.0, "plugins": [], "profiles": [] }""", "$.version", "not supported")]
    [InlineData("""{ "version": 2, "extends": [] }""", "$.version", "not supported")]
    [InlineData("""{ "version": 1, "plugins": [] }""", "$.profiles", "required")]
    [InlineData("""{ "version": 1, "plugins": [], "profiles": [], "Zq9MARKERzq9": 1 }""", "$", "unknown field")]
    [InlineData("""{ "version": 1, "plugins": {}, "profiles": [] }""", "$.plugins", "array")]
    [InlineData("""{ "version": 1, "plugins": [], "profiles": "Zq9MARKERzq9" }""", "$.profiles", "array")]
    public void A_bad_root_is_refused(string json, string path, string problem) => Refused(json, path, problem);

    [Theory]
    [InlineData("\"revision\": \"1\",", "", "$.plugins[0].revision", "required")]
    [InlineData("\"revision\": \"1\",", "\"revision\": 1,", "$.plugins[0].revision", "string")]
    [InlineData("\"revision\": \"1\",", "\"revision\": \"  \",", "$.plugins[0].revision", "blank")]
    [InlineData("\"requires\": []", "\"requires\": \"a\"", "$.plugins[0].requires", "array")]
    [InlineData("\"requires\": []", "\"requires\": [1]", "$.plugins[0].requires[0]", "string")]
    [InlineData("\"requires\": []", "\"requires\": [\"a\", \"a\"]", "$.plugins[0].requires[1]", "repeats 'a'")]
    [InlineData("\"requires\": []", "\"requires\": [\"a\\n\"]", "$.plugins[0].requires[0]", "id")]
    [InlineData("\"requires\": []", "\"requires\": [], \"command\": \"Zq9MARKERzq9\"", "$.plugins[0]", "unknown field")]
    [InlineData("\"model\": \"other\"", "\"model\": \"other\", \"path\": \"Zq9MARKERzq9\"", "$.plugins[0].review", "unknown field")]
    [InlineData("\"model\": \"other\"", "\"model\": null", "$.plugins[0].review.model", "string")]
    [InlineData(", \"model\": \"other\"", "", "$.plugins[0].review.model", "required")]
    [InlineData("\"step\": \"review\"", "\"step\": \"\"", "$.plugins[0].review.step", "blank")]
    [InlineData("{ \"step\": \"review\", \"model\": \"other\" }", "[]", "$.plugins[0].review", "object")]
    [InlineData("\"alternative\", \"revision\"", "\"1Zq9MARKERzq9\", \"revision\"", "$.plugins[0].id", "id")]
    public void A_bad_plugin_is_refused_though_no_profile_enables_it(string field, string changed, string path, string problem) =>
        Refused(Document(Plugin.Replace(field, changed, StringComparison.Ordinal), ""), path, problem);

    [Theory]
    [InlineData("\"parent\": \"default\",", "", "$.profiles[0].parent", "required")]
    [InlineData("\"default\"", "null", "$.profiles[0].parent", "string")]
    [InlineData("\"default\"", "\"Zq9MARKERzq9!\"", "$.profiles[0].parent", "id")]
    [InlineData("[\"alternative\"]", "[\"a\", \"a\"]", "$.profiles[0].enable[1]", "repeats 'a'")]
    [InlineData("[\"alternative\"]", "null", "$.profiles[0].enable", "array")]
    [InlineData("\"second\"", "2", "$.profiles[0].id", "string")]
    [InlineData("\"second\"", "\"default\"", "$.profiles[0].id", "cannot be redefined")]
    [InlineData("\"enable\"", "\"Zq9MARKERzq9\": 1, \"enable\"", "$.profiles[0]", "unknown field")]
    public void A_bad_profile_is_refused(string field, string changed, string path, string problem) =>
        Refused(Document(profiles: Profile.Replace(field, changed, StringComparison.Ordinal)), path, problem);

    [Fact]
    public void An_id_declared_twice_in_one_list_is_refused()
    {
        Refused(Document($"{Plugin}, {Plugin}"), "$.plugins[1].id", "more than once");
        Refused(Document(profiles: $"{Profile}, {Profile}"), "$.profiles[1].id", "more than once");
    }

    [Theory]
    [InlineData("""{ "version": 1, "plugins": [], "profiles": [], }""")]
    [InlineData("""{ "version": 1, /* Zq9MARKERzq9 */ "plugins": [], "profiles": [] }""")]
    [InlineData("""{ "version": Zq9MARKERzq9 }""")]
    [InlineData("""{ "version": 1, "plugins": [], "profiles": [] } Zq9MARKERzq9""")]
    [InlineData("")]
    public void Malformed_json_is_refused(string json) => Refused(json, "$", "not valid JSON");

    [Fact]
    public void Text_that_cannot_be_decoded_is_refused()
    {
        byte[] invalid = [.. "{\"version\":1,\"plugins\":[],\"profiles\":[],\"x\":\""u8, 0xFF, .. "\"}"u8];
        Assert.Contains("UTF-8", TrialDocument.Parse(invalid, File).Diagnostic!.Problem, StringComparison.Ordinal);

        Refused(Document(Plugin.Replace("\"other\"", "\"\\ud800\"", StringComparison.Ordinal)), "$.plugins[0].review.model", "Unicode");
        Refused("""{ "\ud800": 1 }""", "$", "Unicode");
    }

    private static void Refused(string json, string path, string problem)
    {
        var reading = Parse(json);

        Assert.Null(reading.Document);
        Assert.Equal(File, reading.Diagnostic!.File);
        Assert.Equal(path, reading.Diagnostic.Path);
        Assert.Contains(problem, reading.Diagnostic.Problem, StringComparison.Ordinal);
        Assert.DoesNotContain("MARKER", reading.Diagnostic.ToString(), StringComparison.Ordinal);
    }
}
