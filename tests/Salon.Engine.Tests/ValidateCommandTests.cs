using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary><c>salon validate</c>, run inside the test.</summary>
public sealed class ValidateCommandTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("salon-validate-home").FullName;

    public void Dispose() => Directory.Delete(_home, recursive: true);

    private Task<(int ExitCode, string Output)> Salon(SimulatedTestRepo repo, params string[] arguments) =>
        InProcessSalon.RunAsync(repo.Root, _home, repo.Source, arguments);

    [Fact]
    public async Task Validate_accepts_the_built_in_workflows()
    {
        using var repo = new SimulatedTestRepo();

        Assert.Equal(0, (await Salon(repo, "validate", "direct")).ExitCode);
        Assert.Equal(0, (await Salon(repo, "validate", "reviewed")).ExitCode);
        Assert.Equal("valid", (await Salon(repo, "validate", "light")).Output.Trim());
    }

    [Fact]
    public async Task Validate_warns_of_a_claim_the_machines_budget_could_never_grant_and_still_passes()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>> { ["test"] = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 } },
        });
        File.WriteAllText(Path.Combine(_home, MachineBudget.FileName), """{ "memoryMb": 1000, "cpus": 4 }""");
        using var output = new StringWriter();
        using var error = new StringWriter();

        var (exitCode, _) = await InProcessSalon.RunAsync(
            repo.Root, _home, repo.Source, salon => salon.AddSingleton(new Terminal(output, error)), "validate", "direct");

        Assert.Equal(0, exitCode);
        Assert.Equal("valid", output.ToString().Trim());
        Assert.Contains("warning: The check 'test':", error.ToString());
        Assert.Contains("5000", error.ToString());
    }

    [Fact]
    public async Task An_invalid_workflow_exits_1_from_validate_and_from_task()
    {
        using var repo = new SimulatedTestRepo();
        var direct = Templates.Load("direct");
        var path = Path.Combine(repo.Root, "no-gate.json");
        File.WriteAllText(path, SalonJson.Serialize(direct with { Steps = [.. direct.Steps.Take(3)] }));
        var script = Path.Combine(_home, "fake-script.json");
        File.WriteAllText(script, SimulatedTestRepo.Script(SimulatedTestRepo.Passing).ToJson());

        var validate = await Salon(repo, "validate", path);
        var task = await Salon(repo, "task", path, "--provider", "fake", "--script", script, "--wait");

        Assert.Equal(1, validate.ExitCode);
        Assert.Contains("SAL007", validate.Output);
        Assert.Equal(1, task.ExitCode);
        Assert.Contains("SAL007", task.Output);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public async Task A_workflow_file_with_a_null_list_exits_1_without_a_stack_trace()
    {
        using var repo = new SimulatedTestRepo();
        var path = Path.Combine(repo.Root, "null.json");
        File.WriteAllText(path, """{ "id": "w", "steps": [ { "id": "a", "kind": "Author", "writeScope": null } ] }""");

        var validate = await Salon(repo, "validate", path);

        Assert.Equal(1, validate.ExitCode);
        Assert.DoesNotContain("   at ", validate.Output);
    }
}
