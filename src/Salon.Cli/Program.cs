using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers;
using Salon.Providers.ClaudeCode;
using Salon.Providers.Fake;
using Salon.Tools.Mcp;

namespace Salon.Cli;

public static class Program
{
    public const int Ok = 0;
    public const int Invalid = 1;
    public const int Escalated = 2;
    public const int BudgetExceeded = 3;
    public const int SetupFailed = 4;

    private static readonly string[] KnownFlags = ["provider", "script", "budget", "task", "task-file", "claude-path"];

    private const string Usage = """
        salon validate <workflow>
        salon run <workflow> --provider fake --script <script.json> [--budget <tokens>]
                  [--task <text> | --task-file <path>]
        salon run <workflow> --provider claude-code --task <text> | --task-file <path>
                  [--budget <tokens>] [--claude-path <executable>]
        salon decide <run-id> approve|reject [--reason <text>]
        salon resume <run-id>
        salon serve [--port <number>]

        <workflow> is a built-in name (direct, light, reviewed) or a path to a workflow file.
        serve shows the runs of this repository on a local web page, port 5140 unless told otherwise.
        """;

    public static async Task<int> Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["validate", var workflow] => Validate(workflow),
                ["run", var workflow, .. var rest] => await RunAsync(workflow, rest),
                ["decide", var runId, "approve" or "reject"] => Report(await (await DriverFor(runId)).DecideAsync(runId, args[2] == "approve")),
                ["decide", var runId, "approve" or "reject", "--reason", var reason] => Report(await (await DriverFor(runId)).DecideAsync(runId, args[2] == "approve", reason)),
                ["resume", var runId] => Report(await (await DriverFor(runId)).ResumeAsync(runId)),
                ["serve"] => await HostApp.RunAsync(Directory.GetCurrentDirectory(), HostApp.DefaultPort, Console.Out),
                ["serve", "--port", var port] when int.TryParse(port, out var number) && number is >= 0 and <= 65535 =>
                    await HostApp.RunAsync(Directory.GetCurrentDirectory(), number, Console.Out),
                _ => Fail(Invalid, Usage),
            };
        }
        catch (SalonSetupException e)
        {
            return Fail(e.Error == SetupError.WorkflowInvalid ? Invalid : SetupFailed, e.Message);
        }
        catch (Exception e)
        {
            return Fail(SetupFailed, e.Message);
        }
        finally
        {
            if (Interlocked.Exchange(ref _toolServer, null) is { } server)
            {
                await server.DisposeAsync();
            }
        }
    }

    /// <summary>Serves step tools for the length of one command, to a provider whose agent reaches them over MCP.</summary>
    private static McpToolServer? _toolServer;

    private static async Task<Driver> NewDriver(IAgentProvider provider)
    {
        if (provider.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer))
        {
            _toolServer = await McpToolServer.StartAsync();
        }

        return new Driver(Directory.GetCurrentDirectory(), provider, toolServer: _toolServer);
    }

    private static int Validate(string nameOrPath)
    {
        var violations = Validator.Validate(LoadWorkflow(nameOrPath));
        foreach (var v in violations)
        {
            Console.Error.WriteLine($"{v.Code} {v.Message}");
        }

        if (violations.Count == 0)
        {
            Console.Out.WriteLine("valid");
        }

        return violations.Count == 0 ? Ok : Invalid;
    }

    private static async Task<int> RunAsync(string nameOrPath, string[] rest)
    {
        var flags = ParseFlags(rest);
        if (flags is null || !flags.TryGetValue("provider", out var providerName) || flags.Keys.Any(k => !KnownFlags.Contains(k)))
        {
            return Fail(Invalid, Usage);
        }

        long? budget = null;
        if (flags.TryGetValue("budget", out var budgetText))
        {
            if (!long.TryParse(budgetText, out var parsed) || parsed < 0)
            {
                return Fail(Invalid, $"--budget takes a whole number of tokens, not '{budgetText}'.");
            }

            budget = parsed;
        }

        if (flags.ContainsKey("task") && flags.ContainsKey("task-file"))
        {
            return Fail(Invalid, "Give --task or --task-file, not both.");
        }

        var task = flags.TryGetValue("task-file", out var taskFile) ? File.ReadAllText(taskFile) : flags.GetValueOrDefault("task", "");
        if (string.IsNullOrWhiteSpace(task) && providerName != "fake")
        {
            return Fail(Invalid, $"Provider '{providerName}' needs a task: give --task <text> or --task-file <path>.");
        }

        var providerOptions = flags.Where(f => f.Key is not ("provider" or "budget" or "task" or "task-file")).ToDictionary(f => f.Key, f => f.Value);
        if (providerOptions.TryGetValue("script", out var script))
        {
            providerOptions["script"] = Path.GetFullPath(script);
        }

        // A bare name is looked up on the path each time; anything with a directory in it is pinned now.
        if (providerOptions.TryGetValue("claude-path", out var claude) && claude.IndexOfAny(['/', '\\']) >= 0)
        {
            providerOptions["claude-path"] = Path.GetFullPath(claude);
        }

        var options = new RunOptions
        {
            ProviderName = providerName,
            ProviderOptions = providerOptions,
            Budget = budget,
            Task = task.Trim(),
        };
        var driver = await NewDriver(CreateProvider(providerName, providerOptions));
        return Report(await driver.StartAsync(LoadWorkflow(nameOrPath), options));
    }

    private static Workflow LoadWorkflow(string nameOrPath)
    {
        try
        {
            return Templates.Resolve(nameOrPath);
        }
        catch (System.Text.Json.JsonException e)
        {
            throw new SalonSetupException(SetupError.WorkflowInvalid, $"'{nameOrPath}' is not a valid workflow document: {e.Message}");
        }
    }

    private static Task<Driver> DriverFor(string runId)
    {
        var info = Driver.ReadRunInfo(Directory.GetCurrentDirectory(), runId);
        return NewDriver(CreateProvider(info.ProviderName, info.ProviderOptions));
    }

    private static IAgentProvider CreateProvider(string name, IReadOnlyDictionary<string, string> options) => name switch
    {
        "fake" when options.TryGetValue("script", out var script) => new FakeProvider(FakeScript.Load(script)),
        "fake" => throw new ArgumentException("The fake provider needs --script <script.json>."),
        ClaudeCodeProvider.ProviderName => new ClaudeCodeProvider(options.GetValueOrDefault("claude-path", "claude")),
        _ => throw new ArgumentException($"Unknown provider '{name}'."),
    };

    private static Dictionary<string, string>? ParseFlags(string[] args)
    {
        var flags = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length)
            {
                return null;
            }

            flags[args[i][2..]] = args[i + 1];
        }

        return flags;
    }

    private static int Report(RunResult result)
    {
        Console.Out.WriteLine($"run {result.RunId}: {result.Outcome}");
        Console.Out.WriteLine($"branch {result.RunBranch}");
        var summary = Path.Combine(result.RunDirectory, "summary.md");
        if (File.Exists(summary))
        {
            Console.Out.WriteLine($"summary {summary}");
        }
        else if (result.SummaryCommit is not null)
        {
            Console.Out.WriteLine($"summary git show {result.RunBranch}:{Driver.RecordPath(result.RunId, "summary.md")}");
        }
        return result.Outcome switch
        {
            RunOutcome.Escalated => Escalated,
            RunOutcome.BudgetExceeded => BudgetExceeded,
            _ => Ok,
        };
    }

    private static int Fail(int code, string message)
    {
        Console.Error.WriteLine(message);
        return code;
    }
}
