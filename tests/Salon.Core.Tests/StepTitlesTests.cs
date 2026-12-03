using Salon.Core;

namespace Salon.Core.Tests;

public class StepTitlesTests
{
    private static PlanDocument Plan(string text) => PlanReadingTests.Plan(text);

    [Fact]
    public void A_step_and_a_part_whose_text_begins_in_bold_ending_in_a_full_stop_have_that_as_their_title()
    {
        var plan = Plan("- [ ] [[a]] {spends} **Retry after a merge.** The rest of it.\n  - [ ] [[a.1]] **Find the break.** Half.\n- [ ] [[b]] {gate}\n  **Land.** It all lands.");

        Assert.Equal("Retry after a merge", plan.Find("a")!.Title);
        Assert.Equal("**Retry after a merge.** The rest of it.", plan.Find("a")!.Text);
        Assert.Equal("Find the break", plan.Find("a.1")!.Title);
        Assert.Equal("Land", plan.Find("b")!.Title);
        Assert.Empty(Plans.Check(plan));
    }

    [Theory]
    [InlineData("Addresses are read.", "Addresses are read")]
    [InlineData("The check runs over every plan there is, and refuses what it must.", "The check runs over every plan there…")]
    [InlineData("**Not a title** for it has no full stop.", "Not a title for it has no full stop")]
    [InlineData("Then **bold.** comes later.", "Then bold. comes later")]
    [InlineData("Write under src/** and tests/** only.", "Write under src/** and tests/** only")]
    [InlineData("Abcdefghijabcdefghijabcdefghijabcdefghijabcdefghij.", "Abcdefghijabcdefghijabcdefghijabcdefghi…")]
    [InlineData("", "")]
    public void A_text_with_no_written_title_has_its_first_words_cut_at_forty_characters(string text, string title)
    {
        Assert.Equal(title, StepTitles.Of(text));
        Assert.True(StepTitles.Of(text).Length <= StepTitles.Longest);
    }

    [Fact]
    public void What_is_beneath_a_written_title_is_the_rest_and_beneath_none_the_whole_text()
    {
        Assert.Equal("The rest of it.", StepTitles.Beneath("**Retry after a merge.** The rest of it."));
        Assert.Equal("", StepTitles.Beneath("**Retry after a merge.**"));
        Assert.Equal("Addresses are read.", StepTitles.Beneath("Addresses are read."));
    }

    [Fact]
    public void A_title_of_forty_characters_passes_and_a_longer_one_is_refused_with_the_reason_and_the_form()
    {
        var forty = new string('x', 40);
        Assert.Empty(Plans.Check(Plan($"- [ ] [[a]] {{gate}} **{forty}.** Land.")));

        var problem = Assert.Single(Plans.Check(Plan($"- [ ] [[a]] {{gate}} **{forty}y.** Land.")));

        Assert.Equal((PlanProblemCode.BadTitle, "a", 1), (problem.Code, problem.Letter, problem.Line));
        Assert.Equal($"Step a's title is 41 characters long, and the most is 40. {StepTitles.Form}", problem.Message);
    }

    [Fact]
    public void A_title_begun_on_one_line_and_closed_on_a_later_one_is_refused_with_the_reason_and_the_form()
    {
        var problem = Assert.Single(Plans.Check(Plan("- [ ] [[a]] One.\n  - [ ] [[a.1]] **Find the\n    break.** Half.\n- [ ] [[b]] {gate} Land.")));

        Assert.Equal((PlanProblemCode.BadTitle, "a.1", 2), (problem.Code, problem.Letter, problem.Line));
        Assert.Equal($"Part a.1's title is not on one line. {StepTitles.Form}", problem.Message);
    }

    [Fact]
    public void A_plan_whose_steps_have_no_written_titles_is_not_refused() =>
        Assert.Empty(Plans.Check(Plan("- [ ] [[a]] A step whose text runs on well past the length of any title, over\n  two lines.\n- [ ] [[b]] {gate} Land.")));

    [Fact]
    public void A_step_is_rendered_with_its_text_as_written()
    {
        var step = Plan("- [ ] [[a]] {gate} **Land.** It all lands.").Find("a")!;

        Assert.Equal("- [ ] [[a]] {gate} **Land.** It all lands.", Plans.Render(new("SAL", "PL", 1), step));
    }
}
