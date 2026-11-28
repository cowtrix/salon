using System.Globalization;
using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class AddressTests
{
    [Theory]
    [InlineData("SAL", "TK", 7, "SAL-TK-7")]
    [InlineData("A1B", "ZZ", 1234567, "A1B-ZZ-1234567")]
    [InlineData("SAL", "TK", 100, "SAL-TK-100")]
    public void An_address_writes_itself_with_no_leading_zeroes(string prefix, string kind, long number, string written) =>
        Assert.Equal(written, new Address(prefix, kind, number).ToString());

    [Fact]
    public void An_address_is_written_in_the_invariant_culture()
    {
        var odd = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        odd.NumberFormat.NegativeSign = "~";
        odd.NumberFormat.NumberGroupSeparator = ".";
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = odd;
            Assert.Equal("SAL-TK-1234567", new Address("SAL", "TK", 1234567).ToString());
            Assert.Equal("SAL-TK--7", new Address("SAL", "TK", -7).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("SAL-TK-7", "SAL", "TK", 7)]
    [InlineData("SAL-TK-0007", "SAL", "TK", 7)]
    [InlineData("SAL-TK-000000000000000007", "SAL", "TK", 7)]
    [InlineData("A1B-ZZ-123456789012345678", "A1B", "ZZ", 123456789012345678)]
    [InlineData("123-AB-1", "123", "AB", 1)]
    public void An_address_is_read_with_or_without_leading_zeroes(string text, string prefix, string kind, long number) =>
        Assert.Equal(new Address(prefix, kind, number), Addresses.Parse(text));

    [Fact]
    public void An_address_written_with_zeroes_is_the_same_as_without_and_is_not_written_back_with_them()
    {
        Assert.Equal(Addresses.Parse("SAL-TK-7"), Addresses.Parse("SAL-TK-0007"));
        Assert.Equal("SAL-TK-7", Addresses.Parse("SAL-TK-0007")!.Value.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sal-tk-7")]
    [InlineData("SAL-tk-7")]
    [InlineData("sal-TK-7")]
    [InlineData("SA-TK-7")]
    [InlineData("SALO-TK-7")]
    [InlineData("SAL-T-7")]
    [InlineData("SAL-TKX-7")]
    [InlineData("SAL-T1-7")]
    [InlineData("SAL-1T-7")]
    [InlineData("SAL-TK-0")]
    [InlineData("SAL-TK-000")]
    [InlineData("SAL-TK--7")]
    [InlineData("SAL-TK-+7")]
    [InlineData("SAL-TK- 7")]
    [InlineData(" SAL-TK-7")]
    [InlineData("SAL-TK-7 ")]
    [InlineData("SAL TK 7")]
    [InlineData("SAL-TK-٧")]
    [InlineData("SAL-TK-١٢")]
    [InlineData("SAL-TK-７")]
    [InlineData("SAL-TK-1234567890123456789")]
    [InlineData("SAL-TK-9223372036854775808")]
    [InlineData("SAL-TK-99999999999999999999")]
    [InlineData("SAL-TK-7-1")]
    [InlineData("SAL-TK-7/implement")]
    [InlineData("SAL-TK-7/implement/2")]
    [InlineData("SAL-TK-7\n")]
    [InlineData("SAL-TK-7\r\n")]
    [InlineData("SAL-TK-")]
    [InlineData("SAL-TK")]
    [InlineData("SAL")]
    [InlineData("20261126-1946-reviewed")]
    [InlineData("SAL-TK-7.0")]
    [InlineData("SAL-TK-1,000")]
    [InlineData("SALÉ-TK-7")]
    public void What_is_not_an_address_is_not_read_as_one(string? text) => Assert.Null(Addresses.Parse(text));

    [Fact]
    public void Eighteen_digits_are_read_and_nineteen_are_not_even_of_zeroes()
    {
        Assert.NotNull(Addresses.Parse("SAL-TK-999999999999999999"));
        Assert.Null(Addresses.Parse("SAL-TK-0123456789012345678"));
    }

    [Theory]
    [InlineData("SAL", true)]
    [InlineData("A1B", true)]
    [InlineData("123", true)]
    [InlineData("sal", false)]
    [InlineData("SA", false)]
    [InlineData("SALO", false)]
    [InlineData("S-L", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("S L", false)]
    [InlineData("SAÉ", false)]
    [InlineData("SA\n", false)]
    public void A_prefix_is_three_capital_letters_or_digits(string? text, bool expected) => Assert.Equal(expected, Addresses.IsPrefix(text));

    [Theory]
    [InlineData("TK", true)]
    [InlineData("ST", true)]
    [InlineData("tk", false)]
    [InlineData("T", false)]
    [InlineData("TKK", false)]
    [InlineData("T1", false)]
    [InlineData("1T", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("T-", false)]
    [InlineData("ÉT", false)]
    public void A_kind_is_two_capital_letters(string? text, bool expected) => Assert.Equal(expected, Addresses.IsKind(text));

    [Theory]
    [InlineData("SAL", "whatever", "SAL")]
    [InlineData("A1B", "whatever", "A1B")]
    [InlineData(null, "salon", "SAL")]
    [InlineData(null, "my-repo", "MYR")]
    [InlineData(null, "a", "AXX")]
    [InlineData(null, "--", "XXX")]
    [InlineData(null, "", "XXX")]
    [InlineData(null, "42-things", "42T")]
    [InlineData(null, "7", "7XX")]
    [InlineData(null, "école", "COL")]
    [InlineData(null, "éè", "XXX")]
    [InlineData(null, "ab", "ABX")]
    [InlineData("sal", "salon", "SAL")]
    [InlineData("SALO", "my-repo", "MYR")]
    [InlineData("", "my-repo", "MYR")]
    [InlineData("S-L", "x", "XXX")]
    public void A_prefix_is_the_one_configured_when_valid_and_else_made_from_the_name(string? configured, string name, string expected) =>
        Assert.Equal(expected, Addresses.PrefixFor(configured, name));

    [Fact]
    public void A_prefix_made_from_a_name_is_always_a_prefix()
    {
        foreach (var name in new[] { "", "a", "١٢٣", "ßßß", "x y z", "😀", "i̇" })
        {
            Assert.True(Addresses.IsPrefix(Addresses.PrefixFor(null, name)), name);
        }
    }

    [Fact]
    public void The_kind_of_a_task_is_TK() => Assert.Equal("TK", Addresses.Task);
}

public class PrefixSettingTests
{
    [Fact]
    public void A_prefix_of_three_capitals_is_accepted_and_none_is_null()
    {
        Assert.Equal("SAL", SalonJson.ParseConfig("""{ "prefix": "SAL" }""").Prefix);
        Assert.Equal("A1B", SalonJson.ParseConfig("""{ "prefix": "A1B" }""").Prefix);
        Assert.Null(SalonJson.ParseConfig("{}").Prefix);
        Assert.Null(SalonJson.ParseConfig("""{ "prefix": null }""").Prefix);
    }

    [Theory]
    [InlineData("sal")]
    [InlineData("SA")]
    [InlineData("SALO")]
    [InlineData("S-L")]
    [InlineData("")]
    [InlineData(" SA")]
    [InlineData("SA\\u00C9")]
    public void A_prefix_that_is_not_three_capitals_or_digits_is_refused_naming_prefix(string prefix)
    {
        var e = Assert.Throws<JsonException>(() => SalonJson.ParseConfig($$"""{ "prefix": "{{prefix}}" }"""));
        Assert.Contains("prefix", e.Message);
    }

    [Fact]
    public void A_settings_file_with_a_prefix_is_otherwise_as_read_without_one()
    {
        const string Rest = "\"budget\": 50, \"models\": { \"cheap\": \"m\" }, \"checks\": { \"build\": \"x\" }, \"stepTimeoutMinutes\": 5";
        var with = SalonJson.ParseConfig("{ \"prefix\": \"SAL\", " + Rest + " }");
        var without = SalonJson.ParseConfig("{ " + Rest + " }");

        Assert.Equal("SAL", with.Prefix);
        Assert.Equal(without.Budget, with.Budget);
        Assert.Equal(without.Models, with.Models);
        Assert.Equal(without.Checks, with.Checks);
        Assert.Equal(without.StepTimeoutMinutes, with.StepTimeoutMinutes);
        Assert.Equal(without.ContextFiles, with.ContextFiles);
        Assert.Equal(50, with.Budget);
    }

    [Fact]
    public void A_prefix_survives_writing_and_reading_the_settings()
    {
        var config = new SalonConfig { Prefix = "SAL" };

        Assert.Equal("SAL", SalonJson.ParseConfig(SalonJson.Serialize(config)).Prefix);
    }

    [Fact]
    public void The_catalogue_file_is_protected_beside_the_settings_file()
    {
        Assert.Contains("docs/salon/catalogue.json", Policy.BuiltInProtectedPaths);
        Assert.Contains("docs/salon/salon.json", Policy.BuiltInProtectedPaths);
    }
}

public class TaskAddressTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static TaskStarted Started(string? address) =>
        new() { TaskId = "20261126-0900-direct", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/x", Description = "write it", Address = address, Seq = 1, At = At };

    private static TaskView View(string? address) => TaskView.Build("20261126-0900-direct", Workflows.WithLoops(), [Started(address)]);

    [Fact]
    public void A_task_started_with_an_address_carries_it_in_the_event_the_state_and_the_view()
    {
        var line = SalonJson.SerializeEvent(Started("SAL-TK-1"));
        var started = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(line));
        var view = TaskView.Build("r", Workflows.WithLoops(), [started]);

        Assert.Equal("SAL-TK-1", started.Address);
        Assert.Equal("SAL-TK-1", TaskState.Fold([started]).Address);
        Assert.Equal("SAL-TK-1", view.Address);
        Assert.Equal("SAL-TK-1", view.Reference);
    }

    [Fact]
    public void An_old_log_without_the_field_folds_to_none_and_is_referred_to_by_its_id()
    {
        const string Old = """{"type":"taskStarted","seq":1,"at":"2026-11-26T09:00:00+00:00","taskId":"20261126-0900-direct","workflowId":"test","baseCommit":"c0","taskBranch":"salon/r","description":"do it","models":{},"budget":0}""";

        var started = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(Old));
        var view = TaskView.Build("r", Workflows.WithLoops(), [started]);

        Assert.Null(started.Address);
        Assert.Null(TaskState.Fold([started]).Address);
        Assert.Null(view.Address);
        Assert.Equal("r", view.Reference);
    }

    [Theory]
    [InlineData("SAL-TK-7", "SAL-TK-7", true)]
    [InlineData("SAL-TK-7", "SAL-TK-0007", true)]
    [InlineData("SAL-TK-7", "SAL-TK-8", false)]
    [InlineData("SAL-TK-7", "OTH-TK-7", false)]
    [InlineData("SAL-TK-7", "SAL-ST-7", false)]
    [InlineData("SAL-TK-7", "sal-tk-7", false)]
    [InlineData("SAL-TK-7", "SAL-TK-7 ", false)]
    [InlineData("SAL-TK-7", "20261126-0900-direct", true)]
    [InlineData("SAL-TK-7", "other", false)]
    [InlineData(null, "SAL-TK-7", false)]
    [InlineData(null, "20261126-0900-direct", true)]
    [InlineData(null, "", false)]
    public void A_task_is_the_one_meant_by_its_id_or_by_its_address_however_the_number_is_written(string? address, string given, bool expected) =>
        Assert.Equal(expected, View(address).Is(given));

    [Fact]
    public void A_corrupt_address_in_a_log_matches_nothing_but_is_still_how_the_task_is_referred_to()
    {
        var view = View("garbage");

        Assert.False(view.Is("garbage"));
        Assert.False(view.Is("SAL-TK-1"));
        Assert.Equal("garbage", view.Reference);
    }

    [Fact]
    public void The_world_shows_a_task_and_its_parts_by_address_and_an_old_task_by_id()
    {
        var withAddress = TaskViewTests.View("at the gate") with { Repository = "demo", Address = "SAL-TK-1" };
        var old = TaskViewTests.View("at the gate") with { Repository = "demo", TaskId = "old" };

        var world = WorldView.Of([new("demo")], [withAddress, old]);

        var task = world.Find("demo/r")!;
        Assert.Equal("SAL-TK-1", task.Address);
        Assert.Equal("r", task.TaskId);
        Assert.Equal(["SAL-TK-1/implement", "SAL-TK-1/check", "SAL-TK-1/review", "SAL-TK-1/approve", "SAL-TK-1/merge"], world.Children("demo/r").Select(n => n.Address));
        Assert.Equal(["SAL-TK-1/implement/1", "SAL-TK-1/implement/2"], world.Children("demo/r/implement").Select(n => n.Address));

        var oldNode = world.Find("demo/old")!;
        Assert.Equal("old", oldNode.Address);
        Assert.Equal(["old/implement", "old/check", "old/review", "old/approve", "old/merge"], world.Children("demo/old").Select(n => n.Address));
        Assert.Equal(["old/implement/1", "old/implement/2"], world.Children("demo/old/implement").Select(n => n.Address));
    }

    [Fact]
    public void The_desk_is_told_a_task_by_its_address_where_it_has_one_and_by_its_id_where_it_has_none()
    {
        var with = View("SAL-TK-3");
        var without = View(null);
        var workflow = Workflows.WithLoops();

        Assert.StartsWith("- `SAL-TK-3` write it", Desk.Line(with));
        Assert.StartsWith("- `20261126-0900-direct` write it", Desk.Line(without));
        Assert.StartsWith("Task `SAL-TK-3`", Desk.Report(with));
        Assert.StartsWith("Task `20261126-0900-direct`", Desk.Report(without));
        Assert.StartsWith("Task `SAL-TK-3`", Desk.Status(with, workflow));
        Assert.StartsWith("Task `20261126-0900-direct`", Desk.Status(without, workflow));
        Assert.DoesNotContain("20261126-0900-direct", Desk.Line(with));
    }
}
