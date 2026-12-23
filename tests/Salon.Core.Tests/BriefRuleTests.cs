namespace Salon.Core.Tests;

public class BriefRuleTests
{
    private static readonly string Rule = Texts.Template("brief-rule");

    private static string OwnerTool(string tool) =>
        Owner.Standing(new Address("TST", "PL", 1), "r", "f", "b", "d.md", [tool]);

    private static string Told(string which) => which switch
    {
        "desk" => Desk.Standing("atlas", "f", ["direct"]),
        "brief" => OwnerTool(Owner.Brief),
        "mend" => OwnerTool(Owner.Mend),
        _ => StepLibrary.Find("plan")!.Role,
    };

    [Theory]
    [InlineData("desk")]
    [InlineData("brief")]
    [InlineData("mend")]
    [InlineData("plan")]
    public void The_brief_rule_is_in_each_text_that_tells_how_to_write_a_brief_once(string which)
    {
        var told = Told(which);

        Assert.Contains(Rule, told, StringComparison.Ordinal);
        Assert.Equal(told.IndexOf(Rule, StringComparison.Ordinal), told.LastIndexOf(Rule, StringComparison.Ordinal));
        Assert.DoesNotContain("{{", told, StringComparison.Ordinal);
    }
}
