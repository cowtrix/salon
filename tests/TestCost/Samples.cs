using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Diagnostics.Symbols;
using Microsoft.Diagnostics.Tracing.Etlx;
using Microsoft.Diagnostics.Tracing.Parsers.Kernel;

namespace TestCost;

/// <summary>The CPU samples of the processes that the run started: who owns them and what kind of work they are.</summary>
internal static partial class Samples
{
    private const string TestAssembly = "Salon.Engine.Tests";
    // The trace library gives the test assembly's methods this module in place of their own.
    private const string Unplaced = "ManagedModule";
    private const string TestClass = "test class";
    private const string TestHelper = "test helper";
    private const string OtherSource = "another project of src";
    private const string Runner = "test runner and runtime";
    private const string Collection = "garbage collection";
    private const string Files = "file system";

    private static readonly string[] NamedProjects = ["Salon.Engine", "Salon.Core", "Salon.SourceControl.Simulated"];

    private static readonly string[] Owners = [.. NamedProjects, OtherSource, TestClass, TestHelper, Runner];

    private static readonly string[] Kinds = [Collection, "JIT", "JSON", Files, "other"];

    // The kernel's file systems and the filters on them, Defender's among them. Any other filter runs below fltmgr.
    private static readonly HashSet<string> FileDrivers = new(StringComparer.OrdinalIgnoreCase)
    {
        "ntfs", "refs", "refsv1", "fastfat", "exfat", "fltmgr", "wdfilter", "wcifs", "cldflt", "fileinfo",
        "luafv", "wof", "bindflt", "csvfs", "fsdepends", "applockerfltr", "mssecflt", "rdbss", "mrxsmb",
    };

    /// <summary>A method of salon or of the tests on a stack.</summary>
    private readonly record struct Frame(string Method, bool InTestClass);

    /// <summary>One stack of the run, with what it is counted as. Source runs from the innermost frame outward.</summary>
    private sealed record Stack(string Owner, string Kind, string? Self, string? Unnamed, List<Frame> Source)
    {
        public long Count { get; set; }
    }

    public static string Summary(string etl, int root, string symbols, string tree)
    {
        var converted = TraceLog.CreateFromEventTraceLogFile(etl, etl + "x", new TraceLogOptions { ConversionLog = TextWriter.Null });
        using var trace = new TraceLog(converted);

        var run = trace.Processes.Where(process => Started(process, root)).ToList();
        if (run.Count == 0)
        {
            throw new CommandFailedException("The trace holds no process of the run.");
        }

        var hosts = run.Where(IsTestHost).Select(process => process.ProcessIndex).ToHashSet();
        var mine = run.Select(process => process.ProcessIndex).ToHashSet();

        var sampled = new Dictionary<CallStackIndex, (TraceCallStack Stack, long Count)>();
        long host = 0, others = 0, stackless = 0;
        foreach (var data in trace.Events)
        {
            if (data is not SampledProfileTraceData sample || sample.Process() is not { } process || !mine.Contains(process.ProcessIndex))
            {
                continue;
            }

            if (hosts.Contains(process.ProcessIndex))
            {
                host += sample.Count;
            }
            else
            {
                others += sample.Count;
            }

            if (sample.CallStack() is not { } stack)
            {
                stackless += sample.Count;
                continue;
            }

            sampled[stack.CallStackIndex] = (stack, sampled.GetValueOrDefault(stack.CallStackIndex).Count + sample.Count);
        }

        var total = host + others;
        if (total == 0)
        {
            throw new CommandFailedException("The trace holds no CPU sample of the run.");
        }

        var projects = SourceProjects(tree);
        LoadSymbols(trace, symbols, sampled.Values, total, projects);

        var (runtimeSamples, runtimeNamed) = (false, false);
        var stacks = sampled.Values.Select(one =>
        {
            var classified = Classify(one.Stack, projects, ref runtimeSamples, ref runtimeNamed);
            classified.Count = one.Count;
            return classified;
        }).ToList();
        if (stackless > 0)
        {
            stacks.Add(new Stack(Runner, "other", null, "(no stack)", []) { Count = stackless });
        }

        var text = new StringBuilder();
        text.Append($"One run of `dotnet test tests/Salon.Engine.Tests --no-build` under ETW, with a sample of each running processor every {Profile.IntervalMs} ms. ");
        text.Append("No total is to be taken from this run, as sampling costs something itself.\n\n");
        var images = string.Join(", ", run.Where(process => !hosts.Contains(process.ProcessIndex)).Select(process => process.Name).Distinct().Order(StringComparer.OrdinalIgnoreCase));
        text.Append($"Sampled seconds: test host {Seconds(host)} s; the other processes of the run ({images}) {Seconds(others)} s; all {Seconds(total)} s. Every share below is of all of these.\n\n");

        var unnamed = stacks.Where(stack => stack.Unnamed is not null).ToList();
        var modules = string.Join(", ", unnamed.GroupBy(stack => stack.Unnamed)
            .OrderByDescending(group => group.Sum(stack => stack.Count)).Take(5)
            .Select(group => $"{group.Key} {Share(group.Sum(stack => stack.Count), total)}"));
        text.Append($"Samples with no method name: {Share(unnamed.Sum(stack => stack.Count), total)}");
        text.Append(unnamed.Count == 0 ? ".\n\n" : $", the most in {modules}.\n\n");
        text.Append($"Events lost by the session: {trace.EventsLost}.\n\n");

        if (trace.EventsLost > 0)
        {
            text.Append("**The session lost events, so samples and method names may be missing.**\n\n");
        }

        if (stacks.All(stack => stack.Source.Count == 0))
        {
            text.Append("**No method of salon or of the tests was named on any stack, so the owners and the methods cannot be used.**\n\n");
        }

        if (hosts.Count == 0)
        {
            text.Append("**No test host was found among the processes of the run.**\n\n");
        }

        if (!runtimeSamples || !runtimeNamed)
        {
            text.Append("**Garbage collection was not told from the rest of the runtime: no name of the native symbols of coreclr was found. Its samples are under \"other\".**\n\n");
        }

        Table(text, stacks, total);
        Methods(text, stacks, total);
        return text.ToString();
    }

    private static void Table(StringBuilder text, List<Stack> stacks, long total)
    {
        text.Append($"Owner against kind of work:\n\n| Owner | {string.Join(" | ", Kinds)} | all |\n|---|{string.Concat(Kinds.Select(_ => "---|"))}---|\n");
        foreach (var owner in Owners)
        {
            Row(owner, stacks.Where(stack => stack.Owner == owner).ToList());
        }

        Row("all", stacks);
        text.Append("\nThe owner is the innermost frame of salon or of the test project on the stack. The kind is that of the innermost frame that tells one.\n\n");

        void Row(string name, List<Stack> of) =>
            text.Append($"| {name} | {string.Join(" | ", Kinds.Select(kind => Share(of.Where(stack => stack.Kind == kind).Sum(stack => stack.Count), total)))} | {Share(of.Sum(stack => stack.Count), total)} |\n");
    }

    private static void Methods(StringBuilder text, List<Stack> stacks, long total)
    {
        var inside = new Dictionary<string, long>();
        var own = new Dictionary<string, long>();
        foreach (var stack in stacks)
        {
            // Once for a sample, however often the method is on its stack.
            foreach (var method in stack.Source.Where(frame => !frame.InTestClass).Select(frame => frame.Method).Distinct())
            {
                inside[method] = inside.GetValueOrDefault(method) + stack.Count;
            }

            if (stack.Self is { } self)
            {
                own[self] = own.GetValueOrDefault(self) + stack.Count;
            }
        }

        var largest = Largest(inside, 40);
        text.Append("Methods of salon and of the test helpers with the largest share of samples in or below them:\n\n```\n");
        foreach (var (method, count) in largest)
        {
            text.Append($"{Share(count, total),6}  {method}\n");
        }

        text.Append("```\n\nThe main callers of the first ten, each the nearest other method of salon or of the tests above, with its share of the method's samples. A continuation of an async method shows no caller.\n\n```\n");
        foreach (var (method, count) in largest.Take(10))
        {
            var callers = new Dictionary<string, long>();
            foreach (var stack in stacks)
            {
                // Above the outermost frame of the method, so that neither recursion nor an async method's own start is a caller.
                var at = stack.Source.FindLastIndex(frame => frame.Method == method);
                if (at >= 0)
                {
                    var caller = at + 1 < stack.Source.Count ? stack.Source[at + 1].Method : "(none)";
                    callers[caller] = callers.GetValueOrDefault(caller) + stack.Count;
                }
            }

            text.Append($"{method}\n");
            foreach (var (caller, calls) in Largest(callers, 3))
            {
                text.Append($"    {Share(calls, count),6}  {caller}\n");
            }
        }

        text.Append("```\n\nMethods with the largest share of their own:\n\n```\n");
        foreach (var (method, count) in Largest(own, 25))
        {
            text.Append($"{Share(count, total),6}  {method}\n");
        }

        text.Append("```\n\n");
    }

    private static List<(string Method, long Count)> Largest(Dictionary<string, long> counts, int most) =>
        [.. counts.OrderByDescending(one => one.Value).ThenBy(one => one.Key, StringComparer.Ordinal).Take(most).Select(one => (one.Key, one.Value))];

    private static bool Started(TraceProcess process, int root)
    {
        // Bounded, as a reused process id can make the parents a ring.
        var one = process;
        for (var depth = 0; one is not null && depth < 32; depth++, one = one.Parent)
        {
            if (one.ProcessID == root)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTestHost(TraceProcess process) =>
        process.Name.StartsWith("testhost", StringComparison.OrdinalIgnoreCase)
        || (process.Name.Equals("dotnet", StringComparison.OrdinalIgnoreCase) && process.CommandLine.Contains("testhost.dll", StringComparison.OrdinalIgnoreCase));

    // A trace gives the names of modules in lower case.
    private static HashSet<string> SourceProjects(string tree) =>
        new([.. Directory.EnumerateDirectories(Path.Combine(tree, "src"))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj"))
            .Select(project => XDocument.Load(project).Descendants("AssemblyName").FirstOrDefault()?.Value ?? Path.GetFileNameWithoutExtension(project))], StringComparer.OrdinalIgnoreCase);

    // The symbols of what is not built here, from Microsoft's public server: the runtime's and the kernel's names.
    private static void LoadSymbols(TraceLog trace, string cache, IEnumerable<(TraceCallStack Stack, long Count)> sampled, long total, HashSet<string> projects)
    {
        var modules = new Dictionary<TraceModuleFile, long>();
        foreach (var (stack, count) in sampled)
        {
            var seen = new HashSet<TraceModuleFile>();
            for (var frame = stack; frame is not null; frame = frame.Caller)
            {
                if (frame.CodeAddress.ModuleFile is { } module && seen.Add(module))
                {
                    modules[module] = modules.GetValueOrDefault(module) + count;
                }
            }
        }

        using var log = new StringWriter();
        using var reader = new SymbolReader(log, $"SRV*{cache}*https://msdl.microsoft.com/download/symbols");
        foreach (var (module, count) in modules)
        {
            // A module of little weight cannot show in the lists, and each one asks the server.
            if (count * 1000 < total || projects.Contains(module.Name) || module.Name.Equals(TestAssembly, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                trace.CodeAddresses.LookupSymbolsForModule(reader, module);
            }
            catch (Exception failed)
            {
                // The samples stay without names, which the summary counts.
                Console.WriteLine($"No symbols for {module.Name}: {failed.Message}");
            }
        }
    }

    private static Stack Classify(TraceCallStack innermost, HashSet<string> projects, ref bool runtimeSamples, ref bool runtimeNamed)
    {
        string? owner = null, kind = null, self = null, unnamed = null;
        var source = new List<Frame>();
        for (var frame = innermost; frame is not null; frame = frame.Caller)
        {
            var address = frame.CodeAddress;
            var method = address.Method;
            var module = (method?.MethodModuleFile ?? address.ModuleFile)?.Name ?? "";
            var name = method?.FullMethodName ?? "";
            var runtime = module.Equals("coreclr", StringComparison.OrdinalIgnoreCase);
            runtimeSamples |= runtime;
            runtimeNamed |= runtime && name.Length > 0;
            kind ??= KindOf(module, name);

            var ofTests = module.Equals(TestAssembly, StringComparison.OrdinalIgnoreCase)
                || (module == Unplaced && name.StartsWith(TestAssembly + ".", StringComparison.Ordinal));
            var ofSalon = projects.Contains(module);
            (string Type, string Method)? managed = (ofTests || ofSalon) && name.Length > 0 ? MethodNames.Source(name) : null;
            var testClass = ofTests && managed?.Type.EndsWith("Tests", StringComparison.Ordinal) == true;
            if (managed is { } found)
            {
                source.Add(new Frame(found.Method, testClass));
                owner ??= ofTests ? (testClass ? TestClass : TestHelper) : NamedProjects.FirstOrDefault(project => project.Equals(module, StringComparison.OrdinalIgnoreCase)) ?? OtherSource;
            }

            if (frame == innermost)
            {
                if (name.Length == 0)
                {
                    unnamed = module.Length == 0 ? "(unknown module)" : module;
                }
                else
                {
                    // A native name has no namespace, or "::", and is given with its module.
                    self = managed?.Method
                        ?? (name.Contains("::", StringComparison.Ordinal) || !name.Contains('.') ? $"{module}!{name}" : MethodNames.Source(name).Method);
                }
            }
        }

        return new Stack(owner ?? Runner, kind ?? "other", self, unnamed, source);
    }

    private static string? KindOf(string module, string name) => module.ToLowerInvariant() switch
    {
        "clrjit" => "JIT",
        "clrgc" or "clrgcexp" => Collection,
        "coreclr" when GarbageCollector().IsMatch(name) => Collection,
        "system.text.json" => "JSON",
        _ when FileDrivers.Contains(module) || FileTypes().IsMatch(name) => Files,
        _ => null,
    };

    private static string Seconds(long samples) => $"{samples * Profile.IntervalMs / 1000.0:F1}";

    private static string Share(long part, long whole) => $"{100.0 * part / whole:F1}%";

    [GeneratedRegex(@"gc_heap::|WKS::|SVR::|GCHeap::|GCScan::|GcScanRoots|GarbageCollect|gc_thread")]
    private static partial Regex GarbageCollector();

    [GeneratedRegex(@"^(System\.IO\.(File|FileInfo|FileStream|FileStatus|FileSystem|FileSystemInfo|Directory|DirectoryInfo|RandomAccess|Strategies|Enumeration)\b|Microsoft\.Win32\.SafeHandles\.SafeFileHandle\b)")]
    private static partial Regex FileTypes();
}
