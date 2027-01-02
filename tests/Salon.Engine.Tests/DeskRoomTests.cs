using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A repository, a data folder and a Desk for it, with tasks made by the engine and the fake provider.</summary>
internal sealed class DeskFixture : IDisposable
{
    public const string Key = "atlas";

    private static readonly Workflow Direct = Templates.Load("direct");

    public DeskFixture()
    {
        Repo = new SimulatedTestRepo();
        Data = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);
        Room = TestEngine.DeskRoom(Data, Key, Repo.Root, ["direct", "reviewed"], "model-a", sourceControl: Repo.Source);
        Host = TestEngine.Conversations();
    }

    public SimulatedTestRepo Repo { get; }

    public string Data { get; }

    public DeskRoom Room { get; }

    public ConversationHost Host { get; }

    public string ConversationFolder => Room.Settings.Directory;

    public ConversationState State => ConversationHost.Read(ConversationFolder);

    public IReadOnlyList<TaskEvent> Log => File.Exists(Path.Combine(ConversationFolder, ConversationHost.LogFile)) ? new EventStore(Path.Combine(ConversationFolder, ConversationHost.LogFile)).ReadAll() : [];

    public IStepTools Tools => Room.Tools(Host);

    public Task<TaskResult> Start(string id, FakeAttempt attempt, string dispatchedBy = Desk.Dispatcher, long budget = 0, string description = "do it", FakeAttempt? then = null) =>
        Repo.DriverWithChecks(new FakeProvider(then is null ? Script(attempt) : Script(attempt, then))).StartAsync(Direct, new TaskOptions
        {
            TaskId = id,
            Description = description,
            DispatchedBy = dispatchedBy,
            Budget = budget == 0 ? null : budget,
        });

    public static FakeAttempt Breaks => Passing with { Throw = "boom" };

    public async Task<string> Call(string tool, params string[] select)
    {
        var result = await Tools.CallAsync(tool, select, CancellationToken.None);
        return result.Text;
    }

    public async Task<ToolCallResult> Result(string tool, params string[] select) => await Tools.CallAsync(tool, select, CancellationToken.None);

    /// <param name="document">The steps and loops of a workflow assembled for the task, as one document, or text that is no such document.</param>
    public static string[] Propose(string name = "Fix it", string description = "Do the thing", string workflow = "direct", string? budget = "0", string why = "", string? writes = "src/fix.cs",
        string? document = null, string? builds = null, string? rewrites = null, string? stepModels = null, string? reshapes = null, string? after = null, string? rights = null, string? mends = null)
    {
        var (steps, loops) = Apart(document);
        var asked = new ProposalArguments
        {
            Name = name, Description = description, Workflow = workflow, Budget = budget, Why = why, Writes = writes,
            Steps = steps, Loops = loops, Builds = builds, Rewrites = rewrites, StepModels = stepModels, Reshapes = reshapes, After = after, Rights = rights, Mends = mends,
        };
        return [asked.ToJson()];
    }

    /// <summary>The two arguments a document is given as. What else it holds goes with the steps, as a string given for them may hold.</summary>
    private static (string? Steps, string? Loops) Apart(string? document)
    {
        try
        {
            using var parsed = JsonDocument.Parse(document ?? "");
            if (parsed.RootElement.ValueKind == JsonValueKind.Object)
            {
                var steps = parsed.RootElement.TryGetProperty("steps", out var given) ? given.GetRawText() : "[]";
                var rest = parsed.RootElement.EnumerateObject().Where(p => p.Name is not ("steps" or "loops")).Select(p => $",\"{p.Name}\":{p.Value.GetRawText()}");
                return (steps + string.Concat(rest), parsed.RootElement.TryGetProperty("loops", out var loops) ? loops.GetRawText() : null);
            }
        }
        catch (JsonException)
        {
        }

        return (document, null);
    }

    public void Dispose()
    {
        Repo.Dispose();
        if (Directory.Exists(Data))
        {
            Directory.Delete(Data, recursive: true);
        }
    }
}

public class DeskRoomReadingTests
{
    [Fact]
    public async Task The_Desk_is_told_of_a_recorded_pause_that_holds_a_task()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        new PauseFile(desk.Data).Pause(desk.Repo.Source.Open(desk.Repo.Root, new("test", "test@localhost")), PauseNode.Repository);

        var status = await desk.Call(Desk.TaskStatus, "t");

        Assert.Contains("paused: held by the repository", status);
    }

    [Fact]
    public void The_conversation_is_kept_in_the_data_folder_by_the_repositorys_key_and_the_standing_names_the_repository()
    {
        using var desk = new DeskFixture();

        Assert.Equal(Path.Combine(desk.Data, "desks", "atlas"), desk.Room.Settings.Directory);
        Assert.Equal(Path.Combine(desk.Data, "desks", "atlas"), DeskRoom.Folder(desk.Data, "atlas"));
        Assert.Equal(Path.GetFullPath(desk.Repo.Root), Path.GetFullPath(desk.Room.Settings.WorkingDirectory));
        Assert.Equal("model-a", desk.Room.Settings.Model);
        Assert.Contains("`atlas`", desk.Room.Settings.Standing);
        Assert.Contains("`direct` (writes ", desk.Room.Settings.Standing);
        Assert.Contains("`reviewed` (writes ", desk.Room.Settings.Standing);
        Assert.False(Directory.Exists(desk.Data));
    }

    [Fact]
    public async Task Tasks_are_the_repositorys_own_newest_first_with_the_key_set()
    {
        using var desk = new DeskFixture();
        Assert.Empty(desk.Room.Tasks());

        await desk.Start("a-first", Passing);
        await Task.Delay(30);
        await desk.Start("b-second", Passing, dispatchedBy: "");

        var tasks = desk.Room.Tasks();

        Assert.Equal(["b-second", "a-first"], tasks.Select(t => t.TaskId));
        Assert.All(tasks, t => Assert.Equal("atlas", t.Repository));
        Assert.Equal(["", Desk.Dispatcher], tasks.Select(t => t.DispatchedBy));
    }

    [Fact]
    public async Task A_task_whose_log_is_held_so_that_it_cannot_be_read_is_left_out_and_the_rest_are_given()
    {
        using var desk = new DeskFixture();
        await desk.Start("good", Passing);
        await desk.Start("held", Passing);
        using var hold = new FileStream(Path.Combine(desk.Repo.TasksDirectory, "held", "events.jsonl"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Equal(["good"], desk.Room.Tasks().Select(t => t.TaskId));
    }

    [Fact]
    public async Task The_workflow_of_a_task_is_read_and_of_one_that_is_not_there_is_null()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);

        Assert.Equal("direct", desk.Room.Workflow("t")!.Id);
        Assert.Null(desk.Room.Workflow("none"));
    }

    [Fact]
    public async Task The_tools_are_exactly_the_three_and_a_tool_that_builds_tests_or_names_is_not_carried_out_for_the_desk()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        var before = desk.Repo.Status();

        Assert.Equal(Desk.Tools, desk.Tools.Names);
        foreach (var tool in new[] { "build", "test", TaskNames.Tool, "start_task", "archive_task", "ask", "Write" })
        {
            var result = await desk.Result(tool, "x");
            Assert.True(result.Refused, tool);
            Assert.Equal($"Refused: There is no tool called '{tool}'.", result.Text);
        }

        Assert.Empty(desk.Log.OfType<TaskProposed>());
        Assert.Equal(before, desk.Repo.Status());
        Assert.Equal(["t"], Directory.GetDirectories(desk.Repo.TasksDirectory).Select(Path.GetFileName));

        // A very long name is cut in the refusal.
        var named = await desk.Result(new string('t', 300));
        Assert.True(named.Refused);
        Assert.Equal($"Refused: There is no tool called '{new string('t', 40)}'.", named.Text);
    }

    [Fact]
    public async Task List_tasks_says_a_task_waits_to_start_only_while_a_process_drives_it()
    {
        using var desk = new DeskFixture();
        await desk.Start("made", Passing);
        var made = Path.Combine(desk.Repo.TasksDirectory, "made");
        var queued = Path.Combine(desk.Repo.TasksDirectory, "queued");
        Directory.CreateDirectory(queued);
        File.Copy(Path.Combine(made, "workflow.json"), Path.Combine(queued, "workflow.json"));
        var at = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] log =
        [
            new TaskStarted { TaskId = "queued", WorkflowId = "direct", BaseCommit = "c0", TaskBranch = "tst/tk-9", Description = "later", Address = "TST-TK-9", Seq = 1, At = at },
            new StartQueued { Running = 3, Limit = 3, Seq = 2, At = at },
        ];
        File.WriteAllLines(Path.Combine(queued, "events.jsonl"), log.Select(SalonJson.SerializeEvent));

        string driven;
        using (TaskLock.Take(queued, "queued"))
        {
            driven = await desk.Call(Desk.ListTasks);
        }

        var undriven = await desk.Call(Desk.ListTasks);

        Assert.Contains("- `TST-TK-9` later | waiting to start", driven);
        Assert.Contains("- `TST-TK-9` later | stalled", undriven);
    }

    [Fact]
    public async Task List_tasks_says_there_are_none_and_then_gives_a_line_for_each()
    {
        using var desk = new DeskFixture();
        Assert.Equal("This repository has no tasks.", await desk.Call(Desk.ListTasks));

        await desk.Start("by-desk", Passing, description: "first");
        await desk.Start("by-human", Passing, dispatchedBy: "", description: "second");
        var lines = (await desk.Call(Desk.ListTasks)).Split('\n');

        Assert.Equal(2, lines.Length);
        Assert.Contains("- `TST-TK-1` first | waiting on the user at a gate | proposed by you", lines);
        Assert.Contains("- `TST-TK-2` second | waiting on the user at a gate", lines);
    }

    [Fact]
    public async Task Task_status_gives_one_task_trimmed_of_spaces_and_refuses_an_unknown_one_and_the_wrong_number_of_arguments()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing, description: "write it");

        var known = await desk.Result(Desk.TaskStatus, " t ");
        var unknown = await desk.Result(Desk.TaskStatus, "nope");
        var none = await desk.Result(Desk.TaskStatus);
        var two = await desk.Result(Desk.TaskStatus, "t", "implement", "x");
        var listed = await desk.Result(Desk.ListTasks, "extra");

        Assert.False(known.Refused);
        Assert.StartsWith("Task `TST-TK-1`: finished", known.Text.Replace("waiting on the user at a gate", "finished"));
        Assert.Contains("Asked:\n  write it", known.Text);
        Assert.Contains("may write", known.Text);
        Assert.Contains("Files changed so far: src/ok.txt", known.Text);
        Assert.True(unknown.Refused);
        Assert.Equal("Refused: There is no task 'nope' in this repository.", unknown.Text);
        Assert.Equal("Refused: That is not how this tool is called.", none.Text);
        Assert.Equal("Refused: That is not how this tool is called.", two.Text);
        Assert.False(listed.Refused);
    }
}

public class DeskForkTests
{
    private const string TwoOptions = """[{"label":"Split it","leadsTo":"Two tasks","costToUndo":"Low"},{"label":"Keep it whole","leadsTo":"One task","costToUndo":"Medium"}]""";
    private const string OneOption = """[{"label":"Split it","leadsTo":"Two tasks","costToUndo":"Low"}]""";

    [Fact]
    public async Task A_fork_of_one_option_or_an_elevated_option_without_a_reason_is_refused_as_a_task_authors_is()
    {
        using var desk = new DeskFixture();

        var one = await desk.Result(Questions.Choose, "Which way?", OneOption, "", "", "");
        var unexplained = await desk.Result(Questions.Choose, "Which way?", TwoOptions, "a", "", "");

        Assert.True(one.Refused);
        Assert.Equal($"Refused: {Questions.Fork("Which way?", OneOption, null, "", "").Refusal}", one.Text);
        Assert.True(unexplained.Refused);
        Assert.Equal("Refused: Say why the elevated option is elevated.", unexplained.Text);
        Assert.Empty(desk.State.Forks);
    }

    [Fact]
    public async Task A_fork_is_recorded_open_and_is_still_open_when_the_conversation_is_read_again()
    {
        using var desk = new DeskFixture();

        var result = await desk.Result(Questions.Choose, " Which way? ", TwoOptions, "B", " It is smaller ", " I would do the work ");

        Assert.False(result.Refused);
        Assert.Contains("TST-PR-1", result.Text);
        Assert.Contains("next turn", result.Text);
        var fork = Assert.Single(ConversationHost.Read(desk.Room.Settings.Directory).Forks);
        Assert.True(fork.Open);
        Assert.Equal(("TST-PR-1", "Which way?", "b", "It is smaller", "I would do the work"), (fork.Put.Id, fork.Put.Fork, fork.Put.Elevated, fork.Put.Why, fork.Put.Stake));
        Assert.Equal(["Split it", "Keep it whole"], fork.Put.Options.Select(o => o.Label));
        Assert.Empty(desk.State.Proposals);
    }

    [Fact]
    public async Task A_fork_and_a_proposal_are_not_given_the_same_address()
    {
        using var desk = new DeskFixture();

        await desk.Call(Questions.Choose, "Which way?", TwoOptions, "", "", "");
        var proposed = await desk.Result(Desk.ProposeTask, DeskFixture.Propose());

        Assert.Contains("TST-PR-2", proposed.Text);
    }
}

public class DeskWithdrawalTests
{
    [Fact]
    public async Task An_open_proposal_is_withdrawn_and_nothing_else_changes()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());
        var branches = desk.Repo.SalonBranches();
        var status = desk.Repo.StatusBesidesCatalogue();

        var result = await desk.Result(Desk.WithdrawProposal, " TST-PR-1 ");

        Assert.False(result.Refused);
        var proposal = Assert.Single(desk.State.Proposals);
        Assert.Equal((true, false, null), (proposal.Withdrawn, proposal.Open, proposal.Decided));
        Assert.Equal(branches, desk.Repo.SalonBranches());
        Assert.Equal(status, desk.Repo.StatusBesidesCatalogue());
    }

    [Fact]
    public async Task A_withdrawal_survives_a_reload_of_the_log()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());
        await desk.Call(Desk.WithdrawProposal, "TST-PR-1");

        var reloaded = ConversationHost.Read(desk.Room.Settings.Directory);

        Assert.True(Assert.Single(reloaded.Proposals).Withdrawn);
    }

    [Fact]
    public async Task A_proposal_that_is_decided_withdrawn_or_unknown_is_refused_with_a_reason()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("One"));
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("Two"));
        desk.Host.Record(desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = false });
        await desk.Call(Desk.WithdrawProposal, "TST-PR-2");
        // Compared as written: two reads of one list are not equal as records.
        var before = System.Text.Json.JsonSerializer.Serialize(desk.State.Proposals);

        var decided = await desk.Result(Desk.WithdrawProposal, "TST-PR-1");
        var again = await desk.Result(Desk.WithdrawProposal, "TST-PR-2");
        var unknown = await desk.Result(Desk.WithdrawProposal, "TST-PR-9");

        Assert.Equal(("Refused: TST-PR-1 was turned down by the user, and a decided one is not withdrawn.", true), (decided.Text, decided.Refused));
        Assert.Equal(("Refused: TST-PR-2 was withdrawn already.", true), (again.Text, again.Refused));
        Assert.True(unknown.Refused);
        Assert.Contains("no proposal TST-PR-9", unknown.Text);
        Assert.Equal(before, System.Text.Json.JsonSerializer.Serialize(desk.State.Proposals));
    }

    [Fact]
    public async Task A_proposal_whose_task_is_starting_is_not_withdrawn_and_is_again_once_the_start_is_given_up()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());
        Assert.True(ProposalAnswers.ClaimOpen(desk.Host, desk.Room.Settings, "TST-PR-1"));

        var refused = await desk.Result(Desk.WithdrawProposal, "TST-PR-1");

        Assert.True(refused.Refused);
        Assert.Contains("being approved", refused.Text);
        var proposal = Assert.Single(desk.State.Proposals);
        Assert.Equal((true, false), (proposal.Open, proposal.Withdrawn));

        ProposalAnswers.Release(desk.Host, desk.Room.Settings, "TST-PR-1");
        var taken = await desk.Result(Desk.WithdrawProposal, "TST-PR-1");

        Assert.False(taken.Refused);
        Assert.True(Assert.Single(desk.State.Proposals).Withdrawn);
    }

    [Fact]
    public async Task A_withdrawn_proposal_is_not_claimed_by_an_approval()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());
        await desk.Call(Desk.WithdrawProposal, "TST-PR-1");

        Assert.False(ProposalAnswers.ClaimOpen(desk.Host, desk.Room.Settings, "TST-PR-1"));
    }

    [Fact]
    public async Task A_waiting_proposal_is_claimed_and_released_and_a_started_or_dropped_one_is_not()
    {
        using var desk = new DeskFixture();
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("One"));
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("Two"));
        desk.Host.Record(desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = true, Waiting = true });
        desk.Host.Record(desk.Room.Settings, new ProposalDecided { Id = "TST-PR-2", Approved = true, Waiting = true });

        Assert.True(ProposalAnswers.ClaimWaiting(desk.Host, desk.Room.Settings, "TST-PR-1"));
        Assert.True(desk.State.Proposals[0].Claimed);
        ProposalAnswers.Release(desk.Host, desk.Room.Settings, "TST-PR-1");
        Assert.False(desk.State.Proposals[0].Claimed);

        desk.Host.Record(desk.Room.Settings, new WaitingProposalStarted { Id = "TST-PR-1", TaskId = "TST-TK-1" });
        desk.Host.Record(desk.Room.Settings, new ProposalDropped { Id = "TST-PR-2" });

        Assert.False(ProposalAnswers.ClaimWaiting(desk.Host, desk.Room.Settings, "TST-PR-1"));
        Assert.False(ProposalAnswers.ClaimWaiting(desk.Host, desk.Room.Settings, "TST-PR-2"));
    }

    [Fact]
    public async Task A_proposal_another_checkouts_desk_put_is_not_withdrawn()
    {
        using var desk = new DeskFixture();
        Directory.CreateDirectory(desk.Room.Settings.Directory);
        var log = new EventStore(Path.Combine(desk.Room.Settings.Directory, ConversationHost.LogFile));
        TaskEvent[] turn =
        [
            new TurnStarted { Turn = 1, SessionId = "s", Quoting = "another" },
            new TaskProposed { Id = "TST-PR-7", Name = "Theirs", Description = "d", Workflow = "direct" },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in turn)
        {
            log.Append(e with { Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        var result = await desk.Result(Desk.WithdrawProposal, "TST-PR-7");

        Assert.True(result.Refused);
        Assert.True(Assert.Single(desk.State.Proposals).Open);
    }
}

public class DeskProposalTests
{
    [Fact]
    public async Task A_proposal_is_put_in_the_conversation_under_the_next_proposal_address_and_starts_nothing()
    {
        using var desk = new DeskFixture();
        await desk.Start("existing", Passing);
        var tasksBefore = Directory.GetDirectories(desk.Repo.TasksDirectory).Select(Path.GetFileName).ToArray();
        var branches = desk.Repo.SalonBranches();
        var worktrees = desk.Repo.WorkingCopyCount();
        var status = desk.Repo.StatusBesidesCatalogue();

        var first = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(" Fix it ", " Do the thing\nin full ", " direct ", " 5000 ", " nothing is near it ", " src/fix.cs "));
        var second = await desk.Result(Desk.ProposeTask, DeskFixture.Propose("Second"));

        Assert.False(first.Refused);
        Assert.Contains("TST-PR-1", first.Text);
        Assert.Contains("TST-PR-2", second.Text);
        var proposals = desk.State.Proposals;
        Assert.Equal(["TST-PR-1", "TST-PR-2"], proposals.Select(p => p.Asked.Id));
        Assert.Equal(("Fix it", "Do the thing\nin full", "direct", 5000L, "alongside", "nothing is near it"),
            (proposals[0].Asked.Name, proposals[0].Asked.Description, proposals[0].Asked.Workflow, proposals[0].Asked.Budget, proposals[0].Asked.Where, proposals[0].Asked.Why));
        Assert.All(proposals, p => Assert.True(p.Open));
        Assert.Equal(tasksBefore, Directory.GetDirectories(desk.Repo.TasksDirectory).Select(Path.GetFileName));
        Assert.Equal(branches, desk.Repo.SalonBranches());
        Assert.Equal(worktrees, desk.Repo.WorkingCopyCount());
        Assert.Equal(status, desk.Repo.StatusBesidesCatalogue());
    }

    [Fact]
    public async Task A_proposal_recorded_with_a_P_id_or_a_task_address_stays_and_the_next_one_is_given_a_proposal_address()
    {
        using var desk = new DeskFixture();
        desk.Host.Record(desk.Room.Settings, new TaskProposed { Id = "P1", Name = "Old", Description = "d", Workflow = "direct" });
        desk.Host.Record(desk.Room.Settings, new TaskProposed { Id = "TST-TK-9", Name = "Older", Description = "d", Workflow = "direct" });

        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());

        Assert.Equal(["P1", "TST-TK-9", "TST-PR-1"], desk.State.Proposals.Select(p => p.Asked.Id));
    }

    [Fact]
    public async Task A_proposals_address_is_not_given_again_where_the_catalogue_is_lost()
    {
        using var desk = new DeskFixture();
        desk.Host.Record(desk.Room.Settings, new TaskProposed { Id = "TST-PR-7", Name = "Lost", Description = "d", Workflow = "direct" });

        await desk.Call(Desk.ProposeTask, DeskFixture.Propose());

        Assert.Equal("TST-PR-8", desk.State.Proposals[^1].Asked.Id);
    }

    [Theory]
    [InlineData(false, "Put to the user as proposal TST-PR-8.")]
    [InlineData(true, "Refused: Proposal TST-PR-7, which waits on the user or on other work, builds TST-PL-3b.")]
    public async Task Only_a_proposal_that_can_be_answered_here_holds_its_steps_back_and_no_address_is_given_twice(bool ours, string result)
    {
        using var desk = new DeskFixture();
        desk.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        desk.Repo.Commit("A plan");
        // Put in a session told of a passage, so it is for the checkout that was told.
        var checkout = ours ? GateSources.CheckoutOf(desk.Repo.Root) : "another";
        Directory.CreateDirectory(desk.Room.Settings.Directory);
        var log = new EventStore(Path.Combine(desk.Room.Settings.Directory, ConversationHost.LogFile));
        TaskEvent[] turn =
        [
            new TurnStarted { Turn = 1, SessionId = "s", Quoting = checkout },
            new TaskProposed { Id = "TST-PR-7", Name = "Kept", Description = "d", Workflow = "direct", Builds = ["TST-PL-3b"] },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in turn)
        {
            log.Append(e with { Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        var proposed = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(builds: "TST-PL-3b"));

        Assert.StartsWith(result, proposed.Text);
    }

    [Fact]
    public async Task A_task_started_after_proposals_were_made_takes_the_next_task_number()
    {
        using var desk = new DeskFixture();
        var first = await desk.Start("first", Passing);
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("One"));
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose("Two"));
        desk.Host.Record(desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = false });

        var second = await desk.Start("second", Passing);

        Assert.Equal("TST-TK-1", Assert.IsType<TaskStarted>(desk.Repo.Events(first.TaskId)[0]).Address);
        Assert.Equal("TST-TK-2", Assert.IsType<TaskStarted>(desk.Repo.Events(second.TaskId)[0]).Address);
    }

    public static TheoryData<string[], string> Refusals() => new()
    {
        { DeskFixture.Propose(description: ""), "Say what the task is to do." },
        { DeskFixture.Propose(description: " \n\t "), "Say what the task is to do." },
        { DeskFixture.Propose(name: ""), "Give the task a name" },
        { DeskFixture.Propose(name: "   "), "Give the task a name" },
        { DeskFixture.Propose(name: new string('n', 41)), "Give the task a name" },
        { DeskFixture.Propose(name: "two\nlines"), "Give the task a name" },
        { DeskFixture.Propose(name: "tab\there"), "Give the task a name" },
        { DeskFixture.Propose(name: "nul\0"), "Give the task a name" },
        { DeskFixture.Propose(workflow: "nope"), "'nope' is not a workflow of this repository. There are: direct, reviewed." },
        { DeskFixture.Propose(workflow: ""), "is not a workflow" },
        { DeskFixture.Propose(workflow: "Direct"), "is not a workflow" },
        { DeskFixture.Propose(budget: "abc"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "-1"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "+5"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "1.5"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "1,000"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "1e3"), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: ""), "A budget is a whole number of weighted tokens" },
        { DeskFixture.Propose(budget: "99999999999999999999"), "A budget is a whole number of weighted tokens" },
        { ["only", "three", "args"], "That is not how this tool is called." },
        { [], "That is not how this tool is called." },
        { DeskFixture.Propose(document: "seven"), "Give a workflow's name or steps of your own, not both." },
        { DeskFixture.Propose(workflow: "", document: "{}"), "No workflow can be assembled here" },
        { ["""{"name":"Fix it","description":"Do the thing","workflow":"direct","budget":"0","writes":"src/fix.cs","sandwich":"x"}"""], "That is not how this tool is called." },
        { [.. DeskFixture.Propose(), "seven"], "That is not how this tool is called." },
        { DeskFixture.Propose(rewrites: "TST-PL-9"), "A plan is rewritten by a task of the `plan` workflow, and this one runs `direct`." },
        { DeskFixture.Propose(builds: "TST-PL-9a"), "There is not one document of plan TST-PL-9 in docs/salon/plans as committed." },
        { DeskFixture.Propose(builds: "nothing"), "'nothing' is not a step of a plan." },
    };

    [Fact]
    public async Task A_proposal_may_name_steps_of_a_plan_that_is_not_approved_which_its_task_builds()
    {
        using var desk = new DeskFixture();
        desk.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        desk.Repo.Commit("A plan");

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(builds: " tst-pl-3b "));
        var ticked = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(builds: "TST-PL-3a"));

        Assert.StartsWith("Put to the user as proposal TST-PR-1.", result.Text);
        Assert.Equal(["TST-PL-3b"], Assert.Single(desk.State.Proposals).Asked.Builds);
        Assert.Contains("TST-PL-3a is done already.", ticked.Text);

        var twice = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(builds: "TST-PL-3b"));
        Assert.Equal("Refused: Proposal TST-PR-1, which waits on the user or on other work, builds TST-PL-3b.", twice.Text);
        Assert.Single(desk.State.Proposals);
    }

    /// <summary>Puts events in a session told of this checkout's passage, so they are for the checkout that was told.</summary>
    private static void InSession(DeskFixture desk, string checkout, params TaskEvent[] events)
    {
        Directory.CreateDirectory(desk.Room.Settings.Directory);
        var log = new EventStore(Path.Combine(desk.Room.Settings.Directory, ConversationHost.LogFile));
        TaskEvent[] turn = [new TurnStarted { Turn = 1, SessionId = "s", Quoting = checkout }, .. events, new TurnFinished { Turn = 1, Succeeded = true }];
        foreach (var e in turn)
        {
            log.Append(e with { Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }
    }

    private static string[] Awaiting(string after, string builds = "") => DeskFixture.Propose(builds: builds, after: after);

    /// <summary>TST-TK-1 is merged, TST-TK-2 declined and TST-TK-3 waits at its gate.</summary>
    private static async Task<DeskFixture> WithTasks()
    {
        var desk = new DeskFixture();
        var driver = desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await desk.Start("merged", Passing);
        await desk.Start("declined", Passing);
        await desk.Start("running", Passing);
        await driver.DecideAsync("merged", approve: true);
        await driver.DecideAsync("declined", approve: false);
        InSession(desk, GateSources.CheckoutOf(desk.Repo.Root),
            new TaskProposed { Id = "TST-PR-5", Name = "Turned down", Description = "d", Workflow = "direct" },
            new ProposalDecided { Id = "TST-PR-5", Approved = false });
        InSession(desk, "another", new TaskProposed { Id = "TST-PR-6", Name = "Theirs", Description = "d", Workflow = "direct" });
        return desk;
    }

    [Theory]
    [InlineData("nonsense", "", "'nonsense' cannot be waited on")]
    [InlineData("TST-PL-9", "", "TST-PL-9. ")]
    [InlineData("TST-TK-9", "", "cannot wait on TST-TK-9. No task TST-TK-9 is found")]
    [InlineData("TST-PR-9", "", "cannot wait on TST-PR-9. No proposal TST-PR-9 is found")]
    [InlineData("TST-TK-1", "", "cannot wait on TST-TK-1: it is done already")]
    [InlineData("TST-TK-2", "", "cannot wait on TST-TK-2: it ended without being merged")]
    [InlineData("TST-PR-5", "", "cannot wait on TST-PR-5: it ended without being merged. TST-PR-5 was declined")]
    [InlineData("TST-PR-6", "", "cannot wait on TST-PR-6: it is a proposal of another checkout's Desk")]
    [InlineData("TST-PL-3b", "TST-PL-3b", "cannot wait on TST-PL-3b: it builds TST-PL-3b itself")]
    public async Task A_proposal_that_cannot_wait_on_what_it_names_is_refused_with_the_address_and_why_and_no_address_is_given(string after, string builds, string why)
    {
        using var desk = await WithTasks();
        desk.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        desk.Repo.Commit("A plan");
        var catalogue = File.ReadAllText(Path.Combine(desk.Repo.Root, Catalogue.RelativePath));

        var result = await desk.Result(Desk.ProposeTask, Awaiting(after, builds));

        Assert.True(result.Refused);
        Assert.Contains(why, result.Text);
        Assert.DoesNotContain(desk.State.Proposals, p => p.Asked.Id == "TST-PR-1");
        Assert.Equal(catalogue, File.ReadAllText(Path.Combine(desk.Repo.Root, Catalogue.RelativePath)));
    }

    [Fact]
    public async Task A_proposal_may_wait_on_work_that_is_not_done_and_says_what_it_waits_on_once_approved()
    {
        using var desk = await WithTasks();
        InSession(desk, GateSources.CheckoutOf(desk.Repo.Root), new TaskProposed { Id = "TST-PR-7", Name = "Ours", Description = "d", Workflow = "direct" });

        var result = await desk.Result(Desk.ProposeTask, Awaiting(" tst-tk-3, TST-PR-7,,TST-TK-3 "));

        Assert.False(result.Refused);
        Assert.Contains("Once approved, it waits on TST-TK-3, TST-PR-7", result.Text);
        Assert.Equal(["TST-TK-3", "TST-PR-7"], desk.State.Proposals.Single(p => p.Asked.Name == "Fix it").Asked.After);
    }

    [Fact]
    public async Task A_step_that_a_waiting_proposal_builds_is_refused_to_another_proposal()
    {
        using var desk = new DeskFixture();
        desk.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        desk.Repo.Commit("A plan");
        InSession(desk, GateSources.CheckoutOf(desk.Repo.Root),
            new TaskProposed { Id = "TST-PR-7", Name = "Kept", Description = "d", Workflow = "direct", Builds = ["TST-PL-3b"], After = ["TST-TK-3"] },
            new ProposalDecided { Id = "TST-PR-7", Approved = true, Waiting = true });

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(builds: "TST-PL-3b"));

        Assert.Equal("Refused: Proposal TST-PR-7, which waits on the user or on other work, builds TST-PL-3b.", result.Text);
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task A_proposal_that_is_not_in_order_is_refused_and_nothing_is_appended_but_the_call(string[] arguments, string why)
    {
        using var desk = new DeskFixture();
        await desk.Start("existing", Passing);
        var catalogue = File.ReadAllText(Path.Combine(desk.Repo.Root, Catalogue.RelativePath));

        var result = await desk.Result(Desk.ProposeTask, arguments);

        Assert.True(result.Refused);
        Assert.StartsWith("Refused: ", result.Text);
        Assert.Contains(why, result.Text);
        Assert.Empty(desk.State.Proposals);
        Assert.Equal(["TurnToolCall"], desk.Log.Select(e => e.GetType().Name));
        Assert.Equal(catalogue, File.ReadAllText(Path.Combine(desk.Repo.Root, Catalogue.RelativePath)));
    }

    [Fact]
    public async Task A_tasks_changes_are_given_as_a_diff_or_one_file_of_its_last_commit_whole()
    {
        using var desk = new DeskFixture();
        await desk.Start("existing", Passing);

        var diff = await desk.Result(Desk.TaskChanges, "existing");
        var file = await desk.Result(Desk.TaskChanges, " existing ", " src\\ok.txt ");
        var other = await desk.Result(Desk.TaskChanges, "existing", "src/nope.txt");
        var option = await desk.Result(Desk.TaskChanges, "existing", "--help");
        var above = await desk.Result(Desk.TaskChanges, "existing", "../" + Path.GetFileName(desk.Repo.Root) + "/src/ok.txt");
        var folder = await desk.Result(Desk.TaskChanges, "existing", "src");
        var absolute = await desk.Result(Desk.TaskChanges, "existing", Path.Combine(desk.Repo.Root, "src", "ok.txt"));
        var top = await desk.Result(Desk.TaskChanges, "existing", ":(top)src/ok.txt");
        var glob = await desk.Result(Desk.TaskChanges, "existing", "src/*.txt");
        var huge = await desk.Result(Desk.TaskChanges, "existing", new string('p', 40_000));
        var lines = await desk.Result(Desk.TaskChanges, "existing", "a\nb");
        var untouched = await desk.Result(Desk.TaskChanges, "existing", SalonConfig.RelativePath);
        var missing = await desk.Result(Desk.TaskChanges, "nope");
        var wrong = await desk.Result(Desk.TaskChanges, "existing", "src/ok.txt", "more");

        Assert.False(diff.Refused, diff.Text);
        Assert.Contains("src/ok.txt", diff.Text);
        Assert.Contains("+pass", diff.Text);
        Assert.False(file.Refused, file.Text);
        Assert.Equal("pass", file.Text.Trim());
        // Where several refusals could be given, the words kept tell which one was.
        Assert.StartsWith("Refused: 'src/nope.txt' is not a file", other.Text);
        Assert.All(new[] { other, option, above, folder, absolute, top, glob, huge, lines }, r => Assert.True(r.Refused, r.Text));
        Assert.Contains("too long", huge.Text);
        Assert.DoesNotContain('\n', lines.Text);
        Assert.Equal(desk.Repo.Root is { } root && File.Exists(Path.Combine(root, SalonConfig.RelativePath)), !untouched.Refused);
        Assert.Contains("no task 'nope'", missing.Text);
        Assert.Contains("how this tool is called", wrong.Text);
    }

    [Fact]
    public async Task A_status_of_one_step_gives_its_attempts_and_a_step_the_task_lacks_is_refused()
    {
        using var desk = new DeskFixture();
        await desk.Start("existing", Passing);

        var step = await desk.Result(Desk.TaskStatus, "existing", " implement ");
        var none = await desk.Result(Desk.TaskStatus, "existing", "nope");

        Assert.False(step.Refused, step.Text);
        Assert.StartsWith("Step `implement` (Author) of task `", step.Text);
        Assert.Contains("`: Passed, 1 attempt(s).\n\nAttempt 1: passed\n", step.Text);
        Assert.Contains("no step 'nope'", none.Text);
        Assert.Contains("implement, ", none.Text);
        Assert.Contains("how this tool is called", (await desk.Result(Desk.TaskStatus, "existing", "implement", "more")).Text);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData(" 12 ", 12)]
    [InlineData("9223372036854775807", long.MaxValue)]
    public async Task A_budget_is_a_whole_number_of_tokens_with_nothing_but_digits(string budget, long tokens)
    {
        using var desk = new DeskFixture();

        await desk.Call(Desk.ProposeTask, DeskFixture.Propose(budget: budget));

        Assert.Equal(tokens, Assert.Single(desk.State.Proposals).Asked.Budget);
    }

    [Fact]
    public async Task A_name_of_forty_characters_is_taken_and_the_next_id_follows_the_ones_made_even_after_a_refusal()
    {
        using var desk = new DeskFixture();

        await desk.Call(Desk.ProposeTask, DeskFixture.Propose(name: new string('n', 40)));
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose(name: ""));
        var third = await desk.Call(Desk.ProposeTask, DeskFixture.Propose());

        Assert.Contains("proposal TST-PR-2", third);
        Assert.Equal(["TST-PR-1", "TST-PR-2"],desk.State.Proposals.Select(p => p.Asked.Id));
    }

    [Fact]
    public async Task Every_call_even_a_refused_one_is_recorded_as_a_tool_call_with_the_open_turns_number_cut_to_size()
    {
        using var desk = new DeskFixture();

        await desk.Call(Desk.ListTasks);
        await desk.Call(Desk.ProposeTask, DeskFixture.Propose(workflow: "nope", description: new string('d', 600)));
        await desk.Call("build");

        var calls = desk.Log.OfType<TurnToolCall>().ToList();
        Assert.Equal([Desk.ListTasks, Desk.ProposeTask, "build"], calls.Select(c => c.Name));
        Assert.All(calls, c => Assert.Equal(0, c.Turn));
        Assert.Equal("", calls[0].Input);
        Assert.Equal(500, calls[1].Input.Length);
        Assert.StartsWith("Fix it | " + new string('d', 20), calls[1].Input);
        Assert.Equal([1, 2, 3], desk.Log.Select(e => (int)e.Seq));
    }

    [Fact]
    public async Task A_call_made_in_a_turn_carries_that_turns_number_and_a_new_line_in_a_value_is_flattened()
    {
        using var desk = new DeskFixture();
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = sessions.Path,
            Replies =
            [
                new FakeReply { When = "one", ToolCalls = [new FakeToolCall { Tool = Desk.ListTasks }, new FakeToolCall { Tool = Desk.TaskStatus, Select = ["x\ny"] }] },
                new FakeReply { When = "two", ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [.. DeskFixture.Propose(name: "Turn two")] }] },
            ],
        });
        var host = TestEngine.Conversations(provider);

        host.Say(desk.Room.Settings, ConversationState.Human, "one");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));
        host.Say(desk.Room.Settings, ConversationState.Human, "two");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));

        var calls = desk.Log.OfType<TurnToolCall>().ToList();
        Assert.Equal([(Desk.ListTasks, 1), (Desk.TaskStatus, 1), (Desk.ProposeTask, 2)], calls.Select(c => (c.Name, c.Turn)));
        Assert.Equal("x y", calls[1].Input);
        Assert.Equal("Turn two", Assert.Single(desk.State.Proposals).Asked.Name);
        Assert.Contains(desk.State.Lines, l => l.From == ConversationState.Agent && l.Text.Contains("There is no task 'x y'", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_desk_that_hands_over_begins_its_next_turn_in_a_new_session_told_the_note_and_a_step_agent_is_refused_the_tool()
    {
        using var desk = new DeskFixture();
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = sessions.Path,
            Replies =
            [
                new FakeReply { When = "kumquat" },
                new FakeReply { When = "zyzzyva", ToolCalls = [new FakeToolCall { Tool = Desk.HandOver, Select = [" the user wants small tasks\n"] }] },
            ],
        });
        var host = TestEngine.Conversations(provider);

        host.Say(desk.Room.Settings, ConversationState.Human, "zyzzyva");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));
        var handed = desk.State;
        host.Say(desk.Room.Settings, ConversationState.Human, "kumquat");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));
        Assert.Contains("## What you kept", provider.Turns[1].Message);
        Assert.Contains("the user wants small tasks", provider.Turns[1].Message);
        Assert.True(provider.Turns[1].First);

        var over = Assert.Single(desk.Log.OfType<HandedOver>());
        Assert.Equal((1, "the user wants small tasks"), (over.Turn, over.Note));
        Assert.Null(handed.SessionId);
        Assert.Equal("the user wants small tasks", handed.Handover);
        var started = desk.Log.OfType<TurnStarted>().ToList();
        Assert.Equal([true, true], started.Select(s => s.Fresh));
        Assert.NotEqual(started[0].SessionId, started[1].SessionId);
        Assert.Contains(desk.State.Lines, l => l.From == ConversationState.Agent && l.Text.Contains("Kept. This session ends when this turn does", StringComparison.Ordinal));

        using var repo = new SimulatedTestRepo();
        var attempt = Passing with { ToolCalls = [new FakeToolCall { Tool = Desk.HandOver, Select = ["a note"] }] };
        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Assert.Contains(repo.Events(result.TaskId).OfType<AgentOutput>(), o => o.Text.Contains("There is no tool called 'hand_over'", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_note_that_is_empty_or_too_long_or_given_outside_a_turn_is_refused_and_one_of_the_longest_length_is_kept()
    {
        using var desk = new DeskFixture();
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = sessions.Path,
            Replies =
            [
                new FakeReply { When = "kumquat", ToolCalls = [new FakeToolCall { Tool = Desk.HandOver, Select = [new string('n', Desk.HandoverLimit)] }] },
                new FakeReply
                {
                    When = "zyzzyva",
                    ToolCalls =
                    [
                        new FakeToolCall { Tool = Desk.HandOver, Select = ["  "] },
                        new FakeToolCall { Tool = Desk.HandOver, Select = [new string('n', Desk.HandoverLimit + 1)] },
                        new FakeToolCall { Tool = Desk.HandOver },
                    ],
                },
            ],
        });
        var host = TestEngine.Conversations(provider);

        var outside = await desk.Result(Desk.HandOver, "a note");
        Assert.Equal("Refused: No turn is under way.", outside.Text);

        host.Say(desk.Room.Settings, ConversationState.Human, "zyzzyva");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));

        var said = desk.State.Lines.Where(l => l.From == ConversationState.Agent).Select(l => l.Text).ToList();
        Assert.Contains(said, t => t.Contains("Refused: Say what the next session is to be told.", StringComparison.Ordinal));
        Assert.Contains(said, t => t.Contains($"Refused: That is {Desk.HandoverLimit + 1} characters, and a note may be at most {Desk.HandoverLimit}.", StringComparison.Ordinal));
        Assert.Contains(said, t => t.Contains("Refused: That is not how this tool is called.", StringComparison.Ordinal));
        Assert.Empty(desk.Log.OfType<HandedOver>());
        Assert.NotNull(desk.State.SessionId);

        host.Say(desk.Room.Settings, ConversationState.Human, "kumquat");
        await host.RunTurnAsync(desk.Room.Settings, desk.Room.Tools(host));

        Assert.Equal(Desk.HandoverLimit, desk.State.Handover!.Length);
    }

    [Fact]
    public void The_desk_is_told_its_sessions_size_as_an_aside_once_it_is_large_for_the_repositorys_compressAt()
    {
        using var desk = new DeskFixture();
        var aside = desk.Room.Settings.Aside!;
        var at = ConversationState.Initial with { SessionTokens = 80_000 };

        Assert.Null(aside(ConversationState.Initial));
        Assert.Null(aside(at));
        Assert.Contains("about 250,000 tokens", aside(ConversationState.Initial with { SessionTokens = 250_000 }));
        Assert.NotNull(TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["direct"], "model-a", desk.Repo.Source, new SalonConfig { CompressAt = 150_000 }).Settings.Aside!(at));
    }

    [Fact]
    public async Task A_step_agent_cannot_use_the_desks_tools_they_are_refused_as_unknown_and_propose_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var attempt = Passing with
        {
            ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [.. DeskFixture.Propose()] }, new FakeToolCall { Tool = Desk.ListTasks }],
        };

        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });

        var said = repo.Events(result.TaskId).OfType<AgentOutput>().Select(o => o.Text).ToList();
        Assert.Contains(said, t => t.Contains("propose_task said:") && t.Contains("There is no tool called 'propose_task'"));
        Assert.Contains(said, t => t.Contains("list_tasks said:") && t.Contains("There is no tool called 'list_tasks'"));
    }
}

public class DeskReportingTests
{
    [Fact]
    public async Task Nothing_is_told_while_a_task_runs_or_waits_at_its_gate()
    {
        using var desk = new DeskFixture();
        await desk.Start("at-gate", Passing);

        desk.Room.ReportTasks(desk.Host);

        Assert.Empty(desk.Log);
        Assert.False(Directory.Exists(desk.ConversationFolder));
    }

    [Fact]
    public async Task An_approved_task_is_told_once_as_one_salon_line_and_one_report_however_often_it_is_called()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing, description: "write it");
        await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("t", approve: true);

        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(TestEngine.Conversations());

        var state = desk.State;
        var told = Assert.Single(state.Lines);
        Assert.Equal(ConversationState.Salon, told.From);
        Assert.StartsWith(Desk.Report(desk.Room.Tasks().Single()) + " It has ", told.Text);
        Assert.StartsWith("Task `TST-TK-1`: approved, and merged into `main`. It changed src/ok.txt. How many weighted tokens it used is unknown. It has 1 friction item, which `task_status` gives.", told.Text);
        Assert.Equal([("t", "approved, and merged into `main`")], state.Reported.Select(r => (r.TaskId, r.Standing)));
        Assert.Equal(["TaskReported", "Said"], desk.Log.Select(e => e.GetType().Name));
    }

    [Fact]
    public async Task A_task_declined_at_its_gate_is_told_as_declined()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("t", approve: false, "no");

        desk.Room.ReportTasks(desk.Host);

        Assert.Equal([("t", "declined")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
        Assert.StartsWith("Task `TST-TK-1`: declined.", Assert.Single(desk.State.Lines).Text);
    }

    [Fact]
    public async Task A_task_an_earlier_build_told_as_rejected_is_not_told_again()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("t", approve: false, "no");
        desk.Host.Record(desk.Room.Settings, new TaskReported { TaskId = "t", Standing = "rejected", Attempts = Desk.Attempts(desk.Room.Tasks().Single()) });

        desk.Room.ReportTasks(desk.Host);

        Assert.Empty(desk.State.Lines);
    }

    [Fact]
    public async Task A_task_that_escalates_is_told_and_when_it_is_given_up_it_is_told_again_as_given_up()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", DeskFixture.Breaks);

        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);
        Assert.Equal([("t", "escalated")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
        var line = Assert.Single(desk.State.Lines).Text;
        Assert.StartsWith("Task `TST-TK-1`: escalated. It stopped at step `implement`, which gave as its reason: \"", line);

        await desk.Repo.DriverWithChecks(new FakeProvider(Script(DeskFixture.Breaks))).GiveUpAsync("t");
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);

        Assert.Equal(2, desk.State.Lines.Count);
        Assert.StartsWith("Task `TST-TK-1`: declined by the user after escalating.", desk.State.Lines[1].Text);
        Assert.Equal(2, desk.State.Reported.Count);
    }

    [Fact]
    public async Task A_task_that_stops_for_budget_is_told_with_what_it_used()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing with { InputTokens = 60, OutputTokens = 40 }, budget: 50);

        desk.Room.ReportTasks(desk.Host);

        Assert.Equal([("t", "stopped for budget")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
        var line = Assert.Single(desk.State.Lines).Text;
        Assert.StartsWith("Task `TST-TK-1`: stopped for budget.", line);
        Assert.EndsWith("It used 100 weighted tokens. It has 2 friction items, which `task_status` gives.", line);
    }

    [Fact]
    public async Task A_task_that_escalates_is_retried_and_is_then_approved_is_told_for_each_of_the_two()
    {
        using var desk = new DeskFixture();
        var driver = desk.Repo.DriverWithChecks(new FakeProvider(Script(DeskFixture.Breaks, Passing)));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", DispatchedBy = Desk.Dispatcher });
        desk.Room.ReportTasks(desk.Host);
        Assert.Equal([("t", "escalated")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));

        await driver.RetryAsync("t");
        desk.Room.ReportTasks(desk.Host);
        Assert.Single(desk.State.Reported);

        await driver.DecideAsync("t", approve: true);
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);

        Assert.Equal(["approved, and merged into `main`", "escalated"], desk.State.Reported.Select(r => r.Standing).Order());
        Assert.Equal(2, desk.State.Lines.Count);
        Assert.StartsWith("Task `TST-TK-1`: approved, and merged into `main`.", desk.State.Lines[1].Text);
    }

    [Fact]
    public async Task A_task_the_human_started_is_never_told_whatever_became_of_it()
    {
        using var desk = new DeskFixture();
        await desk.Start("mine", Passing, dispatchedBy: "");
        await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("mine", approve: true);
        await desk.Start("also-mine", DeskFixture.Breaks, dispatchedBy: "");

        desk.Room.ReportTasks(desk.Host);

        Assert.Empty(desk.Log);
    }

    [Fact]
    public async Task Every_task_that_broke_is_told_each_in_its_own_line_and_no_turn_is_given()
    {
        using var desk = new DeskFixture();
        await desk.Start("one", DeskFixture.Breaks);
        await desk.Start("two", Passing);
        await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("two", approve: true);
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript { Sessions = sessions.Path });
        var host = TestEngine.Conversations(provider);

        desk.Room.ReportTasks(host);

        Assert.Equal(2, desk.State.Reported.Count);
        Assert.Equal(["Task `TST-TK-1`", "Task `TST-TK-2`"], desk.State.Lines.Select(l => l.Text[..15]).Order());
        Assert.Empty(provider.Turns);
        Assert.Null(desk.State.OpenTurn);
        Assert.Equal(2, desk.State.Pending.Count());
    }
}

public class DeskMessageReportTests
{
    private const string Findings = """[{ "kind": "to fix", "title": "The total is wrong", "detail": "It rounds down." }]""";

    private static void Write(DeskFixture desk, params TaskEvent[] events)
    {
        Directory.CreateDirectory(desk.ConversationFolder);
        var store = new EventStore(Path.Combine(desk.ConversationFolder, ConversationHost.LogFile));
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UtcNow });
        }
    }

    private static void Turn(DeskFixture desk, params TaskEvent[] events) =>
        Write(
            desk,
            [
                new Said { From = ConversationState.Human, Text = "how is it?" },
                new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true },
                .. events,
            ]);

    [Fact]
    public async Task A_report_the_desk_sends_is_kept_with_the_last_message_of_its_turn()
    {
        using var desk = new DeskFixture();
        Turn(desk, new Said { From = ConversationState.Agent, Text = "first" });

        var result = await desk.Result(AgentReports.Tool, Findings, "needs you");
        Write(desk, new Said { From = ConversationState.Agent, Text = "second" });

        Assert.False(result.Refused);
        Assert.Equal(["first", "second"], desk.State.Lines.Where(l => l.From == ConversationState.Agent).Select(l => l.Text));
        var report = Assert.IsType<MessageReport>(desk.State.Lines.Single(l => l.Text == "second").Report);
        Assert.Equal(ReportVerdict.NeedsYou, report.Verdict);
        Assert.Equal("The total is wrong", Assert.Single(report.Findings).Title);
        Assert.Null(desk.State.Lines.Single(l => l.Text == "first").Report);
    }

    [Fact]
    public async Task A_report_with_no_verdict_or_outside_a_turn_is_refused_and_keeps_nothing()
    {
        using var desk = new DeskFixture();

        var outside = await desk.Result(AgentReports.Tool, Findings, "done");
        Turn(desk, new Said { From = ConversationState.Agent, Text = "first" });
        var unjudged = await desk.Result(AgentReports.Tool, Findings);

        Assert.True(outside.Refused);
        Assert.True(unjudged.Refused);
        Assert.Empty(desk.Log.OfType<MessageReported>());
    }

    [Fact]
    public async Task A_report_of_the_desks_that_gives_pictures_to_show_is_refused_and_keeps_nothing()
    {
        using var desk = new DeskFixture();
        Turn(desk, new Said { From = ConversationState.Agent, Text = "first" });

        var result = await desk.Result(AgentReports.Tool, Findings, "done", "", """[{ "path": "1-1.png", "caption": "A page." }]""");

        Assert.True(result.Refused);
        Assert.Contains("A conversation has no `look`", result.Text, StringComparison.Ordinal);
        Assert.Empty(desk.Log.OfType<MessageReported>());
    }
}

public class DispatchedByEngineTests
{
    [Fact]
    public async Task A_task_started_with_a_dispatcher_records_it_and_one_without_records_none()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var byDesk = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "a", DispatchedBy = Desk.Dispatcher });
        var byHuman = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "b" });

        Assert.Equal("desk", Assert.IsType<TaskStarted>(repo.Events(byDesk.TaskId)[0]).DispatchedBy);
        Assert.Equal("", Assert.IsType<TaskStarted>(repo.Events(byHuman.TaskId)[0]).DispatchedBy);
        Assert.Equal("desk", TaskView.Build("a", Templates.Load("direct"), repo.Events("a")).DispatchedBy);
    }
}

public sealed class ConversationHostSmallFixTests : IDisposable
{
    private readonly string _relative = "salon-rel-" + Guid.NewGuid().ToString("N")[..10];

    public void Dispose()
    {
        if (Directory.Exists(_relative))
        {
            Directory.Delete(_relative, recursive: true);
        }
    }

    [Fact]
    public async Task The_provider_is_given_a_full_path_as_home_even_when_the_settings_folder_is_relative()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider);
        var settings = new ConversationSettings(_relative, Path.GetTempPath(), "m", "standing");
        host.Say(settings, ConversationState.Human, "hi");

        await host.RunTurnAsync(settings);

        var home = provider.Turns.Single().HomeDirectory;
        Assert.True(Path.IsPathFullyQualified(home), home);
        Assert.Equal(Path.GetFullPath(_relative), home);
    }

    [Fact]
    public void A_tool_call_proposal_decision_and_report_may_be_recorded_and_what_the_conversation_writes_itself_may_not()
    {
        var host = TestEngine.Conversations();
        var settings = new ConversationSettings(Path.Combine(Path.GetTempPath(), "salon-tests", "rec-" + Guid.NewGuid().ToString("N")[..10]), Path.GetTempPath(), "m", "s");
        try
        {
            host.Record(settings, new TurnToolCall { Turn = 1, Name = "list_tasks" });
            host.Record(settings, new TaskReported { TaskId = "t", Standing = "approved" });

            Assert.Single(ConversationHost.Read(settings.Directory).Reported);
            Assert.Equal(2, new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile)).ReadAll().Count);
            Assert.Throws<ArgumentException>(() => host.Record(settings, new Said { From = ConversationState.Human, Text = "x" }));
            Assert.Throws<ArgumentException>(() => host.Record(settings, new TurnStarted { Turn = 1, SessionId = "s" }));
            Assert.Throws<ArgumentException>(() => host.Record(settings, new TurnFinished { Turn = 1, Succeeded = true }));
            Assert.Throws<ArgumentException>(() => host.Record(settings, new TurnUsage { Turn = 1 }));
            Assert.Throws<ArgumentException>(() => host.Record(settings, new TurnCompressed { Turn = 1 }));
            Assert.Throws<ArgumentException>(() => host.Record(settings, new SessionLost { SessionId = "s" }));
            Assert.Equal(2, new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile)).ReadAll().Count);
        }
        finally
        {
            Directory.Delete(settings.Directory, recursive: true);
        }
    }

    [Fact]
    public async Task A_host_with_no_provider_records_and_says_but_will_not_give_a_turn()
    {
        var host = TestEngine.Conversations();
        var settings = new ConversationSettings(Path.Combine(Path.GetTempPath(), "salon-tests", "np-" + Guid.NewGuid().ToString("N")[..10]), Path.GetTempPath(), "m", "s");
        try
        {
            host.Say(settings, ConversationState.Human, "hi");

            var thrown = await Assert.ThrowsAsync<SalonSetupException>(() => host.RunTurnAsync(settings));

            Assert.Equal(SetupError.ConfigInvalid, thrown.Error);
            Assert.Contains("cannot hold a conversation", thrown.Message);
            Assert.Single(ConversationHost.Read(settings.Directory).Lines);
        }
        finally
        {
            Directory.Delete(settings.Directory, recursive: true);
        }
    }
}

public class DeskAssembledProposalTests : IDisposable
{
    private static readonly SalonConfig Config = DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>
        {
            ["code"] = new() { Paths = ["src/**", "tests/**"] },
            ["docs"] = new() { Paths = ["notes/**"] },
        },
        Rights = new RightsConfig { Search = new SearchConfig { Provider = "tavily" }, WebRead = new WebReadConfig { Hosts = ["docs.example.com"] } },
    };

    private const string AddedSearch = """{"implement":[{"name":"search"}]}""";

    private const string PlanDocuments = "docs/salon/plans/**";

    private const string Steps = """
        [
          { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
          { "id": "approve", "step": "approve" }
        ]
        """;

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "deska-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly ConversationHost _host = TestEngine.Conversations();

    private DeskRoom Room => TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct", "reviewed"], "model-a", _repo.Source, Config);

    private Task<ToolCallResult> Propose(string workflow, string document) =>
        Room.Tools(_host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: workflow, document: document), CancellationToken.None);

    private IReadOnlyList<Proposal> Proposals => ConversationHost.Read(Room.Settings.Directory).Proposals;

    [Fact]
    public async Task The_Desk_can_choose_two_providers_for_one_plan_without_rebuilding_the_workflow()
    {
        var config = SalonJson.ParseConfig("""
            {
              "prefix": "TST", "provider": "one",
              "models": { "ordinary": "usual", "fable": "reviewer" },
              "providers": { "two": { "models": { "astra": { "id": "planner", "weight": 4 } } } },
              "roleModels": { "plan": "ordinary", "review-plan": "fable" }
            }
            """) with
        { Registered = Config.Registered };
        var room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["plan"], "usual", _repo.Source, config);
        var result = await room.Tools(_host).CallAsync(Desk.ProposeTask,
            DeskFixture.Propose(workflow: "plan", writes: PlanDocuments, stepModels: """{"plan":"two/astra","review":"one/fable"}"""), CancellationToken.None);

        Assert.False(result.Refused, result.Text);
        var named = Assert.Single(Proposals).Asked.Named!;
        Assert.Equal(Plans.Workflow, named.Id);
        Assert.Equal(new ModelChoice("two/astra", "two", "planner", 4), named.FindStep("plan")!.Assignment);
        Assert.Equal("reviewer", named.FindStep("review")!.Assignment!.Id);
        Assert.Contains(Plans.CheckName, named.FindStep("check")!.Checks);
        Assert.Equal(StepKind.HumanGate, named.Steps[^1].Kind);
    }

    [Theory]
    [InlineData("""{"check":"strong"}""")]
    [InlineData("""{"missing":"strong"}""")]
    [InlineData("""{"implement":"missing"}""")]
    [InlineData("""{"review":"strong"}""")]
    [InlineData("""{"review":"cheap","review":"strong"}""")]
    public async Task A_bad_step_choice_creates_no_proposal(string choices)
    {
        var result = await Room.Tools(_host).CallAsync(Desk.ProposeTask,
            DeskFixture.Propose(stepModels: choices), CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Empty(Proposals);
    }

    private Task<ToolCallResult> ProposeRights(DeskRoom room, string workflow, string rights, string steps = "") =>
        room.Tools(_host).CallAsync(Desk.ProposeTask,
            DeskFixture.Propose(workflow: workflow, writes: workflow == "plan" ? PlanDocuments : "src/fix.cs", document: steps, rights: rights), CancellationToken.None);

    [Fact]
    public async Task Rights_added_to_a_named_workflow_are_shown_on_its_copy_which_keeps_its_id()
    {
        var room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["plan"], "model-a", _repo.Source, Config);

        var result = await ProposeRights(room, "plan", """{"plan":[{"name":"search"},{"name":"web-read","hosts":["docs.example.com"]}]}""");

        Assert.False(result.Refused, result.Text);
        var named = Assert.Single(Proposals).Asked.Named!;
        Assert.Equal(Plans.Workflow, named.Id);
        Assert.Equal([Rights.Search, Rights.WebRead], named.FindStep("plan")!.Rights!.Select(r => r.Name));
    }

    [Theory]
    [InlineData("""{"implement":[{"name":"push"}]}""", "does not offer")]
    [InlineData("""{"implement":[{"name":"web-read","hosts":["other.example.com"]}]}""", "'other.example.com'")]
    [InlineData("""{"approve":[{"name":"search"}]}""", "Only an author may")]
    [InlineData("""{"missing":[{"name":"search"}]}""", "no step 'missing'")]
    [InlineData("""[{"name":"search"}]""", "Give rights as")]
    [InlineData("""{"implement":[{"name":"search"}],"implement":[]}""", "Give rights as")]
    [InlineData("""{"implement":null}""", "Give rights as")]
    [InlineData("""{"implement":[null]}""", "Give rights as")]
    [InlineData("""{"implement":[{}]}""", "Give rights as")]
    [InlineData("""{"implement":[{"name":null}]}""", "Give rights as")]
    [InlineData("""{"implement":[{"name":"web-read","any":false,"host":["docs.example.com"]}]}""", "Give rights as")]
    public async Task Rights_that_cannot_be_added_create_no_proposal(string rights, string why)
    {
        var result = await ProposeRights(Room, "direct", rights);

        Assert.True(result.Refused);
        Assert.Contains(why, result.Text);
        Assert.Empty(Proposals);
    }

    [Fact]
    public async Task A_right_the_workflow_already_grants_cannot_be_added_again()
    {
        var flow = Templates.Load("direct");
        var folder = Directory.CreateDirectory(Path.Combine(_repo.Root, "docs", "salon", "workflows")).FullName;
        File.WriteAllText(Path.Combine(folder, "mine.json"), SalonJson.Serialize(
            flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [new StepRight { Name = Rights.Search }] } : s)] }));
        var room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["mine.json"], "model-a", _repo.Source, Config);

        var result = await ProposeRights(room, "mine.json", AddedSearch);

        Assert.True(result.Refused);
        Assert.Contains("more than once", result.Text);
        Assert.Empty(Proposals);
    }

    [Fact]
    public async Task Rights_are_refused_beside_assembled_steps_and_where_the_configuration_was_not_read()
    {
        var assembled = await ProposeRights(Room, "", AddedSearch, $$"""{ "steps": {{Steps}} }""");
        var unread = await ProposeRights(TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", _repo.Source), "direct", AddedSearch);

        Assert.True(assembled.Refused);
        Assert.Contains("named workflow only", assembled.Text);
        Assert.True(unread.Refused);
        Assert.Contains("configuration", unread.Text);
        Assert.Empty(Proposals);
    }

    [Fact]
    public async Task Steps_given_in_place_of_a_name_are_assembled_and_kept_with_the_proposal()
    {
        var result = await Propose("", $$"""{ "steps": {{Steps}}, "loops": [ { "from": "check", "backTo": "implement", "limit": 3 } ] }""");

        Assert.False(result.Refused, result.Text);
        Assert.Contains("proposal TST-PR-1", result.Text);
        var asked = Assert.Single(Proposals).Asked;
        Assert.Equal("assembled", asked.Workflow);
        Assert.Equal("assembled", asked.Assembled!.Id);
        Assert.Equal(["implement", "check", "review", "approve"], asked.Assembled.Steps.Select(s => s.Id));
        Assert.Equal((string[])["src/**", "tests/**"], asked.Assembled.Steps[0].WriteScope);
        Assert.Equal((string[])["build", "test"], asked.Assembled.Steps[1].Checks);
        Assert.Equal(new Loop("check", "implement", 3), Assert.Single(asked.Assembled.Loops));
        Assert.Empty(Validator.Validate(asked.Assembled, Policy.ProtectedPaths(Config)));
    }

    [Fact]
    public async Task Two_authors_may_each_reach_one_of_the_entries()
    {
        const string two = """
            { "steps": [
              { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
              { "id": "write", "step": "implement", "model": "strong", "territories": ["docs"] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement", "write"] },
              { "id": "approve", "step": "approve" }
            ] }
            """;

        var result = await Room.Tools(_host).CallAsync(Desk.ProposeTask,
            DeskFixture.Propose(workflow: "", writes: "src/a.cs\nnotes/b.md", document: two), CancellationToken.None);

        Assert.False(result.Refused, result.Text);
        Assert.Equal(["src/a.cs", "notes/b.md"], Assert.Single(Proposals).Asked.Writes);
    }

    [Fact]
    public async Task A_refused_entry_is_told_with_the_territory_that_reaches_it()
    {
        var result = await Room.Tools(_host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(writes: "notes/b.md"), CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Contains("territory 'docs' (wholly)", result.Text);
    }

    [Fact]
    public async Task What_the_document_calls_itself_is_not_its_id()
    {
        var closed = await Propose("", $$"""{ "steps": {{Steps}}, "id": "direct", "loops": [] }""");
        Assert.Equal("assembled", ConversationHost.Read(Room.Settings.Directory).Proposals[^1].Asked.Assembled!.Id);
        Assert.False(closed.Refused, closed.Text);

        var result = await Propose("", $$"""{ "id": "reviewed", "steps": {{Steps}} }""");

        Assert.False(result.Refused, result.Text);
        Assert.Equal(("assembled", "assembled"), (Proposals[1].Asked.Workflow, Proposals[1].Asked.Assembled!.Id));
    }

    [Fact]
    public async Task A_workflow_named_carries_no_assembled_one_and_blank_steps_are_no_steps()
    {
        var result = await Propose("direct", "  ");

        Assert.False(result.Refused, result.Text);
        Assert.Equal("direct", Proposals[0].Asked.Workflow);
        Assert.Null(Proposals[0].Asked.Assembled);
    }

    public static TheoryData<string, string, string> Refusals() => new()
    {
        { "direct", $$"""{ "steps": {{Steps}} }""", "Refused: Give a workflow's name or steps of your own, not both." },
        { "assembled", $$"""{ "steps": {{Steps}} }""", "not both" },
        { "", "not json", "That workflow cannot be run:\n- The workflow could not be read" },
        { "", """{ "steps": {} }""", "The workflow could not be read" },
        { "", "{\"steps\":\"\\ud800\",\"loops\":[]}", "That workflow cannot be run:" },
        { "", "{\"steps\":[{\"id\":\"a\\ud800\",\"step\":\"approve\"}]}", "That workflow cannot be run:" },
        { "", """{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": [null] }, { "id": "approve", "step": "approve" } ] }""", "That workflow cannot be run:" },
        { "", "{\"steps\":" + new string('[', 200) + new string(']', 200) + "}", "That workflow cannot be run:" },
        { "", """{ "steps": [] }""", "That workflow cannot be run:" },
        { "", """{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "approve", "step": "approve" } ] }""", "- Author step 'implement' changes files but no later Verify step verifies it." },
        { "", """{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": ["elsewhere"] }, { "id": "approve", "step": "approve" } ] }""", "names the territory 'elsewhere', which the repository does not have. It has: code, docs." },
        { "", """{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "writeScope": ["**"] }, { "id": "approve", "step": "approve" } ] }""", "implement" },
        { "", """{ "steps": [ { "id": "implement", "kind": "Author", "role": "Do as you like.", "model": "strong" }, { "id": "approve", "step": "approve" } ] }""", "implement" },
        { "", $$"""{ "steps": {{Steps}}, "loops": [ { "from": "check", "backTo": "implement", "limit": 6 } ] }""", "The highest is 5." },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task What_cannot_be_assembled_is_refused_with_the_reasons_and_nothing_is_proposed(string workflow, string document, string expected)
    {
        var result = await Propose(workflow, document);

        Assert.True(result.Refused);
        Assert.Contains(expected, result.Text);
        Assert.Empty(Proposals);
    }

    [Fact]
    public async Task The_workflow_named_assembled_is_not_one_that_can_be_asked_for_by_name()
    {
        var result = await Room.Tools(_host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: "assembled"), CancellationToken.None);

        Assert.True(result.Refused);
        Assert.Contains("'assembled' is not a workflow of this repository", result.Text);
    }

    [Fact]
    public void The_standing_of_a_room_given_territories_tells_the_parts() =>
        Assert.Contains("`code` (`src/**`, `tests/**`), `docs` (`notes/**`)", Room.Settings.Standing);

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }
}
