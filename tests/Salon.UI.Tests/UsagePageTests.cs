using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

internal sealed class FakeUsageFeed : IUsageFeed
{
    public DateTimeOffset Now { get; set; } = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Utc;

    public Dictionary<string, IReadOnlyList<Spent>> Desks { get; } = [];

    public Dictionary<string, SalonConfig> Configs { get; } = [];

    public Dictionary<string, long> Allowances { get; } = [];

    public IReadOnlyList<Spent> Desk(string repository) => Desks.GetValueOrDefault(repository) ?? [];

    public SalonConfig? Config(string repository) => Configs.GetValueOrDefault(repository);

    public long Allowed(string repository) => Allowances.GetValueOrDefault(repository);

    public HashSet<string> Unread { get; } = [];

    public bool Knows(string repository) => !Unread.Contains(repository);

    public event Action? Changed;

    public void Raise() => Changed?.Invoke();
}

internal sealed class FakeSpendingCommands : ISpendingCommands
{
    public List<(string Repository, long Tokens)> Allowed { get; } = [];

    public string? Answer { get; set; }

    public Task<string?> AllowAsync(string repository, long tokens)
    {
        Allowed.Add((repository, tokens));
        return Task.FromResult(Answer);
    }
}

internal sealed class FakeSearchFiguresFeed : ISearchFiguresFeed
{
    public SearchFigures Figures { get; set; } = new(null, Failed: false);

    public int Openings { get; private set; }

    public void Opened() => Openings++;

    public event Action? Changed;

    public void Raise() => Changed?.Invoke();
}

public class UsagePageTests : BunitContext
{
    private sealed class Clock : IPageClock
    {
        public DateTimeOffset Now { get; set; }

        public Action? Tick { get; private set; }

        public IDisposable Every(TimeSpan period, Action tick)
        {
            Tick = tick;
            return new Ticking();
        }

        private sealed class Ticking : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private const string Other = "other";

    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly ArchiveFeed _feed = new() { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, @"D:\code\other")] };

    private readonly FakeUsageFeed _usage = new();

    public UsagePageTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<IUsageFeed>(_usage);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static Spent Spend(DateTimeOffset at, string provider, string model, long input, long output, long cached = 0) =>
        new(at, provider, model, input, output, cached);

    private static TaskView Task(string repository, string id, params Spent[] spending) =>
        Samples.AtGate(id) with { Repository = repository, Spending = spending };

    /// <summary>A task that sent searches and reported no tokens.</summary>
    private static TaskView Searched(string repository, string id, params DateTimeOffset[] at) =>
        Task(repository, id) with { Searches = at };

    private static SalonConfig Config(long? limit = null, Dictionary<string, double>? weights = null) => new()
    {
        Models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b" },
        Weights = weights ?? [],
        Limit = limit is { } tokens ? new LimitConfig { Tokens = tokens } : null,
    };

    private IRenderedComponent<UsagePage> Open() => Render<UsagePage>();

    private static string[][] Rows(IRenderedComponent<UsagePage> cut, string section) =>
        [.. cut.FindAll($"section.{section} tbody tr").Select(r => r.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToArray())];

    private static string[] Footer(IRenderedComponent<UsagePage> cut, string section) =>
        [.. cut.Find($"section.{section} tfoot tr").Children.Select(c => c.TextContent.Trim())];

    private static void Range(IRenderedComponent<UsagePage> cut, string label) =>
        cut.FindAll("[role=tab]").Single(t => t.TextContent == label).Click();

    [Fact]
    public void With_no_spending_it_says_no_tokens_were_reported_and_shows_no_tables()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a")];

        var cut = Open();

        Assert.Single(cut.FindAll(".empty"));
        Assert.Empty(cut.FindAll("table"));
        Assert.Empty(cut.FindAll("[role=tab]"));
    }

    [Fact]
    public void Spending_by_model_gives_each_provider_and_model_its_tokens_weight_and_weighted_total()
    {
        _usage.Configs[FakeFeed.Demo] = Config(weights: new() { ["strong"] = 4 });
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 100, 20, 50), Spend(Now, "fake", "model-b", 10, 5)),
            Task(FakeFeed.Demo, "b", Spend(Now, "", "", 5, 5)),
        ];

        var cut = Open();

        Assert.Equal(
            [
                ["fake", "model-a", "1", "50", "20", "70"],
                ["fake", "model-b", "4", "10", "5", "60"],
                ["Unnamed", "Unnamed", "1", "5", "5", "10"],
            ],
            Rows(cut, "usage-models"));
        Assert.Equal(["Total", "65", "30", "140"], Footer(cut, "usage-models"));
    }

    [Fact]
    public void A_count_from_a_million_is_drawn_short_with_the_exact_figure_in_a_tip_a_key_can_open()
    {
        _usage.Configs[FakeFeed.Demo] = Config(weights: new() { ["strong"] = 4 });
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 12_478_532, 20), Spend(Now, "fake", "model-b", 10, 5))];

        var cut = Open();

        Assert.Equal(
            [
                ["fake", "model-a", "1", "12.4M", "20", "12.4M"],
                ["fake", "model-b", "4", "10", "5", "60"],
            ],
            Rows(cut, "usage-models"));
        Assert.Equal(["Total", "12.4M", "25", "12.4M"], Footer(cut, "usage-models"));
        var row = cut.FindAll("section.usage-models tbody tr")[0];
        var large = row.QuerySelector("[data-label=In] [data-tip]")!;
        Assert.Equal(("12,478,532", "0"), (large.GetAttribute("data-tip"), large.GetAttribute("tabindex")));
        Assert.Empty(row.QuerySelectorAll("[data-label=Out] [data-tip], [data-label=Out] [tabindex]"));
    }

    [Fact]
    public void A_model_given_more_than_one_weight_in_the_range_lists_them_all()
    {
        _usage.Configs[FakeFeed.Demo] = Config(weights: new() { ["strong"] = 3 });
        _usage.Configs[Other] = Config();
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-b", 1, 0)),
            Task(Other, "b", Spend(Now, "fake", "model-b", 1, 0)),
        ];

        var cut = Open();

        Assert.Equal("1 / 3", Assert.Single(Rows(cut, "usage-models"))[2]);
    }

    [Fact]
    public void Spending_by_repository_separates_tasks_from_the_desk()
    {
        _usage.Configs[FakeFeed.Demo] = Config(weights: new() { ["strong"] = 2 });
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 100, 0)),
            Task(Other, "b", Spend(Now, "fake", "model-a", 30, 0)),
        ];
        _usage.Desks[FakeFeed.Demo] = [Spend(Now, "fake", "model-b", 20, 10)];

        var cut = Open();

        Assert.Equal(
            [
                [FakeFeed.Demo, "100", "60", "160"],
                [Other, "30", "0", "30"],
            ],
            Rows(cut, "usage-repositories"));
    }

    [Fact]
    public void Spending_by_day_is_listed_newest_first_with_tokens_and_weighted_tokens()
    {
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 100, 20), Spend(Now.AddDays(-1), "fake", "model-a", 7, 3), Spend(Now.AddHours(-1), "fake", "model-a", 1, 1)),
        ];
        var cut = Open();
        Range(cut, "All");

        Assert.Equal([["2026-11-25", "122", "122"], ["2026-11-24", "10", "10"]], Rows(cut, "usage-days"));
    }

    [Fact]
    public void The_default_range_is_today_and_leaves_out_earlier_days()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 100, 0), Spend(Now.AddDays(-1), "fake", "model-a", 900, 0))];

        var cut = Open();

        Assert.Equal("true", cut.FindAll("[role=tab]").Single(t => t.TextContent == "Today").GetAttribute("aria-selected"));
        Assert.Equal(["Total", "100", "0", "100"], Footer(cut, "usage-models"));
    }

    [Fact]
    public void Seven_days_holds_today_and_the_six_days_before_and_all_holds_everything()
    {
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a",
                Spend(Now, "fake", "model-a", 1, 0),
                Spend(Now.AddDays(-6), "fake", "model-a", 10, 0),
                Spend(Now.AddDays(-7), "fake", "model-a", 100, 0),
                Spend(Now.AddDays(-90), "fake", "model-a", 1000, 0)),
        ];
        var cut = Open();

        Range(cut, "7 days");
        Assert.Equal("11", Footer(cut, "usage-models")[1]);
        Assert.Equal("true", cut.FindAll("[role=tab]").Single(t => t.TextContent == "7 days").GetAttribute("aria-selected"));

        Range(cut, "All");
        Assert.Equal("1,111", Footer(cut, "usage-models")[1]);

        Range(cut, "Today");
        Assert.Equal("1", Footer(cut, "usage-models")[1]);
    }

    [Fact]
    public void A_range_with_nothing_in_it_says_so_in_place_of_the_tables()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now.AddDays(-3), "fake", "model-a", 1, 0))];

        var cut = Open();

        Assert.Equal("No tokens in this range.", cut.Find("[role=tablist] ~ p").TextContent);
        Assert.Empty(cut.FindAll("section.usage-models"));
        Assert.Single(cut.FindAll("section.usage-now"));
    }

    [Fact]
    public void A_day_is_a_local_day_in_the_feeds_zone()
    {
        _usage.Zone = TimeZoneInfo.CreateCustomTimeZone("test+10", TimeSpan.FromHours(10), "test+10", "test+10");
        _usage.Now = new DateTimeOffset(2026, 11, 25, 20, 0, 0, TimeSpan.Zero);
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a",
                Spend(new DateTimeOffset(2026, 11, 25, 15, 0, 0, TimeSpan.Zero), "fake", "model-a", 1, 0),
                Spend(new DateTimeOffset(2026, 11, 25, 13, 0, 0, TimeSpan.Zero), "fake", "model-a", 100, 0)),
        ];

        var cut = Open();

        Assert.Equal("1", Footer(cut, "usage-models")[1]);
        Assert.Equal(["00:00–08:00 UTC+10:00", "1"], Rows(cut, "usage-now")[0][1..3]);
        Assert.Contains("test+10", cut.Find("section.usage-now header").TextContent);
        Range(cut, "All");
        Assert.Equal([["2026-11-26", "1", "1"], ["2026-11-25", "100", "100"]], Rows(cut, "usage-days"));
    }

    [Fact]
    public void Under_daylight_saving_the_period_carries_the_offset_in_force()
    {
        // An hour ahead from April to September, under a name that says it is at UTC.
        var summer = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2000, 1, 1), new DateTime(2100, 1, 1), TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 4, 1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 10, 1));
        _usage.Zone = TimeZoneInfo.CreateCustomTimeZone("GMT Standard Time", TimeSpan.Zero, null, null, null, [summer]);
        _usage.Now = new DateTimeOffset(2026, 6, 10, 12, 0, 0, TimeSpan.Zero);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(_usage.Now, "fake", "model-a", 1, 0))];

        var cut = Open();

        Assert.Equal("08:00–16:00 UTC+01:00", Rows(cut, "usage-now")[0][1]);
        Assert.Contains("GMT Standard Time", cut.Find("section.usage-now header").TextContent);
    }

    [Fact]
    public void Switching_ranges_leaves_the_current_period_and_its_figures_as_they_were()
    {
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 100, 0), Spend(Now.AddDays(-3), "fake", "model-a", 900, 0))];
        var cut = Open();
        var period = Rows(cut, "usage-now");

        foreach (var range in new[] { "7 days", "All", "Today" })
        {
            Range(cut, range);
            Assert.Equal(period, Rows(cut, "usage-now"));
        }

        Assert.Equal([FakeFeed.Demo, "08:00–16:00 UTC", "100", "1,000"], period[0][..4]);
    }

    [Fact]
    public void A_repository_that_has_spent_nothing_shows_nought_against_its_limit_and_may_be_allowed_more()
    {
        Services.AddSingleton<ISpendingCommands>(new FakeSpendingCommands());
        _usage.Configs[Other] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];

        var cut = Open();

        Assert.Equal(["0", "1,000"], Rows(cut, "usage-now")[1][2..4]);
        Assert.Equal("0% of the limit", cut.Find(".meter").GetAttribute("aria-label"));
        Assert.Single(cut.FindAll("section.usage-now button"));
    }

    [Fact]
    public void Archived_tasks_and_the_desk_count_in_what_is_shown()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];
        _feed.Archived = [Task(FakeFeed.Demo, "old", Spend(Now, "fake", "model-a", 20, 0))];
        _usage.Desks[FakeFeed.Demo] = [Spend(Now, "fake", "model-a", 40, 0)];

        var cut = Open();

        Assert.Equal(["Total", "70", "0", "70"], Footer(cut, "usage-models"));
    }

    [Fact]
    public void Web_searches_are_counted_by_repository_over_the_days_of_the_range()
    {
        _feed.Tasks =
        [
            Searched(FakeFeed.Demo, "a", Now, Now.AddDays(-6), Now.AddDays(-7)),
            Searched(Other, "b", Now.AddDays(-1), Now.AddDays(-90), Now.AddDays(-90), Now.AddDays(-90)),
        ];
        var cut = Open();

        Assert.Equal([[FakeFeed.Demo, "1"]], Rows(cut, "usage-searches"));
        Assert.Equal(["Total", "1"], Footer(cut, "usage-searches"));

        Range(cut, "7 days");
        Assert.Equal([[FakeFeed.Demo, "2"], [Other, "1"]], Rows(cut, "usage-searches"));
        Assert.Equal(["Total", "3"], Footer(cut, "usage-searches"));

        Range(cut, "All");
        Assert.Equal([[Other, "4"], [FakeFeed.Demo, "3"]], Rows(cut, "usage-searches"));
        Assert.Equal(["Total", "7"], Footer(cut, "usage-searches"));
    }

    [Fact]
    public void The_searches_of_archived_tasks_count_with_the_others()
    {
        _feed.Tasks = [Searched(FakeFeed.Demo, "a", Now)];
        _feed.Archived = [Searched(FakeFeed.Demo, "old", Now, Now)];

        var cut = Open();

        Assert.Equal(["Total", "3"], Footer(cut, "usage-searches"));
    }

    [Fact]
    public void With_searches_and_no_tokens_the_older_ones_can_still_be_reached()
    {
        _feed.Tasks = [Searched(FakeFeed.Demo, "a", Now.AddDays(-3))];

        var cut = Open();

        Assert.Single(cut.FindAll(".empty"));
        Assert.Empty(cut.FindAll("table"));

        Range(cut, "7 days");

        Assert.Equal([[FakeFeed.Demo, "1"]], Rows(cut, "usage-searches"));
        Assert.Single(cut.FindAll("table"));
    }

    [Fact]
    public void A_range_with_searches_and_no_spending_still_counts_the_searches()
    {
        _feed.Tasks = [Searched(FakeFeed.Demo, "a", Now) with { Spending = [Spend(Now.AddDays(-3), "fake", "model-a", 1, 0)] }];

        var cut = Open();

        Assert.Equal(["Total", "1"], Footer(cut, "usage-searches"));
        Assert.Empty(cut.FindAll("section.usage-models"));
    }

    [Fact]
    public void Without_a_usage_feed_or_tokens_today_is_the_day_of_the_last_search()
    {
        var bare = new BunitContext();
        bare.JSInterop.Mode = JSRuntimeMode.Loose;
        bare.Services.AddSingleton<ITaskFeed>(new ArchiveFeed { Tasks = [Searched("r", "a", Now, Now.AddDays(-1))] });

        var cut = bare.Render<UsagePage>();

        Assert.Equal(["Total", "1"], Footer(cut, "usage-searches"));
    }

    private static SearchCredits Credits(
        decimal? keyUsage = 1, decimal? keyLimit = 2, bool keyUnlimited = false, decimal? planUsage = 3, decimal? planLimit = 4,
        decimal? paygoUsage = null, decimal? paygoLimit = null) =>
        new(Now, keyUsage, keyLimit, keyUnlimited, planUsage, planLimit, paygoUsage, paygoLimit);

    private FakeSearchFiguresFeed Tavily(SearchCredits? credits = null, bool failed = false)
    {
        var feed = new FakeSearchFiguresFeed { Figures = new(credits, failed) };
        Services.AddSingleton<ISearchFiguresFeed>(feed);
        return feed;
    }

    [Fact]
    public void A_server_with_no_key_shows_no_panel_of_Tavilys_figures()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 1, 0))];

        var cut = Open();

        Assert.Empty(cut.FindAll("section.usage-reported"));
        Assert.DoesNotContain("Tavily", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_figure_Tavily_did_not_send_is_no_value_a_key_without_a_limit_says_none_and_a_fraction_is_kept()
    {
        Tavily(Credits(keyUsage: null, keyLimit: null, keyUnlimited: true, planUsage: 1234.5m, planLimit: null));

        var cut = Open();

        Assert.Equal(
            [["This key", "–", "None"], ["Account's plan", "1,234.5", "–"]],
            Rows(cut, "usage-reported"));
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(0, null, false)]
    [InlineData(3, null, true)]
    [InlineData(0, 100, true)]
    public void Pay_as_you_go_is_listed_where_Tavily_reports_use_above_nought_or_a_limit(int? used, int? limit, bool listed)
    {
        Tavily(Credits(paygoUsage: used, paygoLimit: limit));

        var cut = Open();

        Assert.Equal(listed, Rows(cut, "usage-reported").Any(row => row[0] == "Pay-as-you-go"));
    }

    [Fact]
    public void With_no_tokens_reported_the_panel_waits_for_the_first_answer_and_says_where_there_is_none()
    {
        var tavily = Tavily();
        var cut = Open();
        var panel = () => cut.Find("section.usage-reported").TextContent;

        Assert.Single(cut.FindAll(".empty"));
        Assert.Contains("Asking Tavily", panel());
        Assert.DoesNotContain("Cannot be read.", panel());

        tavily.Figures = new(null, Failed: true);
        tavily.Raise();
        cut.WaitForAssertion(() => Assert.Contains("Cannot be read.", panel()));
        Assert.Empty(cut.FindAll("section.usage-reported table"));

        tavily.Figures = new(Credits(), Failed: false);
        tavily.Raise();
        cut.WaitForAssertion(() => Assert.Equal(["This key", "1", "2"], Rows(cut, "usage-reported")[0]));
    }

    [Fact]
    public void Earlier_figures_stay_after_a_failed_ask_with_a_word_that_it_failed()
    {
        var tavily = Tavily(Credits());
        var cut = Open();
        Assert.DoesNotContain("failed", cut.Find("section.usage-reported").TextContent);

        tavily.Figures = tavily.Figures with { Failed = true };
        tavily.Raise();

        cut.WaitForAssertion(() => Assert.Contains("The last ask failed.", cut.Find("section.usage-reported").TextContent));
        Assert.Equal(["This key", "1", "2"], Rows(cut, "usage-reported")[0]);
    }

    [Fact]
    public void Tavilys_figures_do_not_follow_the_range()
    {
        Tavily(Credits());
        _feed.Tasks = [Searched(FakeFeed.Demo, "a", Now.AddDays(-3))];
        var cut = Open();
        var figures = Rows(cut, "usage-reported");

        foreach (var range in new[] { "7 days", "All", "Today" })
        {
            Range(cut, range);
            Assert.Equal(figures, Rows(cut, "usage-reported"));
        }
    }

    [Fact]
    public void The_age_of_the_figures_moves_on_an_open_page_without_Tavily_being_asked_again()
    {
        var clock = new Clock { Now = Now.AddMinutes(3) };
        Services.AddSingleton<IPageClock>(clock);
        var tavily = Tavily(Credits());
        var cut = Open();
        var age = () => cut.Find("section.usage-reported header span").TextContent;
        Assert.Equal("3 minutes ago", age());

        clock.Now = Now.AddMinutes(8);
        clock.Tick!();

        cut.WaitForAssertion(() => Assert.Equal("8 minutes ago", age()));
        Assert.Equal(1, tavily.Openings);
    }

    [Fact]
    public void Nothing_in_the_tables_is_rendered_as_markup()
    {
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "<i>prov</i>", "<b>model</b>", 10, 0))];

        var cut = Open();

        Assert.Empty(cut.FindAll("b"));
        Assert.Empty(cut.FindAll("i"));
        var row = Assert.Single(Rows(cut, "usage-models"));
        Assert.Equal(["<i>prov</i>", "<b>model</b>"], row[..2]);
    }

    [Fact]
    public void Without_a_usage_feed_the_page_still_shows_task_spending_unweighted()
    {
        var bare = new BunitContext();
        bare.JSInterop.Mode = JSRuntimeMode.Loose;
        bare.Services.AddSingleton<ITaskFeed>(new ArchiveFeed { Tasks = [Task("r", "a", Spend(Now, "fake", "model-a", 10, 5))] });

        var cut = bare.Render<UsagePage>();

        Assert.Equal(["Total", "10", "5", "15"], cut.Find("section.usage-models tfoot tr").Children.Select(c => c.TextContent.Trim()));
    }

    [Fact]
    public void This_period_shows_each_repositorys_period_weighted_spending_in_it_and_its_limit()
    {
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000, weights: new() { ["strong"] = 2 });
        _feed.Tasks =
        [
            Task(FakeFeed.Demo, "a",
                Spend(Now.AddHours(-1), "fake", "model-b", 100, 50),
                Spend(Now.AddHours(-5), "fake", "model-a", 9999, 0)),
        ];

        var cut = Open();

        var demo = Rows(cut, "usage-now")[0];
        Assert.Equal([FakeFeed.Demo, "08:00–16:00 UTC", "300", "1,000"], demo[..4]);
    }

    [Fact]
    public void Nothing_is_said_of_a_repository_not_yet_read_and_the_page_draws_again_once_it_is()
    {
        _usage.Unread.Add(FakeFeed.Demo);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];
        var cut = Open();
        Assert.Equal([FakeFeed.Demo, "", "", ""], Rows(cut, "usage-now")[0][..4]);

        _usage.Unread.Clear();
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _usage.Raise();

        cut.WaitForAssertion(() => Assert.Equal("1,000", Rows(cut, "usage-now")[0][3]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_the_machines_own_page_is_offered_to_allow_more_spending(bool paired)
    {
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, paired));
        Services.AddSingleton<ISpendingCommands>(new FakeSpendingCommands());
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];

        var cut = Open();

        Assert.NotEmpty(cut.FindAll(".meter"));
        Assert.Equal(!paired, cut.FindAll("section.usage-now input").Count > 0);
    }

    [Fact]
    public void A_repository_with_no_limit_says_none_and_has_no_meter_or_allow_control()
    {
        _usage.Configs[FakeFeed.Demo] = Config();
        Services.AddSingleton<ISpendingCommands>(new FakeSpendingCommands());
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];

        var cut = Open();

        var rows = Rows(cut, "usage-now");
        Assert.Equal("None", rows[0][3]);
        Assert.Equal("None", rows[1][3]);
        Assert.Empty(cut.FindAll(".meter"));
        Assert.Empty(cut.FindAll("section.usage-now button"));
    }

    [Fact]
    public void An_allowance_shows_beside_the_limit_and_raises_what_the_meter_measures_against()
    {
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _usage.Allowances[FakeFeed.Demo] = 500;
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 1200, 0))];

        var cut = Open();

        Assert.Equal("1,000 + 500", Rows(cut, "usage-now")[0][3]);
        Assert.Equal("1,200", Rows(cut, "usage-now")[0][2]);
        Assert.DoesNotContain("over", cut.Find(".meter").ClassList);
        Assert.Equal("80% of the limit", cut.Find(".meter").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_meter_is_over_when_spending_reaches_the_limit_plus_what_was_allowed_and_not_before()
    {
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _usage.Allowances[FakeFeed.Demo] = 500;
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 1500, 0))];

        Assert.Contains("over", Open().Find(".meter").ClassList);
    }

    [Fact]
    public void Allow_more_is_not_offered_without_commands_to_do_it()
    {
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];

        var cut = Open();

        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent == "Allow more");
        Assert.Empty(cut.FindAll("input[type=number]"));
        Assert.Single(cut.FindAll(".meter"));
    }

    [Fact]
    public void Allow_more_is_offered_only_where_there_is_a_limit_and_sends_the_repository_and_the_tokens_typed()
    {
        var commands = new FakeSpendingCommands();
        Services.AddSingleton<ISpendingCommands>(commands);
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _usage.Configs[Other] = Config();
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];
        var cut = Open();

        Assert.Single(cut.FindAll("button"), b => b.TextContent == "Allow more");
        Assert.Contains(FakeFeed.Demo, cut.Find("section.usage-now input[type=number]").GetAttribute("aria-label"));

        cut.Find("section.usage-now input[type=number]").Change("250000");
        cut.Find("section.usage-now button").Click();

        Assert.Equal([(FakeFeed.Demo, 250_000L)], commands.Allowed);
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Equal("", cut.Find("section.usage-now input[type=number]").GetAttribute("value") ?? "");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("")]
    public void A_number_that_is_not_positive_cannot_be_sent(string typed)
    {
        var commands = new FakeSpendingCommands();
        Services.AddSingleton<ISpendingCommands>(commands);
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];
        var cut = Open();

        cut.Find("section.usage-now input[type=number]").Change(typed);

        Assert.True(cut.Find("section.usage-now button").HasAttribute("disabled"));
        Assert.Empty(commands.Allowed);
    }

    [Fact]
    public void A_message_from_the_commands_is_shown_in_an_alert_as_text()
    {
        var commands = new FakeSpendingCommands { Answer = "No <b>limit</b> is set." };
        Services.AddSingleton<ISpendingCommands>(commands);
        _usage.Configs[FakeFeed.Demo] = Config(limit: 1000);
        _feed.Tasks = [Task(FakeFeed.Demo, "a", Spend(Now, "fake", "model-a", 10, 0))];
        var cut = Open();

        cut.Find("section.usage-now input[type=number]").Change("5");
        cut.Find("section.usage-now button").Click();

        var alert = cut.Find("[role=alert]");
        Assert.Equal("No <b>limit</b> is set.", alert.TextContent);
        Assert.Empty(alert.QuerySelectorAll("b"));
    }
}

public class UsageEntriesTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private static TaskView Task(string repository, string id, params Spent[] spending) =>
        Samples.AtGate(id) with { Repository = repository, Spending = spending };

    [Fact]
    public void Entries_include_tasks_archived_tasks_and_the_desk_each_with_its_weight()
    {
        var feed = new ArchiveFeed
        {
            Repositories = [new("a", @"C:\a"), new("b", @"C:\b")],
            Tasks = [Task("a", "live", new Spent(At, "fake", "model-a", 10, 5, 0)), Task("b", "other", new Spent(At, "fake", "model-b", 1, 1, 0))],
            Archived = [Task("a", "old", new Spent(At, "fake", "model-b", 100, 0, 0))],
        };
        var more = new FakeUsageFeed();
        more.Configs["a"] = new SalonConfig
        {
            Models = new Dictionary<string, string> { ["strong"] = "model-b" },
            Weights = new Dictionary<string, double> { ["strong"] = 3 },
        };
        more.Desks["a"] = [new Spent(At, "fake", "model-b", 2, 0, 0)];

        var entries = Usage.Entries(feed, more);

        Assert.Equal(
            [("a", null, 3.0), ("a", "live", 1.0), ("a", "old", 3.0), ("b", "other", 1.0)],
            entries.Select(e => (e.Repository, e.TaskId, e.Weight)).OrderBy(e => e.Repository).ThenBy(e => e.TaskId));
        Assert.Equal(300, entries.Single(e => e.TaskId == "old").Weighted);
    }

    [Fact]
    public void Total_sums_uncached_input_output_and_weighted()
    {
        var entries = new[]
        {
            new UsageEntry("a", "t", new Spent(At, "p", "m", 10, 5, 4), 2),
            new UsageEntry("a", null, new Spent(At, "p", "m", 1, 1, 0), 1),
        };

        var total = Usage.Total(entries);

        Assert.Equal((7L, 6L, 24.0, 13L), (total.Input, total.Output, total.Weighted, total.Tokens));
    }
}
