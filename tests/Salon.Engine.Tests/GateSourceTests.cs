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
            with { Checkout = GateSources.CheckoutOf(repo.Root), Log = Log(repo).Identity() };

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

    private const string Account = "account of TST-PL-1a";

    /// <summary>A landing that quotes the account of the one task that built step a.</summary>
    private static async Task<SimulatedTestRepo> Accounted(string said = "Built.")
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, $"# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {{after a; gate}} Land.\n  - Read: {Account}\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing with { Result = said })))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        await Check(repo);
        return repo;
    }

    private static EventStore TaskLog(SimulatedTestRepo repo) => new(Path.Combine(repo.TasksDirectory, "t", "events.jsonl"));

    private static StepFinished Finish(SimulatedTestRepo repo) =>
        TaskLog(repo).ReadAll().OfType<StepFinished>().Last(e => e.Succeeded && e.StepId == "implement");

    /// <summary>A further attempt of the same step, finished with these words.</summary>
    private static void Again(SimulatedTestRepo repo, string said)
    {
        var first = Finish(repo);
        TaskLog(repo).Append(first with { Seq = TaskLog(repo).ReadAll()[^1].Seq + 1, Attempt = first.Attempt + 1, Result = said });
    }

    /// <summary>The quotation as a log from before origins were recorded has it.</summary>
    private static void Older(SimulatedTestRepo repo, string text, int left = 0) =>
        Record(repo, new GateQuoted { Gate = "b", Commit = Tip(repo), Quotes = [new(Account, text, true, left)] });

    private static QuoteOrigins Origins(SimulatedTestRepo repo) => Sources(repo).ForTelling(Reference(repo)).Origins!;

    /// <summary>Puts another first line on a log, as a log written anew would have.</summary>
    private static void Rewrite(string log, string from, string to)
    {
        var lines = File.ReadAllText(log).Split('\n');
        Assert.Contains(from, lines[0]);
        lines[0] = lines[0].Replace(from, to, StringComparison.Ordinal);
        File.WriteAllText(log, string.Join('\n', lines));
    }

    [Fact]
    public async Task A_recorded_origin_names_its_own_attempt_though_a_later_one_said_the_same_and_an_older_quotation_then_has_none()
    {
        using var repo = await Accounted();
        var finish = Finish(repo);
        Again(repo, "Built.");

        var origin = Assert.Single(Origins(repo).Found);
        Assert.Equal(("implement", finish.Attempt, finish.Seq, false), (origin.Step, origin.Attempt, origin.Finished.Record, origin.ByWords));
        Assert.Equal((Key, GateSources.CheckoutOf(repo.Root), "t"), (origin.Finished.Repository, origin.Finished.Checkout, origin.Finished.Holder));
        Assert.EndsWith($"#{finish.Seq}", origin.Citation);
        Assert.StartsWith("TST-TK-", origin.Citation);

        Older(repo, "Built.");

        var older = Origins(repo);
        Assert.Empty(older.Found);
        Assert.Equal(NoOrigin.SeveralMatches, older.Why);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_older_quotation_is_matched_to_the_one_finish_that_holds_its_words_also_where_it_was_cut(bool cut)
    {
        var said = cut ? string.Join('\n', Enumerable.Repeat(new string('x', 99), 50)) : "Built.";
        using var repo = await Accounted(said);
        var quoted = Assert.Single(Log(repo).Read().OfType<GateQuoted>()).Quotes[0];
        Again(repo, "Something else.");

        Older(repo, quoted.Text, quoted.Left);

        var origin = Assert.Single(Origins(repo).Found);
        Assert.Equal((Finish(repo).Attempt - 1, true), (origin.Attempt, origin.ByWords));

        Older(repo, "Nobody said this.");
        Assert.Equal(NoOrigin.NoMatch, Origins(repo).Why);
    }

    [Fact]
    public async Task A_quotation_of_another_kind_has_no_origin()
    {
        using var repo = await Reached();

        var origins = Origins(repo);

        Assert.Empty(origins.Found);
        Assert.Equal(NoOrigin.NotAnAccount, origins.Why);
    }

    [Theory]
    [InlineData("replaced", ReferenceReport.Replaced)]
    [InlineData("unreadable", ReferenceReport.Unreadable)]
    [InlineData("gone", ReferenceReport.Missing)]
    public async Task A_recorded_origin_that_does_not_resolve_is_reported(string broken, ReferenceReport report)
    {
        using var repo = await Accounted();
        var reference = Assert.Single(Origins(repo).Found).Finished;
        var reader = new RecordReader(new Listed(repo.Root));
        Assert.Equal("Built.", reader.OfTask<StepFinished>(reference).Record!.Result);

        if (broken == "replaced")
        {
            // The same start, a century earlier.
            Rewrite(TaskLog(repo).Path, "\"at\":\"20", "\"at\":\"19");
        }
        else if (broken == "unreadable")
        {
            File.AppendAllText(TaskLog(repo).Path, "{}\n");
        }
        else
        {
            File.Delete(TaskLog(repo).Path);
        }

        Assert.Equal(report, reader.OfTask<StepFinished>(reference).Report);
        var origins = Origins(repo);
        Assert.Empty(origins.Found);
        Assert.Equal(report, Assert.Single(origins.Lost).Why);
    }

    private static QuoteEvidence Evidence(SimulatedTestRepo repo) =>
        new EvidenceReader(new Listed(repo.Root), repo.Source).Read(Reference(repo));

    [Theory]
    [InlineData("gone", NoOrigin.Missing)]
    [InlineData("log", NoOrigin.Unreadable)]
    [InlineData("workflow", NoOrigin.Unreadable)]
    public async Task A_log_that_is_missing_or_cannot_be_read_leaves_a_match_by_words_with_no_origin(string broken, NoOrigin why)
    {
        using var repo = await Accounted();
        Older(repo, "Built.");
        Assert.Single(Origins(repo).Found);
        var log = TaskLog(repo).Path;

        if (broken == "gone")
        {
            File.Delete(log);
        }
        else if (broken == "log")
        {
            File.AppendAllText(log, "{}\n");
        }
        else
        {
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(log)!, "workflow.json"), "no workflow");
        }

        Assert.Equal(why, Origins(repo).Why);
        var shown = Evidence(repo);
        Assert.Empty(shown.Origins);
        Assert.Equal(QuoteSources.NoneWhy(why), shown.Why);
        Assert.NotEqual(QuoteSources.NoneWhy(NoOrigin.Missing), QuoteSources.NoneWhy(NoOrigin.Unreadable));
    }

    [Fact]
    public async Task An_older_quotation_of_a_step_of_another_plan_is_matched_to_its_task()
    {
        const string Other = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = await Accounted();
        repo.Write(Other, "# Another\n\n- [ ] [[a]] One.\n- [ ] [[g]] {after a; gate} Land.\n");
        repo.CommitPath(Other, "Another plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing with { Result = "Built elsewhere." })))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "elsewhere", Steps = ["TST-PL-2a"] });

        Record(repo, new GateQuoted { Gate = "b", Commit = Tip(repo), Quotes = [new("account of TST-PL-2a", "Built elsewhere.", true)] });

        var origin = Assert.Single(Origins(repo).Found);
        Assert.Equal(("elsewhere", true), (origin.Finished.Holder, origin.ByWords));
    }

    [Fact]
    public async Task An_attempt_started_twice_opens_on_the_start_that_its_finish_ended()
    {
        using var repo = await Accounted();
        var reader = new EvidenceReader(new Listed(repo.Root), repo.Source);
        var finish = Finish(repo);
        var origin = Assert.Single(Origins(repo).Found);
        var first = Assert.Single(Evidence(repo).Origins).Read.Start!;
        var seq = TaskLog(repo).ReadAll()[^1].Seq;

        TaskLog(repo).Append(new StepStarted { StepId = finish.StepId, Attempt = finish.Attempt, BaseCommit = "another", Seq = seq + 1 });
        TaskLog(repo).Append(finish with { Seq = seq + 2, Result = "Built again." });

        // The quotation was taken from the first finish, whatever was started after it.
        Assert.Equal(first.Seq, Assert.Single(Evidence(repo).Origins).Read.Start!.Seq);
        Assert.Equal(seq + 1, reader.ReadFinished(origin.Finished with { Record = seq + 2 }).Start!.Seq);
    }

    [Fact]
    public async Task A_step_built_by_two_tasks_shows_both_and_one_that_is_lost_beside_the_one_found()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n  - [ ] [[a.1]] Half.\n  - [ ] [[a.2]] Rest.\n"
            + $"- [ ] [[b]] {{after a; gate}} Land.\n  - Read: {Account}\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        foreach (var (task, step) in new[] { ("t", "TST-PL-1a.1"), ("u", "TST-PL-1a.2") })
        {
            var attempt = Passing with { Result = "Built." };
            attempt.Files[$"src/{task}.md"] = task;
            await repo.DriverWithChecks(new FakeProvider(Script(attempt)))
                .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = task, Steps = [step] });
        }

        await Check(repo);

        Assert.Equal(["t", "u"], Evidence(repo).Origins.Select(o => o.Origin.Finished.Holder).Order());
        Assert.All(Evidence(repo).Origins, o => Assert.NotNull(o.Read.Evidence));

        File.Delete(TaskLog(repo).Path);

        var shown = Evidence(repo);
        Assert.Equal("u", Assert.Single(shown.Origins).Origin.Finished.Holder);
        Assert.Equal(ReferenceReport.Missing, Assert.Single(shown.Lost).Why);
        Assert.Null(shown.Why);
    }

    [Fact]
    public async Task A_change_to_where_a_quotation_was_taken_from_refreshes_the_page()
    {
        using var repo = await Accounted();
        var landing = Landing(repo);
        var quote = landing.Quotes[0];
        var taken = quote.TakenFrom![0];

        var reread = quote with { TakenFrom = [.. quote.TakenFrom] };
        var moved = quote with { TakenFrom = [taken with { Record = taken.Record + 1 }] };

        Assert.Equal(quote, reread);
        Assert.True(landing.Same(landing with { Quotes = [reread] }));
        Assert.False(landing.Same(landing with { Quotes = [moved] }));
    }

    private sealed class Unlisted : IRepositorySource
    {
        public IReadOnlyList<ListedRepository> Read() => throw new RepositoryListException("The list cannot be read.");
    }

    [Fact]
    public async Task A_quotation_that_is_refused_says_why_and_gives_no_origin()
    {
        using var repo = await Accounted();
        using var clone = new SimulatedTestRepo(beside: repo);
        var reference = Reference(repo);

        var unlisted = new EvidenceReader(new Unlisted(), repo.Source).Read(reference);
        var cloned = new EvidenceReader(new Listed(clone.Root), repo.Source).Read(reference);

        Assert.Empty(unlisted.Origins.Concat(cloned.Origins));
        Assert.Equal(QuoteSources.NotRead(QuoteRefusal.Unreadable), unlisted.Why);
        Assert.Equal(QuoteSources.NotRead(QuoteRefusal.OtherCheckout), cloned.Why);
    }

    [Fact]
    public async Task A_reference_reports_its_first_failure_and_a_record_of_another_kind_or_place_is_missing()
    {
        using var repo = await Accounted();
        var real = Assert.Single(Origins(repo).Found).Finished;
        var reader = new RecordReader(new Listed(repo.Root));

        (RecordReference Reference, ReferenceReport Report)[] made =
        [
            (real with { Repository = "other", Checkout = "x" }, ReferenceReport.UnknownRepository),
            (real with { Checkout = "x", Log = "y" }, ReferenceReport.OtherCheckout),
            (real with { Log = "y", Record = 999 }, ReferenceReport.Replaced),
            (real with { Record = 999 }, ReferenceReport.Missing),
            // The first record starts the task.
            (real with { Record = 1 }, ReferenceReport.Missing),
            (real with { Position = 0 }, ReferenceReport.Missing),
            (real with { Holder = "none" }, ReferenceReport.Missing),
            (real with { Holder = ".." }, ReferenceReport.Missing),
        ];

        Assert.All(made, one => Assert.Equal(one.Report, reader.OfTask<StepFinished>(one.Reference).Report));

        var quoted = new RecordReference(real.Repository, real.Checkout, "TST-PL-1", Log(repo).Identity(), Assert.Single(Log(repo).Read().OfType<GateQuoted>()).Seq, 0);
        Assert.NotNull(reader.OfPlan<GateQuoted>(quoted, q => q.Quotes.Count).Record);
        Assert.Equal(ReferenceReport.Missing, reader.OfPlan<GateQuoted>(quoted with { Position = 1 }, q => q.Quotes.Count).Report);
    }

    [Fact]
    public async Task A_replaced_plan_log_refuses_its_references_and_an_older_reference_reads_as_before()
    {
        using var repo = await Reached();
        var reference = Reference(repo);
        var sources = Sources(repo);
        Assert.Equal(Log(repo).Identity(), reference.Log);

        Rewrite(Log(repo).File, "\"budget\":1000", "\"budget\":1001");

        Refused(QuoteRefusal.LogReplaced, sources.ForSending(reference));
        Refused(QuoteRefusal.LogReplaced, sources.ForReading(reference));
        Assert.NotEqual(QuoteSources.NotSent(QuoteRefusal.Replaced), QuoteSources.NotSent(QuoteRefusal.LogReplaced));
        Assert.NotEqual(QuoteSources.NotRead(QuoteRefusal.Replaced), QuoteSources.NotRead(QuoteRefusal.LogReplaced));
        Assert.Equal("It holds.", sources.ForReading(reference with { Log = null }).Passage!.Text);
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
