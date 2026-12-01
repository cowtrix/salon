using System.Text.RegularExpressions;

namespace Salon.Core.Tests;

/// <summary>What this repository's <c>AGENTS.md</c> names is there, so that it does not go stale unseen.</summary>
public partial class AgentsFileTests
{
    private static readonly string Root = FindRoot();

    private static readonly string Text = File.ReadAllText(Path.Combine(Root, "AGENTS.md"));

    private static readonly string[] Sources = [.. Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories).Where(Built)];

    private static readonly string[] Tests = [.. Directory.EnumerateFiles(Path.Combine(Root, "tests"), "*.cs", SearchOption.AllDirectories).Where(Built)];

    [Fact]
    public void Every_path_it_names_is_in_the_repository()
    {
        var listed = Text[(Text.IndexOf("```", StringComparison.Ordinal) + 3)..];
        listed = listed[..listed.IndexOf("```", StringComparison.Ordinal)];
        var paths = Quoted()
            .Concat(listed.Split('\n').Select(line => line.Trim().Split(' ')[0]))
            .Where(p => (p.StartsWith("src/", StringComparison.Ordinal) || p.StartsWith("tests/", StringComparison.Ordinal) || p.StartsWith("docs/", StringComparison.Ordinal) || RootFile().IsMatch(p))
                && !p.Contains('*', StringComparison.Ordinal) && !p.Contains('<', StringComparison.Ordinal))
            .Distinct()
            .ToList();

        Assert.Contains("docs/salon/plans/test_tiers_plan.md", paths);
        Assert.Contains("Directory.Build.rsp", paths);
        Assert.All(paths, p => Assert.True(File.Exists(Path.Combine(Root, p)) || Directory.Exists(Path.Combine(Root, p)), $"AGENTS.md names {p}, which is not there."));
    }

    [Fact]
    public void Every_project_test_and_type_it_names_is_in_the_code()
    {
        var quoted = Quoted().Distinct().ToList();

        var projects = quoted.Where(q => ProjectName().IsMatch(q)).ToList();
        Assert.Contains("Salon.Providers.Abstractions", projects);
        Assert.All(projects, p => Assert.True(Directory.Exists(Path.Combine(Root, "src", p)), $"AGENTS.md names the project {p}, which is not there."));

        var classes = quoted.Where(q => TestClass().IsMatch(q)).ToList();
        Assert.Contains("HostSourceTests", classes);
        Assert.All(classes, c => Assert.True(Tests.Any(f => Regex.IsMatch(File.ReadAllText(f), $@"\bclass {c}\b")), $"AGENTS.md names {c}, which no test declares."));

        var methods = quoted.Where(q => TestMethod().IsMatch(q)).ToList();
        Assert.NotEmpty(methods);
        Assert.All(methods, m => Assert.True(Tests.Any(f => File.ReadAllText(f).Contains($" {m}(", StringComparison.Ordinal)), $"AGENTS.md names the test {m}, which is not there."));

        var members = quoted.Where(q => Member().IsMatch(q) && !ProjectName().IsMatch(q)).ToList();
        Assert.Contains("Policy.BuiltInProtectedPaths", members);
        Assert.All(members, m =>
        {
            var (type, member) = (m[..m.IndexOf('.', StringComparison.Ordinal)], m[(m.IndexOf('.', StringComparison.Ordinal) + 1)..]);
            Assert.True(Sources.Any(f => File.ReadAllText(f) is var source && Regex.IsMatch(source, $@"\bclass {type}\b") && source.Contains($" {member} ", StringComparison.Ordinal)), $"AGENTS.md names {m}, which is not there.");
        });
    }

    private static IEnumerable<string> Quoted() => InlineCode().Matches(Text).Select(m => m.Groups[1].Value);

    private static bool Built(string path) =>
        !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return directory.FullName;
    }

    [GeneratedRegex("`([^`\n]+)`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"^[A-Z][A-Za-z.]*\.(md|props|rsp|json|slnx)$")]
    private static partial Regex RootFile();

    [GeneratedRegex(@"^Salon(\.[A-Z][A-Za-z]*)+$")]
    private static partial Regex ProjectName();

    [GeneratedRegex(@"^[A-Z][A-Za-z]*(Tests|Scanner)$")]
    private static partial Regex TestClass();

    [GeneratedRegex(@"^[A-Z][a-z]*(_[A-Za-z0-9]+)+$")]
    private static partial Regex TestMethod();

    [GeneratedRegex(@"^[A-Z][A-Za-z]*\.[A-Z][A-Za-z]*$")]
    private static partial Regex Member();
}
