using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Engine.Tests;

internal static class Talk
{
    public const string Session = "6f1c2f3e-4b5a-4c6d-8e7f-0123456789ab";

    public static TurnRequest Turn(string session, bool first, string message = "hello", IStepTools? tools = null) => new()
    {
        SessionId = session,
        First = first,
        Message = message,
        Model = "model-a",
        WorkingDirectory = Path.GetTempPath(),
        HomeDirectory = Path.GetTempPath(),
        Tools = tools,
    };

    public static async Task<List<AgentEvent>> Run(IConversationProvider provider, TurnRequest request)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in provider.RunTurnAsync(request, CancellationToken.None))
        {
            events.Add(e);
        }

        return events;
    }

    public static Task<T> Within<T>(Task<T> task) => task.WaitAsync(TimeSpan.FromMinutes(2));

    public static async Task Within(Task task) => await task.WaitAsync(TimeSpan.FromMinutes(2));

    public sealed class Tools(Func<string, Task<string>> call, params string[] names) : IStepTools
    {
        public IReadOnlyList<string> Names { get; } = names.Length == 0 ? ["tool"] : names;

        public List<string> Calls { get; } = [];

        public async Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
        {
            Calls.Add(tool);
            return new ToolCallResult(await call(tool), 0);
        }
    }

    public sealed class Scripted(Func<TurnRequest, IAsyncEnumerable<AgentEvent>> turn, ProviderCapabilities capabilities = ProviderCapabilities.Resume, string name = "scripted") : IAgentProvider, IConversationProvider
    {
        public string Name => name;

        public ProviderCapabilities Capabilities => capabilities;

        public List<TurnRequest> Turns { get; } = [];

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken)
        {
            Turns.Add(request);
            return turn(request);
        }
    }

    public sealed class WithoutConversations : IAgentProvider
    {
        public string Name => "plain";

        public ProviderCapabilities Capabilities => ProviderCapabilities.Resume;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    public static async IAsyncEnumerable<AgentEvent> Events(params AgentEvent[] events)
    {
        foreach (var e in events)
        {
            yield return e;
        }

        await Task.CompletedTask;
    }

    public static async IAsyncEnumerable<AgentEvent> Throwing(string text, Exception error, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        yield return new AgentText(text);
        await Task.Yield();
        throw error;
    }
}
