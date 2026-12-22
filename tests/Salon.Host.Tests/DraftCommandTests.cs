using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The page's three commands on a Desk's draft, run on real logs; the draft is a message to a Specialist, whose turn is not started.</summary>
public sealed class DraftCommandTests : IDisposable
{
    private const string Several = "First line.\nSecond line.\n\nFourth line.";
    private const string Name = "migration";
    private const string Id = "TST-DR-1";

    private readonly SimulatedDesk _world = new();
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);

    public DraftCommandTests()
    {
        _world.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = _world.Script },
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        });
        _world.Repo.Write($"docs/salon/specialists/{Name}.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _world.Repo.Commit("define");
        var repository = _world.Repo.Source.Open(_world.Repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_world.Home);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model-a", "");

    private ConversationSettings Specialist => new(SpecialistRoom.Folder(_world.Home, _world.Key, Name), _world.Repo.Root, "", "");

    private string Node => WorldView.DeskNodeId(_world.Key);

    // The program named is not there, so no process is started: a turn asked for is reported as not taken.
    private MachineCommands Commands() =>
        new(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);

    private void Draft(string id = Id, string checkout = "", string text = "Original.") =>
        _host.Record(Desk, new DraftMade
        {
            Id = id, Act = DraftActs.Message, Target = Name, Subject = DraftActs.RecipientSubject(Name), Text = text,
            Checkout = checkout.Length > 0 ? checkout : GateSources.CheckoutOf(_world.Repo.Root),
        });

    private Draft Held(string id = Id) => ConversationHost.Read(_world.Folder).Drafts.Single(d => d.Made.Id == id);

    private IReadOnlyList<Said> Heard() =>
        new EventStore(Path.Combine(Specialist.Directory, ConversationHost.LogFile)).ReadAll().OfType<Said>().ToList();

    [Fact]
    public async Task A_sent_draft_gives_the_recipient_only_the_lines_and_the_desk_is_told_without_waking_it()
    {
        Draft();

        var sent = await Commands().SendDraftAsync(Node, Id, Several);

        Assert.True(sent.Done, sent.Message);
        var said = Assert.Single(Heard());
        Assert.Equal(Several, said.Text);
        Assert.Equal((Id, true), (said.Draft, said.Edited));
        Assert.DoesNotContain("Desk", said.Text);
        Assert.Equal(Several, Held().Sent!.Text);
        var told = Assert.Single(ConversationHost.Read(_world.Folder).Pending);
        Assert.Equal(ConversationState.Salon, told.From);
        Assert.Contains(Several, told.Text);
    }

    [Fact]
    public async Task A_second_send_of_the_same_draft_from_another_tab_is_refused_and_the_recipient_hears_it_once()
    {
        Draft();

        var first = await Commands().SendDraftAsync(Node, Id, Several);
        var second = await Commands().SendDraftAsync(Node, Id, Several);

        Assert.True(first.Done, first.Message);
        Assert.False(second.Done);
        Assert.Single(Heard());
    }

    [Fact]
    public async Task A_send_of_a_replaced_draft_or_a_draft_of_another_checkout_says_nothing_to_the_recipient()
    {
        Draft();
        Draft("TST-DR-2");
        Draft("TST-DR-3", checkout: "elsewhere");

        Assert.False((await Commands().SendDraftAsync(Node, Id, Several)).Done);
        Assert.False((await Commands().SendDraftAsync(Node, "TST-DR-3", Several)).Done);

        Assert.False(File.Exists(Path.Combine(Specialist.Directory, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task A_send_cut_off_after_the_recipient_took_the_words_is_seen_as_sent_and_not_sent_again()
    {
        Draft();
        _host.SayDrafted(Specialist, Several, new DraftActs.Send(DraftActs.RecipientSubject(Name), Id, false));
        _host.Record(Desk, new DraftClaimed { Id = Id, Holder = GateSources.CheckoutOf(_world.Repo.Root), Text = Several, Process = int.MaxValue });

        var again = await Commands().SendDraftAsync(Node, Id, Several);

        Assert.False(again.Done);
        Assert.Equal(Several, Held().Sent!.Text);
        Assert.Single(Heard());
    }

    [Fact]
    public async Task A_send_cut_off_before_the_recipient_took_the_words_is_released_and_goes_ahead()
    {
        Draft();
        _host.Record(Desk, new DraftClaimed { Id = Id, Holder = GateSources.CheckoutOf(_world.Repo.Root), Text = Several, Process = int.MaxValue });

        var again = await Commands().SendDraftAsync(Node, Id, Several);

        Assert.True(again.Done, again.Message);
        Assert.Equal(Several, Assert.Single(Heard()).Text);
        Assert.NotNull(Held().Sent);
    }

    [Fact]
    public async Task A_dismissed_draft_cannot_be_sent_or_dismissed_again()
    {
        Draft();

        Assert.True((await Commands().DismissDraftAsync(Node, Id)).Done);

        Assert.False((await Commands().SendDraftAsync(Node, Id, Several)).Done);
        Assert.False((await Commands().DismissDraftAsync(Node, Id)).Done);
        Assert.False(File.Exists(Path.Combine(Specialist.Directory, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task Returning_a_changed_text_leaves_the_draft_open_and_unchanged_text_or_an_ended_draft_is_refused()
    {
        Draft(text: "Original.");

        Assert.False((await Commands().ReturnDraftAsync(Node, Id, "Original.")).Done);
        Assert.True((await Commands().ReturnDraftAsync(Node, Id, Several)).Done);
        Assert.True(Held().Sendable);
        Assert.Contains(Id, Assert.Single(ConversationHost.Read(_world.Folder).Pending).Text);

        Assert.True((await Commands().SendDraftAsync(Node, Id, Several)).Done);

        Assert.False((await Commands().ReturnDraftAsync(Node, Id, "Again.")).Done);
    }
}
