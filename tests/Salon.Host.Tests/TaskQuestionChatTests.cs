using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The questions of a planning task in the task's conversation, and answering them there.</summary>
public sealed class TaskQuestionChatTests : IDisposable
{
    private const string Key = "repo";
    private const string Id = "asking";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _home = Directory.CreateTempSubdirectory("salon-task-questions-").FullName;
    private readonly FixedRepositories _list;

    public TaskQuestionChatTests()
    {
        _list = new FixedRepositories(new ListedRepository(Key, _repo.Root));
        _repo.ConfigureUserName("test");
    }

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_home, recursive: true);
    }

    private static string Node => WorldView.TaskNodeId(Key, Id);

    private Driver Asking()
    {
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        var done = SimulatedTestRepo.Passing;
        return _repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["implement"] = [done with { ToolCalls = [ask] }, done] } }));
    }

    /// <summary>A planning task whose step asked a question and waits at its gate.</summary>
    private async Task<long> StartAsync()
    {
        await Asking().StartAsync(Templates.Load("direct") with { Id = Plans.Workflow }, new TaskOptions { TaskId = Id });
        return _repo.Events(Id).OfType<QuestionAsked>().Single().Seq;
    }

    private DeskFeed Feed(out FolderTaskFeed tasks)
    {
        tasks = _repo.Source.FeedOf(_list, dataFolder: _home);
        tasks.Refresh();
        return new DeskFeed(tasks, _home, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
    }

    private Conversation Conversation() => Feed(out _).Conversation(Node)!;

    private sealed class Recording : ITaskCommands
    {
        public List<(string Repository, string TaskId, long Question, string Text, string? Option, bool Withdraw)> Answered { get; } = [];

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => throw new NotSupportedException();

        public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();

        public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false)
        {
            Answered.Add((repository, taskId, question, text, option, withdraw));
            return Task.FromResult(new CommandOutcome(true, ""));
        }
    }

    [Fact]
    public async Task An_open_question_of_a_task_is_in_its_conversation_and_counts_as_open()
    {
        var number = await StartAsync();

        var conversation = Conversation();

        var asked = Assert.Single(conversation.OpenWidgets);
        Assert.Equal($"q{number}", asked.Id);
        var ask = Assert.IsType<AskWidget>(asked.Widget);
        Assert.Equal("Who reads it?", ask.Question);
        Assert.True(Feed(out _).World.Nodes.Single(n => n.Id == Node).MayBeTalkedTo);
    }

    [Fact]
    public async Task A_question_of_a_task_belongs_to_the_step_that_asked_it_and_the_conversation_is_rowed()
    {
        await StartAsync();

        var conversation = Conversation();

        var item = Assert.Single(conversation.Items);
        Assert.Equal((null, "Step implement of TST-TK-1"), (item.Row, item.Belongs));
        Assert.True(conversation.Rowed);
    }

    [Fact]
    public async Task Answering_in_the_conversation_makes_the_move_salon_answer_makes()
    {
        var number = await StartAsync();
        Feed(out var tasks);
        var inner = new Recording();
        var commands = new FreshCommands(inner, tasks, new WorkflowFeed(tasks, inner), moves: null, desk: null);

        await commands.AnswerAsync(Node, $"q{number}", null, "The team.");
        await commands.AnswerAsync(Node, $"q{number}", "b", null);
        await commands.AnswerAsync(Node, $"q{number}", Widgets.Withdraw, null);

        Assert.Equal(
            [(Key, Id, number, "The team.", (string?)null, false), (Key, Id, number, "", "b", false), (Key, Id, number, "", null, true)],
            inner.Answered);
    }

    [Fact]
    public async Task A_question_of_a_task_that_has_finished_is_not_open()
    {
        await StartAsync();
        await Asking().GiveUpAsync(Id);

        var conversation = Conversation();

        Assert.NotEmpty(conversation.Items);
        Assert.Empty(conversation.OpenWidgets);
        Assert.False(Feed(out _).World.Nodes.Single(n => n.Id == Node).MayBeTalkedTo);
    }

    [Fact]
    public async Task A_question_answered_in_the_log_is_in_the_conversation_and_not_open()
    {
        var number = await StartAsync();
        await Asking().AnswerAsync(Id, number, "The team.");

        var conversation = Conversation();

        Assert.Empty(conversation.OpenWidgets);
        Assert.True(Feed(out _).World.Nodes.Single(n => n.Id == Node).MayBeTalkedTo);
        Assert.Equal(AskState.Answered, Assert.IsType<AskWidget>(Assert.Single(conversation.Items).Widget).State);
    }
}
