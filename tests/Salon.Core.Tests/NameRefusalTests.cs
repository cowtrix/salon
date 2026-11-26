using Salon.Core;

namespace Salon.Core.Tests;

public class NameRefusalTests
{
    [Theory]
    [InlineData("‮evil")]
    [InlineData("⠀")]
    [InlineData("a  b")]
    [InlineData("a  b")]
    [InlineData("a 　b")]
    [InlineData("a​b")]
    [InlineData("​")]
    [InlineData("")]
    public void A_name_the_task_rule_refuses_is_refused_by_the_name_rule_and_by_the_whole_rule_with_the_same_reason(string name)
    {
        var reason = TaskNames.NameRefusal(name);

        Assert.NotNull(reason);
        Assert.Equal(reason, TaskNames.Refusal(name, "\U0001F600"));
    }

    [Fact]
    public void The_name_rule_does_not_judge_the_icon_and_the_whole_rule_does()
    {
        Assert.Null(TaskNames.NameRefusal("Fix the build"));
        Assert.Null(TaskNames.Refusal("Fix the build", "\U0001F600"));
        Assert.Equal("The icon must be exactly one emoji.", TaskNames.Refusal("Fix the build", "x"));
        Assert.NotNull(TaskNames.NameRefusal(new string('a', TaskNames.Longest + 1)));
    }
}
