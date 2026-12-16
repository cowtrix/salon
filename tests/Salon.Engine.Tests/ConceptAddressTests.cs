using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class ConceptAddressTests
{
    private static readonly Workflow Docs = Templates.Load("docs");

    private static FakeAttempt Asking(string kind = "CN") => new()
    {
        ToolCalls = [new FakeToolCall { Tool = AddressRequests.Tool, Select = [kind] }],
        Files = { ["docs/salon/concepts/TST-CN-1-term.md"] = "A term." },
    };

    private static FakeAttempt Editing => new() { Files = { ["docs/salon/concepts/TST-CN-9-old.md"] = "Changed." } };

    private static Task<TaskResult> Start(SimulatedTestRepo repo, FakeProvider provider, string id, string? newAddress = null, Workflow? workflow = null) =>
        repo.DriverWithChecks(provider).StartAsync(workflow ?? Docs, new TaskOptions { TaskId = id, NewAddress = newAddress, Description = "Write it." });

    private static FakeProvider Provider(params FakeAttempt[] attempts) => new(new FakeScript { Steps = { ["write"] = [.. attempts] } });

    private static string? Given(SimulatedTestRepo repo, string id) => TaskState.Fold(repo.Events(id)).Concept;

    private static Dictionary<string, long> Next(SimulatedTestRepo repo) => CatalogueFixtures.NextIn(CatalogueFixtures.FileOf(repo.Root));

    [Fact]
    public async Task A_docs_task_that_asks_as_it_starts_has_the_address_recorded_and_its_writer_is_told_it()
    {
        using var repo = new SimulatedTestRepo();
        var provider = Provider(Asking());

        await Start(repo, provider, "one", "CN");

        Assert.Equal("TST-CN-1", Given(repo, "one"));
        Assert.Contains("`TST-CN-1`", provider.Requests[0].Prompt);
        Assert.Empty(repo.Events("one").OfType<ConceptAddressed>());
        Assert.Equal(2, Next(repo)["CN"]);
    }

    [Fact]
    public async Task Tasks_asking_at_once_from_their_own_branches_get_different_addresses()
    {
        using var repo = new SimulatedTestRepo();

        await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Start(repo, Provider(Asking()), $"t{i}"))));

        Assert.Equal(
            ["TST-CN-1", "TST-CN-2", "TST-CN-3", "TST-CN-4"],
            Enumerable.Range(0, 4).Select(i => Given(repo, $"t{i}")).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_task_asking_again_in_a_later_attempt_keeps_its_one_address()
    {
        using var repo = new SimulatedTestRepo();
        // The first attempt asks and changes nothing, so it fails and the task is retried.
        var provider = Provider(Asking() with { Files = [] }, Asking());
        await Start(repo, provider, "one");

        await repo.DriverWithChecks(provider).RetryAsync("one");

        Assert.Equal("TST-CN-1", Given(repo, "one"));
        Assert.Single(repo.Events("one").OfType<ConceptAddressed>());
        Assert.Contains("`TST-CN-1`", provider.Requests.Where(r => r.StepId == Docs.Steps[0].Id).Last().Prompt);
        Assert.Equal(2, Next(repo)["CN"]);
    }

    [Fact]
    public async Task A_start_cut_off_after_the_number_was_given_gets_the_same_one_when_started_again()
    {
        using var repo = new SimulatedTestRepo();
        // The task's branch is in the way, so the start fails after both numbers were given.
        repo.CreateBranch("tst/tk-1");
        await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, Provider(Asking()), "one", "CN"));

        await Start(repo, Provider(Asking()), "one", "CN");

        Assert.Equal("TST-CN-1", Given(repo, "one"));
        Assert.Equal(2, Next(repo)["CN"]);
    }

    [Fact]
    public async Task A_change_to_a_concept_that_exists_asks_for_nothing_and_spends_no_number()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/concepts/TST-CN-9-old.md", "A term.");
        repo.Commit("a concept");

        await Start(repo, Provider(Editing), "one");

        Assert.Null(Given(repo, "one"));
        Assert.False(Next(repo).ContainsKey("CN"));
    }

    [Fact]
    public async Task A_new_concept_is_numbered_above_those_that_were_numbered_by_hand()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/concepts/TST-CN-9-old.md", "A term.");
        repo.Commit("a concept");

        await Start(repo, Provider(Asking()), "one", "CN");

        Assert.Equal("TST-CN-10", Given(repo, "one"));
    }

    [Theory]
    [InlineData("docs", "PL")]
    [InlineData("direct", "CN")]
    public async Task A_start_asking_for_an_address_its_workflow_does_not_allow_is_refused_before_any_number(string workflow, string kind)
    {
        using var repo = new SimulatedTestRepo();
        // The direct template may write anywhere, so it is narrowed to code.
        var asked = Templates.Load(workflow);
        if (workflow == "direct")
        {
            asked = asked.WithinTerritory(["src/**"]);
        }

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, Provider(Asking()), "one", kind, asked));

        Assert.Contains($"No {kind} address is given", e.Message);
        Assert.False(File.Exists(CatalogueFixtures.FileOf(repo.Root)));
        Assert.False(Directory.Exists(repo.TasksDirectory));
    }

    [Fact]
    public async Task A_docs_step_asking_for_a_plan_address_is_refused_and_no_plan_number_is_spent()
    {
        using var repo = new SimulatedTestRepo();

        await Start(repo, Provider(Asking("PL")), "one");

        Assert.Equal(AddressRequests.Tool, Assert.Single(repo.Events("one").OfType<ToolCallRefused>()).Tool);
        Assert.False(Next(repo).ContainsKey("PL"));
        Assert.Null(Given(repo, "one"));
    }

    [Fact]
    public async Task An_address_is_given_though_the_catalogue_could_not_be_committed_and_the_task_says_why()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(".gitignore", "docs/salon/catalogue.json\n");
        repo.Commit("ignore the catalogue");

        var result = await Start(repo, Provider(Asking()), "one");

        Assert.Equal("TST-CN-1", Given(repo, "one"));
        Assert.Contains("was not committed", result.CatalogueUncommitted);
    }
}
