using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Install;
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

    private static readonly string[] KnownFlags = ["provider", "script", "budget", "task", "task-file", "claude-path", "run-id"];

    private const string Usage = """
        salon validate <workflow>
        salon run <workflow> --provider fake --script <script.json> [--budget <tokens>]
                  [--task <text> | --task-file <path>] [--run-id <id>]
        salon run <workflow> --provider claude-code --task <text> | --task-file <path>
                  [--budget <tokens>] [--claude-path <executable>] [--run-id <id>]
        salon decide <run-id> approve|reject [--reason <text>]
        salon resume <run-id>
        salon start <workflow> --task <text> | --task-file <path> [--budget <tokens>]
        salon serve [--port <number>]
        salon repos
        salon repos add [<path>]
        salon repos remove <key or path>
        salon install [<commit>]
        salon version

        <workflow> is a built-in name (direct, light, reviewed) or a path to a workflow file.
        serve is this machine's one salon server: a local web page of the runs of every listed repository, where runs
        are started and gates decided. It starts in any folder, on port 5140 unless told otherwise.
        repos lists the repositories the server shows; add takes the current folder unless given a path.
        start begins a run with the provider named in salon.json and returns once it is under way; the run goes on by itself.
        --detached before run, resume or decide is for a caller that will not wait: it prints "driving <run-id>" once
        the run is in hand, and from then on writes to driver.out in the run folder.
        install builds a commit of salon's own repository (HEAD unless told otherwise) and makes it the version in use.
        """;

    public static async Task<int> Main(string[] args)
    {
        if (args is [RunLauncher.Detached, "run" or "resume" or "decide", ..])
        {
            _detachedAs = args;
            args = args[1..];
        }

        try
        {
            return args switch
            {
                ["validate", var workflow] => Validate(workflow),
                ["run", var workflow, .. var rest] => await RunAsync(workflow, rest),
                ["decide" or "resume", var runId, ..] when Elsewhere(runId, _detachedAs ?? args) is { } exitCode => exitCode,
                ["start", var workflow, .. var rest] => await StartAsync(workflow, rest),
                ["decide", var runId, "approve" or "reject"] => Report(await (await DriverFor(runId)).DecideAsync(runId, args[2] == "approve")),
                ["decide", var runId, "approve" or "reject", "--reason", var reason] => Report(await (await DriverFor(runId)).DecideAsync(runId, args[2] == "approve", reason)),
                ["resume", var runId] => Report(await (await DriverFor(runId)).ResumeAsync(runId)),
                ["serve"] => await ServeAsync(HostApp.DefaultPort),
                ["serve", "--port", var port] when int.TryParse(port, out var number) && number is >= 0 and <= 65535 => await ServeAsync(number),
                ["install"] => await Installer.InstallAsync(Directory.GetCurrentDirectory(), "HEAD", Console.Out),
                ["install", var commit] when !commit.StartsWith('-') => await Installer.InstallAsync(Directory.GetCurrentDirectory(), commit, Console.Out),
                ["repos"] => ListRepositories(),
                ["repos", "add"] => AddRepository(Directory.GetCurrentDirectory()),
                ["repos", "add", var path] when !path.StartsWith('-') => AddRepository(path),
                ["repos", "remove", var keyOrPath] when !keyOrPath.StartsWith('-') => RemoveRepository(keyOrPath),
                ["version"] => PrintVersion(),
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

    /// <summary>The whole command line when it began with --detached, which is taken off before the command is read.</summary>
    private static string[]? _detachedAs;

    /// <summary>The command that starts this same build again, for commands that are to go on after this process.</summary>
    private static (string FileName, string[] Leading) Self()
    {
        var self = Environment.ProcessPath!;
        return (self, Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            ? [typeof(Program).Assembly.Location]
            : []);
    }

    private static RunLauncher Launcher()
    {
        var (fileName, leading) = Self();
        return new RunLauncher(new RunArchive(Directory.GetCurrentDirectory()).Root, fileName, leading);
    }

    /// <summary>The machine's one server: every listed repository, from whichever folder it is started in.</summary>
    private static async Task<int> ServeAsync(int port)
    {
        if (Version == HandOver.Dev && SalonHome.IsMachine)
        {
            return Fail(SetupFailed,
                $"A build of the source tree does not serve the machine's own data folder: it would take the installed server's place. " +
                $"Name another folder in {SalonHome.Variable}, or use the installed salon.");
        }

        var repositories = Repositories;
        repositories.Read();
        using var held = ServerLock.Take(SalonHome.Root);
        var (fileName, leading) = Self();
        try
        {
            return await HostApp.RunAsync(
                repositories, port, Console.Out, new MachineCommands(repositories, repositories, fileName, leading), address => held.Announce(address, Version));
        }
        catch (IOException e) when (e.InnerException is Microsoft.AspNetCore.Connections.AddressInUseException)
        {
            return Fail(SetupFailed, $"Port {port} is in use by something that is not this salon server. Free it, or serve on another with --port.");
        }
    }

    private static async Task<int> StartAsync(string workflow, string[] rest)
    {
        var flags = ParseFlags(rest);
        if (flags is null || flags.Keys.Any(k => k is not ("task" or "task-file" or "budget")) || flags.ContainsKey("task") == flags.ContainsKey("task-file"))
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

        var task = flags.TryGetValue("task-file", out var taskFile) ? File.ReadAllText(taskFile) : flags["task"];
        var outcome = await Launcher().StartAsync(task, workflow, budget);
        if (!outcome.Done)
        {
            return Fail(SetupFailed, outcome.Message);
        }

        Console.Out.WriteLine($"run {outcome.RunId}: started");
        return Ok;
    }

    /// <summary>Tells the caller the run is in hand, then turns this process's output to a file in the run folder.</summary>
    private static void Detach(string runId, string runDirectory)
    {
        try
        {
            Console.Out.WriteLine($"{RunLauncher.DrivingPrefix}{runId}");
            Console.Out.Flush();
        }
        catch (IOException)
        {
            // The caller has gone; the run carries on.
        }

        var file = new FileStream(Path.Combine(runDirectory, "driver.out"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        var output = new StreamWriter(file) { AutoFlush = true };
        output.WriteLine($"--- {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} salon {Version}: {string.Join(' ', _detachedAs![1..]).ReplaceLineEndings(" ")}");
        Console.SetOut(output);
        Console.SetError(output);
    }

    /// <summary>The exit code of the run's own build when the command belongs there; null when it is to be done here.</summary>
    private static int? Elsewhere(string runId, string[] args)
    {
        var known = (args is [RunLauncher.Detached, ..] ? args[1..] : args)
            is ["resume", _] or ["decide", _, "approve" or "reject"] or ["decide", _, "approve" or "reject", "--reason", _];
        if (!known || !Validator.IsValidRunId(runId))
        {
            return null;
        }

        var version = Driver.ReadRunInfo(Directory.GetCurrentDirectory(), runId).Version;
        return HandOver.Choose(Version, version, SalonHome.IsInstalled) switch
        {
            HandOverKind.Hand => HandOver.Run(version!, args),
            HandOverKind.Refuse when !SalonHome.IsVersionName(version!) => Fail(SetupFailed, $"Run '{runId}' names a version of salon in its run.json that is not a version name, and cannot be continued by an installed build."),
            HandOverKind.Refuse => Fail(SetupFailed, $"Run '{runId}' was started by salon {version}, which is not installed in {SalonHome.Versions}. This is salon {Version}. Install that version to continue the run: salon install {version}"),
            _ => null,
        };
    }

    private static async Task<Driver> NewDriver(IAgentProvider provider)
    {
        ChildProcesses.EndWithThisProcess();
        if (provider.Capabilities.HasFlag(ProviderCapabilities.AcceptsToolServer))
        {
            _toolServer = await McpToolServer.StartAsync();
        }

        return new Driver(Directory.GetCurrentDirectory(), provider, toolServer: _toolServer)
        {
            Driving = _detachedAs is null ? null : Detach,
        };
    }

    /// <summary>The commit an installed build was made from, or "dev" for a build of the source tree.</summary>
    public static string Version { get; } = typeof(Program).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), inherit: false)
        .Cast<System.Reflection.AssemblyMetadataAttribute>()
        .First(a => a.Key == "SalonVersion").Value!;

    private static RepositoryList Repositories => new(SalonHome.Root);

    private static int ListRepositories()
    {
        foreach (var repository in Repositories.Read())
        {
            Console.Out.WriteLine(Line(repository) + (RepositoryList.IsPresent(repository.Path) ? "" : "  (missing)"));
        }

        return Ok;
    }

    private static int AddRepository(string folder)
    {
        Console.Out.WriteLine(Line(Repositories.Add(folder)));
        return Ok;
    }

    private static int RemoveRepository(string keyOrPath)
    {
        if (Repositories.Remove(keyOrPath) is not { } removed)
        {
            return Fail(SetupFailed, $"'{keyOrPath}' is not on the list. `salon repos` shows it.");
        }

        Console.Out.WriteLine($"removed {Line(removed)}");
        return Ok;
    }

    private static string Line(ListedRepository repository) => $"{repository.Key}  {repository.Path}";

    private static int PrintVersion()
    {
        Console.Out.WriteLine(Version);
        return Ok;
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

        var providerOptions = flags.Where(f => f.Key is not ("provider" or "budget" or "task" or "task-file" or "run-id")).ToDictionary(f => f.Key, f => f.Value);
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
            RunId = flags.GetValueOrDefault("run-id"),
            ProviderName = providerName,
            ProviderOptions = providerOptions,
            Budget = budget,
            Task = task.Trim(),
            Version = Version,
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
