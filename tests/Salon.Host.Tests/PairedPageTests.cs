using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.Host.Tests;

public class PairedPageTests
{
    private const string Repository = "x";
    private static readonly Address Plan = new("TST", "PL", 1);

    private static readonly Type[] Six =
        [typeof(ITaskCommands), typeof(IPlanMoves), typeof(IPauseCommands), typeof(ISpecialistCommands), typeof(ISpendingCommands), typeof(IFolders)];

    /// <summary>What a paired device may ask for. A member added to one of the six is refused until it is written here.</summary>
    private static readonly string[] Listed =
    [
        "IPauseCommands.AbortAsync", "IPauseCommands.PauseAsync", "IPauseCommands.ResumeAsync",
        "IPlanMoves.AnswerChoiceAsync", "IPlanMoves.ApproveChangeAsync", "IPlanMoves.ApproveLandingAsync", "IPlanMoves.ApprovePlanAsync",
        "IPlanMoves.DeclineAsync", "IPlanMoves.MarkStepDoneAsync", "IPlanMoves.FailStepAsync", "IPlanMoves.DropStepAsync", "IPlanMoves.MarkFollowUpAsync", "IPlanMoves.RecheckAsync", "IPlanMoves.RejectChangeAsync",
        "IPlanMoves.RejectLandingAsync", "IPlanMoves.SendBackLandingAsync",
        "ISpecialistCommands.AbortAsync", "ISpecialistCommands.ActivateAsync", "ISpecialistCommands.ConfirmAsync",
        "ISpecialistCommands.DeclineAsync", "ISpecialistCommands.ListenersAsync", "ISpecialistCommands.LookAsync",
        "ISpecialistCommands.PauseAsync", "ISpecialistCommands.ResumeAsync", "ISpecialistCommands.RetryTurnAsync",
        "ITaskCommands.AnswerAsync", "ITaskCommands.AnswerQuestionAsync", "ITaskCommands.ArchiveAsync", "ITaskCommands.AskDeskAsync",
        "ITaskCommands.DecideAsync", "ITaskCommands.DismissDraftAsync", "ITaskCommands.HandOverAsync", "ITaskCommands.InterveneAsync", "ITaskCommands.RetryAfterAsync",
        "ITaskCommands.ReturnDraftAsync", "ITaskCommands.SendAsync", "ITaskCommands.SendDraftAsync", "ITaskCommands.Workflows",
        "ITaskCommands.add_WorkflowsChanged", "ITaskCommands.remove_WorkflowsChanged",
    ];

    private readonly List<string> _reached = [];
    private PlanChangeView _change = new(1, "One step more.", []);

    private OptionalParts Page() => PairedPage.Limit(
        new OptionalParts(
            commands: Recorder.Of<ITaskCommands>(_reached),
            moves: Recorder.Of<IPlanMoves>(_reached),
            folders: Recorder.Of<IFolders>(_reached),
            spending: Recorder.Of<ISpendingCommands>(_reached),
            specialists: Recorder.Of<ISpecialistCommands>(_reached),
            pauses: Recorder.Of<IPauseCommands>(_reached)),
        new Feed(() => [new RepositoryPlan(Repository, new PlanView { Address = Plan, Title = "T", Change = _change })]));

    // By type, never by property name: TestTierTests reads the name of the first as InstallTests' process helper.
    private static object Given(OptionalParts page, Type one) =>
        typeof(OptionalParts).GetProperties().Select(property => property.GetValue(page)).Single(one.IsInstanceOfType)!;

    private static object? Argument(Type type) =>
        type == typeof(string) ? Repository
        : type == typeof(Address) ? Plan
        : type == typeof(int) ? 1
        : type == typeof(long) ? 0L
        : type == typeof(bool) ? false
        : type == typeof(Intervention) ? Intervention.Resume
        : null;

    private static async Task<string?> SaidAsync(object? answer)
    {
        await (Task)answer!;
        var result = answer!.GetType().GetProperty("Result")!.GetValue(answer);
        return result switch
        {
            CommandOutcome { Done: false } outcome => outcome.Message,
            FolderListing { Folders.Count: 0 } listing => listing.Problem,
            ValueTuple<IReadOnlyList<string>, string?> preview => preview.Item2,
            _ => result as string,
        };
    }

    [Fact]
    public async Task A_paired_page_reaches_the_moves_on_the_list_alone_and_is_told_the_rest_are_made_at_the_machine()
    {
        var page = Page();
        var passed = new List<string>();
        foreach (var one in Six)
        {
            foreach (var member in one.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                _reached.Clear();
                var answer = member.Invoke(Given(page, one), [.. member.GetParameters().Select(p => Argument(p.ParameterType))]);
                if (_reached.Count > 0)
                {
                    Assert.Equal([member.Name], _reached);
                    passed.Add($"{one.Name}.{member.Name}");
                }
                else
                {
                    Assert.Contains("at the machine", await SaidAsync(answer));
                }
            }
        }

        Assert.Equal(Listed.Order(StringComparer.Ordinal), passed.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Of_the_interventions_a_paired_page_raises_no_budget_and_gives_none_with_another()
    {
        var commands = (ITaskCommands)Given(Page(), typeof(ITaskCommands));
        var passed = new List<Intervention>();
        foreach (var what in Enum.GetValues<Intervention>().Append((Intervention)99))
        {
            _reached.Clear();
            var outcome = await commands.InterveneAsync(Repository, "t", what);
            if (_reached.Count > 0)
            {
                passed.Add(what);
            }
            else
            {
                Assert.Contains("at the machine", outcome.Message);
            }

            _reached.Clear();
            Assert.False((await commands.InterveneAsync(Repository, "t", what, tokens: 1)).Done);
            Assert.Empty(_reached);
        }

        Assert.Equal([Intervention.Resume, Intervention.Retry, Intervention.SendBack, Intervention.GiveUp, Intervention.Merge], passed.Order());
    }

    [Fact]
    public async Task A_paired_page_raises_no_budget_by_approving_a_plan_or_a_change_of_one()
    {
        var moves = (IPlanMoves)Given(Page(), typeof(IPlanMoves));

        Assert.False((await moves.ApprovePlanAsync(Repository, Plan, 5)).Done);
        Assert.False((await moves.ApproveChangeAsync(Repository, Plan, 2)).Done);
        Assert.False((await moves.ApproveChangeAsync("another", Plan, 1)).Done);
        _change = _change with { Budget = 500 };
        var adding = await moves.ApproveChangeAsync(Repository, Plan, 1);

        Assert.Contains("at the machine", adding.Message);
        Assert.Empty(_reached);
    }

    [Theory]
    [InlineData(nameof(ISpecialistCommands.ActivateAsync))]
    [InlineData(nameof(ISpecialistCommands.ConfirmAsync))]
    [InlineData(nameof(ISpecialistCommands.DeclineAsync))]
    public async Task A_paired_page_neither_accepts_nor_declines_a_difference_changed_since_it_was_shown(string move)
    {
        const string name = "migration";
        using var data = new DataFolder();
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        });
        void Define(int cap)
        {
            repo.Write($"docs/salon/specialists/{name}.json", $$"""
                { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
                  "workflows": ["docs"], "cap": {{cap}} }
                """);
            repo.Commit($"cap {cap}");
        }

        Define(800);
        var listed = new RepositoryList(data.Path, repo.Source).Add(repo.Root);
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(data.Path);
        var own = new SpecialistCommands(
            new FixedRepositories(listed), repo.Source, data.Path, TimeProvider.System,
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<LandedWork>(repo.Source), tasks: null, turns: null,
            TestEngine.Of<PauseMovesFactory>(repo.Source));
        var page = PairedPage.Limit(new OptionalParts(specialists: own), new Feed(() => [])).Specialists!;
        // Only one that is active has a difference to confirm or decline.
        if (move != nameof(ISpecialistCommands.ActivateAsync))
        {
            Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);
            Define(900);
        }

        var shown = (await page.LookAsync(listed.Key, name)).State!.Standing.Difference!;
        Define(1000);
        var before = activations.Look(repository, name);

        var outcome = await (move switch
        {
            nameof(ISpecialistCommands.ActivateAsync) => page.ActivateAsync(listed.Key, name, shown),
            nameof(ISpecialistCommands.ConfirmAsync) => page.ConfirmAsync(listed.Key, name, shown),
            _ => page.DeclineAsync(listed.Key, name, shown),
        });

        Assert.False(outcome.Done);
        Assert.Contains("changed since it was shown", outcome.Message);
        var after = activations.Look(repository, name);
        Assert.Equal(
            (before.Active, before.Effective?.Definition.Cap, before.Declined),
            (after.Active, after.Effective?.Definition.Cap, after.Declined));
    }

    [Fact]
    public void A_paired_page_is_given_Tavily_s_figures_to_show()
    {
        var figures = Recorder.Of<ISearchFiguresFeed>(_reached);

        var page = PairedPage.Limit(new OptionalParts(searchFigures: figures), new Feed(() => []));

        Assert.Same(figures, page.SearchFigures);
    }

    [Fact]
    public void A_paired_page_links_an_address_in_a_text()
    {
        var plan = new RepositoryPlan(Repository, new PlanView { Address = Plan, Title = "T", Runs = true });
        var tasks = new Feed(() => [plan]) { Repositories = [new(Repository, @"C:\work\x") { Prefix = "TST" }] };
        using var page = new BunitContext();
        page.JSInterop.Mode = JSRuntimeMode.Loose;
        page.Services.AddSingleton(PairedPage.Limit(new OptionalParts(tasks: tasks), tasks))
            .AddSingleton<ITaskFeed>(tasks)
            .AddSingleton<IWorldFeed>(new ShownWorld(WorldView.Of([new(Repository)], [], [plan])))
            .AddSingleton<WorldSession>()
            .AddSingleton<WorkIndex>();

        var text = page.Render<MarkdownText>(p => p.Add(m => m.Text, "It is TST-PL-1.").Add(m => m.Repository, Repository));

        Assert.Equal("TST-PL-1", text.Find(".work-link").TextContent);
    }

    [Fact]
    public void No_component_is_given_one_of_the_six_past_the_page_s_own_parts()
    {
        var taken =
            from type in typeof(OptionalParts).Assembly.GetTypes().Concat(typeof(HostApp).Assembly.GetTypes())
            from property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            where property.IsDefined(typeof(InjectAttribute)) && Six.Contains(property.PropertyType)
            select $"{type.Name}.{property.Name}";

        Assert.Empty(taken);
    }

    private sealed class Feed(Func<IReadOnlyList<RepositoryPlan>> plans) : ITaskFeed
    {
        public event Action? Changed { add { } remove { } }

        public IReadOnlyList<RepositoryPlan> Plans => plans();
        public IReadOnlyList<RepositoryView> Repositories { get; init; } = [];
        public IReadOnlyList<TaskView> Tasks => [];
        public string? Problem => null;
        public TaskView? Find(string repository, string taskId) => null;
        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);
        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);
    }

    private sealed class ShownWorld(WorldView world) : IWorldFeed
    {
        public event Action? Changed { add { } remove { } }

        public WorldView World => world;
        public string? Notice => null;
        public DeskDetail? Desk(string nodeId) => null;
        public BoardDetail? Board(string nodeId) => null;
        public Conversation? Conversation(string id) => null;
    }
}
