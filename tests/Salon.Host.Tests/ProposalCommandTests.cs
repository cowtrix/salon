using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>A Desk's proposal seen and answered from a terminal.</summary>
public sealed class ProposalCommandTests : IDisposable
{
    private const string Id = "TST-PR-1";

    private readonly SimulatedDesk _world = new();
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model-a", "");

    private void Record(params TaskEvent[] events)
    {
        Directory.CreateDirectory(_world.Folder);
        foreach (var e in events)
        {
            _host.Record(Desk, e);
        }
    }

    private static TaskProposed Proposed(string id = Id, params string[] after) =>
        new() { Id = id, Name = $"Fix {id}", Description = "d", Workflow = "reviewed", After = after.Length > 0 ? after : null };

    private static ProposalDecided Waits(string id = Id) => new() { Id = id, Approved = true, Waiting = true, TaskId = null };

    private Proposal Only => Assert.Single(_world.State.Proposals);

    [Fact]
    public async Task Status_lists_open_and_held_proposals_as_waiting_on_you_and_one_that_only_waits_as_under_way()
    {
        Record(
            Proposed("TST-PR-1"),
            Proposed("TST-PR-2", "TST-TK-9"), Waits("TST-PR-2"),
            Proposed("TST-PR-3", "TST-TK-9"), Waits("TST-PR-3"), new ProposalHeld { Id = "TST-PR-3", Awaited = "TST-TK-9", Why = "It was declined." });

        var (exit, output) = await _world.RunAsync("status");

        Assert.Equal(Program.Ok, exit);
        var underWay = output.IndexOf("Under way:", StringComparison.Ordinal);
        var waiting = output[output.IndexOf("Waiting on you:", StringComparison.Ordinal)..underWay];
        Assert.Contains("TST-PR-1  Fix TST-PR-1: Waiting on you", waiting);
        Assert.Contains("TST-PR-3  Fix TST-PR-3: Held: It was declined.", waiting);
        Assert.DoesNotContain("TST-PR-2", waiting);
        Assert.Contains("TST-PR-2  Fix TST-PR-2: Waiting on TST-TK-9", output[underWay..]);
    }

    [Fact]
    public async Task Status_of_a_proposal_shows_its_steps_models_rights_what_it_reshapes_and_what_it_waits_on()
    {
        Record(Proposed(after: "TST-TK-9") with
        {
            Workflow = "assembled",
            Assembled = new Workflow
            {
                Id = "assembled",
                Steps =
                [
                    new Step
                    {
                        Id = "write",
                        Kind = StepKind.Author,
                        Assignment = new ModelChoice("m", "fake", "model-a", 2, "high"),
                        WriteScope = ["src/**"],
                        Rights = [new StepRight { Name = "web-read", Any = true }],
                    },
                ],
                Loops = [],
            },
            Budget = 5000,
            Builds = ["TST-PL-1a"],
            Reshapes = ["TST-PL-2"],
            Why = "Because.",
            Description = "The whole brief.",
        });

        var (exit, output) = await _world.RunAsync("status", Id);

        Assert.Equal(Program.Ok, exit);
        foreach (var said in new[]
        {
            "TST-PR-1  Fix TST-PR-1: Waiting on you", "Workflow: assembled", "write: ", "fake / model-a ×2 high", "writes src/**", "Rights of write: web-read: any host",
            "Approving grants unrestricted web access.", "Budget: 5,000 tokens", "Builds: TST-PL-1a", "Reshapes: TST-PL-2", "After: TST-TK-9", "Why here: Because.", "The whole brief.",
        })
        {
            Assert.Contains(said, output);
        }
    }

    [Fact]
    public async Task An_approval_that_waits_is_recorded_by_this_process_with_the_changed_text()
    {
        Record(Proposed(after: "TST-TK-9") with { Budget = 5000 });

        var (exit, output) = await _world.RunAsync("decide", Id, "approve", "--description-file", _world.Outside("changed.md", "changed"));

        Assert.Equal(Program.Ok, exit);
        Assert.True(Only.Waiting);
        Assert.Equal("changed", Only.Decided!.Description);
        Assert.Contains("Budget: 5,000 tokens", output);
        Assert.Contains("waits on TST-TK-9", output);
        Assert.Contains("only once a server runs", output);
    }

    [Fact]
    public async Task A_refusal_and_a_dropped_wait_reach_the_log()
    {
        Record(Proposed("TST-PR-1"), Proposed("TST-PR-2", "TST-TK-9"), Waits("TST-PR-2"));

        Assert.Equal(Program.Ok, (await _world.RunAsync("decide", "TST-PR-1", "decline", "--reason", "Not now")).ExitCode);
        Assert.Equal(Program.Ok, (await _world.RunAsync("decide", "TST-PR-2", "drop-wait", "--wait")).ExitCode);

        var proposals = _world.State.Proposals;
        Assert.False(proposals[0].Decided!.Approved);
        Assert.Equal("Not now", proposals[0].Decided!.Note);
        Assert.True(proposals[1].Dropped);
    }

    // The start hands over to the stand-in program, so a process is started.
    [Trait("Tier", "process")]
    [Theory]
    [InlineData("approve", false)]
    [InlineData("start-now", true)]
    public async Task An_answer_that_starts_a_task_records_it_and_prints_what_was_started(string answer, bool waits)
    {
        using var standIn = new StandIn();
        standIn.Says($"{TaskLauncher.DrivingPrefix}t1\n");
        Record(Proposed() with { Budget = 5000, Builds = ["TST-PL-1a"], Reshapes = ["TST-PL-2"] });
        if (waits)
        {
            Record(Waits());
        }

        var (exit, output) = await InProcessSalon.RunAsync(_world.Repo.Root, _world.Home, _world.Repo.Source,
            salon => salon.AddSingleton(new OtherSalon(standIn.FileName, standIn.Leading)), ["decide", Id, answer]);

        Assert.Equal(Program.Ok, exit);
        Assert.Equal([TaskLauncher.Detached, "task"], Assert.Single(standIn.Launches).Arguments.Take(2));
        if (waits)
        {
            var record = Assert.Single(_world.Log.OfType<WaitingProposalStarted>());
            Assert.Equal(("t1", true), (record.TaskId, record.Anyway));
        }
        else
        {
            Assert.Equal("t1", Only.Decided!.TaskId);
        }

        foreach (var said in new[] { "TST-PR-1  Fix TST-PR-1", "Task: t1", "Workflow: reviewed", "Budget: 5,000 tokens", "Builds: TST-PL-1a", "Reshapes: TST-PL-2" })
        {
            Assert.Contains(said, output);
        }
    }

    // The program the task would be started with is not there, so the start is reached and fails.
    [Theory]
    [InlineData("approve", false)]
    [InlineData("start-now", true)]
    public async Task A_start_that_fails_is_refused_and_leaves_the_proposal_to_be_answered(string answer, bool waits)
    {
        Record(Proposed());
        if (waits)
        {
            Record(Waits());
        }

        var (exit, _) = await _world.RunAsync("decide", Id, answer);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal(waits, Only.Waiting);
        Assert.Equal(!waits, Only.Open);
        Assert.False(Only.Claimed);
    }

    [Theory]
    [InlineData("withdrawn", "approve", "was withdrawn by the Desk")]
    [InlineData("declined", "approve", "was turned down already")]
    [InlineData("started", "decline", "was approved already. It is task t1")]
    [InlineData("dropped", "start-now", "was dropped")]
    [InlineData("claimed", "approve", "task is starting")]
    [InlineData("claimed", "decline", "task is starting")]
    public async Task A_proposal_that_takes_no_answer_is_refused_saying_why_and_nothing_is_recorded(string how, string answer, string said)
    {
        Record(Proposed());
        switch (how)
        {
            case "withdrawn":
                Record(new ProposalWithdrawn { Id = Id });
                break;
            case "declined":
                Record(new ProposalDecided { Id = Id, Approved = false, TaskId = null });
                break;
            case "started":
                Record(new ProposalDecided { Id = Id, Approved = true, TaskId = "t1" });
                break;
            case "dropped":
                Record(Waits(), new ProposalDropped { Id = Id });
                break;
            default:
                Assert.True(ProposalAnswers.Claim(_host, Desk, Id));
                break;
        }

        var before = _world.Log.Count;

        var (exit, output) = await _world.RunAsync("decide", Id, answer);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains(said, output);
        Assert.Equal(before, _world.Log.Count);
    }

    [Fact]
    public void An_approval_cannot_claim_a_proposal_another_process_has_since_approved_to_wait()
    {
        Record(Proposed(after: "TST-TK-9"), Waits());

        Assert.False(ProposalAnswers.ClaimOpen(_host, Desk, Id));
    }

    [Fact]
    public async Task A_fork_is_left_to_the_page()
    {
        Record(new ForkPut
        {
            Id = Id,
            Fork = "Which way?",
            Options = [new ForkOption("a", "Split it", "Two tasks", "Low"), new ForkOption("b", "Keep it whole", "One task", "Medium")],
        });
        var before = _world.Log.Count;

        var (exit, output) = await _world.RunAsync("decide", Id, "approve");
        var (_, shown) = await _world.RunAsync("status", Id);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("a question, which is answered on the page", output);
        Assert.Contains("a question, which is answered on the page", shown);
        Assert.Equal(before, _world.Log.Count);
    }

    [Fact]
    public async Task Another_checkouts_proposal_is_neither_shown_nor_answered()
    {
        // Put in a session that was told of another checkout's passage.
        Directory.CreateDirectory(_world.Folder);
        var store = new EventStore(Path.Combine(_world.Folder, ConversationHost.LogFile));
        TaskEvent[] events =
        [
            new TurnStarted { Turn = 1, SessionId = "s", Quoting = "another-checkout" },
            Proposed() with { Name = "Secret" },
            new TurnFinished { Turn = 1, Succeeded = true },
        ];
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        var (_, overview) = await _world.RunAsync("status");
        var (shownExit, shown) = await _world.RunAsync("status", Id);
        var (exit, output) = await _world.RunAsync("decide", Id, "decline");

        Assert.DoesNotContain("Secret", overview + shown + output);
        Assert.Equal(Program.SetupFailed, shownExit);
        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("That is not a proposal that waits on you. A Specialist's proposal is answered on the page.", output);
        Assert.Null(Only.Decided);
    }

    [Fact]
    public async Task An_empty_description_file_approves_nothing()
    {
        Record(Proposed(after: "TST-TK-9"));

        var (exit, _) = await _world.RunAsync("decide", Id, "approve", "--description-file", _world.Outside("empty.md", " \n"));

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Null(Only.Decided);
    }

    [Fact]
    public async Task An_agent_in_a_step_may_not_answer()
    {
        Record(Proposed());

        var (exit, output) = await InProcessSalon.RunAsync(_world.Repo.Root, _world.Home, _world.Repo.Source,
            salon => salon.AddSingleton<Variables>(new Variables(name => name == "SALON_STEP" ? "1" : null)), ["decide", Id, "decline"]);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("SALON_STEP", output);
        Assert.Null(Only.Decided);
    }

    [Fact]
    public async Task An_answer_from_a_linked_working_copy_of_a_listed_repository_reaches_the_desks_log()
    {
        Record(Proposed());
        var (_, copy) = _world.Repo.AddCopy();

        var (exit, _) = await InProcessSalon.RunAsync(copy.Folder, _world.Home, _world.Repo.Source, ["decide", Id, "decline"]);

        Assert.Equal(Program.Ok, exit);
        Assert.False(Only.Decided!.Approved);
    }

    [Fact]
    public async Task A_repository_that_is_not_listed_is_said_to_need_adding()
    {
        using var home = new DataFolder();

        var (exit, output) = await InProcessSalon.RunAsync(_world.Repo.Root, home.Path, _world.Repo.Source, ["decide", Id, "approve"]);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("salon repos add", output);
    }
}
