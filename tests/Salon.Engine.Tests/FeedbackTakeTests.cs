using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Engine.Tests;

public sealed class FeedbackTakeTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();

    /// <summary>A new store each time, so that what one wrote is what the next reads.</summary>
    private FeedbackStore Store => new(_home, TimeProvider.System);

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_home))
        {
            Directory.Delete(_home, true);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_key_and_a_path_each_name_the_repository_in_place_of_another_and_none_takes_the_name_away(bool byKey)
    {
        var listed = List();
        Store.NameReadingRepository(Elsewhere("another"));

        var taken = await Salon("feedback", "take", byKey ? listed.Key : listed.Path);

        Assert.True(taken.ExitCode == Program.Ok, taken.Output);
        Assert.Contains(listed.Path, taken.Output);
        Assert.Equal(listed, Store.ReadingRepository());

        for (var again = 0; again < 2; again++)
        {
            var none = await Salon("feedback", "take", "none");

            Assert.True(none.ExitCode == Program.Ok, none.Output);
            Assert.Null(Store.ReadingRepository());
        }
    }

    [Theory]
    [InlineData("unlisted")]
    // A folder that is there, and is not on the list.
    [InlineData(".")]
    public async Task An_unlisted_repository_is_refused_and_the_earlier_name_stays(string unlisted)
    {
        List();
        Store.NameReadingRepository(Elsewhere("earlier"));

        var (exit, output) = await Salon("feedback", "take", unlisted);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains($"'{unlisted}' is not on the list", output);
        Assert.Equal(Elsewhere("earlier"), Store.ReadingRepository());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_agent_in_a_step_may_neither_name_a_repository_nor_take_the_name_away(bool naming)
    {
        var listed = List();
        Store.NameReadingRepository(Elsewhere("earlier"));

        var (exit, output) = await InProcessSalon.RunAsync(
            _home, _home, _repo.Source,
            services => services.AddSingleton<Variables>(new Variables(name => name == StepMark.Variable ? StepMark.Value : null)),
            "feedback", "take", naming ? listed.Key : "none");

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal("salon feedback take is the person's to run, and this is inside a task's step: SALON_STEP is set.", output.Trim());
        Assert.Equal(Elsewhere("earlier"), Store.ReadingRepository());
    }

    // What an agent may read rests on this name, so a fault must not pass for an answer.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_name_that_cannot_be_read_is_not_taken_for_none(bool folderInItsPlace)
    {
        var file = Path.Combine(_home, FeedbackStore.FolderName, FeedbackStore.ReadingRepositoryFileName);
        Directory.CreateDirectory(folderInItsPlace ? file : Path.GetDirectoryName(file)!);
        if (!folderInItsPlace)
        {
            File.WriteAllText(file, "");
        }

        Assert.Throws<FeedbackException>(() => Store.ReadingRepository());

        if (folderInItsPlace)
        {
            var (exit, output) = await Salon("feedback", "take", "none");

            Assert.Equal(Program.SetupFailed, exit);
            Assert.StartsWith("The feedback in ", output);
        }
    }

    private ListedRepository List() => new RepositoryList(_home, _repo.Source).Add(_repo.Root);

    private ListedRepository Elsewhere(string key) => new(key, Path.Combine(_home, key));

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments)
    {
        Directory.CreateDirectory(_home);
        return InProcessSalon.RunAsync(_home, _home, _repo.Source, arguments);
    }
}
