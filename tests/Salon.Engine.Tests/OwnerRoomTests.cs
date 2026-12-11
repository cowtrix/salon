using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class OwnerRoomTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private static SimulatedTestRepo Committed()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        return repo;
    }

    private static SimulatedTestRepo Approved()
    {
        var repo = Committed();
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private OwnerRoom Room(SimulatedTestRepo repo) => new(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private FakeProvider Provider() => new(new FakeScript { Sessions = _sessions.Path });

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static async Task<bool> Say(OwnerRoom room, FakeProvider provider, string text)
    {
        var host = new ConversationHost(provider);
        host.Say(room.Settings, ConversationState.Human, text);
        return await room.RunTurnAsync(host);
    }

    [Fact]
    public async Task The_owners_first_session_is_given_its_standing_text_the_plan_and_the_note_and_a_later_turn_is_not_given_them_again()
    {
        using var repo = Approved();
        var room = Room(repo);
        new PlanNoteFile(PlanNoteFile.Folder(_data.Path, Key), One).Write("Mind the scheduler.");
        var provider = Provider();

        Assert.True(await Say(room, provider, "hello"));
        Assert.True(await Say(room, provider, "again"));

        var first = provider.Turns[0];
        Assert.True(first.First);
        Assert.Equal("model-a", first.Model);
        Assert.Contains("TST-PL-1", first.Message);
        Assert.Contains("`atlas`", first.Message);
        Assert.Contains("`tst/pl-1`", first.Message);
        Assert.Contains($"`{Document}`", first.Message);
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("## The plan\n\n", first.Message);
=======
        Assert.Contains("## The plan\n\nPlan TST-PL-1 as it stands on `tst/pl-1`.", first.Message);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
        Assert.Contains("- [ ] [[a]] One.", first.Message);
        Assert.Contains("## The note left for you", first.Message);
        Assert.Contains("Mind the scheduler.", first.Message);
        Assert.DoesNotContain("## The plan's tasks so far", first.Message);
        Assert.EndsWith("hello\n", first.Message);

        var second = provider.Turns[1];
        Assert.False(second.First);
        Assert.Equal(first.SessionId, second.SessionId);
        Assert.Equal("again\n", second.Message);
        Assert.Equal(Path.Combine(_data.Path, "plans", Key, "TST-PL-1"), room.Settings.Directory);
        Assert.True(File.Exists(Path.Combine(room.Settings.Directory, ConversationHost.LogFile)));
        Assert.DoesNotContain(repo.StatusBesidesCatalogue(), line => !line.Contains("docs/salon/plan-runs/", StringComparison.Ordinal));
    }

    /// <summary>A provider whose every turn does <paramref name="during"/> with the turn's request and then ends well.</summary>
    private static Talk.Scripted During(Action<TurnRequest> during) => new(request =>
    {
        during(request);
        return Talk.Events(new AgentFinished("", Succeeded: true));
    });

    private static async Task<bool> Say(OwnerRoom room, Talk.Scripted provider, string text)
    {
        var host = new ConversationHost(provider);
        host.Say(room.Settings, ConversationState.Human, text);
        return await room.RunTurnAsync(host);
    }

    private static bool Within(string path, string folder) =>
        !Path.GetRelativePath(folder, path).StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(Path.GetRelativePath(folder, path));

    [Fact]
    public async Task An_owners_turn_reads_what_only_the_plans_branch_holds_in_a_folder_outside_the_repository_that_is_gone_after()
    {
        using var repo = Approved();
        var room = Room(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.True(repo.BranchHas("tst/pl-1", "src/ok.txt"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        var status = repo.Status();
        var branches = repo.SalonBranches();
        var read = new List<string>();
        var folders = new List<string>();
        var provider = During(request =>
        {
            folders.Add(request.WorkingDirectory);
            read.Add(File.ReadAllText(Path.Combine(request.WorkingDirectory, "src", "ok.txt")));
            File.WriteAllText(Path.Combine(request.WorkingDirectory, "stray.txt"), "stray");
        });

        Assert.True(await Say(room, provider, "hello"));
        Assert.False(Directory.Exists(folders[0]));
        Assert.True(await Say(room, provider, "again"));

        Assert.Equal(2, read.Count);
        Assert.All(read, text => Assert.Equal(repo.Show("tst/pl-1", "src/ok.txt"), text.Trim()));
        Assert.Equal(folders[0], folders[1]);
        Assert.Equal(OwnerRoom.CheckoutFolder(_data.Path, Key, One), folders[0]);
        Assert.False(Within(folders[0], repo.Root));
        Assert.False(Within(folders[0], room.Settings.Directory));
        Assert.False(Directory.Exists(folders[1]));
        Assert.Equal(status, repo.Status());
        Assert.Equal(branches, repo.SalonBranches());
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task Each_turn_sees_the_plans_branch_as_it_then_stands_and_nothing_an_earlier_turn_left()
    {
        using var repo = Approved();
        var room = Room(repo);
        var folder = room.Settings.WorkingDirectory;
        Directory.CreateDirectory(Path.Combine(folder, "src"));
        File.WriteAllText(Path.Combine(folder, "src", "left.txt"), "left by a turn that was cut off");
        File.SetAttributes(Path.Combine(folder, "src", "left.txt"), FileAttributes.ReadOnly);
        var seen = new List<(bool Left, bool Merged)>();
        var provider = During(request => seen.Add((
            File.Exists(Path.Combine(request.WorkingDirectory, "src", "left.txt")),
            File.Exists(Path.Combine(request.WorkingDirectory, "src", "ok.txt")))));

        Assert.True(await Say(room, provider, "before"));
        await Start(repo, "t", "TST-PL-1a");
        Assert.True(await Say(room, provider, "after"));

        Assert.Equal([(false, false), (false, true)], seen);
    }

    [Fact]
    public async Task The_checkout_is_removed_after_a_turn_that_fails_or_is_stopped()
    {
        using var repo = Approved();
        var room = Room(repo);
        var there = false;
        var failing = During(request =>
        {
            there = File.Exists(Path.Combine(request.WorkingDirectory, Document));
            throw new InvalidOperationException("the agent broke");
        });

        Assert.True(await Say(room, failing, "hello"));

        Assert.True(there);
        Assert.Equal("the agent broke", ConversationHost.Read(room.Settings.Directory).LastProblem);
        Assert.False(Directory.Exists(room.Settings.WorkingDirectory));

        await Assert.ThrowsAsync<OperationCanceledException>(() => Say(room, During(_ => throw new OperationCanceledException()), "again"));

        Assert.False(Directory.Exists(room.Settings.WorkingDirectory));
    }

    [Fact]
    public async Task A_turn_refused_as_busy_leaves_the_checkout_of_the_turn_under_way()
    {
        using var repo = Approved();
        var room = Room(repo);
        Exception? refused = null;
        var there = false;
        var provider = During(request =>
        {
            refused = Record.Exception(() => Room(repo).RunTurnAsync(new ConversationHost(Provider())).GetAwaiter().GetResult());
            there = File.Exists(Path.Combine(request.WorkingDirectory, Document));
        });

        Assert.True(await Say(room, provider, "hello"));

        Assert.Equal(SetupError.TaskBusy, Assert.IsType<SalonSetupException>(refused).Error);
        Assert.True(there);
    }

    [Fact]
    public async Task A_turn_whose_checkout_cannot_be_made_is_refused_and_the_conversation_says_why()
    {
        using var repo = Approved();
        var room = Room(repo);
        var folder = room.Settings.WorkingDirectory;
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        File.WriteAllText(folder, "a file where the folder is to be");
        var provider = Provider();

        Assert.False(await Say(room, provider, "hello"));

        Assert.Empty(provider.Turns);
        var conversation = ConversationHost.Read(room.Settings.Directory);
        Assert.StartsWith("The owner's turn could not be given: the plan's branch could not be checked out for it.", conversation.LastProblem);
        Assert.True(conversation.FailedUpTo >= conversation.Pending.Last().Seq);
    }

    [Fact]
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
    public async Task The_owners_standing_text_names_the_checkout_and_not_the_repositorys_own_folder()
=======
    public async Task The_owners_standing_text_names_the_plans_branch_and_its_checkout_not_the_repository()
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    {
        using var repo = Approved();
        var room = Room(repo);
        var provider = Provider();

        await Say(room, provider, "hello");

        var told = provider.Turns[0].Message.ReplaceLineEndings("\n");
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
=======
        Assert.Contains("`tst/pl-1`", told);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
        Assert.Contains($"`{room.Settings.WorkingDirectory}`", told);
        Assert.DoesNotContain(repo.Root, told);
        Assert.Equal(room.Settings.Standing, Room(repo).Settings.Standing);
    }

    [Fact]
    public async Task An_owner_with_no_note_has_a_note_section_that_quotes_nothing()
    {
        using var repo = Approved();
        var provider = Provider();

        await Say(Room(repo), provider, "hello");

        Assert.DoesNotContain("~~~", NoteSection(provider.Turns[0].Message));
    }

    private static string NoteSection(string message) => message.Split("## The note left for you")[1];

    [Fact]
    public async Task An_owner_whose_session_is_lost_begins_again_with_the_plan_as_it_stands_the_note_and_its_tasks_summaries()
    {
        using var repo = Approved();
        var room = Room(repo);
        new PlanNoteFile(PlanNoteFile.Folder(_data.Path, Key), One).Write("Mind the scheduler.");
        var provider = Provider();
        await Say(room, provider, "hello");
        await Start(repo, "t", "TST-PL-1a");
        Assert.NotNull(new PlanLog(repo.Root, One).State().Tasks.Single().Merged);
        var summary = repo.Show("tst/pl-1", "docs/salon/tasks/t/summary.md");
        foreach (var kept in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(kept);
        }

        Assert.True(await Say(room, provider, "where are we"));

        Assert.Equal(3, provider.Turns.Count);
        var again = provider.Turns[2];
        Assert.True(again.First);
        Assert.NotEqual(provider.Turns[0].SessionId, again.SessionId);
        Assert.Contains("TST-PL-1", again.Message);
        Assert.Contains("- [x] [[a]] {by TST-TK-1} One.", again.Message);
        Assert.Contains("Mind the scheduler.", again.Message);
        Assert.Contains("## The plan's tasks so far", again.Message);
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("(task id `t`), for step a: merged into the plan's branch.\n", again.Message);
        Assert.Contains("`docs/salon/tasks/<task id>/summary.md`", again.Message);
=======
        Assert.Contains("(task id `t`), for step TST-PL-1a: merged into the plan's branch.\n", again.Message);
        Assert.Contains("`docs/salon/tasks/<task id>/summary.md`: on `tst/pl-1` for a task merged into it", again.Message);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
        Assert.Contains(summary.ReplaceLineEndings("\n").Trim(), again.Message);
        Assert.Contains("## What was said before", again.Message);
        Assert.Contains("where are we", again.Message);
    }

    [Fact]
    public void A_plan_that_is_not_approved_has_no_owner()
    {
        using var repo = Committed();

        var refused = Assert.Throws<SalonSetupException>(() => Room(repo));

        Assert.Contains("is not approved, and has no owner until it is", refused.Message);
        Assert.False(Directory.Exists(Path.Combine(_data.Path, "plans")));
    }

    [Fact]
    public async Task The_owner_of_a_declined_plan_is_given_no_turn_and_its_conversation_says_why()
    {
        using var repo = Approved();
        var room = Room(repo);
        var provider = Provider();
        Assert.Null(room.Ended());
        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);

        Assert.False(await Say(room, provider, "hello"));

        Assert.Empty(provider.Turns);
        Assert.Equal("Plan TST-PL-1 was declined, which ended its owner.", room.Ended());
        Assert.Equal(room.Ended(), ConversationHost.Read(room.Settings.Directory).LastProblem);
    }

    [Fact]
    public async Task The_owner_ends_when_the_plans_last_landing_is_merged()
    {
        using var repo = Approved();
        var room = Room(repo);
        var provider = Provider();
        await Start(repo, "t", "TST-PL-1a");
        var scheduler = new PlanScheduler(repo.Root, repo.Source) { Commands = new SimulatedChecks() };
        Assert.Empty(scheduler.Next(DateTimeOffset.UtcNow));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(room.Ended());
        Assert.True(await Say(room, provider, "before"));

        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System).Commit);

        Assert.Equal("Plan TST-PL-1 has landed its last gate, which ended its owner.", room.Ended());
        Assert.False(await Say(room, provider, "after"));
        Assert.Single(provider.Turns);
    }

    [Fact]
    public void A_gate_landed_that_is_not_the_plans_last_does_not_end_the_owner()
    {
        var document = Plans.Read(One, "# A plan\n\n- [x] [[a]] One.\n- [x] [[b]] {after a; gate} Land.\n- [ ] [[c]] Two.\n- [ ] [[d]] {gate} Land.\n");
        var approved = PlanState.Fold([new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "c0", Into = "main", Steps = [], Budget = 1, Territory = [], At = DateTimeOffset.UnixEpoch }]);
        var landed = approved with { Landed = [new PlanLanding("b", "c1")] };

        Assert.Null(Owner.Ended(One, landed, document));
        Assert.NotNull(Owner.Ended(One, landed with { Landed = [new PlanLanding("b", "c1"), new PlanLanding("d", "c2")] }, document));
        Assert.Null(Owner.Ended(One, landed, null));
        Assert.NotNull(Owner.Ended(One, PlanState.Initial, document));
    }

    [Fact]
    public void A_note_or_a_summary_over_its_bound_is_cut_and_said_to_be_and_summaries_past_the_room_are_counted()
    {
        var long1 = new string('n', PlanNotes.Longest + 7);
        var tasks = Enumerable.Range(1, 7)
            .Select(i => new OwnerTaskSummary($"TST-TK-{i}", $"t{i}", ["a"], "merged into the plan's branch", new string((char)('a' + i), Owner.SummaryLimit + 5)))
            .Append(new OwnerTaskSummary("TST-TK-8", "t8", [], "ended, and not merged", null))
            .ToList();

        var opening = Owner.Opening(One, "tst/pl-1", Plan, long1, tasks);
        var longPlan = Owner.Opening(One, "tst/pl-1", new string('p', Owner.PlanLimit + 3), null, []);

        Assert.Contains(new string('p', Owner.PlanLimit) + "\n[cut: 3 more characters not shown]", longPlan);
        Assert.DoesNotContain(new string('p', Owner.PlanLimit + 1), longPlan);
        Assert.Contains("- TST-TK-8 (task id `t8`), for no step: ended, and not merged.", opening);
        var unreadable = NoteSection(Owner.Opening(One, "tst/pl-1", Plan, null, [], "the disk failed"));
        Assert.Contains("the disk failed", unreadable);
        Assert.DoesNotContain("~~~", unreadable);

        Assert.Contains(new string('n', PlanNotes.Longest) + "\n[cut: 7 more characters not shown]", opening);
        Assert.DoesNotContain(new string('n', PlanNotes.Longest + 1), opening);
        Assert.Contains(new string('b', Owner.SummaryLimit) + "\n[cut: 5 more characters not shown]", opening);
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.All(tasks.Take(7), t => Assert.Contains($"- {t.Task} (task id `{t.Id}`), for step a: merged into the plan's branch.\n", opening));
        Assert.Contains("3 summaries", opening);
        Assert.DoesNotContain("~~~", Owner.Opening(One, "tst/pl-1", null, null, []));
=======
        Assert.All(tasks.Take(7), t => Assert.Contains($"- {t.Task} (task id `{t.Id}`), for step TST-PL-1a: merged into the plan's branch.\n", opening));
        Assert.Contains("3 summaries are left out for room.", opening);
        Assert.Contains("could not be read", Owner.Opening(One, "tst/pl-1", null, null, []));
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    }

    [Fact]
    public void A_session_that_begins_is_told_its_opening_after_the_standing_text_and_no_other_is()
    {
        var state = ConversationState.Fold([new Said { Seq = 1, From = ConversationState.Human, Text = "hello" }]);

        var first = state.Message(first: true, "Standing.", opening: "## Opening\n\nAs things stand.");
        var later = state.Message(first: false, "Standing.", opening: "## Opening\n\nAs things stand.");

        Assert.Equal("Standing.\n\n## Opening\n\nAs things stand.\n\nhello\n", first);
        Assert.Equal("hello\n", later);
    }
}
