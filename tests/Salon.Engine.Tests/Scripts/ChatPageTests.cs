using Salon.Core;

namespace Salon.Engine.Tests.Scripts;

/// <summary>The made-up world of the <c>questions</c> scene, which has a conversation to dock in the bar's panel.</summary>
public sealed class QuestionsPageServer : MockPageServer
{
    public QuestionsPageServer()
        : base("questions")
    {
    }
}

/// <summary>What <c>chat.js</c> does to the conversation the component writes, served by the built salon.</summary>
[Trait("Tier", "process")]
[Collection(ScriptCollection.Name)]
public sealed class ChatPageTests(ScriptFixture scripts, QuestionsPageServer server) : IClassFixture<QuestionsPageServer>
{
    private const string Section = "document.querySelector('.bar-panel section.conversation')";
    private const string List = Section + ".querySelector('.said-scroll')";

    // What chat.js acts on is the markup the component writes, so this runs the component's own jump control.
    [Fact]
    public Task The_jump_control_the_conversation_draws_takes_its_list_back_to_the_newest() => scripts.VisitAsync(
        server.Origin + "/plane?at=" + Uri.EscapeDataString(server.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id),
        async tab =>
        {
            var wait = TimeSpan.FromSeconds(30);
            await tab.WaitUntilAsync("document.querySelector('.plane.ready .mark')", "the plane ready", wait);
            await tab.ClickAsync(PageTarget.Selected(".bar-wrap [data-bar-open]"));
            await tab.WaitUntilAsync($"document.querySelector('.bar-panel').checkVisibility() && {List}", "the conversation in the panel", wait);
            await tab.EvaluateAsync($$"""
                {
                  const list = {{List}};
                  list.style.height = '60px';
                  list.insertAdjacentHTML('beforeend', '<div style="height: 1000px"></div>');
                }
                """);
            // Scrolls until the started script has heard it.
            await tab.WaitUntilAsync(
                $"(l => (l.scrollTop = l.scrollTop === 500 ? 400 : 500, {Section}.classList.contains('scrolled-away')))({List})",
                "the conversation scrolled away",
                wait);

            await tab.ClickAsync(PageTarget.Named("Go to the newest", "button"));

            await tab.WaitUntilAsync($"{List}.scrollTop === 0 && !{Section}.classList.contains('scrolled-away')", "the list at the newest", wait);
        },
        width: 1200,
        height: 800);
}
