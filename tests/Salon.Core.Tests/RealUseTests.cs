using System.Text.RegularExpressions;
using static Salon.Core.Tests.TestTierTests;

namespace Salon.Core.Tests;

/// <summary>
/// Holds which test classes use real git and which may start the real <c>salon</c>. Both are found by text in the
/// source of every test project, through the helpers that do it for a test.
/// </summary>
public class RealUseTests
{
    private static readonly string[] OnGit =
    [
        // The contract every source control keeps, the git adapter's own tests, and the simulation held against git.
        "Salon.Core.Tests/GitCommitContractTests",
        "Salon.Core.Tests/GitContentContractTests",
        "Salon.Core.Tests/GitLibraryBranchTests",
        "Salon.Core.Tests/GitLibraryChangeTests",
        "Salon.Core.Tests/GitLibraryLeftAloneTests",
        "Salon.Core.Tests/GitLibraryMergeConflictTests",
        "Salon.Core.Tests/GitLibraryMergeTests",
        "Salon.Core.Tests/GitMergeContractTests",
        "Salon.Core.Tests/GitRepositoryContractTests",
        "Salon.Core.Tests/GitSourceControlTests",
        "Salon.Core.Tests/GitSubmoduleMoveTests",
        "Salon.Core.Tests/GitSubmoduleRefusedMoveTests",
        "Salon.Core.Tests/GitUnlistedLibraryTests",
        "Salon.Core.Tests/GitWorkingCopyContractTests",
        "Salon.Engine.Tests/GitSourceControlTests",
        "Salon.Engine.Tests/SimulatedVersusGitTests",

        // A few runs from end to end.
        "Salon.Engine.Tests/EndToEndOnGitTests",
        "Salon.Host.Tests/EvalTasksOnGitCommandTests",

        // What only git does.
        "Salon.Engine.Tests/CaseRenameTests",
        "Salon.Engine.Tests/CatalogueMarkTests",
        "Salon.Engine.Tests/CliTests",
        "Salon.Engine.Tests/HardeningGitTests",
        "Salon.Engine.Tests/MergeSafetyGitTests",
        "Salon.Engine.Tests/PlanSplitMergeTests",
        "Salon.Engine.Tests/PromptAndScratchTests",
        "Salon.Engine.Tests/RepositoryListTests",
        "Salon.Engine.Tests/ReviewFixGitTests",
        "Salon.Engine.Tests/ShellTests",
        "Salon.Engine.Tests/SubmoduleTests",
        "Salon.Host.Tests/FolderTaskFeedGitTests",
        "Salon.Host.Tests/MachineFeedGitTests",

        // A started `salon` is given git and no simulation, and installing builds a commit.
        "Salon.Host.Tests/DeskCliTests",
        "Salon.Host.Tests/HandOffTests",
        "Salon.Host.Tests/InstallSourceInstalledTests",
        "Salon.Host.Tests/InstallSourceTests",
        "Salon.Host.Tests/InstallTests",
        "Salon.Host.Tests/PublishedBuildTests",
        "Salon.Host.Tests/ServeCommandTests",
        "Salon.Host.Tests/StopTaskHostTests",
        "Salon.Host.Tests/TaskLockTests",
        "Salon.Host.Tests/TwoDriverQueueTests",

        // The cost of a round, measured on real git and on the built command.
        "Salon.Host.Tests/RoundCost",

        // The cost of a Desk's first list, measured on real git.
        "Salon.Host.Tests/DeskListCost",
    ];

    private static readonly string[] StartingSalon =
    [
        // The pages' scripts, which a browser runs against a served page.
        "Salon.Engine.Tests/ArchivePageTests",
        "Salon.Engine.Tests/ChatPageTests",
        "Salon.Engine.Tests/LostLinkTests",
        "Salon.Engine.Tests/MockPageTests",
        "Salon.Engine.Tests/PageLookerTests",
        "Salon.Engine.Tests/PicturePageTests",

        // What one process holds or does while another runs, and the server as it is started. The whole run from
        // server to landed task is in ServeCommandTests.
        "Salon.Host.Tests/DeskCliTests",
        "Salon.Host.Tests/HandOffTests",
        "Salon.Host.Tests/ServeCommandTests",
        "Salon.Host.Tests/StopTaskHostTests",
        "Salon.Host.Tests/TaskLockTests",
        "Salon.Host.Tests/TwoDriverQueueTests",

        // The cost of a round, measured on real git and on the built command.
        "Salon.Host.Tests/RoundCost",

        // Installing.
        "Salon.Host.Tests/InstallSourceInstalledTests",
        "Salon.Host.Tests/InstallSourceTests",
        "Salon.Host.Tests/InstallTests",
        "Salon.Host.Tests/PublishedBuildTests",
    ];

    private static readonly Regex[] GitDoors =
    [
        Made("GitSourceControl"),
        Made("GitFixtureRepositories"),
        Made("GitProcess"),
        new(@"\bGitProgram\.Installed\b"),
        new("""(?:\bProcessStartInfo|\bRun)\(\s*"git(?:\.exe)?"\s*[,)]"""),
    ];

    // The built program, by its file or by the member that names it. An installed one is installed by the built one.
    // A stand-in is `stub-salon.dll`, and a command run inside a test starts nothing.
    private static readonly Regex[] SalonDoors =
    [
        new(@"(?<![\w-])salon\.dll\b"),
        new(@"\bHeldTask\.Cli\b"),
    ];

    // Their static members start nothing, so only making one is a use.
    private static readonly string[] UsedByMaking = ["TestRepo", "HeldTask", "TestHome"];

    [Fact]
    public void The_classes_that_use_real_git_are_the_ones_listed() => Held(GitDoors, OnGit, "real git");

    [Fact]
    public void The_classes_that_start_the_real_salon_are_the_ones_listed() => Held(SalonDoors, StartingSalon, "the real salon");

    [Theory]
    [InlineData("new TestRepo();")]
    [InlineData("new Engine.Tests.TestRepo(config);")]
    [InlineData("TestRepo repo = new();")]
    [InlineData("new Salon.SourceControl.GitSourceControl();")]
    [InlineData("GitSourceControl _git = new();")]
    [InlineData("new GitFixtureRepositories();")]
    [InlineData("new GitProcess(folder);")]
    [InlineData("GitProgram.Installed.StartInfo();")]
    [InlineData("new ProcessStartInfo(\"git\");")]
    [InlineData("Commands.Run(\"git\", folder, []);")]
    [InlineData("Real.Source.Open(folder);")]
    [InlineData("Outer.Open();")]
    [InlineData("new Held();")]
    public void The_scan_finds_each_way_of_using_real_git(string use) => Assert.Equal(["Made/UsingTests"], Using(MadeUp(use), GitDoors));

    [Theory]
    [InlineData("Run(\"dotnet\", Path.Combine(here, \"salon.dll\"));")]
    [InlineData("Start(HeldTask.Cli);")]
    [InlineData("Built.Start();")]
    [InlineData("new HeldTask();")]
    [InlineData("new TestHome();")]
    public void The_scan_finds_each_way_of_starting_the_real_salon(string use) => Assert.Equal(["Made/UsingTests"], Using(MadeUp(use), SalonDoors));

    [Theory]
    [InlineData("new SimulatedTestRepo();")]
    [InlineData("TestRepo.Script(TestRepo.Passing);")]
    [InlineData("TestHome.StopAsync(server);")]
    [InlineData("Start(\"stub-salon.dll\");")]
    [InlineData("InProcessSalon.RunAsync(folder, \"status\");")]
    [InlineData("GitProgram.Find(folders);")]
    [InlineData("Run(\"dotnet\", \"git --version\");")]
    public void The_scan_counts_neither_for_what_starts_neither(string use)
    {
        Assert.Empty(Using(MadeUp(use), GitDoors));
        Assert.Empty(Using(MadeUp(use), SalonDoors));
    }

    [Fact]
    public void The_scan_counts_the_class_that_runs_the_tests_of_a_base_and_not_the_base()
    {
        var types = Split("Made/Made.cs", """
            public abstract class ContractTests
            {
                [Fact]
                public void Anything() => Assert.True(true);
            }

            public class OnGitTests : ContractTests, IClassFixture<Fixture>;

            /// <summary>Not a use: <c>new GitSourceControl()</c> and Fixture.</summary>
            public class PlainTests : ContractTests;

            public sealed class Fixture
            {
                private readonly GitSourceControl _git = new();
            }
            """);

        Assert.Equal(["Made/OnGitTests"], Using(types, GitDoors));
    }

    [Fact]
    public void A_class_not_listed_and_a_listed_class_that_no_longer_uses_it_are_both_told_of()
    {
        Assert.Equal(
            ["Made/NewTests uses real git and is not listed", "Made/GoneTests is listed and no longer uses real git"],
            Differences(["Made/KeptTests", "Made/NewTests"], ["Made/GoneTests", "Made/KeptTests"], "real git"));
    }

    private static List<TypeSource> MadeUp(string use) => Split("Made/Made.cs", $$"""
        internal static class Real
        {
            public static object Source => new GitSourceControl();
        }

        internal static class Inner
        {
            public static void Open() => new GitProcess(here);
        }

        internal static class Outer
        {
            public static void Open() => Inner.Open();
        }

        internal static class Built
        {
            public static void Start() => Run("salon.dll");
        }

        internal sealed class TestRepo
        {
            private readonly GitSourceControl _git = new();
        }

        internal sealed class Held
        {
            private readonly TestRepo _repo = new();
        }

        internal sealed class HeldTask
        {
            public static string Id => "held";

            public void Start() => Run("salon.dll", new TestRepo());
        }

        internal sealed class TestHome
        {
            public void Serve() => Run("salon.dll");
        }

        public class UsingTests
        {
            [Fact]
            public void Anything() { {{use}} }
        }
        """);

    private static void Held(Regex[] doors, string[] listed, string what)
    {
        var found = Differences(TestProjects().SelectMany(project => Using(project, doors)).Distinct(), listed, what);

        Assert.True(found.Count == 0, "The list in this file is out of date. See \"What to test\" in AGENTS.md.\n" + string.Join('\n', found));
    }

    private static List<string> Differences(IEnumerable<string> used, string[] listed, string what) =>
    [
        .. used.Except(listed).Order(StringComparer.Ordinal).Select(name => $"{name} uses {what} and is not listed"),
        .. listed.Except(used).Order(StringComparer.Ordinal).Select(name => $"{name} is listed and no longer uses {what}"),
    ];

    /// <summary>The test classes of one project that reach one of the doors, each as <c>Project/Class</c>.</summary>
    private static List<string> Using(List<TypeSource> types, Regex[] doors)
    {
        // Comments are left out: what is written about a door is not a use of it.
        var code = types.Select(t => t with { Body = string.Join('\n', t.Body.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))) }).ToList();

        // A class runs tests where it has them or takes them from a base, and an abstract one runs none.
        var withTests = code.Where(t => t.HasTests).Select(t => t.Name).ToHashSet();
        while (code.Where(t => !withTests.Contains(t.Name) && Names(Bases(t), withTests)).ToList() is { Count: > 0 } more)
        {
            withTests.UnionWith(more.Select(t => t.Name));
        }

        var tests = code.Where(t => withTests.Contains(t.Name) && !Regex.IsMatch(Header(t), @"\babstract\b")).ToList();
        var helpers = new HashSet<string>();
        bool Reaches(TypeSource type) => doors.Any(door => door.IsMatch(type.Body))
            || helpers.Any(name => name != type.Name && (UsedByMaking.Contains(name) ? Made(name).IsMatch(type.Body) : Names(type.Body, [name])));

        while (code.Except(tests).Where(t => !helpers.Contains(t.Name) && Reaches(t)).ToList() is { Count: > 0 } more)
        {
            helpers.UnionWith(more.Select(t => t.Name));
        }

        return [.. tests.Where(Reaches).Select(t => $"{t.File.Split('/', '\\')[0]}/{t.Name}").Distinct()];
    }

    private static string Header(TypeSource type) => type.Body.Split('{', ';')[0];

    private static string Bases(TypeSource type) => Header(type) is var header && header.IndexOf(" : ", StringComparison.Ordinal) is var at and >= 0 ? header[at..] : "";

    /// <summary>A type made, by name or by a target-typed <c>new</c>.</summary>
    private static Regex Made(string type) =>
        new($@"\bnew\s+(?:\w+\.)*{type}\b|\b{type}\??\s+\w+(?:\([^)\r\n]*\)|\s*\{{[^}}\r\n]*\}})?\s*=>?\s*new\s*\(");
}
