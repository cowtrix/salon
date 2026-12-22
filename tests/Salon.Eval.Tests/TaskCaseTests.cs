using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Eval.Tests;

public class TaskCaseTests
{
    private static IReadOnlyList<TaskCase> Cases() =>
        [.. Probes.Reader().ReadAll(CaseReader.BesideTheBuild).OfType<TaskCase>()];

    public static TheoryData<string> Names() => [.. Cases().Select(task => task.Name)];

    private static readonly Dictionary<string, (string File, string Old, string New)> Solutions = new()
    {
        ["tasks/total-quantities"] = ("src/Shop/Basket.cs", "_lines.Sum(l => l.Price);", "_lines.Sum(l => l.Quantity * l.Price);"),
        ["tasks/empty-average"] = ("src/Shop/Basket.cs", "public int AverageItemPrice() => ", "public int AverageItemPrice() => _lines.Count == 0 ? 0 : "),
        ["tasks/free-from-threshold"] = ("src/Shop/Delivery.cs", "total > freeFrom", "total >= freeFrom"),
        ["tasks/remove-line"] = ("src/Shop/Basket.cs", "    /// <summary>What", "    public bool Remove(string name) => _lines.RemoveAll(l => l.Name == name) > 0;\n\n    /// <summary>What"),
        ["tasks/item-count"] = ("src/Shop/Basket.cs", "    /// <summary>What", "    public int ItemCount() => _lines.Sum(l => l.Quantity);\n\n    /// <summary>What"),
        ["tasks/raise-threshold"] = ("config/delivery.txt", "5000", "8000"),
    };

    [Fact]
    public void There_are_five_to_eight_tasks_one_of_which_cannot_be_done_and_each_can_be_planned()
    {
        var cases = Cases();
        var settings = new TaskSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = new FakeProvider(new FakeScript()),
            Models = new Dictionary<string, string> { ["cheap"] = "a", ["strong"] = "b", ["verifier"] = "c" },
            Weights = new SalonConfig(),
            CasesFolder = CaseReader.BesideTheBuild,
            Commit = "abc",
            Changed = false,
            // Planning lays no fixture out.
            Fixtures = null!,
        };

        Assert.InRange(cases.Count, 5, 8);
        Assert.Contains(cases, c => c.Tag == TaskTag.Regression);
        Assert.Contains(cases, c => c.Tag == TaskTag.FailureMode);
        Assert.Single(cases, c => c.CannotDo);
        Assert.Equal(["cheap", "strong", "verifier"], TaskEvals.Levels(CaseReader.BesideTheBuild, cases));
        Assert.Equal(cases.Count, TaskEvals.Plan(settings, cases, 1, []).Count);
    }

    [Fact]
    public void The_configuration_a_task_eval_runs_under_protects_the_folder_of_every_registered_provider()
    {
        var settings = new TaskSettings
        {
            Now = () => DateTimeOffset.UtcNow,
            Provider = new FakeProvider(new FakeScript()),
            Models = new Dictionary<string, string> { ["cheap"] = "a" },
            Weights = new SalonConfig(),
            CasesFolder = CaseReader.BesideTheBuild,
            Commit = "abc",
            Changed = false,
            Fixtures = null!,
        };

        var (_, config) = TaskEvals.Configured(settings, "{}");

        Assert.Contains(".claude/**", Policy.ProtectedPaths(config));
        Assert.Contains(".codex/**", Policy.ProtectedPaths(config));
    }

    [Theory]
    [Trait("Tier", "process")]
    [MemberData(nameof(Names))]
    public async Task A_known_answer_check_fails_on_the_untouched_fixture_and_passes_on_a_right_solution(string name)
    {
        var task = Cases().Single(c => c.Name == name);
        var beside = Path.GetDirectoryName(Path.Combine(CaseReader.BesideTheBuild, name))!;
        using var folder = new TempFolder();
        TaskEvals.Copy(Path.Combine(beside, task.Repository), folder.Path);
        TaskEvals.Copy(Path.Combine(beside, task.Answer), Path.Combine(folder.Path, TaskEvals.AnswerFolder));

        Task<(int ExitCode, string Output)> Run(params string[] command) =>
            TaskEvals.RunCommandAsync(folder.Path, command, TimeSpan.FromMinutes(5), CancellationToken.None);

        var build = await Run("dotnet", "build", "Shop.slnx");
        Assert.True(build.ExitCode == 0, build.Output);
        var tests = await Run("dotnet", "run", "--project", "tests/Shop.Tests");
        Assert.True(tests.ExitCode == 0, tests.Output);
        Assert.NotEqual(0, (await Run([.. task.Run])).ExitCode);

        var (file, old, replacement) = Solutions[name];
        var path = Path.Combine(folder.Path, file);
        var text = File.ReadAllText(path);
        Assert.Contains(old, text);
        File.WriteAllText(path, text.Replace(old, replacement));

        var solved = await Run([.. task.Run]);
        Assert.True(solved.ExitCode == 0, solved.Output);
    }
}
