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

        // The merge touches only the other file, on top of the commit that minting made.
        var refusal = _world.Open().Merge(commit, TestMessages.Said("merge"));
        Assert.Null(refusal);

        Assert.Equal(2, Fresh().Mint(Addresses.Task).Number);
    }

    private IReadOnlyList<string> Changed => _world.Source.ChangedInMainCheckout(_world.Root);

    private void Put(string path, string text) => File.WriteAllText(Path.Combine(_world.Root, path), text);

    [Fact]
    public void With_a_branch_checked_out_the_catalogue_is_committed_alone_and_the_checkout_is_clean()
    {
        var before = _world.Open().Head();
        var catalogue = Fresh();

        catalogue.Mint(Addresses.Task);

        var head = _world.Open().Head();
        Assert.Null(catalogue.LeftUncommitted);
        Assert.Empty(Changed);
        Assert.Equal([Catalogue.RelativePath], _world.Source.ChangedInCommit(_world.Root, head));
        Assert.Equal(1, _world.Source.CountCommits(_world.Root, head, before));
        Assert.StartsWith("salon: [SAL-TK-1 address]", _world.Source.MessageOf(_world.Root, head));
    }

    [Fact]
    public void What_the_person_has_staged_or_changed_is_left_out_of_the_commit()
    {
        Put("README.md", "staged");
        _world.Source.Stage(_world.Root, ["README.md"]);
        Put("other.txt", "new");

        Fresh().Mint(Addresses.Task);

        Assert.Equal(["README.md", "other.txt"], Changed.Order(StringComparer.Ordinal));
        Assert.Equal([Catalogue.RelativePath], _world.Source.ChangedInCommit(_world.Root, _world.Open().Head()));
        Assert.Equal("hello", _world.Open().ReadFileAt(_world.Open().Head(), "README.md"));
    }

    [Fact]
    public void With_no_branch_checked_out_the_address_is_given_and_nothing_is_committed()
    {
        var head = _world.Open().Head();
        _world.Source.DetachHead(_world.Root, head);
        var catalogue = Fresh();

        Assert.Equal(1, catalogue.Mint(Addresses.Task).Number);

        Assert.Null(catalogue.LeftUncommitted);
        Assert.Equal(head, _world.Open().Head());
        Assert.Equal([Catalogue.RelativePath], Changed);
    }

    [Theory]
    [InlineData("sal/tk-9")]
    [InlineData("sal/pl-2")]
    public void With_a_tasks_or_a_plans_branch_checked_out_it_is_not_moved(string branch)
    {
        var head = _world.Open().Head();
        _world.Open().CreateBranch(branch, head);
        _world.Source.CheckOutBranch(_world.Root, branch);
        var catalogue = Fresh();

        Assert.Equal(1, catalogue.Mint(Addresses.Task).Number);

        Assert.Null(catalogue.LeftUncommitted);
        Assert.Equal(head, _world.Open().Head());
        Assert.Equal([Catalogue.RelativePath], Changed);
    }

    [Theory]
    [InlineData("a merge")]
    public void With_something_under_way_the_address_is_given_and_nothing_is_committed(string what)
    {
        var head = _world.Open().Head();
        _world.Source.MarkUnderWay(_world.Root, what);

        Assert.Equal(1, Fresh().Mint(Addresses.Task).Number);

        Assert.Equal(head, _world.Open().Head());
        Assert.Equal([Catalogue.RelativePath], Changed);
    }

    [Fact]
    public void A_commit_that_cannot_be_made_is_reported_and_the_number_is_not_given_again()
    {
        using var world = new SimulatedWorld(new Dictionary<string, string> { [".gitignore"] = "catalogue.json\n" });
        var catalogue = new Catalogue(world.Root, "SAL", world.Source);
        var head = world.Open().Head();

        Assert.Equal(1, catalogue.Mint(Addresses.Task).Number);

        Assert.Contains("was not committed with SAL-TK-1", catalogue.LeftUncommitted);
        Assert.Equal(head, world.Open().Head());
        Assert.Equal(2, catalogue.Mint(Addresses.Task).Number);
    }

    [Fact]
    public void A_plans_branch_holds_all_of_a_repository_branch_that_is_ahead_by_the_catalogue_alone()
    {
        var tip = _world.CommitInCopy("plan", "src/plan.txt", "x");
        Fresh().Mint(Addresses.Task);
        var branches = TestEngine.Branches(_world.Open(), _world.Source);

        Assert.True(branches.HoldsAllOf(tip, _world.Open().Head()));

        Put("README.md", "changed");
        _world.Source.CommitMainCheckout(_world.Root, "by hand", new Salon.SourceControl.Signature("Person", "person@example.invalid"));

        Assert.False(branches.HoldsAllOf(tip, _world.Open().Head()));
    }

    [Fact]
    public void Many_commits_on_the_repositorys_branch_leave_no_more_answers_kept_than_a_plan_under_way_asks_for()
    {
        _world.Open().CreateBranch("sal/pl-1", _world.CommitInCopy("plan", "src/plan.txt", "x"));
        var branches = TestEngine.Branches(_world.Open(), _world.Source);
        var by = new Salon.SourceControl.Signature("Person", "person@example.invalid");

        for (var i = 0; i < 5; i++)
        {
            Put("README.md", $"change {i}");
            _world.Source.CommitMainCheckout(_world.Root, $"by hand {i}", by);
            branches.HoldsAllOf(_world.Open().ResolveBranch("sal/pl-1"), _world.Open().Head());
        }

        Assert.Equal(1, branches.Kept);
    }

    [Fact]
    public void The_highest_number_in_use_is_respected()
    {
        Assert.Equal(11, Fresh().Mint(Addresses.Task, inUse: 10).Number);
    }

    [Fact]
    public void A_repository_that_cannot_say_where_its_files_are_stops_the_catalogue()
    {
        _world.Source.Break(_world.Root);

        Assert.Throws<CatalogueException>(() => Fresh().Mint(Addresses.Task));
    }
}
