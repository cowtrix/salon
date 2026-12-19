using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class GateSourceTests
{
    private const string Key = "atlas";
    private const string Branch = "tst/pl-1";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n"
        + "  - Read: `src/notes.md`, \"Claim\"\n  - Read: `src/notes.md`, \"Long\"\n  - Read: `src/gone.md`, \"Claim\"\n";

    private static readonly string Notes = $"## Claim\n\nIt holds.\n\n## Long\n\n{string.Join('\n', Enumerable.Repeat(new string('x', 99), 50))}\n";
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The machine's list, which a test changes as removing and adding a repository would.</summary>
    private sealed class Listed(string root) : IRepositorySource
    {
        public ListedRepository Repository { get; set; } = new(Key, root);

        public IReadOnlyList<ListedRepository> Read() => [Repository];
    }

    /// <summary>A plan whose gate's checks have passed: shown, or held for its owner.</summary>
    private static async Task<SimulatedTestRepo> Reached(bool held = false)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        var attempt = Passing with { Result = "Built." };
        attempt.Files["src/notes.md"] = Notes;
        await repo.DriverWithChecks(new FakeProvider(Script(attempt)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        await Check(repo, held);
        return repo;
    }

    private static async Task Check(SimulatedTestRepo repo, bool held = false)
    {
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), holdsGates: held);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static void Record(SimulatedTestRepo repo, PlanEvent happened) => Log(repo).Append(TimeProvider.System, _ => happened);

    private static string Tip(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch(Branch);

    private static void MoveBranch(SimulatedTestRepo repo, string notes) =>
        repo.MoveBranch(Branch, repo.MakeCommit(Branch, new Dictionary<string, string?> { ["src/notes.md"] = notes }, "By hand"));

    private static GateSources Sources(IRepositorySource listed, SimulatedTestRepo repo) => new(listed, repo.Source);

    private static GateSources Sources(SimulatedTestRepo repo) => Sources(new Listed(repo.Root), repo);

    /// <summary>The landing as the page is given it.</summary>
    private static PlanLandingView Landing(SimulatedTestRepo repo) =>
        PlanView.Of(Plans.Read(One, repo.Show(Branch, Document)), Log(repo).State(), "A plan", tip: Tip(repo)).Landing!
            with { Checkout = GateSources.CheckoutOf(repo.Root) };

    private static QuoteReference Reference(SimulatedTestRepo repo, int position = 0) => Landing(repo).ReferenceTo(Key, One, position)!;

    private static void Refused(QuoteRefusal why, QuoteResolution resolution) => Assert.Equal(QuoteResolution.Refused(why), resolution);

    [Fact]
    public async Task Two_quotations_under_one_caption_each_resolve_to_their_own()
    {
        using var repo = await Reached();
        Record(repo, new GateQuoted { Gate = "b", Commit = Tip(repo), Quotes = [new("Claim", "The first.", true), new("Claim", "The second.", true)] });
        var sources = Sources(repo);

        // Shown by the landing's checks alone, with no event that shows a held gate.
        Assert.Empty(Log(repo).Read().OfType<GateShown>());
        Assert.Equal("The first.", sources.ForSending(Reference(repo)).Passage!.Text);
        Assert.Equal("The second.", sources.ForSending(Reference(repo, 1)).Passage!.Text);
        Assert.Equal("The second.", sources.ForReading(Reference(repo, 1)).Passage!.Text);
    }

    [Fact]
    public async Task A_new_record_at_the_same_commit_replaces_the_old_one_which_reads_as_earlier()
    {
        using var repo = await Reached();
        var old = Reference(repo);
        var sources = Sources(repo);
        Assert.True(sources.ForReading(old).Passage!.Current);

        Record(repo, new GateQuoted { Gate = "b", Commit = old.Commit, Quotes = [new("Claim", "It holds, and more.", true)] });

        Refused(QuoteRefusal.Replaced, sources.ForSending(old));
        var earlier = sources.ForReading(old).Passage!;
        Assert.Equal(("`src/notes.md`, \"Claim\"", "It holds.", old.Commit, false), (earlier.Source, earlier.Text, earlier.Commit, earlier.Current));
        Assert.Equal("It holds, and more.", sources.ForSending(Reference(repo)).Passage!.Text);
    }

    [Fact]
    public async Task A_held_gate_is_sent_from_only_once_it_is_shown()
    {
        using var repo = await Reached(held: true);
        var record = Assert.Single(Log(repo).Read().OfType<GateQuoted>());
        var reference = new QuoteReference(Key, GateSources.CheckoutOf(repo.Root), One, "b", record.Commit, record.Seq, 0);
        var sources = Sources(repo);

        Refused(QuoteRefusal.NotShown, sources.ForSending(reference));

        Record(repo, new GateShown { Gate = "b", Commit = record.Commit });

        Assert.Equal("It holds.", sources.ForSending(reference).Passage!.Text);
    }

    [Fact]
    public async Task A_landing_replaced_at_a_new_commit_leaves_the_old_source_to_be_read_as_it_was()
    {
        using var repo = await Reached();
        var (claim, cut) = (Reference(repo), Reference(repo, 1));
        var sources = Sources(repo);

        MoveBranch(repo, "## Claim\n\nIt no longer does.\n");

        // The branch has moved and nothing has been quoted again.
        Refused(QuoteRefusal.NotShown, sources.ForSending(claim));

        await Check(repo);

        Refused(QuoteRefusal.Replaced, sources.ForSending(claim));
        var earlier = sources.ForReading(claim).Passage!;
        Assert.Equal(("It holds.", claim.Commit, false), (earlier.Text, earlier.Commit, earlier.Current));
        // Forty lines of a hundred characters with their ends are what a quotation keeps.
        Assert.Equal(1000, sources.ForReading(cut).Passage!.Left);
    }

    [Fact]
    public async Task An_approval_carried_to_a_newer_commit_names_the_commit_of_the_record()
    {
        using var repo = await Reached();
        var shown = Reference(repo);
        var sources = Sources(repo);
        Record(repo, new LandingApproved { Gate = "b", Commit = shown.Commit });
        Refused(QuoteRefusal.Approved, sources.ForSending(shown));

        MoveBranch(repo, "## Claim\n\nTaken in.\n");
        Record(repo, new BranchTookIn { From = shown.Commit, Commit = Tip(repo) });

        Assert.NotEqual(shown.Commit, Landing(repo).Commit);
        Assert.Equal(shown, Reference(repo));
        Assert.True(sources.ForReading(shown).Passage!.Current);
        Refused(QuoteRefusal.Approved, sources.ForSending(shown));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_landing_sent_back_or_withdrawn_is_not_sent_from(bool sentBack)
    {
        using var repo = await Reached();
        var reference = Reference(repo);

        Record(repo, sentBack
            ? new LandingRevised { Gate = "b", Commit = reference.Commit, Note = "Again." }
            : new LandingWithdrawn { Gate = "b" });

        Refused(QuoteRefusal.NotShown, Sources(repo).ForSending(reference));
        Assert.False(Sources(repo).ForReading(reference).Passage!.Current);
    }

    [Fact]
    public async Task A_fabricated_reference_or_a_quotation_not_found_gives_no_passage()
    {
        using var repo = await Reached();
        var real = Reference(repo);
        var sources = Sources(repo);

        (QuoteReference Reference, QuoteRefusal Sending, QuoteRefusal Reading)[] made =
        [
            (real with { Repository = "other" }, QuoteRefusal.UnknownRepository, QuoteRefusal.UnknownRepository),
            (real with { Checkout = GateSources.CheckoutOf(repo.Root + "-2") }, QuoteRefusal.OtherCheckout, QuoteRefusal.OtherCheckout),
            (real with { Plan = new Address("TST", "PL", 2) }, QuoteRefusal.NoRecord, QuoteRefusal.NoRecord),
            (real with { Plan = new Address("..", "PL", 1) }, QuoteRefusal.NoRecord, QuoteRefusal.NoRecord),
            (real with { Gate = "a" }, QuoteRefusal.NotShown, QuoteRefusal.Mismatch),
            (real with { Commit = "0000" }, QuoteRefusal.Mismatch, QuoteRefusal.Mismatch),
            (real with { Seq = real.Seq + 100 }, QuoteRefusal.Replaced, QuoteRefusal.NoRecord),
            (real with { Position = 3 }, QuoteRefusal.Mismatch, QuoteRefusal.Mismatch),
            (real with { Position = -1 }, QuoteRefusal.Mismatch, QuoteRefusal.Mismatch),
            (real with { Position = 2 }, QuoteRefusal.NotFound, QuoteRefusal.NotFound),
        ];

        Assert.All(made, one =>
        {
            Refused(one.Sending, sources.ForSending(one.Reference));
            Refused(one.Reading, sources.ForReading(one.Reference));
        });
    }

    [Fact]
    public async Task A_key_given_to_a_clone_with_the_same_plan_log_does_not_resolve_what_was_made_for_the_first()
    {
        using var repo = await Reached();
        using var clone = new SimulatedTestRepo(beside: repo);
        var log = new PlanLog(clone.Root, One);
        Directory.CreateDirectory(log.Directory);
        File.Copy(Log(repo).File, log.File);
        var listed = new Listed(repo.Root);
        var sources = Sources(listed, repo);
        var reference = Reference(repo);

        listed.Repository = new(Key, clone.Root);

        Refused(QuoteRefusal.OtherCheckout, sources.ForSending(reference));
        Refused(QuoteRefusal.OtherCheckout, sources.ForReading(reference));
        // The clone's log does hold the record, for a reference made for the clone.
        Assert.Equal("It holds.", sources.ForReading(reference with { Checkout = GateSources.CheckoutOf(clone.Root) }).Passage!.Text);
    }

    [Fact]
    public async Task A_plan_log_that_cannot_be_read_is_a_refusal()
    {
        using var repo = await Reached();
        var reference = Reference(repo);
        // Json that names no kind of event.
        File.AppendAllText(Log(repo).File, "{}\n");

        Refused(QuoteRefusal.Unreadable, Sources(repo).ForSending(reference));
        Refused(QuoteRefusal.Unreadable, Sources(repo).ForReading(reference));
    }
}
