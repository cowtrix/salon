using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Cli;

public static class Program
{
    public const int Ok = 0;
    public const int Invalid = 1;
    public const int Escalated = 2;
    public const int BudgetExceeded = 3;
    public const int SetupFailed = 4;

    private static readonly string[] KnownFlags = ["provider", "script", "budget"];

    private const string Usage = """
        salon validate <workflow>
        salon run <workflow> --provider fake --script <script.json> [--budget <tokens>]
        salon decide <run-id> approve|reject
        salon resume <run-id>

        <workflow> is a built-in name (direct, reviewed) or a path to a workflow file.
        """;

    public static async Task<int> Main(string[] args)
    {
        try
        {
            return args switch
            {
                ["validate", var workflow] => Validate(workflow),
                ["run", var workflow, .. var rest] => await RunAsync(workflow, rest),
                ["decide", var runId, "approve" or "reject"] => Report(await DriverFor(runId).DecideAsync(runId, args[2] == "approve")),
                ["resume", var runId] => Report(await DriverFor(runId).ResumeAsync(runId)),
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

        var providerOptions = flags.Where(f => f.Key is not ("provider" or "budget")).ToDictionary(f => f.Key, f => f.Value);
        if (providerOptions.TryGetValue("script", out var script))
        {
            providerOptions["script"] = Path.GetFullPath(script);
        }

        var options = new RunOptions
        {
            ProviderName = providerName,
            ProviderOptions = providerOptions,
            Budget = budget,
        };
        var driver = new Driver(Directory.GetCurrentDirectory(), CreateProvider(providerName, providerOptions));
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

    private static Driver DriverFor(string runId)
    {
        var info = Driver.ReadRunInfo(Directory.GetCurrentDirectory(), runId);
        return new Driver(Directory.GetCurrentDirectory(), CreateProvider(info.ProviderName, info.ProviderOptions));
    }

    private static IAgentProvider CreateProvider(string name, IReadOnlyDictionary<string, string> options) => name switch
    {
        "fake" when options.TryGetValue("script", out var script) => new FakeProvider(FakeScript.Load(script)),
        "fake" => throw new ArgumentException("The fake provider needs --script <script.json>."),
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
        Console.Out.WriteLine($"summary {Path.Combine(result.RunDirectory, "summary.md")}");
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
