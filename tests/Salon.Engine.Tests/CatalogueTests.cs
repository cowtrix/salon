using System.Text.Json;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>
/// The allocator over one folder. There is no command that mints, so parallel <see cref="Catalogue"/> instances
/// over one folder stand for several processes: they share nothing but the folder and the lock file.
/// </summary>
// Its two tests on a repository read the .git directory and git's status, and a plain folder is asked of git.
[Trait("Tier", "process")]
public class CatalogueTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "cat-" + Guid.NewGuid().ToString("N")[..12]);

    public CatalogueTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_root, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }

        CatalogueFixtures.Delete(CatalogueFixtures.FallbackFolder(_root));
    }

    private string FilePath => Path.Combine(_root, "docs", "salon", "catalogue.json");

    private Catalogue Make(string prefix = "SAL") => new(_root, prefix);

    // The folder is no repository. A catalogue asking git that starts a process under the lock on every mint, and
    // many mints queued behind one another then outlast the lock's wait on a loaded machine.
    private Catalogue MakeToQueue() => new(_root, "SAL", new NoRepository());

    private sealed class NoRepository : Salon.SourceControl.ISourceControl
    {
        public Salon.SourceControl.IRepository Open(string folder, Salon.SourceControl.Signature author) =>
            throw new Salon.SourceControl.SourceControlException($"'{folder}' is not inside a git repository.");
    }

    private void Put(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, text);
    }

    private (string? Prefix, Dictionary<string, long> Next) Read()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
        var next = document.RootElement.GetProperty("next").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt64());
        return (document.RootElement.GetProperty("prefix").GetString(), next);
    }

    private string[] FilesBesideTheCatalogue() =>
        [.. Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(FilePath)!).Select(Path.GetFileName).OfType<string>().Order()];

    [Fact]
    public void The_path_is_the_catalogue_file_of_the_main_checkout()
    {
        Assert.Equal("docs/salon/catalogue.json", Catalogue.RelativePath);
        Assert.Equal(FilePath, Make().FilePath);
    }

    [Fact]
    public void The_first_mint_of_a_kind_is_one_and_the_file_then_says_two_and_holds_the_prefix()
    {
        var address = Make().Mint("TK");

        Assert.Equal(new Address("SAL", "TK", 1), address);
        Assert.Equal("SAL-TK-1", address.ToString());
        var (prefix, next) = Read();
        Assert.Equal("SAL", prefix);
        Assert.Equal(new Dictionary<string, long> { ["TK"] = 2 }, next);
    }

    [Fact]
    public void Kinds_count_separately()
    {
        var catalogue = Make();

        Assert.Equal("SAL-TK-1", catalogue.Mint("TK").ToString());
        Assert.Equal("SAL-TK-2", catalogue.Mint("TK").ToString());
        Assert.Equal("SAL-ST-1", catalogue.Mint("ST").ToString());
        Assert.Equal("SAL-TK-3", catalogue.Mint("TK").ToString());
        Assert.Equal("SAL-ST-2", catalogue.Mint("ST").ToString());
        Assert.Equal(new Dictionary<string, long> { ["TK"] = 4, ["ST"] = 3 }, Read().Next);
    }

    [Fact]
    public void A_number_in_use_above_the_files_is_passed_and_the_file_follows()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 3 } }""");

        var address = Make().Mint("TK", inUse: 10);

        Assert.Equal(11, address.Number);
        Assert.Equal(12, Read().Next["TK"]);
    }

    [Fact]
    public void A_number_in_use_equal_to_the_files_next_is_passed_too()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 5 } }""");

        Assert.Equal(6, Make().Mint("TK", inUse: 5).Number);
    }

    [Fact]
    public void A_number_in_use_below_the_files_changes_nothing()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 8 } }""");

        var address = Make().Mint("TK", inUse: 2);

        Assert.Equal(8, address.Number);
        Assert.Equal(9, Read().Next["TK"]);
    }

    [Fact]
    public void A_number_in_use_of_another_kind_in_the_file_is_not_touched()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 8, "ST": 4 } }""");

        Make().Mint("TK", inUse: 20);

        Assert.Equal(4, Read().Next["ST"]);
    }

    [Fact]
    public void A_negative_number_in_use_does_not_give_nought_or_less()
    {
        Assert.Equal(1, Make().Mint("TK", inUse: -50).Number);
    }

    [Fact]
    public void The_file_is_written_before_the_address_is_given()
    {
        var catalogue = Make();
        for (var i = 1; i <= 25; i++)
        {
            var address = catalogue.Mint("TK");

            Assert.Equal(i, address.Number);
            Assert.Equal(i + 1, Read().Next["TK"]);
        }
    }

    [Fact]
    public void A_missing_file_starts_from_one_or_from_what_is_in_use()
    {
        Assert.Equal(1, Make().Mint("TK").Number);

        File.Delete(FilePath);
        File.Delete(Path.Combine(CatalogueFixtures.FallbackFolder(_root), "catalogue-mark.json"));
        Assert.Equal(1, Make().Mint("TK", inUse: 0).Number);

        File.Delete(FilePath);
        File.Delete(Path.Combine(CatalogueFixtures.FallbackFolder(_root), "catalogue-mark.json"));
        Assert.Equal(8, Make().Mint("TK", inUse: 7).Number);
        Assert.Equal(9, Read().Next["TK"]);
    }

    [Fact]
    public void A_deleted_file_gives_no_number_that_was_in_use()
    {
        var catalogue = Make();
        var given = Enumerable.Range(0, 5).Select(_ => catalogue.Mint("TK").Number).ToList();
        File.Delete(FilePath);

        var again = catalogue.Mint("TK", inUse: given.Max());

        Assert.DoesNotContain(again.Number, given);
        Assert.Equal(6, again.Number);
    }

    [Fact]
    public void A_file_whose_next_is_lower_than_what_is_in_use_is_passed_not_followed()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 2 } }""");

        Assert.Equal(51, Make().Mint("TK", inUse: 50).Number);
        Assert.Equal(52, Read().Next["TK"]);
    }

    [Fact]
    public void A_kind_the_file_lacks_starts_from_one_and_the_others_are_kept()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 5 } }""");

        Assert.Equal(1, Make().Mint("ST").Number);
        Assert.Equal(new Dictionary<string, long> { ["TK"] = 5, ["ST"] = 2 }, Read().Next);
    }

    [Fact]
    public void An_empty_next_is_a_file_that_gives_nothing_yet()
    {
        Put("""{ "prefix": "SAL", "next": { } }""");

        Assert.Equal(1, Make().Mint("TK").Number);
    }

    [Fact]
    public void The_file_is_json_that_ends_in_a_newline_and_uses_no_carriage_returns()
    {
        Make().Mint("TK");

        var text = File.ReadAllText(FilePath);
        Assert.EndsWith("\n", text);
        Assert.DoesNotContain('\r', text);
        Assert.StartsWith("{", text);
    }

    [Fact]
    public void Numbers_never_repeat_or_go_back_in_a_kind_over_many_mints_with_new_instances()
    {
        var last = 0L;
        for (var i = 0; i < 120; i++)
        {
            var number = Make().Mint(i % 3 == 0 ? "ST" : "TK").Number;
            if (i % 3 != 0)
            {
                Assert.True(number > last);
                last = number;
            }
        }

        Assert.Equal(new Dictionary<string, long> { ["TK"] = 81, ["ST"] = 41 }, Read().Next);
    }

    [Fact]
    public async Task A_hundred_mints_of_mixed_kinds_at_once_give_distinct_addresses_and_no_gap_within_a_kind()
    {
        var kinds = new[] { "TK", "ST", "CN" };
        var minted = new System.Collections.Concurrent.ConcurrentBag<Address>();

        var workers = Enumerable.Range(0, 10).Select(worker => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                minted.Add(MakeToQueue().Mint(kinds[(worker + i) % kinds.Length]));
            }
        }, TaskCreationOptions.LongRunning));
        await Task.WhenAll(workers);

        Assert.Equal(100, minted.Count);
        Assert.Equal(100, minted.Select(a => a.ToString()).Distinct().Count());
        var next = Read().Next;
        foreach (var group in minted.GroupBy(a => a.Kind))
        {
            Assert.Equal(Enumerable.Range(1, group.Count()).Select(n => (long)n), group.Select(a => a.Number).Order());
            Assert.Equal(group.Count() + 1, next[group.Key]);
        }

        Assert.Equal(100, next.Values.Sum(v => v - 1));
    }

    [Fact]
    public async Task Mints_at_once_with_one_instance_and_with_a_number_in_use_still_never_repeat()
    {
        var shared = MakeToQueue();
        var minted = new System.Collections.Concurrent.ConcurrentBag<long>();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                minted.Add(shared.Mint("TK", inUse: 5).Number);
            }
        }, TaskCreationOptions.LongRunning)));

        Assert.Equal(80, minted.Distinct().Count());
        Assert.Equal(Enumerable.Range(6, 80).Select(n => (long)n), minted.Order());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{ "prefix": "SAL" }""")]
    [InlineData("""{ "prefix": "SAL", "next": null }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "tk": 2 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "T": 2 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TKK": 2 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "T1": 2 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 0 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": -4 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": "3" } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 2.5 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 99999999999999999999 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 3, "st": 2 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 9223372036854775807 } }""")]
    [InlineData("""{ "prefix": "SAL", "next": { "TK": 3 }""")]
    [InlineData("""{ "next": { "TK": 3 } }""")]
    [InlineData("""{ "prefix": "OTH", "next": { "TK": 3 } }""")]
    [InlineData("""{ "prefix": "sal", "next": { "TK": 3 } }""")]
    [InlineData("""{ "prefix": null, "next": { "TK": 3 } }""")]
    public void A_file_that_cannot_be_understood_or_is_of_another_prefix_is_refused_and_left_as_it_was(string content)
    {
        Put(content);
        var before = File.ReadAllBytes(FilePath);

        var e = Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.Contains("catalogue", e.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, File.ReadAllBytes(FilePath));
        Assert.Equal(["catalogue.json"], FilesBesideTheCatalogue());
    }

    [Fact]
    public void A_refusal_for_another_prefix_names_both_prefixes()
    {
        Put("""{ "prefix": "OTH", "next": { "TK": 3 } }""");

        var e = Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.Contains("OTH", e.Message);
        Assert.Contains("SAL", e.Message);
    }

    [Fact]
    public void The_lock_is_not_left_held_after_a_refusal_and_minting_goes_on_once_the_file_is_mended()
    {
        Put("not json");
        for (var i = 0; i < 3; i++)
        {
            Assert.Throws<CatalogueException>(() => Make().Mint("TK"));
        }

        Put("""{ "prefix": "SAL", "next": { "TK": 4 } }""");

        Assert.Equal(4, Make().Mint("TK").Number);
    }

    [Fact]
    public void The_lock_is_not_left_held_after_a_refusal_of_another_instance_either()
    {
        Put("""{ "prefix": "OTH", "next": { "TK": 4 } }""");
        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.Equal(4, new Catalogue(_root, "OTH").Mint("TK").Number);
    }

    [Theory]
    [InlineData("sal")]
    [InlineData("SA")]
    [InlineData("SALO")]
    [InlineData("S-L")]
    [InlineData("")]
    [InlineData(null)]
    public void A_bad_prefix_is_refused_and_nothing_is_written(string? prefix)
    {
        Assert.Throws<CatalogueException>(() => new Catalogue(_root, prefix!).Mint("TK"));

        Assert.False(File.Exists(FilePath));
        Assert.False(Directory.Exists(Path.GetDirectoryName(FilePath)));
    }

    [Theory]
    [InlineData("tk")]
    [InlineData("T")]
    [InlineData("TKK")]
    [InlineData("T1")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("T-")]
    public void A_bad_kind_is_refused_and_nothing_is_written(string? kind)
    {
        Assert.Throws<CatalogueException>(() => Make().Mint(kind!));

        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void A_read_only_file_gives_a_catalogue_exception_and_is_left_as_it_was()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 4 } }""");
        var before = File.ReadAllBytes(FilePath);
        File.SetAttributes(FilePath, FileAttributes.ReadOnly);

        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.Equal(before, File.ReadAllBytes(FilePath));
        Assert.Equal(["catalogue.json"], FilesBesideTheCatalogue());
        File.SetAttributes(FilePath, FileAttributes.Normal);
        Assert.Equal(5, Make().Mint("TK").Number);
    }

    [Fact]
    public void A_folder_where_the_file_should_be_gives_a_catalogue_exception()
    {
        Directory.CreateDirectory(FilePath);

        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.True(Directory.Exists(FilePath));
        Assert.Empty(Directory.EnumerateFileSystemEntries(FilePath));
        Assert.Equal(["catalogue.json"], FilesBesideTheCatalogue());
    }

    [Fact]
    public void A_file_where_the_docs_folder_should_be_gives_a_catalogue_exception()
    {
        File.WriteAllText(Path.Combine(_root, "docs"), "in the way");

        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));
    }

    [Fact]
    public async Task A_file_held_open_by_another_for_reading_is_waited_for_not_failed()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 4 } }""");
        var holder = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var release = Task.Run(() =>
        {
            Thread.Sleep(400);
            holder.Dispose();
        });

        Assert.Equal(4, Make().Mint("TK").Number);
        await release;
        Assert.Equal(5, Read().Next["TK"]);
    }

    [Fact]
    public void The_largest_number_the_file_can_hold_is_refused_not_wrapped()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 9223372036854775807 } }""");
        var before = File.ReadAllBytes(FilePath);

        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));

        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public void A_number_in_use_of_the_largest_long_is_refused_not_wrapped()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 5 } }""");
        var before = File.ReadAllBytes(FilePath);

        Assert.Throws<CatalogueException>(() => Make().Mint("TK", inUse: long.MaxValue));

        Assert.Equal(before, File.ReadAllBytes(FilePath));
    }

    [Fact]
    public void The_one_before_the_largest_is_given_and_the_next_mint_is_refused()
    {
        Put("""{ "prefix": "SAL", "next": { "TK": 9223372036854775806 } }""");

        Assert.Equal(long.MaxValue - 1, Make().Mint("TK").Number);
        Assert.Throws<CatalogueException>(() => Make().Mint("TK"));
    }

    [Fact]
    public void Nothing_is_written_outside_the_catalogue_file_and_the_mark_and_lock_are_in_the_git_directory()
    {
        using var repo = new TestRepo();
        var catalogue = new Catalogue(repo.Root, "SAL");

        for (var i = 0; i < 5; i++)
        {
            catalogue.Mint("TK");
        }

        Assert.Empty(repo.Status());
        Assert.Equal(["catalogue-mark.json", "catalogue.lock"], Directory.EnumerateFiles(Path.Combine(repo.Root, ".git", "salon")).Select(Path.GetFileName).Order());
        var salon = Path.Combine(repo.Root, "docs", "salon");
        Assert.Equal(["catalogue.json", "salon.json"], Directory.EnumerateFileSystemEntries(salon).Select(Path.GetFileName).Order());
        Assert.Equal(new[] { "docs", "README.md", "src", ".git" }.Order(), Directory.EnumerateFileSystemEntries(repo.Root).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void The_catalogue_in_a_clean_repository_is_committed_and_leaves_it_clean()
    {
        using var repo = new TestRepo();
        new Catalogue(repo.Root, "SAL").Mint("TK");

        Assert.Empty(repo.Status());
        Assert.Contains("\"TK\": 2", repo.Show("HEAD", "docs/salon/catalogue.json"));
    }

    [Fact]
    public void A_path_written_with_a_trailing_separator_draws_from_the_same_counter()
    {
        var plain = Make();
        var slashed = new Catalogue(_root + Path.DirectorySeparatorChar, "SAL");

        Assert.Equal(1, plain.Mint("TK").Number);
        Assert.Equal(2, slashed.Mint("TK").Number);
        Assert.Equal(3, plain.Mint("TK").Number);
    }
}
