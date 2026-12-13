using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class GateQuoteTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Notes = "# Notes\n\n## What it proves\n\nThe proof holds.\nNOTE: kept.\n\n## Items\n\n- R9. The ninth.\n  Beneath it.\n- R10. The tenth.\n";
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private static string PlanReading(params string[] reads) =>
        "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n" + string.Concat(reads.Select(read => $"  - Read: {read}\n"));

    /// <summary>A plan approved with these <c>Read:</c> lines at its gate, its step done by a task that writes the notes.</summary>
    private static async Task<SimulatedTestRepo> Built(string notes, params string[] reads)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, PlanReading(reads));
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var attempt = Passing with { Result = "Built the proof.\nChecked it twice." };
        attempt.Files["src/notes.md"] = notes;
        await repo.DriverWithChecks(new FakeProvider(Script(attempt)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static async Task Reach(SimulatedTestRepo repo, SimulatedChecks checks)
    {
        var scheduler = new PlanScheduler(repo.Root, repo.Source) { Commands = checks };
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
    }

    /// <summary>What <c>salon plan show</c> prints of the gate's quotations: between what the landing holds and what to decide.</summary>
    private static string[] Quoted(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Show(repo.Root, "TST-PL-1", output, repo.Source));
        var lines = output.ToString().ReplaceLineEndings("\n").Split('\n');
        var from = Array.FindIndex(lines, line => line.StartsWith("A landing waits at gate b", StringComparison.Ordinal));
        var to = Array.IndexOf(lines, "  salon plan decide TST-PL-1 approve");
        Assert.True(from >= 0 && to > from, output.ToString());
        return lines[(from + 2)..to];
    }

    [Fact]
    public async Task A_gate_quotes_each_thing_it_names_from_the_commit_that_passed_and_again_when_the_branch_moves()
    {
        using var repo = await Built(
            Notes,
            "`src/notes.md`, \"What it proves\"",
            "`src/notes.md`, R9",
            "account of TST-PL-1a",
            "added lines holding `NOTE:`",
            "`src/gone.md`, \"What it proves\"",
            "account of TST-PL-2a");

        await Reach(repo, new SimulatedChecks());

        string[] account = ["  account of TST-PL-1a:", "    Built the proof.", "    Checked it twice."];
        string[] missing = ["  `src/gone.md`, \"What it proves\": not found", "  account of TST-PL-2a: not found"];
        Assert.Equal(
            [
                "  `src/notes.md`, \"What it proves\":", "    The proof holds.", "    NOTE: kept.",
                "  `src/notes.md`, R9:", "    - R9. The ninth.", "      Beneath it.",
                .. account,
                "  added lines holding `NOTE:`:", "    `src/notes.md`:", "", "    ```", "    NOTE: kept.", "    ```",
                .. missing,
            ],
            Quoted(repo));

        // A commit by hand on the plan's branch: the checkout keeps what it had.
        var tip = Opened(repo).ResolveBranch("tst/pl-1");
        repo.MoveBranch("tst/pl-1", repo.MakeCommit("tst/pl-1", new Dictionary<string, string?>
        {
            [Document] = repo.Source.Open(repo.Root, new("test", "test@localhost")).ReadFileAt(tip, Document) + "\nNOTE: by hand.\n",
            ["src/notes.md"] = "## What it proves\n\nIt proves more.\n",
        }, "By hand"));
        await Reach(repo, new SimulatedChecks());

        Assert.Equal(
            [
                "  `src/notes.md`, \"What it proves\":", "    It proves more.",
                "  `src/notes.md`, R9: not found",
                .. account,
                // The plan's line that asks for these is added too, and is not among them.
                "  added lines holding `NOTE:`:", $"    `{Document}`:", "", "    ```", "    NOTE: by hand.", "    ```",
                .. missing,
            ],
            Quoted(repo));
    }

    [Fact]
    public async Task A_long_quotation_is_cut_at_the_end_of_a_line_and_says_how_much_is_left_out()
    {
        var line = new string('x', 99);
        var body = string.Join('\n', Enumerable.Repeat(line, 50));
        using var repo = await Built($"## Long\n\n{body}\n", "`src/notes.md`, \"Long\"");

        await Reach(repo, new SimulatedChecks());

        // Forty lines of a hundred characters with their ends are what fits.
        Assert.Equal(
            ["  `src/notes.md`, \"Long\":", .. Enumerable.Repeat($"    {line}", 40), "    (cut here: 1000 more characters are not shown)"],
            Quoted(repo));
    }

    [Fact]
    public async Task A_gate_shown_by_checks_run_again_on_asking_quotes_too()
    {
        using var repo = await Built(Notes, "`src/notes.md`, R10");
        var failing = new SimulatedChecks();
        failing.Table.Answers("echo ok", 1, "broke");
        await Reach(repo, failing);
        Assert.Null(Log(repo).State().Landing);

        using (var recheck = new PlanBranches(Opened(repo), repo.Source) { Commands = new SimulatedChecks() }.BeginRecheck(Log(repo)))
        {
            await recheck.RunAsync();
        }

        Assert.Equal(["  `src/notes.md`, R10:", "    - R10. The tenth."], Quoted(repo));
    }
}
