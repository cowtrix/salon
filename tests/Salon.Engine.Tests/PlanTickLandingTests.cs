using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A gate's choice of ticks: what it offers, how it is answered and what its landing ticks.</summary>
public class PlanTickLandingTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Other = "docs/salon/plans/TST-PL-2-other.md";
    private const string Hand = "docs/hand.md";

    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n"
        + "- [ ] [[e]] {at b; choice, unawaited} Which are done?\n  - Does: TST-PL-2a\n  - Does: R9, A1 of `docs/hand.md`\n"
        + "- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";

    private const string OtherText = "# Other\n\n- [ ] [[a]] Sweep the floor.\n- [ ] [[b]] {gate} Land.\n";
    private const string HandText = "# By hand\n\n```\n- [ ] R9. an example\n```\n\n- [x] R1. Done before.\n- [ ] R9. Mop\n      the stairs.\n- [ ] **A1** Dust.\n";

    /// <param name="ticked">What the file done by hand holds once the plan is approved, where it has changed by then.</param>
    private static async Task<SimulatedTestRepo> Asking(string? ticked = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        foreach (var (path, text) in new[] { (Document, Plan), (Other, OtherText), (Hand, HandText) })
        {
            repo.Write(path, text);
            repo.CommitPath(path, "A document");
        }

        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        if (ticked is not null)
        {
            repo.Write(Hand, ticked);
            repo.CommitPath(Hand, "Done by hand");
        }

        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        // Where the repository's branch has moved it is taken in and checked first, and the gate is shown after.
        for (var round = 0; round < 3 && new PlanLog(repo.Root, One).State().Landing is null; round++)
        {
            Assert.Empty(scheduler.Next(Noon));
            Assert.Null(await scheduler.CheckAsync(One));
        }

        return repo;
    }

    private static ChoiceAnswered Answer(SimulatedTestRepo repo, params string[] said) =>
        PlanLandings.Answer(PlanLandings.Open(repo.Root, repo.Source), repo.Source, One, "e", said, TimeProvider.System);

    private static string Run(Func<TextWriter, int> command)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, command(output));
        return output.ToString().ReplaceLineEndings("\n");
    }

    private static string Approve(SimulatedTestRepo repo) => Run(output => TestEngine.PlanCheck(repo.Root, output, repo.Source).Decide("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

    private static string OnMain(SimulatedTestRepo repo, string path) =>
        repo.Show(repo.CheckedOutBranch()!, path).ReplaceLineEndings("\n").TrimEnd('\n') + "\n";

    [Theory]
    [InlineData("a b c", true, true, true)]
    [InlineData("c,b", false, true, true)]
    [InlineData("none", false, false, false)]
    public async Task A_landing_ticks_in_other_documents_the_steps_picked_and_no_others(string said, bool step, bool mop, bool dust)
    {
        using var repo = await Asking();
        Answer(repo, said.Split(' '));

        Approve(repo);

        Assert.Equal(step ? OtherText.Replace("- [ ] [[a]]", "- [x] [[a]]", StringComparison.Ordinal) : OtherText, OnMain(repo, Other));
        var hand = mop ? HandText.Replace("- [ ] R9. Mop", "- [x] R9. Mop", StringComparison.Ordinal) : HandText;
        Assert.Equal(dust ? hand.Replace("- [ ] **A1**", "- [x] **A1**", StringComparison.Ordinal) : hand, OnMain(repo, Hand));
        Assert.Contains("- [x] [[e]]", OnMain(repo, Document));
    }

    [Fact]
    public async Task A_gate_quotes_each_step_it_offers_to_tick_and_says_which_is_the_last_open_in_a_file()
    {
        using var repo = await Asking(HandText.Replace("- [ ] **A1**", "- [x] **A1**", StringComparison.Ordinal));

        var shown = Run(output => TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

        Assert.Contains("    a) TST-PL-2a: - [ ] [[a]] Sweep the floor.\n", shown);
        Assert.Contains("    b) R9 of `docs/hand.md`: - [ ] R9. Mop the stairs.\n       This is the last open step of `docs/hand.md`", shown);
        Assert.Contains("    c) A1 of `docs/hand.md`: - [x] **A1** Dust.\n    Answer: none yet\n    salon plan answer TST-PL-1e <letters or none>\n", shown);
    }

    [Fact]
    public async Task A_choice_of_ticks_is_answered_by_its_letters_or_none_and_not_by_words_alone()
    {
        using var repo = await Asking();

        Assert.Contains("choice of ticks", Assert.Throws<SalonSetupException>(() => Answer(repo, "the mopping is done")).Message);
        Assert.Contains("no option d", Assert.Throws<SalonSetupException>(() => Answer(repo, "a", "d")).Message);
        Assert.Contains("no option z", Assert.Throws<SalonSetupException>(() => Answer(repo, "a", "b,z")).Message);
        Assert.Contains("`none`", Assert.Throws<SalonSetupException>(() => Answer(repo, "none", "a")).Message);
        Assert.Equal("picked none, in words \"not yet\"", Answer(repo, "none", "not yet").Said());
        Assert.Equal("picked TST-PL-2a, A1 of `docs/hand.md`", Answer(repo, "c", "a").Said());
    }

    [Fact]
    public async Task A_step_ticked_or_gone_since_it_was_picked_is_said_and_the_plan_still_lands()
    {
        using var repo = await Asking();
        Answer(repo, "a", "b", "c");
        repo.Write(Hand, HandText.Replace("- [ ] R9. Mop", "- [x] R9. Mop", StringComparison.Ordinal).Replace("- [ ] **A1** Dust.\n", "", StringComparison.Ordinal));
        repo.CommitPath(Hand, "Done by hand");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**"], TimeProvider.System);

        var said = Approve(repo);
        if (!said.Contains("landed at gate b", StringComparison.Ordinal))
        {
            // The repository's branch moved, so it is taken in and the checks run again before the landing.
            var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
            for (var round = 0; round < 3 && new PlanLog(repo.Root, One).State().Landed.Count == 0; round++)
            {
                // The other plan's steps are ready too.
                _ = scheduler.Next(Noon);
                Assert.Null(await scheduler.CheckAsync(One));
            }
        }

        var shown = Run(output => TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("TST-PL-2a was not ticked: its plan is approved", shown);
        Assert.Contains("R9 of `docs/hand.md` was not ticked: it is ticked already.", shown);
        Assert.Contains("A1 of `docs/hand.md` was not ticked: it is no longer found.", shown);
        Assert.Equal(OtherText, OnMain(repo, Other));
    }
}
