using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.CheckQueueTests;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

// Each needs a real command: a started process for the claim to attach to, the real runner's guard around
// telling the queue of it, or its output read through the shell.
[Trait("Tier", "process")]
public class CheckQueueGitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static readonly string Lines = OperatingSystem.IsWindows()
        ? "for /L %i in (1,1,1000) do @echo 0123456789012345678901234567890123456789"
        : "for i in $(seq 1000); do echo 0123456789012345678901234567890123456789; done";

    private static async Task<IReadOnlyList<TaskEvent>> Run(TestRepo repo, IResourceQueue? queue)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Resources = queue;
        var result = await driver.StartAsync(Direct, new TaskOptions());
        return repo.Events(result.TaskId);
    }

    [Fact]
    public async Task A_check_claims_attaches_and_releases_after_it_exits()
    {
        using var repo = new TestRepo(WithBuild(DefaultConfig, "git --version", Small));
        var queue = new FakeQueue();

        var events = await Run(repo, queue);

        var request = Assert.Single(queue.Requests);
        Assert.Equal("check", request.Step);
        Assert.Equal(Small, request.Claim);
        Assert.Equal("git --version", request.Command);
        var claim = Assert.Single(queue.Claims);
        Assert.Equal(1, claim.Disposed);
        Assert.NotNull(claim.Attached);
        Assert.All(events.OfType<CheckResult>(), c => Assert.Equal(0, c.ExitCode));
    }

    [Fact]
    public async Task The_claim_is_released_when_telling_the_queue_of_the_command_throws()
    {
        using var repo = new TestRepo(WithBuild(DefaultConfig, "git --version", Small));
        var queue = new FakeQueue { Throws = true };

        var events = await Run(repo, queue);

        Assert.Equal(0, events.OfType<CheckResult>().First().ExitCode);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task A_check_keeps_all_its_output_and_a_tool_call_clips_it()
    {
        using var repo = new TestRepo(WithBuild(DefaultConfig, Lines, null));

        var events = await Run(repo, null);

        var output = events.OfType<CheckResult>().First(c => c.Name == "build").Output;
        Assert.True(output.Length > 30_000, $"{output.Length} characters");
        Assert.DoesNotContain("characters removed", output);

        var clipped = await ToolProcess.RunShellAsync(Lines, repo.Root, TimeSpan.FromMinutes(1), CancellationToken.None, new Salon.SourceControl.GitSourceControl());
        Assert.Contains("characters removed", clipped.Output);
        Assert.True(clipped.Output.Length < 21_000);
    }
}
