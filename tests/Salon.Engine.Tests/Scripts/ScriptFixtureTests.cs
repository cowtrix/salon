using System.Buffers.Binary;
using System.Diagnostics;
using Xunit.Sdk;

namespace Salon.Engine.Tests.Scripts;

[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class ScriptFixtureTests(ScriptFixture scripts)
{
    private const string Bare = "<!doctype html><title>bare</title><body></body>";

    [Fact]
    public Task A_page_of_the_tests_own_imports_a_module_of_the_page_of_salon() => scripts.RunAsync(
        """
        <!doctype html><script type="module">
        import * as bar from '/bar.js';
        window.exported = ['open', 'start', 'stop'].map(name => typeof bar[name]).join();
        </script>
        """,
        async tab => Assert.Equal("function,function,function", (await tab.EvaluateAsync("window.exported"))?.ToString()));

    [Theory]
    [InlineData("<script>throw new Error('thrown on loading')</script>", "thrown on loading")]
    [InlineData("<script>console.error('written as an error')</script>", "written as an error")]
    [InlineData("<script>Promise.reject(new Error('never caught'))</script>", "never caught")]
    public async Task An_error_of_the_page_fails_the_test(string page, string said)
    {
        var failed = await Assert.ThrowsAsync<FailException>(() => scripts.RunAsync(page, _ => Task.CompletedTask));

        Assert.Contains(said, failed.Message);
    }

    [Fact]
    public async Task An_error_thrown_while_the_test_runs_fails_it_and_only_the_first_few_are_kept_each_cut_short()
    {
        var failed = await Assert.ThrowsAsync<FailException>(() => scripts.RunAsync(Bare, async tab =>
        {
            await tab.EvaluateAsync("setTimeout(() => { for (let i = 0; i < 9; i++) console.error(i + 'x'.repeat(500)); window.done = true; }, 0)");
            await tab.WaitUntilAsync("window.done", "the errors");
            await tab.WaitUntilAsync("true", "nothing");
            Assert.Equal(BrowserTab.MostErrors, tab.Errors.Count);
            Assert.All(tab.Errors, e => Assert.Equal(BrowserTab.LongestError, e.Length));
        }));

        Assert.StartsWith("The page threw:", failed.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Where_no_browser_is_found_a_test_fails_and_says_so()
    {
        var without = new ScriptFixture(() => null);

        var failed = await Assert.ThrowsAsync<FailException>(() => without.RunAsync(Bare, _ => Task.CompletedTask));

        Assert.Contains("No Edge or Chrome was found", failed.Message);
        await without.DisposeAsync();
    }

    [Fact]
    public async Task The_browser_is_shared_by_tests_and_goes_with_its_profile_when_the_fixture_does()
    {
        var own = new ScriptFixture();
        await own.RunAsync(Bare, _ => Task.CompletedTask);
        var browser = own.Browser!;
        await own.RunAsync(Bare, _ => Task.CompletedTask);
        Assert.Same(browser, own.Browser);
        Assert.True(Directory.Exists(browser.Profile));

        await own.DisposeAsync();

        Assert.Throws<ArgumentException>(() => Process.GetProcessById(browser.ProcessId));
        Assert.False(Directory.Exists(browser.Profile), $"{browser.Profile} is left.");
    }

    [Fact]
    public async Task A_browser_stopped_while_it_starts_is_ended_and_its_profile_discarded()
    {
        var executable = HeadlessBrowser.FindBrowser();
        Assert.True(executable is not null, "No Edge or Chrome was found on this machine.");
        var profile = Path.Combine(Path.GetTempPath(), $"salon-scripts-{Guid.NewGuid():N}");
        using var stop = new CancellationTokenSource();
        var process = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => HeadlessBrowser.StartAsync(
            executable, profile, p => { process = p.Id; stop.Cancel(); }, stop.Token));

        Assert.Throws<ArgumentException>(() => Process.GetProcessById(process));
        Assert.False(Directory.Exists(profile), $"{profile} is left.");
    }

    [Fact]
    public Task A_tab_is_new_to_each_test_and_takes_the_size_colour_scheme_and_motion_asked() => scripts.RunAsync(
        Bare,
        async tab =>
        {
            const string Seen = """
                [innerWidth, innerHeight, matchMedia('(prefers-color-scheme: dark)').matches,
                 matchMedia('(prefers-reduced-motion: reduce)').matches, sessionStorage.length].join()
                """;
            Assert.Equal("640,480,true,true,0", (await tab.EvaluateAsync(Seen))?.ToString());
            await tab.EvaluateAsync("sessionStorage.setItem('kept', 'here')");

            await tab.EmulateAsync(700, 500, dark: false, reducedMotion: false);

            await tab.WaitUntilAsync("innerWidth === 700", "the new width");
            Assert.Equal("700,500,false,false,1", (await tab.EvaluateAsync(Seen))?.ToString());
        },
        width: 640, height: 480, dark: true, reducedMotion: true);

    [Fact]
    public Task A_picture_is_of_the_window() => scripts.RunAsync(
        Bare,
        async tab =>
        {
            var png = await tab.PictureAsync();

            Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], png[..4]);
            Assert.Equal((320, 240), (BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4))));
        },
        width: 320, height: 240);

    [Fact]
    public Task A_wait_ends_when_its_condition_holds_and_else_says_what_was_awaited() => scripts.RunAsync(
        Bare,
        async tab =>
        {
            await tab.EvaluateAsync("setTimeout(() => window.late = { there: true }, 100)");
            // Until then the expression throws, which is not yet true.
            await tab.WaitUntilAsync("window.late.there", "the late thing");
            await tab.WaitUntilAsync("Promise.resolve(true)", "a promise");

            var never = await Assert.ThrowsAsync<TimeoutException>(() => tab.WaitUntilAsync("false", "the thing that never is", TimeSpan.FromSeconds(0.5)));
            Assert.Contains("the thing that never is", never.Message);
            var pending = await Assert.ThrowsAsync<TimeoutException>(() => tab.WaitUntilAsync("new Promise(() => {})", "an answer", TimeSpan.FromSeconds(0.5)));
            Assert.Contains("an answer", pending.Message);
            Assert.Equal("2", (await tab.EvaluateAsync("1 + 1"))?.ToString());
        });
}
