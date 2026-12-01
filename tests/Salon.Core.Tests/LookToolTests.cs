using System.Text.Json;

namespace Salon.Core.Tests;

public class LookToolTests
{
    private const string Served = """
        {
          "checks": { "build": "make" },
          "tools": { "look": { "serve": "serve --mock {view} --port {port}", "env": { "SALON_HOME": "{home}" }, "settle": 6, "claims": { "cpus": 2 } } }
        }
        """;

    private static SalonConfig Config(string json = Served) => SalonJson.ParseConfig(json);

    private static string Look(string settings) => $$"""{ "tools": { "look": {{settings}} } }""";

    [Fact]
    public void Look_is_offered_only_where_the_project_says_how_its_page_is_served()
    {
        Assert.Equal(["build", "report", "look"], ToolCommands.Available(Config()));
        Assert.Equal(["build", "report"], ToolCommands.Available(Config("""{ "checks": { "build": "make" } }""")));
        Assert.Equal(["look"], ToolCommands.Available(Config(Look("""{ "serve": "s {port}" }"""))));
    }

    [Fact]
    public void A_call_becomes_the_command_with_its_view_and_the_paths_with_sizes_by_default()
    {
        var request = ToolCommands.Looking(Config(), ["plans", "", "", "", "/plane", "/list?at=x"]).Request!;

        Assert.Equal("serve --mock plans --port {port}", request.Serve);
        Assert.Equal("{home}", request.Env["SALON_HOME"]);
        Assert.Equal(["/plane", "/list?at=x"], request.Paths);
        Assert.Equal((1440, 900, false, 6), (request.Width, request.Height, request.Dark, request.Settle));
        Assert.Null(request.Browser);
    }

    [Fact]
    public void Dark_and_a_size_are_taken_and_settle_has_a_default()
    {
        var request = ToolCommands.Looking(Config(Look("""{ "serve": "s {port}", "browser": "/b" }""")), ["", "TRUE", "800", "600", "/"]).Request!;

        Assert.Equal((800, 600, true, LookTool.DefaultSettle), (request.Width, request.Height, request.Dark, request.Settle));
        Assert.Equal("/b", request.Browser);
    }

    [Theory]
    [InlineData(new[] { "", "", "", "", "/a" }, "Give a view")]
    [InlineData(new[] { "a b", "", "", "", "/a" }, "is not a view")]
    [InlineData(new[] { "a&b", "", "", "", "/a" }, "is not a view")]
    [InlineData(new[] { "v", "", "100", "", "/a" }, "width")]
    [InlineData(new[] { "v", "", "", "9999", "/a" }, "height")]
    [InlineData(new[] { "v", "", "x", "", "/a" }, "width")]
    [InlineData(new[] { "v", "", "", "" }, "Give 1 to 6 paths; 0")]
    [InlineData(new[] { "v", "", "", "", "/1", "/2", "/3", "/4", "/5", "/6", "/7" }, "Give 1 to 6 paths; 7")]
    [InlineData(new[] { "v", "", "", "", "plane" }, "is not a path")]
    [InlineData(new[] { "v", "", "", "", "//other.example/x" }, "is not a path")]
    [InlineData(new[] { "v", "", "", "", "http://other.example/x" }, "is not a path")]
    [InlineData(new[] { "v", "", "", "", "/a b" }, "is not a path")]
    [InlineData(new[] { "v", "", "", "", "/a\\b" }, "is not a path")]
    public void A_call_that_is_not_well_made_is_refused_with_the_reason(string[] given, string reason)
    {
        var plan = ToolCommands.Looking(Config(), given);

        Assert.Null(plan.Request);
        Assert.Contains(reason, plan.Refusal);
    }

    [Fact]
    public void A_view_is_refused_where_the_command_takes_none_and_a_look_where_none_is_served()
    {
        Assert.Contains("takes no view", ToolCommands.Looking(Config(Look("""{ "serve": "s {port}" }""")), ["v", "", "", "", "/"]).Refusal);
        Assert.Contains("serves no page", ToolCommands.Looking(Config("{}"), ["", "", "", "", "/"]).Refusal);
    }

    [Theory]
    [InlineData("""{ "serve": "s" }""", "{port}")]
    [InlineData("""{ "serve": "  " }""", "{port}")]
    [InlineData("""{ "env": { "A": "b" } }""", "{port}")]
    [InlineData("""{ "serve": "s {port}", "env": { "A B": "c" } }""", "not the name of a variable")]
    [InlineData("""{ "serve": "s {port}", "env": { "A": null } }""", "null")]
    [InlineData("""{ "serve": "s {port}", "settle": 61 }""", "settle")]
    [InlineData("""{ "serve": "s {port}", "settle": -1 }""", "settle")]
    [InlineData("""{ "serve": "s {port}", "browser": " " }""", "browser")]
    [InlineData("""{ "serve": "s {port}\u0007" }""", "control character")]
    [InlineData("""{ "serve": "s {port}", "claims": { "cows": 1 } }""", "tools.look")]
    public void Settings_that_cannot_be_carried_out_are_refused_on_load(string settings, string reason)
    {
        var error = Assert.ThrowsAny<JsonException>(() => Config(Look(settings)));

        Assert.Contains(reason, error.Message);
    }

    [Fact]
    public void The_settings_are_written_back_as_given_and_a_call_claims_what_they_say()
    {
        var config = Config();

        var again = SalonJson.ParseConfig(SalonJson.Serialize(config));

        Assert.Equal("serve --mock {view} --port {port}", again.Tools.Look!.Serve);
        Assert.Equal("{home}", again.Tools.Look.Env["SALON_HOME"]);
        Assert.Equal(6, again.Tools.Look.Settle);
        Assert.Equal(2, ToolCommands.Claims(again, ToolCommands.Look)["cpus"]);
        Assert.Empty(ToolCommands.Claims(Config(Look("""{ "serve": "s {port}" }""")), ToolCommands.Look));
        Assert.DoesNotContain("\"look\"", SalonJson.Serialize(Config("{}")));
    }

    [Fact]
    public void The_prompt_says_what_look_does_and_names_the_view_only_where_there_is_one()
    {
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        string Prompt(SalonConfig config) => PromptBuilder.Build(step, 1, new TaskState(), [], null, ["build", "look"], false, config);

        var withView = Prompt(Config());
        var without = Prompt(Config(Look("""{ "serve": "s {port}" }""")));

        Assert.Contains("- `look` takes pictures of pages", withView);
        Assert.Contains("`view`", withView);
        Assert.Contains("read a file to see it", withView);
        Assert.Contains("- `look` takes pictures of pages", without);
        Assert.DoesNotContain("`view`", without);
    }
}
