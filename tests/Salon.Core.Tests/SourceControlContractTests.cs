using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Salon.Core.Tests;

public partial class SourceControlContractTests
{
    private const string ProjectName = "Salon.SourceControl.Abstractions";

    // Whole words, so that "digit" and the like pass.
    [GeneratedRegex(@"(\bgit\b|\.git\b|\bGIT_|rev-parse|\brefs/|\bworktrees?\b|\bporcelain\b|HEAD\^)", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    // The project file has to name the implementation that may see the contract's internals. Only this declaration passes.
    private const string Visibility = "<InternalsVisibleTo Include=\"Salon.SourceControl.Git\" />";

    private static List<string> Hits(string file, IReadOnlyList<string> lines)
    {
        var hits = new List<string>();
        var allowed = file == ProjectName + ".csproj";
        for (var i = 0; i < lines.Count; i++)
        {
            if (allowed && lines[i].Trim() == Visibility)
            {
                allowed = false;
                continue;
            }

            foreach (Match match in Forbidden().Matches(lines[i]))
            {
                hits.Add($"{file}:{i + 1}: {match.Value}");
            }
        }

        return hits;
    }

    private static string Solution()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return directory.FullName;
    }

    private static IEnumerable<string> Own(string folder, string pattern) =>
        Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    [Fact]
    public void No_file_of_the_contract_mentions_git()
    {
        var folder = Path.Combine(Solution(), "src", ProjectName);
        var files = Own(folder, "*.cs").Concat(Own(folder, "*.csproj")).ToList();
        Assert.NotEmpty(files);

        Assert.Empty(files.SelectMany(file => Hits(Path.GetRelativePath(folder, file), File.ReadAllLines(file))));
    }

    [Fact]
    public void The_word_scan_passes_one_declaration_in_the_project_file_and_nothing_else()
    {
        const string project = ProjectName + ".csproj";
        var declaration = "    " + Visibility;

        Assert.Empty(Hits(project, [declaration]));
        Assert.NotEmpty(Hits(project, [declaration, declaration]));
        Assert.NotEmpty(Hits(project, [declaration + " <!-- git -->"]));
        Assert.NotEmpty(Hits(project, ["<InternalsVisibleTo Include=\"Salon.SourceControl.Git.Tests\" />"]));
        Assert.NotEmpty(Hits("Types.cs", [declaration]));
    }

    [Fact]
    public void The_word_scan_catches_the_words_and_lets_others_pass()
    {
        foreach (var bad in new[] { "uses Git", "a .git folder", "GIT_DIR", "rev-parse x", "refs/heads", "a worktree", "porcelain", "HEAD^1" })
        {
            Assert.Matches(Forbidden(), bad);
        }

        foreach (var good in new[] { "a digit", "digital", "legit", "working copy", "repository folder" })
        {
            Assert.DoesNotMatch(Forbidden(), good);
        }
    }

    [Fact]
    public void The_contract_references_the_core_and_no_other_project_of_salon()
    {
        var project = Path.Combine(Solution(), "src", ProjectName, ProjectName + ".csproj");

        var references = XDocument.Load(project).Descendants("ProjectReference").Select(reference => (string?)reference.Attribute("Include"));

        Assert.Equal([@"..\Salon.Core\Salon.Core.csproj"], references);
    }

    [Fact]
    public void No_other_project_references_the_contract_yet()
    {
        var root = Solution();
        var referrers = new[] { "src", "tests" }
            .SelectMany(top => Own(Path.Combine(root, top), "*.csproj"))
            .Where(file => Path.GetFileNameWithoutExtension(file) != ProjectName)
            // The simulation and the suite that holds it to the contract are the contract's first users.
            .Where(file => Path.GetFileNameWithoutExtension(file) is not ("Salon.SourceControl.Simulated" or "Salon.Core.Tests"))
            // The git implementation is the first project to hold the contract (step B2 of the test tiers plan).
            .Where(file => Path.GetFileNameWithoutExtension(file) != "Salon.SourceControl.Git")
            .Where(file => File.ReadAllText(file).Contains(ProjectName, StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file))
            .ToList();

        Assert.Empty(referrers);
    }
}
