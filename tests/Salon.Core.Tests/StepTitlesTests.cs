using Salon.Core;

namespace Salon.Core.Tests;

public class StepTitlesTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Task = new("SAL", "TK", 7);

    private const string Wrapped = "- [ ] [[a]] **Retry after a\n  merge.** Both.\n  - [ ] [[a.1]] **Find the\n    break.** Half.\n- [ ] [[c]] **Name the\n  thing.** All of it.\n- [ ] [[b]] {gate}\n  **Land.** It all lands.";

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

    [Theory]
    [InlineData("- [ ] [[g]]", "Step g has no title and no text.")]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[a.1]]", "Part a.1 has no title and no text.")]
    [InlineData("- [ ] [[g]] {gate}", "Gate g has no title and no text.")]
    [InlineData("- [ ] [[g]] {choice}", "Choice g has no title and no text.")]
    [InlineData("- [ ] [[g]] **Retry after a merge.**", "Step g has no text beneath its title.")]
    [InlineData("- [ ] [[g]] {gate} **Retry after a merge.**", null)]
    [InlineData("- [ ] [[g]] Retry after a merge.", null)]
    [InlineData("- [ ] [[g]] {dropped}", null)]
    public void A_step_with_nothing_in_it_is_refused_saying_what_is_missing(string lines, string? refused)
    {
        var said = Plans.Check(Plan(lines)).Where(problem => problem.Code == PlanProblemCode.NoText).Select(problem => problem.Message);

        if (refused is null)
        {
            Assert.Empty(said);
        }
        else
        {
            Assert.StartsWith(refused, Assert.Single(said));
        }
    }

    [Fact]
    public void A_step_that_stood_empty_in_an_approved_plan_does_not_refuse_another_change_to_it()
    {
        var was = Plan("- [ ] [[a]]\n- [ ] [[b]] {gate} Land.");

        Assert.DoesNotContain(Plans.Brought(was, Plan("- [ ] [[a]]\n- [ ] [[b]] {gate} Land it.")), problem => problem.Code == PlanProblemCode.NoText);
        Assert.Contains(Plans.Brought(was, Plan("- [ ] [[a]]\n- [ ] [[b]] {gate}")), problem => problem.Code == PlanProblemCode.NoText);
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

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void A_title_begun_on_one_line_and_closed_on_a_later_one_is_read_joined_as_one_line(string end)
    {
        var plan = Plan(Wrapped.ReplaceLineEndings(end));

        Assert.Equal("Retry after a merge", plan.Find("a")!.Title);
        Assert.Equal("Find the break", plan.Find("a.1")!.Title);
        Assert.Equal("Half.", StepTitles.Beneath(plan.Find("a.1")!.Text));
        Assert.Empty(Plans.Check(plan));
    }

    [Fact]
    public void A_wrapped_title_is_measured_joined_and_refused_where_that_is_over_forty_characters()
    {
        var twenty = new string('x', 20);
        Assert.Empty(Plans.Check(Plan($"- [ ] [[a]] {{gate}} **{twenty}\n  {twenty[1..]}.** Land.")));

        var problem = Assert.Single(Plans.Check(Plan($"- [ ] [[a]] {{gate}} **{twenty}\n  {twenty}.** Land.")));

        Assert.Equal((PlanProblemCode.BadTitle, "a", 1), (problem.Code, problem.Letter, problem.Line));
        Assert.Equal($"Step a's title is 41 characters long, and the most is 40. {StepTitles.Form}", problem.Message);
    }

    [Theory]
    [InlineData("a.1")]
    [InlineData("c")]
    public void A_step_or_part_with_a_wrapped_title_is_ticked_with_its_title_kept(string letter)
    {
        var title = Plan(Wrapped).Find(letter)!.Title;

        var write = PlanStepTool.Ticking(One, Wrapped, letter, ["a", "c"], Task);

        var plan = Plan(write.Text!);
        Assert.Equal((true, Task, title), (plan.Find(letter)!.Ticked, plan.Find(letter)!.By, plan.Find(letter)!.Title));
        Assert.Equal(Wrapped.Split('\n').Length, write.Text!.Split('\n').Length);
        Assert.Empty(Plans.Check(plan));
    }

    [Fact]
    public void A_step_with_a_wrapped_title_is_split_with_its_parts_beneath_its_last_line()
    {
        var write = PlanStepTool.Splitting(One, Wrapped, "c", """[{ "text": "**Read.** One.", "built": true }, { "text": "Two." }]""", ["c"], Task);

        Assert.Contains("- [ ] [[c]] **Name the\n  thing.** All of it.\n  - [x] [[c.1]] {by SAL-TK-7} **Read.** One.\n  - [ ] [[c.2]] Two.\n", write.Text);
        Assert.Equal("Name the thing", Plan(write.Text!).Find("c")!.Title);
        Assert.Empty(Plans.Check(Plan(write.Text!)));
    }

    [Fact]
    public void A_part_with_a_wrapped_title_is_split_into_parts_in_its_place()
    {
        var write = PlanStepTool.Splitting(One, Wrapped, "a.1", """[{ "text": "One.", "built": true }, { "text": "Two." }]""", ["a"], Task);

        Assert.Contains("merge.** Both.\n  - [x] [[a.1]] {by SAL-TK-7} One.\n  - [ ] [[a.2]] Two.\n- [ ] [[c]]", write.Text);
        Assert.Empty(Plans.Check(Plan(write.Text!)));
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
