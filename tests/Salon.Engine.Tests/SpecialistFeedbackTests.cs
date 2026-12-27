using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>A Specialist that listens for the person's feedback: when new pieces wake it, and what is looked past.</summary>
public sealed class SpecialistFeedbackTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Reads = "\"feedback\"";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly Clock _clock = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static readonly SpecialistListener Wishes = new() { Name = "wishes", Assignment = ["feedback-given"] };

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private SpecialistActivations Activations => new(_data.Path);

    private SpecialistEvents Events => new(_data.Path, TestEngine.Of<LandedWork>(_repo.Source));

    private SpecialistListeners Listeners => new(_data.Path, _clock);

    private SpecialistControls Controls => new(_data.Path, Key, TestEngine.Of<LandedWork>(_repo.Source));

    private FeedbackStore Store => new(_data.Path, _clock);

    private string StoreFile(string name) => Path.Combine(_data.Path, FeedbackStore.FolderName, name);

    private SpecialistStanding Look() => Activations.Look(Repository, Name);

    private void Define(string reads = Reads, bool listens = true)
    {
        var listeners = listens ? """{ "name": "wishes", "assignment": ["feedback-given"] }""" : "";
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800, "reads": [{{reads}}], "listeners": [{{listeners}}] }
            """);
        _repo.Commit("define");
    }

    private void Activate() => Assert.Null(Activations.Activate(Repository, Name, Look().Difference!).Refusal);

    private void NameReading(string key = Key) => Store.NameReadingRepository(new ListedRepository(key, _repo.Root));

    /// <summary>Activated, with the turn its activation earns taken.</summary>
    private void Settled()
    {
        Activate();
        Heard();
    }

    private long Give() => Store.Add(new FeedbackDraft(FeedbackKind.DesignIdea, "a secret wish", "1.0")).Number;

    private void Pass(int minutes) => _clock.Now += TimeSpan.FromMinutes(minutes);

    private void Hear() => Events.HearFeedback(Repository, Name, Key, _clock.Now);

    /// <summary>The pieces the next turn is told of, that turn being taken and handled.</summary>
    private long[] Heard()
    {
        if (Events.Take(Repository, Name) is not { } batch)
        {
            return [];
        }

        Events.Handled(Repository, Name, batch.Number);
        return [.. batch.Reasons.SelectMany(r => r.Matches).SelectMany(m => m.Pieces)];
    }

    [Theory]
    [InlineData(new[] { 0 }, 10)]
    [InlineData(new[] { 0, 5 }, 15)]
    [InlineData(new[] { 0, 9, 18, 27, 36, 45, 54 }, 60)]
    public void Pieces_are_heard_together_once_the_newest_is_10_minutes_old_or_the_oldest_60(int[] givenAt, int due)
    {
        Define();
        NameReading();
        Settled();
        var start = _clock.Now;
        var given = givenAt.Select(minute =>
        {
            _clock.Now = start.AddMinutes(minute);
            return Give();
        }).ToArray();

        _clock.Now = start.AddMinutes(due).AddSeconds(-1);
        Hear();
        Assert.Empty(Heard());

        _clock.Now = start.AddMinutes(due);
        Hear();
        Assert.Equal(given, Heard());
    }

    [Fact]
    public void Each_piece_is_heard_once_whatever_is_done_to_it_and_one_deleted_first_is_not_named()
    {
        Define();
        NameReading();
        Settled();
        var first = Give();
        Pass(10);
        Hear();
        Hear();
        Assert.Equal([first], Heard());

        Store.Edit(first, FeedbackKind.Friction, "other words");
        Store.SetState(first, FeedbackState.Done);
        Pass(60);
        Hear();
        Assert.Empty(Heard());

        var deleted = Give();
        var second = Give();
        Store.Delete(deleted);
        Store.SetState(second, FeedbackState.Done);
        Pass(10);
        Hear();
        Assert.Equal([second], Heard());
    }

    [Theory]
    [InlineData("no listener")]
    [InlineData("another repository is named")]
    [InlineData("a local listener, and reads narrowed since")]
    public void A_specialist_that_cannot_hear_is_not_woken_and_does_not_hear_those_pieces_later(string why)
    {
        var local = why != "another repository is named";
        Define(listens: !local);
        NameReading(local ? Key : "borealis");
        Settled();
        if (why.StartsWith("a local", StringComparison.Ordinal))
        {
            Assert.Null(Listeners.Set(Repository, Name, SpecialistListening.Person, Wishes).Refusal);
            Define(reads: "", listens: false);
        }

        Give();
        Pass(60);
        Hear();
        Assert.Empty(Heard());

        switch (why)
        {
            case "no listener":
                Assert.Null(Listeners.Set(Repository, Name, SpecialistListening.Person, Wishes).Refusal);
                break;
            case "another repository is named":
                NameReading();
                break;
            default:
                Define(listens: false);
                Assert.Null(Activations.Confirm(Repository, Name, Look().Pending!).Refusal);
                break;
        }

        Hear();
        Assert.Empty(Heard());

        var later = Give();
        Pass(10);
        Hear();
        Assert.Equal([later], Heard());
    }

    [Fact]
    public void A_listener_for_feedback_is_refused_where_the_grant_does_not_read_it()
    {
        const string why = "The listener 'wishes' names the event 'feedback-given', so `reads` must have `feedback`.";
        Define(reads: "\"friction\"");
        Assert.Contains(why, Look().Problems);

        Define(reads: "\"friction\"", listens: false);
        Activate();

        Assert.Equal(why, Listeners.Set(Repository, Name, SpecialistListening.Person, Wishes).Refusal);
    }

    [Fact]
    public void Nothing_given_before_activation_is_heard()
    {
        Define();
        NameReading();
        Give();
        var unreadable = Give();
        File.WriteAllText(Path.Combine(StoreFile($"{unreadable}"), FeedbackStore.PieceFileName), "{");

        Activate();
        Pass(60);
        Hear();
        Assert.Empty(Heard());

        var later = Give();
        Pass(10);
        Hear();
        Assert.Equal([later], Heard());
    }

    [Theory]
    [InlineData("an older build kept the inbox")]
    [InlineData("the store could not be read at activation")]
    public void Where_no_mark_was_kept_the_first_look_that_can_read_the_store_hears_nothing(string why)
    {
        Define();
        NameReading();
        Give();
        var unreadable = why.StartsWith("the store", StringComparison.Ordinal);
        var last = StoreFile(FeedbackStore.LastNumberFileName);
        if (unreadable)
        {
            File.Delete(last);
            Directory.CreateDirectory(last);
        }

        Settled();
        Pass(60);
        if (unreadable)
        {
            Hear();
            Directory.Delete(last);
        }
        else
        {
            var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
            var records = JsonNode.Parse(File.ReadAllText(file))!;
            Assert.True(Strip(records, "feedbackHeard") + Strip(records, "pieces") > 0);
            File.WriteAllText(file, records.ToJsonString());
        }

        Hear();
        Assert.Empty(Heard());

        var later = Give();
        Pass(10);
        Hear();
        Assert.Equal([later], Heard());
    }

    /// <summary>Takes every property of that name out of the node, and says how many there were.</summary>
    private static int Strip(JsonNode? node, string name) => node switch
    {
        JsonObject o => (o.Remove(name) ? 1 : 0) + o.Sum(p => Strip(p.Value, name)),
        JsonArray a => a.Sum(item => Strip(item, name)),
        _ => 0,
    };

    private OwnerNews News() => TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source, _clock);

    [Fact]
    public void The_servers_round_gives_a_turn_for_new_feedback_and_a_paused_one_hears_it_after_resume()
    {
        Define();
        NameReading();
        Activate();
        Assert.Equal(Name, Assert.Single(News().SpecialistTurnsDue()).Name);
        Heard();
        var first = Give();
        Assert.Empty(News().SpecialistTurnsDue());
        Pass(10);
        Assert.Equal(Name, Assert.Single(News().SpecialistTurnsDue()).Name);
        Assert.Equal([first], Heard());

        Assert.Null(Controls.Pause(Repository, Name).Refusal);
        var second = Give();
        Pass(60);
        Assert.Empty(News().SpecialistTurnsDue());

        Assert.Null(Controls.Resume(Repository, Name).Refusal);
        Assert.Equal(Name, Assert.Single(News().SpecialistTurnsDue()).Name);
        Assert.Equal([second], Heard());
    }

    [Fact]
    public void A_paused_specialist_keeps_the_reasons_it_has()
    {
        Define();
        NameReading();
        Settled();
        var first = Give();
        Pass(10);
        Hear();
        Assert.Null(Controls.Pause(Repository, Name).Refusal);
        var second = Give();
        Pass(10);
        Hear();
        Assert.Empty(Heard());

        Assert.Null(Controls.Resume(Repository, Name).Refusal);

        Assert.Equal([first, second], Heard());
    }

    [Fact]
    public void A_store_that_cannot_be_read_costs_no_other_turn_and_no_piece()
    {
        Define();
        NameReading();
        Activate();
        var piece = Give();
        Pass(10);
        File.WriteAllText(StoreFile(FeedbackStore.ReadingRepositoryFileName), "{");

        Assert.Equal(Name, Assert.Single(News().SpecialistTurnsDue()).Name);
        Assert.Empty(Heard());

        NameReading();
        Hear();
        Assert.Equal([piece], Heard());
    }

    [Fact]
    public async Task A_turn_names_the_new_pieces_by_number_and_does_not_quote_them()
    {
        Define();
        NameReading();
        Activate();
        var first = Give();
        var second = Give();
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);

        // Given long before the machine's time, by which the room looks.
        Assert.Null(await room.TakeTurnAsync(TestEngine.Conversations(provider)));

        var said = provider.Turns[^1].Message;
        Assert.Contains($"{first}, {second}", said);
        Assert.Contains(Desk.ReadFeedback, said);
        Assert.DoesNotContain("secret wish", said);
    }
}
