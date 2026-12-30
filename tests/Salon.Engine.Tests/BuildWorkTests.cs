using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Install;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>Whether the running build holds the work a human step is to try.</summary>
public sealed class BuildWorkTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] Work.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Try it.\n- [ ] [[d]] {after c} More.\n- [ ] [[e]] {after d; gate} Finish.\n";
    private const string Nowhere = "0123456789012345678901234567890123456789";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly SimulatedTestRepo _repo = new();
    private readonly string _key;

    public BuildWorkTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Plan);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        _key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository() => PlanLandings.Open(_repo.Root, _repo.Source);

    private static void Record(SimulatedTestRepo repo, PlanEvent recorded) => new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => recorded);

    private string Commit(string name)
    {
        _repo.Write($"src/{name}.txt", name);
        _repo.Commit(name);
        return _repo.Head();
    }

    /// <summary>The document as a landing of gate b leaves it on the plan's branch: the gate ticked.</summary>
    private static string GateTicked => Plan.Replace("- [ ] [[b]]", "- [x] [[b]]", StringComparison.Ordinal);

    private string Land()
    {
        var from = _repo.Head();
        _repo.Write(Document, GateTicked);
        var landed = Commit("landed");
        _repo.MoveBranch("tst/pl-1", landed);
        Record(_repo, new LandingMerged { Gate = "b", Commit = landed, From = from });
        return landed;
    }

    /// <summary>The person fails the trial, and a task's commit mends it.</summary>
    private void Mend(string commit)
    {
        PlanMarksDone.Fail(Repository(), _repo.Source, One, "c", PlanMarksDone.ByCommand, "It broke.", TimeProvider.System);
        var failure = new PlanLog(_repo.Root, One).State().Failures[^1];
        Record(_repo, new StepMended { Step = "c", Failure = failure.Seq, Task = "t", Commit = commit });
    }

    private static RunningBuild Build(string commit) => new(commit[..12], commit);

    private BuildWork Work(string build) => new(TestEngine.Of<LandedWork>(_repo.Source), Build(build));

    private string Show(string build)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(_repo.Root, output, _repo.Source)
            .Show("TST-PL-1", TestEngine.Counting(_repo.Root, _repo.Source), _data.Path, Build(build)));
        return output.ToString().ReplaceLineEndings("\n");
    }

    private static string Holds(string build) => $"    Build {build[..12]} holds this work.\n";

    private static string Lacks(string build) => $"    Build {build[..12]} lacks this work: install first.\n";

    private BuildHolding? Of(BuildWork work, IRepository repository)
    {
        var state = new PlanLog(_repo.Root, One).State();
        return work.Of(repository, HumanSteps.Ticked(Plans.Read(One, Plan), state), state, "c");
    }

    /// <summary>The repository, telling of each question before it is put.</summary>
    private IRepository Watched(Action<string> asked)
    {
        var proxy = DispatchProxy.Create<IRepository, RecordingSourceControl.Recorder>();
        var recorder = (RecordingSourceControl.Recorder)(object)proxy;
        recorder.Target = Repository();
        recorder.Record = name =>
        {
            if (name != nameof(IRepository.MainRootFolder))
            {
                asked(name);
            }
        };
        return proxy;
    }

    [Fact]
    public void A_trial_is_told_whether_the_build_holds_the_landing_before_it_and_so_is_plan_show()
    {
        var before = _repo.Head();
        var landed = Land();
        var after = Commit("after");

        Assert.Contains($"These wait on you.\n  TST-PL-1c Try it\n{Holds(landed)}  salon plan done TST-PL-1c\n", Show(landed));
        Assert.Contains(Holds(after), Show(after));
        Assert.Contains(Lacks(before), Show(before));
    }

    [Fact]
    public void The_page_tells_it_of_the_step_that_waits_on_the_person_alone()
    {
        var landed = Land();
        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository(_key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
            TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), TimeProvider.System, _data.Path,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(_repo.Source), TestEngine.Of<TaskRecordsFactory>(_repo.Source),
            isRepository: Directory.Exists, builds: Work(landed));

        Assert.True(SpinWait.SpinUntil(() => { feed.Refresh(); return feed.Plans.Count == 1; }, TimeSpan.FromSeconds(30)));

        var steps = feed.Plans[0].Plan.Steps;
        Assert.Equal(new BuildHolding(landed[..12], true), steps.Single(step => step.Letter == "c").Build);
        Assert.All(steps.Where(step => step.Letter != "c"), step => Assert.Null(step.Build));
    }

    [Fact]
    public void A_build_that_holds_the_landing_and_not_the_mend_lacks_the_work()
    {
        var landed = Land();
        var mend = Commit("mend");
        Mend(mend);

        Assert.Contains(Lacks(landed), Show(landed));
        Assert.Contains(Holds(mend), Show(mend));
    }

    [Fact]
    public void A_squash_holds_the_landing_and_what_it_carried()
    {
        var landing = SquashedLanding.Of(_repo, One, "b");
        _repo.MoveBranch("tst/pl-1", _repo.MakeCommit("tst/pl-1", new Dictionary<string, string?> { [Document] = GateTicked }, "Tick"));

        Assert.Contains(Lacks(landing.From), Show(landing.From));
        Assert.Contains(Holds(landing.Squash), Show(landing.Squash));

        // A mend that the squash carried is behind no commit of main.
        Mend(landing.Stretch);
        Assert.Contains(Holds(landing.Squash), Show(landing.Squash));
    }

    [Fact]
    public void A_reverted_landing_is_not_among_the_work()
    {
        var head = _repo.Head();
        var reverted = _repo.MakeCommit(head, new Dictionary<string, string?> { ["src/reverted.txt"] = "x" }, "Reverted");
        Record(_repo, new LandingRejected { Gate = "b", Commit = reverted, Tag = "reverted", To = head });
        var landed = Land();

        Assert.Contains(Holds(landed), Show(landed));
    }

    [Fact]
    public void Nothing_is_said_of_a_commit_the_repository_does_not_have()
    {
        var landed = Land();
        Assert.DoesNotContain("Build ", Show(Nowhere));

        Mend(Nowhere);
        Assert.DoesNotContain("Build ", Show(landed));
    }

    [Theory]
    [InlineData(nameof(IRepository.Present))]
    [InlineData(nameof(IRepository.Behind))]
    public void A_git_failure_says_nothing_and_is_asked_again(string question)
    {
        var before = _repo.Head();
        Land();
        var work = Work(before);
        var failing = Watched(name =>
        {
            if (name == question)
            {
                throw new SourceControlException("git failed");
            }
        });

        Assert.Null(Of(work, failing));
        Assert.Equal(new BuildHolding(before[..12], false), Of(work, Repository()));
    }

    [Fact]
    public void An_answer_is_kept_until_the_work_changes()
    {
        var landed = Land();
        var work = Work(landed);
        var asked = 0;
        var repository = Watched(_ => asked++);
        Assert.True(Of(work, repository)!.Holds);
        var first = asked;

        Assert.True(Of(work, repository)!.Holds);
        Assert.Equal(first, asked);

        Mend(Commit("mend"));
        Assert.False(Of(work, repository)!.Holds);
        Assert.True(asked > first);
    }

    [Fact]
    public void Only_an_installed_build_that_tells_its_commit_is_one_to_ask_about()
    {
        var folder = Path.Combine(new InstalledBuilds(_data.Path).Versions, Nowhere[..12]);
        Assert.Null(Program.Running(Nowhere[..12], _data.Path));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, SalonHome.CompleteMarker), Nowhere + "\n");

        Assert.Equal(new RunningBuild(Nowhere[..12], Nowhere), Program.Running(Nowhere[..12], _data.Path));
        Assert.Null(Program.Running(SalonHome.Dev, _data.Path));
    }
}
