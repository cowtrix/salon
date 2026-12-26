using System.Text.Json;

namespace Salon.Tools.Mcp.Tests;

public sealed class ListArgumentsTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [Theory]
    [InlineData("""["A.B","C"]""", new[] { "A.B", "C" })]
    [InlineData("\"A.B\"", new[] { "A.B" })]
    [InlineData("\"[\\\"A.B\\\", \\\"C\\\"]\"", new[] { "A.B", "C" })]
    [InlineData("\"  \"", new string[0])]
    [InlineData("null", new string[0])]
    [InlineData("[]", new string[0])]
    public void A_list_one_name_or_a_list_written_as_text_gives_the_same_names(string given, string[] expected)
    {
        var lists = ListArguments.ReadAll(out var refusal, (Json(given), "select"));

        Assert.Null(refusal);
        Assert.Equal(expected, Assert.Single(lists!));
    }

    [Fact]
    public void An_argument_left_out_is_an_empty_list()
    {
        var lists = ListArguments.ReadAll(out _, (null, "select"));

        Assert.Empty(Assert.Single(lists!));
    }

    [Theory]
    [InlineData("7", "a number")]
    [InlineData("""{"a":1}""", "an object")]
    [InlineData("[1]", "a number in it")]
    [InlineData("\"[abc\"", "not one")]
    [InlineData("true", "a true")]
    public void Any_other_shape_is_refused_with_the_argument_and_the_form_wanted(string given, string what)
    {
        var lists = ListArguments.ReadAll(out var refusal, (Json(given), "select"));

        Assert.Null(lists);
        Assert.Contains("select", refusal);
        Assert.Contains(what, refusal);
        Assert.Contains("list of strings", refusal);
    }

    [Theory]
    [InlineData("3", new[] { "3" })]
    [InlineData("[3,4]", new[] { "3", "4" })]
    [InlineData("\"[3, 4]\"", new[] { "3", "4" })]
    public void One_number_a_list_of_numbers_or_one_written_as_text_gives_the_numbers(string given, string[] expected)
    {
        var numbers = ListArguments.ReadNumbers(out var refusal, Json(given), "request");

        Assert.Null(refusal);
        Assert.Equal(expected, numbers);
    }

    [Fact]
    public void The_first_wrong_argument_of_several_is_the_one_refused()
    {
        var lists = ListArguments.ReadAll(out var refusal, (Json("[\"a\"]"), "tags"), (Json("3"), "plans"));

        Assert.Null(lists);
        Assert.Contains("plans", refusal);
    }
}
