using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public sealed class LookToolTests
{
    internal sealed class FakeLooker : IPageLooker
    {
        public List<LookJob> Jobs { get; } = [];

        public Func<LookJob, LookResult> Gives { get; set; } = job => new LookResult(
            [.. job.Request.Paths.Select((path, i) => new LookedPage(path, [Path.Combine(job.Folder, "looks", $"{job.Call}-{i + 1}.png")], "Title", [], null))],
            null, "", TimeSpan.FromSeconds(2), ToolProcessEnd.Completed);

        public Task<LookResult> LookAsync(LookJob job, CancellationToken cancellationToken)
        {
            Jobs.Add(job);
            return Task.FromResult(Gives(job));
        }
    }

    private sealed class FakeQueue : IResourceQueue
    {
        public ResourceBudget Budget { get; } = ResourceBudget.Of(1000, 4);

        public CommandRuns? Runs { get; init; }

        public List<ResourceRequest> Requests { get; } = [];

        public int Released { get; private set; }

        public Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            Requests.Add(request);
            return Task.FromResult<IResourceClaim>(new Claim(this));
        }

        private sealed class Claim(FakeQueue queue) : IResourceClaim
        {
            public string Id { get; } = Guid.NewGuid().ToString("N");

            public void Attach(System.Diagnostics.Process command)
            {
            }

            public void Dispose() => queue.Released++;
        }
    }

    private static SalonConfig Claiming(int processors) => Config with
    {
        Tools = new ToolsConfig { Look = new LookTool { Serve = "serve {view} {port}", Claims = new Dictionary<string, int> { [ResourceNames.Processors] = processors } } },
    };

    private static SalonConfig Config => SimulatedTestRepo.DefaultConfig with
    {
        Tools = new ToolsConfig { Look = new LookTool { Serve = "serve {view} {port}" } },
    };

    private static Step Author => new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] };

    private static Step Reviewer => new() { Id = "review", Kind = StepKind.Verify, Verifies = ["implement"] };

    private static (StepTools Tools, List<TaskEvent> Log, FakeLooker Looker, string Worktree) Make(
        SimulatedTestRepo repo, SalonConfig config, Step step, bool commands = true, string? scratch = "scratch", Func<IReadOnlyList<string>, IReadOnlyList<string>>? outside = null, IResourceQueue? resources = null, StepFiles? files = null,
        List<TaskEvent>? shared = null, int attempt = 1)
    {
        var log = shared ?? [];
        var looker = new FakeLooker();
        var source = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var folder = repo.NewFolder();
        var tools = new StepTools(
            config, step, attempt, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(3), outside ?? (_ => []),
            e =>
            {
                var stamped = e with { Seq = log.Count + 1 };
                log.Add(stamped);
                return stamped;
            },
            repo.Source,
            new ShellCommandRunner(repo.Source),
            TimeProvider.System,
            commands: commands,
            resources: resources,
            head: () => false,
            taskId: "task-1",
            looker: looker,
            scratch: scratch, files: files,
            spared: () => TaskState.Fold(log).ChosenPictures.Values.SelectMany(chosen => chosen).Select(picture => picture.Name).ToHashSet(StringComparer.Ordinal));
        return (tools, log, looker, folder);
    }

    private static Task<ToolCallResult> Look(StepTools tools, FakeLooker looker, params string[] files)
    {
        looker.Gives = _ => new LookResult([new LookedPage("/", files, "Title", [], null)], null, "", TimeSpan.Zero, ToolProcessEnd.Completed);
        return tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);
    }

    private static Task<ToolCallResult> Show(StepTools tools, params (string Path, string Caption)[] chosen) =>
        tools.CallAsync(
            AgentReports.Tool,
            ["[]", "done", "", System.Text.Json.JsonSerializer.Serialize(chosen.Select(picture => new { path = picture.Path, caption = picture.Caption }))],
            CancellationToken.None);

    /// <summary>Puts 200 pictures in the task's <c>looks/</c>, taken after calls 1 to 8 and before call 300.</summary>
    private static string Filled(SimulatedTestRepo repo)
    {
        var kept = Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "task-1", "looks")).FullName;
        foreach (var call in Enumerable.Range(9, 200))
        {
            File.WriteAllBytes(Path.Combine(kept, $"{call}-1.png"), Png);
        }

        return kept;
    }

    [Fact]
    public async Task A_report_records_the_chosen_pictures_by_name_and_a_later_one_without_them_leaves_none()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (tools, log, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = tools;
        var first = Pictured(scratch, "1-1.png", Png);
        var second = Pictured(scratch, "1-2.png", Png);
        await Look(tools, looker, first, second);

        Assert.False((await Show(tools, (second, " The list, filled. "), (first, "The plane."))).Refused);

        var report = Assert.Single(log.OfType<ReportSent>());
        Assert.Equal([new ChosenPicture("1-2.png", "The list, filled."), new ChosenPicture("1-1.png", "The plane.")], report.Shown);
        Assert.DoesNotContain("scratch", SalonJson.SerializeEvent(report), StringComparison.Ordinal);
        Assert.DoesNotContain("looks", SalonJson.SerializeEvent(report), StringComparison.Ordinal);

        await tools.CallAsync(AgentReports.Tool, ["[]", "done"], CancellationToken.None);

        Assert.Null(log.OfType<ReportSent>().Last().Shown);
    }

    [Fact]
    public async Task A_report_refused_for_its_findings_is_logged_without_the_pictures_it_chose()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (tools, log, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = tools;
        var picture = Pictured(scratch, "1-1.png", Png);
        await Look(tools, looker, picture);
        const string Findings = """[{"kind":"wish","title":"A title","detail":"A detail."}]""";
        var show = System.Text.Json.JsonSerializer.Serialize(new[] { new { path = picture, caption = "The plane." } });

        var result = await tools.CallAsync(AgentReports.Tool, [Findings, "done", "", show], CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Empty(log.OfType<ReportSent>());
        Assert.Equal([Findings, "done", ""], Assert.Single(log.OfType<ToolCallRefused>()).Select);
    }

    [Fact]
    public async Task A_picture_of_an_earlier_attempt_or_one_that_was_not_kept_is_refused_and_the_earlier_report_stays()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (first, log, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = first;
        var earlier = Pictured(scratch, "1-1.png", Png);
        await Look(first, looker, earlier);

        var (second, _, later, _) = Make(repo, Config, Author, scratch: scratch.Path, shared: log, attempt: 2);
        await using var other = second;
        var own = Pictured(scratch, "2-1.png", Png);
        var photograph = Pictured(scratch, "2-2.png", [0xFF, 0xD8, 0xFF, 0xE0]);
        await Look(second, later, own, photograph);
        await Show(second, (own, "Mine."));

        var theirs = await Show(second, (own, "Mine."), (earlier, "From before."));
        var unkept = await Show(second, (photograph, "Not a PNG."));

        Assert.True(theirs.Refused);
        Assert.Contains("picture 2 is not one that `look` gave in this run of your attempt", theirs.Text, StringComparison.Ordinal);
        Assert.True(unkept.Refused);
        Assert.Contains("2-2.png, was not kept. It is not a PNG picture.", unkept.Text, StringComparison.Ordinal);
        Assert.Equal([new ChosenPicture("2-1.png", "Mine.")], Assert.Single(log.OfType<ReportSent>()).Shown);
    }

    [Fact]
    public async Task A_step_that_is_not_given_look_is_refused_a_picture_to_show()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, _, _) = Make(repo, SimulatedTestRepo.DefaultConfig, Author);
        await using var held = tools;

        var result = await Show(tools, ("1-1.png", "A page."));

        Assert.True(result.Refused);
        Assert.Contains("not given `look`", result.Text, StringComparison.Ordinal);
        Assert.Empty(log.OfType<ReportSent>());
    }

    [Fact]
    public async Task The_limit_spares_what_every_attempt_chose_and_a_picture_it_removed_cannot_be_chosen()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (first, log, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = first;
        var chosenFirst = Pictured(scratch, "1-1.png", Png);
        var passedOver = Pictured(scratch, "1-2.png", Png);
        await Look(first, looker, chosenFirst, passedOver);
        await Show(first, (chosenFirst, "Kept for the person."));
        var (second, _, later, _) = Make(repo, Config, Reviewer, scratch: scratch.Path, shared: log);
        await using var other = second;
        var chosenSecond = Pictured(scratch, "2-1.png", Png);
        await Look(second, later, chosenSecond);
        await second.CallAsync(
            AgentReports.Tool,
            ["[]", "", "", System.Text.Json.JsonSerializer.Serialize(new[] { new { path = chosenSecond, caption = "Seen by the reviewer." } })],
            CancellationToken.None);
        var kept = Filled(repo);

        await Look(second, later, Pictured(scratch, "300-1.png", Png));

        Assert.Equal(200, Directory.GetFiles(kept, "*.png").Length);
        Assert.True(File.Exists(Path.Combine(kept, "1-1.png")));
        Assert.True(File.Exists(Path.Combine(kept, "2-1.png")));
        Assert.False(File.Exists(Path.Combine(kept, "1-2.png")));
        Assert.False(File.Exists(Path.Combine(kept, "9-1.png")));

        var removed = await Show(first, (passedOver, "Too late."));

        Assert.True(removed.Refused);
        Assert.Contains("1-2.png, has been removed", removed.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_author_and_a_verifier_are_offered_look_where_the_project_serves_a_page_and_not_otherwise()
    {
        using var repo = new SimulatedTestRepo();
        var (author, _, _, _) = Make(repo, Config, Author);
        var (reviewer, _, _, _) = Make(repo, Config, Reviewer);
        var (unserved, _, _, _) = Make(repo, SimulatedTestRepo.DefaultConfig, Author);
        var (documents, _, _, _) = Make(repo, Config, Author, commands: false);
        await using var a = author;
        await using var b = reviewer;
        await using var c = unserved;
        await using var d = documents;

        Assert.Contains(ToolCommands.Look, author.Names);
        Assert.Contains(ToolCommands.Look, reviewer.Names);
        Assert.DoesNotContain(ToolCommands.Look, unserved.Names);
        Assert.DoesNotContain(ToolCommands.Look, documents.Names);
    }

    [Fact]
    public async Task Only_pictures_returned_by_this_attempts_look_are_readable_from_scratch()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var files = StepFiles.For(Providers.ProviderCapabilities.NeedsFileTools, Reviewer.Kind, repo.Root, null, null);
        var (tools, _, looker, _) = Make(repo, Config, Reviewer, scratch: scratch.Path, files: files);
        await using var held = tools;
        var folder = Directory.CreateDirectory(Path.Combine(scratch.Path, "looks")).FullName;
        var picture = Path.Combine(folder, "one.png");
        var other = Path.Combine(folder, "two.png");
        byte[] bytes = [137, 80, 78, 71];
        File.WriteAllBytes(picture, bytes);
        File.WriteAllBytes(other, bytes);
        looker.Gives = _ => new LookResult([new LookedPage("/plane", [picture], "Title", [], null)], null, "", TimeSpan.Zero, ToolProcessEnd.Completed);

        await tools.CallAsync(ToolCommands.Look, ["plans", "false", "", "", "/plane"], CancellationToken.None);

        Assert.Equal(bytes, (await tools.CallAsync(ToolCommands.ReadFile, [picture, "1"], CancellationToken.None)).Picture);
        Assert.True((await tools.CallAsync(ToolCommands.ReadFile, [other, "1"], CancellationToken.None)).Refused);
    }

    private static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10, 1];

    private static string Pictured(TempFolder scratch, string name, byte[] bytes)
    {
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(scratch.Path, "looks")).FullName, name);
        File.WriteAllBytes(file, bytes);
        return file;
    }

    [Fact]
    public async Task A_looks_pictures_are_in_the_tasks_folder_after_the_scratch_folder_goes_and_the_call_describes_them()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (tools, log, looker, _) = Make(repo, Config, Reviewer, scratch: scratch.Path);
        await using var held = tools;
        var first = Pictured(scratch, "1-1.png", Png);
        var second = Pictured(scratch, "1-2.png", Png);
        looker.Gives = _ => new LookResult(
            [new LookedPage("/plane", [first], "Title", [], null), new LookedPage("/list", [second], "Title", [], null)],
            null, "", TimeSpan.Zero, ToolProcessEnd.Completed);

        await tools.CallAsync(ToolCommands.Look, ["plans", "true", "5000", "600", "/plane", "/list"], CancellationToken.None);
        Directory.Delete(Path.Combine(scratch.Path, "looks"), recursive: true);

        var kept = Path.Combine(repo.TasksDirectory, "task-1", "looks");
        Assert.Equal(Png, File.ReadAllBytes(Path.Combine(kept, "1-1.png")));
        Assert.Equal(Png, File.ReadAllBytes(Path.Combine(kept, "1-2.png")));
        // What git reads to leave the folder, this file too, out of the repository.
        Assert.Equal("*", File.ReadAllText(Path.Combine(kept, ".gitignore")).Trim());
        Assert.Equal(
            [new LookPicture("1-1.png", "/plane", "plans", 3840, 600, true), new LookPicture("1-2.png", "/list", "plans", 3840, 600, true)],
            Assert.Single(log.OfType<ToolCallFinished>()).Pictures);
    }

    [Fact]
    public async Task A_picture_that_is_not_kept_says_why_and_neither_stops_the_others_nor_fails_the_call()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (tools, log, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = tools;
        var large = new byte[FeedbackRules.PictureLimit + 1];
        Png.CopyTo(large, 0);
        string[] files =
        [
            Path.Combine(scratch.Path, "looks", "1-1-1.png"),
            Pictured(scratch, "1-1-2.png", [0xFF, 0xD8, 0xFF, 0xE0]),
            Pictured(scratch, "1-1-3.png", large),
            Pictured(scratch, "1-1-4.png", Png),
            Pictured(scratch, "1-1-5.png", Png),
        ];
        // A folder where the fourth picture is to go, so that its copy fails once it is under way.
        var kept = Path.Combine(repo.TasksDirectory, "task-1", "looks");
        Directory.CreateDirectory(Path.Combine(kept, "1-1-4.png"));
        looker.Gives = _ => new LookResult([new LookedPage("/", files, "Title", [], null)], null, "", TimeSpan.Zero, ToolProcessEnd.Completed);

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(0, result.ExitCode);
        Assert.All(files, file => Assert.Contains($"Picture: {file}\n", result.Text, StringComparison.Ordinal));
        Assert.Collection(
            Assert.Single(log.OfType<ToolCallFinished>()).Pictures!,
            picture => Assert.Contains("could not be read", picture.NotKept, StringComparison.Ordinal),
            picture => Assert.Contains("not a PNG", picture.NotKept, StringComparison.Ordinal),
            picture => Assert.Contains("5 MB", picture.NotKept, StringComparison.Ordinal),
            picture => Assert.Contains("could not be copied", picture.NotKept, StringComparison.Ordinal),
            picture => Assert.Null(picture.NotKept));
        Assert.Equal([".gitignore", "1-1-5.png"], Directory.GetFiles(kept).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_task_keeps_200_pictures_and_the_one_taken_first_goes_first_though_its_name_sorts_later()
    {
        using var repo = new SimulatedTestRepo();
        using var scratch = new TempFolder();
        var (tools, _, looker, _) = Make(repo, Config, Author, scratch: scratch.Path);
        await using var held = tools;
        var kept = Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "task-1", "looks")).FullName;
        foreach (var call in Enumerable.Range(9, 200))
        {
            File.WriteAllBytes(Path.Combine(kept, $"{call}-1.png"), Png);
        }

        var newest = Pictured(scratch, "300-1.png", Png);
        looker.Gives = _ => new LookResult([new LookedPage("/", [newest], "Title", [], null)], null, "", TimeSpan.Zero, ToolProcessEnd.Completed);

        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(200, Directory.GetFiles(kept, "*.png").Length);
        Assert.False(File.Exists(Path.Combine(kept, "9-1.png")));
        Assert.True(File.Exists(Path.Combine(kept, "10-1.png")));
        Assert.True(File.Exists(Path.Combine(kept, "300-1.png")));
    }

    [Fact]
    public async Task A_look_is_handed_to_the_looker_with_the_worktree_and_the_scratch_folder_and_is_recorded()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, looker, worktree) = Make(repo, Config, Author);
        await using var _ = tools;

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "true", "800", "600", "/plane", "/list"], CancellationToken.None);

        var job = Assert.Single(looker.Jobs);
        Assert.Equal("serve plans {port}", job.Request.Serve);
        Assert.Equal(["/plane", "/list"], job.Request.Paths);
        Assert.Equal((800, 600, true), (job.Request.Width, job.Request.Height, job.Request.Dark));
        Assert.Equal((worktree, "scratch", TimeSpan.FromMinutes(3)), (job.WorkingDirectory, job.Folder, job.Timeout));
        var started = Assert.Single(log.OfType<ToolCallStarted>());
        Assert.Equal(ToolCommands.Look, started.Tool);
        Assert.Equal(started.Seq, job.Call);
        var finished = Assert.Single(log.OfType<ToolCallFinished>());
        Assert.Equal((started.Seq, 0, ToolCallFinished.Completed, 2000L), (finished.Call, finished.ExitCode, finished.End, finished.DurationMs));
        Assert.False(result.Refused);
        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("look took 2.0 seconds.", result.Text, StringComparison.Ordinal);
        Assert.Contains($"/plane\n  Picture: {Path.Combine("scratch", "looks", $"{started.Seq}-1.png")}\n  Title: Title", result.Text, StringComparison.Ordinal);
        Assert.Contains($"{started.Seq}-2.png", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_answer_of_a_look_says_which_size_was_used_for_one_outside_its_range()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, looker, _) = Make(repo, Config, Author);
        await using var _ = tools;

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "5000", "", "/"], CancellationToken.None);

        Assert.False(result.Refused);
        Assert.Equal(3840, Assert.Single(looker.Jobs).Request.Width);
        Assert.Contains("3840 was used", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_steps_reach_the_looker_and_each_paths_pictures_are_named_in_order_with_the_step_that_could_not_be_done()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, looker, _) = Make(repo, Config, Author);
        await using var _ = tools;
        const string Undone = "Step 2 (click): nothing is named \"Pin it\". Buttons on the page: \"Pin\".";
        looker.Gives = _ => new LookResult(
            [new LookedPage("/a", ["a-1.png", "a-2.png"], "A", [], null), new LookedPage("/b", ["b-1.png"], "B", [], null) { Undone = Undone }],
            null, "", TimeSpan.FromSeconds(1), ToolProcessEnd.Completed);
        const string Steps = """steps:[{"do":"picture"},{"do":"click","name":"Pin it"}]""";

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/a", "/b", Steps], CancellationToken.None);

        var job = Assert.Single(looker.Jobs);
        Assert.Equal(["/a", "/b"], job.Request.Paths);
        Assert.Equal([LookStep.Picture, LookStep.Click], job.Request.Steps.Select(s => s.Do));
        Assert.Equal(Steps, Assert.Single(log.OfType<ToolCallStarted>()).Select[^1]);
        Assert.Contains($"/a\n  Picture: a-1.png\n  Picture: a-2.png\n  Title: A\n/b\n  Picture: b-1.png\n  Title: B\n  {Undone}\n", result.Text, StringComparison.Ordinal);
        Assert.Equal(1, result.ExitCode);
    }

    [Fact]
    public async Task Steps_that_are_not_well_made_are_refused_and_nothing_is_started()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, looker, _) = Make(repo, Config, Author);
        await using var _ = tools;

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/", """steps:[{"do":"swipe"}]"""], CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Contains("'swipe' is not something a step does", result.Text, StringComparison.Ordinal);
        Assert.Empty(looker.Jobs);
        Assert.Empty(log.OfType<ToolCallStarted>());
    }

    [Theory]
    [InlineData("click", null, TargetRefusal.NoMatch, 0, "Step 2 (click): nothing is named \"Pin it\". Buttons on the page: \"Pin\", \"Close\", \"Send\".")]
    [InlineData("type", null, TargetRefusal.NoMatch, 0, "Step 2 (type): nothing is named \"Pin it\". Textboxes on the page: \"Words\".")]
    [InlineData("click", "link", TargetRefusal.NoMatch, 0, "Step 2 (click): nothing is named \"Pin it\". No link on the page has a name.")]
    [InlineData("click", null, TargetRefusal.SeveralMatches, 3, "Step 2 (click): 3 things are named \"Pin it\".")]
    [InlineData("hover", "button", TargetRefusal.NotInView, 1, "Step 2 (hover): \"Pin it\" is not in view.")]
    [InlineData("drag", null, TargetRefusal.Covered, 1, "Step 2 (drag): \"Pin it\" is covered by div#veil.")]
    public void A_step_whose_target_cannot_be_acted_on_is_said_with_why(string action, string? role, object refusal, int count, string said)
    {
        NamedThing[] others =
        [
            new("heading", "Pins"), new("button", "Pin"), new("textbox", "Words"), new("button", "Close"), new("button", "Send"), new("button", "Pin"),
        ];
        var refused = new TargetRefusedException(
            PageTarget.Named("Pin it", role), (TargetRefusal)refusal, count, role is null ? others : [], "div#veil");

        Assert.Equal(said, PageLooker.Said(2, new LookStep(action), refused));
    }

    [Theory]
    [InlineData(12, "The load took 12 seconds.")]
    [InlineData(10, null)]
    public void A_load_of_over_ten_seconds_is_said_to_have_been_slow(int seconds, string? said) =>
        Assert.Equal(said, PageLooker.SlowLoad(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData("click", 0, 12, "Step 3 (click) took 12 seconds.")]
    [InlineData("click", 0, 10, null)]
    [InlineData("wait", 10000, 11, null)]
    [InlineData("wait", 2000, 15, "Step 3 (wait) took 13 seconds.")]
    public void A_step_of_over_ten_seconds_beyond_what_it_asked_to_wait_is_said_to_have_been_slow(string action, int asked, int seconds, string? said) =>
        Assert.Equal(said, PageLooker.SlowStep(3, new LookStep(action) { Ms = asked }, TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(12, "The picture took 12 seconds.")]
    [InlineData(10, null)]
    public void A_picture_without_steps_of_over_ten_seconds_is_said_to_have_been_slow(int seconds, string? said) =>
        Assert.Equal(said, PageLooker.SlowPicture(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(12, "The look at focus at the end took 12 seconds.")]
    [InlineData(10, null)]
    public void A_look_at_focus_at_the_end_of_over_ten_seconds_is_said_to_have_been_slow(int seconds, string? said) =>
        Assert.Equal(said, PageLooker.SlowFocus(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void A_step_stopped_at_its_limit_is_said_to_have_had_no_answer() =>
        Assert.Equal("Step 3 (click): the page did not answer within 30 seconds.", PageLooker.Unanswered(3, new LookStep(LookStep.Click)));

    [Fact]
    public void A_picture_without_steps_stopped_at_its_limit_is_said_to_have_had_no_answer() =>
        Assert.Equal("No picture was taken: the page did not answer within 30 seconds.", PageLooker.UnansweredPicture());

    [Fact]
    public void A_focus_at_the_end_stopped_at_its_limit_is_said_to_have_had_no_answer() =>
        Assert.Equal("Focus at the end could not be told: the page did not answer within 30 seconds.", PageLooker.UnansweredFocus());

    [Theory]
    [InlineData("serve --no-build {view} {port}", true, true)]
    [InlineData("serve --no-build {view} {port}", false, false)]
    [InlineData("serve {view} {port}", true, false)]
    public async Task A_page_not_served_fails_the_call_with_what_the_command_printed_and_a_build_is_asked_for_only_where_it_serves_without_one(string serve, bool ended, bool told)
    {
        using var repo = new SimulatedTestRepo();
        var config = Config with { Tools = new ToolsConfig { Look = new LookTool { Serve = serve } } };
        var (tools, log, looker, _) = Make(repo, config, Author);
        await using var _ = tools;
        looker.Gives = _ => new LookResult([], "Not served.", "salon.exe was not found", TimeSpan.FromSeconds(1), ToolProcessEnd.Completed, ended);

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("No page was looked at: Not served.", result.Text, StringComparison.Ordinal);
        Assert.Contains("salon.exe was not found", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Read a picture's file", result.Text, StringComparison.Ordinal);
        Assert.Equal(1, Assert.Single(log.OfType<ToolCallFinished>()).ExitCode);
        Assert.Equal(told,result.Text.Contains("`build` must be called first in this worktree", StringComparison.Ordinal));
        Assert.Equal(told, Assert.Single(log.OfType<ToolCallFinished>()).Output.Contains("must be called first", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_page_with_no_picture_fails_the_call_and_what_it_wrote_to_the_console_is_given()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, looker, _) = Make(repo, Config, Author);
        await using var _ = tools;
        looker.Gives = _ => new LookResult(
            [new LookedPage("/a", ["a.png"], "A", ["TypeError: x\nat y"], null), new LookedPage("/b", [], "", [], "The page did not load: net::ERR_FAILED")],
            null, "", TimeSpan.FromSeconds(1), ToolProcessEnd.Completed);

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/a", "/b"], CancellationToken.None);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("  Error on its console: TypeError: x at y", result.Text, StringComparison.Ordinal);
        Assert.Contains("/b\n  The page did not load: net::ERR_FAILED", result.Text, StringComparison.Ordinal);
        Assert.Contains("Read a picture's file", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_look_that_timed_out_has_no_exit_code_and_is_recorded_as_timed_out()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, looker, _) = Make(repo, Config, Author);
        await using var _ = tools;
        looker.Gives = _ => new LookResult([], "It took longer than a tool call may.", "", TimeSpan.FromSeconds(180), ToolProcessEnd.TimedOut);

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Null(result.ExitCode);
        Assert.Equal(ToolCallFinished.TimedOut, Assert.Single(log.OfType<ToolCallFinished>()).End);
    }

    [Fact]
    public async Task A_look_is_refused_and_nothing_started_for_a_bad_call_no_scratch_folder_documentation_or_files_out_of_scope()
    {
        using var repo = new SimulatedTestRepo();
        var (bad, badLog, badLooker, _) = Make(repo, Config, Author);
        var (nowhere, _, nowhereLooker, _) = Make(repo, Config, Author, scratch: null);
        var (documents, _, documentsLooker, _) = Make(repo, Config, Author, commands: false);
        var (unserved, _, unservedLooker, _) = Make(repo, SimulatedTestRepo.DefaultConfig, Author);
        var (outside, _, outsideLooker, _) = Make(repo, Config, Author, outside: _ => ["docs/x.md"]);
        await using var a = bad;
        await using var b = nowhere;
        await using var c = documents;
        await using var d = unserved;
        await using var e = outside;

        var badResult = await bad.CallAsync(ToolCommands.Look, ["plans", "", "", "", "http://other.example/"], CancellationToken.None);
        var nowhereResult = await nowhere.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);
        var documentsResult = await documents.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);
        var unservedResult = await unserved.CallAsync(ToolCommands.Look, ["", "", "", "", "/"], CancellationToken.None);
        var outsideResult = await outside.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.All(new[] { badResult, nowhereResult, documentsResult, unservedResult, outsideResult }, r => Assert.True(r.Refused));
        Assert.Contains("is not a path", badResult.Text, StringComparison.Ordinal);
        Assert.Contains("nowhere to put a picture", nowhereResult.Text, StringComparison.Ordinal);
        Assert.Contains("documentation", documentsResult.Text, StringComparison.Ordinal);
        Assert.Contains("serves no page", unservedResult.Text, StringComparison.Ordinal);
        Assert.Contains("docs/x.md", outsideResult.Text, StringComparison.Ordinal);
        Assert.All(new[] { badLooker, nowhereLooker, documentsLooker, unservedLooker, outsideLooker }, l => Assert.Empty(l.Jobs));
        Assert.Equal(ToolCommands.Look, Assert.Single(badLog.OfType<ToolCallRefused>()).Tool);
        Assert.Empty(badLog.OfType<ToolCallStarted>());
    }

    [Fact]
    public async Task A_look_claims_what_the_project_says_of_the_machine_or_else_the_estimate_gives_the_looker_the_attach_and_lets_go_after()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var (tools, _, looker, _) = Make(repo, Claiming(2), Author, resources: queue);
        var (free, _, freeLooker, _) = Make(repo, Config, Author, resources: queue);
        await using var a = tools;
        await using var b = free;
        var releasedWhileLooking = -1;
        var gives = looker.Gives;
        looker.Gives = job =>
        {
            releasedWhileLooking = queue.Released;
            return gives(job);
        };

        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);
        await free.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(2, queue.Requests.Count);
        var request = queue.Requests[0];
        Assert.Equal(("task-1", "implement", 2), (request.Task, request.Step, request.Claim[ResourceNames.Processors]));
        Assert.Equal(Assert.Single(looker.Jobs).Request.Serve, request.Command);
        Assert.Equal(ClaimEstimate.Of(queue.Budget, []), queue.Requests[1].Claim);
        Assert.NotNull(Assert.Single(looker.Jobs).Started);
        Assert.Equal((0, 2), (releasedWhileLooking, queue.Released));
        Assert.NotNull(Assert.Single(freeLooker.Jobs).Started);
    }

    [Fact]
    public async Task After_a_finished_look_the_next_claims_from_what_it_took_and_its_record_says_what_that_was()
    {
        using var repo = new SimulatedTestRepo();
        using var data = new TempFolder();
        var queue = new FakeQueue { Runs = new CommandRuns(data.Path) };
        var (tools, log, looker, _) = Make(repo, Config, Author, resources: queue);
        await using var _ = tools;
        var gives = looker.Gives;
        looker.Gives = job => gives(job) with { Usage = new CommandUsage(200, 5000) };

        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);
        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        // A third of the budget of 1000 MB and 4 processors, then 200 MB and 2.5 processors with a quarter more.
        Assert.Equal(
            [(334, 2), (250, 4)],
            queue.Requests.Select(r => (r.Claim[ResourceNames.Memory], r.Claim[ResourceNames.Processors])));
        var finished = log.OfType<ToolCallFinished>().First();
        Assert.Equal((200L, 5000L), (finished.PeakMemoryMb, finished.ProcessorMs));
    }

    [Theory]
    [InlineData("not served", 0)]
    [InlineData("page not loaded", 0)]
    [InlineData("stopped", 0)]
    [InlineData("timed out", 0)]
    [InlineData("step not done", 1)]
    public async Task Only_a_look_that_showed_its_page_and_reached_its_end_is_recorded_even_where_a_step_failed(string came, int kept)
    {
        using var repo = new SimulatedTestRepo();
        using var data = new TempFolder();
        var queue = new FakeQueue { Runs = new CommandRuns(data.Path) };
        var (tools, _, looker, _) = Make(repo, Config, Author, resources: queue);
        await using var _ = tools;
        LookResult Result(ToolProcessEnd end, string? failure, params LookedPage[] pages) =>
            new(pages, failure, "", TimeSpan.FromSeconds(2), end) { Usage = new CommandUsage(200, 5000) };
        looker.Gives = _ => came switch
        {
            "not served" => Result(ToolProcessEnd.Completed, "Not served."),
            "page not loaded" => Result(ToolProcessEnd.Completed, null, new LookedPage("/", [], "", [], "The page did not load: net::ERR_FAILED")),
            "stopped" => Result(ToolProcessEnd.Stopped, "Stopped before it finished."),
            "timed out" => Result(ToolProcessEnd.TimedOut, "It took longer than a tool call may."),
            _ => Result(ToolProcessEnd.Completed, null, new LookedPage("/", [], "", [], null) { Undone = "Step 1 (click): nothing is named \"Go\"." }),
        };

        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(kept, queue.Runs.Of(repo.Root, CommandKinds.Tool(ToolCommands.Look)).Count);
    }

    [Fact]
    public async Task A_look_that_claims_more_than_the_machine_has_is_refused_and_nothing_is_started()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var (tools, log, looker, _) = Make(repo, Claiming(64), Author, resources: queue);
        await using var _ = tools;

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Empty(looker.Jobs);
        Assert.Empty(queue.Requests);
        Assert.Empty(log.OfType<ToolCallStarted>());
    }

    [Fact]
    public async Task What_the_served_page_wrote_in_the_worktree_is_noted_as_left_by_the_look()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, log, looker, worktree) = Make(repo, Config, Author);
        await using var _ = tools;
        var gives = looker.Gives;
        looker.Gives = job =>
        {
            Directory.CreateDirectory(Path.Combine(job.WorkingDirectory, "src"));
            File.WriteAllText(Path.Combine(job.WorkingDirectory, "src", "served.log"), "wrote this");
            return gives(job);
        };

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        Assert.Equal(["src/served.log"], Assert.Single(log.OfType<ToolCallFinished>()).ChangedPaths);
        Assert.Contains("It left these files changed: src/served.log", result.Text, StringComparison.Ordinal);
        var left = Assert.Single(tools.StillLeftBehind());
        Assert.Equal((ToolCommands.Look, "src/served.log"), (left.Tool, Assert.Single(left.Paths).Key));
        Assert.True(File.Exists(Path.Combine(worktree, "src", "served.log")));
    }

    [Fact]
    public async Task A_reviewer_is_warned_that_the_attempt_is_discarded_and_told_no_way_to_keep_the_file()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, looker, _) = Make(repo, Config, Reviewer);
        await using var _ = tools;
        var gives = looker.Gives;
        looker.Gives = job =>
        {
            File.WriteAllText(Path.Combine(job.WorkingDirectory, "served.log"), "wrote this");
            return gives(job);
        };

        var result = await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        var warning = result.Text.Split("\n\n")[0];
        Assert.StartsWith("WARNING: this attempt will be discarded", warning, StringComparison.Ordinal);
        Assert.Contains("served.log", warning, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', warning);
    }

    [Fact]
    public async Task A_look_is_not_a_call_that_report_can_be_asked_about()
    {
        using var repo = new SimulatedTestRepo();
        var (tools, _, _, _) = Make(repo, Config, Author);
        await using var _ = tools;
        await tools.CallAsync(ToolCommands.Look, ["plans", "", "", "", "/"], CancellationToken.None);

        var report = await tools.CallAsync(ToolCommands.Report, ["", "", "true"], CancellationToken.None);

        Assert.True(report.Refused);
        Assert.Contains("No build or test call has been made", report.Text, StringComparison.Ordinal);
    }
}
