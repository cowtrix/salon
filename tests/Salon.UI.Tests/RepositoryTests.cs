using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class RepositoryTests : BunitContext
{
    private const string Other = "other";
    private const string OtherPath = @"D:\code\other";

    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new();

    public RepositoryTests()
    {
        Services.AddSingleton<IRunFeed>(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void Two() => _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath)];

    private void WithCommands() => Services.AddSingleton<IRunCommands>(_commands);

    private static RunView In(string repository, RunView run) => run with { Repository = repository };

    [Fact]
    public void With_nothing_listed_the_page_says_how_to_add_a_repository_and_offers_no_start()
    {
        _feed.Repositories = [];
        WithCommands();

        var page = Render<RunsPage>();

        Assert.Contains("No repository is listed yet.", page.Markup);
        Assert.Equal("salon repos add", page.Find(".empty code").TextContent);
        Assert.Empty(page.FindAll(".start"));
        Assert.Empty(page.FindAll(".repository-runs"));
        Assert.NotNull(page.Find("#add-repository"));
    }

    [Fact]
    public void Runs_are_grouped_under_their_repository_each_with_its_folder_and_its_own_addresses()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")), In(Other, Samples.Running()));

        var page = Render<RunsPage>();
        var sections = page.FindAll(".repository-runs");

        Assert.Equal(["demo 1", "other 2"], sections.Select(s => s.QuerySelector("h2")!.TextContent.Trim()));
        Assert.Equal([FakeFeed.DemoPath, OtherPath], sections.Select(s => s.QuerySelector(".repository")!.TextContent));
        Assert.Equal(["r/demo/runs/same"], sections[0].QuerySelectorAll("tbody a").Select(a => a.GetAttribute("href")));
        Assert.Equal(["r/other/runs/same", "r/other/runs/20261125-0930-reviewed"], sections[1].QuerySelectorAll("tbody a").Select(a => a.GetAttribute("href")));
        Assert.Contains("In demo", sections[0].TextContent);
        Assert.DoesNotContain("In other", sections[0].TextContent);
    }

    [Fact]
    public void A_run_waiting_on_you_names_its_repository_and_links_to_its_own_page()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")));

        var items = Render<RunsPage>().FindAll(".inbox-item");

        Assert.Equal(["r/demo/runs/same", "r/other/runs/same"], items.Select(i => i.QuerySelector("a")!.GetAttribute("href")));
        Assert.Contains("in demo", items[0].TextContent);
        Assert.Contains("in other", items[1].TextContent);
        Assert.Contains($"Decide in a terminal in {OtherPath}:", items[1].TextContent);
    }

    [Fact]
    public void A_repository_with_no_runs_says_so_under_its_own_heading()
    {
        Two();
        _feed.With(Samples.AtGate());

        var sections = Render<RunsPage>().FindAll(".repository-runs");

        Assert.DoesNotContain("No runs in", sections[0].TextContent);
        Assert.Contains("No runs in other yet.", sections[1].TextContent);
        Assert.Contains($"in a terminal in {OtherPath}, and it will appear", sections[1].TextContent);
    }

    [Fact]
    public void A_missing_repository_is_shown_as_missing_and_no_run_can_be_started_in_it()
    {
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath, Missing: true)];
        WithCommands();

        var page = Render<RunsPage>();

        Assert.Contains("This folder is not there", page.FindAll(".repository-runs")[1].QuerySelector(".banner.failed")!.TextContent);
        Assert.Empty(page.FindAll(".repository-runs")[0].QuerySelectorAll(".banner"));
        Assert.Equal(["demo"], page.FindAll("#start-repository option").Select(o => o.GetAttribute("value")));
        Assert.Contains("missing", page.FindAll(".repository-list li")[1].TextContent);
    }

    [Fact]
    public void With_every_repository_missing_there_is_no_start_form()
    {
        _feed.Repositories = [new(Other, OtherPath, Missing: true)];
        WithCommands();

        Assert.Empty(Render<RunsPage>().FindAll(".start"));
    }

    [Fact]
    public void A_list_that_cannot_be_read_is_said_at_the_top_while_the_last_list_stays()
    {
        _feed.Problem = Samples.Markup;
        _feed.With(Samples.AtGate());

        var page = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder =>
        {
            builder.OpenComponent<RunsPage>(0);
            builder.CloseComponent();
        })));

        Assert.Contains("The list of repositories cannot be read.", page.Find("main > .banner.failed").TextContent);
        Assert.Contains(Samples.Markup, page.Find("main > .banner.failed").TextContent);
        Assert.Empty(page.FindAll("script"));
        Assert.Single(page.FindAll(".repository-runs"));

        _feed.Problem = null;
        _feed.Publish(Samples.AtGate());

        page.WaitForAssertion(() => Assert.DoesNotContain("cannot be read", page.Markup));
    }

    [Fact]
    public void The_header_counts_the_repositories_follows_the_list_and_claims_nothing_else()
    {
        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "body"))));

        Assert.Equal("1 repository", layout.Find("header .repository").TextContent);
        Assert.DoesNotContain("read-only", layout.Markup);
        Assert.DoesNotContain(FakeFeed.DemoPath, layout.Markup);

        Two();
        _feed.Publish();

        layout.WaitForAssertion(() => Assert.Equal("2 repositories", layout.Find("header .repository").TextContent));
    }

    [Fact]
    public void The_start_form_offers_the_chosen_repositorys_workflows_and_starts_the_run_there()
    {
        Two();
        WithCommands();
        var page = Render<RunsPage>();
        Assert.Equal(["demo", "other"], page.FindAll("#start-repository option").Select(o => o.GetAttribute("value")));
        Assert.Equal(["direct", "light", "custom.json"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));
        page.Find("#start-workflow").Change("light");

        page.Find("#start-repository").Change(Other);

        Assert.Equal(["direct", "only-in-other"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));
        page.Find("#start-task").Change("Do it there");
        page.Find(".start form").Submit();

        Assert.Equal([(Other, "Do it there", "direct", null)], _commands.Started);
        Assert.EndsWith("/r/other/runs/20261125-1000-light", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void A_workflow_chosen_in_the_second_repository_is_the_one_sent()
    {
        Two();
        WithCommands();
        var page = Render<RunsPage>();
        page.Find("#start-repository").Change(Other);
        page.Find("#start-workflow").Change("only-in-other");

        page.Find(".start form").Submit();

        Assert.Equal((Other, "only-in-other"), (_commands.Started.Single().Repository, _commands.Started.Single().Workflow));
    }

    [Fact]
    public void When_the_chosen_repository_leaves_the_list_the_form_falls_back_to_the_first()
    {
        Two();
        WithCommands();
        var page = Render<RunsPage>();
        page.Find("#start-repository").Change(Other);

        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath)];
        _feed.Publish();
        page.WaitForAssertion(() => Assert.Single(page.FindAll("#start-repository option")));
        page.Find(".start form").Submit();

        Assert.Equal(FakeFeed.Demo, _commands.Started.Single().Repository);
    }

    [Fact]
    public void A_run_page_shows_the_run_of_its_own_repository_when_another_has_the_same_id()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")));
        _feed.Changes["same"] = "diff --git a/demo b/demo";

        var page = Render<RunPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.RunId, "same"));

        Assert.Equal("In other", page.Find("h1").TextContent);
        Assert.Contains(OtherPath, page.Find("dl.facts").TextContent);
        Assert.Contains("other", page.Find(".crumbs").TextContent);
        page.FindAll("[role=tab]").Single(t => t.TextContent == "Change").Click();
        page.WaitForAssertion(() => Assert.DoesNotContain("demo b/demo", page.Markup));
    }

    [Theory]
    [InlineData("nowhere", "same")]
    [InlineData("other", "same")]
    [InlineData("Demo", "same")]
    [InlineData("demo", "absent")]
    public void A_run_page_for_an_unknown_repository_or_run_is_not_found(string repository, string runId)
    {
        _feed.With(Samples.AtGate("same"));

        var page = Render<RunPage>(parameters => parameters.Add(p => p.Repository, repository).Add(p => p.RunId, runId));

        Assert.Equal("Run not found", page.Find("h1").TextContent);
    }

    [Fact]
    public void Deciding_on_a_run_page_reaches_the_runs_own_repository()
    {
        Two();
        WithCommands();
        _feed.With(Samples.AtGate("same"), In(Other, Samples.AtGate("same")));
        var page = Render<RunPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.RunId, "same"));

        page.FindAll(".banner.awaiting button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal([(Other, "same", true, "")], _commands.Decided);
    }

    [Fact]
    public void Deciding_from_the_list_reaches_the_runs_own_repository()
    {
        Two();
        WithCommands();
        _feed.With(Samples.AtGate("same"), In(Other, Samples.AtGate("same")));
        var page = Render<RunsPage>();

        page.FindAll(".inbox-item")[1].QuerySelectorAll("button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal([(Other, "same", true, "")], _commands.Decided);
    }

    [Fact]
    public void A_run_nothing_drives_says_which_folder_to_resume_it_in()
    {
        Two();
        _feed.With(In(Other, Samples.Running()));

        var page = Render<RunPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.RunId, "20261125-0930-reviewed"));

        Assert.Contains($"In a terminal in {OtherPath}, salon resume 20261125-0930-reviewed continues it.", page.Find(".banner.failed").TextContent);
    }

    [Fact]
    public void Adding_a_repository_sends_its_path_once_and_clears_the_box()
    {
        WithCommands();
        var page = Render<RunsPage>();
        page.Find("#add-repository").Change(OtherPath);

        page.Find(".repositories form").Submit();

        Assert.Equal([OtherPath], _commands.Added);
        Assert.Equal("", page.Find("#add-repository").GetAttribute("value") ?? "");
        Assert.Empty(page.FindAll(".repositories .banner"));
    }

    [Fact]
    public void A_path_that_is_refused_shows_why_as_text_and_stays_in_the_box()
    {
        WithCommands();
        _commands.Answer = new CommandOutcome(false, Samples.Markup);
        var page = Render<RunsPage>();
        page.Find("#add-repository").Change(OtherPath);

        page.Find(".repositories form").Submit();

        Assert.Equal(Samples.Markup, page.Find(".repositories .banner.failed").TextContent);
        Assert.Empty(page.FindAll("script"));
        Assert.Equal(OtherPath, page.Find("#add-repository").GetAttribute("value"));
    }

    [Fact]
    public void Removing_a_repository_sends_its_key()
    {
        Two();
        WithCommands();
        var page = Render<RunsPage>();

        page.FindAll(".repository-list button")[1].Click();

        Assert.Equal([Other], _commands.Removed);
        Assert.Empty(_commands.Added);
    }

    [Fact]
    public void A_second_press_while_the_list_is_being_changed_sends_nothing()
    {
        Two();
        WithCommands();
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var page = Render<RunsPage>();

        page.FindAll(".repository-list button")[1].Click();
        page.FindAll(".repository-list button")[0].Click();
        page.Find(".repositories form").Submit();

        Assert.Equal([Other], _commands.Removed);
        Assert.Empty(_commands.Added);
        Assert.All(page.FindAll(".repositories button"), b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    public void The_gate_of_a_step_reaches_its_repository()
    {
        WithCommands();
        var run = In(Other, Samples.AtGate());
        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.RunId, run.RunId).Add(p => p.Step, run.FindStep("approve")!));

        detail.FindAll("button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal(Other, _commands.Decided.Single().Repository);
    }
}
