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
        "McpToolServer.StartAsync(", "HostApp.Build(", "Git.FindRoot(", "SpendingLimit.Of(", "new TaskLauncher(",
        "HeadlessBrowser.StartAsync(",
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

    private sealed record TypeSource(string File, string Name, string Attributes, string Body)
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
        Assert.Equal(["Made.cs: MadeTests.Direct", "Made.cs: MadeTests.Through_a_member", "Made.cs: SharedTests"], Unmarked(types).Order());
    }

    /// <summary>The tests of one project that start a process and have no Tier; a class by its name alone when what its tests share does.</summary>
    private static List<string> Unmarked(List<TypeSource> types)
    {
        var helpers = ProcessHelpers(types);
        var found = new List<string>();
        foreach (var type in types.Where(t => t.HasTests && !TierTrait().IsMatch(t.Attributes)))
        {
            var cuts = TestAttribute().Matches(type.Body).Select(m => m.Index).Append(type.Body.Length).ToArray();
            var shared = type.Body[..cuts[0]];
            var tests = cuts.Zip(cuts.Skip(1), (from, to) => type.Body[from..to]).ToList();

            // A member of the class that starts a process makes a starter of every test that calls it.
            var reaching = new HashSet<string>(helpers);
            for (var grew = true; grew;)
            {
                grew = false;
                foreach (var part in tests.Append(shared).Where(part => Reaches(part, reaching)))
                {
                    grew |= MemberDeclaration().Matches(part).Count(m => reaching.Add(m.Groups[1].Value)) > 0;
                }
            }

            if (Reaches(shared, reaching))
            {
                found.Add($"{type.File}: {type.Name}");
            }
            else
            {
                found.AddRange(tests.Where(test => !TierTrait().IsMatch(test) && Reaches(test, reaching))
                    .Select(test => $"{type.File}: {type.Name}.{MemberDeclaration().Match(test).Groups[1].Value}"));
            }
        }

        return found;
    }

    private static bool Reaches(string text, IEnumerable<string> names) =>
        Starters.Any(text.Contains) || names.Any(name => Regex.IsMatch(text, $@"\b{Regex.Escape(name)}\b"));

    /// <summary>The types that are not tests and start a process, themselves or through another of them.</summary>
    private static HashSet<string> ProcessHelpers(List<TypeSource> types)
    {
        var helpers = new HashSet<string>();
        while (types.Where(t => !t.HasTests && !helpers.Contains(t.Name) && Reaches(t.Body, helpers)).ToList() is { Count: > 0 } more)
        {
            helpers.UnionWith(more.Select(t => t.Name));
        }

        return helpers;
    }

    /// <summary>The types of each test project: those of its own files and of the files it links from another.</summary>
    private static List<List<TypeSource>> TestProjects()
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
                .Where(file => Path.GetFileName(file) != "TestTierTests.cs")
                .SelectMany(file => Split(Path.GetRelativePath(tests, file), File.ReadAllText(file)))]);
        }

        return projects;
    }

    /// <summary>The types declared at the left margin, each with the attribute lines above it.</summary>
    private static List<TypeSource> Split(string file, string text)
    {
        var declarations = TypeDeclaration().Matches(text);
        var types = new List<TypeSource>();
        var end = text.Length;
        for (var i = declarations.Count - 1; i >= 0; i--)
        {
            var start = declarations[i].Index;
            var above = string.Join('\n', text[..start].TrimEnd().Split('\n').Reverse().TakeWhile(line => line.TrimStart().StartsWith('[')));
            types.Add(new TypeSource(file, declarations[i].Groups[1].Value, above, text[start..end]));
            end = start - above.Length;
        }

        return types;
    }
}
