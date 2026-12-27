using System.Text.Json.Nodes;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What a Specialist reads of the person's feedback and the repository's friction, as its grant in effect says.</summary>
public sealed class SpecialistReadingTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Both = "\"feedback\", \"friction\"";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly ConversationHost _host = TestEngine.Conversations();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private SpecialistActivations Activations => new(_data.Path);

    private FeedbackStore Store => new(_data.Path, TimeProvider.System);

    private SpecialistStanding Look() => Activations.Look(Repository, Name);

    /// <param name="reads">The items of the list, as JSON; null for a definition without the key.</param>
    private void Define(string? reads = null)
    {
        var key = reads is null ? "" : $", \"reads\": [{reads}]";
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800{{key}} }
            """);
        _repo.Commit("define");
    }

    private void Activate() => Assert.Null(Activations.Activate(Repository, Name, Look().Difference!).Refusal);

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);

    private void NameReading(string key = Key) => Store.NameReadingRepository(new ListedRepository(key, _repo.Root));

    /// <summary>A piece of feedback and a refused call, so that there is something of each to read.</summary>
    private void Give()
    {
        Store.Add(new FeedbackDraft(FeedbackKind.Friction, "a secret wish", "1.0"));
        var folder = Path.Combine(_repo.TasksDirectory, "plain");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { Seq = 1, At = DateTimeOffset.UnixEpoch, TaskId = "plain", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/plain" });
        log.Append(new ToolCallRefused { Seq = 2, At = DateTimeOffset.UnixEpoch, StepId = "implement", Attempt = 1, Tool = "secret_tool", Reason = "no" });
    }

    private Task<ToolCallResult> Call(SpecialistRoom room, string tool, params string[] select) =>
        room.Tools(_host).CallAsync(tool, select, CancellationToken.None);

    private IReadOnlyList<string> Offered(SpecialistRoom room) => room.Tools(_host).Names;

    private async Task AssertReadsNoFeedback(SpecialistRoom room, string why)
    {
        Assert.Empty(Offered(room).Intersect(Desk.FeedbackTools));
        var before = Store.List().Select(p => p.State).ToList();
        foreach (var (tool, select) in new (string, string[])[] { (Desk.ListFeedback, []), (Desk.ReadFeedback, ["1"]), (Desk.MarkFeedback, ["1", "set aside", "", "no"]) })
        {
            var result = await Call(room, tool, select);
            Assert.True(result.Refused);
            Assert.Contains(why, result.Text);
            Assert.DoesNotContain("secret", result.Text);
        }

        Assert.Equal(before, Store.List().Select(p => p.State));
    }

    private async Task AssertReadsNoFriction(SpecialistRoom room)
    {
        Assert.DoesNotContain(Desk.ListFriction, Offered(room));
        var result = await Call(room, Desk.ListFriction);
        Assert.True(result.Refused);
        Assert.Contains("does not read friction", result.Text);
        Assert.DoesNotContain("secret", result.Text);
    }

    private async Task AssertReadsFeedback(SpecialistRoom room)
    {
        Assert.Subset(Offered(room).ToHashSet(), Desk.FeedbackTools.ToHashSet());
        foreach (var (tool, select) in new (string, string[])[] { (Desk.ListFeedback, []), (Desk.ReadFeedback, ["1"]) })
        {
            Assert.Contains("  > a secret wish", (await Call(room, tool, select)).Text);
        }
    }

    private async Task AssertReadsFriction(SpecialistRoom room)
    {
        Assert.Contains(Desk.ListFriction, Offered(room));
        Assert.Contains("`secret_tool` refused once", (await Call(room, Desk.ListFriction)).Text);
    }

    [Fact]
    public async Task A_specialist_whose_definition_has_no_reads_is_offered_no_reading_and_refused_it()
    {
        Define();
        Activate();
        NameReading();
        Give();

        var room = Room();

        Assert.Equal(SpecialistAgent.Tools, Offered(room));
        await AssertReadsNoFeedback(room, "does not read feedback");
        await AssertReadsNoFriction(room);
    }

    [Fact]
    public async Task A_grant_that_reads_feedback_gives_its_tools_and_not_friction()
    {
        Define("\"feedback\"");
        Activate();
        NameReading();
        Give();

        var room = Room();

        await AssertReadsFeedback(room);
        await AssertReadsNoFriction(room);
    }

    [Fact]
    public async Task A_grant_that_reads_friction_gives_its_list_and_no_feedback()
    {
        Define("\"friction\"");
        Activate();
        NameReading();
        Give();

        var room = Room();

        await AssertReadsFriction(room);
        await AssertReadsNoFeedback(room, "does not read feedback");
    }

    [Fact]
    public async Task A_grant_that_reads_feedback_gives_nothing_in_a_repository_that_is_not_the_one_named()
    {
        Define("\"feedback\"");
        Activate();
        Give();
        var room = Room();

        await AssertReadsNoFeedback(room, "not named");
        NameReading("borealis");
        await AssertReadsNoFeedback(room, "not named");

        NameReading();
        await AssertReadsFeedback(room);

        Store.ForgetReadingRepository();
        await AssertReadsNoFeedback(room, "not named");
    }

    [Fact]
    public async Task A_widened_reads_gives_nothing_until_the_person_is_shown_it_and_confirms()
    {
        Define("\"friction\"");
        Activate();
        NameReading();
        Give();
        var room = Room();

        Define(Both);

        await AssertReadsNoFeedback(room, "does not read feedback");
        await AssertReadsNoFeedback(Room(), "does not read feedback");
        var pending = Look().Pending!;
        var row = Assert.Single(SpecialistComparison.Of(pending), r => r.Waits);
        Assert.Equal(new GrantRow("Reads", "friction", "feedback, friction", true), row);

        Assert.Null(Activations.Confirm(Repository, Name, pending).Refusal);

        await AssertReadsFeedback(room);
        await AssertReadsFriction(room);
    }

    [Fact]
    public async Task A_reads_narrowed_while_a_session_is_under_way_refuses_the_next_call()
    {
        Define(Both);
        Activate();
        NameReading();
        Give();
        var room = Room();
        await AssertReadsFeedback(room);
        await AssertReadsFriction(room);

        Define("\"friction\"");

        await AssertReadsNoFeedback(room, "does not read feedback");
        await AssertReadsFriction(room);

        Define();

        await AssertReadsNoFriction(room);
    }

    [Fact]
    public void The_same_reads_in_another_order_leave_nothing_waiting()
    {
        Define(Both);
        Activate();

        Define("\"friction\", \"feedback\"");

        Assert.Null(Look().Pending);
        Assert.Equal(2, Look().Effective!.Definition.Reads.Count);
    }

    [Theory]
    [InlineData("\"frictions\"", "names the reading 'frictions'. The readings are: feedback, friction.")]
    [InlineData("\"feedback\", \"feedback\"", "'feedback' is named twice")]
    public void A_reading_that_is_unknown_or_named_twice_is_a_problem_of_the_definition(string reads, string problem)
    {
        Define(reads);

        var standing = Look();

        Assert.Contains(problem, Assert.Single(standing.Problems));
        Assert.Null(standing.Difference);
    }

    [Fact]
    public async Task A_record_that_an_older_build_wrote_stays_in_effect_with_nothing_waiting()
    {
        Define();
        Activate();
        var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
        var records = JsonNode.Parse(File.ReadAllText(file))!;
        Assert.True(Strip(records, "reads") > 0);
        File.WriteAllText(file, records.ToJsonString());

        var standing = Look();

        Assert.Empty(standing.Effective!.Definition.Reads);
        Assert.Null(standing.Pending);
        await AssertReadsNoFriction(Room());
    }

    /// <summary>Takes every property of that name out of the node, and says how many there were.</summary>
    private static int Strip(JsonNode? node, string name) => node switch
    {
        JsonObject o => (o.Remove(name) ? 1 : 0) + o.Sum(p => Strip(p.Value, name)),
        JsonArray a => a.Sum(item => Strip(item, name)),
        _ => 0,
    };

    [Fact]
    public async Task A_mark_records_the_specialist_by_name()
    {
        Define("\"feedback\"");
        Activate();
        NameReading();
        Give();

        var result = await Call(Room(), Desk.MarkFeedback, "1", "set aside", "", "not wanted");

        Assert.False(result.Refused, result.Text);
        Assert.Equal(BoardAgent.Specialist(Name), Assert.Single(Store.List()).State.SetBy);
    }
}
