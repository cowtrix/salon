using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Tools.Mcp.Tests;

[Trait("Tier", "process")]
public sealed class ServerTests : IAsyncLifetime
{
    private const string ListTools = """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""";

    private static readonly string[] EveryTool = ["add_budget", "add_plan_budget", "ask", "ask_change", "brief", "build", "cannot_do", "choose", "copy", "decline_change", "delete", "describe_change", "edit_file", "fetch", "hand_over", "leave_follow_up", "list_feedback", "list_files", "list_friction", "list_tasks", "listeners", "look", "mark_feedback", "mend", "move", "move_submodule", "name_task", "note", "pass_up", "plan_changes", "plan_note", "plan_step", "propose_change", "propose_task", "read_feedback", "read_file", "read_log", "read_sources", "report", "report_friction", "repository_state", "retry_task", "search_files", "send_report", "set_icon", "show_at_gate", "step_evidence", "task_changes", "task_status", "test", "update_task", "wait_on_task", "withdraw_change", "withdraw_draft"];

    private McpToolServer _server = null!;
    private readonly Recording _tools = new();
    private ToolEndpoint _endpoint = null!;

    public async Task InitializeAsync()
    {
        _server = await McpToolServer.StartAsync();
        _endpoint = _server.Register(_tools);
    }

    public async Task DisposeAsync() => await _server.DisposeAsync();

    private static Task<McpClient> Connect(ToolEndpoint endpoint) =>
        McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = endpoint.Address,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {endpoint.Token}" },
        }));

    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    /// <summary>A bare request, so that a test decides every header.</summary>
    private async Task<HttpStatusCode> Post(string? token, Action<HttpRequestMessage>? change = null, string? host = null)
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint.Address)
        {
            Content = new StringContent(ListTools, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (host is not null)
        {
            request.Headers.Host = host;
        }

        change?.Invoke(request);
        using var response = await http.SendAsync(request);
        return response.StatusCode;
    }

    [Theory]
    [InlineData("A.B")]
    [InlineData("""["A.B","C"]""")]
    public async Task A_list_of_names_given_as_text_reaches_the_tool(string select)
    {
        await using var client = await Connect(_endpoint);

        var tested = await client.CallToolAsync("test", new Dictionary<string, object?> { ["select"] = select });

        Assert.Equal("ran test " + (select == "A.B" ? "A.B" : "A.B,C"), Text(tested));
    }

    [Fact]
    public async Task A_number_for_a_list_is_refused_with_the_form_wanted_and_does_not_reach_the_tool()
    {
        await using var client = await Connect(_endpoint);

        var tested = await client.CallToolAsync("test", new Dictionary<string, object?> { ["select"] = 7 });

        Assert.Contains("list of strings", Text(tested));
        Assert.DoesNotContain("test", _tools.Calls);
    }

    // Only a started server shows how an argument binds.
    [Fact]
    public async Task A_change_that_names_one_request_by_its_number_alone_reaches_the_tool()
    {
        await using var client = await Connect(_endpoint);

        var proposed = await client.CallToolAsync("propose_change", new Dictionary<string, object?> { ["lines"] = "l", ["why"] = "w", ["request"] = 3 });

        Assert.Equal("ran propose_change l,w,,,3", Text(proposed));
    }

    [Fact]
    public async Task An_argument_that_cannot_be_bound_is_answered_with_the_tool_named()
    {
        await using var client = await Connect(_endpoint);

        var tested = await client.CallToolAsync("test", new Dictionary<string, object?> { ["select"] = new[] { "A" }, ["everyTier"] = "maybe" });

        Assert.Contains("The tool test could not read its arguments", Text(tested));
        Assert.DoesNotContain("test", _tools.Calls);
    }

    [Fact]
    public async Task A_client_with_the_token_lists_the_tools_and_calls_each()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var built = await client.CallToolAsync("build");
        var tested = await client.CallToolAsync("test", new Dictionary<string, object?> { ["select"] = new[] { "A.B", "C" } });
        var all = await client.CallToolAsync("test");
        await client.CallToolAsync("list_files");
        await client.CallToolAsync("edit_file", new Dictionary<string, object?> { ["path"] = "src/new.txt", ["before"] = "", ["after"] = "abc" });
        await client.CallToolAsync("read_file", new Dictionary<string, object?> { ["path"] = "docs/rules.md", ["part"] = 2 });
        await client.CallToolAsync("search_files", new Dictionary<string, object?> { ["query"] = "Dispatch", ["prefix"] = "docs/" });
        await client.CallToolAsync("search_files", new Dictionary<string, object?>
        {
            ["queries"] = new[] { "Desk", "Owner" }, ["include"] = "*.md", ["before"] = 1, ["after"] = 2, ["limit"] = 3, ["ignoreCase"] = true,
        });
        await client.CallToolAsync("read_file", new Dictionary<string, object?> { ["path"] = "a.md", ["after"] = "# Desk", ["count"] = 90 });
        await client.CallToolAsync("read_file", new Dictionary<string, object?> { ["path"] = "a.md", ["line"] = 4, ["lines"] = 2 });
        await client.CallToolAsync("read_file", new Dictionary<string, object?> { ["path"] = "a.md", ["whole"] = true });
        await client.CallToolAsync("test", new Dictionary<string, object?> { ["select"] = new[] { "A.B" }, ["everyTier"] = true });
        await client.CallToolAsync("move_submodule", new Dictionary<string, object?> { ["path"] = "Modules/X", ["commit"] = "origin/main" });

        Assert.Equal(EveryTool, tools.Select(t => t.Name).Order());
        Assert.Equal("ran build", Text(built));
        Assert.Equal("ran test A.B,C", Text(tested));
        Assert.Equal("ran test", Text(all));
        Assert.Equal(["build", "test A.B,C", "test", "list_files ", "edit_file src/new.txt,,abc", "read_file docs/rules.md,2", "search_files Dispatch,docs/",
            "search_files Desk,,1,2,3,True,*.md,Owner", "read_file a.md,after,# Desk,90", "read_file a.md,line,4,2", "read_file a.md,whole,1",
            $"test A.B,{ToolCommands.EveryTier}", "move_submodule Modules/X,origin/main"], _tools.Calls);
    }

    [Theory]
    [InlineData("""{"part":1,"line":4}""", "part and line do not go together.")]
    [InlineData("""{"whole":true,"part":1,"offset":9}""", "part and whole do not go with offset.")]
    [InlineData("""{"line":4,"lines":2,"after":"# Desk"}""", "line and lines do not go with after.")]
    [InlineData("""{"after":"# Desk","offset":9}""", "after and offset do not go together.")]
    [InlineData("""{"lines":2}""", "lines is given without line.")]
    [InlineData("""{"part":1,"lines":40}""", "lines is given without line, and does not go with part.")]
    [InlineData("""{"whole":true,"lines":2,"after":"# Desk","offset":9,"count":5}""", "lines is given without line, and does not go with whole, after, offset and count.")]
    public async Task A_read_with_arguments_that_clash_reaches_the_tool_naming_them(string arguments, string clash)
    {
        await using var client = await Connect(_endpoint);
        var given = JsonSerializer.Deserialize<Dictionary<string, object?>>(arguments)!;
        given["path"] = "a.md";

        await client.CallToolAsync("read_file", given);

        Assert.Equal([$"read_file a.md,clash,{clash}"], _tools.Calls);
    }

    [Theory]
    [InlineData("copy")]
    [InlineData("move")]
    public async Task The_copy_and_move_tools_pass_each_pair_as_its_from_path_then_its_to_path(string tool)
    {
        await using var client = await Connect(_endpoint);

        var pairs = JsonDocument.Parse("""[{"from":"a.png","to":"src/a.png"},{"to":"src/b","from":"art"}]""").RootElement;
        var listed = await client.CallToolAsync(tool, new Dictionary<string, object?> { ["pairs"] = pairs });
        var written = await client.CallToolAsync(tool, new Dictionary<string, object?> { ["pairs"] = pairs.GetRawText() });
        var flat = await client.CallToolAsync(tool, new Dictionary<string, object?> { ["pairs"] = new[] { "a.png", "src/a.png" } });

        Assert.Equal($"ran {tool} a.png,src/a.png,art,src/b", Text(listed));
        Assert.Equal(Text(listed), Text(written));
        Assert.Contains("list of pairs", Text(flat));
        Assert.Equal(2, _tools.Calls.Count);
    }

    [Fact]
    public async Task The_naming_tool_passes_the_name_then_the_icon_and_says_what_each_is()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var named = await client.CallToolAsync("name_task", new Dictionary<string, object?> { ["name"] = "Fix the login", ["icon"] = "🔧" });

        Assert.Equal("ran name_task Fix the login,🔧", Text(named));
        var tool = Assert.Single(tools, t => t.Name == "name_task");
        Assert.Equal(["icon", "name"], tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(["icon", "name"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order());
    }

    // A reviewer gives no verdict and may give no suggested act, and `show` is still to arrive fourth.
    [Fact]
    public async Task A_report_with_pictures_to_show_and_neither_verdict_nor_act_passes_them_fourth()
    {
        await using var client = await Connect(_endpoint);
        var show = JsonSerializer.Deserialize<JsonElement>("""[{"path":"a.png","caption":"A page."}]""");

        var sent = await client.CallToolAsync("send_report", new Dictionary<string, object?> { ["findings"] = Array.Empty<object>(), ["show"] = show });

        Assert.Equal($"ran send_report [],,,{show.GetRawText()}", Text(sent));
    }

    [Fact]
    public async Task The_report_tool_takes_a_test_a_call_and_log_all_optional_and_passes_them_on_in_order()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var asked = await client.CallToolAsync("report", new Dictionary<string, object?> { ["test"] = "A.B", ["call"] = 2, ["log"] = true });

        Assert.Equal("ran report A.B,2,true", Text(asked));
        var tool = Assert.Single(tools, t => t.Name == "report");
        Assert.Equal(["call", "log", "test"], tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order());
        Assert.False(tool.JsonSchema.TryGetProperty("required", out var required) && required.GetArrayLength() > 0);
    }

    [Fact]
    public async Task The_look_tool_needs_only_paths_and_passes_the_view_dark_and_size_before_them()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var plain = await client.CallToolAsync("look", new Dictionary<string, object?> { ["paths"] = new[] { "/a", "/b?c=d" } });
        var full = await client.CallToolAsync("look", new Dictionary<string, object?> { ["paths"] = new[] { "/a" }, ["view"] = "plans", ["dark"] = true, ["width"] = 800, ["height"] = 600 });

        Assert.Equal("ran look ,,,,/a,/b?c=d", Text(plain));
        Assert.Equal("ran look plans,true,800,600,/a", Text(full));
        var tool = Assert.Single(tools, t => t.Name == "look");
        Assert.Equal(["dark", "height", "paths", "steps", "view", "width"], tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(["paths"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!));
    }

    [Fact]
    public async Task The_look_tool_passes_steps_after_the_paths_whether_given_as_a_list_or_as_its_text()
    {
        await using var client = await Connect(_endpoint);

        var steps = JsonDocument.Parse("""[{"do":"picture"}]""").RootElement;
        var listed = await client.CallToolAsync("look", new Dictionary<string, object?> { ["paths"] = new[] { "/a" }, ["steps"] = steps });
        var written = await client.CallToolAsync("look", new Dictionary<string, object?> { ["paths"] = new[] { "/a" }, ["steps"] = """[{"do":"picture"}]""" });

        Assert.Equal("""ran look ,,,,/a,steps:[{"do":"picture"}]""", Text(listed));
        Assert.Equal(Text(listed), Text(written));
    }

    [Fact]
    public async Task The_cannot_do_tool_takes_one_required_reason_and_passes_it_on()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var said = await client.CallToolAsync("cannot_do", new Dictionary<string, object?> { ["reason"] = "src is read only" });

        Assert.Equal("ran cannot_do src is read only", Text(said));
        var tool = Assert.Single(tools, t => t.Name == "cannot_do");
        Assert.Equal(["reason"], tool.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["reason"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!));
    }

    [Fact]
    public async Task The_describe_change_tool_takes_one_required_text_and_passes_it_on()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var said = await client.CallToolAsync("describe_change", new Dictionary<string, object?> { ["text"] = "Adds a button." });

        Assert.Equal("ran describe_change Adds a button.", Text(said));
        var tool = Assert.Single(tools, t => t.Name == "describe_change");
        Assert.Equal(["text"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!));
    }

    [Fact]
    public async Task The_report_friction_tool_takes_one_required_text_and_passes_it_on()
    {
        await using var client = await Connect(_endpoint);

        var tools = await client.ListToolsAsync();
        var said = await client.CallToolAsync("report_friction", new Dictionary<string, object?> { ["text"] = "The look tool." });

        Assert.Equal("ran report_friction The look tool.", Text(said));
        var tool = Assert.Single(tools, t => t.Name == "report_friction");
        Assert.Equal(["text"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!));
    }

    [Fact]
    public async Task The_icon_tool_passes_on_the_emoji_it_is_given()
    {
        await using var client = await Connect(_endpoint);

        var said = await client.CallToolAsync("set_icon", new Dictionary<string, object?> { ["icon"] = "📤" });

        Assert.Equal("ran set_icon 📤", Text(said));
    }

    [Fact]
    public async Task The_question_tools_pass_on_their_parts_in_order_and_the_options_as_one_document()
    {
        await using var client = await Connect(_endpoint);

        var tools = (await client.ListToolsAsync()).ToDictionary(t => t.Name);
        var asked = await client.CallToolAsync("ask", new Dictionary<string, object?> { ["question"] = "Why?", ["background"] = "", ["blocks"] = "Step c" });
        var options = JsonDocument.Parse("""[{"label":"One","leadsTo":"here","costToUndo":"little"}]""").RootElement;
        var plain = await client.CallToolAsync("choose", new Dictionary<string, object?> { ["fork"] = "Which", ["options"] = options });
        var full = await client.CallToolAsync("choose", new Dictionary<string, object?>
        {
            ["fork"] = "Which", ["options"] = options, ["elevated"] = "a", ["why"] = "smaller", ["stake"] = "mine",
        });

        Assert.Equal("ran ask Why?,,Step c", Text(asked));
        Assert.Equal("""ran choose Which,[{"label":"One","leadsTo":"here","costToUndo":"little"}],,,""", Text(plain));
        Assert.Equal("""ran choose Which,[{"label":"One","leadsTo":"here","costToUndo":"little"}],a,smaller,mine""", Text(full));
        IEnumerable<string> Required(string tool) => tools[tool].JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order();
        Assert.Equal(["background", "blocks", "question"], Required("ask"));
        Assert.Equal(["fork", "options"], Required("choose"));
    }

    [Fact]
    public async Task The_plan_step_tool_passes_the_action_the_step_and_the_parts_as_one_document()
    {
        await using var client = await Connect(_endpoint);

        var tool = Assert.Single(await client.ListToolsAsync(), t => t.Name == "plan_step");
        var ticked = await client.CallToolAsync("plan_step", new Dictionary<string, object?> { ["action"] = "tick", ["step"] = "c" });
        var parts = JsonDocument.Parse("""[{"text":"One","built":true},{"text":"Two","after":["b"]}]""").RootElement;
        var split = await client.CallToolAsync("plan_step", new Dictionary<string, object?> { ["action"] = "split", ["step"] = "c", ["parts"] = parts });

        Assert.Equal("ran plan_step tick,c,", Text(ticked));
        Assert.Equal("""ran plan_step split,c,[{"text":"One","built":true},{"text":"Two","after":["b"]}]""", Text(split));
        Assert.Equal(["action", "step"], tool.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!).Order());
    }

    [Fact]
    public async Task Each_argument_of_a_proposal_arrives_in_the_field_of_its_name_and_one_left_out_as_null()
    {
        await using var client = await Connect(_endpoint);
        Dictionary<string, object?> Asked(params (string Name, object? Value)[] more) =>
            new Dictionary<string, object?>([.. new (string Name, object? Value)[] { ("name", "n"), ("description", "d"), ("budget", 0), ("why", "w"), ("writes", new[] { "x" }) }.Concat(more).Select(p => KeyValuePair.Create(p.Name, p.Value))]);
        var steps = System.Text.Json.JsonDocument.Parse("""[{"id":"approve","step":"approve"}]""").RootElement;
        var loops = System.Text.Json.JsonDocument.Parse("""[{"from":"b","backTo":"a","limit":2}]""").RootElement;

        var named = await client.CallToolAsync("propose_task", Asked(("workflow", "direct")));
        var choices = await client.CallToolAsync("propose_task", Asked(("workflow", "plan"), ("stepModels", new { plan = "two/deep" })));
        var blank = await client.CallToolAsync("propose_task", Asked(("workflow", "direct"), ("steps", null), ("loops", " ")));
        var both = await client.CallToolAsync("propose_task", Asked(("steps", steps), ("loops", loops)));
        var stepsOnly = await client.CallToolAsync("propose_task", Asked(("steps", steps)));
        var written = await client.CallToolAsync("propose_task", Asked(("steps", "[{\"id\":\"approve\",\"step\":\"approve\"}]")));

        var closing = await client.CallToolAsync("propose_task", Asked(("steps", "[],\"id\":\"reviewed\"")));
        var building = await client.CallToolAsync("propose_task", Asked(("workflow", "direct"), ("builds", "SAL-PL-3a, SAL-PL-3b")));
        var assembledBuilding = await client.CallToolAsync("propose_task", Asked(("steps", steps), ("builds", "SAL-PL-3a")));
        var rewriting = await client.CallToolAsync("propose_task", Asked(("workflow", "plan"), ("rewrites", "SAL-PL-4")));
        var assembledRewriting = await client.CallToolAsync("propose_task", Asked(("steps", steps), ("builds", " "), ("rewrites", "SAL-PL-4")));
        var reshaping = await client.CallToolAsync("propose_task", Asked(("workflow", "direct"), ("reshapes", "SAL-PL-4, SAL-PL-7")));
        var rights = JsonDocument.Parse("""{"plan":[{"name":"search"}]}""").RootElement;
        var granting = await client.CallToolAsync("propose_task", Asked(("workflow", "plan"), ("rights", rights)));
        var mending = await client.CallToolAsync("propose_task", Asked(("workflow", "direct"), ("mends", "SAL-PL-5c")));

        // A call that leaves `writes` out still reaches the engine, which says how to give it.
        var without = await client.CallToolAsync("propose_task", new Dictionary<string, object?> { ["name"] = "n", ["description"] = "d", ["budget"] = 0, ["why"] = "w", ["workflow"] = "direct" });

        var waiting = await client.CallToolAsync("propose_task", Asked(("workflow", "direct"), ("after", "SAL-TK-1")));
        var bare = await client.CallToolAsync("propose_task", new Dictionary<string, object?> { ["name"] = "n", ["description"] = "d", ["why"] = "w" });

        static ProposalArguments Arrived(CallToolResult result) => ProposalArguments.Read([Text(result)["ran propose_task ".Length..]])!;
        var given = new ProposalArguments { Name = "n", Description = "d", Budget = "0", Why = "w", Writes = "x" };
        var direct = given with { Workflow = "direct" };
        var plan = given with { Workflow = "plan" };
        const string Approve = """[{"id":"approve","step":"approve"}]""";
        var assembled = given with { Steps = Approve };

        Assert.Equal(new ProposalArguments { Name = "n", Description = "d", Why = "w" }, Arrived(bare));
        Assert.Equal(direct with { Writes = null }, Arrived(without));
        Assert.Equal(direct with { After = "SAL-TK-1" }, Arrived(waiting));
        Assert.Equal(direct with { Reshapes = "SAL-PL-4, SAL-PL-7" }, Arrived(reshaping));
        Assert.Equal(plan with { Rights = """{"plan":[{"name":"search"}]}""" }, Arrived(granting));
        Assert.Equal(direct with { Mends = "SAL-PL-5c" }, Arrived(mending));
        Assert.Equal(given with { Steps = "[],\"id\":\"reviewed\"" }, Arrived(closing));
        Assert.Equal(direct, Arrived(named));
        Assert.Equal(plan with { StepModels = """{"plan":"two/deep"}""" }, Arrived(choices));
        Assert.Equal(direct with { Builds = "SAL-PL-3a, SAL-PL-3b" }, Arrived(building));
        Assert.Equal(assembled with { Builds = "SAL-PL-3a" }, Arrived(assembledBuilding));
        Assert.Equal(plan with { Rewrites = "SAL-PL-4" }, Arrived(rewriting));
        Assert.Equal(assembled with { Builds = " ", Rewrites = "SAL-PL-4" }, Arrived(assembledRewriting));
        Assert.Equal(direct with { Loops = "" }, Arrived(blank));
        Assert.Equal(assembled with { Loops = """[{"from":"b","backTo":"a","limit":2}]""" }, Arrived(both));
        Assert.Equal(assembled, Arrived(stepsOnly));
        Assert.Equal(assembled, Arrived(written));
    }

    [Fact]
    public async Task The_desks_tools_are_listed_with_their_parameters()
    {
        await using var client = await Connect(_endpoint);

        var tools = (await client.ListToolsAsync()).ToDictionary(t => t.Name);

        string[] Parameters(string tool) => [.. tools[tool].JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name)];
        string[] Required(string tool) => [.. tools[tool].JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()!)];

        Assert.Empty(Parameters("list_tasks"));
        Assert.Equal(["step", "task"], Parameters("task_status").Order());
        Assert.Equal(["file", "task"], Parameters("task_changes").Order());
        Assert.Equal(["task"], Required("task_changes"));
        Assert.Equal(["task"], Required("task_status"));
        Assert.Equal(["after", "budget", "builds", "description", "loops", "mends", "name", "reshapes", "rewrites", "rights", "stepModels", "steps", "why", "workflow", "writes"], Parameters("propose_task").Order());
        // A Specialist may leave the budget out.
        Assert.Equal(["description", "name", "why", "writes"], Required("propose_task").Order());
        Assert.Contains("In place of `workflow` it may give `steps` and `loops`", tools["propose_task"].Description, StringComparison.Ordinal);
        Assert.Equal("integer", tools["propose_task"].JsonSchema.GetProperty("properties").GetProperty("budget").GetProperty("type").GetString());
        Assert.Equal(["before", "kind", "since", "until"], Parameters("list_friction").Order());
        // A schema with nothing required names no list of it.
        Assert.False(tools["list_friction"].JsonSchema.TryGetProperty("required", out _));
        Assert.Equal(["before", "kind", "state"], Parameters("list_feedback").Order());
        Assert.False(tools["list_feedback"].JsonSchema.TryGetProperty("required", out _));
        Assert.Equal(["number"], Required("read_feedback"));
        Assert.Equal(["number", "reason", "state", "work"], Parameters("mark_feedback").Order());
        Assert.Equal(["number", "state"], Required("mark_feedback").Order());
        Assert.Empty(Parameters("repository_state"));
    }

    [Fact]
    public async Task The_desks_tools_pass_their_arguments_in_order_and_the_budget_as_invariant_text()
    {
        await using var client = await Connect(_endpoint);
        var listed = await client.CallToolAsync("list_tasks");
        var status = await client.CallToolAsync("task_status", new Dictionary<string, object?> { ["task"] = "t-1" });
        var proposed = await client.CallToolAsync("propose_task", new Dictionary<string, object?>
        {
            ["why"] = "because",
            ["budget"] = 1234567,
            ["workflow"] = "direct",
            ["description"] = "do it\nall",
            ["name"] = "Fix it",
            ["writes"] = new[] { "src/a.cs", "tests/**" },
        });

        Assert.Equal("ran list_tasks", Text(listed));
        Assert.Equal("ran task_status t-1", Text(status));
        var record = new ProposalArguments { Name = "Fix it", Description = "do it\nall", Workflow = "direct", Budget = "1234567", Why = "because", Writes = "src/a.cs\ntests/**" }.ToJson();
        Assert.Equal($"ran propose_task {record}", Text(proposed));
        Assert.Equal(["list_tasks", "task_status t-1", $"propose_task {record}"], _tools.Calls);
    }

    [Fact]
    public async Task A_token_reaches_only_the_tools_registered_with_it()
    {
        var other = new Recording();
        var second = _server.Register(other);
        await using var client = await Connect(second);

        await client.CallToolAsync("build");

        Assert.Equal(["build"], other.Calls);
        Assert.Empty(_tools.Calls);
        Assert.NotEqual(_endpoint.Token, second.Token);
        Assert.Equal(64, second.Token.Length);
    }

    [Fact]
    public async Task A_request_is_refused_without_a_token_with_a_wrong_one_and_after_the_attempt_has_ended()
    {
        Assert.Equal(HttpStatusCode.OK, await Post(_endpoint.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post(null));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post(new string('0', 64)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post(_endpoint.Token.ToLowerInvariant()));
        Assert.Equal(HttpStatusCode.Unauthorized, await Post(null, r => r.Headers.TryAddWithoutValidation("Authorization", _endpoint.Token)));

        _server.Unregister(_endpoint);

        Assert.Equal(HttpStatusCode.Unauthorized, await Post(_endpoint.Token));
        Assert.Empty(_tools.Calls);
    }

    [Theory]
    [InlineData("http://127.0.0.1")]
    [InlineData("null")]
    public async Task A_request_from_a_web_page_is_refused_even_with_the_token(string origin)
    {
        Assert.Equal(HttpStatusCode.Forbidden, await Post(_endpoint.Token, r => r.Headers.TryAddWithoutValidation("Origin", origin)));
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("127.0.0.1:1")]
    public async Task A_request_addressed_by_any_other_name_is_refused(string host)
    {
        var named = host == "localhost" ? $"localhost:{_endpoint.Address.Port}" : host;

        Assert.Equal(HttpStatusCode.Forbidden, await Post(_endpoint.Token, host: named));
    }

    [Fact]
    public async Task An_unknown_tool_is_an_error_and_reaches_nothing()
    {
        await using var client = await Connect(_endpoint);

        var failed = false;
        try
        {
            failed = (await client.CallToolAsync("shell")).IsError == true;
        }
        catch (ModelContextProtocol.McpException)
        {
            failed = true;
        }

        Assert.True(failed);
        Assert.Empty(_tools.Calls);
    }

    [Fact]
    public async Task A_call_the_client_abandons_is_cancelled()
    {
        _tools.Hang = true;
        await using var client = await Connect(_endpoint);
        using var give = new CancellationTokenSource();

        var call = client.CallToolAsync("build", cancellationToken: give.Token).AsTask();
        await _tools.Started.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await give.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        await _tools.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public async Task It_listens_on_the_loopback_address_only_and_stops_when_disposed()
    {
        Assert.Equal("127.0.0.1", _endpoint.Address.Host);
        Assert.Equal("/mcp", _endpoint.Address.AbsolutePath);
        var others = Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
        foreach (var other in others)
        {
            using var socket = new TcpClient();
            await Assert.ThrowsAnyAsync<SocketException>(() => socket.ConnectAsync(other, _endpoint.Address.Port));
        }

        await _server.DisposeAsync();

        await Assert.ThrowsAnyAsync<HttpRequestException>(() => Post(_endpoint.Token));
    }

    [Fact]
    public async Task Settings_in_the_environment_cannot_move_the_listener()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://0.0.0.0:0");
        Environment.SetEnvironmentVariable("ASPNETCORE_PREFERHOSTINGURLS", "true");
        try
        {
            await using var server = await McpToolServer.StartAsync();

            Assert.Equal("127.0.0.1", server.Address.Host);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_URLS", null);
            Environment.SetEnvironmentVariable("ASPNETCORE_PREFERHOSTINGURLS", null);
        }
    }

    [Fact]
    public async Task Each_session_is_listed_the_tools_it_is_granted_and_no_other()
    {
        string[] plain = ["build", "report", "send_report"];
        string[] reading = [.. plain, .. ToolCommands.FileReaders, ToolCommands.EditFile];
        await using var without = await Connect(_server.Register(new Recording { Names = plain }));
        await using var with = await Connect(_server.Register(new Recording { Names = reading }));

        Assert.Equal(plain.Order(), (await without.ListToolsAsync()).Select(t => t.Name).Order());
        Assert.Equal(reading.Order(), (await with.ListToolsAsync()).Select(t => t.Name).Order());
    }

    [Fact]
    public async Task A_call_of_a_tool_the_session_is_not_granted_is_answered_so_and_reaches_nothing()
    {
        var tools = new Recording { Names = ["build"] };
        await using var client = await Connect(_server.Register(tools));

        var result = await client.CallToolAsync("edit_file", new Dictionary<string, object?> { ["path"] = "src/new.txt", ["before"] = "", ["after"] = "abc" });

        Assert.True(result.IsError);
        Assert.Equal("The tool edit_file is not offered to this session.", Text(result));
        Assert.Empty(tools.Calls);
    }

    [Fact]
    public async Task Reading_a_picture_returns_the_image_to_the_client()
    {
        _tools.Picture = [137, 80, 78, 71];
        await using var client = await Connect(_endpoint);
        var response = await client.CallToolAsync("read_file", new Dictionary<string, object?> { ["path"] = "one.png" });
        var image = Assert.IsType<ImageContentBlock>(Assert.Single(response.Content));
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal(_tools.Picture, image.DecodedData.ToArray());
    }

    [Fact]
    public async Task Reading_feedback_with_a_picture_returns_the_words_and_then_the_picture_under_its_type()
    {
        _tools.Picture = [0xFF, 0xD8, 0xFF, 0xE0];
        _tools.PictureType = "image/jpeg";
        await using var client = await Connect(_endpoint);
        var response = await client.CallToolAsync("read_feedback", new Dictionary<string, object?> { ["number"] = "1" });
        Assert.Collection(
            response.Content,
            block => Assert.Equal("ran read_feedback 1", Assert.IsType<TextContentBlock>(block).Text),
            block =>
            {
                var image = Assert.IsType<ImageContentBlock>(block);
                Assert.Equal("image/jpeg", image.MimeType);
                Assert.Equal(_tools.Picture, image.DecodedData.ToArray());
            });
    }

    private sealed class Recording : IStepTools
    {
        public byte[]? Picture { get; set; }

        public string PictureType { get; set; } = "image/png";
        private readonly List<string> _calls = [];

        public bool Hang { get; set; }

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IReadOnlyList<string> Names { get; init; } = EveryTool;

        public IReadOnlyList<string> Calls
        {
            get
            {
                lock (_calls)
                {
                    return [.. _calls];
                }
            }
        }

        public async Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            var call = select.Count == 0 ? tool : $"{tool} {string.Join(',', select)}";
            lock (_calls)
            {
                _calls.Add(call);
            }

            if (Hang)
            {
                Started.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    Cancelled.TrySetResult();
                    throw;
                }
            }

            return new ToolCallResult($"ran {call}", 0) { Picture = Picture, PictureType = PictureType };
        }
    }
}
