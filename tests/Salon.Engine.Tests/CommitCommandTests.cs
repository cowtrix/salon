using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

public sealed class CommitCommandTests : IDisposable
{
    private static readonly Signature Person = new("Pat Person", "pat@example.test");

    private readonly SimulatedTestRepo _repo = new();

    public CommitCommandTests()
    {
        Simulation.ConfigurePerson(_repo.Root, Person);
        var catalogue = new Catalogue(_repo.Root, "TST", _repo.Source);
        catalogue.Mint(Addresses.Task);
        catalogue.Mint(Addresses.Plan);
        catalogue.Mint(Addresses.Plan);
        _repo.Write("docs/salon/plans/TST-PL-1-words.md", """
            # TST-PL-1: Words

            ## Steps

            - [ ] [[a]] **Say the words.** They are said.
            - [ ] [[b]] **Say them again.** They are said twice.
              - [ ] [[b.1]] The first half.
              - [ ] [[b.2]] The second half.

            """);
    }

    private SimulatedSourceControl Simulation => (SimulatedSourceControl)_repo.Source;

    public void Dispose() => _repo.Dispose();

    private void StageAChange()
    {
        _repo.Write("src/existing.txt", "changed\n");
        Simulation.Stage(_repo.Root, ["src/existing.txt"]);
    }

    private (int Code, string Said) Commit(params string[] arguments)
    {
        var output = new StringWriter();
        var code = CommitCommand.Run(_repo.Root, arguments, output, _repo.Source);
        return (code, output.ToString());
    }

    private string Message() => Simulation.MessageOf(_repo.Root, _repo.Head()).TrimEnd();

    [Theory]
    [InlineData("", "[docs] Say how")]
    [InlineData("TST-TK-1", "[TST-TK-1 docs] Say how")]
    [InlineData("TST-PL-1", "[TST-PL-1 docs] Say how")]
    [InlineData("TST-PL-1a", "[TST-PL-1a docs] Say how")]
    [InlineData("tst-pl-1b.2", "[TST-PL-1b.2 docs] Say how")]
    public void A_commit_by_hand_says_what_it_serves(string address, string subject)
    {
        StageAChange();
        string[] named = address.Length == 0 ? [] : ["--for", address];

        var (code, said) = Commit(["docs", .. named, "-m", "Say how"]);

        Assert.True(code == Program.Ok, said);
        Assert.Equal(subject, Message().Split('\n')[0]);
        Assert.Contains(subject, said);
    }

    [Fact]
    public void A_commit_by_hand_writes_the_whole_message()
    {
        StageAChange();
        var (code, said) = Commit("fix", "--for", "TST-TK-1", "--for", "TST-PL-1a", "--for", "TST-PL-1b", "-m", "Say how", "-m", "Because it was not said.");

        Assert.True(code == Program.Ok, said);
        Assert.Equal(
            "[TST-TK-1 TST-PL-1a TST-PL-1b fix] Say how\n\nBecause it was not said.\n\nSalon-Task: TST-TK-1\nSalon-Step: TST-PL-1a\nSalon-Step: TST-PL-1b\nSalon-Kind: fix",
            Message());
        Assert.Equal(Person, _repo.Source.Open(_repo.Root, Person).Describe(_repo.Head()).Author);
    }

    [Fact]
    public void A_merge_under_way_is_concluded_with_nothing_more_staged()
    {
        var before = _repo.Head();
        var side = Simulation.MakeCommit(_repo.Root, before, new Dictionary<string, string?>(), "Side", Person);
        Simulation.BeginMerge(_repo.Root, side);

        var (code, said) = Commit("merge", "-m", "Take in the side");

        Assert.True(code == Program.Ok, said);
        Assert.Equal([before, side], _repo.Source.Open(_repo.Root, Person).Describe(_repo.Head()).Parents);
    }

    [Theory]
    [InlineData("build|-m|Say how", "`build` is not a kind of commit. Use one of plan, write-up, docs, fix, change, merge")]
    [InlineData("implement|-m|Say how", "`implement` is not a kind of commit")]
    [InlineData("", "A commit needs a kind")]
    [InlineData("docs", "Give -m once")]
    [InlineData("docs|-m", "`-m` is given nothing")]
    [InlineData("docs|-m|one|-m|two|-m|three", "Give -m once")]
    [InlineData("docs|--all|-m|Say how", "`--all` is not part of the command")]
    [InlineData("docs|--for|nonsense|-m|Say how", "`nonsense` is not an address")]
    [InlineData("docs|--for|TST-TK-1a|-m|Say how", "`TST-TK-1a` is not an address")]
    [InlineData("docs|--for|TST-QQ-1|-m|Say how", "`TST-QQ-1` is neither a task's, a plan's nor a step's address")]
    [InlineData("docs|--for|TST-TK-2|-m|Say how", "`TST-TK-2` has not been given")]
    [InlineData("docs|--for|TST-PL-3|-m|Say how", "`TST-PL-3` has not been given")]
    [InlineData("docs|--for|TST-PL-3a|-m|Say how", "`TST-PL-3` has not been given")]
    [InlineData("docs|--for|ABC-TK-1|-m|Say how", "`ABC-TK-1` has not been given")]
    [InlineData("docs|--for|TST-PL-1c|-m|Say how", "`TST-PL-1c` is not a step")]
    [InlineData("docs|--for|TST-PL-1b.3|-m|Say how", "`TST-PL-1b.3` is not a step")]
    [InlineData("docs|--for|TST-PL-2a|-m|Say how", "`TST-PL-2a` cannot be looked up")]
    [InlineData("docs|--for|TST-TK-1|--for|TST-TK-1|-m|Say how", "are two tasks")]
    [InlineData("docs|--for|TST-PL-1|--for|TST-PL-2|-m|Say how", "are two plans named whole")]
    [InlineData("docs|--for|TST-PL-2|--for|TST-PL-1a|-m|Say how", "is a step of another")]
    [InlineData("docs|--for|TST-PL-1|--for|TST-PL-1a|-m|Say how", "is said twice")]
    [InlineData("docs|--for|TST-PL-1a|--for|TST-PL-2a|-m|Say how", "are steps of two plans")]
    [InlineData("docs|--for|TST-PL-1a|--for|TST-PL-1a|-m|Say how", "is named twice")]
    [InlineData("docs|-m|[docs] Say how", "The line of what changed begins `[`")]
    [InlineData("docs|-m|Say how|-m|Salon-Task: TST-TK-1", "A line of the body begins `Salon-`")]
    public void A_refused_commit_says_why_and_commits_nothing(string arguments, string refusal)
    {
        StageAChange();
        var before = Simulation.Snapshot(_repo.Root);

        var (code, said) = Commit(arguments.Length == 0 ? [] : arguments.Split('|'));

        Assert.Equal(Program.Invalid, code);
        Assert.Contains(refusal, said);
        Assert.Equal(before, Simulation.Snapshot(_repo.Root));
    }

    [Fact]
    public void A_commit_with_nothing_staged_is_refused()
    {
        _repo.Write("src/existing.txt", "not staged\n");
        var before = _repo.Head();

        var (code, said) = Commit("docs", "-m", "Say how");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("Nothing is staged, and no merge is being concluded", said);
        Assert.Equal(before, _repo.Head());
    }
}
