using Salon.Core;

namespace Salon.Core.Tests;

public class CompressionMeasureTests
{
    private static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**"] },
            new Step { Id = "review", Kind = StepKind.Verify },
        ],
    };

    /// <summary>The log of one task's implement step, built an event at a time.</summary>
    private sealed class Log(string id = "t1", string workflow = "reviewed")
    {
        private readonly List<TaskEvent> _events =
            [new TaskStarted { TaskId = id, WorkflowId = workflow, BaseCommit = "c0", TaskBranch = "salon/" + id, Description = "", Seq = 1 }];

        private T Add<T>(T e)
            where T : TaskEvent
        {
            _events.Add(e with { Seq = _events.Count + 1 });
            return (T)_events[^1];
        }

        public Log Start(string build = "b1", int attempt = 1)
        {
            Add(new StepStarted { StepId = "implement", Attempt = attempt, BaseCommit = "c", BuildVersion = build });
            return this;
        }

        /// <summary>A read the log shows finished with the summary; no summary leaves the finish out.</summary>
        public Log Read(string summary, params string[] select)
        {
            var started = Add(new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "read_file", Select = select });
            Add(new ToolCallFinished { StepId = "implement", Attempt = 1, Call = started.Seq, ExitCode = 0, Output = summary });
            return this;
        }

        public Log ReadUnsized(params string[] select)
        {
            Add(new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "read_file", Select = select });
            return this;
        }

        public Log Whole(string path, int chars) => Read($"Gave {chars} characters.", path, "1");

        public Log Lines(string path, int chars) => Read($"Gave {chars} characters.", path, "line", "1", "10");

        public Log Squeeze()
        {
            Add(new SessionCompressed { StepId = "implement", Attempt = 1, Trigger = "auto" });
            return this;
        }

        public Log Change(string path)
        {
            Add(new FileChanged { StepId = "implement", Attempt = 1, Path = path });
            return this;
        }

        public Log Finish()
        {
            Add(new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "pass" });
            return this;
        }

        public MeasuredTask Task(string brief = "") => new(new SavedTask(id, Reviewed with { Id = workflow }, null, _events), brief);
    }

    private static CompressionReport Measure(params Log[] logs) => CompressionMeasure.Of(logs.Select(l => l.Task()));

    private static CompressionSplit Together(params Log[] logs) => CompressionMeasure.Split(Measure(logs).Comparable);

    [Theory]
    [InlineData(PassageKind.Whole, "a.cs", "2")]
    [InlineData(PassageKind.Whole, "a.cs", "whole", "3")]
    [InlineData(PassageKind.Unknown, "a.cs", "after", "class A", "20")]
    [InlineData(PassageKind.Unknown, "a.cs", "offset", "100", "50")]
    [InlineData(PassageKind.Unknown, "a.cs", "line", "0", "5")]
    [InlineData(PassageKind.Unknown, "a.cs", "line", "x", "5")]
    [InlineData(PassageKind.Unknown, "a.cs", "line", "5")]
    public void A_selection_that_is_no_line_range_is_whole_only_where_it_asks_for_a_part(PassageKind kind, params string[] select)
    {
        var passage = ReadPassage.Of(select)!;

        Assert.Equal((kind, 0, 0), (passage.Kind, passage.First, passage.Last));
    }

    [Fact]
    public void A_line_range_is_given_by_its_first_line_and_last_and_is_not_whole()
    {
        var passage = ReadPassage.Of(["src\\a.cs", "line", "40", "11"])!;

        Assert.Equal(("src/a.cs", PassageKind.Lines, 40, 50), (passage.Path, passage.Kind, passage.First, passage.Last));
    }

    [Fact]
    public void A_selection_with_no_path_has_no_passage()
    {
        Assert.Null(ReadPassage.Of([]));
        Assert.Null(ReadPassage.Of([" "]));
    }

    [Fact]
    public void A_file_read_twice_is_one_read_file_and_two_reads()
    {
        var split = Together(new Log().Start().Whole("a.cs", 100).Lines("a.cs", 50).Finish());

        Assert.Equal((1, 2, 1), (split.All.ReadFiles, split.All.Reads, split.All.WholeReads));
        Assert.Equal((150L, 100L), (split.All.TextChars, split.All.WholeChars));
    }

    [Fact]
    public void The_whole_file_share_sums_characters_before_dividing_so_unequal_reads_weigh_by_size()
    {
        var split = Together(
            new Log("a").Start().Whole("a.cs", 100).Finish(),
            new Log("b").Start().Whole("b.cs", 100).Lines("b.cs", 900).Finish());

        Assert.Equal(200d / 1100d, split.All.WholeShare!.Value, 6);
        Assert.Equal(550d, split.All.CharsPerAttempt!.Value);
    }

    [Fact]
    public void A_file_named_in_the_brief_only_by_its_file_name_is_not_named()
    {
        var log = new Log().Start().Whole("src/Salon.Core/Plans.cs", 10).Whole("src/Salon.Core/Texts.cs", 10)
            .Change("src/Salon.Core/Plans.cs").Change("tests/PlansTests.cs").Finish();

        var attempt = Assert.Single(CompressionMeasure.Of([log.Task("Change src/Salon.Core/Plans.cs and see Texts.cs and PlansTests.cs.")]).Attempts);

        Assert.Equal((1, 2, 1, 2), (attempt.NamedReadFiles, attempt.ReadFiles.Count, attempt.NamedChangedFiles, attempt.ChangedFiles.Count));
    }

    [Fact]
    public void A_path_inside_a_longer_path_or_name_is_not_named()
    {
        var log = new Log().Start().Whole("src/X/Plan.cs", 10).Whole("a.cs", 10).Whole("src/Y.cs", 10).Finish();

        var attempt = Assert.Single(CompressionMeasure.Of([log.Task("See src/X/Plan.csproj, src/a.cs and src/Y.cs.")]).Attempts);

        Assert.Equal(1, attempt.NamedReadFiles);
    }

    [Fact]
    public void A_read_path_as_long_as_the_log_keeps_is_likely_cut_unless_the_brief_or_a_change_names_it()
    {
        var cut = "src/" + new string('d', ToolCommands.LongestName - 7) + ".cs";
        var named = "src/" + new string('n', ToolCommands.LongestName - 7) + ".cs";
        var changed = "src/" + new string('c', ToolCommands.LongestName - 7) + ".cs";
        var log = new Log().Start().Whole(cut, 10).Whole(named, 10).Whole(changed, 10).Whole("src/short.cs", 10).Change(changed).Finish();

        var attempt = Assert.Single(CompressionMeasure.Of([log.Task($"Read {named}.")]).Attempts);

        Assert.Equal([cut], attempt.CutReadPaths);
    }

    [Fact]
    public void Rereading_counts_only_reads_after_the_first_compression_of_paths_read_before_it()
    {
        var split = Together(new Log().Start().Whole("a.cs", 900).Squeeze().Whole("a.cs", 100).Whole("b.cs", 300).Finish());

        Assert.Equal((400L, 100L), (split.All.AfterChars, split.All.RereadChars));
        Assert.Equal(0.25, split.All.RereadShare);
        Assert.Equal((2, 1), (split.All.AfterReads, split.All.RereadReads));
    }

    [Fact]
    public void An_attempt_with_no_compression_adds_nothing_to_the_rereading_share()
    {
        var split = Together(
            new Log("a").Start().Whole("a.cs", 100).Squeeze().Whole("a.cs", 100).Whole("b.cs", 100).Finish(),
            new Log("b").Start().Whole("a.cs", 100).Whole("a.cs", 100).Finish());

        Assert.Equal(0.5, split.All.RereadShare);
        Assert.Equal((1, 1), (split.Compressed.Attempts, split.NotCompressed.Attempts));
        Assert.Null(split.NotCompressed.RereadShare);
    }

    [Fact]
    public void A_partial_range_adds_to_no_whole_file_characters()
    {
        var split = Together(new Log().Start().Lines("a.cs", 400).Read("Gave 300 characters.", "b.cs", "after", "class B", "30").Finish());

        Assert.Equal((0, 0L, 700L), (split.All.WholeReads, split.All.WholeChars, split.All.TextChars));
        Assert.Equal(0d, split.All.WholeShare);
    }

    [Fact]
    public void Repeated_starts_of_the_first_attempt_are_one_attempt_whose_reads_are_each_counted_once()
    {
        var log = new Log().Start().Whole("a.cs", 100).Start().Whole("b.cs", 200).Finish();

        var attempt = Assert.Single(Measure(log).Attempts);

        Assert.Equal((2, 300L, BuildState.Known), (attempt.Reads, attempt.TextChars, attempt.BuildState));
    }

    [Fact]
    public void A_read_with_no_size_is_a_read_and_no_characters_and_its_attempt_is_missing_evidence()
    {
        var report = Measure(
            new Log("a").Start().Whole("a.cs", 100).ReadUnsized("b.cs", "1").Read("Gave nothing.", "c.cs", "1").Finish(),
            new Log("b").Start().Whole("a.cs", 300).Finish());
        var split = CompressionMeasure.Split(report.Comparable);

        Assert.Equal(new[] { "a" }, report.Incomplete.Select(a => a.TaskId));
        Assert.Equal((4, 2, 400L, 1), (split.All.Reads, split.All.UnsizedReads, split.All.TextChars, split.All.CompleteAttempts));
        Assert.Equal(300d, split.All.CharsPerAttempt);
    }

    [Fact]
    public void A_picture_is_no_read()
    {
        var split = Together(new Log().Start().Whole("a.cs", 100).Read("Gave a picture.", "b.png", "1").Finish());

        Assert.Equal((1, 1), (split.All.Reads, split.All.ReadFiles));
    }

    [Fact]
    public void Only_finished_attempts_of_reviewed_tasks_on_one_known_build_are_compared()
    {
        var report = Measure(
            new Log("ok").Start("b1").Finish(),
            new Log("other", "quick").Start("b1").Finish(),
            new Log("unfinished").Start("b1"),
            new Log("nobuild").Start("").Finish(),
            new Log("blank").Start("b 1").Finish(),
            new Log("mixed").Start("b1").Start("b2").Finish());

        Assert.Equal(new[] { "ok" }, report.Comparable.Select(a => a.TaskId));
        Assert.Equal(new[] { "unfinished" }, report.Unfinished.Select(a => a.TaskId));
        Assert.Equal(
            new[] { BuildState.Missing, BuildState.Unidentifiable, BuildState.Mixed },
            report.Excluded.Select(a => a.BuildState));
        Assert.DoesNotContain(report.Attempts, a => a.TaskId == "other");
    }

    [Fact]
    public void Attempts_are_split_by_build_and_by_the_number_of_changed_files()
    {
        var report = Measure(
            new Log("a").Start("b1").Finish(),
            new Log("b").Start("b1").Change("x").Change("x").Change("y").Finish(),
            new Log("c").Start("b2").Change("1").Change("2").Change("3").Change("4").Change("5").Change("6").Finish());

        Assert.Equal(new[] { "b1", "b2" }, report.ByBuild.Keys);
        Assert.Equal(3, report.Combined(["b1", "b2"]).All.Attempts);
        var bands = report.Combined(["b1", "b2"]).Bands;
        Assert.Equal(new[] { 1, 1, 0, 1 }, new[] { SizeBand.None, SizeBand.OneOrTwo, SizeBand.ThreeToFive, SizeBand.SixOrMore }.Select(b => bands[b].Attempts));
        Assert.True(bands[SizeBand.None].Weak);
    }
}
