using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The catalogue over the in-memory source control: no process, so the first tier.</summary>
public sealed class CatalogueSimulatedTests : IDisposable
{
    private const string Committed = """{"prefix":"SAL","next":{"TK":1}}""";

    private readonly SimulatedWorld _world = new(new Dictionary<string, string>
    {
        ["README.md"] = "hello",
        [Catalogue.RelativePath] = Committed,
    });

    public void Dispose() => _world.Dispose();

    private Catalogue Fresh() => new(_world.Root, "SAL", _world.Source);

    [Fact]
    public void It_gives_each_address_once_and_keeps_its_mark_in_the_shared_folder()
    {
        var catalogue = Fresh();

        Assert.Equal(new Address("SAL", Addresses.Task, 1), catalogue.Mint(Addresses.Task));
        Assert.Equal(new Address("SAL", Addresses.Task, 2), catalogue.Mint(Addresses.Task));

        Assert.True(File.Exists(Path.Combine(_world.Open().SharedFolder, "catalogue-mark.json")));
        Assert.Contains("\"TK\": 3", File.ReadAllText(Path.Combine(_world.Root, "docs", "salon", "catalogue.json")));
    }

    [Fact]
    public void A_checkout_that_puts_an_older_file_back_does_not_give_a_number_again()
    {
        var catalogue = Fresh();
        catalogue.Mint(Addresses.Task);
        catalogue.Mint(Addresses.Task);

        File.WriteAllText(catalogue.FilePath, _world.Open().ReadFileAt(_world.Open().Head(), Catalogue.RelativePath)!);
        Assert.Equal(3, Fresh().Mint(Addresses.Task).Number);

        File.Delete(catalogue.FilePath);
        Assert.Equal(4, Fresh().Mint(Addresses.Task).Number);
    }

    [Fact]
    public void A_merge_does_not_disturb_what_was_given()
    {
        Fresh().Mint(Addresses.Task);
        var commit = _world.CommitInCopy("other", "src/other.txt", "x");

        // The merge touches only the other file, and the catalogue in the checkout was changed by minting,
        // which a merge that overwrote it would refuse; the mark holds either way.
        var refusal = _world.Open().Merge(commit, TestMessages.Said("merge"));
        Assert.Null(refusal);

        Assert.Equal(2, Fresh().Mint(Addresses.Task).Number);
    }

    [Fact]
    public void The_highest_number_in_use_is_respected()
    {
        Assert.Equal(11, Fresh().Mint(Addresses.Task, inUse: 10).Number);
    }

    [Fact]
    public void A_repository_that_cannot_say_where_its_files_are_stops_the_catalogue()
    {
        Directory.CreateDirectory(Path.Combine(_world.Outside(), ".git"));

        var catalogue = new Catalogue(_world.Outside(), "SAL", _world.Source);

        Assert.Throws<CatalogueException>(() => catalogue.Mint(Addresses.Task));
    }
}
