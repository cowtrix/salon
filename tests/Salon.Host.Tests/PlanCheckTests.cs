using Salon.Cli;

namespace Salon.Host.Tests;

public sealed class PlanCheckTests : IDisposable
{
    private readonly string _repository = Path.Combine(Path.GetTempPath(), "salon-plan-check-" + Guid.NewGuid().ToString("N"));

    public PlanCheckTests() => Directory.CreateDirectory(Path.Combine(_repository, "docs", "salon", "plans"));

    public void Dispose() => Directory.Delete(_repository, recursive: true);

    private void Plan(string name, string text) => File.WriteAllText(Path.Combine(_repository, "docs", "salon", "plans", name), text);

    private (int Code, string Said) Run()
    {
        var output = new StringWriter();
        return (PlanCheck.Run(_repository, output), output.ToString());
    }

    [Fact]
    public void Plans_with_addresses_are_read_and_others_left_alone()
    {
        Plan("SAL-PL-1-first.md", "- [ ] **a** One.\n- [ ] **b** (after a; gate) Land.\n");
        Plan("SAL-PL-2-second.md", "- [ ] **a** (after SAL-PL-1a) One.\r\n- [ ] **b** (gate) Land.\r\n");
        Plan("old_plan.md", "- [ ] **P1. An old step.**\n");

        var (code, said) = Run();

        Assert.Equal(Program.Ok, code);
        Assert.Contains("2 plans read, nothing refused.", said);
        Assert.Contains("SAL-PL-1 and SAL-PL-2: 1 of their steps", said);
    }

    [Fact]
    public void What_is_refused_is_printed_with_its_plan_and_the_command_fails()
    {
        Plan("SAL-PL-1-first.md", "- [ ] **a** (after c) One.\n- [ ] **b** (after SAL-PL-7a) Two.\n");

        var (code, said) = Run();

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("SAL-PL-1: Step a comes after c", said);
        Assert.Contains("there is no plan SAL-PL-7", said);
        Assert.Contains("must be a gate", said);
        Assert.Contains("1 plan read, 3 refused.", said);
    }

    [Theory]
    [InlineData("SAL-PL-1")]
    [InlineData("SAL-PL-1", "--budget", "ten", "--territory", "src/**")]
    [InlineData("SAL-PL-1", "--budget", "10", "--budget", "20")]
    [InlineData("SAL-PL-1", "--budget", "10", "--territory", "src/**", "--more")]
    [InlineData("SAL-TK-1", "--budget", "10", "--territory", "src/**")]
    [InlineData("SAL-PL-1a", "--budget", "10", "--territory", "src/**")]
    public void Approving_with_arguments_that_make_no_sense_says_how_and_touches_nothing(params string[] args)
    {
        var output = new StringWriter();

        var code = PlanCheck.Approve(_repository, args[0], args[1..], output);

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("salon plan approve SAL-PL-1 --budget", output.ToString());
        Assert.False(Directory.Exists(Path.Combine(_repository, "docs", "salon", "plan-runs")));
    }

    [Fact]
    public void A_repository_with_no_plans_folder_has_nothing_refused()
    {
        Directory.Delete(Path.Combine(_repository, "docs"), recursive: true);
        Directory.CreateDirectory(_repository);

        Assert.Equal(Program.Ok, Run().Code);
    }
}
