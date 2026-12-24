using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class DraftSendsTests : IDisposable
{
    private const string Several = "First line.\nSecond line.\n\nFourth line.";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "salon-draft-sends-" + Guid.NewGuid().ToString("N"));
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);
    private readonly ConversationSettings _desk;

    public DraftSendsTests() => _desk = new ConversationSettings(_folder, _folder, "", "");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // The claim's process must be a live one, or the next send settles it as ended.
    private DraftSends Sends(string? checkout = "here", int? process = null) => new(_host, _desk, checkout, process ?? Environment.ProcessId, null);

    private void Draft(string id, string target = "TST-TK-1", string checkout = "here", string text = "Original.") =>
        _host.Record(_desk, new DraftMade { Id = id, Act = DraftActs.SendBack, Target = target, Subject = DraftActs.GateSubject("review", 7), Text = text, Checkout = checkout });

    private Draft Held(string id) => ConversationHost.Read(_desk.Directory).Drafts.Single(d => d.Made.Id == id);

    private static Task<(bool, string)> Done(DraftMade made, DraftActs.Send send, string text) => Task.FromResult((true, ""));

    [Fact]
    public async Task A_send_carries_the_edited_lines_with_the_subject_and_the_edit_to_the_act_and_is_then_recorded_as_sent()
    {
        Draft("TST-DR-1");
        DraftActs.Send? given = null;
        string? words = null;

        var sent = await Sends().SendAsync("TST-DR-1", Several, (_, send, text) =>
        {
            (given, words) = (send, text);
            return Task.FromResult((true, ""));
        }, _ => false);

        Assert.True(sent.Done);
        Assert.Equal(new DraftActs.Send(DraftActs.GateSubject("review", 7), "TST-DR-1", true), given);
        Assert.Equal(Several, words);
        Assert.Equal(Several, Held("TST-DR-1").Sent!.Text);
        Assert.Contains("TST-DR-1", ConversationHost.Read(_desk.Directory).Pending.Single().Text);
    }

    [Fact]
    public async Task A_send_of_the_desks_own_text_is_not_marked_as_edited()
    {
        Draft("TST-DR-1", text: "Line one.\nLine two.");
        DraftActs.Send? given = null;

        await Sends().SendAsync("TST-DR-1", "Line one.\r\nLine two.\r\n", (_, send, _) =>
        {
            given = send;
            return Task.FromResult((true, ""));
        }, _ => false);

        Assert.False(given!.Edited);
    }

    [Fact]
    public async Task A_refused_send_returns_the_refusal_and_leaves_the_draft_open_to_send_again()
    {
        Draft("TST-DR-1");

        var refused = await Sends().SendAsync("TST-DR-1", "Words.", (_, _, _) => Task.FromResult((false, "The gate is gone.")), _ => false);

        Assert.Equal((false, "The gate is gone."), refused);
        Assert.True(Held("TST-DR-1").Sendable);
        Assert.True((await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false)).Done);
    }

    [Fact]
    public async Task A_second_send_while_the_first_is_under_way_is_refused_and_the_first_still_ends_as_sent()
    {
        Draft("TST-DR-1");
        var release = new TaskCompletionSource<(bool, string)>();
        var first = Sends().SendAsync("TST-DR-1", "Words.", (_, _, _) => release.Task, _ => false);

        var second = await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false);
        release.SetResult((true, ""));

        Assert.False(second.Done);
        Assert.True((await first).Done);
        Assert.NotNull(Held("TST-DR-1").Sent);
    }

    [Fact]
    public async Task A_replaced_draft_cannot_be_sent()
    {
        Draft("TST-DR-1");
        Draft("TST-DR-2");

        Assert.False((await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false)).Done);
        Assert.True((await Sends().SendAsync("TST-DR-2", "Words.", Done, _ => false)).Done);
    }

    [Fact]
    public async Task A_draft_of_another_checkout_cannot_be_sent()
    {
        Draft("TST-DR-1", checkout: "elsewhere");

        Assert.False((await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false)).Done);
        Assert.False((await Sends(checkout: null).SendAsync("TST-DR-1", "Words.", Done, _ => false)).Done);
    }

    [Fact]
    public async Task A_claim_whose_process_ended_is_recorded_as_sent_where_the_target_holds_the_draft_and_is_released_where_it_does_not()
    {
        Draft("TST-DR-1");
        Draft("TST-DR-2", target: "TST-TK-2");
        foreach (var id in new[] { "TST-DR-1", "TST-DR-2" })
        {
            _host.Record(_desk, new DraftClaimed { Id = id, Holder = "here", Text = Several, Process = int.MaxValue });
        }

        var held = await Sends().SendAsync("TST-DR-1", "Other.", (_, _, _) => throw new InvalidOperationException("sent twice"), made => made.Target == "TST-TK-1");
        var free = await Sends().SendAsync("TST-DR-2", "Other.", Done, made => made.Target == "TST-TK-1");

        Assert.False(held.Done);
        Assert.Equal(Several, Held("TST-DR-1").Sent!.Text);
        Assert.True(free.Done);
        Assert.Equal("Other.", Held("TST-DR-2").Sent!.Text);
    }

    [Fact]
    public async Task A_claim_given_up_by_a_server_that_runs_on_is_settled_by_the_next_send_once_the_process_of_its_act_has_ended()
    {
        Draft("TST-DR-1");
        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = 0, ChildProcess = int.MaxValue });

        var sent = await Sends().SendAsync("TST-DR-1", "Other.", Done, _ => false);

        Assert.True(sent.Done);
        Assert.Equal("Other.", Held("TST-DR-1").Sent!.Text);
    }

    [Fact]
    public async Task A_claim_whose_claimer_ended_is_left_while_the_process_of_its_act_runs_and_is_released_once_that_ends()
    {
        Draft("TST-DR-1");
        var claimer = Sends(process: int.MaxValue);
        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = int.MaxValue });
        Assert.True(claimer.Child("TST-DR-1", Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));

        var called = false;
        var running = await Sends().SendAsync("TST-DR-1", "Other.", (_, _, _) =>
        {
            called = true;
            return Task.FromResult((true, ""));
        }, _ => false);

        Assert.False(running.Done);
        Assert.False(called);
        Assert.Equal(Several, Held("TST-DR-1").Claim!.Text);

        Assert.True(claimer.Child("TST-DR-1", int.MaxValue, null));
        var ended = await Sends().SendAsync("TST-DR-1", "Other.", Done, _ => false);

        Assert.True(ended.Done);
    }

    [Fact]
    public async Task A_claim_whose_act_wrote_the_draft_is_recorded_as_sent_though_the_process_of_the_act_runs()
    {
        Draft("TST-DR-1");
        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = int.MaxValue });
        Sends(process: int.MaxValue).Child("TST-DR-1", Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId));

        var sent = await Sends().SendAsync("TST-DR-1", "Other.", (_, _, _) => throw new InvalidOperationException("sent twice"), _ => true);

        Assert.False(sent.Done);
        Assert.Equal(Several, Held("TST-DR-1").Sent!.Text);
    }

    [Fact]
    public void A_process_names_the_act_only_on_its_own_live_claim()
    {
        Draft("TST-DR-1");
        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = int.MaxValue });

        Assert.False(Sends().Child("TST-DR-1", 1, null));
        Assert.Null(Held("TST-DR-1").Claim!.ChildProcess);
        Assert.Equal(int.MaxValue, Held("TST-DR-1").Claim!.Process);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_send_that_fails_or_throws_while_the_process_of_its_act_runs_leaves_the_claim_with_no_claimer_and_refuses_a_second_send(bool throws)
    {
        Draft("TST-DR-1");
        var sends = Sends();

        Task<(bool, string)> Act(DraftMade made, DraftActs.Send send, string text)
        {
            Assert.True(sends.Child("TST-DR-1", Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));
            return throws ? throw new InvalidOperationException("timed out") : Task.FromResult((false, "Timed out."));
        }

        if (throws)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => sends.SendAsync("TST-DR-1", "Words.", Act, _ => false));
        }
        else
        {
            Assert.False((await sends.SendAsync("TST-DR-1", "Words.", Act, _ => false)).Done);
        }

        var claim = Held("TST-DR-1").Claim!;
        Assert.Equal(0, claim.Process);
        Assert.Equal(Environment.ProcessId, claim.ChildProcess);
        Assert.Equal("Words.", claim.Text);

        var called = false;
        var second = await sends.SendAsync("TST-DR-1", "Words.", (_, _, _) =>
        {
            called = true;
            return Task.FromResult((true, ""));
        }, _ => false);

        Assert.False(second.Done);
        Assert.Equal("That draft is being sent.", second.Message);
        Assert.False(called);
    }

    // Starts a process to end: no first-tier test may stand for a process that runs and then ends.
    [Trait("Tier", "process")]
    [Fact]
    public async Task A_claim_given_up_while_its_act_ran_is_settled_by_the_next_send_once_the_process_of_the_act_ends_though_the_server_runs_on()
    {
        Draft("TST-DR-1");
        var info = OperatingSystem.IsWindows()
            ? new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c ping -n 60 127.0.0.1 > nul")
            : new System.Diagnostics.ProcessStartInfo("sh", ["-c", "sleep 60; true"]);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        using var child = System.Diagnostics.Process.Start(info)!;
        var sends = Sends();
        try
        {
            await sends.SendAsync("TST-DR-1", "Words.", (_, _, _) =>
            {
                Assert.True(sends.Child("TST-DR-1", child.Id, ProcessIdentity.StartOf(child.Id)));
                return Task.FromResult((false, "Timed out."));
            }, _ => false);
            Assert.Equal(0, Held("TST-DR-1").Claim!.Process);

            var calls = 0;
            Task<(bool, string)> Act(DraftMade made, DraftActs.Send send, string text)
            {
                calls++;
                return Task.FromResult((true, ""));
            }

            Assert.False((await sends.SendAsync("TST-DR-1", "Words.", Act, _ => false)).Done);
            Assert.Equal(0, calls);

            child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync();

            Assert.True((await sends.SendAsync("TST-DR-1", "Words.", Act, _ => false)).Done);
            Assert.Equal(1, calls);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
        }
    }

    [Fact]
    public async Task A_send_that_fails_is_released_where_the_process_of_its_act_has_ended_or_none_was_recorded()
    {
        Draft("TST-DR-1");
        Draft("TST-DR-2", target: "TST-TK-2");
        var sends = Sends();

        await sends.SendAsync("TST-DR-1", "Words.", (_, _, _) =>
        {
            sends.Child("TST-DR-1", int.MaxValue, null);
            return Task.FromResult((false, "No."));
        }, _ => false);
        await sends.SendAsync("TST-DR-2", "Words.", (_, _, _) => Task.FromResult((false, "No.")), _ => false);

        Assert.True(Held("TST-DR-1").Sendable);
        Assert.True(Held("TST-DR-2").Sendable);
    }

    [Fact]
    public void A_claim_is_replaced_by_the_claimer_giving_it_up_for_the_same_act_process_and_not_by_another_live_claimer()
    {
        Draft("TST-DR-1");
        var started = ProcessIdentity.StartOf(Environment.ProcessId);
        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = Environment.ProcessId, ProcessStarted = started, ChildProcess = 4001, ChildStarted = null });

        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = "Other.", Process = 4242, ProcessStarted = null });
        Assert.Equal(Environment.ProcessId, Held("TST-DR-1").Claim!.Process);

        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = 0, ChildProcess = 4002, ChildStarted = null });
        Assert.Equal(Environment.ProcessId, Held("TST-DR-1").Claim!.Process);

        _host.Record(_desk, new DraftClaimed { Id = "TST-DR-1", Holder = "here", Text = Several, Process = 0, ChildProcess = 4001, ChildStarted = null });
        Assert.Equal(0, Held("TST-DR-1").Claim!.Process);
    }

    [Fact]
    public async Task A_dismissed_draft_cannot_be_sent_or_dismissed_again()
    {
        Draft("TST-DR-1");

        Assert.True(Sends().Dismiss("TST-DR-1").Done);

        Assert.False(Sends().Dismiss("TST-DR-1").Done);
        Assert.False((await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false)).Done);
    }

    [Fact]
    public async Task Returning_a_changed_text_leaves_the_draft_open_and_unchanged_text_or_an_ended_draft_is_refused()
    {
        Draft("TST-DR-1", text: "Original.");

        Assert.False(Sends().Return("TST-DR-1", "Original.\n").Done);
        Assert.True(Sends().Return("TST-DR-1", Several).Done);
        Assert.True(Held("TST-DR-1").Sendable);
        Assert.Contains("TST-DR-1", ConversationHost.Read(_desk.Directory).Pending.Single().Text);

        await Sends().SendAsync("TST-DR-1", "Words.", Done, _ => false);

        Assert.False(Sends().Return("TST-DR-1", "Again.").Done);
    }
}
