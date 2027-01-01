using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanSquashLandingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";
    private const string Plan = "tst/pl-1";

    private static readonly SalonConfig Squashing = DefaultConfig with { LandAs = SalonConfig.Squash };

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static string Tip(SimulatedTestRepo repo) => Source(repo).ResolveBranch(Plan);

    private static Driver Driver(SimulatedTestRepo repo, string path, string content) =>
        repo.DriverWithChecks(new FakeProvider(Script(Writes(path, content))));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, string path = "src/ok.txt", string content = "pass") =>
        Driver(repo, path, content).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static async Task Show(SimulatedTestRepo repo, PlanScheduler scheduler)
    {
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    /// <summary>Shows the gate where the repository's branch has moved: what was taken in is checked first.</summary>
    private static async Task ShowAfterTakingIn(SimulatedTestRepo repo, PlanScheduler scheduler)
    {
        scheduler.Next(Noon);
        await scheduler.CheckAsync(One);
        await Show(repo, scheduler);
    }

    /// <summary>A plan whose first gate is shown.</summary>
    /// <param name="another">The document of a second plan, approved before the first.</param>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler)> Shown(SalonConfig config, string? another = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        if (another is not null)
        {
            const string path = "docs/salon/plans/TST-PL-2-another.md";
            repo.Write(path, another);
            repo.CommitPath(path, "Another plan");
            PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**"], TimeProvider.System);
        }

        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        await Show(repo, scheduler);
        return (repo, scheduler);
    }

    private static Landed Approve(SimulatedTestRepo repo) => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

    [Fact]
    public async Task Each_gate_lands_as_one_commit_of_one_parent_with_the_plans_branch_at_a_join_and_its_stretch_tagged()
    {
        var (repo, scheduler) = await Shown(Squashing);
        using var _ = repo;
        var git = Source(repo);
        var first = repo.Head();

        Approve(repo);

        var landed = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal([first], git.Describe(repo.Head()).Parents);
        Assert.Equal(repo.Head(), landed.Commit);
        Assert.Equal(Tip(repo), landed.Join);
        Assert.Equal([landed.Stretch!, landed.Commit], git.Describe(landed.Join!).Parents);
        Assert.StartsWith("salon/landed/tst/pl-1-2", git.Tag("salon/landed/tst/pl-1", first));
        Assert.Contains("Land", git.Describe(repo.Head()).Subject);

        // Nothing is made for a landing that is recorded.
        var head = repo.Head();
        PlanLandings.Land(git, Log(repo), TimeProvider.System, repo.Source, TestEngine.Spending(repo.Root, null, repo.Source));
        Assert.Equal(head, repo.Head());

        Assert.Equal(["TST-PL-1c"], scheduler.Next(Noon).Select(step => step.Step));
        await Start(repo, "u", "TST-PL-1c", "src/u.txt", "more");
        await Show(repo, scheduler);
        // Salon may have committed the catalogue on the branch since the first gate.
        var before = repo.Head();
        Approve(repo);

        // The last gate leaves the plan finished, so its move to done/ stands on the landing.
        var last = Log(repo).Read().OfType<LandingMerged>().Last().Commit;
        Assert.Equal([before], git.Describe(last).Parents);
        Assert.Equal([last], git.Describe(repo.Head()).Parents);
        for (var commit = before; commit != head; commit = git.Describe(commit).Parents[0])
        {
            Assert.Single(git.Describe(commit).Parents);
        }

        Assert.Equal(2, Log(repo).Read().OfType<LandingMerged>().Count());
    }

    [Fact]
    public async Task A_task_begun_before_a_gate_and_merged_after_it_landed_does_not_conflict_with_its_plans_own_work()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var begun = Driver(repo, "src/ok.txt", "pass and more");
        begun.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => begun.StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] }));
        Approve(repo);

        await Driver(repo, "src/ok.txt", "pass and more").ResumeAsync("u");

        Assert.NotNull(Log(repo).State().Tasks.Single(task => task.TaskId == "u").Merged);
    }

    /// <summary>Leaves the log as a landing cut off before it was recorded leaves it.</summary>
    private static void Forget(SimulatedTestRepo repo) =>
        File.WriteAllLines(Log(repo).File, File.ReadAllLines(Log(repo).File).Where(line => !line.Contains("\"landingMerged\"", StringComparison.Ordinal)).ToArray());

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_landing_cut_off_after_a_branch_moved_is_finished_and_is_neither_withdrawn_nor_reverted(bool planMoved)
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var approved = Tip(repo);
        Approve(repo);
        var head = repo.Head();
        var join = Tip(repo);
        Forget(repo);
        if (!planMoved)
        {
            repo.MoveBranch(Plan, approved);
        }

        Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System));
        Scheduler(repo).Next(Noon);

        Assert.Equal(head, repo.Head());
        Assert.Equal(join, Tip(repo));
        Assert.Equal(head, Assert.Single(Log(repo).Read().OfType<LandingMerged>()).Commit);
        Assert.Empty(Log(repo).Read().OfType<LandingWithdrawn>());
        Assert.Null(Log(repo).State().Rejected);
    }

    /// <summary>A shown gate landed, and the log then left as if that was cut off before the landing was recorded.</summary>
    private static void CutOffAfter(SimulatedTestRepo repo, string approved)
    {
        Approve(repo);
        Forget(repo);
        repo.MoveBranch(Plan, approved);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_recovery_tags_a_stretch_no_second_time(bool earlierDeleted)
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var earlier = Source(repo).Tag("salon/landed/tst/pl-1", repo.Head());
        Approve(repo);
        if (earlierDeleted)
        {
            repo.DeleteTag(earlier);
        }

        var tags = repo.Tags();
        Forget(repo);

        Scheduler(repo).Next(Noon);

        Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal(tags, repo.Tags());
    }

    [Fact]
    public async Task Declining_a_plan_finishes_its_cut_off_landing_first()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        CutOffAfter(repo, Tip(repo));

        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);

        var ended = Log(repo).Read().Where(e => e is LandingMerged or PlanDeclined).Select(e => e.GetType()).ToList();
        Assert.Equal([typeof(LandingMerged), typeof(PlanDeclined)], ended);
    }

    [Fact]
    public async Task Taking_the_repositorys_branch_in_finishes_a_cut_off_landing()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        CutOffAfter(repo, Tip(repo));

        TestEngine.Branches(Source(repo), repo.Source).TakeIn(Log(repo));

        Assert.Equal(repo.Head(), Assert.Single(Log(repo).Read().OfType<LandingMerged>()).Commit);
    }

    [Fact]
    public async Task Merging_a_task_into_the_plans_branch_finishes_a_cut_off_landing()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        var begun = Driver(repo, "src/u.txt", "more");
        begun.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => begun.StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] }));
        CutOffAfter(repo, Tip(repo));

        await Driver(repo, "src/u.txt", "more").ResumeAsync("u");

        Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.NotNull(Log(repo).State().Tasks.Single(task => task.TaskId == "u").Merged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task After_a_refused_fast_forward_the_squash_is_reused_unless_the_repositorys_branch_moved(bool moved)
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        repo.Write("src/ok.txt", "not committed");

        Assert.Null(Approve(repo).Commit);
        Assert.Single(Log(repo).Read().OfType<LandingRefused>());
        if (moved)
        {
            // By the catalogue alone, so the approved landing still stands.
            repo.Write(Catalogue.RelativePath, "{}\n");
            repo.CommitPath(Catalogue.RelativePath, "Record an address");
        }

        var tip = repo.Head();
        Assert.Null(Approve(repo).Commit);
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        var landed = Approve(repo);

        var made = Log(repo).Read().OfType<LandingSquashed>().ToList();
        Assert.Equal(moved ? 2 : 1, made.Count);
        Assert.Equal(made[^1].Commit, landed.Commit);
        Assert.Equal(landed.Commit, repo.Head());
        Assert.Equal([tip], Source(repo).Describe(repo.Head()).Parents);
    }

    [Fact]
    public async Task A_squash_keeps_the_catalogue_changes_the_repositorys_branch_is_ahead_by()
    {
        var (repo, _) = await Shown(Squashing);
        using var _1 = repo;
        repo.Write(Catalogue.RelativePath, "{}\n\n");
        repo.CommitPath(Catalogue.RelativePath, "Record an address");

        Assert.NotNull(Approve(repo).Commit);

        Assert.Equal("{}\n\n", Source(repo).ReadFileAt(repo.Head(), Catalogue.RelativePath));
        Assert.Equal("pass", Source(repo).ReadFileAt(repo.Head(), "src/ok.txt"));
    }

    [Fact]
    public async Task The_body_of_a_squash_lists_the_tasks_its_landing_carried_by_address()
    {
        var (repo, scheduler) = await Shown(Squashing);
        using var _ = repo;
        Approve(repo);
        scheduler.Next(Noon);
        await Start(repo, "u", "TST-PL-1c", "src/u.txt", "more");
        await Show(repo, scheduler);

        Approve(repo);

        string Address(string id) => Log(repo).State().Tasks.Single(task => task.TaskId == id).Address;
        var body = repo.MessageOf(Log(repo).Read().OfType<LandingMerged>().Last().Commit).ReplaceLineEndings("\n").Split('\n');
        Assert.Contains(Address("u"), body);
        Assert.DoesNotContain(Address("t"), body);
    }

    /// <summary>
    /// What a landing asks of the repository, at a gate that is not the plan's last, so that no summary is written.
    /// </summary>
    /// <param name="squashes">The squashed landings of other plans on the repository's branch.</param>
    private static async Task<IReadOnlyList<string>> AskedByALanding(int tasks, int squashes)
    {
        using var repo = new SimulatedTestRepo(Squashing);
        repo.ConfigureUserName("test");
        for (var other = 0; other < squashes; other++)
        {
            var stretch = repo.MakeCommit(repo.Head(), new Dictionary<string, string?> { [$"src/other{other}.txt"] = "other" }, "Another plan's work");
            repo.CreateBranchAt($"tst/pl-{10 + other}", stretch);
            SquashedLanding.Of(repo, new Address("TST", "PL", 10 + other), "a", stretch);
        }

        var letters = Enumerable.Range(0, tasks).Select(task => ((char)('a' + task)).ToString()).ToList();
        repo.Write(Document, $"# A plan\n\n{string.Concat(letters.Select(letter => $"- [ ] [[{letter}]] Work.\n"))}"
            + $"- [ ] [[x]] {{after {string.Join(", ", letters)}; gate}} Land.\n- [ ] [[y]] {{after x}} More.\n- [ ] [[z]] {{after y; gate}} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        foreach (var letter in letters)
        {
            await Start(repo, letter, $"TST-PL-1{letter}", letter == "a" ? "src/ok.txt" : $"src/{letter}.txt");
        }

        await Show(repo, Scheduler(repo));
        var source = new RecordingSourceControl(repo.Source);
        var git = source.Open(repo.Root, new("test", "test@localhost"));

        Assert.NotNull(PlanLandings.Approve(git, One, TimeProvider.System, source).Commit);

        // Where the repository is, which asks git nothing.
        return [.. source.Calls
            .Where(call => call is not (nameof(Salon.SourceControl.IRepository.MainRootFolder) or nameof(Salon.SourceControl.IRepository.RootFolder)))
            .GroupBy(call => call)
            .Select(group => $"{group.Key} {group.Count()}")
            .Order(StringComparer.Ordinal)];
    }

    [Fact]
    public async Task A_landing_asks_as_much_of_git_however_many_tasks_and_squashes_there_are() =>
        Assert.Equal(await AskedByALanding(tasks: 1, squashes: 1), await AskedByALanding(tasks: 4, squashes: 5));

    [Fact]
    public async Task A_step_of_another_plan_after_a_squashed_gate_starts_once_it_has_landed()
    {
        var (repo, scheduler) = await Shown(Squashing, "# Another\n\n- [ ] [[a]] {after TST-PL-1b} Build on it.\n- [ ] [[d]] {gate} Land.\n");
        using var _ = repo;
        Assert.DoesNotContain("TST-PL-2a", scheduler.Next(Noon).Select(step => step.Step));

        Assert.NotNull(Approve(repo).Commit);
        // The first look only takes the repository's branch in, and the checks are then owed.
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(Two));

        Assert.Contains("TST-PL-2a", scheduler.Next(Noon).Select(step => step.Step));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_mark_on_the_repositorys_branch_is_moved_up_to_and_never_merged(bool inTheWay)
    {
        var (repo, _) = await MarkAfterLanding();
        using var _1 = repo;
        var head = repo.Head();
        if (inTheWay)
        {
            repo.Write(Document, "changed, not committed\n");
            Assert.Throws<SalonSetupException>(() => TestEngine.Of<PlanMarksDone>(repo.Source).Mark(Source(repo), One, "b", PlanMarksDone.ByCommand, "", out _));
            Assert.Equal(head, repo.Head());
            return;
        }

        var marked = TestEngine.Of<PlanMarksDone>(repo.Source).Mark(Source(repo), One, "b", PlanMarksDone.ByCommand, "", out _);

        Assert.Equal([head], Source(repo).Describe(marked.Commit).Parents);
        // The move of the finished plan is moved up to as well.
        Assert.Equal([marked.Commit], Source(repo).Describe(repo.Head()).Parents);
    }

    /// <summary>A plan landed whole, with a step of the person's left, where every merge would make a commit.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler)> MarkAfterLanding()
    {
        var repo = new SimulatedTestRepo(DefaultConfig);
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[f]] Work.\n- [ ] [[a]] {after f; gate} Land.\n- [ ] [[b]] {after a; human} Look.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1f");
        await Show(repo, scheduler);
        Assert.NotNull(Approve(repo).Commit);
        repo.NeverFastForwardOnMerge();
        return (repo, scheduler);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Finishing_a_plan_moves_the_branch_up_and_never_merges(bool inTheWay)
    {
        using var repo = new SimulatedTestRepo(DefaultConfig);
        repo.Write(Document, "# A plan\n\n## Steps\n\n- [x] [[a]] Build it.\n");
        repo.CommitPath(Document, "A plan");
        repo.NeverFastForwardOnMerge();
        var head = repo.Head();
        if (inTheWay)
        {
            // Read as the committed document, and yet not the bytes the branch would be moved from.
            repo.Write(Document, "# A plan\r\n\r\n## Steps\r\n\r\n- [x] [[a]] Build it.\r\n");
        }

        var output = new StringWriter();
        var code = TestEngine.PlanCheck(repo.Root, output, repo.Source).Finish(["TST-PL-1"]);

        if (inTheWay)
        {
            Assert.NotEqual(Salon.Cli.Program.Ok, code);
            Assert.Contains("could not be merged", output.ToString());
            Assert.Equal(head, repo.Head());
        }
        else
        {
            Assert.True(code == Salon.Cli.Program.Ok, output.ToString());
            Assert.Equal([head], Source(repo).Describe(repo.Head()).Parents);
        }
    }

    [Fact]
    public async Task With_no_landAs_a_landing_is_one_commit_of_one_parent_and_the_plans_branch_stands_at_a_join()
    {
        var (repo, _) = await Shown(DefaultConfig);
        using var _1 = repo;
        var before = repo.Head();

        Approve(repo);

        var landed = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal([before], Source(repo).Describe(repo.Head()).Parents);
        Assert.Equal((repo.Head(), Tip(repo)), (landed.Commit, landed.Join));
    }

    [Theory]
    [InlineData(SalonConfig.Squash, false, false)]
    [InlineData(SalonConfig.Squash, true, true)]
    [InlineData(null, false, false)]
    [InlineData(null, true, true)]
    public async Task A_plan_that_landed_a_gate_by_a_merge_lands_the_next_by_a_squash_without_conflict(string? landAs, bool mergeCommit, bool begunBefore)
    {
        var (repo, scheduler) = await Shown(DefaultConfig with { LandAs = SalonConfig.Merge });
        using var _ = repo;
        var git = Source(repo);
        // The second stretch's task changes the file the first stretch changed.
        var options = new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] };
        if (begunBefore)
        {
            var begun = Driver(repo, "src/ok.txt", "pass, again");
            begun.Probe = (point, _, _) => point == DriverPoint.AfterStepStarted;
            await Assert.ThrowsAsync<DriverInterruptedException>(() => begun.StartAsync(Direct, options));
        }

        if (mergeCommit)
        {
            // The repository's branch is ahead by the tasks' addresses, so the two have to be merged.
            repo.NeverFastForwardOnMerge();
            Approve(repo);
        }
        else
        {
            // Approved after the repository's branch moved, the plan's branch takes it in and the landing fast-forwards.
            repo.Write("notes.txt", "moved\n");
            repo.CommitPath("notes.txt", "Change notes");
            Assert.True(Approve(repo).Waits);
            for (var look = 0; look < 3; look++)
            {
                scheduler.Next(Noon);
                await scheduler.CheckAsync(One);
            }
        }

        var first = Log(repo).Read().OfType<LandingMerged>().Single().Commit;
        Assert.Equal(mergeCommit ? 2 : 1, git.Describe(first).Parents.Count);

        repo.WriteConfig(DefaultConfig with { LandAs = landAs });
        repo.CommitPath(SalonConfig.RelativePath, "Change how work lands");
        if (begunBefore)
        {
            await Driver(repo, "src/ok.txt", "pass, again").ResumeAsync("u");
        }
        else
        {
            await Driver(repo, "src/ok.txt", "pass, again").StartAsync(Direct, options);
        }

        await ShowAfterTakingIn(repo, scheduler);

        Assert.NotNull(Approve(repo).Commit);

        Assert.Equal(2, Log(repo).Read().OfType<LandingMerged>().Count());
        Assert.Empty(Log(repo).Read().OfType<BranchConflicted>());
        for (var commit = repo.Head(); commit != first; commit = git.Describe(commit).Parents[0])
        {
            Assert.Single(git.Describe(commit).Parents);
        }

        var landed = Log(repo).Read().OfType<LandingMerged>().Last();
        Assert.Empty(git.PathsChanged(landed.Stretch!, landed.Commit));
        Assert.DoesNotContain(git.PathsChanged(repo.Head(), Tip(repo)), path => path.StartsWith("src/", StringComparison.Ordinal));
        Assert.Equal("pass, again", git.ReadFileAt(landed.Commit, "src/ok.txt"));
        string Address(string id) => Log(repo).State().Tasks.Single(task => task.TaskId == id).Address;
        var body = repo.MessageOf(landed.Commit).ReplaceLineEndings("\n").Split('\n');
        Assert.Contains(Address("u"), body);
        Assert.DoesNotContain(Address("t"), body);
    }

    [Fact]
    public async Task With_landAs_merge_a_landing_is_merged_and_both_branches_stand_at_it()
    {
        var (repo, _) = await Shown(DefaultConfig with { LandAs = SalonConfig.Merge });
        using var _1 = repo;

        Approve(repo);

        var landed = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal((repo.Head(), Tip(repo)), (landed.Commit, landed.Commit));
        Assert.Null(landed.Stretch);
        Assert.Null(landed.Join);
        Assert.Empty(Log(repo).Read().OfType<LandingSquashed>());
    }
}
