using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>What <c>sharedSubmodules</c> resolves to on a machine, and the starts it refuses.</summary>
public sealed class SharedSubmoduleStartTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();
    private readonly SimulatedTestRepo _library;
    private readonly TempFolder _data = new();

    public SharedSubmoduleStartTests()
    {
        _library = new SimulatedTestRepo(beside: _repo);
        _repo.Write(".gitmodules", "[submodule \"Modules/X\"]\n\tpath = Modules/X\n\turl = ../x\n");
        _repo.Commit("A submodule");
    }

    public void Dispose()
    {
        _library.Dispose();
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task A_task_starts_where_every_shared_submodule_has_its_library()
    {
        var consumer = List(_repo);
        var library = List(_library);
        Share("Modules/X", library.Key);

        var resolved = Assert.IsType<SharedSubmodules.Resolved>(Resolve(Setting("Modules/X", library.Key)));
        var result = await Start();

        Assert.Equal(consumer.Key, resolved.Consumer);
        Assert.Equal(new SharedLibrary("Modules/X", library.Path), Assert.Single(resolved.Libraries));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_task_does_not_start_in_a_repository_that_is_not_listed()
    {
        var library = List(_library);
        Share("Modules/X", library.Key);

        await Refused("Modules/X", library.Key, "is not on this machine's list");
    }

    [Fact]
    public async Task A_task_does_not_start_where_the_named_repository_is_not_listed()
    {
        List(_repo);
        Share("Modules/X", "elsewhere");

        await Refused("Modules/X", "elsewhere", "no repository of that key");
    }

    [Fact]
    public async Task A_task_does_not_start_where_the_named_repository_is_its_own()
    {
        var consumer = List(_repo);
        Share("Modules/X", consumer.Key);

        await Refused("Modules/X", consumer.Key, "this repository itself");
    }

    [Fact]
    public async Task A_task_does_not_start_where_the_library_has_no_configuration()
    {
        List(_repo);
        var library = List(_library);
        File.Delete(Path.Combine(_library.Root, SalonConfig.RelativePath));
        Share("Modules/X", library.Key);

        await Refused("Modules/X", library.Key, $"has no {SalonConfig.RelativePath}");
    }

    [Fact]
    public async Task A_task_does_not_start_where_the_path_is_no_submodule()
    {
        List(_repo);
        var library = List(_library);
        Share("Modules/Y", library.Key);

        await Refused("Modules/Y", library.Key, "no submodule of that path");
    }

    [Fact]
    public void A_list_that_cannot_be_read_is_a_reason_only_to_a_repository_that_opted_in()
    {
        File.WriteAllText(Path.Combine(_data.Path, RepositoryList.FileName), "not a list");

        var without = SharedSubmodules.Resolve(
            null, _repo.Root, new RepositoryList(_data.Path, _repo.Source), () => throw new InvalidOperationException(".gitmodules was read"));
        var with = Assert.IsType<SharedSubmodules.Unresolved>(Resolve(Setting("Modules/X", "x")));

        Assert.Null(without);
        Assert.Contains("Modules/X", with.Reason, StringComparison.Ordinal);
        Assert.Contains("is not valid", with.Reason, StringComparison.Ordinal);
    }

    private ListedRepository List(SimulatedTestRepo repo) => new RepositoryList(_data.Path, _repo.Source).Add(repo.Root);

    private static Dictionary<string, SharedSubmoduleConfig> Setting(string path, string key) =>
        new() { [path] = new() { Repository = key } };

    private void Share(string path, string key)
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { SharedSubmodules = Setting(path, key) });
        _repo.Commit("Share a submodule");
    }

    private SharedSubmodules? Resolve(Dictionary<string, SharedSubmoduleConfig> setting) => SharedSubmodules.Resolve(
        setting, _repo.Root, new RepositoryList(_data.Path, _repo.Source), () => File.ReadAllText(Path.Combine(_repo.Root, ".gitmodules")));

    private Task<TaskResult> Start()
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        driver.DataFolder = _data.Path;
        return driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
    }

    private async Task Refused(string path, string key, string why)
    {
        var message = (await Assert.ThrowsAsync<SalonSetupException>(Start)).Message;

        Assert.Contains($"'{path}'", message, StringComparison.Ordinal);
        Assert.Contains($"'{key}'", message, StringComparison.Ordinal);
        Assert.Contains(why, message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(_repo.TasksDirectory, "t")));
        Assert.Empty(_repo.SalonBranches());
    }
}
