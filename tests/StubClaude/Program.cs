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
}

Line(new { type = "system", subtype = "init", cwd = Directory.GetCurrentDirectory() });
Console.Out.WriteLine("this line is not json");
Line(new { type = "something_new", detail = 1 });

switch (mode)
{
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
