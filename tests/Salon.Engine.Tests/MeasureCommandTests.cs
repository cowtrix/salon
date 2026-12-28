using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class MeasureCommandTests : IDisposable
{
    private static readonly DateTimeOffset Day = DateTimeOffset.Parse("2026-12-18T00:00:00Z");

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "measure-" + Guid.NewGuid().ToString("N")[..12]);

    public MeasureCommandTests() => Directory.CreateDirectory(_data);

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
    public async Task An_older_build_that_ran_after_a_newer_one_landed_is_still_grouped_by_its_recorded_build()
    {
        await Attempt("newer", "b2", Day.AddDays(2));
        await Attempt("older", "b1", Day.AddDays(4));

        var output = await Measured();

        Assert.StartsWith("All attempts: 1 attempts, 0 compressed.", First(Section(output, "Build b1"), "All attempts"));
        Assert.StartsWith("All attempts: 1 attempts, 0 compressed.", First(Section(output, "Build b2"), "All attempts"));
    }

    [Fact]
    public async Task Two_selected_builds_are_printed_apart_and_then_together_and_an_unselected_build_is_not()
    {
        await Attempt("a", "b1", Day);
        await Attempt("b", "b2", Day);
        await Attempt("c", "b2", Day);
        await Attempt("d", "b3", Day);

        var output = await Measured("--build", "b1", "--build", "b2");

        Assert.StartsWith("All attempts: 1 attempts", First(Section(output, "Build b1"), "All attempts"));
        Assert.StartsWith("All attempts: 2 attempts", First(Section(output, "Build b2"), "All attempts"));
        Assert.StartsWith("All attempts: 3 attempts", First(Section(output, "Combined: b1, b2"), "All attempts"));
        Assert.DoesNotContain("Build b3", output);
    }

    [Fact]
    public async Task A_build_no_attempt_recorded_is_said_so_and_no_figure_is_made_for_it()
    {
        await Attempt("a", "b1", Day);

        var output = await Measured("--build", "nowhere");

        Assert.Contains("No finished attempt of this build", Section(output, "Build nowhere"));
        Assert.DoesNotContain("Build b1", output);
    }

    [Fact]
    public async Task Missing_and_unidentifiable_builds_and_unfinished_attempts_are_printed_apart_and_left_out_of_every_figure()
    {
        await Attempt("fine", "b1", Day);
        await Attempt("missing", null, Day);
        await Attempt("unreadable-build", "has space", Day);
        await Attempt("unfinished", "b1", Day, finished: false);

        var output = await Measured();

        var left = Section(output, "Left out of every comparison");
        Assert.Contains("missing (no recorded build)", left);
        Assert.Contains("unreadable-build (unidentifiable build)", left);
        Assert.Contains("unfinished (build b1)", left);
        Assert.DoesNotContain("fine ", left);
        Assert.StartsWith("All attempts: 1 attempts", First(Section(output, "Build b1"), "All attempts"));
        Assert.DoesNotContain("has space", output);
    }

    [Fact]
    public async Task A_restart_of_the_first_attempt_on_another_build_is_printed_as_mixed_and_belongs_to_neither_build()
    {
        await Attempt("restarted", "b1", Day, restartedOn: "b2");

        var output = await Measured();

        Assert.Contains("restarted (mixed builds)", Section(output, "Left out of every comparison"));
        Assert.DoesNotContain("== Build", output);
    }

    [Fact]
    public async Task A_date_range_includes_its_start_and_excludes_its_end_by_the_first_attempts_start()
    {
        await Attempt("before", "b1", Day.AddSeconds(-1));
        await Attempt("on-since", "b1", Day);
        await Attempt("inside", "b1", Day.AddHours(5));
        await Attempt("on-until", "b1", Day.AddDays(1));

        var output = await Measured("--since", "2026-12-18", "--until", "2026-12-19");

        Assert.StartsWith("All attempts: 2 attempts", First(Section(output, "Build b1"), "All attempts"));
        Assert.Contains("when the task's first implement attempt started", output);
        Assert.Contains("since 2026-12-18 00:00Z (inclusive), until 2026-12-19 00:00Z (exclusive)", output);
    }

    [Fact]
    public async Task A_task_of_another_workflow_is_not_in_the_sample()
    {
        await Attempt("other", "b1", Day, workflow: "light");
        await Attempt("reviewed-one", "b1", Day);

        var output = await Measured();

        Assert.StartsWith("All attempts: 1 attempts", First(Section(output, "Build b1"), "All attempts"));
    }

    [Fact]
    public async Task Measuring_writes_nothing_to_the_archive_or_the_working_folder_and_starts_nothing()
    {
        await Attempt("a", "b1", Day);
        await Attempt("b", "b2", Day);
        var commands = new TableCommandRunner();
        var before = Left();

        var (exitCode, _) = await InProcessSalon.RunAsync(
            _repo.Root, _data, _repo.Source, salon => salon.AddSingleton<ICommandRunner>(commands), ["measure", "--since", "2026-12-01"]);

        Assert.Equal(0, exitCode);
        Assert.Equal(before, Left());
        Assert.Empty(commands.Requests);
    }

    [Theory]
    [InlineData("--since", "yesterday-ish", "'yesterday-ish'")]
    [InlineData("--until", "", "--until")]
    [InlineData("--build", "", "--build")]
    [InlineData("--since", "2026-12-19", "later")]
    [InlineData("--nope", "x", "'--nope'")]
    public async Task A_bad_flag_or_date_is_refused_by_name_with_a_failing_exit(string flag, string value, string named)
    {
        await Attempt("a", "b1", Day);

        var (exitCode, output) = await Run(value.Length == 0 ? [flag] : flag == "--since" && value == "2026-12-19" ? [flag, value, "--until", "2026-12-18"] : [flag, value]);

        Assert.NotEqual(0, exitCode);
        Assert.Contains(named, output);
        Assert.DoesNotContain("== ", output);
    }

    [Fact]
    public async Task Measuring_turns_prints_each_owner_by_its_plan_and_writes_nothing()
    {
        await Attempt("a", "b1", Day);
        var key = new RepositoryList(_data, _repo.Source).Add(_repo.Root).Key;
        var owners = PlanNoteFile.Folder(_data, key);
        Conversation(DeskRoom.Folder(_data, key), [.. Turn(1, 0, 100, begins: true)]);
        Conversation(Path.Combine(owners, "SAL-PL-1"), [.. Turn(1, 0, 100, begins: true), .. Turn(2, 2, 1000)]);
        Conversation(Path.Combine(owners, "SAL-PL-2"), [.. Turn(1, 0, 300, begins: true)]);
        Conversation(SpecialistRoom.Folder(_data, key, "Keeper"), [.. Turn(1, 0, null, begins: true)]);
        Directory.CreateDirectory(Path.Combine(owners, "SAL-PL-3"));
        File.WriteAllText(Path.Combine(owners, "SAL-PL-3", ConversationHost.LogFile), "not an event\n");
        var commands = new TableCommandRunner();
        string[] Data() =>
        [
            .. Directory.EnumerateFiles(_data, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(f => $"{f} {Convert.ToBase64String(File.ReadAllBytes(f))}"),
        ];
        var (before, dataBefore) = (Left(), Data());

        var (exitCode, output) = await InProcessSalon.RunAsync(
            _repo.Root, _data, _repo.Source, salon => salon.AddSingleton<ICommandRunner>(commands), ["measure", "--turns"]);

        Assert.True(exitCode == 0, output);
        Assert.Equal(before, Left());
        Assert.Equal(dataBefore, Data());
        Assert.Empty(commands.Requests);
        Assert.Contains("Turns after a break: 1.", Section(output, "Owner of SAL-PL-1"));
        Assert.Contains("Old session read again: 1000.", Section(output, "Owner of SAL-PL-1"));
        Assert.Contains("Turns: 1.", Section(output, "Owner of SAL-PL-2"));
        Assert.Contains("Unknown", Section(output, "Owner of SAL-PL-3"));
        Assert.Contains("the owner of SAL-PL-3", Section(output, "Left out of every figure"));
        Assert.Contains("Fresh tokens: 100.", Section(output, "Desk"));
        Assert.Contains("Fresh tokens: unknown.", Section(output, "Specialists"));
        Assert.Contains("Break over 60 minutes: 1 turns, 1 reached 80%", Section(output, "Turns by length of break: fake"));
    }

    [Fact]
    public async Task Measuring_turns_prints_the_sessions_given_up_for_age_and_the_first_call_beside_the_session_before_where_both_are_known()
    {
        var key = new RepositoryList(_data, _repo.Source).Add(_repo.Root).Key;
        var owners = PlanNoteFile.Folder(_data, key);
        var givenUp = new SessionLost { SessionId = "s1", ForAge = true, At = Day.AddHours(1) };
        Conversation(DeskRoom.Folder(_data, key), [.. Turn(1, 0, 100, begins: true), givenUp, .. Turn(2, 2, 200, begins: true, firstCall: 70)]);
        Conversation(Path.Combine(owners, "SAL-PL-1"), [.. Turn(1, 0, 100, begins: true), .. Turn(2, 2, 1000)]);

        var before = await Run(["--turns"]);
        Conversation(Path.Combine(owners, "SAL-PL-2"), [.. Turn(1, 0, 100, begins: true), .. Turn(2, 2, 1000, firstCall: 800)]);
        var after = await Run(["--turns"]);

        Assert.Contains("Sessions given up for age: 1.", Section(before.Output, "Desk"));
        Assert.Contains("Sessions given up for age: 0.", Section(before.Output, "Owner of SAL-PL-1"));
        Assert.Contains("First call's fresh tokens beside the earlier session's size: unknown.", Section(before.Output, "Turns by length of break: fake"));
        Assert.Contains("First call: 800 fresh tokens, beside 1000 of the earlier session, in 1 turns that record both.", Section(after.Output, "Turns by length of break: fake"));
    }

    [Fact]
    public async Task Measuring_turns_from_a_worktree_reads_the_conversations_of_the_listed_main_checkout()
    {
        var key = new RepositoryList(_data, _repo.Source).Add(_repo.Root).Key;
        Conversation(DeskRoom.Folder(_data, key), [.. Turn(1, 0, 100, begins: true)]);
        var repository = _repo.Source.Open(_repo.Root, new Salon.SourceControl.Signature("test", "test@localhost"));
        var worktree = Path.Combine(_data, "worktree");
        repository.AddWorkingCopy(worktree, repository.Head());

        var (exitCode, output) = await InProcessSalon.RunAsync(
            worktree, _data, _repo.Source, salon => salon.AddSingleton<ICommandRunner>(new TableCommandRunner()), ["measure", "--turns"]);

        Assert.True(exitCode == 0, output);
        Assert.Contains("Fresh tokens: 100.", Section(output, "Desk"));
    }

    [Fact]
    public async Task Measuring_turns_is_refused_with_a_build_and_in_a_repository_that_is_not_listed()
    {
        var (withBuild, buildRefusal) = await Run(["--turns", "--build", "b1"]);
        var (unlisted, listRefusal) = await Run(["--turns"]);

        Assert.NotEqual(0, withBuild);
        Assert.Contains("--build", buildRefusal);
        Assert.NotEqual(0, unlisted);
        Assert.Contains("not on this machine's list of repositories", listRefusal);
        Assert.DoesNotContain("== ", listRefusal);
    }

    [Fact]
    public async Task Measuring_attempts_takes_those_that_start_in_the_range_finds_the_attempt_before_outside_it_and_writes_nothing()
    {
        await Attempt("sent-back", "b1", Day, size: 60_000);
        SendBack("sent-back", "b2", Day.AddDays(1));
        var commands = new TableCommandRunner();
        var before = Left();

        var (exitCode, output) = await InProcessSalon.RunAsync(
            _repo.Root, _data, _repo.Source, salon => salon.AddSingleton<ICommandRunner>(commands),
            ["measure", "--attempts", "--since", "2026-12-19"]);

        Assert.True(exitCode == 0, output);
        Assert.Equal(before, Left());
        Assert.Empty(commands.Requests);
        var all = Section(output, "All builds");
        Assert.StartsWith("First attempts: 0.", First(all, "First attempts"));
        Assert.StartsWith("Repeat attempts: 1.", First(all, "Repeat attempts"));
        Assert.Contains("Builds: build b2 (1).", all);
        Assert.Contains("Repeats whose attempt before has a known session size: 1.", all);
        Assert.Contains("at 50000 tokens or over: 100% (1 of 1)", all);
        Assert.Contains("at 75000 tokens or over: 0% (0 of 1)", all);
    }

    [Fact]
    public async Task Measuring_attempts_of_named_builds_prints_each_then_both_and_prices_them_by_the_shares_given()
    {
        await Attempt("a", "b1", Day, size: 10);
        await Attempt("b", "b2", Day, size: 10);
        await Attempt("c", "b3", Day, size: 10);

        var output = await Measured("--attempts", "--build", "b1", "--build", "b2", "--output-share", "100", "--cache-read-share", "0");

        // Each attempt reports 100 fresh tokens and 1 of output.
        Assert.Contains("Cost in fresh input tokens: 200 in total, median 200 (1 attempts).", Section(output, "Build b1"));
        Assert.StartsWith("First attempts: 1.", First(Section(output, "Build b2"), "First attempts"));
        Assert.StartsWith("First attempts: 2.", First(Section(output, "Combined: b1, b2"), "First attempts"));
        Assert.DoesNotContain("Build b3", output);
    }

    [Fact]
    public async Task Measuring_attempts_prints_each_arm_apart_and_says_unknown_where_a_figure_has_nothing_behind_it()
    {
        await Attempt("tried", "b1", Day, size: StepSessions.CompressionLine);
        SendBack("tried", "b2", Day.AddHours(1));
        var log = Path.Combine(_repo.TasksDirectory, "tried", "events.jsonl");
        var events = File.ReadAllLines(log).Select(SalonJson.ParseEvent)
            .Select(e => e is StepStarted { StepId: "implement" } start ? start with { Arm = TrialArm.Kept } : e)
            .ToList();
        var last = events[^2];
        events.Insert(events.Count - 2, new LoopIteration { From = "review", BackTo = "implement", Count = 1, At = last.At, Seq = last.Seq });
        File.WriteAllLines(log, events.Select((e, i) => SalonJson.SerializeEvent(e with { Seq = i + 1 })).ToList());

        var all = Section(await Measured("--attempts"), "All builds");

        var kept = all[all.IndexOf("Kept arm: 2 attempts.", StringComparison.Ordinal)..all.IndexOf("Compressed arm: 0 attempts.", StringComparison.Ordinal)];
        Assert.Contains("Builds: build b1 (1); build b2 (1).", kept);
        Assert.Contains("Sent-back attempts: 1. With recorded usage: 0.", kept);
        Assert.Contains("Over the line of 150000 tokens: 1 of 1.", kept);
        Assert.Contains("Cost in fresh input tokens: unknown (0 attempts).", kept);
        Assert.Contains("Weighted tokens: unknown (0 attempts).", kept);
        Assert.Contains("Median minutes: unknown (0 attempts).", kept);
        Assert.Contains("Next review passed: n/a (0 of 0). Left out for no review: 1.", kept);
        Assert.Contains("Fresh arm: 0 attempts.", all);
    }

    [Theory]
    [InlineData("--turns", "--attempts", "--turns")]
    [InlineData("--output-share", "5", "--attempts")]
    [InlineData("--attempts --cache-read-share", "-1", "--cache-read-share")]
    [InlineData("--attempts --cache-write-share", "1,25", "--cache-write-share")]
    [InlineData("--attempts --cache-hour-write-share", "NaN", "--cache-hour-write-share")]
    public async Task Measuring_attempts_refuses_turns_beside_it_and_a_share_without_it_or_that_is_no_amount(string flags, string value, string named)
    {
        var (exitCode, output) = await Run([.. flags.Split(' '), value]);

        Assert.NotEqual(0, exitCode);
        Assert.Contains(named, output);
        Assert.DoesNotContain("== ", output);
    }

    /// <summary>A second attempt of a task's implement step, finished, added to its log.</summary>
    private void SendBack(string id, string build, DateTimeOffset at)
    {
        var next = _repo.Events(id).Max(e => e.Seq);
        TaskEvent[] attempt =
        [
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c", BuildVersion = build, At = at, Seq = next + 1 },
            new StepFinished { StepId = "implement", Attempt = 2, Succeeded = true, At = at, Seq = next + 2 },
        ];
        File.AppendAllLines(Path.Combine(_repo.TasksDirectory, id, "events.jsonl"), attempt.Select(SalonJson.SerializeEvent));
    }

    /// <summary>Writes a conversation's log as salon keeps it, one event on a line.</summary>
    private static void Conversation(string folder, params TaskEvent[] events)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, ConversationHost.LogFile), events.Select((e, i) => SalonJson.SerializeEvent(e with { Seq = i + 1 })));
    }

    /// <summary>One turn of a session that holds 1000 tokens; with no <paramref name="fresh"/> its usage was not recorded.</summary>
    private static List<TaskEvent> Turn(int turn, int hours, long? fresh, bool begins = false, long? firstCall = null)
    {
        var at = Day.AddHours(hours);
        List<TaskEvent> events = [new TurnStarted { Turn = turn, SessionId = "s1", Fresh = begins, Provider = "fake", At = at }];
        if (fresh is { } tokens)
        {
            events.Add(new TurnUsage { Turn = turn, InputTokens = tokens, SessionTokens = 1000, FirstCallFresh = firstCall, At = at });
        }

        events.Add(new TurnFinished { Turn = turn, Succeeded = true, At = at });
        return events;
    }

    /// <summary>
    /// A first implement attempt of a task, run to its gate and then given the build and start time the test asks.
    /// An unfinished one has its finish taken out of the log.
    /// </summary>
    private async Task Attempt(
        string id, string? build, DateTimeOffset at, string workflow = "reviewed", bool finished = true, string? restartedOn = null, long? size = null)
    {
        var work = size is { } held ? Passing with { InputTokens = 100, OutputTokens = 1, SessionTokens = held } : Passing;
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [work] } });
        await _repo.DriverWithChecks(provider).StartAsync(Templates.Load(workflow), new TaskOptions { TaskId = id });
        var events = _repo.Events(id)
            .Select(e => e switch
            {
                StepStarted { StepId: "implement" } start => start with { BuildVersion = build ?? "", At = at },
                _ => e,
            })
            .Where(e => finished || e is not StepFinished { StepId: "implement" })
            .ToList();
        if (restartedOn is not null)
        {
            events.Add(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", BuildVersion = restartedOn, At = at, Seq = events.Max(e => e.Seq) + 1 });
        }

        File.WriteAllLines(Path.Combine(_repo.TasksDirectory, id, "events.jsonl"), events.Select(SalonJson.SerializeEvent).ToList());
    }

    private async Task<string> Measured(params string[] options)
    {
        var (exitCode, output) = await Run(options);
        Assert.True(exitCode == 0, output);
        return output;
    }

    private Task<(int ExitCode, string Output)> Run(string[] options) =>
        InProcessSalon.RunAsync(_repo.Root, _data, _repo.Source, salon => salon.AddSingleton<ICommandRunner>(new TableCommandRunner()), ["measure", .. options]);

    /// <summary>The lines under a heading, up to the next.</summary>
    private static string Section(string output, string heading)
    {
        var sections = output.ReplaceLineEndings("\n").Split($"== {heading} ==\n");
        Assert.True(sections.Length == 2, $"No single section '{heading}' in:\n{output}");
        return sections[1].Split("\n== ")[0];
    }

    private static string First(string section, string label) =>
        section.Split('\n').First(l => l.StartsWith(label, StringComparison.Ordinal)).Trim();

    /// <summary>The task folders byte for byte, and what source control holds.</summary>
    private string[] Left() =>
    [
        .. Directory.EnumerateFiles(_repo.TasksDirectory, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(f => $"{f} {Convert.ToBase64String(File.ReadAllBytes(f))}"),
        _repo.Head(),
        $"{_repo.WorkingCopyCount()} working copies",
        .. _repo.SalonBranches(),
        .. _repo.Status(),
    ];
}
