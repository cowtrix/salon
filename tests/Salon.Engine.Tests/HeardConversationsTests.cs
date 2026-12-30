using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class HeardConversationsTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_conversation_is_folded_again_only_once_something_is_added_to_it()
    {
        var host = TestEngine.Conversations();
        var settings = new ConversationSettings(_folder.Path, _folder.Path, "", "");
        var heard = new HeardConversations();
        Assert.Empty(heard.Read(_folder.Path).Lines);

        host.Say(settings, ConversationState.Human, "One.");
        Assert.Single(heard.Read(_folder.Path).Lines);
        var folds = heard.Folds;
        Assert.Single(heard.Read(_folder.Path).Lines);
        Assert.Equal(folds, heard.Folds);

        host.Say(settings, ConversationState.Human, "Two.");
        Assert.Equal(2, heard.Read(_folder.Path).Lines.Count);
    }
}
