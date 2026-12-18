using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Tools.Mcp;

namespace Salon.Engine.Tests;

/// <summary>The board's tools as an agent calls them: through the server, in a turn of its room.</summary>
[Trait("Tier", "process")]
public sealed class McpBoardTests : IDisposable
{
    private const string Key = "atlas";

    private readonly SimulatedTestRepo _repo = new();
    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private ProjectBoard Board => new(_data.Path, Key, new BoardConfig(), TimeProvider.System);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_board_tools_reach_the_rooms_board_and_answer(bool owns)
    {
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("a plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        foreach (var i in Enumerable.Range(1, 11))
        {
            Board.Post(new BoardDraft(BoardAgent.Person, $"earlier words {i:00}."));
        }

        await using var server = await McpToolServer.StartAsync();
        var answers = new List<string>();
        var turns = new Talk.Scripted(request => Using(request.ToolEndpoint!, answers), ProviderCapabilities.Resume | ProviderCapabilities.AcceptsToolServer);
        var host = TestEngine.Conversations(turns, toolServer: server);
        if (owns)
        {
            var room = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, plan, "model-a", sourceControl: _repo.Source);
            host.Say(room.Settings, ConversationState.Human, "hello");
            Assert.True(await room.RunTurnAsync(host));
        }
        else
        {
            var room = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["docs"], "model-a", _repo.Source);
            host.Say(room.Settings, ConversationState.Human, "hello");
            Assert.True(await host.RunTurnAsync(room.Settings, room.Tools(host)));
        }

        Assert.Equal(4, answers.Count);
        Assert.Contains("Posted as post 12.", answers[0]);
        Assert.Contains("> said through the server", answers[1]);
        Assert.Contains("`before` 3.", answers[1]);
        Assert.Contains("> earlier words 02.", answers[2]);
        Assert.DoesNotContain("> earlier words 03.", answers[2]);
        Assert.Contains("Withdrew post 12.", answers[3]);
        var posted = Assert.Single(Board.Expired());
        Assert.Equal(owns ? BoardAgent.Owner(plan.ToString()) : BoardAgent.Desk, posted.Author);
        Assert.Equal("said through the server", posted.Text);
    }

    private static async IAsyncEnumerable<AgentEvent> Using(ToolEndpoint endpoint, List<string> answers)
    {
        await using var client = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = endpoint.Address,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {endpoint.Token}" },
        }));
        async Task Call(string tool, Dictionary<string, object?> arguments) =>
            answers.Add(string.Concat((await client.CallToolAsync(tool, arguments)).Content.OfType<TextContentBlock>().Select(c => c.Text)));

        await Call(BoardTools.Post, new() { ["text"] = "said through the server" });
        await Call(BoardTools.Read, []);
        await Call(BoardTools.Read, new() { ["before"] = 3 });
        await Call(BoardTools.Withdraw, new() { ["id"] = 12 });
        yield return new AgentFinished("", Succeeded: true);
    }
}
