using Salon.Core;

namespace Salon.Core.Tests;

internal static class Workflows
{
    public static Step Author(string id = "implement", string model = "strong", params string[] scope) => new()
    {
        Id = id,
        Kind = StepKind.Author,
        Model = model,
        WriteScope = scope.Length == 0 ? ["src/**"] : scope,
    };

    public static Step Check(string id = "check") => new() { Id = id, Kind = StepKind.Check, Checks = ["build"] };

    public static Step Verify(string id = "review", string model = "verifier", params string[] verifies) => new()
    {
        Id = id,
        Kind = StepKind.Verify,
        Model = model,
        Verifies = verifies.Length == 0 ? ["implement"] : verifies,
    };

    public static Step Gate(string id = "approve") => new() { Id = id, Kind = StepKind.HumanGate };

    public static Workflow Valid(params Loop[] loops) => new()
    {
        Id = "test",
        Steps = [Author(), Check(), Verify(), Gate()],
        Loops = loops,
    };

    public static Workflow WithLoops() => Valid(new Loop("check", "implement", 2), new Loop("review", "implement", 2));
}
