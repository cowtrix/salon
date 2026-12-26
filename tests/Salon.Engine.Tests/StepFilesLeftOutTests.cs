using Salon.Core;
using Salon.Providers;

namespace Salon.Engine.Tests;

public sealed class StepFilesLeftOutTests
{
    private const int FileLimit = 2 * 1024 * 1024;
    private static readonly string Large = new('x', FileLimit + 1);

    private static StepFiles Files(SimulatedTestRepo repo) =>
        StepFiles.For(ProviderCapabilities.NeedsFileTools, StepKind.Verify, repo.Root, null, null)!;

    private static string List(StepFiles files, string prefix) => files.Read("list_files", [prefix], default).Text;

    private static string Search(StepFiles files, string query, string prefix, string include = "") =>
        files.Read("search_files", [query, prefix, "0", "0", "100", "false", include], default).Text;

    [Fact]
    public void A_file_over_the_size_limit_is_named_only_under_its_prefix()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("logs/big.txt", Large);
        repo.Write("logs/big.bin", Large + "\0");
        var files = Files(repo);

        foreach (var text in new[] { List(files, "logs/"), Search(files, "readme", "logs/"), List(files, "") })
        {
            Assert.Contains("logs/big.txt", text);
            Assert.DoesNotContain("big.bin", text);
        }
        Assert.Contains("No matches.", Search(files, "readme", "logs/"));
        Assert.DoesNotContain("big.txt", List(files, "src/"));
        Assert.Equal("No matches.", Search(files, "absent", "src/"));
        Assert.DoesNotContain("big.txt", Search(files, "readme", "", "*.md"));
        Assert.Contains("logs/big.txt", Search(files, "readme", "", "*.txt"));
    }

    [Fact]
    public void Many_left_out_files_are_counted_and_do_not_crowd_out_the_matches()
    {
        using var repo = new SimulatedTestRepo();
        for (var i = 10; i < 22; i++)
        {
            repo.Write($"logs/{i}.txt", Large);
        }
        repo.Write("logs/small.txt", "found");

        var text = Search(Files(repo), "found", "logs/");

        Assert.Contains("logs/19.txt and 2 more", text);
        Assert.DoesNotContain("logs/20.txt", text);
        Assert.Contains("logs/small.txt:1: found", text);
    }

    [Fact]
    public void The_folder_the_total_limit_cut_short_is_named_only_where_something_under_the_prefix_was_left_out()
    {
        using var repo = new SimulatedTestRepo();
        var full = new string('x', FileLimit);
        // These 32 files fill the 64 MiB, so a/32.txt and the folders after a/ are not read.
        repo.Write("README.md", full);
        for (var i = 1; i <= 32; i++)
        {
            repo.Write($"a/{i:00}.txt", full);
        }
        var files = Files(repo);

        Assert.StartsWith("Left out, the total limit cut short: a/.", List(files, ""));
        Assert.StartsWith("Left out, the total limit cut short: a/.", List(files, "a/"));
        Assert.StartsWith("Left out, the total limit cut short: src/.", List(files, "src/"));
        Assert.StartsWith("Left out, the total limit cut short: src/.", Search(files, "existing", "src/existing"));
        Assert.Equal("README.md", List(files, "README").Trim());
    }

    [Fact]
    public void A_file_that_could_not_be_read_is_named_only_under_its_prefix()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("logs/held.txt", "held");
        using var held = new FileStream(Path.Combine(repo.Root, "logs", "held.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var files = Files(repo);

        Assert.Contains("logs/held.txt", List(files, "logs/"));
        Assert.DoesNotContain("held.txt", List(files, "src/"));
    }
}
