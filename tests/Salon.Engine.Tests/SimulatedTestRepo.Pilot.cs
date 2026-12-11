using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>
/// What the first moved Driver tests (DriverTests, the address start tests, ResumeTests, SummaryTests) ask of the
/// simulated repository: the helpers of the git-based test repository written out, and salon-worded questions where
/// those tests called git.
/// </summary>
internal sealed partial class SimulatedTestRepo
{
    private const int Attempts = 12;

    /// <summary>The check that fails with an exit code of 7 and the word boom, as the git-based helper has it.</summary>
    public static readonly string FailingCheck = OperatingSystem.IsWindows() ? "echo boom & exit /b 7" : "echo boom; exit 7";

    /// <summary>
    /// The implement step's attempts, the last repeated for the attempts past the end. A step that changes nothing
    /// fails, so a repeat of what an earlier attempt wrote gets trailing newlines to be a change.
    /// </summary>
    public static FakeScript Script(params FakeAttempt[] implementAttempts)
    {
        var padded = implementAttempts.Length == 0
            ? []
            : implementAttempts.Concat(Enumerable.Repeat(implementAttempts[^1], Math.Max(0, Attempts - implementAttempts.Length))).ToArray();
        var seen = new HashSet<(string, string)>();
        var attempts = new List<FakeAttempt>();
        for (var i = 0; i < padded.Length; i++)
        {
            var attempt = padded[i];
            var files = attempt.Files.ToDictionary(file => file.Key, file => seen.Contains((file.Key, file.Value)) ? file.Value + new string((char)10, i) : file.Value);
            foreach (var file in files)
            {
                seen.Add((file.Key, file.Value));
            }

            attempts.Add(attempt with { Files = files });
        }

        return new() { Steps = { ["implement"] = attempts } };
    }

    public static FakeAttempt Writes(string path, string content, long tokens = 0) =>
        new() { Files = { [path] = content }, InputTokens = tokens };

    public static FakeAttempt Passing => Writes("src/ok.txt", "pass");

    public static FakeAttempt Failing => Writes("src/ok.txt", "nope");

    /// <summary>
    /// A working copy at the checked-out commit with the repository it belongs to, for what a step's tools are given.
    /// Its folder is inside <see cref="Root"/>, so that it goes with the repository.
    /// </summary>
    public (IRepository Repository, WorkingCopy Copy) AddCopy() =>
        (_repository, _repository.AddWorkingCopy(Path.Combine(Root, "copy-" + Guid.NewGuid().ToString("N")[..8]), _repository.Head()));

    /// <summary>The id a branch is at, answered through the contract.</summary>
    public string Rev(string branch) => _repository.ResolveBranch(branch);

    /// <summary>The name of the branch checked out in the main checkout; null when none is.</summary>
    public string? CheckedOutBranch() => _repository.CheckedOutBranch();

    /// <summary>Whether the commit checked out in the main checkout has a file.</summary>
    public bool HeadHas(string path) => _repository.FileExistsAt(_repository.Head(), path);

    /// <summary>The tree id of the commit before a branch's last one (the first parent); see <see cref="Tree"/>.</summary>
    public string TreeBefore(string branch) =>
        TreeOfCommit(_repository.Describe(_repository.ResolveBranch(branch)).Parents[0]);

    /// <summary>
    /// The subjects of the commits on <paramref name="branch"/> that <paramref name="of"/> does not have, newest first
    /// along the first parents, as a log of <c>of..branch</c> shows them for a branch that has no merge.
    /// </summary>
    public string[] SubjectsAhead(string branch, string of)
    {
        var other = _repository.ResolveBranch(of);
        var subjects = new List<string>();
        var commit = _repository.ResolveBranch(branch);
        while (!_repository.IsAncestor(commit, other))
        {
            var info = _repository.Describe(commit);
            subjects.Add(info.Subject);
            commit = info.Parents[0];
        }

        return [.. subjects];
    }

    /// <summary>Deletes the record of the highest address numbers given, which the repository keeps apart from its files.</summary>
    public void DeleteCatalogueMark()
    {
        var mark = Path.Combine(_repository.SharedFolder, "catalogue-mark.json");
        if (File.Exists(mark))
        {
            File.Delete(mark);
        }
    }

    /// <summary>Makes a branch at the checked-out commit, as a test that stands in the way of a task's branch does.</summary>
    public void CreateBranch(string branch) => _repository.CreateBranch(branch, _repository.Head());

    /// <summary>Gives a branch another name: made at the same commit, and the old name deleted.</summary>
    public void RenameBranch(string from, string to)
    {
        var at = _repository.ResolveBranch(from);
        _repository.CreateBranch(to, at);
        _repository.DeleteBranch(from, at);
    }
}

/// <summary>
/// Answers the checks of a configuration without a process. The test check of the default configuration is answered
/// as the shell's search would: it passes when <c>src/ok.txt</c> in the folder it runs in holds the word pass, so a
/// task whose attempts fail and then pass sees both; every other line is answered from the table, <c>echo ok</c> (the
/// default build check) being answered as passing unless the table says otherwise.
/// </summary>
internal sealed class SimulatedChecks : ICommandRunner
{
    public SimulatedChecks(TableCommandRunner? table = null)
    {
        Table = table ?? new TableCommandRunner();
        Table.Answers("echo ok", 0, "ok");
    }

    /// <summary>The table the other lines are answered from, which also records what was asked of it.</summary>
    public TableCommandRunner Table { get; }

    public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
    {
        if (request.CommandLine != SimulatedTestRepo.PassingTest)
        {
            return Table.RunAsync(request, cancellationToken);
        }

        var file = Path.Combine(request.WorkingDirectory, "src", "ok.txt");
        var found = File.Exists(file) && File.ReadAllText(file).Contains("pass", StringComparison.Ordinal);
        return Task.FromResult(new ToolProcessResult(found ? 0 : 1, found ? "pass\n" : "", TimeSpan.Zero, ToolProcessEnd.Completed));
    }
}

/// <summary>A Driver over the simulation with its checks answered by <see cref="SimulatedChecks"/>.</summary>
internal static class SimulatedTestRepoPilotDrivers
{
    public static Driver DriverWithChecks(this SimulatedTestRepo repo, FakeProvider provider, SimulatedChecks? checks = null)
    {
        var driver = repo.Driver(provider);
        driver.Commands = checks ?? new SimulatedChecks();
        return driver;
    }

    /// <summary>Has a plan's checks answered by <see cref="SimulatedChecks"/>.</summary>
    public static void AnswerChecks(this PlanScheduler scheduler) => scheduler.Commands = new SimulatedChecks();
}
