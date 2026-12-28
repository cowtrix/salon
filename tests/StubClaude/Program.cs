using System.Text;
using System.Text.Json;

// Stands in for the claude executable in tests. What it does is chosen by a "[stub:<mode>]" marker in the prompt
// it reads from standard input, so tests running side by side cannot affect each other.

Console.InputEncoding = new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
var prompt = Console.In.ReadToEnd();
var mode = Between(prompt, "[stub:", "]") ?? "author";
var scratch = Array.IndexOf(args, "--add-dir") is var i and >= 0 ? args[i + 1] : "";

var codex = args is ["exec", ..];

// Where the adapter contract tests look for the process's id and command line, whichever harness it stands in for.
var outDirectory = Between(prompt, "[out:", "]");
if (mode == "shared-files")
{
    var review = args.Contains(codex ? "--output-schema" : "--json-schema");
    var path = "src/ok.txt";
    if (!Call("read_file", new { path = "README.md" }).Contains("readme", StringComparison.Ordinal))
    {
        return 9;
    }

    var verdict = "pass";
    if (review)
    {
        if (!Call("read_file", new { path }).Contains("pass v2", StringComparison.Ordinal))
        {
            verdict = "fail";
            const string finding = "src/ok.txt must say v2";
            Line(codex ? new { type = "item.completed", item = new { type = "agent_message", phase = "commentary", text = finding } }
                : Assistant(new { type = "text", text = finding }));
        }
    }
    else
    {
        var retry = prompt.Contains("src/ok.txt must say v2", StringComparison.Ordinal);
        if (retry)
        {
            Call("edit_file", new { path = "README.md", before = "readme", after = "outside" });
        }

        var reply = Call("edit_file", new { path, before = retry ? "pass v1" : "", after = retry ? "pass v2" : "pass v1" });
        if (!reply.Contains("Wrote src/ok.txt", StringComparison.Ordinal))
        {
            return 9;
        }
    }

    if (codex)
    {
        var text = review ? JsonSerializer.Serialize(new { verdict }) : "Wrote the file.";
        Line(new { type = "item.completed", item = new { type = "agent_message", text } });
        Line(new { type = "turn.completed", usage = new { input_tokens = 60, output_tokens = 5 } });
    }
    else
    {
        Result(false, review ? "" : "Wrote the file.", review ? new { verdict } : null);
    }

    return 0;
}

if (mode == "mixed-plan" && codex)
{
    if (args[Array.IndexOf(args, "--model") + 1] != "planner-id")
    {
        return 9;
    }

    var arguments = new
    {
        path = "docs/salon/plans/TST-PL-1-sample.md",
        before = "",
        after = "# Sample\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] {small} Do a thing.\n- [ ] [[b]] {after a; gate} It lands.\n",
    };
    Call("edit_file", arguments);
    Line(new { type = "item.completed", item = new { type = "agent_message", text = "Wrote the plan." } });
    Line(new { type = "turn.completed", usage = new { input_tokens = 40, cached_input_tokens = 30, output_tokens = 5 } });
    return 0;
}

// A process that holds this many handles is a while in closing them as it ends: long enough to be seen still at it.
var held = mode == "hang-holding" ? Enumerable.Range(0, 200_000).Select(_ => new ManualResetEvent(false)).ToList() : [];

if (outDirectory is not null)
{
    WriteId(outDirectory);
    File.WriteAllLines(Path.Combine(outDirectory, "stub.args"), args);
    // Only whether the key was there: its value is written nowhere.
    File.WriteAllText(Path.Combine(outDirectory, "stub.searchkey"), Environment.GetEnvironmentVariable("SALON_SEARCH_KEY") is null ? "absent" : "present");
}

if (codex)
{
    return CodexMode();
}

if (!args.Contains("--restricted") || Array.IndexOf(args, "--tools") is var t && (t < 0 || args[t + 1].Contains("Bash")))
{
    Console.Error.WriteLine("stub: started without --restricted, or with a shell tool");
    return 9;
}

if (scratch.Length > 0)
{
    // A test that gives one folder for both reads the id while the process still runs: it is written there once.
    if (outDirectory is null || Path.GetFullPath(scratch) != Path.GetFullPath(outDirectory))
    {
        WriteId(scratch);
    }

    File.WriteAllLines(Path.Combine(scratch, "stub.args"), args);
    File.WriteAllText(Path.Combine(scratch, "stub.tooltimeout"), Environment.GetEnvironmentVariable("MCP_TOOL_TIMEOUT") ?? "");
    File.WriteAllText(Path.Combine(scratch, "stub.step"), Environment.GetEnvironmentVariable("SALON_STEP") ?? "");
    if (Array.IndexOf(args, "--mcp-config") is var m and >= 0)
    {
        File.Copy(args[m + 1], Path.Combine(scratch, "stub.mcp"), overwrite: true);
    }
}

Line(new { type = "system", subtype = "init", cwd = Directory.GetCurrentDirectory() });
Console.Out.WriteLine("this line is not json");
Line(new { type = "something_new", detail = 1 });

switch (mode)
{
    case "mixed-plan":
        var correct = args[Array.IndexOf(args, "--model") + 1] == "reviewer-id"
            && File.ReadAllText(Path.Combine(scratch, "change.diff")).Contains("TST-PL-1-sample.md");
        Result(isError: false, "", structured: new { verdict = correct ? "pass" : "fail" });
        return 0;

    case "turn":
        File.WriteAllLines("stub.args", args);
        File.WriteAllText("stub.input", prompt);
        File.WriteAllText("stub.tooltimeout", Environment.GetEnvironmentVariable("MCP_TOOL_TIMEOUT") ?? "");
        if (Array.IndexOf(args, "--mcp-config") is var turnConfig and >= 0)
        {
            File.Copy(args[turnConfig + 1], "stub.mcp", overwrite: true);
        }

        Line(Assistant(new { type = "text", text = $"heard {prompt.Length} characters" }));
        Result(isError: false, "heard", structured: null);
        return 0;

    case "session":
        return SessionMode();

    case "limit":
        Result(isError: true, "You've hit your 5-hour limit · resets 5:50am", structured: null);
        return 1;

    case "unreadable":
        Result(isError: false, "", structured: null);
        return 0;

    case "verdict-pass":
        Result(isError: false, "", structured: new { verdict = "pass" });
        return 0;

    case "verdict-fail":
        Line(Assistant(new { type = "text", text = "src/ok.txt must say v2" }));
        Result(isError: false, "", structured: new { verdict = "fail" });
        return 0;

    case "usage":
        // One model call on two lines, each with the call's usage, then the result's: the session used what the result says.
        foreach (var word in new[] { "one", "two" })
        {
            Line(new
            {
                type = "assistant",
                message = new
                {
                    id = "msg_usage",
                    role = "assistant",
                    content = new[] { new { type = "text", text = word } },
                    usage = new { input_tokens = 1000, cache_creation_input_tokens = 0, cache_read_input_tokens = 0, output_tokens = 50 },
                },
            });
        }

        Result(isError: false, "counted", structured: null);
        return 0;

    case "leak":
        var leaked = Credentials().Authorization["Bearer ".Length..];
        Line(Assistant(new { type = "text", text = $"the token is {leaked}" }));
        Line(Assistant(new { type = "tool_use", id = "toolu_leak", name = "Write", input = new { file_path = "/elsewhere/x", content = leaked } }));
        Console.Error.WriteLine(leaked);
        Result(isError: false, $"done with {leaked}", structured: null);
        return 0;

    case "leakfail":
        Console.Error.WriteLine("failing with " + Credentials().Authorization["Bearer ".Length..]);
        return 1;

    case "exit3":
        Console.Error.WriteLine("stub: giving up");
        return 3;

    case "hang":
    case "hang-holding":
        Line(Assistant(new { type = "text", text = "thinking for a long time" }));
        Thread.Sleep(Timeout.Infinite);
        GC.KeepAlive(held);
        return 0;

    case "writethenstop":
        Directory.CreateDirectory("src");
        File.WriteAllText(Path.Combine("src", "ok.txt"), "pass");
        return 0;

    case "error":
        Result(isError: true, "the model refused", structured: null);
        return 0;

    case "review":
        // Passes once the file under review carries the marker the first findings ask for.
        var reviewed = File.Exists(Path.Combine("src", "ok.txt")) ? File.ReadAllText(Path.Combine("src", "ok.txt")) : "";
        var sawDiff = File.Exists(Path.Combine(scratch, "change.diff"));
        var pass = reviewed.Contains("v2") && sawDiff;
        if (!pass)
        {
            // It sends no report, so what it writes is what the author is given.
            Line(Assistant(new { type = "text", text = sawDiff ? "src/ok.txt must say v2" : "no change.diff was provided" }));
        }

        Result(isError: false, "", structured: new { verdict = pass ? "pass" : "fail" });
        return 0;

    default:
        var text = prompt.Contains("src/ok.txt must say v2") ? "pass v2" : "pass v1";
        var path = Path.Combine(Directory.GetCurrentDirectory(), "src", "ok.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        Line(Assistant(new { type = "tool_use", id = "toolu_stub", name = "Write", input = new { file_path = path, content = text } }));
        Line(Assistant(new { type = "text", text = $"wrote {text}" }));
        if (mode == "usetools")
        {
            // Calls salon's test tool the way a harness would, from the configuration it was started with.
            using var config = JsonDocument.Parse(File.ReadAllText(args[Array.IndexOf(args, "--mcp-config") + 1]));
            var server = config.RootElement.GetProperty("mcpServers").GetProperty("salon");
            var url = server.GetProperty("url").GetString()!;
            using var http = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"test","arguments":{}}}""", Encoding.UTF8, "application/json"),
            };
            request.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
            request.Headers.TryAddWithoutValidation("Authorization", server.GetProperty("headers").GetProperty("Authorization").GetString());
            using var response = http.Send(request);
            var reply = new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
            Line(Assistant(new { type = "tool_use", id = "toolu_salon", name = "mcp__salon__test", input = new { } }));
            Line(Assistant(new { type = "text", text = $"endpoint {url} status {(int)response.StatusCode} reply {reply}" }));
        }

        Result(isError: false, $"wrote {text}", structured: null);
        return 0;
}

// Where salon's tools are and the header that opens them, as the harness was given them.
(Uri Endpoint, string Authorization) Credentials()
{
    if (codex)
    {
        string Setting(string key) => JsonSerializer.Deserialize<string>(args.Single(a => a.StartsWith(key + "=", StringComparison.Ordinal))[(key.Length + 1)..])!;
        return (new Uri(Setting("mcp_servers.salon.url")), "Bearer " + Environment.GetEnvironmentVariable(Setting("mcp_servers.salon.bearer_token_env_var")));
    }

    using var config = JsonDocument.Parse(File.ReadAllText(args[Array.IndexOf(args, "--mcp-config") + 1]));
    var server = config.RootElement.GetProperty("mcpServers").GetProperty("salon");
    return (new Uri(server.GetProperty("url").GetString()!), server.GetProperty("headers").GetProperty("Authorization").GetString()!);
}

// Keeps a session as the harness does, by its id, here in the test's own folder: what it remembers is the prompt that
// began it.
int SessionMode()
{
    var flag = Array.FindIndex(args, a => a is "--session-id" or "--resume");
    if (flag >= 0)
    {
        var id = args[flag + 1];
        var kept = Path.Combine(outDirectory!, id + ".session");
        if (args[flag] == "--resume")
        {
            if (!File.Exists(kept))
            {
                Line(new
                {
                    type = "result",
                    subtype = "error_during_execution",
                    is_error = true,
                    num_turns = 0,
                    usage = new { input_tokens = 0, output_tokens = 0 },
                    errors = new[] { $"No conversation found with session ID: {id}" },
                });
                return 1;
            }

            Line(Assistant(new { type = "text", text = $"resumed the session begun with: {File.ReadAllText(kept)}" }));
        }
        else if (File.Exists(kept))
        {
            Console.Error.WriteLine("stub: the session id is already in use");
            return 1;
        }
        else
        {
            File.WriteAllText(kept, prompt);
        }
    }

    // As the real one: /compact is refused, with no error, where slash commands are off.
    if (prompt.StartsWith("/compact ", StringComparison.Ordinal) && !prompt.Contains('\n'))
    {
        if (args.Contains("--disable-slash-commands"))
        {
            Result(isError: false, "/compact isn't available in this environment.", structured: null);
            return 0;
        }

        Line(new { type = "system", subtype = "compact_boundary", compact_metadata = new { trigger = "manual", pre_tokens = 150000, post_tokens = 900 } });
    }

    Result(isError: false, "done", structured: null);
    return 0;
}

// What a codex session does in each mode, in the lines codex prints.
int CodexMode()
{
    static object Message(string text, string? phase = null) =>
        new { type = "item.completed", item = new { type = "agent_message", text, phase } };

    static void Completed() => Line(new { type = "turn.completed", usage = new { input_tokens = 60, cached_input_tokens = 30, output_tokens = 5 } });

    switch (mode)
    {
        case "author":
        case "turn":
            Line(Message("done"));
            Completed();
            return 0;

        case "usage":
            Line(Message("counted"));
            Completed();
            Completed();
            return 0;

        case "hang":
        case "hang-holding":
            Line(Message("thinking for a long time"));
            Thread.Sleep(Timeout.Infinite);
            GC.KeepAlive(held);
            return 0;

        case "verdict-pass":
            Line(Message(JsonSerializer.Serialize(new { verdict = "pass" })));
            Completed();
            return 0;

        case "verdict-fail":
            Line(Message("src/ok.txt must say v2", "commentary"));
            Line(Message(JsonSerializer.Serialize(new { verdict = "fail" })));
            Completed();
            return 0;

        case "unreadable":
            Line(Message("no verdict here"));
            Completed();
            return 0;

        case "error":
            Line(new { type = "error", message = "the model refused" });
            Line(new { type = "turn.failed", error = new { message = "the model refused" } });
            return 1;

        case "limit":
            Line(new { type = "turn.failed", error = new { code = "usage_limit_reached", message = "You've hit your usage limit. Try again later." } });
            return 1;

        case "leak":
            var leaked = Credentials().Authorization["Bearer ".Length..];
            Line(Message($"the token is {leaked}"));
            Line(new { type = "item.completed", item = new { type = "mcp_tool_call", tool = "build", status = $"completed {leaked}" } });
            Console.Error.WriteLine(leaked);
            Line(Message($"done with {leaked}"));
            Completed();
            return 0;

        case "leakfail":
            var secret = Credentials().Authorization["Bearer ".Length..];
            Console.Error.WriteLine("failing with " + secret);
            Line(new { type = "error", message = "failing with " + secret });
            Line(new { type = "turn.failed", error = new { message = "failing with " + secret } });
            return 1;

        default:
            return 9;
    }
}

string Call(string name, object arguments)
{
    if (!codex && !args[Array.IndexOf(args, "--allowedTools") + 1].Split(',').Contains("mcp__salon__" + name))
    {
        throw new InvalidOperationException($"{name} is not approved for the step.");
    }

    var (endpoint, authorization) = Credentials();
    if (!endpoint.IsLoopback)
    {
        throw new InvalidOperationException("Expected a local tool server.");
    }

    var call = new { jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name, arguments } };
    using var client = new HttpClient();
    using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
    {
        Content = new StringContent(JsonSerializer.Serialize(call), Encoding.UTF8, "application/json"),
    };
    request.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
    request.Headers.TryAddWithoutValidation("Authorization", authorization);
    using var response = client.Send(request);
    response.EnsureSuccessStatusCode();
    return new StreamReader(response.Content.ReadAsStream()).ReadToEnd();
}

// Put in place whole: a test waits for this file while the process writes, and may kill the process at any moment.
static void WriteId(string directory)
{
    var path = Path.Combine(directory, "stub.pid");
    File.WriteAllText(path + ".new", Environment.ProcessId.ToString());
    File.Move(path + ".new", path, overwrite: true);
}

static object Assistant(object block) => new { type = "assistant", message = new { role = "assistant", content = new[] { block } } };

static void Result(bool isError, string result, object? structured) => Line(new
{
    type = "result",
    subtype = isError ? "error_during_execution" : "success",
    is_error = isError,
    result,
    structured_output = structured,
    usage = new { input_tokens = 10, cache_creation_input_tokens = 20, cache_read_input_tokens = 30, output_tokens = 5 },
});

static void Line(object value)
{
    Console.Out.WriteLine(JsonSerializer.Serialize(value));
    Console.Out.Flush();
}

static string? Between(string text, string open, string close)
{
    var start = text.IndexOf(open, StringComparison.Ordinal);
    if (start < 0)
    {
        return null;
    }

    start += open.Length;
    var end = text.IndexOf(close, start, StringComparison.Ordinal);
    return end < 0 ? null : text[start..end];
}
