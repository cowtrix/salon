using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class ExplainCommandTests : IDisposable
{
    private const string Description = "SECRET-TASK-TEXT";
    private const string Role = "ROLE-TEXT-OF-THE-REVIEW";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "explain-" + Guid.NewGuid().ToString("N")[..12]);

    public ExplainCommandTests() => Directory.CreateDirectory(_data);

    public void Dispose()
    {
        _repo.Dispose();
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public async Task A_review_leads_to_the_author_step_it_judged()
    {
        await Run(Passing);

        var review = await Explained("t", "review");

        Assert.Contains("a review, which judges implement", review);
        const string Follow = "To read a judged step: salon ";
        var next = review.Split('\n').Single(l => l.StartsWith(Follow, StringComparison.Ordinal))[Follow.Length..].Trim();
        var author = await Explained(next.Split(' ')[1..]);
        Assert.Contains("Step 'implement' of task t", author);
        Assert.Contains("Changed file: src/ok.txt", author);
        Assert.DoesNotContain(Description, review + author);
    }

    [Fact]
    public async Task Two_attempts_are_told_apart_and_a_later_change_of_settings_rewrites_neither()
    {
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Failing, Passing] } });
        var interrupted = _repo.DriverWithChecks(provider);
        interrupted.Probe = (point, step, attempt) => point == DriverPoint.AfterStepStarted && step == "implement" && attempt == 2;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => interrupted.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" }));
        _repo.WriteConfig(DefaultConfig with
        {
            Models = new Dictionary<string, string> { ["cheap"] = "model-new", ["strong"] = "model-new", ["verifier"] = "model-new" },
        });
        await _repo.DriverWithChecks(provider).ResumeAsync("t");

        var first = await Explained("t", "implement", "--attempt", "1");
        var last = await Explained("t", "implement");

        Assert.Contains("Attempt 1, started 1 time.", first);
        Assert.DoesNotContain("UNFINISHED", first);
        Assert.Contains("Attempt 2, started 2 times.", last);
        Assert.Contains("UNFINISHED", last);
        // What a start recorded is what was asked then, whatever the settings say now.
        Assert.All([first, last], output =>
        {
            Assert.Contains("Requested model: model-b", output);
            Assert.DoesNotContain("model-new", output);
        });
    }

    [Fact]
    public async Task A_task_is_found_by_its_address_and_a_missing_record_is_named()
    {
        await Run(Passing);

        Assert.Contains("Step 'implement' of task t (TST-TK-1)", await Explained("TST-TK-1", "implement"));

        foreach (var file in new[] { "workflow.json", "events.jsonl" })
        {
            var path = Path.Combine(_repo.TasksDirectory, "t", file);
            var kept = File.ReadAllBytes(path);
            File.Delete(path);
            var (exitCode, output) = await Explain("TST-TK-1", "implement");
            File.WriteAllBytes(path, kept);
            Assert.NotEqual(0, exitCode);
            Assert.Contains(file, output);
        }
    }

    [Fact]
    public async Task A_step_saved_with_no_role_says_so_and_a_role_is_shown_only_when_asked_for()
    {
        await Run(Passing);

        var missing = await Explained("t", "implement", "--role");
        var unasked = await Explained("t", "implement");
        var review = await Explained("t", "review");
        var asked = await Explained("t", "review", "--role");

        Assert.Contains("Role text: unavailable.", missing);
        Assert.Contains("The role is unavailable", unasked);
        Assert.DoesNotContain("Role text", unasked);
        Assert.DoesNotContain(Role, review);
        Assert.Contains(Role, asked);
    }

    [Fact]
    public async Task Where_salon_json_names_no_provider_the_explanation_says_so_and_shows_no_provider()
    {
        await Run(Passing);
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Provider = null });

        var output = await Explained("t", "implement");

        Assert.Contains("No provider is named in salon.json", output);
        Assert.Contains("\"provider\"", output);
    }

    [Fact]
    public async Task With_a_broken_salon_json_the_records_are_shown_and_what_needs_it_is_left_undecided()
    {
        await Run(Passing);
        _repo.Write(SalonConfig.RelativePath, "not json");

        var output = await Explained("t", "implement");

        Assert.Contains("Requested model: model-b", output);
        Assert.Contains("this build's built-in paths only", output);
        Assert.Contains("Today's configuration:", output);
        var undecided = output.Split('\n').First(l => l.TrimStart().StartsWith("undecided:", StringComparison.Ordinal));
        Assert.All(
            [ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, ToolCommands.Look],
            tool => Assert.Contains(tool, undecided.Trim()["undecided: ".Length..].Split(", ")));
    }

    [Theory]
    [InlineData("nothing", "implement", null, "'nothing'")]
    [InlineData("t", "nope", null, "'nope'")]
    [InlineData("t", "implement", "0", "not 0")]
    [InlineData("t", "implement", "9", "9")]
    [InlineData("t", "approve", "1", "'approve'")]
    public async Task What_cannot_be_selected_is_refused_by_name(string task, string step, string? attempt, string named)
    {
        await Run(Passing);

        var (exitCode, output) = await Explain(attempt is null ? [task, step] : [task, step, "--attempt", attempt]);

        Assert.NotEqual(0, exitCode);
        Assert.Contains(named, output);
    }

    [Theory]
    [InlineData("workflow.json")]
    [InlineData("events.jsonl")]
    public async Task An_unreadable_record_fails_naming_the_task_and_the_file(string file)
    {
        await Run(Passing);
        File.WriteAllText(Path.Combine(_repo.TasksDirectory, "t", file), "not json\nnot json\n");

        var (exitCode, output) = await Explain("t", "implement");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("'t'", output);
        Assert.Contains(file, output);
    }

    [Fact]
    public async Task A_use_that_leaves_no_call_is_shown_under_its_own_start_and_its_words_are_not()
    {
        await Run(Passing);
        const string Secret = "SECRET-WORDS";
        TaskEvent[] log =
        [
            _repo.Events("t").OfType<TaskStarted>().Single(),
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "abc" },
            new TaskNamed { Name = Secret, Icon = "🔧" },
            new ChangeDescribed { StepId = "implement", Attempt = 1, Text = Secret },
            new ReportSent { StepId = "implement", Attempt = 1, Findings = [new(FindingKind.ToFix, Secret, Secret)] },
            new FrictionReported { StepId = "implement", Attempt = 1, Text = Secret },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "abc" },
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = Secret, Background = Secret, Blocks = Secret },
            new ChoicesOffered { StepId = "implement", Attempt = 1, Fork = Secret, Options = [new("a", Secret, Secret, Secret)], Why = Secret },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Blocked = true, Result = Secret },
        ];
        File.WriteAllLines(
            Path.Combine(_repo.TasksDirectory, "t", "events.jsonl"),
            log.Select((e, i) => SalonJson.SerializeEvent(e with { Seq = i + 1 })));

        var output = await Explained("t", "implement");

        string[] Uses(string start) =>
        [
            .. output.ReplaceLineEndings("\n").Split("Start at sequence ").Single(s => s.StartsWith(start, StringComparison.Ordinal))
                .Split("== ")[0].Split('\n').Select(l => l.Trim())
                .Where(l => l.StartsWith("Used:", StringComparison.Ordinal) || l.StartsWith("Called:", StringComparison.Ordinal)),
        ];

        static string Used(string tool, string logged, int seq) => $"Used: {tool} [events.jsonl {logged}, sequence {seq}, attempt 1]";
        Assert.Equal(
            [
                Used("name_task", "TaskNamed", 3), Used("describe_change", "ChangeDescribed", 4), Used("send_report", "ReportSent", 5),
                Used("report_friction", "FrictionReported", 6),
            ],
            Uses("2,"));
        Assert.Equal(
            [Used("ask", "QuestionAsked", 8), Used("choose", "ChoicesOffered", 9), Used("cannot_do", "StepFinished", 10)],
            Uses("7,"));
        Assert.DoesNotContain(Secret, output);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Only_a_workflow_the_Desk_assembled_says_so_in_place_of_an_unknown_source(bool assembled)
    {
        var config = DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
        };
        _repo.WriteConfig(config);
        var workflow = assembled
            ? Assembly.Build(
                """
                { "id": "w", "steps": [
                  { "id": "write", "step": "implement", "model": "strong", "territories": ["code"] },
                  { "id": "check", "step": "check" },
                  { "id": "review", "step": "review", "model": "verifier", "verifies": ["write"] },
                  { "id": "approve", "step": "approve" } ],
                  "loops": [ { "from": "check", "backTo": "write", "limit": 3 } ] }
                """,
                config,
                Assembly.Id).Workflow!
            : Templates.Load("reviewed");
        await Start(workflow, new FakeScript(), new TaskOptions { TaskId = "t" });

        var output = await Explained("t", assembled ? "write" : "implement");

        Assert.Equal(assembled, output.Contains("Source: the Desk assembled the workflow for this task", StringComparison.Ordinal));
        Assert.Equal(!assembled, output.Contains("Source workflow: No record keeps", StringComparison.Ordinal));
    }

    private const string DraftingNote = "leaves out the drafting task's rule of exactly one definition file";
    private const string PlanNote = "the plan's document is judged by its path only";

    [Fact]
    public async Task A_drafting_task_says_its_refused_files_leave_out_the_one_definition_rule()
    {
        const string Definition = "docs/salon/specialists/writer.json";
        var script = new FakeScript { Steps = { ["write"] = [new() { Files = new Dictionary<string, string> { [Definition] = "{}" } }] } };
        await Start(
            Templates.Load(SpecialistDrafting.Workflow), script,
            new TaskOptions { TaskId = "t", Description = "Draft the writer.", DispatchedBy = Desk.Dispatcher });

        var output = await Explained("t", "write");

        Assert.Contains($"Changed file: {Definition}", output);
        Assert.Contains(DraftingNote, output);
        Assert.DoesNotContain(PlanNote, output);
    }

    [Fact]
    public async Task A_plans_task_says_its_document_is_judged_by_path_only()
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var script = new FakeScript
        {
            Steps = { ["implement"] = [new() { Files = new Dictionary<string, string> { [Document] = "# Another\n" } }] },
        };
        await Start(Templates.Load("reviewed"), script, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var output = await Explained("t", "implement");

        Assert.Contains($"Changed file: {Document}", output);
        Assert.Contains(PlanNote, output);
        Assert.DoesNotContain(DraftingNote, output);
    }

    [Fact]
    public async Task An_ordinary_task_judges_its_files_with_neither_note()
    {
        await Run(Passing);

        var output = await Explained("t", "implement");

        Assert.Contains("Of the files this attempt's records name", output);
        Assert.DoesNotContain(DraftingNote, output);
        Assert.DoesNotContain(PlanNote, output);
    }

    [Fact]
    public async Task A_step_with_no_start_says_its_attempt_number_is_not_known_and_leaves_naming_undecided()
    {
        await Run(Passing);
        File.WriteAllLines(
            Path.Combine(_repo.TasksDirectory, "t", "events.jsonl"),
            _repo.Events("t").OfType<TaskStarted>().Select(SalonJson.SerializeEvent).ToList());

        var output = await Explained("t", "implement");

        Assert.Contains("== Under today's rules ==", output);
        var tools = output.ReplaceLineEndings("\n").Split("Tools, for a step with no start, its attempt number not known:\n");
        Assert.Equal(2, tools.Length);
        var undecided = tools[1].Split('\n').Single(l => l.StartsWith("  undecided: ", StringComparison.Ordinal));
        Assert.Contains(TaskNames.Tool, undecided["  undecided: ".Length..].Split(", "));
    }

    private Task Start(Workflow workflow, FakeScript script, TaskOptions options) =>
        _repo.DriverWithChecks(new FakeProvider(script)).StartAsync(workflow, options);

    /// <summary>A task of the reviewed workflow, its author saved with no role, run to its gate.</summary>
    private async Task Run(params FakeAttempt[] attempts)
    {
        var reviewed = Templates.Load("reviewed");
        var workflow = reviewed with
        {
            Steps = [.. reviewed.Steps.Select(s => s.Id switch
            {
                "implement" => s with { Role = "" },
                "review" => s with { Role = Role },
                _ => s,
            })],
        };
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [.. attempts] } });
        await _repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "t", Description = Description });
    }

    private async Task<string> Explained(params string[] arguments)
    {
        var (exitCode, output) = await Explain(arguments);
        Assert.True(exitCode == 0, output);
        return output;
    }

    /// <summary>Runs explain, and holds it to reading only: nothing written, started or asked of a provider.</summary>
    private async Task<(int ExitCode, string Output)> Explain(params string[] arguments)
    {
        var provider = new FakeProvider(new FakeScript());
        var commands = new TableCommandRunner();
        var servers = 0;
        var before = Left();

        var result = await InProcessSalon.RunAsync(
            _repo.Root,
            _data,
            _repo.Source,
            salon => salon
                .AddSingleton<ProviderMaker>((_, _) => provider)
                .AddSingleton<ICommandRunner>(commands)
                .AddSingleton<ToolServerMaker>(() =>
                {
                    servers++;
                    throw new InvalidOperationException("explain started a tool server.");
                }),
            ["explain", .. arguments]);

        Assert.Equal(before, Left());
        Assert.Empty(provider.Requests);
        Assert.Empty(commands.Requests);
        Assert.Equal(0, servers);
        return result;
    }

    /// <summary>The task folders byte for byte, and what source control holds.</summary>
    private string[] Left() =>
    [
        .. Directory.Exists(_repo.TasksDirectory)
            ? Directory.EnumerateFiles(_repo.TasksDirectory, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(f => $"{f} {Convert.ToBase64String(File.ReadAllBytes(f))}")
            : [],
        _repo.Head(),
        $"{_repo.WorkingCopyCount()} working copies",
        .. _repo.SalonBranches(),
        .. _repo.Status(),
    ];
}
