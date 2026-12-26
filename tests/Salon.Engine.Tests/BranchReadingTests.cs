using System.Reflection;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class BranchReadingTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string OnPlan = "tst/pl-1";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();

    public BranchReadingTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Source => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Approve() =>
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);

    /// <summary>Runs a task to its gate, and returns its branch: the files it wrote are on that branch alone.</summary>
    private async Task<string> StartTask()
    {
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "one" });
        return _repo.Branch("one");
    }

    private void Put(string branch, string path, string content)
    {
        var source = Source;
        var tip = source.ResolveBranch(branch);
        var folder = Path.Combine(_data.Path, "put");
        var copy = source.AddWorkingCopy(folder, tip);
        var file = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        source.AdvanceBranch(branch, source.CommitFile(copy, path, TestMessages.Said("put")), tip);
        source.RemoveWorkingCopy(folder);
    }

    private static ToolCallResult Call(IStepTools tools, string tool, params string[] given) =>
        tools.CallAsync(tool, given, CancellationToken.None).GetAwaiter().GetResult();

    private DeskRoom TheDesk() =>
        TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

    private SpecialistRoom ASpecialist()
    {
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Source, "migration", activations.Look(Source, "migration").Difference!).Refusal);
        return TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source);
    }

    /// <summary>
    /// Gives an agent of a kind one turn, as salon gives it, in which <paramref name="during"/> calls its tools. It is
    /// also told where the conversation's copies of branches go. Returns that folder.
    /// </summary>
    private async Task<string> Turn(string agent, Action<IStepTools, string> during)
    {
        var copies = "";
        Exception? failed = null;
        var host = TestEngine.Conversations(new Talk.Scripted(request =>
        {
            failed = Record.Exception(() => during(request.Tools!, copies));
            return Talk.Events(new AgentFinished("", Succeeded: true));
        }));
        ConversationSettings settings;
        Func<Task<bool>> give;
        switch (agent)
        {
            case "desk":
                var desk = TheDesk();
                settings = desk.Settings;
                give = () => host.RunTurnAsync(desk.Settings, desk.Tools(host), prepare: desk.PrepareTurn);
                break;
            case "specialist":
                var specialist = ASpecialist();
                settings = specialist.Settings;
                give = () => specialist.RunTurnAsync(host);
                break;
            default:
                var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, One, "model-a", sourceControl: _repo.Source);
                settings = owner.Settings;
                give = () => owner.RunTurnAsync(host);
                break;
        }

        copies = Path.Combine(settings.Directory, "branches");
        host.Say(settings, ConversationState.Human, "read");
        Assert.True(await give());
        Assert.Null(failed);
        return copies;
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("specialist")]
    [InlineData("owner")]
    public async Task A_turn_copies_a_tip_only_for_its_first_search_and_leaves_no_folder(string agent)
    {
        Approve();
        Put(OnPlan, "src/only.txt", "only on the plan\n");

        var copies = await Turn(agent, (tools, copies) =>
        {
            var left = Path.Combine(copies, "left");
            Directory.CreateDirectory(left);

            Assert.Contains("src/only.txt", Call(tools, BranchTools.Files, "TST-PL-1", "src/").Text);
            Assert.Contains("only on the plan", Call(tools, BranchTools.Read, "TST-PL-1", "src/only.txt", "1").Text);
            Assert.Equal(left, Assert.Single(Directory.GetDirectories(copies)));

            Assert.Contains("src/only.txt:1: only on the plan", Call(tools, BranchTools.Search, "TST-PL-1", "only", "src/").Text);
            var copy = Assert.Single(Directory.GetDirectories(copies));
            Assert.NotEqual(left, copy);

            Directory.Delete(copy, recursive: true);
            Assert.Contains("src/only.txt:1: ", Call(tools, BranchTools.Search, "TST-PL-1", "plan", "src/").Text);
            Assert.Empty(Directory.GetDirectories(copies));
        });

        Assert.False(Directory.Exists(copies));
    }

    [Fact]
    public async Task An_owner_reads_a_file_that_exists_only_on_a_tasks_branch_and_nothing_is_written()
    {
        Approve();
        var branch = await StartTask();
        Assert.False(_repo.BranchHas("main", "src/ok.txt"));
        var words = _repo.Show(branch, "src/ok.txt").Split('\n')[0];
        string State() => string.Join(
            '|', [Source.ResolveBranch(branch), _repo.Head(), .. _repo.Status(), .. _repo.SalonBranches(), $"{_repo.WorkingCopyCount()}"]);
        var before = State();
        var tip = Source.ResolveBranch(branch);

        await Turn("owner", (tools, _) =>
        {
            Assert.Contains("src/ok.txt", Call(tools, BranchTools.Files, "TST-TK-1", "src/").Text);
            var read = Call(tools, BranchTools.Read, "TST-TK-1", "src/ok.txt", "1").Text;
            Assert.StartsWith($"Branch {branch} at commit {tip}.\nPart 1 of 1\n", read);
            Assert.Contains(words, read);
            Assert.Contains("src/ok.txt:1: ", Call(tools, BranchTools.Search, "one", words, "src/").Text);
        });

        Assert.Equal(before, State());
    }

    [Fact]
    public async Task A_specialist_reads_a_file_that_exists_only_on_a_running_plans_branch()
    {
        Approve();
        Put(OnPlan, "src/only.txt", "only on the plan\n");

        await Turn("specialist", (tools, _) =>
            Assert.Contains("only on the plan", Call(tools, BranchTools.Read, "TST-PL-1", "src/only.txt", "1").Text));
    }

    [Fact]
    public void A_call_after_the_branch_moved_reads_the_new_tip()
    {
        Approve();
        var tools = TheDesk().Tools(TestEngine.Conversations());
        Put(OnPlan, "src/only.txt", "old words\n");
        Assert.Contains("old words", Call(tools, BranchTools.Read, "TST-PL-1", "src/only.txt", "1").Text);
        Assert.Contains("old words", Call(tools, BranchTools.Search, "TST-PL-1", "words", "src/only").Text);

        Put(OnPlan, "src/only.txt", "new words\n");

        var header = $"Branch {OnPlan} at commit {Source.ResolveBranch(OnPlan)}.\n";
        foreach (var answer in new[]
        {
            Call(tools, BranchTools.Read, "TST-PL-1", "src/only.txt", "1").Text,
            Call(tools, BranchTools.Search, "TST-PL-1", "words", "src/only").Text,
        })
        {
            Assert.StartsWith(header, answer);
            Assert.Contains("new words", answer);
            Assert.DoesNotContain("old words", answer);
        }
    }

    [Theory]
    [InlineData(BranchTools.Files, new[] { "TST-PL-1", "" })]
    [InlineData(BranchTools.Read, new[] { "TST-PL-1", "README.md", "1" })]
    [InlineData(BranchTools.Search, new[] { "TST-PL-1", "anything", "" })]
    public void A_gone_branch_is_said_to_be_gone(string tool, string[] given)
    {
        Approve();
        Assert.True(Source.DeleteBranch(OnPlan, Source.ResolveBranch(OnPlan)));

        var answer = Call(TheDesk().Tools(TestEngine.Conversations()), tool, given);

        Assert.True(answer.Refused);
        Assert.Contains($"The branch {OnPlan} of TST-PL-1 is gone", answer.Text);
    }

    [Theory]
    [InlineData("TST-PL-1", "TST-PL-1 is not approved, so it has no branch yet.")]
    [InlineData("TST-PL-9", "There is no plan or task 'TST-PL-9'.")]
    [InlineData("TST-TK-9", "There is no plan or task 'TST-TK-9'.")]
    [InlineData("nothing", "There is no plan or task 'nothing'.")]
    public void What_has_no_branch_to_read_is_refused_and_says_why(string of, string why)
    {
        var answer = Call(TheDesk().Tools(TestEngine.Conversations()), BranchTools.Files, of, "");

        Assert.True(answer.Refused);
        Assert.Contains(why, answer.Text);
    }

    [Fact]
    public void A_file_over_the_limit_or_not_text_is_listed_and_not_read()
    {
        Approve();
        Put(OnPlan, "src/binary.bin", "a\0b");
        Put(OnPlan, "src/large.txt", new string('a', (2 * 1024 * 1024) + 1));
        var tools = TheDesk().Tools(TestEngine.Conversations());

        var listed = Call(tools, BranchTools.Files, "TST-PL-1", "src/").Text;

        Assert.Contains("src/binary.bin", listed);
        Assert.Contains("src/large.txt", listed);
        Assert.Contains("No file was opened", listed);
        Assert.Contains("not UTF-8 text", Call(tools, BranchTools.Read, "TST-PL-1", "src/binary.bin", "1").Text);
        Assert.Contains("2 MiB", Call(tools, BranchTools.Read, "TST-PL-1", "src/large.txt", "1").Text);
    }

    [Fact]
    public void A_file_over_the_limit_is_refused_without_being_loaded()
    {
        Approve();
        Put(OnPlan, "src/large.txt", new string('a', (2 * 1024 * 1024) + 1));
        var calls = new List<string>();
        var reading = Watching((name, _, call) =>
        {
            calls.Add(name);
            return call();
        });

        Assert.Contains("2 MiB", Call(reading, BranchTools.Read, "TST-PL-1", "src/large.txt", "1").Text);
        Assert.DoesNotContain(nameof(IRepository.ReadFileAt), calls);
    }

    [Fact]
    public void A_file_that_holds_the_replacement_character_is_read()
    {
        Approve();
        Put(OnPlan, "src/mark.txt", "a \uFFFD stands here\n");

        var answer = Call(Watching((_, _, call) => call()), BranchTools.Read, "TST-PL-1", "src/mark.txt", "1");

        Assert.Contains("a \uFFFD stands here", answer.Text);
    }

    // The simulation holds text, so the bytes are given here; git's own are held beside the git implementation.
    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF, 0x68, 0x69 }, false, "Part 1 of 1\nhi")]
    [InlineData(new byte[] { 0x68, 0xE2, 0x82 }, true, "This file is not UTF-8 text, so it cannot be read.")]
    public void Bytes_that_are_not_UTF_8_are_refused_and_a_byte_order_mark_is_left_out(byte[] bytes, bool refused, string end)
    {
        Approve();
        var reading = Watching((name, _, call) =>
            name == nameof(IRepository.ReadFileWithin) ? new CommittedFile(bytes.Length, bytes) : call());

        var answer = Call(reading, BranchTools.Read, "TST-PL-1", "src/given.txt", "1");

        Assert.Equal(refused, answer.Refused);
        Assert.EndsWith($".\n{end}", answer.Text);
    }

    [Theory]
    [InlineData("src/App/De", "src/App", "src/App/Deep/one.txt src/App/Desk.txt")]
    [InlineData("src/Ap", "src", "src/App/Deep/one.txt src/App/Desk.txt src/App/Other.txt src/Apse.txt")]
    [InlineData("src/App/", "src/App", "src/App/Deep/one.txt src/App/Desk.txt src/App/Other.txt")]
    [InlineData("/src/", "/src", "")]
    [InlineData("../", "..", "")]
    public void A_list_asks_only_for_the_folder_of_the_prefix_and_loses_no_match(string prefix, string folder, string listed)
    {
        Approve();
        string[] files = ["src/App/Deep/one.txt", "src/App/Desk.txt", "src/App/Other.txt", "src/Apse.txt"];
        foreach (var file in files)
        {
            Put(OnPlan, file, "text\n");
        }

        object? asked = null;
        var reading = Watching((name, args, call) =>
        {
            if (name == nameof(IRepository.ListFilesUnder))
            {
                asked = args[1];
            }

            return call();
        });

        var answer = Call(reading, BranchTools.Files, "TST-PL-1", prefix);

        Assert.False(answer.Refused);
        Assert.Equal(folder, asked);
        Assert.Equal(listed.Split(' ', StringSplitOptions.RemoveEmptyEntries), files.Where(answer.Text.Contains));
    }

    [Fact]
    public async Task Two_searches_of_one_tip_at_the_same_time_make_one_copy()
    {
        Approve();
        Put(OnPlan, "src/only.txt", "only on the plan\n");
        using var copying = new ManualResetEventSlim();
        using var second = new ManualResetEventSlim();
        using var again = new ManualResetEventSlim();
        var resolved = 0;
        var exports = 0;
        var reading = Watching((name, _, call) =>
        {
            if (name == nameof(IRepository.Export))
            {
                if (Interlocked.Increment(ref exports) == 1)
                {
                    copying.Set();
                    Assert.True(second.Wait(TimeSpan.FromMinutes(1)));

                    // Time for the second search to copy too, where nothing holds it back.
                    again.Wait(TimeSpan.FromMilliseconds(300));
                }
                else
                {
                    again.Set();
                }
            }

            var answer = call();

            // The last call a search makes before it looks for a copy.
            if (name == nameof(IRepository.ResolveBranch) && Interlocked.Increment(ref resolved) == 2)
            {
                second.Set();
            }

            return answer;
        });
        using var turn = reading.Turn();
        Task<ToolCallResult> Search() => Task.Run(() => Call(reading, BranchTools.Search, "TST-PL-1", "only", "src/"));

        var first = Search();
        Assert.True(copying.Wait(TimeSpan.FromMinutes(1)));
        var answers = await Task.WhenAll(first, Search());

        Assert.All(answers, answer => Assert.Contains("src/only.txt:1: only on the plan", answer.Text));
        Assert.Equal(1, exports);
    }

    /// <summary>Reads branches of a repository whose every call goes through <paramref name="on"/>.</summary>
    private BranchReading Watching(Func<string, object?[], Func<object?>, object?> on)
    {
        var proxy = DispatchProxy.Create<IRepository, Watched>();
        var watched = (Watched)(object)proxy;
        watched.Target = Source;
        watched.On = on;
        return new BranchReading(Path.Combine(_data.Path, "conversation"), () => proxy);
    }

    private static ToolCallResult Call(BranchReading reading, string tool, params string[] given) =>
        reading.Call(tool, given, CancellationToken.None);

    public class Watched : DispatchProxy
    {
        public IRepository Target { get; set; } = null!;

        public Func<string, object?[], Func<object?>, object?> On { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            On(targetMethod!.Name, args ?? [], () => targetMethod.Invoke(Target, args));
    }

    [Theory]
    [InlineData(BranchTools.Read, "src/long.txt", "1")]
    [InlineData(BranchTools.Search, "sentence", "src/")]
    public async Task A_note_of_the_desk_cannot_copy_what_was_read_from_a_tasks_branch(string tool, string second, string third)
    {
        const string said = "This sentence of the task's own output is long enough to be known again where it is copied.";
        Put(await StartTask(), "src/long.txt", said + "\n");
        var tools = TheDesk().Tools(TestEngine.Conversations());
        Assert.Contains(said, Call(tools, tool, "TST-TK-1", second, third).Text);

        var kept = Call(tools, Desk.Note, "add", DeskNotes.Facts, said);

        Assert.True(kept.Refused);
        Assert.Contains("copy a task's output", kept.Text);
    }
}
