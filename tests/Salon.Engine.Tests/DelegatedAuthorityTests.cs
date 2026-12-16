using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class DelegatedAuthorityTests : IDisposable
{
    private const string Name = "writer";

    private static readonly string[] Broad = ["src/**", "notes/**"];

    private static readonly string[] Narrow = ["src/lib/**", "src/ok.txt"];

    private readonly SimulatedTestRepo _repo = new();

    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private void Define(string[] territory, string workflow = "direct")
    {
        _repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = territory } } });
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["{{workflow}}"], "cap": 1000000 }
            """);
        _repo.Commit($"define {string.Join(' ', territory)} {workflow}");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        var standing = activations.Look(repository, Name);
        // A narrowed grant holds as soon as it is committed.
        Assert.Empty(standing.Problems);
        if (!standing.Active)
        {
            Assert.Null(activations.Activate(repository, Name, standing.Difference!).Refusal);
        }
    }

    private Driver DriverWriting(params string[] paths)
    {
        var files = paths.ToDictionary(path => path, _ => "pass\n");
        var driver = _repo.Driver(new FakeProvider(Script(Passing with { Files = files })));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "delegated-tests"));
        return driver;
    }

    private Task<TaskResult> Delegate(params string[] paths) =>
        DriverWriting(paths).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });

    [Fact]
    public async Task A_broad_grant_does_not_widen_a_narrow_workflow()
    {
        Define(Broad);

        await Delegate("src/ok.txt", "notes/beyond.txt");

        Assert.Equal(["notes/beyond.txt"], _repo.Events("t").OfType<FilesPutBack>().Single().Paths);
        Assert.False(_repo.BranchHas(_repo.Branch("t"), "notes/beyond.txt"));
    }

    [Fact]
    public async Task A_narrow_grant_does_not_widen_to_a_broad_workflow()
    {
        Define(Narrow);

        await Delegate("src/ok.txt", "src/beyond.txt");

        Assert.Equal(["src/beyond.txt"], _repo.Events("t").OfType<FilesPutBack>().Single().Paths);
        Assert.False(_repo.BranchHas(_repo.Branch("t"), "src/beyond.txt"));
    }

    [Theory]
    [InlineData("notes/**", "direct", "could write nothing")]
    [InlineData("src/**", "docs", "may not run the workflow 'direct'")]
    public async Task A_task_with_no_authority_for_its_work_is_refused_before_anything_is_made(string territory, string workflow, string why)
    {
        Define([territory], workflow);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Delegate("src/ok.txt"));

        Assert.Contains(why, refused.Message);
        Assert.False(Directory.Exists(Path.Combine(_repo.TasksDirectory, "t")));
        Assert.False(File.Exists(Path.Combine(_repo.Root, "docs", "salon", "catalogue.json")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Authority_narrowed_or_revoked_before_landing_refuses_it_and_says_why(bool revoked)
    {
        Define(Broad);
        Assert.Equal(TaskOutcome.AwaitingGate, (await Delegate("src/ok.txt", "src/more.txt")).Outcome);
        if (revoked)
        {
            File.Delete(Path.Combine(_repo.Root, "docs", "salon", "specialists", $"{Name}.json"));
            _repo.Commit("revoke");
        }
        else
        {
            Define(Narrow);
        }

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => DriverWriting().DecideAsync("t", approve: true));

        Assert.Contains(revoked ? "Nothing may run on the Specialist writer" : "It has changed src/more.txt", refused.Message);
        Assert.False(_repo.BranchHas("main", "src/more.txt"));
        // The gate stays open, so the work can still be rejected.
        Assert.Equal(TaskOutcome.Rejected, (await DriverWriting().DecideAsync("t", approve: false)).Outcome);
    }
}
