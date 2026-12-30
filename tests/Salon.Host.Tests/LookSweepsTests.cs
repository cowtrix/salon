using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

[Trait("Tier", "process")]
public sealed class LookSweepsTests
{
    [Fact]
    public async Task The_server_removes_the_pictures_that_are_due_as_it_starts()
    {
        using var repo = new SimulatedTestRepo();
        using var temp = new TempFolder();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass"))));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        await driver.DecideAsync(task.TaskId, approve: true);
        var looks = Directory.CreateDirectory(Path.Combine(task.TaskDirectory, "looks")).FullName;
        File.WriteAllText(Path.Combine(looks, "1-1.png"), "a picture");

        await using var app = HostApp.Build(Served.With(FixedRepositories.Of(repo.Root, repo.Source), repo.Source, data: temp.Path), port: 0);
        await app.StartAsync();

        Until.True(() => !Directory.Exists(looks), "the pictures to be removed");
        await app.StopAsync();
    }
}
