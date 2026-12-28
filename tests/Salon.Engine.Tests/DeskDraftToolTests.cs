using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DeskDraftToolTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static ConversationState State(NoteDesk desk) => ConversationHost.Read(desk.Folder);

    /// <summary>A task of address TST-TK-1 that waits at its gate.</summary>
    private static async Task GateTask(NoteDesk desk) =>
        Assert.Equal(TaskOutcome.AwaitingGate, (await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t" })).Outcome);

    /// <summary>A task of address TST-TK-1 that escalated, as an author that changes nothing does.</summary>
    private static async Task EscalatedTask(NoteDesk desk) =>
        Assert.Equal(TaskOutcome.Escalated, (await desk.Repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt { Result = "nothing to do" }))).StartAsync(Reviewed, new TaskOptions { TaskId = "t" })).Outcome);

    [Fact]
    public async Task A_task_at_a_gate_takes_a_send_back_draft_whose_subject_is_the_record_that_opened_the_gate()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var result = await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", "Add a test.\nThen run it.");

        var opened = desk.Repo.Events("t").OfType<GateOpened>().Single();
        var draft = Assert.Single(State(desk).Drafts);
        Assert.False(result.Refused, result.Text);
        Assert.Equal(("send_back", "TST-TK-1", "Add a test.\nThen run it."), (draft.Made.Act, draft.Made.Target, draft.Made.Text));
        Assert.Contains($"record {opened.Seq}", draft.Made.Subject, StringComparison.Ordinal);
        Assert.Contains(draft.Made.Id, result.Text, StringComparison.Ordinal);
        Assert.Equal(GateSources.CheckoutOf(desk.Repo.Root), draft.Made.Checkout);
    }

    [Fact]
    public async Task An_escalated_task_takes_a_retry_draft_whose_subject_is_the_record_that_opened_the_escalation()
    {
        using var desk = new NoteDesk();
        await EscalatedTask(desk);

        var result = await desk.Result(Desk.DraftAct, "retry_with_note", "t", "Try it as asked.");

        var escalated = desk.Repo.Events("t").OfType<Escalated>().Last();
        Assert.False(result.Refused, result.Text);
        Assert.Contains($"record {escalated.Seq}", Assert.Single(State(desk).Drafts).Made.Subject, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_second_draft_for_the_same_target_and_act_replaces_the_first_and_another_act_does_not()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", "first");
        await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", "second");

        var drafts = State(desk).Drafts;
        Assert.Equal(["first:True", "second:False"], drafts.Select(d => $"{d.Made.Text}:{d.Replaced}"));
        Assert.Equal(2, drafts.Select(d => d.Made.Id).Distinct().Count());
    }

    [Fact]
    public async Task A_task_named_by_its_address_and_by_its_id_has_one_current_draft()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", "first");
        await desk.Result(Desk.DraftAct, "send_back", "t", "second");

        Assert.Equal(["first:True", "second:False"], State(desk).Drafts.Select(d => $"{d.Made.Text}:{d.Replaced}"));
    }

    [Fact]
    public async Task A_draft_is_not_given_the_address_of_a_proposal_or_a_fork()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", "first");
        var fork = await desk.Result(Questions.Choose, "Which?", """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""", "", "", "");

        var drafted = Assert.Single(State(desk).Drafts).Made.Id;
        Assert.False(fork.Refused, fork.Text);
        Assert.NotEqual(drafted, Assert.Single(State(desk).Forks).Put.Id);
    }

    [Theory]
    [InlineData("decline", "decline")]
    [InlineData("revert", "revert")]
    [InlineData("approve", "not an act you may draft")]
    public async Task An_act_that_is_not_one_of_the_four_is_refused(string act, string said)
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var result = await desk.Result(Desk.DraftAct, act, "TST-TK-1", "words");

        Assert.True(result.Refused);
        Assert.Contains(said, result.Text, StringComparison.Ordinal);
        Assert.Empty(State(desk).Drafts);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\t ")]
    [InlineData("TOOLONG")]
    public async Task An_empty_or_overlong_text_is_refused_and_one_of_the_limit_with_lines_is_taken(string text)
    {
        using var desk = new NoteDesk();
        await GateTask(desk);
        text = text == "TOOLONG" ? new string('x', DraftActs.TextLimit + 1) : text;

        var refused = await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", text);
        var taken = await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1", new string('y', DraftActs.TextLimit - 2) + "\n" + "z");

        Assert.True(refused.Refused);
        Assert.False(taken.Refused, taken.Text);
        Assert.Single(State(desk).Drafts);
    }

    [Fact]
    public async Task A_target_of_another_repository_is_refused()
    {
        using var desk = new NoteDesk();
        await GateTask(desk);

        var result = await desk.Result(Desk.DraftAct, "send_back", "OTH-TK-1", "words");

        Assert.True(result.Refused);
        Assert.Contains("not in this repository", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("send_back", "escalated", "waits at no gate")]
    [InlineData("retry_with_note", "gated", "not waiting after escalating")]
    [InlineData("send_back", "none", "no task")]
    [InlineData("send_back_landing", "gated", "A landing is sent back by the plan's address")]
    [InlineData("message", "gated", "task's agent cannot be messaged")]
    public async Task A_task_that_does_not_offer_the_act_now_is_refused_with_a_reason(string act, string task, string said)
    {
        using var desk = new NoteDesk();
        if (task == "escalated")
        {
            await EscalatedTask(desk);
        }
        else if (task == "gated")
        {
            await GateTask(desk);
        }

        var result = await desk.Result(Desk.DraftAct, act, task == "none" ? "TST-TK-9" : "TST-TK-1", "words");

        Assert.True(result.Refused);
        Assert.Contains(said, result.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(State(desk).Drafts);
    }

    [Theory]
    [InlineData("send_back_landing", "TST-PL-1")]
    [InlineData("message", "TST-PL-1")]
    [InlineData("message", "nobody")]
    public async Task A_plan_with_no_landing_or_owner_and_a_Specialist_that_does_not_run_are_refused(string act, string target)
    {
        using var desk = new NoteDesk();

        var result = await desk.Result(Desk.DraftAct, act, target, "words");

        Assert.True(result.Refused);
        Assert.Empty(State(desk).Drafts);
    }

    [Fact]
    public async Task A_draft_is_withdrawn_once_and_one_that_cannot_be_is_refused_with_its_reason()
    {
        using var desk = new NoteDesk();
        var here = GateSources.CheckoutOf(desk.Repo.Root);
        var settings = desk.Room.Settings;
        void Made(string id, string target, string? checkout = null) => desk.Host.Record(settings, new DraftMade
        {
            Id = id, Act = DraftActs.Message, Target = target, Subject = DraftActs.RecipientSubject(target), Text = "Words.", Checkout = checkout ?? here,
        });
        void Claimed(string id, int process, DateTimeOffset? started) => desk.Host.Record(settings, new DraftClaimed
        {
            Id = id, Holder = here, Text = "Words.", Process = process, ProcessStarted = started,
        });
        Made("open", "a");
        Made("sent", "b");
        Made("dismissed", "c");
        Made("replaced", "d");
        Made("later", "d");
        Made("sending", "e");
        Made("left", "f");
        Made("far", "g", "elsewhere");
        desk.Host.Record(settings, new DraftSent { Id = "sent", Text = "Words." });
        desk.Host.Record(settings, new DraftDismissed { Id = "dismissed" });
        Claimed("sending", Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId));
        Claimed("left", int.MaxValue, null);

        var withdrawn = await desk.Result(Desk.WithdrawDraft, " open ", "No longer needed.");

        Assert.False(withdrawn.Refused, withdrawn.Text);
        Assert.False((await desk.Result(Desk.WithdrawDraft, "left", "No longer needed.")).Refused);
        Assert.Equal("No longer needed.", State(desk).Drafts.Single(d => d.Made.Id == "open").Withdrawal!.Reason);
        foreach (var (id, reason) in new[]
        {
            ("open", "was withdrawn"), ("sent", "was sent"), ("dismissed", "was dismissed"), ("replaced", "later draft"),
            ("sending", "being sent"), ("far", "another checkout"), ("none", "no draft"),
        })
        {
            var refused = await desk.Result(Desk.WithdrawDraft, id, "No longer needed.");
            Assert.True(refused.Refused, id);
            Assert.Contains(reason, refused.Text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(["open", "left"], State(desk).Drafts.Where(d => d.Withdrawn).Select(d => d.Made.Id));
    }

    [Fact]
    public async Task Tools_that_take_other_arguments_are_refused()
    {
        using var desk = new NoteDesk();

        Assert.Equal("Refused: That is not how this tool is called.", (await desk.Result(Desk.DraftAct, "send_back", "TST-TK-1")).Text);
    }

    [Fact]
    public async Task A_steps_tools_do_not_offer_it()
    {
        using var repo = new SimulatedTestRepo();
        var step = new Step { Id = "review", Kind = StepKind.Verify };
        var signature = new Signature("test", "test@localhost");
        var source = repo.Source.Open(repo.Root, signature);
        var folder = Directory.CreateTempSubdirectory("salon-desk-draft-").FullName;
        await using var tools = new StepTools(
            SimulatedTestRepo.DefaultConfig, step, 1, source.AddWorkingCopy(folder, source.Head()),
            source, TimeSpan.FromMinutes(1), _ => [], e => e, repo.Source, new ShellCommandRunner(repo.Source), TimeProvider.System, resources: null, commands: false);

        var result = await tools.CallAsync(Desk.DraftAct, ["send_back", "t", "words"], CancellationToken.None);

        Assert.DoesNotContain(Desk.DraftAct, tools.Names);
        Assert.True(result.Refused);
    }

    [Fact]
    public void Only_the_Desk_is_offered_the_tool()
    {
        Assert.Contains(Desk.DraftAct, Desk.Tools);
        Assert.DoesNotContain(Desk.DraftAct, SpecialistAgent.Tools);
        Assert.DoesNotContain(Desk.DraftAct, Owner.Tools);
    }
}
