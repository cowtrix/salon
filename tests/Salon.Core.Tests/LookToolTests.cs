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
    [InlineData("100", "100", 320, 240)]
    [InlineData("-1", "0", 320, 240)]
    [InlineData("9999", "9999", 3840, 2160)]
    public void A_size_outside_its_range_is_taken_as_the_nearest_bound_and_said(string width, string height, int wide, int high)
    {
        var request = ToolCommands.Looking(Config(), ["v", "", width, height, "/a"]).Request!;

        Assert.Equal((wide, high), (request.Width, request.Height));
        Assert.Contains($"{wide} was used", request.Resized);
        Assert.Contains($"{high} was used", request.Resized);
    }

    [Fact]
    public void A_size_at_a_bound_is_taken_as_given_and_nothing_is_said_of_it() =>
        Assert.Null(ToolCommands.Looking(Config(), ["v", "", "320", "2160", "/a"]).Request!.Resized);

    [Theory]
    [InlineData(new[] { "", "", "", "", "/a" }, "Give a view")]
    [InlineData(new[] { "a b", "", "", "", "/a" }, "is not a view")]
    [InlineData(new[] { "v", "", "x", "", "/a" }, "width")]
    [InlineData(new[] { "v", "", "", "600.5", "/a" }, "height")]
    [InlineData(new[] { "v", "", "", "" }, "Give 1 to 6 paths; 0")]
    [InlineData(new[] { "v", "", "", "", "/1", "/2", "/3", "/4", "/5", "/6", "/7" }, "Give 1 to 6 paths; 7")]
    [InlineData(new[] { "v", "", "", "", "plane" }, "is not a path")]
    [InlineData(new[] { "v", "", "", "", "//other.example/x" }, "is not a path")]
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

    private static LookPlan Stepping(string steps, params string[] paths) =>
        ToolCommands.Looking(Config(), ["v", "", "", "", .. paths.Length > 0 ? paths : ["/a"], ToolCommands.StepsPrefix + steps]);

    private static string Times(int count, string step) => $"[{string.Join(',', Enumerable.Repeat(step, count))}]";

    [Fact]
    public void Steps_are_read_with_what_each_needs_and_are_no_path()
    {
        var request = Stepping("""
            [{"do":"click","name":"Pin","role":"button"},{"do":"hover","css":"#a"},{"do":"type","text":"hi"},
             {"do":"type","text":"","name":"Words"},{"do":"press","key":"Shift+Tab"},{"do":"wheel","css":"#a","by":[0,-120.5]},
             {"do":"drag","name":"Pin","by":[30,4]},{"do":"wait","ms":10000},{"do":"picture"},
             {"do":"press","key":"Tab","times":1},{"do":"press","key":"Tab","times":100},{"do":"focus"}]
            """, "/a", "/b").Request!;

        Assert.Equal(["/a", "/b"], request.Paths);
        Assert.Equal(
            [
                new LookStep("click") { Target = new LookTarget("Pin", "button", null) },
                new LookStep("hover") { Target = new LookTarget(null, null, "#a") },
                new LookStep("type") { Text = "hi" },
                new LookStep("type") { Target = new LookTarget("Words", null, null) },
                new LookStep("press") { Key = "Shift+Tab" },
                new LookStep("wheel") { Target = new LookTarget(null, null, "#a"), By = (0, -120.5) },
                new LookStep("drag") { Target = new LookTarget("Pin", null, null), By = (30, 4) },
                new LookStep("wait") { Ms = 10000 },
                new LookStep("picture"),
                new LookStep("press") { Key = "Tab" },
                new LookStep("press") { Key = "Tab", Times = 100 },
                new LookStep("focus"),
            ],
            request.Steps);
    }

    [Fact]
    public void A_call_with_no_steps_has_none_and_a_logged_call_gives_its_view_and_paths_with_steps_or_without()
    {
        Assert.Empty(ToolCommands.Looking(Config(), ["v", "", "", "", "/a"]).Request!.Steps);
        Assert.Empty(Stepping("[]").Request!.Steps);
        foreach (var given in new string[][] { ["v", "", "", "", "/a", "/b"], ["v", "", "", "", "/a", "/b", """steps:[{"do":"picture"}]"""] })
        {
            var made = LookMade.Of(new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = ToolCommands.Look, Select = given });

            Assert.Equal("v", made.View);
            Assert.Equal(["/a", "/b"], made.Paths);
        }
    }

    [Theory]
    [InlineData("not json", "list of objects")]
    [InlineData("""{"do":"picture"}""", "list of objects")]
    [InlineData("""["picture"]""", "Step 1: a step is an object")]
    [InlineData("""[{"ms":1}]""", "`do` is missing")]
    [InlineData("""[{"do":"picture"},{"do":"swipe"}]""", "Step 2: 'swipe' is not something a step does")]
    [InlineData("""[{"do":1}]""", "`do` is text")]
    [InlineData("""[{"do":"click"}]""", "`click` needs a target")]
    [InlineData("""[{"do":"click","css":"a","role":"button"}]""", "`role` goes with `name`")]
    [InlineData("""[{"do":"click","name":"a","css":"a"}]""", "not both")]
    [InlineData("""[{"do":"click","name":""}]""", "`name` is text that is not empty")]
    [InlineData("""[{"do":"click","name":"a","by":[1,1]}]""", "`click` takes no `by`")]
    [InlineData("""[{"do":"click","name":"a","name":"b"}]""", "given twice")]
    [InlineData("""[{"do":"type","name":"a"}]""", "`type` needs `text`")]
    [InlineData("""[{"do":"press"}]""", "`press` needs `key`")]
    [InlineData("""[{"do":"press","key":"a","css":"a"}]""", "`press` takes no `css`")]
    [InlineData("""[{"do":"wheel","by":[1,1]}]""", "`wheel` needs a target")]
    [InlineData("""[{"do":"drag","css":"a"}]""", "`drag` needs `by`")]
    [InlineData("""[{"do":"drag","css":"a","by":[1]}]""", "`by` is two numbers")]
    [InlineData("""[{"do":"wheel","css":"a","by":["1",2]}]""", "`by` is two numbers")]
    [InlineData("""[{"do":"wait"}]""", "`wait` needs `ms`")]
    [InlineData("""[{"do":"wait","ms":0}]""", "from 1 to 10000")]
    [InlineData("""[{"do":"wait","ms":10001}]""", "from 1 to 10000")]
    [InlineData("""[{"do":"wait","ms":1.5}]""", "from 1 to 10000")]
    [InlineData("""[{"do":"picture","name":"a"}]""", "`picture` takes no `name`")]
    [InlineData("""[{"do":"press","key":"Tab","times":0}]""", "`times` is a whole number from 1 to 100")]
    [InlineData("""[{"do":"press","key":"Tab","times":101}]""", "`times` is a whole number from 1 to 100")]
    [InlineData("""[{"do":"press","key":"Tab","times":2.5}]""", "`times` is a whole number from 1 to 100")]
    [InlineData("""[{"do":"press","key":"Tab","times":"3"}]""", "`times` is a whole number from 1 to 100")]
    [InlineData("""[{"do":"click","name":"a","times":2}]""", "`click` takes no `times`")]
    [InlineData("""[{"do":"focus","name":"a"}]""", "`focus` takes no `name`")]
    public void Steps_that_are_not_well_made_are_refused_with_the_reason(string steps, string reason)
    {
        var plan = Stepping(steps);

        Assert.Null(plan.Request);
        Assert.Contains(reason, plan.Refusal);
    }

    [Fact]
    public void A_call_has_at_most_twenty_steps_and_gives_at_most_twelve_pictures_over_its_paths()
    {
        const string Wait = """{"do":"wait","ms":1}""";
        const string Picture = """{"do":"picture"}""";

        Assert.NotNull(Stepping(Times(20, Wait)).Request);
        Assert.Contains("at most 20 steps; 21", Stepping(Times(21, Wait)).Refusal);
        Assert.NotNull(Stepping(Times(12, Picture)).Request);
        Assert.Contains("at most 12 pictures", Stepping(Times(13, Picture)).Refusal);
        Assert.NotNull(Stepping(Times(4, Picture), "/a", "/b", "/c").Request);
        Assert.Contains("would give 15", Stepping(Times(5, Picture), "/a", "/b", "/c").Refusal);
        // The picture salon takes after a last step that is not one counts.
        Assert.NotNull(Stepping($"[{Picture},{Wait}]", "/1", "/2", "/3", "/4", "/5", "/6").Request);
        Assert.Contains("would give 18", Stepping($"[{Picture},{Picture},{Wait}]", "/1", "/2", "/3", "/4", "/5", "/6").Refusal);
    }

    [Theory]
    [InlineData("""{ "serve": "s" }""", "{port}")]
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
    public void The_settings_are_read_and_a_call_claims_what_they_say()
    {
        var config = Config();

        Assert.Equal("serve --mock {view} --port {port}", config.Tools.Look!.Serve);
        Assert.Equal("{home}", config.Tools.Look.Env["SALON_HOME"]);
        Assert.Equal(6, config.Tools.Look.Settle);
        Assert.Equal(2, ToolCommands.Claims(config, ToolCommands.Look)["cpus"]);
        Assert.Empty(ToolCommands.Claims(Config(Look("""{ "serve": "s {port}" }""")), ToolCommands.Look));
    }

    [Fact]
    public void The_prompt_lists_look_and_names_the_view_only_where_there_is_one()
    {
        var step = new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };
        string Prompt(SalonConfig config) => PromptBuilder.Build(step, 1, new TaskState(), [], null, ["build", "look"], false, config);

        var withView = Prompt(Config());
        var without = Prompt(Config(Look("""{ "serve": "s {port}" }""")));

        // The tool and its parameter, which an agent calls by these names.
        Assert.Contains("- `look`", withView);
        Assert.Contains("`view`", withView);
        Assert.Contains("- `look`", without);
        Assert.DoesNotContain("`view`", without);
    }
}
