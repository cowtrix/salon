using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class PlanNoteTests : IDisposable
{
    private static readonly Workflow Docs = Templates.Load("docs");
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n";

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-plan-note-" + Guid.NewGuid().ToString("N")[..12]);

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private PlanNoteFile Note(SimulatedTestRepo repo, Address? plan = null) =>
        new(PlanNoteFile.FolderFor(_data, repo.Root, repo.Source)!, plan ?? One);

    private static FakeToolCall Leaves(string plan, string text) => new() { Tool = PlanNotes.Tool, Select = [plan, text] };

    private static FakeAttempt Writing(string path, string content, params FakeToolCall[] calls) =>
        new() { Files = { [path] = content }, ToolCalls = [.. calls] };

    private async Task<SimulatedTestRepo> Run(SimulatedTestRepo repo, Workflow workflow, string step, bool listed, params FakeAttempt[] attempts)
    {
        if (listed)
        {
            new RepositoryList(_data, repo.Source).Add(repo.Root);
        }

        var driver = repo.Driver(new FakeProvider(new FakeScript { Steps = { [step] = [.. attempts] } }));
        driver.DataFolder = _data;
        await driver.StartAsync(workflow, new TaskOptions { TaskId = "t" });
        return repo;
    }

    private static string[] Refusals(SimulatedTestRepo repo) =>
        [.. repo.Events("t").OfType<ToolCallRefused>().Where(r => r.Tool == PlanNotes.Tool).Select(r => r.Reason)];

    [Fact]
    public async Task The_writer_of_a_plan_leaves_a_note_kept_on_the_machine_and_a_later_call_replaces_it()
    {
        using var repo = await Run(new SimulatedTestRepo(), Docs, "write", listed: true,
            Writing(Document, Plan, Leaves("TST-PL-1", "  First thoughts.\r\nTwo lines.  "), Leaves(" TST-PL-1 ", "The scheduler matters most.")));

        Assert.Empty(Refusals(repo));
        Assert.Equal("The scheduler matters most.", Note(repo).Read());
        Assert.StartsWith(Path.Combine(_data, "plans"), Note(repo).FilePath);
        Assert.False(File.Exists(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", PlanNoteFile.FileName)));
        var calls = repo.Events("t").OfType<ToolCallStarted>().Where(c => c.Tool == PlanNotes.Tool).ToList();
        Assert.Equal(2, calls.Count);
        Assert.All(calls, c => Assert.Equal(["TST-PL-1"], c.Select));
        Assert.Equal(
            ["First thoughts.\nTwo lines.", "The scheduler matters most."],
            repo.Events("t").OfType<ToolCallFinished>().Where(f => calls.Any(c => c.Seq == f.Call)).Select(f => f.Output));
    }

    [Fact]
    public async Task A_note_written_at_a_later_attempt_is_the_one_kept()
    {
        var repo = new SimulatedTestRepo();
        new RepositoryList(_data, repo.Source).Add(repo.Root);
        var script = new FakeScript
        {
            Steps =
            {
                ["write"] = [Writing(Document, Plan, Leaves("TST-PL-1", "From the first attempt.")), Writing(Document, Plan + "\n", Leaves("TST-PL-1", "From the second attempt."))],
                ["review"] = [new FakeAttempt { Succeeded = false, Result = "not yet" }, new FakeAttempt()],
            },
        };
        var driver = repo.Driver(new FakeProvider(script));
        driver.DataFolder = _data;

        await driver.StartAsync(Docs, new TaskOptions { TaskId = "t" });

        using (repo)
        {
            Assert.Equal(2, repo.Events("t").OfType<StepStarted>().Count(s => s.StepId == "write"));
            Assert.Equal("From the second attempt.", Note(repo).Read());
        }
    }

    [Fact]
    public async Task A_note_over_the_bound_is_refused_whole_and_the_one_before_it_stands()
    {
        using var repo = await Run(new SimulatedTestRepo(), Docs, "write", listed: true,
            Writing(Document, Plan,
                Leaves("TST-PL-1", new string('a', PlanNotes.Longest)),
                Leaves("TST-PL-1", new string('b', PlanNotes.Longest + 1)),
                Leaves("TST-PL-1", "  "),
                Leaves("TST-PL-1", "a bell \a")));

        Assert.Equal(new string('a', PlanNotes.Longest), Note(repo).Read());
        var refusals = Refusals(repo);
        Assert.Equal(3, refusals.Length);
        Assert.Contains($"is {PlanNotes.Longest + 1} characters, and may be at most {PlanNotes.Longest}", refusals[0]);
        Assert.StartsWith("Give the note", refusals[1]);
        Assert.Contains("control character", refusals[2]);
    }

    [Fact]
    public async Task A_note_is_refused_for_what_is_no_plan_and_for_a_plan_with_no_document_here()
    {
        using var repo = await Run(new SimulatedTestRepo(), Docs, "write", listed: true,
            Writing(Document, Plan, Leaves("TST-TK-1", "x"), Leaves("TST-PL-1a", "x"), Leaves("plan one", "x"), Leaves("TST-PL-2", "x")));

        var refusals = Refusals(repo);
        Assert.Equal(4, refusals.Length);
        Assert.All(refusals.Take(3), r => Assert.Contains("is not the address of a plan", r));
        Assert.Contains("There is no document of plan TST-PL-2", refusals[3]);
        Assert.False(Directory.Exists(PlanNoteFile.FolderFor(_data, repo.Root, repo.Source)));
    }

    [Fact]
    public async Task The_note_of_an_approved_plan_is_not_written_again()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        new RepositoryList(_data, repo.Source).Add(repo.Root);
        Note(repo).Write("As the planner left it.");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);

        using (await Run(repo, Docs, "write", listed: true, Writing(Document, Plan + "\nMore.\n", Leaves("TST-PL-1", "Written over."))))
        {
            Assert.Contains("is approved", Assert.Single(Refusals(repo)));
            Assert.Equal("As the planner left it.", Note(repo).Read());
        }
    }

    [Fact]
    public async Task The_note_of_a_finished_plan_is_refused()
    {
        var repo = new SimulatedTestRepo();
        const string done = "docs/salon/plans/done/TST-PL-1-a-plan.md";
        repo.Write(done, Plan);
        repo.CommitPath(done, "A finished plan");

        using (await Run(repo, Docs, "write", listed: true, Writing("docs/notes.md", "x", Leaves("TST-PL-1", "Too late."))))
        {
            Assert.Contains("is finished", Assert.Single(Refusals(repo)));
            Assert.Null(Note(repo).Read());
        }
    }

    [Fact]
    public async Task The_note_of_a_declined_plan_is_refused()
    {
        var repo = new SimulatedTestRepo();
        const string declined = "docs/salon/plans/declined/TST-PL-1-a-plan.md";
        repo.Write(declined, Plan);
        repo.CommitPath(declined, "A declined plan");

        using (await Run(repo, Docs, "write", listed: true, Writing("docs/notes.md", "x", Leaves("TST-PL-1", "Too late."))))
        {
            Assert.Contains("was declined", Assert.Single(Refusals(repo)));
            Assert.Null(Note(repo).Read());
        }
    }

    [Fact]
    public async Task A_repository_not_on_the_machines_list_has_nowhere_to_keep_a_note_and_the_call_says_so()
    {
        using var repo = await Run(new SimulatedTestRepo(), Docs, "write", listed: false, Writing(Document, Plan, Leaves("TST-PL-1", "x")));

        Assert.Contains("nowhere on this machine", Assert.Single(Refusals(repo)));
        Assert.Null(PlanNoteFile.FolderFor(_data, repo.Root, repo.Source));
        Assert.False(Directory.Exists(Path.Combine(_data, PlanNoteFile.FolderName)));
    }

    [Fact]
    public async Task A_step_that_may_write_no_plan_is_not_offered_the_tool_and_is_refused_it()
    {
        var repo = new SimulatedTestRepo();
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");

        using (await Run(repo, Direct, "implement", listed: true, Writing("src/ok.txt", "pass", Leaves("TST-PL-1", "x"))))
        {
            Assert.Contains("writes no plan", Assert.Single(Refusals(repo)));
            Assert.Null(Note(repo).Read());
        }
    }

    [Fact]
    public void Only_an_author_that_may_write_under_the_plans_folder_is_offered_the_tool()
    {
        static Step Author(params string[] scope) => new() { Id = "a", Kind = StepKind.Author, Model = "strong", WriteScope = scope };

        Assert.True(PlanNotes.OfferedTo(Author("docs/salon/plans/**")));
        Assert.True(PlanNotes.OfferedTo(Author("src/**", "docs/salon/plans/TST-PL-1-*.md")));
        Assert.True(PlanNotes.OfferedTo(Author("docs/**")));
        Assert.True(PlanNotes.OfferedTo(Author("**")));
        Assert.False(PlanNotes.OfferedTo(Author("src/**", "tests/**")));
        Assert.False(PlanNotes.OfferedTo(Author("docs/salon/concepts/**", "docs/salon/design.md")));
        Assert.False(PlanNotes.OfferedTo(Author()));
        Assert.False(PlanNotes.OfferedTo(new Step { Id = "v", Kind = StepKind.Verify, Model = "verifier", WriteScope = ["docs/salon/plans/**"] }));

        foreach (var name in Templates.Names)
        {
            var workflow = Templates.Load(name);
            foreach (var step in workflow.Steps)
            {
                var offered = Rights.ToolsOf(SimulatedTestRepo.DefaultConfig, step, Rights.ChecksOffered(step, workflow), naming: false).Contains(PlanNotes.Tool);
                Assert.Equal((name, step.Id) is ("docs", "write") or ("plan", "plan"), offered);
            }
        }
    }

    [Fact]
    public void The_prompt_of_a_step_offered_the_tool_says_what_the_note_is_for_and_its_bound()
    {
        var write = Docs.Steps.Single(s => s.Id == "write");
        var state = TaskState.Fold([]);

        var with = PromptBuilder.Build(write, 1, state, [], tools: [CannotDo.Tool, PlanNotes.Tool]);
        var without = PromptBuilder.Build(write, 1, state, [], tools: [CannotDo.Tool]);

        Assert.Contains("## A note for the plan's owner", with);
        Assert.Contains($"`{PlanNotes.Tool}`", with);
        Assert.Contains($"at most {PlanNotes.Longest} characters", with);
        Assert.DoesNotContain("- `build`", with);
        Assert.DoesNotContain(PlanNotes.Tool, without);
    }
}
