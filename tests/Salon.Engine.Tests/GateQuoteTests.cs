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

    private sealed class Checkout(string root) : IRepositorySource
    {
        public IReadOnlyList<ListedRepository> Read() => [new("atlas", root)];
    }

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static async Task Reach(SimulatedTestRepo repo, SimulatedChecks checks)
    {
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, checks);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
    }

    /// <summary>What <c>salon plan show</c> prints of the gate's quotations: between what the landing holds and what to decide.</summary>
    private static string[] Quoted(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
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
    public async Task A_gate_finds_a_file_its_steps_task_changed_that_the_step_did_not_list_whatever_the_gate_reads()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n  - Files: src/ok.txt, src/lib/**\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var attempt = Passing with { Result = "Built it." };
        attempt.Files["src/ok.txt"] = "pass";
        attempt.Files["src/lib/deep/a.txt"] = "listed";
        attempt.Files["src/extra.txt"] = "not listed";
        await repo.DriverWithChecks(new FakeProvider(Script(attempt)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        await Reach(repo, new SimulatedChecks());

        var finding = Assert.Single(Assert.Single(Log(repo).Read().OfType<GateQuoted>()).Findings);
        Assert.Contains("TST-PL-1a", finding);
        Assert.Contains("src/extra.txt", finding);
        Assert.DoesNotContain("src/ok.txt", finding);
        Assert.DoesNotContain("deep", finding);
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

    /// <summary>A task with the direct workflow that writes a file of its own, ticks or splits a step, and says which it is.</summary>
    private static async Task Work(SimulatedTestRepo repo, string id, string said, string step, bool builds = false, string parts = "")
    {
        var attempt = new FakeAttempt
        {
            Files = { ["src/ok.txt"] = "pass", [$"src/{id}.txt"] = said },
            Result = said,
            ToolCalls = [new() { Tool = PlanStepTool.Tool, Select = [parts.Length > 0 ? PlanStepTool.Split : PlanStepTool.Tick, step, parts] }],
        };
        var driver = repo.DriverWithChecks(new FakeProvider(Script(attempt)));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, Steps = builds ? [] : [step], Builds = builds ? [step] : [] });
        if (builds)
        {
            await driver.DecideAsync(id, approve: true);
        }
    }

    [Fact]
    public async Task An_account_is_of_every_task_that_built_the_step_or_its_parts_whatever_log_names_it()
    {
        const string Other = "docs/salon/plans/TST-PL-2-another.md";
        const string Unapproved = "docs/salon/plans/TST-PL-3-a-third.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] Three.\n  - [ ] [[c.1]] Half.\n  - [ ] [[c.2]] Rest.\n"
            + "- [ ] [[b]] {after a, c; gate} Land.\n  - Read: account of TST-PL-1a.1\n  - Read: account of TST-PL-1c\n"
            + "  - Read: account of TST-PL-2a\n  - Read: account of TST-PL-2b\n  - Read: account of TST-PL-3a\n");
        repo.CommitPath(Document, "A plan");
        repo.Write(Other, "# Another\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[g]] {after a, b; gate} Land.\n");
        repo.CommitPath(Other, "Another plan");
        repo.Write(Unapproved, "# A third\n\n- [ ] [[a]] One.\n");
        repo.CommitPath(Unapproved, "A third plan");

        // Built before any plan is approved, so no plan's log names these three.
        await Work(repo, "early", "Built the half.", "TST-PL-1c.1", builds: true);
        await Work(repo, "other", "Built one elsewhere.", "TST-PL-2a", builds: true);
        await Work(repo, "third", "Built one of the third.", "TST-PL-3a", builds: true);
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**"], TimeProvider.System);
        await Work(repo, "logged", "Built two elsewhere.", "TST-PL-2b");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        await Work(repo, "splitting", "Split it and built some.", "TST-PL-1a", parts: """[{ "text": "Built.", "built": true }, { "text": "Left." }]""");
        await Work(repo, "left", "Built what was left.", "TST-PL-1a.2");
        await Work(repo, "rest", "Built the rest.", "TST-PL-1c.2");

        await Reach(repo, new SimulatedChecks());

        var quoted = string.Join('\n', Quoted(repo));
        Assert.Matches(
            "^  account of TST-PL-1a\\.1:\n    Split it and built some\\.\n"
            + "  account of TST-PL-1c:\n    \\*\\*TST-TK-\\d+\\*\\*\n\n    Built the rest\\.\n\n    \\*\\*TST-TK-1\\*\\*\n\n    Built the half\\.\n"
            + "  account of TST-PL-2a:\n    Built one elsewhere\\.\n"
            + "  account of TST-PL-2b:\n    Built two elsewhere\\.\n"
            + "  account of TST-PL-3a:\n    Built one of the third\\.$",
            quoted);

        // One reference for each task whose words an account holds, to the finish they were taken from.
        var reader = new RecordReader(new Checkout(repo.Root));
        var both = Assert.Single(Log(repo).Read().OfType<GateQuoted>()).Quotes[1].TakenFrom!;
        Assert.All(both, taken => Assert.Null(taken.Repository ?? taken.Checkout));
        Assert.Equal(
            ["Built the rest.", "Built the half."],
            both.Select(taken => reader.OfTask<StepFinished>(taken with { Repository = "atlas", Checkout = GateSources.CheckoutOf(repo.Root) }).Record!.Result));
    }

    [Fact]
    public async Task A_task_log_that_cannot_be_read_is_not_found_and_the_gate_is_shown()
    {
        using var repo = await Built(Notes, "account of TST-PL-1a");
        // Json that names no kind of event.
        File.AppendAllText(Path.Combine(repo.TasksDirectory, "t", "events.jsonl"), "{}\n");

        await Reach(repo, new SimulatedChecks());

        Assert.Equal(["  account of TST-PL-1a: not found"], Quoted(repo));
    }

    [Theory]
    [InlineData("- [x] **N1. The store.** It holds.\n  Beneath.")]
    [InlineData("- **N1) The store**\n  Beneath.")]
    [InlineData("- **N1: The store, whose title\n  runs on.**")]
    public void An_item_whose_bold_label_holds_its_title_is_found_by_its_id(string item) =>
        Assert.Equal(item, Plans.ItemOf($"- **N1.5 Not it.**\n- **N10. Nor this.**\n{item}\n- **N2.** Next.\n", "N1"));

    [Fact]
    public void Added_lines_are_read_from_a_difference_as_git_writes_it()
    {
        const string Difference =
            "diff --git a/src/a.md b/src/a.md\nindex 1111111..2222222 100644\n--- a/src/a.md\n+++ b/src/a.md\n"
            + "@@ -1,3 +1,3 @@\n NOTE: context\n-NOTE: removed\n+NOTE: first\n NOTE: after\n"
            + "@@ -10,0 +11 @@ NOTE: named by the hunk\n+NOTE: second\n\\ No newline at end of file\n"
            + "diff --git a/src/b.md b/src/b.md\nnew file mode 100644\nindex 0000000..3333333\n--- /dev/null\n+++ b/src/b.md\n@@ -0,0 +1 @@\n+NOTE: new\n";

        Assert.Equal(
            "`src/a.md`:\n\n```\nNOTE: first\nNOTE: second\n```\n\n`src/b.md`:\n\n```\nNOTE: new\n```",
            Plans.AddedHolding(Difference, "NOTE:", (_, _) => false, _ => false));
    }

    [Fact]
    public void Added_lines_of_a_file_whose_name_git_quotes_are_read_under_its_real_name()
    {
        const string Difference =
            "diff --git \"a/p\\303\\266rtr\\303\\244t.md\" \"b/p\\303\\266rtr\\303\\244t.md\"\nindex 1111111..2222222 100644\n"
            + "--- \"a/p\\303\\266rtr\\303\\244t.md\"\n+++ \"b/p\\303\\266rtr\\303\\244t.md\"\n@@ -1 +1 @@\n-NOTE: old\n+NOTE: new\n";

        Assert.Equal(
            "`pörträt.md`:\n\n```\nNOTE: new\n```",
            Plans.AddedHolding(Difference, "NOTE:", (_, _) => false, _ => false));
    }

    [Fact]
    public async Task A_gate_shown_by_checks_run_again_on_asking_quotes_too()
    {
        using var repo = await Built(Notes, "`src/notes.md`, R10");
        var failing = new SimulatedChecks();
        failing.Table.Answers("echo ok", 1, "broke");
        await Reach(repo, failing);
        Assert.Null(Log(repo).State().Landing);

        var branches = TestEngine.Branches(Opened(repo), repo.Source);
        branches.Commands = new SimulatedChecks();
        using (var recheck = branches.BeginRecheck(Log(repo)))
        {
            await recheck.RunAsync();
        }

        Assert.Equal(["  `src/notes.md`, R10:", "    - R10. The tenth."], Quoted(repo));
    }
}
