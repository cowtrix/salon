using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

public sealed class LookPictureFeedTests
{
    internal static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 7];

    private static LookPicture Look(string name) => new(name, "/", "", 800, 600, false);

    /// <summary>A task whose author looked at pages: what its log records, and what <c>looks/</c> holds.</summary>
    internal static async Task<SimulatedTestRepo> LookedAsync(bool merged)
    {
        var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "r" });
        if (merged)
        {
            await driver.DecideAsync(task.TaskId, approve: true);
        }

        var log = new EventStore(Path.Combine(task.TaskDirectory, "events.jsonl"));
        var seq = repo.Events("r").Count;
        log.Append(new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "look", Seq = seq + 1 });
        log.Append(new ToolCallFinished
        {
            StepId = "implement",
            Attempt = 1,
            Call = seq + 1,
            ExitCode = 0,
            End = ToolCallFinished.Completed,
            Seq = seq + 2,
            Pictures = [Look("kept.png"), Look("gone.png"), Look("text.png"), Look("large.png"), Look("refused.png") with { NotKept = "It is more than 5 MB." }],
        });

        var looks = Directory.CreateDirectory(Path.Combine(task.TaskDirectory, "looks")).FullName;
        File.WriteAllBytes(Path.Combine(looks, "kept.png"), Png);
        File.WriteAllText(Path.Combine(looks, "text.png"), "no longer a picture");
        File.WriteAllBytes(Path.Combine(looks, "large.png"), [.. Png, .. new byte[FeedbackRules.PictureLimit]]);
        File.WriteAllBytes(Path.Combine(looks, "refused.png"), Png);
        File.WriteAllBytes(Path.Combine(looks, "planted.png"), Png);
        return repo;
    }

    private static FolderTaskFeed Opened(SimulatedTestRepo repo)
    {
        var feed = repo.Source.FeedOf(new FixedRepositories(new ListedRepository(repo.Key(), repo.Root)));
        feed.Open();
        return feed;
    }

    [Fact]
    public async Task A_kept_picture_of_a_finished_task_is_given_though_its_view_holds_no_transcript()
    {
        using var repo = await LookedAsync(merged: true);
        var feed = Opened(repo);
        Assert.True(feed.Find("r")!.Stripped);

        var picture = await feed.PictureAsync(feed.Only(), "r", "kept.png");

        Assert.Equal("image/png", picture?.Type);
        Assert.Equal(Png, picture?.Bytes);
    }

    [Theory]
    [InlineData("planted.png")]
    [InlineData("events.jsonl")]
    [InlineData("../events.jsonl")]
    [InlineData("..")]
    [InlineData("gone.png")]
    [InlineData("text.png")]
    [InlineData("large.png")]
    [InlineData("refused.png")]
    [InlineData("KEPT.PNG")]
    public async Task Nothing_is_given_for_a_name_that_is_not_a_kept_picture_of_the_task(string name)
    {
        using var repo = await LookedAsync(merged: false);
        var feed = Opened(repo);

        Assert.Null(await feed.PictureAsync(feed.Only(), "r", name));
    }

    [Fact]
    public async Task Nothing_is_given_for_a_repository_that_is_not_listed_or_a_task_it_does_not_hold()
    {
        using var repo = await LookedAsync(merged: false);
        var feed = Opened(repo);

        Assert.Null(await feed.PictureAsync("another", "r", "kept.png"));
        Assert.Null(await feed.PictureAsync(feed.Only(), "another", "kept.png"));
    }
}

/// <summary>The route the page asks, on the real server. The task is at its gate, so no sweep takes its pictures.</summary>
[Trait("Tier", "process")]
public sealed class LookPictureRouteTests
{
    [Fact]
    public async Task A_kept_picture_is_served_as_a_png_and_every_other_request_is_not_found()
    {
        using var repo = await LookPictureFeedTests.LookedAsync(merged: false);
        using var temp = new TempFolder();
        await using var app = HostApp.Build(Served.With(FixedRepositories.Of(repo.Root, repo.Source), repo.Source, data: temp.Path), port: 0);
        await app.StartAsync();
        var feed = app.Services.GetRequiredService<FolderTaskFeed>();
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, "the task to be read");
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var task = $"looks/{repo.Key()}/r";

        using var kept = await http.GetAsync($"{task}/kept.png");

        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        Assert.Equal("image/png", kept.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", Assert.Single(kept.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(kept.Headers.CacheControl?.NoStore);
        Assert.Equal("same-origin", Assert.Single(kept.Headers.GetValues("Cross-Origin-Resource-Policy")));
        Assert.Equal(LookPictureFeedTests.Png, await kept.Content.ReadAsByteArrayAsync());

        // The dots are escaped with their separator, or the client would fold them away before sending.
        string[] refused = [$"{task}/events.jsonl", $"{task}/..%2Fevents.jsonl", $"{task}/..%5Cevents.jsonl", $"{task}/planted.png", "looks/unlisted/r/kept.png"];
        foreach (var path in refused)
        {
            using var response = await http.GetAsync(path);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{path} answered {response.StatusCode}");
        }

        await app.StopAsync();
    }
}
