using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class RecipientDraftTests : IDisposable
{
    private const string Several = "First line.\nSecond line.\n\nFourth line.";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "salon-recipient-draft-" + Guid.NewGuid().ToString("N"));
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);
    private readonly ConversationSettings _recipient;

    public RecipientDraftTests() => _recipient = new ConversationSettings(_folder, _folder, "", "");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Words_sent_from_a_draft_reach_the_recipient_as_the_persons_with_the_id_and_the_edit_kept_in_its_log_and_a_second_send_is_refused()
    {
        Assert.True(_host.SayDrafted(_recipient, Several, new DraftActs.Send("message to SAL-PL-1", "SAL-DR-1", true)));
        Assert.False(_host.SayDrafted(_recipient, Several, new DraftActs.Send("message to SAL-PL-1", "SAL-DR-1", false)));

        var said = Assert.Single(ConversationHost.Read(_recipient.Directory).Pending);
        Assert.Equal(Several, said.Text);
        Assert.DoesNotContain("SAL-DR-1", said.Text);
        Assert.True(ConversationHost.HoldsDraft(_recipient.Directory, "SAL-DR-1"));
        Assert.False(ConversationHost.HoldsDraft(_recipient.Directory, "SAL-DR-2"));
    }

    [Fact]
    public void A_message_said_without_a_draft_holds_no_id()
    {
        _host.Say(_recipient, ConversationState.Human, "Hello.");

        Assert.False(ConversationHost.HoldsDraft(_recipient.Directory, "SAL-DR-1"));
    }
}
