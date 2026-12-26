using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary><c>salon status</c>: where a repository's work stands.</summary>
public class StatusCommandTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Resets = Now.AddHours(3);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { Running = 1 });
    private readonly TempFolder _data = new();
    private int _number;

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private void Task(string id, int hoursAgo, params TaskEvent[] events)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var at = Now.AddHours(-hoursAgo);
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = $"Do {id}",
            Address = $"TST-TK-{++_number}", Seq = seq, At = at,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq, At = at });
        }
    }

    private Task<(int ExitCode, string Output)> Status(params string[] args) => StatusIn(_repo.Root, args);

    private Task<(int ExitCode, string Output)> StatusIn(string folder, params string[] args) => InProcessSalon.RunAsync(
        folder, _data.Path, _repo.Source, salon => salon.AddSingleton<TimeProvider>(new HardeningTests.FixedTime(Now)), ["status", .. args]);

    private static string LineOf(string output, string holds) => output.ReplaceLineEndings("\n").Split('\n').Single(line => line.Contains(holds, StringComparison.Ordinal));

    private static TaskEvent[] Merge(string into) => [new TaskFinished { Outcome = TaskOutcome.Approved }, new Merged { Into = into, Commit = "2222222222" }];

    [Fact]
    public async Task What_waits_on_the_person_comes_first_each_in_the_pages_words()
    {
        Task("left", 5);
        Task("gate", 4, new GateOpened { StepId = "approve" });
        Task("escalated", 3, new Escalated { StepId = "implement", Reason = "The checks keep failing." });
        Task("limited", 2, new ProviderLimitReached { StepId = "implement", Attempt = 1, Until = Resets });
        Task("held", 1, new TaskFinished { Outcome = TaskOutcome.Approved }, new MergeHeld { Into = "main", Reason = "main is checked out with changes." });
        Task("capped", 1, new BudgetExceeded { Used = 2, Budget = 1, Until = Resets });

        var (exit, output) = await Status();

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("TST-TK-2  Do gate: Waiting on you · gate approve", output);
        Assert.Contains("TST-TK-3  Do escalated: Escalated · The checks keep failing.", output);
        Assert.Contains($"TST-TK-4  Do limited: Provider limit · resets {Resets.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}", output);
        Assert.Contains("TST-TK-5  Do held: Not merged · main is checked out with changes.", output);
        Assert.Contains($"TST-TK-6  Do capped: At limit · resets {Resets.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}", output);
        Assert.Contains("TST-TK-1  Do left: Stalled", output);
        Assert.StartsWith("Waiting on you:", output);
        Assert.True(output.IndexOf("TST-TK-5", StringComparison.Ordinal) < output.IndexOf("Under way:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_ended_is_listed_since_twelve_hours_ago_or_since_when_asked()
    {
        Task("merged", 2, Merge("main"));
        Task("dropped", 3, new GivenUp { By = "Sam", Reason = "Not wanted." });
        Task("old", 40, Merge("main"));

        var (_, recent) = await Status();
        var (_, longer) = await Status("--since", "2d");
        var (refused, _) = await Status("--since", "lately");

        Assert.Contains("TST-TK-1  Do merged: Merged · into main", recent);
        Assert.Contains("TST-TK-2  Do dropped: Declined · Not wanted.", recent);
        Assert.DoesNotContain("Do old", recent);
        Assert.Contains("Do old", longer);
        Assert.Equal(Program.Invalid, refused);
    }

    [Fact]
    public async Task A_plan_not_finished_has_its_line_and_is_pointed_to_plan_show()
    {
        var plan = new Address("TST", "PL", 1);
        _repo.Write("docs/salon/plans/TST-PL-1-one.md", "# Tidy the house\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("Plan");

        var (_, overview) = await Status();
        var (exit, one) = await Status(plan.ToString());

        var line = LineOf(overview, "TST-PL-1");
        Assert.Contains("Tidy the house", line);
        Assert.Contains("to be approved", line);
        Assert.Equal(Program.Ok, exit);
        Assert.Contains("salon plan show TST-PL-1", one);
    }

    [Theory]
    [InlineData("gate shown", "Waiting on you", "Gate b waits on you")]
    [InlineData("change proposed", "Waiting on you", "Change 1 waits on you")]
    [InlineData("change overtaken", "Waiting on you", "Change 1 waits on you and can no longer be approved")]
    [InlineData("running", "Under way", "Running a")]
    [InlineData("no free place", "Under way", "Waiting for a free place")]
    [InlineData("over budget, with the owner", "Under way", "Running a")]
    [InlineData("over budget, with the Desk", "Under way", "Running a")]
    [InlineData("over budget, passed to the user", "Waiting on you", "Budget used up")]
    public async Task An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them(string standing, string section, string said)
    {
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-one.md";
        // The gate is reached only where the step before it is done.
        var text = $"# Tidy the house\n\nTerritory: src/**\n\n- [{(standing == "gate shown" ? "x" : " ")}] [[a]] One.\n- [ ] [[b]] {{after a; gate}} Land.\n";
        _repo.Write(document, text);
        _repo.Commit("Plan");
        _repo.CreateBranch(plan.Branch);
        var log = new PlanLog(_repo.Root, plan);
        void Append(PlanEvent e) => log.Append(new HardeningTests.FixedTime(Now), _ => e);
        Append(new PlanApproved
        {
            Plan = plan.ToString(), Branch = plan.Branch, Document = document, Base = _repo.Head(), Into = _repo.CheckedOutBranch()!,
            Steps = [.. Plans.Read(plan, text).Steps.Select(ApprovedStep.Of)], Budget = 1000, Territory = ["src/**"],
        });

        TaskLock? driven = null;
        if (standing == "gate shown")
        {
            Append(new LandingChecked { Gate = "b", Commit = _repo.Resolve(plan.Branch) });
        }
        else if (standing == "change proposed")
        {
            Append(new ChangeProposed { Change = 1, Lines = "- [ ] [[c]] More." });
        }
        else if (standing == "change overtaken")
        {
            // It alters a step that a task has since taken up.
            Append(new ChangeProposed { Change = 1, Lines = "- [ ] [[a]] One, again." });
            Task("one", 1);
            Append(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
        }
        else if (standing == "no free place")
        {
            Task("other", 1);
            driven = TaskLock.Take(Path.Combine(_repo.TasksDirectory, "other"), "other");
        }
        else
        {
            var over = standing.StartsWith("over budget", StringComparison.Ordinal);
            Task("one", 1, over ? [new UsageReported { StepId = "implement", Attempt = 1, OutputTokens = 5000 }] : []);
            Append(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
            var passes = standing.EndsWith("the Desk", StringComparison.Ordinal) ? new[] { Escalations.Owner }
                : standing.EndsWith("the user", StringComparison.Ordinal) ? [Escalations.Owner, Escalations.Desk]
                : [];
            foreach (var from in passes)
            {
                Append(new EscalationPassed { Key = Owner.BudgetKey(1000), About = Escalations.Budget, Text = "Used up.", From = from, Line = "Not mine." });
            }
        }

        using (driven)
        {
            var (_, output) = await Status();

            var lines = output.ReplaceLineEndings("\n").Split('\n');
            var at = Array.FindIndex(lines, line => line.StartsWith("  TST-PL-1  ", StringComparison.Ordinal));
            Assert.Contains(said, lines[at]);
            Assert.Equal($"{section}:", lines[..at].Last(line => !line.StartsWith(' ')));
        }
    }

    [Fact]
    public async Task A_task_asked_for_by_address_gives_its_line_and_last_events()
    {
        Task("gate", 4, new GateOpened { StepId = "approve" });

        var (exit, output) = await Status("TST-TK-1");
        var (unknown, said) = await Status("TST-TK-9");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("Waiting on you · gate approve", output);
        Assert.Contains("gateOpened approve", output);
        Assert.Equal(Program.SetupFailed, unknown);
        Assert.Contains("TST-TK-9", said);
    }

    [Fact]
    public async Task A_task_asked_for_from_a_linked_working_copy_gives_the_events_of_the_main_checkout()
    {
        var (_, copy) = _repo.AddCopy();
        Task("gate", 4, new GateOpened { StepId = "approve" });

        var (exit, output) = await StatusIn(copy.Folder, "TST-TK-1");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("gateOpened approve", output);
    }
}
