using System.Text.Json;

namespace Salon.Core.Tests;

public class ToolCommandTests
{
    private const string Dotnet = """
        {
          "checks": { "build": "dotnet build", "test": "dotnet test" },
          "tools": { "test": { "selected": "dotnet test --filter {selection}", "each": "FullyQualifiedName~{name}", "join": "|" } }
        }
        """;

    private static SalonConfig Config(string json = Dotnet) => SalonJson.ParseConfig(json);

    private static ToolPlan Plan(SalonConfig config, string tool, params string[] select) =>
        ToolCommands.Plan(config, tool, select, windowsShell: true);

    [Fact]
    public void With_no_tool_settings_the_tools_use_the_checks_of_their_names()
    {
        var config = Config("""{ "checks": { "build": "make", "test": "make check" } }""");

        Assert.Equal(["build", "test", "report"], ToolCommands.Available(config));
        Assert.Equal(new ToolPlan("make", null), Plan(config, "build"));
        Assert.Equal(new ToolPlan("make check", null), Plan(config, "test"));
        Assert.Equal(10, config.ToolTimeoutMinutes);
    }

    [Fact]
    public void A_tool_command_replaces_the_check_and_a_tool_with_neither_is_not_offered()
    {
        var config = Config("""{ "checks": { "test": "dotnet test --no-build" }, "tools": { "test": { "command": "dotnet test" } } }""");

        Assert.Equal(["test", "report"], ToolCommands.Available(config));
        Assert.Equal("dotnet test", Plan(config, "test").CommandLine);
        Assert.Equal("There is no tool called 'build'.", Plan(config, "build").Refusal);
        Assert.Equal("There is no tool called 'shell'.", Plan(config, "shell").Refusal);
    }

    [Fact]
    public void Selected_names_are_joined_and_quoted_for_the_shell()
    {
        var config = Config();

        Assert.Equal(
            "dotnet test --filter \"FullyQualifiedName~HostTests|FullyQualifiedName~A.B_c\"",
            ToolCommands.Plan(config, "test", ["HostTests", "A.B_c"], windowsShell: true).CommandLine);
        Assert.Equal(
            "dotnet test --filter 'FullyQualifiedName~HostTests'",
            ToolCommands.Plan(config, "test", ["HostTests"], windowsShell: false).CommandLine);
    }

    private const string Within = """
        {
          "checks": { "test": "dotnet test --filter \"Tier!=process\"" },
          "tools": { "test": { "selected": "dotnet test --filter {selection}", "each": "FullyQualifiedName~{name}", "join": "|", "within": "Tier!=process&({selection})" } }
        }
        """;

    [Fact]
    public void Where_the_project_filters_selections_every_name_is_inside_the_filter_unless_every_tier_is_asked_for()
    {
        var config = Config(Within);

        Assert.Equal(
            "dotnet test --filter \"Tier!=process&(FullyQualifiedName~A|FullyQualifiedName~B)\"",
            Plan(config, "test", "A", "B").CommandLine);
        Assert.Equal(
            "dotnet test --filter \"FullyQualifiedName~A|FullyQualifiedName~B\"",
            Plan(config, "test", "A", "B", ToolCommands.EveryTier).CommandLine);
    }

    [Fact]
    public void Every_tier_without_a_selection_is_refused_only_where_the_project_filters_selections()
    {
        Assert.Contains("applies to a selection", Plan(Config(Within), "test", ToolCommands.EveryTier).Refusal);
        Assert.Equal("dotnet test", Plan(Config("""{ "checks": { "test": "dotnet test" } }"""), "test", ToolCommands.EveryTier).CommandLine);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("a\"b")]
    [InlineData("a|b")]
    [InlineData("a&b")]
    [InlineData("%PATH%")]
    [InlineData("$(id)")]
    [InlineData("a'b")]
    [InlineData("a`b")]
    [InlineData("a;b")]
    [InlineData("a>b")]
    [InlineData("a\nb")]
    [InlineData("é")]
    [InlineData("Outer+Inner")]
    public void A_name_with_anything_but_letters_digits_dot_and_underscore_is_refused(string name)
    {
        var plan = Plan(Config(), "test", "Good", name);

        Assert.Null(plan.CommandLine);
        Assert.Contains("is not a test name", plan.Refusal);
    }

    [Fact]
    public void Too_long_a_name_and_too_many_names_are_refused()
    {
        var config = Config();

        Assert.NotNull(Plan(config, "test", new string('a', 200)).CommandLine);
        Assert.Contains("is not a test name", Plan(config, "test", new string('a', 201)).Refusal);
        Assert.NotNull(Plan(config, "test", [.. Enumerable.Repeat("a", 60)]).CommandLine);
        Assert.Contains("At most 60 names", Plan(config, "test", [.. Enumerable.Repeat("a", 61)]).Refusal);
    }

    [Fact]
    public void A_selection_within_the_limit_of_names_whose_command_line_is_too_long_to_run_is_refused()
    {
        var plan = Plan(Config(), "test", [.. Enumerable.Repeat(new string('a', 200), 60)]);

        Assert.Null(plan.CommandLine);
        Assert.Contains("Select fewer names, or whole classes", plan.Refusal);
    }

    [Fact]
    public void Selection_is_refused_where_it_is_not_configured_and_on_build()
    {
        var plain = Config("""{ "checks": { "build": "make", "test": "make check" } }""");

        Assert.Contains("has not configured test selection", Plan(plain, "test", "A").Refusal);
        Assert.Equal("The build tool takes no selection.", Plan(Config(), "build", "A").Refusal);
    }

    [Theory]
    [InlineData("""{ "tools": { "test": { "selected": "dotnet test" } } }""", "exactly once")]
    [InlineData("""{ "tools": { "test": { "selected": "t {selection} {selection}" } } }""", "exactly once")]
    [InlineData("""{ "tools": { "build": { "selected": "b {selection}" } } }""", "Only tools.test")]
    [InlineData("""{ "tools": { "test": { "each": "x" } } }""", "each must contain {name}")]
    [InlineData("""{ "tools": { "test": { "each": "{name}{name}" } } }""", "each must contain {name}")]
    [InlineData("""{ "tools": { "test": { "each": "%{name}" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "each": "\"{name}" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "'" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "$" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "`" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "\\" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "^" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "test": { "join": "\u0000" } } }""", "U+0000")]
    [InlineData("""{ "tools": { "test": { "each": "{name}\n" } } }""", "U+000A")]
    [InlineData("""{ "tools": { "test": { "selected": "t \"{selection}\"" } } }""", "quote character")]
    [InlineData("""{ "tools": { "test": { "selected": "t '{selection}'" } } }""", "quote character")]
    [InlineData("""{ "tools": { "test": { "selected": "t {selection} `x`" } } }""", "quote character")]
    [InlineData("""{ "tools": { "test": { "selected": "t \"a b\" {selection}" } } }""", "quote character")]
    [InlineData("""{ "tools": { "test": { "selected": "t ^{selection}" } } }""", "space before")]
    [InlineData("""{ "tools": { "test": { "selected": "t \\{selection}" } } }""", "space before")]
    [InlineData("""{ "tools": { "test": { "selected": "t {selection}^" } } }""", "space before")]
    [InlineData("""{ "tools": { "test": { "selected": "{selection} t" } } }""", "space before")]
    [InlineData("""{ "tools": { "test": { "selected": "t --filter={selection}" } } }""", "space before")]
    [InlineData("""{ "tools": { "test": { "selected": "t\u0000 {selection}" } } }""", "control character")]
    [InlineData("""{ "tools": { "build": { "command": "a\u0000b" } } }""", "control character")]
    [InlineData("""{ "tools": { "test": { "within": "Tier!=process" } } }""", "exactly once")]
    [InlineData("""{ "tools": { "test": { "within": "({selection})&({selection})" } } }""", "exactly once")]
    [InlineData("""{ "tools": { "test": { "within": "a\"&{selection}" } } }""", "may not be used")]
    [InlineData("""{ "tools": { "build": { "within": "({selection})" } } }""", "Only tools.test")]
    [InlineData("""{ "tools": { "test": { "join": null } } }""", "null")]
    [InlineData("""{ "tools": { "test": null } }""", "null")]
    [InlineData("""{ "tools": null }""", "null")]
    [InlineData("""{ "tools": { "build": { "command": " " } } }""", "empty")]
    [InlineData("""{ "toolTimeoutMinutes": 0 }""", "toolTimeoutMinutes")]
    [InlineData("""{ "toolTimeoutMinutes": 10081 }""", "toolTimeoutMinutes")]
    public void Bad_tool_settings_are_rejected_when_the_configuration_is_read(string json, string expected)
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig(json));

        Assert.Contains(expected, error.Message);
    }

    [Fact]
    public void Tool_calls_in_a_log_change_nothing_in_the_state_replayed_from_it()
    {
        TaskEvent[] plain =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "direct", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 5, OutputTokens = 6, Seq = 3 },
        ];
        TaskEvent[] calls =
        [
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = ["A"], Seq = 4 },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 4, ExitCode = 1, Output = "x", ChangedPaths = ["a"], Seq = 5 },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "shell", Reason = "no", Seq = 6 },
        ];

        var without = TaskState.Fold(plain);
        var with = calls.Aggregate(without, (state, e) => state.Apply(e));

        Assert.Equal(without with { LastSeq = 6 }, with);
    }

    [Fact]
    public void Every_character_allowed_in_a_template_is_accepted()
    {
        var config = Config("""{ "checks": { "test": "t" }, "tools": { "test": { "selected": "t {selection}", "each": "(A ~= {name}, b-c._!)", "join": " & | " } } }""");

        Assert.Equal("t \"(A ~= X, b-c._!) & | (A ~= Y, b-c._!)\"", Plan(config, "test", "X", "Y").CommandLine);
    }
}
