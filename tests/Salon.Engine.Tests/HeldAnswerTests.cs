using System.Reflection;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What is kept of a waiting change's refusals and of a merge, and what drops it.</summary>
public class HeldAnswerTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-one.md";
    private const string Text = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Other = "docs/salon/plans/TST-PL-2-two.md";
    private const string OtherText = "Territory: two/**\n\n- [ ] [[a]] Two.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Draft = "docs/salon/plans/TST-PL-3-three.md";
    private const string DraftText = "Territory: three/**\n\n- [ ] [[a]] Three.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Waits = "- [ ] [[a]] {after TST-PL-2a, TST-PL-3a} One, again.";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { Running = 1 });
    private readonly TempFolder _data = new();

    /// <summary>Each call to git, a read of a file with its path.</summary>
    private readonly List<string> _asked = [];

    private readonly ISourceControl _source;
    private Action<string> _asking = _ => { };
    private string _records = "";

    public HeldAnswerTests()
    {
        _source = new Watching(_repo.Source, (name, args, call) =>
        {
            var asked = name == nameof(IRepository.ReadFileAt) ? $"{name} {args[1]}" : name;
            _asked.Add(asked);
            _asking(asked);
            return name == nameof(IRepository.AncestryRecords) ? _records : call();
        });
        _repo.Write(Document, Text);
        _repo.Write(Other, OtherText);
        _repo.Write(Draft, DraftText);
        _repo.Commit("Plans");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        PlanApprovals.Approve(_repo.Root, _repo.Source, Two, 1000, ["two/**"], TimeProvider.System);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private static PlanState Waiting(SimulatedTestRepo repo, string lines)
    {
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = lines });
        return log.State();
    }

    private PlanActivityReading Reading() => TestEngine.Of<PlanActivityReading>(_source);

    private IReadOnlyList<string> Refusals(PlanActivityReading reading, PlanState state)
    {
        var document = Plans.Read(One, Text);
        static bool Met(After after) => false;
        return reading.Tell(PlanLandings.Open(_repo.Root, _source), PlanView.Of(document, state, "", Met), document, state, Met,
            _repo.Resolve(One.Branch), _repo.Resolve("main"), _data.Path, "key").Change!.Refusals;
    }

    private bool ReadTheChange() => _asked.Contains($"{nameof(IRepository.ReadFileAt)} {Document}");

    private int Merges() => _asked.Count(asked => asked == nameof(IRepository.MergeCommits));

    /// <summary>A commit with a file as given, which no branch is at and whose file the checkout does not keep.</summary>
    private string Aside(string path, string text)
    {
        var was = File.ReadAllText(Path.Combine(_repo.Root, path));
        _repo.Write(path, text);
        _repo.Commit("Aside");
        var aside = _repo.Head();
        _repo.Write(path, was);
        _repo.Commit("Back");
        return aside;
    }

    [Fact]
    public void A_quiet_waiting_change_is_not_read_again_and_no_second_merge_commit_is_written()
    {
        var state = Waiting(_repo, "- [ ] [[a]] One, again.");
        _repo.Write("src/moved.txt", "moved");
        _repo.Commit("Moved");
        _repo.CheckOutBranch(One.Branch);
        var reading = Reading();
        var first = Refusals(reading, state);
        Assert.True(ReadTheChange());
        Assert.Equal(1, Merges());
        _asked.Clear();

        var second = Refusals(reading, state);

        Assert.Equal(first, second);
        Assert.False(ReadTheChange());
        Assert.Equal(0, Merges());
    }

    [Theory]
    [InlineData("the plan's branch")]
    [InlineData("another plan's branch")]
    [InlineData("another plan's log")]
    [InlineData("a plan's document")]
    [InlineData("salon.json")]
    public void A_waiting_change_is_read_again_once_what_it_was_read_from_moves(string what)
    {
        var state = Waiting(_repo, Waits);
        var ticked = Aside(Document, Text.Replace("- [ ] [[a]]", "- [x] [[a]]", StringComparison.Ordinal));
        var without = Aside(Other, OtherText.Replace("[[a]] Two.", "[[c]] Two.", StringComparison.Ordinal).Replace("after a;", "after c;", StringComparison.Ordinal));
        if (what == "another plan's log")
        {
            _repo.MoveBranch(Two.Branch, without);
        }

        var reading = Reading();
        var before = Refusals(reading, state);
        _asked.Clear();
        Assert.Equal(before, Refusals(reading, state));
        Assert.False(ReadTheChange());

        switch (what)
        {
            case "the plan's branch":
                _repo.MoveBranch(One.Branch, ticked);
                break;
            case "another plan's branch":
                _repo.MoveBranch(Two.Branch, without);
                break;
            case "another plan's log":
                // A plan that has ended is read from the checkout, which still has the step.
                new PlanLog(_repo.Root, Two).Append(TimeProvider.System, _ => new PlanDeclined { By = "person", Commit = without, Tag = "declined" });
                break;
            case "a plan's document":
                _repo.Write(Draft, DraftText.Replace("[[a]] Three.", "[[c]] Three.", StringComparison.Ordinal).Replace("after a;", "after c;", StringComparison.Ordinal));
                break;
            default:
                _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Running = 1, ProtectedPaths = ["src/**"] });
                break;
        }

        var after = Refusals(reading, state);

        Assert.NotEqual(before, after);
        Assert.Equal(Refusals(Reading(), state), after);
    }

    [Fact]
    public void A_file_a_Does_line_names_edited_by_hand_is_read_again()
    {
        const string hand = "docs/hand.md";
        _repo.Write(hand, "- [ ] R1. Sweep.\n");
        var state = Waiting(_repo, $"- [ ] [[c]] {{after a; choice}} Which are done?\n  - Does: R1 of `{hand}`\n- [ ] [[b]] {{after a, c; gate}} Land.");
        var reading = Reading();
        // The first reading learns the file's name, so the second is the first that may be kept.
        var before = Refusals(reading, state);
        Assert.Equal(before, Refusals(reading, state));
        _asked.Clear();
        Assert.Equal(before, Refusals(reading, state));
        Assert.False(ReadTheChange());

        _repo.Write(hand, "- [ ] R2. Mop the floor.\n");
        var after = Refusals(reading, state);

        Assert.Empty(before);
        Assert.Contains(after, refusal => refusal.Contains("R1", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(Document)]
    [InlineData(Other)]
    public void A_reading_that_failed_is_not_kept(string failing)
    {
        // Refused for its territory, so that an answer of none can only be the failure's.
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Running = 1, ProtectedPaths = ["src/**"] });
        var state = Waiting(_repo, Waits);
        var reading = Reading();
        var failed = false;
        _asking = asked =>
        {
            if (!failed && asked == $"{nameof(IRepository.ReadFileAt)} {failing}")
            {
                failed = true;
                throw new SourceControlException("git failed");
            }
        };
        var first = Refusals(reading, state);

        var second = Refusals(reading, state);

        Assert.True(failed);
        Assert.NotEqual(first, second);
        Assert.Equal(Refusals(Reading(), state), second);
    }

    [Fact]
    public void A_waiting_change_of_a_plan_whose_check_run_was_killed_is_not_read_again()
    {
        var log = new PlanLog(_repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChecksBegun { Commit = _repo.Resolve(One.Branch), Checks = ["build"], Why = BranchFailure.ForLanding, Gate = "b", Runner = new ChecksRunner(int.MaxValue, null) });
        var folded = Waiting(_repo, "- [ ] [[a]] One, again.");
        var reading = Reading();
        // The feed keeps the folded state and asks for its standing form at each telling.
        Refusals(reading, RunningChecks.Standing(folded));
        _asked.Clear();

        Refusals(reading, RunningChecks.Standing(folded));

        Assert.NotNull(folded.Checking);
        Assert.False(ReadTheChange());
    }

    [Fact]
    public void A_state_folded_before_the_log_moved_leaves_nothing_to_be_given_for_the_newer_one()
    {
        var older = Waiting(_repo, "- [ ] [[a]] One, again.");
        var log = new PlanLog(_repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 2, Lines = "- [ ] [[a]] {after TST-PL-9a} One, again." });
        var newer = log.State();
        var reading = Reading();
        // Told late: the log has moved since this state was folded.
        var before = Refusals(reading, older);

        var after = Refusals(reading, newer);

        Assert.Empty(before);
        Assert.NotEmpty(after);
    }

    [Theory]
    [InlineData("the catalogue")]
    [InlineData("its mark")]
    public void A_reading_that_could_not_open_the_catalogue_is_not_kept(string held)
    {
        // The wait is on a plan that only one of the two knows of.
        var path = held == "the catalogue"
            ? Path.Combine(_repo.Root, Catalogue.RelativePath)
            : Path.Combine(PlanLandings.Open(_repo.Root, _repo.Source).SharedFolder, "catalogue-mark.json");
        File.WriteAllText(path, """{"prefix":"TST","next":{"PL":5}}""");
        var state = Waiting(_repo, "- [ ] [[a]] {after TST-PL-4a} One, again.");
        var reading = Reading();
        IReadOnlyList<string> first;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            first = Refusals(reading, state);
        }

        var second = Refusals(reading, state);

        Assert.Contains(first, refusal => refusal.Contains("TST-PL-4", StringComparison.Ordinal));
        Assert.Empty(second);
    }

    [Fact]
    public void A_merge_asked_about_once_is_not_made_again_until_the_records_of_ancestry_change()
    {
        _repo.Write("src/moved.txt", "moved");
        _repo.Commit("Moved");
        var factory = TestEngine.Of<PlanBranchesFactory>(_source);
        bool Holds() => factory.For(PlanLandings.Open(_repo.Root, _source), resources: null, dataFolder: null)
            .HoldsAllOf(_repo.Resolve(One.Branch), _repo.Resolve("main"));
        Assert.False(Holds());

        Assert.False(Holds());
        Assert.Equal(1, Merges());

        _records = "a commit put in the place of another";
        Assert.False(Holds());
        Assert.Equal(2, Merges());
    }

    internal sealed class Watching(ISourceControl inner, Func<string, object?[], Func<object?>, object?> on) : ISourceControl
    {
        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IRepository Open(string folder, Signature author)
        {
            var proxy = DispatchProxy.Create<IRepository, BranchReadingTests.Watched>();
            var watched = (BranchReadingTests.Watched)(object)proxy;
            watched.Target = inner.Open(folder, author);
            watched.On = on;
            return proxy;
        }
    }
}
