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
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private void Two() => _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath)];

    private void WithCommands() => Services.AddSingleton<ITaskCommands>(_commands);

    private static TaskView In(string repository, TaskView task) => task with { Repository = repository };

    private IRenderedComponent<TasksPage> StartForm()
    {
        var page = Render<TasksPage>();
        page.Find("button.new-task").Click();
        return page;
    }

    [Fact]
    public void With_nothing_listed_the_page_says_salon_needs_a_repository_and_offers_to_add_one_but_no_task()
    {
        _feed.Repositories = [];
        WithCommands();
        Services.AddSingleton<IFolders>(new FakeFolders());

        var page = Render<TasksPage>();

        Assert.Equal("Salon works on git repositories. Add one to begin.", page.Find(".empty p").TextContent);
        Assert.Equal("Add repository", page.Find(".empty button.primary").TextContent);
        Assert.Empty(page.FindAll(".empty code"));
        Assert.Empty(page.FindAll(".new-task"));
        Assert.Empty(page.FindAll(".task-list"));
    }

    [Fact]
    public void With_nothing_listed_a_host_with_commands_and_no_folders_gets_the_command_to_type()
    {
        _feed.Repositories = [];
        WithCommands();

        var page = Render<TasksPage>();

        Assert.Equal("salon repos add", page.Find(".empty code").TextContent);
        Assert.Empty(page.FindAll(".empty button"));
    }

    [Fact]
    public void With_nothing_listed_a_host_that_offers_no_commands_gets_the_command_to_type()
    {
        _feed.Repositories = [];

        var page = Render<TasksPage>();

        Assert.Equal("salon repos add", page.Find(".empty code").TextContent);
        Assert.Empty(page.FindAll(".empty button"));
    }

    [Fact]
    public void With_nothing_listed_a_host_that_offers_no_commands_gets_the_command_to_type_and_nothing_to_press()
    {
        _feed.Repositories = [];

        var page = Render<TasksPage>();

        Assert.Equal("salon repos add", page.Find(".empty code").TextContent);
        Assert.Empty(page.FindAll("button.danger, button.new-task"));
    }

    [Fact]
    public void With_several_repositories_each_task_sits_under_its_own_and_links_to_its_own_page()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")), In(Other, Samples.Running()));

        var page = Render<TasksPage>();
        var sections = page.FindAll(".outline > .branch");

        Assert.Equal(["demo", "other"], sections.Select(s => s.QuerySelector(".row.is-repository .what")!.TextContent));
        Assert.Equal(["r/demo/tasks/same"], sections[0].QuerySelectorAll(".row.is-task a.open").Select(a => a.GetAttribute("href")));
        Assert.Equal(["r/other/tasks/same", "r/other/tasks/20261125-0930-reviewed"], sections[1].QuerySelectorAll(".row.is-task a.open").Select(a => a.GetAttribute("href")));
        Assert.Equal(["In other", "Fix the importer"], sections[1].QuerySelectorAll(".row.is-task .what").Select(w => w.TextContent));
    }

    [Fact]
    public void A_task_waiting_on_you_links_to_its_own_page_and_says_where_to_decide_it_when_selected()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")));

        var page = Render<TasksPage>();
        var rows = page.FindAll(".row.is-task");

        Assert.Equal(["r/demo/tasks/same", "r/other/tasks/same"], rows.Select(r => r.QuerySelector("a.open")!.GetAttribute("href")));
        rows[1].Click();
        Assert.Contains($"Decide in a terminal in {OtherPath}:", page.Find("aside.column").TextContent);
    }

    [Fact]
    public void No_task_can_be_started_in_a_missing_repository()
    {
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath, Missing: true), new("third", @"D:\code\third")];
        WithCommands();

        var page = StartForm();

        Assert.Equal(["demo", "third"], page.FindAll("#start-repository option").Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void With_every_repository_missing_there_is_no_new_task()
    {
        _feed.Repositories = [new(Other, OtherPath, Missing: true)];
        WithCommands();

        Assert.Empty(Render<TasksPage>().FindAll(".new-task"));
    }

    [Fact]
    public void A_list_that_cannot_be_read_is_said_at_the_top_while_the_last_list_stays()
    {
        _feed.Problem = Samples.Markup;
        _feed.With(Samples.AtGate());

        var page = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder =>
        {
            builder.OpenComponent<TasksPage>(0);
            builder.CloseComponent();
        })));

        Assert.Contains("The list of repositories cannot be read.", page.Find("main > .banner.failed").TextContent);
        Assert.Contains(Samples.Markup, page.Find("main > .banner.failed").TextContent);
        Assert.Empty(page.FindAll("script"));
        Assert.Single(page.FindAll("main .row.is-task"));
        Assert.Single(page.FindAll(".side-list li"));

        _feed.Problem = null;
        _feed.Publish(Samples.AtGate());

        page.WaitForAssertion(() => Assert.DoesNotContain("cannot be read", page.Markup));
    }

    [Fact]
    public void With_several_repositories_the_start_form_asks_which_and_names_none_in_its_heading()
    {
        Two();
        WithCommands();

        var page = StartForm();

        Assert.Equal("New task", page.Find("#start-heading").TextContent);
        Assert.Equal([("demo", FakeFeed.DemoPath), ("other", OtherPath)], page.FindAll("#start-repository option").Select(o => (o.TextContent, o.GetAttribute("title")!)));
    }

    [Fact]
    public void The_start_form_offers_the_chosen_repositorys_workflows_and_starts_the_task_there()
    {
        Two();
        WithCommands();
        var page = StartForm();
        Assert.Equal(["demo", "other"], page.FindAll("#start-repository option").Select(o => o.GetAttribute("value")));
        Assert.Equal(["direct", "light", "custom.json"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));
        page.Find("#start-workflow").Change("light");

        page.Find("#start-repository").Change(Other);

        Assert.Equal(["direct", "only-in-other"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));
        page.Find("#start-description").Change("Do it there");
        page.Find("form.start").Submit();

        Assert.Equal([(Other, "Do it there", "direct", null)], _commands.Started);
        Assert.EndsWith("/r/other/tasks/20261125-1000-light", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void A_workflow_chosen_in_the_second_repository_is_the_one_sent()
    {
        Two();
        WithCommands();
        var page = StartForm();
        page.Find("#start-repository").Change(Other);
        page.Find("#start-workflow").Change("only-in-other");

        page.Find("form.start").Submit();

        Assert.Equal((Other, "only-in-other"), (_commands.Started.Single().Repository, _commands.Started.Single().Workflow));
    }

    [Fact]
    public void When_the_chosen_repository_leaves_the_list_the_form_falls_back_to_the_first()
    {
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath), new("third", @"D:\code\third")];
        WithCommands();
        var page = StartForm();
        page.Find("#start-repository").Change(Other);

        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new("third", @"D:\code\third")];
        _feed.Publish();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("#start-repository option").Count));
        page.Find("form.start").Submit();

        Assert.Equal(FakeFeed.Demo, _commands.Started.Single().Repository);
    }

    [Fact]
    public void A_task_page_shows_the_task_of_its_own_repository_when_another_has_the_same_id()
    {
        Two();
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")));
        _feed.Changes["same"] = "diff --git a/demo b/demo";

        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.TaskId, "same"));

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
    public void A_task_page_for_an_unknown_repository_or_task_is_not_found(string repository, string taskId)
    {
        _feed.With(Samples.AtGate("same"));

        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, repository).Add(p => p.TaskId, taskId));

        Assert.Equal("Task not found", page.Find("h1").TextContent);
    }

    [Fact]
    public void Deciding_on_a_task_page_reaches_the_tasks_own_repository()
    {
        Two();
        WithCommands();
        _feed.With(Samples.AtGate("same"), In(Other, Samples.AtGate("same")));
        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.TaskId, "same"));

        page.FindAll(".banner.awaiting button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal([(Other, "same", true, "")], _commands.Decided);
    }

    [Fact]
    public void Deciding_from_the_list_reaches_the_tasks_own_repository()
    {
        Two();
        WithCommands();
        _feed.With(Samples.AtGate("same"), In(Other, Samples.AtGate("same")));
        var page = Render<TasksPage>();

        page.Find("[id='row:other/same'] button.twist").Click();
        page.Find("[id='row:other/same/approve']").Click();
        page.FindAll("aside.column .banner.awaiting button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal([(Other, "same", true, "")], _commands.Decided);
    }

    [Fact]
    public void A_task_nothing_drives_says_which_folder_to_resume_it_in()
    {
        Two();
        _feed.With(In(Other, Samples.Running()));

        var page = Render<TaskPage>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.TaskId, "20261125-0930-reviewed"));

        var banner = page.Find(".banner.failed");
        Assert.Contains($"In a terminal in {OtherPath}:", banner.TextContent);
        Assert.Equal(["salon resume 20261125-0930-reviewed", "salon abandon 20261125-0930-reviewed"], banner.QuerySelectorAll("code").Select(c => c.TextContent));
    }

    [Fact]
    public void The_gate_of_a_step_reaches_its_repository()
    {
        WithCommands();
        var task = In(Other, Samples.AtGate());
        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Repository, Other).Add(p => p.TaskId, task.TaskId).Add(p => p.Step, task.FindStep("approve")!));

        detail.FindAll("button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal(Other, _commands.Decided.Single().Repository);
    }
}

public class RepositoryPageTests : BunitContext
{
    private const string Other = "other";
    private const string OtherPath = @"D:\code\other";

    private readonly FakeFeed _feed = new() { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath)] };
    private readonly FakeCommands _commands = new();

    public RepositoryPageTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private void WithCommands() => Services.AddSingleton<ITaskCommands>(_commands);

    private IRenderedComponent<RepositoryPage> Open(string repository = Other) =>
        Render<RepositoryPage>(parameters => parameters.Add(p => p.Repository, repository));

    // With nothing selected the column shows the repository's Desk; its folder and removal show once the repository is selected.
    private IRenderedComponent<RepositoryPage> OpenSelected(string repository = Other)
    {
        var page = Open(repository);
        page.InvokeAsync(() => Services.GetRequiredService<WorldSession>().Select(repository)).GetAwaiter().GetResult();
        return page;
    }

    private static TaskView In(string repository, TaskView task) => task with { Repository = repository };

    private static AngleSharp.Dom.IElement Remove(IRenderedComponent<RepositoryPage> page) => page.Find("aside.column button.danger");

    [Fact]
    public void It_is_headed_by_the_repositorys_name_and_the_column_has_its_folder_and_removal()
    {
        WithCommands();

        var page = OpenSelected();

        Assert.Equal(Other, page.Find("h1").TextContent);
        Assert.Equal(OtherPath, page.Find("aside.column .repository").TextContent);
        Assert.Equal("Remove from salon", Remove(page).TextContent);
        Assert.Equal("Nothing in the repository is touched.", Remove(page).GetAttribute("title"));
    }

    [Fact]
    public void A_host_that_offers_no_commands_gets_the_folder_and_no_buttons()
    {
        var page = OpenSelected();

        Assert.Equal(OtherPath, page.Find("aside.column .repository").TextContent);
        Assert.Empty(page.FindAll("button.danger, button.new-task"));
    }

    [Fact]
    public void It_lists_the_repositorys_own_tasks_and_no_others_without_naming_the_repository_on_each()
    {
        _feed.With(Samples.AtGate("same", "In demo"), In(Other, Samples.AtGate("same", "In other")), In(Other, Samples.Running()));

        var page = Open();

        Assert.Equal(["r/other/tasks/same", "r/other/tasks/20261125-0930-reviewed"], page.FindAll(".row.is-task a.open").Select(a => a.GetAttribute("href")));
        Assert.Equal(["In other", "Fix the importer"], page.FindAll(".row.is-task .what").Select(w => w.TextContent));
        Assert.Single(page.FindAll(".row.is-repository"));
        Assert.DoesNotContain("In demo", page.Markup);
    }

    [Fact]
    public void Only_the_repositorys_own_tasks_are_waiting_on_you_there()
    {
        _feed.With(Samples.AtGate("first", "In demo"), Samples.Escalated(), In(Other, Samples.AtGate("second", "In other")), In(Other, Samples.Running()));

        var page = Open();

        Assert.Equal(["Waiting on you", "Under way"], page.FindAll(".group-name").Select(g => g.TextContent));
        Assert.Equal(["r/other/tasks/second"], page.FindAll(".row.is-task.awaiting a.open").Select(a => a.GetAttribute("href")));
    }

    [Fact]
    public void A_repository_with_no_tasks_holds_only_its_desk()
    {
        _feed.With(Samples.AtGate());

        var page = Open();

        Assert.Empty(page.FindAll(".row.is-task"));
        Assert.Equal([WorldView.DeskNodeId(Other)], page.FindAll(".row:not(.is-repository)").Select(r => r.GetAttribute("id")!["row:".Length..]));
        Assert.Empty(Open(FakeFeed.Demo).FindAll(".none"));
    }

    [Fact]
    public void New_task_starts_the_task_in_this_repository_without_asking_which()
    {
        WithCommands();
        var page = Open();

        page.Find("button.new-task").Click();

        Assert.Equal("New task in other", page.Find("#start-heading").TextContent);
        Assert.Empty(page.FindAll("#start-repository"));
        Assert.Equal(["direct", "only-in-other"], page.FindAll("#start-workflow option").Select(o => o.GetAttribute("value")));

        page.Find("#start-description").Change("Do it here");
        page.Find("form.start").Submit();

        Assert.Equal([(Other, "Do it here", "direct", null)], _commands.Started);
        Assert.EndsWith("/r/other/tasks/20261125-1000-light", Navigation.Uri);
    }

    [Fact]
    public void A_missing_repository_says_its_folder_has_gone_and_can_be_removed_but_not_given_a_task()
    {
        _feed.Repositories = [new(Other, OtherPath, Missing: true)];
        _feed.With(In(Other, Samples.AtGate()));
        WithCommands();

        var page = OpenSelected();

        Assert.Equal($"The folder {OtherPath} is not there, or is no longer a git repository.", page.Find("p.banner.failed").TextContent);
        Assert.Empty(page.FindAll(".new-task"));
        Assert.NotNull(Remove(page));
    }

    [Theory]
    [InlineData("nowhere")]
    [InlineData("Other")]
    [InlineData(Samples.Markup)]
    public void An_unknown_key_says_the_repository_is_not_found_and_links_back(string key)
    {
        WithCommands();

        var page = Open(key);

        Assert.Equal("Repository not found", page.Find("h1").TextContent);
        Assert.Equal(key, page.Find("p code").TextContent);
        Assert.Equal("", page.Find("p a").GetAttribute("href"));
        Assert.Empty(page.FindAll("button"));
        Assert.Empty(page.FindAll("script"));
    }

    [Fact]
    public async Task A_repository_added_while_its_page_is_open_shows_and_a_disposed_page_stops_listening_the_page_alone_while_there_is_no_repository_and_with_its_frame_once_there_is()
    {
        _feed.Repositories = [];
        var page = Open();
        Assert.Equal("Repository not found", page.Find("h1").TextContent);
        Assert.Equal(1, _feed.Listeners);

        _feed.Repositories = [new(Other, OtherPath)];
        _feed.Publish(In(Other, Samples.Running()));

        page.WaitForAssertion(() => Assert.Equal(Other, page.Find("h1").TextContent));
        Assert.Single(page.FindAll(".row.is-task"));
        Assert.Equal(2, _feed.Listeners);

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }

    [Fact]
    public void Removing_sends_the_repositorys_key_once_and_goes_to_all_tasks()
    {
        WithCommands();
        Navigation.NavigateTo("r/other");
        var page = OpenSelected();

        Remove(page).Click();

        Assert.Equal([Other], _commands.Removed);
        Assert.Empty(_commands.Added);
        Assert.Equal(Navigation.BaseUri, Navigation.Uri);
    }

    [Fact]
    public void A_removal_that_is_refused_says_why_as_text_and_stays_on_the_page()
    {
        WithCommands();
        _commands.Answer = new CommandOutcome(false, Samples.Markup);
        Navigation.NavigateTo("r/other");
        var page = OpenSelected();

        Remove(page).Click();

        Assert.Equal(Samples.Markup, page.Find("div.banner.failed").TextContent);
        Assert.Empty(page.FindAll("script"));
        Assert.Equal("r/other", new Uri(Navigation.Uri).AbsolutePath.TrimStart('/'));
        Assert.False(Remove(page).HasAttribute("disabled"));
    }

    [Fact]
    public void A_second_press_while_a_removal_is_under_way_sends_nothing()
    {
        WithCommands();
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        Navigation.NavigateTo("r/other");
        var page = OpenSelected();

        Remove(page).Click();
        Remove(page).Click();

        Assert.Equal([Other], _commands.Removed);
        Assert.True(Remove(page).HasAttribute("disabled"));
        Assert.Equal("r/other", new Uri(Navigation.Uri).AbsolutePath.TrimStart('/'));

        _commands.Pending.SetResult(_commands.Answer);

        page.WaitForAssertion(() => Assert.Equal(Navigation.BaseUri, Navigation.Uri));
    }
}
