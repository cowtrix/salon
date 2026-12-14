using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>list_tasks and task_status say of a merged task whether its work is in the repository's last commit.</summary>
public class DeskMergedInLastCommitTests : IDisposable
{
    private const string InLast = "its work is in the last commit";
    private const string NotInLast = "its work is NOT in the last commit: a task starting now would not have it";
    private const string Unchecked = "whether its work is in the last commit could not be checked";

    private readonly SimulatedTestRepo _repo = new();
    private readonly FailingAfterOpen _source;
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "merged-" + Guid.NewGuid().ToString("N")[..12]);

    public DeskMergedInLastCommitTests()
    {
        _source = new FailingAfterOpen(_repo.Source);
        _room = TestEngine.DeskRoom(_data, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _source);
    }

    private readonly DeskRoom _room;

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private async Task<(string Before, string Id)> Started(bool approve)
    {
        var before = _repo.Head();
        var driver = _repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");
        var started = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        if (approve)
        {
            Assert.True((await driver.DecideAsync(started.TaskId, approve: true)).Merge!.Done);
        }

        return (before, started.TaskId);
    }

    private async Task<string> Call(string tool, params string[] select) =>
        (await _room.Tools(TestEngine.Conversations()).CallAsync(tool, select, CancellationToken.None)).Text;

    [Fact]
    public async Task A_merged_task_whose_work_is_in_the_last_commit_says_so()
    {
        var (_, id) = await Started(approve: true);

        var list = await Call(Desk.ListTasks);
        var status = await Call(Desk.TaskStatus, id);

        Assert.Contains($"merged into `main`; {InLast}", list);
        Assert.Contains($"merged into `main`; {InLast}.", status);
    }

    [Fact]
    public async Task A_merge_that_was_undone_says_its_work_is_not_in_the_last_commit()
    {
        var (before, id) = await Started(approve: true);
        _repo.MoveBranch("main", before);

        var list = await Call(Desk.ListTasks);
        var status = await Call(Desk.TaskStatus, id);

        Assert.Contains($"merged into `main`, but {NotInLast}", list);
        Assert.Contains($"merged into `main`, but {NotInLast}.", status);
        Assert.DoesNotContain(InLast + "\n", list + "\n");
    }

    [Fact]
    public async Task A_task_whose_merge_could_not_be_checked_says_so_and_not_that_it_is_not_in()
    {
        var (_, id) = await Started(approve: true);
        _source.Fail = true;

        var list = await Call(Desk.ListTasks);
        var status = await Call(Desk.TaskStatus, id);

        Assert.Contains($"merged into `main`; {Unchecked}", list);
        Assert.Contains($"merged into `main`; {Unchecked}.", status);
        Assert.DoesNotContain("NOT", list + status);
    }

    [Fact]
    public async Task A_task_that_is_not_merged_is_unchanged_and_asks_nothing_of_source_control()
    {
        var (_, id) = await Started(approve: false);
        _source.Fail = true;

        var list = await Call(Desk.ListTasks);
        var status = await Call(Desk.TaskStatus, id);

        Assert.Contains("| waiting on the user at a gate", list);
        Assert.DoesNotContain("last commit", list + status);
    }
}
