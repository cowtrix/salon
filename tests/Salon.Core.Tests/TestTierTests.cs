using System.Text.RegularExpressions;

namespace Salon.Core.Tests;

/// <summary>
/// Reads the source of every test project. A test with no Tier is in the first tier, which starts no process;
/// what starts one is found by text, through the helpers that do it for a test.
/// </summary>
public partial class TestTierTests
{
    private static readonly string[] Tiers = ["process", "slow", "live", "flaky"];

    /// <summary>
    /// Text that starts a process or opens a socket where it stands: the framework's own, and the doors into
    /// salon that do it behind them.
    /// </summary>
    private static readonly string[] Starters =
    [
        "Process.Start(", "new ProcessStartInfo(", "new Driver(", "new TaskArchive(", "new ClaudeCodeProvider(",
        "McpToolServer.StartAsync(", "HostApp.Build(", "Git.FindRoot(", ".OfFolder(", "new TaskLauncher(",
        "HeadlessBrowser.StartAsync(", "InProcessSalon.Server.StartAsync(",
        // The same objects as the engine's registration makes them.
        "TestEngine.Driver(", "<DriverFactory>(", "<TaskArchiveFactory>(",
    ];

    /// <summary>Text that starts salon itself, which reads a data folder.</summary>
    private static readonly string[] SalonStarters = ["salon.dll", "new TaskLauncher(", "HostApp.Build("];

    [GeneratedRegex(@"^(?:public|internal)[^\r\n;(]*?\b(?:class|record|struct)\s+(\w+)", RegexOptions.Multiline)]
    private static partial Regex TypeDeclaration();

    [GeneratedRegex(@"^(?:[ \t]+\[[^\r\n]*\r?\n)*?[ \t]+\[(?:Fact|Theory)\b", RegexOptions.Multiline)]
    private static partial Regex TestAttribute();

    [GeneratedRegex(@"^[ \t]+(?:public|private|internal|protected)[^\r\n;=]*?\b(\w+)\(", RegexOptions.Multiline)]
    private static partial Regex MemberDeclaration();

    [GeneratedRegex(@"\[Trait\(""Tier"", ""(\w+)""\)\]")]
    private static partial Regex TierTrait();

    [GeneratedRegex(@"<Compile Include=""(\.\.[^""]+\.cs)""")]
    private static partial Regex LinkedFile();

    /// <summary><c>TestRepo</c> made, by name or by a target-typed <c>new</c>. Its static members start nothing.</summary>
    [GeneratedRegex(@"\bnew\s+(?:\w+\.)*TestRepo\b|\bTestRepo\??\s+\w+(?:\([^)\r\n]*\)|\s*\{[^}\r\n]*\})?\s*=>?\s*new\s*\(")]
    private static partial Regex TestRepoMade();

    internal sealed record TypeSource(string File, string Name, string Attributes, string Preamble, string Body)
    {
        public bool HasTests => TestAttribute().IsMatch(Body);
    }

    [Fact]
    public void A_test_with_no_tier_starts_no_process()
    {
        var found = TestProjects().SelectMany(Unmarked).ToList();

        Assert.True(found.Count == 0, "These start a process and have no Tier:\n" + string.Join('\n', found));
    }

    /// <summary>
    /// Salon started by a test reads the data folder <c>SALON_HOME</c> names, and the machine's where it names none: its
    /// queue, its list of repositories, its runs. A project that starts salon names another for every process it starts.
    /// </summary>
    [Fact]
    public void A_project_that_starts_salon_keeps_it_off_the_machines_data_folder()
    {
        var found = TestProjects()
            .Where(project => project.Any(t => SalonStarters.Any(t.Body.Contains)))
            .Where(project => !project.Any(t => t.Body.Contains("[ModuleInitializer]", StringComparison.Ordinal)
                && t.Body.Contains("\"SALON_HOME\"", StringComparison.Ordinal)
                && t.Body.Contains("Environment.SetEnvironmentVariable(", StringComparison.Ordinal)))
            .Select(project => project[0].File.Split('/', '\\')[0])
            .ToList();

        Assert.True(found.Count == 0, "These start salon and set no SALON_HOME for every process they start:\n" + string.Join('\n', found));
    }

    [Fact]
    public void Every_tier_is_one_of_the_known_three()
    {
        var used = TestProjects().SelectMany(project => project).SelectMany(t => TierTrait().Matches(t.Attributes + t.Body)).Select(m => m.Groups[1].Value).Distinct();

        Assert.All(used, tier => Assert.Contains(tier, Tiers));
    }

    [Fact]
    public void The_scan_finds_a_process_started_directly_through_a_helper_through_a_member_and_in_what_a_class_shares()
    {
        var types = Split("Made.cs", """
            internal static class Runner
            {
                public static void Run() => Process.Start(info);
            }

            internal sealed class Wrapper
            {
                public void Go() => Runner.Run();
            }

            public class MadeTests
            {
                [Fact]
                public void Plain() => Assert.True(true);

                [Fact]
                public void Direct() => Process.Start(info);

                [Trait("Tier", "process")]
                [Fact]
                public void Marked_above() => Process.Start(info);

                [Theory]
                [Trait("Tier", "process")]
                [InlineData(1)]
                public void Marked_below(int n) => Help();

                [Fact]
                public void Through_a_member() => Help();

                private static void Help() => new Wrapper().Go();

                [Fact]
                public void Plain_again() => Assert.True(true);
            }

            public class SharedTests
            {
                private readonly Wrapper _wrapper = new();

                [Fact]
                public void Anything() => Assert.True(true);
            }

            [Trait("Tier", "process")]
            public class MarkedTests
            {
                [Fact]
                public void Anything() => Process.Start(info);
            }
            """);

        Assert.Equal(["Runner", "Wrapper"], ProcessHelpers(types).Order());
        Assert.Equal(
            ["Made.cs: MadeTests.Direct, which has \"Process.Start(\"", "Made.cs: MadeTests.Through_a_member, through Wrapper", "Made.cs: SharedTests, through Wrapper"],
            Unmarked(types).Order());
    }

    // A test starts git only where that is what it tests, or where the simulated repository will not do. The
    // contract's fixtures under SourceControl are the first of these as a whole.
    [Fact]
    public void A_process_class_or_test_on_TestRepo_says_why_above_its_mark()
    {
        var projects = TestProjects();
        var uses = projects.SelectMany(MarkedOnTestRepo)
            .Where(use => !use.Where.Replace('\\', '/').StartsWith("Salon.Core.Tests/SourceControl/", StringComparison.Ordinal))
            .ToList();
        var found = uses.Where(use => !use.SaysWhy).Select(use => use.Where).Distinct().ToList();

        Assert.NotEmpty(projects.SelectMany(project => project));
        Assert.NotEmpty(uses);
        Assert.True(found.Count == 0, "These start git through TestRepo and have no comment above their process mark saying why:\n" + string.Join('\n', found));
    }

    [Fact]
    public void The_scan_finds_a_process_mark_on_TestRepo_with_no_comment_above_it()
    {
        var types = Split("Made.cs", """
            internal sealed class Served
            {
                internal TestRepo Repo { get; } = new();
            }

            [Trait("Tier", "process")]
            public class BareTests
            {
                [Fact]
                public void Anything() => new TestRepo();
            }

            // Why.
            [Trait("Tier", "process")]
            public class ExplainedTests
            {
                private readonly TestRepo _repo = new();

                [Fact]
                public void Anything() => Assert.True(true);
            }

            [Trait("Tier", "process")]
            public class SharedTests(Served served) : IClassFixture<Served>
            {
                [Fact]
                public void Anything() => Assert.True(true);
            }

            public class MixedTests
            {
                [Trait("Tier", "process")]
                [Fact]
                public void Bare() => Help();

                // Why.
                [Trait("Tier", "process")]
                [Fact]
                public void Explained() => new TestRepo();

                [Fact]
                [Trait("Tier", "process")]
                public void Bare_below() => new Engine.Tests.TestRepo();

                [Trait("Tier", "process")]
                [Fact]
                public void Elsewhere() => new SimulatedTestRepo();

                [Fact]
                public void Plain() => Assert.True(true);

                private static void Help() => new TestRepo();
            }
            """);

        Assert.Equal(
            ["Made.cs: BareTests", "Made.cs: MixedTests.Bare", "Made.cs: MixedTests.Bare_below", "Made.cs: SharedTests"],
            MarkedOnTestRepo(types).Where(use => !use.SaysWhy).Select(use => use.Where).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["Made.cs: ExplainedTests", "Made.cs: MixedTests.Explained"],
            MarkedOnTestRepo(types).Where(use => use.SaysWhy).Select(use => use.Where).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// The tests of one project that start a process and have no Tier, each with what made it look so; a class by its
    /// name alone when what its tests share does.
    /// </summary>
    private static List<string> Unmarked(List<TypeSource> types)
    {
        var helpers = ProcessHelpers(types);
        var found = new List<string>();
        foreach (var type in types.Where(t => t.HasTests && !TierTrait().IsMatch(t.Attributes)))
        {
            var (shared, tests, reaching) = Parts(type, helpers, Reaches);
            if (Reaches(shared, reaching))
            {
                found.Add($"{type.File}: {type.Name}, {Why(shared, "", helpers, reaching)}");
            }
            else
            {
                foreach (var (_, text) in tests.Where(test => !TierTrait().IsMatch(test.Text) && Reaches(test.Text, reaching)))
                {
                    var name = MemberDeclaration().Match(text).Groups[1].Value;
                    found.Add($"{type.File}: {type.Name}.{name}, {Why(text, name, helpers, reaching)}");
                }
            }
        }

        return found;
    }

    /// <summary>The text that starts a process in <paramref name="text"/>, or else a helper or member it names that does.</summary>
    private static string Why(string text, string own, HashSet<string> helpers, HashSet<string> reaching) =>
        Starters.FirstOrDefault(text.Contains) is { } starter ? $"which has \"{starter}\""
        : $"through {helpers.Order(StringComparer.Ordinal).Concat(reaching.Order(StringComparer.Ordinal)).FirstOrDefault(name => name != own && Names(text, [name])) ?? own}";

    /// <summary>The classes and tests marked <c>process</c> that use <c>TestRepo</c>, and whether a comment is above the mark.</summary>
    private static List<(string Where, bool SaysWhy)> MarkedOnTestRepo(List<TypeSource> types)
    {
        var helpers = Helpers(types, ReachesTestRepo);
        var found = new List<(string, bool)>();
        foreach (var type in types.Where(t => t.HasTests))
        {
            var (shared, tests, reaching) = Parts(type, helpers, ReachesTestRepo);
            if (ProcessMark(type.Preamble) is var onClass and >= 0)
            {
                if (ReachesTestRepo(type.Body, reaching))
                {
                    found.Add(($"{type.File}: {type.Name}", CommentAbove(type.Preamble, onClass)));
                }

                continue;
            }

            foreach (var (start, text) in tests)
            {
                if (ProcessMark(text) is var mark and >= 0 && (ReachesTestRepo(shared, reaching) || ReachesTestRepo(text, reaching)))
                {
                    found.Add(($"{type.File}: {type.Name}.{MemberDeclaration().Match(text).Groups[1].Value}", CommentAbove(type.Body, start + mark)));
                }
            }
        }

        return found;
    }

    private static int ProcessMark(string text) => text.IndexOf("[Trait(\"Tier\", \"process\")]", StringComparison.Ordinal);

    private static bool CommentAbove(string text, int mark) =>
        text[..mark].Split('\n') is [.., var above, _] && above.TrimStart().StartsWith("//", StringComparison.Ordinal);

    /// <summary>
    /// A class cut into what its tests share and each test with where it starts, and the names that reach what
    /// <paramref name="reaches"/> looks for: the helpers, and the members of the class that do.
    /// </summary>
    private static (string Shared, List<(int Start, string Text)> Tests, HashSet<string> Reaching) Parts(
        TypeSource type, HashSet<string> helpers, Func<string, IEnumerable<string>, bool> reaches)
    {
        var cuts = TestAttribute().Matches(type.Body).Select(m => m.Index).Append(type.Body.Length).ToArray();
        var shared = type.Body[..cuts[0]];
        var tests = cuts.Zip(cuts.Skip(1), (from, to) => (from, type.Body[from..to])).ToList();

        // A member of the class that starts a process makes a starter of every test that calls it.
        var reaching = new HashSet<string>(helpers);
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var part in tests.Select(test => test.Item2).Append(shared).Where(part => reaches(part, reaching)))
            {
                grew |= MemberDeclaration().Matches(part).Count(m => reaching.Add(m.Groups[1].Value)) > 0;
            }
        }

        return (shared, tests, reaching);
    }

    private static bool Reaches(string text, IEnumerable<string> names) => Starters.Any(text.Contains) || Names(text, names);

    private static bool ReachesTestRepo(string text, IEnumerable<string> names) => TestRepoMade().IsMatch(text) || Names(text, names);

    internal static bool Names(string text, IEnumerable<string> names) =>
        names.Any(name => Regex.IsMatch(text, $@"\b{Regex.Escape(name)}\b"));

    /// <summary>The types that are not tests and start a process, themselves or through another of them.</summary>
    private static HashSet<string> ProcessHelpers(List<TypeSource> types) => Helpers(types, Reaches);

    internal static HashSet<string> Helpers(List<TypeSource> types, Func<string, IEnumerable<string>, bool> reaches)
    {
        var helpers = new HashSet<string>();
        while (types.Where(t => !t.HasTests && !helpers.Contains(t.Name) && reaches(t.Body, helpers)).ToList() is { Count: > 0 } more)
        {
            helpers.UnionWith(more.Select(t => t.Name));
        }

        return helpers;
    }

    /// <summary>The types of each test project: those of its own files and of the files it links from another.</summary>
    internal static List<List<TypeSource>> TestProjects()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        var tests = Path.Combine(directory.FullName, "tests");
        var projects = new List<List<TypeSource>>();
        foreach (var project in Directory.EnumerateFiles(tests, "*.csproj", SearchOption.AllDirectories))
        {
            var folder = Path.GetDirectoryName(project)!;
            var own = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(file => !Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));
            var linked = LinkedFile().Matches(File.ReadAllText(project)).Select(m => Path.GetFullPath(Path.Combine(folder, m.Groups[1].Value)));
            projects.Add([.. own.Concat(linked)
                // TestEngine only hands on what a test asks of it, so the test is found by what it asks.
                .Where(file => Path.GetFileName(file) is not ("TestTierTests.cs" or "RealUseTests.cs" or "TestEngine.cs"))
                .SelectMany(file => Split(Path.GetRelativePath(tests, file), File.ReadAllText(file)))]);
        }

        return projects;
    }

    /// <summary>The types declared at the left margin, each with the attribute and comment lines above it.</summary>
    internal static List<TypeSource> Split(string file, string text)
    {
        var declarations = TypeDeclaration().Matches(text);
        var types = new List<TypeSource>();
        var end = text.Length;
        for (var i = declarations.Count - 1; i >= 0; i--)
        {
            var start = declarations[i].Index;
            var above = string.Join('\n', text[..start].TrimEnd().Split('\n').Reverse().TakeWhile(line => line.TrimStart().StartsWith('[')));
            var preamble = string.Join('\n', text[..start].TrimEnd().Split('\n').Reverse()
                .TakeWhile(line => line.TrimStart().StartsWith('[') || line.TrimStart().StartsWith("//", StringComparison.Ordinal)).Reverse());
            types.Add(new TypeSource(file, declarations[i].Groups[1].Value, above, preamble, text[start..end]));
            end = start - above.Length;
        }

        return types;
    }
}
