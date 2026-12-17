using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>Answering a Specialist's question or fork from the bar, as the page's command does it.</summary>
public sealed class SpecialistAnswerTests : IDisposable
{
    private const string Key = "repo";
    private const string Name = "migration";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = Directory.CreateTempSubdirectory("salon-specialist-answer-").FullName;
    private readonly MachineCommands _commands;
    private readonly ConversationSettings _settings;

    public SpecialistAnswerTests()
    {
        _repo.ConfigureUserName("test");
        var list = new FixedRepositories(new ListedRepository(Key, _repo.Root));
        // The name of no program means that no turn starts: the launcher refuses and the answer is still kept.
        _commands = new MachineCommands(list, null, _repo.Source, TestEngine.Of<OwnerRoomFactory>(_repo.Source), "no-such-salon", [], archive: null, dataFolder: _home, TimeProvider.System);
        _settings = new ConversationSettings(SpecialistRoom.Folder(_home, Key, Name), _repo.Root, "m", "s");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(_settings, new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] });
        host.Record(_settings, new ForkPut { Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")] });
    }

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_home, recursive: true);
    }

    private static string Node => WorldView.SpecialistNodeId(Key, Name);

    [Fact]
    public async Task A_question_and_a_fork_of_a_specialist_are_answered_from_the_bar_and_told_to_it_as_the_persons_word()
    {
        var question = await _commands.AnswerAsync(Node, "SAL-PR-1", null, "Postgres.");
        var fork = await _commands.AnswerAsync(Node, "SAL-PR-2", "b", null);

        Assert.True(question.Done, question.Message);
        Assert.True(fork.Done, fork.Message);
        Assert.Contains("not taken its turn", question.Message);
        Assert.Contains("not taken its turn", fork.Message);
        var state = ConversationHost.Read(_settings.Directory);
        Assert.All(state.Forks, f => Assert.NotNull(f.Answer));
        Assert.Equal(2, state.Pending.Count(l => l.From == ConversationState.Human));
    }

    [Fact]
    public async Task An_answer_to_a_question_already_answered_or_to_a_node_that_is_no_specialist_is_refused()
    {
        Assert.True((await _commands.AnswerAsync(Node, "SAL-PR-2", "a", null)).Done);

        Assert.False((await _commands.AnswerAsync(Node, "SAL-PR-2", "b", null)).Done);
        Assert.False((await _commands.AnswerAsync(Node, "SAL-PR-9", null, "x")).Done);
        Assert.False((await _commands.AnswerAsync(Key + "/@specialist", "SAL-PR-1", null, "x")).Done);
    }
}
