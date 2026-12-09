using System.Text;
using System.Text.Json;

// Stands in for the claude executable in tests. What it does is chosen by a "[stub:<mode>]" marker in the prompt
// it reads from standard input, so tests running side by side cannot affect each other.

Console.InputEncoding = new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
var prompt = Console.In.ReadToEnd();
var mode = Between(prompt, "[stub:", "]") ?? "author";
var scratch = Array.IndexOf(args, "--add-dir") is var i and >= 0 ? args[i + 1] : "";

if (!args.Contains("--restricted") || Array.IndexOf(args, "--tools") is var t && (t < 0 || args[t + 1].Contains("Bash")))
{
    Console.Error.WriteLine("stub: started without --restricted, or with a shell tool");
    return 9;
}

if (scratch.Length > 0)
{
    File.WriteAllText(Path.Combine(scratch, "stub.pid"), Environment.ProcessId.ToString());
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

    case "lost":
        Console.Out.WriteLine("""{"type":"result","subtype":"error_during_execution","is_error":true,"num_turns":0,"session_id":"00000000-0000-4000-8000-000000000000","usage":{"input_tokens":0,"output_tokens":0},"errors":["No conversation found with session ID: 00000000-0000-4000-8000-000000000000"]}""");
        return 1;

    case "exit3":
        Console.Error.WriteLine("stub: giving up");
        return 3;

    case "noresult":
        Line(Assistant(new { type = "text", text = "about to stop" }));
        return 0;

    case "hang":
        Line(Assistant(new { type = "text", text = "thinking for a long time" }));
        Thread.Sleep(Timeout.Infinite);
        return 0;

    case "writethenstop":
        Directory.CreateDirectory("src");
        File.WriteAllText(Path.Combine("src", "ok.txt"), "pass");
        return 0;

    case "error":
        Result(isError: true, "the model refused", structured: null);
        return 0;

    case "badverdict":
        Result(isError: false, "{}", structured: new { verdict = "maybe", findings = "none" });
        return 0;

    case "review":
        // Passes once the file under review carries the marker the first findings ask for.
        var reviewed = File.Exists(Path.Combine("src", "ok.txt")) ? File.ReadAllText(Path.Combine("src", "ok.txt")) : "";
        var sawDiff = File.Exists(Path.Combine(scratch, "change.diff"));
        var pass = reviewed.Contains("v2") && sawDiff;
        Result(isError: false, "", structured: new
        {
            verdict = pass ? "pass" : "fail",
            findings = pass ? Array.Empty<string>() : [sawDiff ? "src/ok.txt must say v2" : "no change.diff was provided"],
        });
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
