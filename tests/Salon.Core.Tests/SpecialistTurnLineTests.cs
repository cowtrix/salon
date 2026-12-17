namespace Salon.Core.Tests;

public class SpecialistTurnLineTests
{
    [Fact]
    public void A_problem_that_carries_salons_usage_text_is_shown_as_what_came_before_it()
    {
        var problem = "The Specialist's turn could not be given: salon refused the command.\n"
            + "salon validate <workflow>\nsalon task <workflow> --provider fake --script <script.json>\nsalon decide <task-id> approve|decline";

        Assert.Equal("The Specialist's turn could not be given: salon refused the command.", SpecialistTurnLine.Reason(problem));
    }

    [Fact]
    public void A_problem_that_is_only_usage_text_is_not_shown_as_the_reason()
    {
        var reason = SpecialistTurnLine.Reason("salon validate <workflow>\nsalon task <workflow> --provider fake\nsalon retry <task-id>");

        Assert.DoesNotContain("<workflow>", reason);
        Assert.DoesNotContain("\n", reason);
    }

    [Fact]
    public void A_long_multiline_problem_is_cut_to_one_line_and_a_stack_is_left_out()
    {
        var problem = "\n   at Salon.Cli.Program.Main()\n  " + new string('x', 400) + "\nSecond line.\n   at Salon.Engine.Thing.Run()";

        var reason = SpecialistTurnLine.Reason(problem);

        Assert.DoesNotContain("\n", reason);
        Assert.DoesNotContain("   ", reason);
        Assert.StartsWith("xxx", reason);
        Assert.Equal(SpecialistTurnLine.LongestReason, reason.Length);
        Assert.EndsWith("…", reason);
        Assert.DoesNotContain("Second line", reason);
    }

    [Fact]
    public void A_short_problem_is_shown_whole()
    {
        Assert.Equal("The provider's usage limit was reached.", SpecialistTurnLine.Reason("The provider's usage limit  was reached.\n"));
    }
}
