using Salon.Core;
using static Salon.Core.Tests.Workflows;

namespace Salon.Core.Tests;

public class ValidatorTests
{
    [Fact]
    public void A_valid_workflow_has_no_violations()
    {
        Assert.Empty(Validator.Validate(Valid()));
        Assert.Empty(Validator.Validate(WithLoops()));
    }

    [Fact]
    public void SAL001_author_without_a_later_verifier()
    {
        var workflow = new Workflow { Id = "t", Steps = [Author(), Check(), Gate()] };
        AssertOnly(Validator.UnverifiedAuthor, workflow);
    }

    [Fact]
    public void SAL001_does_not_apply_to_a_read_only_author()
    {
        var readOnly = Author() with { WriteScope = [] };
        Assert.Empty(Validator.Validate(new Workflow { Id = "t", Steps = [readOnly, Gate()] }));
    }

    [Fact]
    public void SAL002_verifier_on_the_same_model_level_as_its_author()
    {
        var workflow = new Workflow { Id = "t", Steps = [Author(), Check(), Verify(model: "strong"), Gate()] };
        AssertOnly(Validator.VerifierSharesModelLevel, workflow);
    }

    [Theory]
    [InlineData("**")]
    [InlineData("docs/**")]
    [InlineData("docs/salon/salon.json")]
    [InlineData("docs/salon/tasks/x/summary.md")]
    public void SAL003_author_scope_overlapping_a_protected_path(string scope)
    {
        var workflow = new Workflow { Id = "t", Steps = [Author(scope: scope), Check(), Verify(), Gate()] };
        AssertOnly(Validator.ScopeOverlapsProtectedPath, workflow);
    }

    [Fact]
    public void SAL003_uses_the_protected_paths_it_is_given()
    {
        Assert.Empty(Validator.Validate(Valid(), ["docs/**"]));
        Assert.Equal([Validator.ScopeOverlapsProtectedPath], Codes(Validator.Validate(Valid(), ["src/generated/**"])));
    }

    [Fact]
    public void SAL004_verifier_with_a_write_scope()
    {
        var verifier = Verify() with { WriteScope = ["src/**"] };
        var workflow = new Workflow { Id = "t", Steps = [Author(), Check(), verifier, Gate()] };
        AssertOnly(Validator.VerifierCanWrite, workflow);
    }

    [Fact]
    public void SAL005_no_check_between_author_and_verifier()
    {
        var workflow = new Workflow { Id = "t", Steps = [Author(), Verify(), Check(), Gate()] };
        AssertOnly(Validator.NoCheckBeforeVerify, workflow);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SAL006_loop_limit_below_one(int limit)
    {
        AssertOnly(Validator.LoopWithoutLimit, Valid(new Loop("check", "implement", limit)));
    }

    [Fact]
    public void SAL007_last_step_is_not_a_human_gate()
    {
        AssertOnly(Validator.NoFinalHumanGate, new Workflow { Id = "t", Steps = [Author(), Check(), Verify()] });
        AssertOnly(Validator.NoFinalHumanGate, new Workflow { Id = "t" });
    }

    [Fact]
    public void SAL008_duplicate_step_id()
    {
        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Author(), Check(), Check(), Verify(), Gate()] });
    }

    [Fact]
    public void SAL008_reference_to_a_missing_or_later_step()
    {
        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Author(), Check(), Verify(verifies: "nobody"), Gate()] });
        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Verify(), Author(), Check(), Gate()] });

        var input = Verify() with { Inputs = ["approve"] };
        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Author(), Check(), input, Gate()] });
    }

    [Fact]
    public void SAL008_loop_shape()
    {
        AssertOnly(Validator.Structure, Valid(new Loop("check", "nowhere", 1)));
        AssertOnly(Validator.Structure, Valid(new Loop("implement", "check", 1)));
        AssertOnly(Validator.Structure, Valid(new Loop("check", "check", 1)));
        AssertOnly(Validator.Structure, Valid(new Loop("approve", "implement", 1)));
        AssertOnly(Validator.Structure, Valid(new Loop("review", "implement", 1), new Loop("review", "check", 1)));
    }

    [Theory]
    [InlineData("x/../../src/evil")]
    [InlineData("a:b")]
    [InlineData("has space")]
    [InlineData("-leading")]
    [InlineData("")]
    public void SAL008_ids_that_are_not_safe_names(string id)
    {
        AssertOnly(Validator.Structure, Valid() with { Id = id });
        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Author(), Check(id), Verify(), Gate()] });
        Assert.False(Validator.IsValidId(id));
    }

    [Fact]
    public void Id_length_limits_leave_room_for_a_task_id()
    {
        var longest = new string('a', 48);

        Assert.True(Validator.IsValidId(longest));
        Assert.False(Validator.IsValidId(longest + "a"));
        Assert.True(Validator.IsValidTaskId($"20261124-0900-{longest}-99"));
        Assert.False(Validator.IsValidTaskId(new string('a', 81)));
    }

    [Fact]
    public void SAL008_check_step_that_names_no_checks()
    {
        var empty = Check() with { Checks = [] };

        AssertOnly(Validator.Structure, new Workflow { Id = "t", Steps = [Author(), empty, Verify(), Gate()] });
    }

    private static void AssertOnly(string code, Workflow workflow)
    {
        var codes = Codes(Validator.Validate(workflow));
        Assert.NotEmpty(codes);
        Assert.All(codes, c => Assert.Equal(code, c));
    }

    private static List<string> Codes(IReadOnlyList<Violation> violations) => violations.Select(v => v.Code).ToList();
}
