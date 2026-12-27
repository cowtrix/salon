using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>What the kept observation of Specialists reads again, and that no change made beside it is missed.</summary>
public sealed class SpecialistObservationTests : IDisposable
{
    private static readonly string[] Names = ["a", "b", "c"];

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    };

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _one = new(Config);
    private readonly SimulatedTestRepo _two;
    private readonly SpecialistObservations _observations;
    private readonly Clock _clock = new();

    public SpecialistObservationTests()
    {
        _observations = new(_clock);
        _two = new(Config, beside: _one);
        foreach (var repo in new[] { _one, _two })
        {
            repo.ConfigureUserName("test");
            foreach (var name in Names)
            {
                Define(repo, name, "Move the data.");
            }

            repo.Commit("define");
            foreach (var name in Names)
            {
                Assert.Null(Activations.Activate(Open(repo), name, Activations.Look(Open(repo), name).Difference!).Refusal);
            }
        }
    }

    public void Dispose()
    {
        _two.Dispose();
        _one.Dispose();
        _data.Dispose();
    }

    [Fact]
    public void A_second_reading_of_the_page_with_nothing_changed_loads_no_definition_and_neither_opens_nor_locks_the_activations()
    {
        var pictures = TestEngine.Of<SpecialistPictures>(_one.Source, _clock);
        void Page()
        {
            foreach (var (key, repo) in new[] { ("one", _one), ("two", _two) })
            {
                // Each has its activation waiting for a turn.
                Assert.All(pictures.Read(_data.Path, key, repo.Root), p => Assert.NotEmpty(p.Reasons));
            }
        }

        Assert.NotEmpty(Counted(Page));

        Assert.Empty(Counted(Page));
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("resume")]
    [InlineData("archive")]
    [InlineData("confirm")]
    [InlineData("decline")]
    public void A_move_made_through_another_instance_is_seen_at_the_next_look(string move)
    {
        var controls = new SpecialistControls(_data.Path, "one", TestEngine.Of<LandedWork>(_one.Source));
        if (move == "resume")
        {
            Assert.Null(controls.Pause(Open(_one), "a").Refusal);
        }

        if (move is "confirm" or "decline")
        {
            Define(_one, "a", "Write the pages.");
            _one.Commit("another goal");
        }

        // Looked until one is kept: the first may write.
        Look(_one);
        var shown = Look(_one).Of("a").Standing.Difference;

        var repository = Open(_one);
        var refusal = move switch
        {
            "pause" => controls.Pause(repository, "a").Refusal,
            "resume" => controls.Resume(repository, "a").Refusal,
            "archive" => controls.Archive(repository, "a").Refusal,
            "confirm" => Activations.Confirm(repository, "a", shown!).Refusal,
            _ => Activations.Decline(repository, "a", shown!).Refusal,
        };
        Assert.Null(refusal);

        var after = Look(_one).Of("a").Standing;
        Assert.True(move switch
        {
            "pause" => after.Paused,
            "resume" => !after.Paused,
            "archive" => after.Archived,
            "confirm" => after.Effective!.Definition.Goal == "Write the pages.",
            _ => after.Declined,
        });
    }

    [Fact]
    public void A_write_that_lands_between_the_stamp_and_the_reading_is_seen_at_the_next_look()
    {
        var written = false;
        SpecialistActivations.Counting.Value = read =>
        {
            // The stamp is taken and the lock is not.
            if (read == SpecialistRead.Lock && !written)
            {
                written = true;
                Pause("a");
            }
        };
        Look(_one);
        SpecialistActivations.Counting.Value = null;

        Assert.True(written);
        Assert.Contains(SpecialistRead.File, Counted(() => Assert.True(Look(_one).Of("a").Standing.Paused)));
    }

    [Fact]
    public void A_look_that_writes_is_not_kept_so_a_write_beside_it_is_seen_at_the_next_look()
    {
        // A definition that is gone withdraws what was accepted, which the look itself writes.
        File.Delete(Path.Combine(_one.Root, Definition("b")));
        _one.Commit("b is gone");
        Assert.Null(Look(_one).Of("b").Standing.Effective);

        Assert.Contains(SpecialistRead.File, Counted(() => Look(_one)));
        Assert.Empty(Counted(() => Look(_one)));
    }

    [Fact]
    public void A_write_is_dated_after_the_file_it_replaces_however_coarse_the_clock()
    {
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var later = new DateTime(2100, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(file, later);

        Pause("a");

        Assert.True(File.GetLastWriteTimeUtc(file) > later);
    }

    [Fact]
    public void A_write_for_one_repository_makes_the_other_read_the_file_and_load_no_definition()
    {
        // Looked until both are kept: the first looks may write.
        foreach (var repo in new[] { _one, _two, _one, _two })
        {
            Look(repo);
        }

        Pause("a");
        var counted = Counted(() => Look(_two));

        Assert.Contains(SpecialistRead.File, counted);
        Assert.Contains(SpecialistRead.Lock, counted);
        Assert.DoesNotContain(SpecialistRead.Definitions, counted);
    }

    [Fact]
    public void A_write_that_keeps_the_length_and_date_of_the_activations_is_seen_a_minute_later()
    {
        Look(_one);
        Look(_one);
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var date = File.GetLastWriteTimeUtc(file);
        var text = File.ReadAllText(file);
        File.WriteAllText(file, text.Replace("\"paused\": false", "\"paused\": true ", StringComparison.Ordinal));
        File.SetLastWriteTimeUtc(file, date);
        Assert.False(Look(_one).Of("a").Standing.Paused);

        _clock.Now += TimeSpan.FromMinutes(1);

        Assert.True(Look(_one).Of("a").Standing.Paused);
    }

    [Fact]
    public void A_second_round_with_nothing_changed_loads_no_definition_and_neither_opens_nor_locks_the_activations()
    {
        var services = Services();
        var one = News(services, "one", _one);
        var two = News(services, "two", _two);
        void Round() => Assert.Equal(Names.Concat(Names), Due(one).Concat(Due(two)));

        Round();

        Assert.Empty(Counted(Round));
        Assert.Empty(Counted(() => Assert.False(one.SpecialistHeld("a"))));
    }

    [Fact]
    public void A_round_with_a_specialist_waiting_at_its_cap_loads_no_definition_and_neither_opens_nor_locks_the_activations()
    {
        var news = News(Services(), "one", _one);
        Assert.Equal(Names, Due(news));

        var folder = SpecialistRoom.Folder(_data.Path, "one", "a");
        Directory.CreateDirectory(folder);
        var log = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        log.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = _clock.Now });
        log.Append(new TurnUsage { Turn = 1, InputTokens = 2_000_000, OutputTokens = 0, Seq = 2, At = _clock.Now });

        Assert.Empty(Counted(() => Assert.Equal(["b", "c"], Due(news))));
    }

    [Fact]
    public void What_the_page_or_the_plan_runner_has_read_the_other_does_not_read_again()
    {
        var services = Services();
        var pictures = services.GetRequiredService<SpecialistPictures>();

        pictures.Read(_data.Path, "one", _one.Root);
        Assert.Empty(Counted(() => Due(News(services, "one", _one))));

        Due(News(services, "two", _two));
        Assert.Empty(Counted(() => pictures.Read(_data.Path, "two", _two.Root)));
    }

    [Fact]
    public void A_commit_no_listener_hears_is_kept_once_and_gives_no_turn()
    {
        var news = News(Services(), "one", _one);
        Settle(news);

        _one.Write("src/unheard.txt", "u\n");
        _one.Commit("unheard");

        Assert.Contains(SpecialistRead.Lock, Counted(() => Assert.Empty(Due(news))));
        Assert.Empty(Counted(() => Assert.Empty(Due(news))));
        Assert.Equal(Open(_one).Head(), Activations.Holding(Open(_one), "a", (_, record, _) => ((SpecialistActivation?)null, record!.Inbox!.Cursor.Revision)));
    }

    [Fact]
    public void After_quiet_rounds_a_commit_a_listener_hears_earns_one_turn()
    {
        var news = News(Services(), "one", _one);
        Settle(news);

        _one.Write("src/watched/b.txt", "b\n");
        _one.Commit("heard");

        Assert.Equal(Names, Due(news));
        Settle(news);
    }

    [Fact]
    public async Task After_quiet_rounds_a_line_in_its_own_tasks_log_and_the_end_of_a_task_waited_on_each_earn_one_turn()
    {
        var news = News(Services(), "one", _one);
        Settle(news);
        var events = new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_one.Source));

        var own = await Started("own", "a");
        // That its task started is kept, and alone gives no turn.
        Assert.Empty(Due(news));
        Assert.Empty(Counted(() => Assert.Empty(Due(news))));

        await own.DecideAsync("own", approve: false);
        Assert.Equal(["a"], Due(news));
        Settle(news);

        var other = await Started("other", specialist: null);
        var task = TaskState.Fold(TaskArchive.OfMain(Open(_one)).Events("other").ReadFrom(0).Events).Address!;
        Assert.True(events.Wait(Open(_one), "b", task, drop: false).Done);
        Settle(news);

        await other.DecideAsync("other", approve: false);
        Assert.Equal(["b"], Due(news));
        Settle(news);
    }

    [Fact]
    public void After_quiet_rounds_feedback_that_comes_due_by_time_earns_one_turn()
    {
        var store = new FeedbackStore(_data.Path, _clock);
        store.NameReadingRepository(new ListedRepository("one", _one.Root));
        var news = News(Services(), "one", _one);
        Settle(news);

        store.Add(new FeedbackDraft(FeedbackKind.DesignIdea, "a wish", "1.0"));
        Assert.Empty(Due(news));
        Assert.Empty(Counted(() => Assert.Empty(Due(news))));

        _clock.Now += TimeSpan.FromMinutes(10);
        Assert.Equal(["a"], Due(news));
        Settle(news);
    }

    private SpecialistActivations Activations => new(_data.Path);

    private IServiceProvider Services() => TestEngine.Of<IServiceProvider>(_one.Source, _clock);

    private OwnerNews News(IServiceProvider services, string key, SimulatedTestRepo repo) =>
        services.GetRequiredService<OwnerNewsFactory>().For(_data.Path, key, repo.Root);

    private static string[] Due(OwnerNews news) => [.. news.SpecialistTurnsDue().Select(d => d.Name)];

    /// <summary>Has every turn due in the first repository taken and handled, and rounds made until one is quiet.</summary>
    private void Settle(OwnerNews news)
    {
        var events = new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_one.Source));
        foreach (var name in Due(news))
        {
            events.Handled(Open(_one), name, events.Take(Open(_one), name)!.Number);
        }

        Assert.Empty(Due(news));
        Assert.Empty(Due(news));
    }

    private async Task<Driver> Started(string id, string? specialist)
    {
        var driver = _one.DriverWithChecks(new FakeProvider(Script(Passing with
        {
            Files = new Dictionary<string, string> { [$"src/{id}.txt"] = "made\n", ["src/ok.txt"] = "pass\n" },
        })));
        driver.Limit = new SpendingLimit(
            _one.Root, _one.Source, _clock, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "one"));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, Specialist = specialist });
        return driver;
    }

    private SpecialistObservation Look(SimulatedTestRepo repo) => _observations.Look(_data.Path, Open(repo), () => { });

    private void Pause(string name) =>
        Assert.Null(new SpecialistControls(_data.Path, "one", TestEngine.Of<LandedWork>(_one.Source)).Pause(Open(_one), name).Refusal);

    private IRepository Open(SimulatedTestRepo repo) => _one.Source.Open(repo.Root, new("test", "test@localhost"));

    private static List<SpecialistRead> Counted(Action look)
    {
        List<SpecialistRead> counted = [];
        SpecialistActivations.Counting.Value = counted.Add;
        try
        {
            look();
        }
        finally
        {
            SpecialistActivations.Counting.Value = null;
        }

        return counted;
    }

    private static string Definition(string name) => $"docs/salon/specialists/{name}.json";

    // The first also hears feedback.
    private static void Define(SimulatedTestRepo repo, string name, string goal)
    {
        var reads = name == "a" ? """, "reads": ["feedback"]""" : "";
        var wishes = name == "a" ? """, { "name": "wishes", "assignment": ["feedback-given"] }""" : "";
        repo.Write(Definition(name), $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Started.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000{{reads}},
              "listeners": [ { "name": "watched", "paths": ["src/watched/**"] }{{wishes}} ] }
            """);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
