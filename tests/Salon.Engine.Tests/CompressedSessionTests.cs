using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class CompressedSessionTests : IDisposable
{
    private static readonly Workflow Writing = new()
    {
        Id = "writing",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["docs/notes/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review it.", Model = "verifier", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private readonly TempFolder _sessions = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { AuthorSessions = "compressed" });

    public void Dispose()
    {
        _repo.Dispose();
        _sessions.Dispose();
    }

    private FakeProvider Provider(FakeAttempt first, params FakeCompression[] compressions) => new(new FakeScript
    {
        Sessions = _sessions.Path,
        Compressions = [.. compressions],
        Steps =
        {
            ["implement"] = [first, Wrote("b")],
            ["review"] = [new FakeAttempt()],
        },
    });

    private static FakeAttempt Wrote(string text) => new() { Files = { [$"docs/notes/{text}.txt"] = text } };

    private static FakeAttempt Large => Wrote("a") with { SessionTokens = StepSessions.CompressionLine, Totals = new(10, 20, 30, 40) };

    private static StepRequest[] Authored(FakeProvider provider) => [.. provider.Requests.Where(r => r.StepId == "implement")];

    private async Task SendBack(FakeProvider provider, string id = "t")
    {
        var driver = _repo.Driver(provider);
        await driver.StartAsync(Writing, new TaskOptions { TaskId = id, Description = "Write the notes." });
        await driver.SendBackAsync(id, "Say more.");
    }

    private IEnumerable<T> Events<T>() => _repo.Events("t").OfType<T>();

    private UsageReported Compressing() => Assert.Single(Events<UsageReported>(), u => u.Compression);

    [Fact]
    public async Task A_large_session_is_compressed_before_the_author_sent_back_goes_on_in_it_and_is_told_the_whole_task()
    {
        var provider = Provider(Large, new FakeCompression { Totals = new(12, 50, 130, 45), TokensAfter = 9_000 });

        await SendBack(provider);

        var runs = Authored(provider);
        var (request, words) = Assert.Single(provider.Compressions);
        Assert.Equal(new StepSession(runs[0].Session!.SessionId, First: false), request.Session);
        Assert.Equal(runs[1].Session, request.Session);
        Assert.Equal((runs[1].WorkingDirectory, runs[1].Model), (request.WorkingDirectory, request.Model));
        Assert.Equal(Texts.Template("keep-on-compression").Trim(), words.Trim());
        Assert.Contains("Write the notes.", runs[1].Prompt);
        Assert.Contains("Say more.", runs[1].Prompt);

        var compressed = Assert.Single(Events<SessionCompressed>());
        Assert.Equal(("requested", 150_000L, 9_000L), (compressed.Trigger, compressed.TokensBefore, compressed.TokensAfter));
        Assert.Empty(Events<SessionCompressionFailed>());

        // What the totals grew by: all that was written counts as written for five minutes.
        var used = Compressing();
        Assert.Equal((2 + 30 + 100L, 100L, 5L, false), (used.InputTokens, used.CachedInputTokens, used.OutputTokens, used.AtLeast));
        Assert.Equal((30L, 0L, null, null), (used.FiveMinuteWriteTokens, used.HourWriteTokens, used.KeptFor, used.SessionTokens));
        Assert.Equal(new SessionTotals(12, 50, 130, 45), used.Totals);
        // Another setting than trial records no arm.
        Assert.All(Events<StepStarted>(), s => Assert.Null(s.Arm));
    }

    [Theory]
    [InlineData(TrialArm.Fresh, false, false)]
    [InlineData(TrialArm.Kept, true, false)]
    [InlineData(TrialArm.Compressed, true, true)]
    public async Task Under_trial_a_tasks_attempts_run_as_its_arm_does_and_each_authors_start_records_it(TrialArm arm, bool goesOn, bool compresses)
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { AuthorSessions = "trial" });
        var id = Enumerable.Range(0, 100).Select(n => $"t{n}").First(t => StepSessions.Arm(t) == arm);
        var provider = Provider(Large, new FakeCompression { Totals = new(12, 50, 130, 45) });

        await SendBack(provider, id);

        Assert.Equal(goesOn, Authored(provider)[1].Session is { First: false });
        Assert.Equal(compresses, provider.Compressions.Count > 0);
        var starts = _repo.Events(id).OfType<StepStarted>().ToList();
        Assert.Equal([arm, arm], starts.Where(s => s.StepId == "implement").Select(s => s.Arm!.Value));
        Assert.All(starts.Where(s => s.StepId != "implement"), s => Assert.Null(s.Arm));
    }

    [Fact]
    public async Task Under_trial_the_arm_is_recorded_where_the_provider_cannot_go_on_in_a_session()
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { AuthorSessions = "trial" });
        var id = Enumerable.Range(0, 100).Select(n => $"t{n}").First(t => StepSessions.Arm(t) == TrialArm.Kept);
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Wrote("a")], ["review"] = [new FakeAttempt()] } });

        await _repo.Driver(new CannotResume(provider)).StartAsync(Writing, new TaskOptions { TaskId = id });

        var start = Assert.Single(_repo.Events(id).OfType<StepStarted>(), s => s.StepId == "implement");
        Assert.Equal((TrialArm.Kept, null), (start.Arm, start.Session));
    }

    private sealed class CannotResume(FakeProvider provider) : IAgentProvider
    {
        public string Name => provider.Name;
        public ProviderCapabilities Capabilities => provider.Capabilities & ~ProviderCapabilities.Resume;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            provider.RunStepAsync(request, cancellationToken);
    }

    [Theory]
    [InlineData(149_999)]
    [InlineData(0)]
    public async Task A_session_under_the_line_or_of_unknown_size_is_gone_on_in_as_it_is(long size)
    {
        var provider = Provider(Wrote("a") with { SessionTokens = size });

        await SendBack(provider);

        Assert.Empty(provider.Compressions);
        Assert.False(Authored(provider)[1].Session!.First);
        Assert.DoesNotContain("Write the notes.", Authored(provider)[1].Prompt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("the run broke")]
    public async Task A_compression_that_compresses_nothing_is_recorded_and_the_author_goes_on_uncompressed(string? thrown)
    {
        var provider = Provider(Large, new FakeCompression { Refused = true, Throw = thrown });

        await SendBack(provider);

        var failed = Assert.Single(Events<SessionCompressionFailed>());
        Assert.Equal(("implement", 2), (failed.StepId, failed.Attempt));
        Assert.Contains(thrown ?? "/compact isn't available", failed.Reason);
        Assert.Empty(Events<SessionCompressed>());
        // Neither run gave figures, so the call may have used tokens.
        Assert.True(Compressing().AtLeast);
        Assert.DoesNotContain("Write the notes.", Authored(provider)[1].Prompt);
        Assert.Contains("Say more.", Authored(provider)[1].Prompt);
        Assert.All(Events<StepFinished>().Where(f => f.StepId == "implement"), f => Assert.True(f.Succeeded));
    }

    [Fact]
    public async Task A_run_that_compressed_and_then_broke_leaves_a_summary_so_the_author_is_told_the_whole_task()
    {
        var provider = Provider(Large, new FakeCompression { Throw = "the run broke" });

        await SendBack(provider);

        Assert.Empty(Events<SessionCompressionFailed>());
        Assert.Contains("Write the notes.", Authored(provider)[1].Prompt);
        // It gave no figures, and it did use tokens.
        Assert.True(Compressing().AtLeast);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Where_the_totals_are_known_on_one_side_only_the_sessions_totals_are_not_the_calls(bool knownBefore)
    {
        var first = knownBefore ? Large : Large with { Totals = null };
        var provider = Provider(first, new FakeCompression { Totals = knownBefore ? null : new(500, 600, 700, 800) });

        await SendBack(provider);

        var used = Compressing();
        Assert.Equal((0L, 0L, true), (used.InputTokens, used.OutputTokens, used.AtLeast));
    }
}
