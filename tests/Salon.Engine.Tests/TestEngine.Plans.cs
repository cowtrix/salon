using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

internal static partial class TestEngine
{
    /// <summary>The <c>salon plan</c> commands, over the engine's registration.</summary>
    public static PlanCheck PlanCheck(string folder, TextWriter output, ISourceControl sourceControl) =>
        new ServiceCollection()
            .AddSalonEngine()
            .AddSingleton(sourceControl)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<PlanCheckFactory>()
            .BuildServiceProvider()
            .GetRequiredService<PlanCheckFactory>()
            .For(folder, output);
}

/// <summary>
/// One move on a plan, made in one call by the engine's class for it as the registration makes it over what the test
/// hands over. A move that takes no source control is made over one that nothing asks anything of.
/// </summary>
internal static class TestPlanCalls
{
    private static T Of<T>(ISourceControl? sourceControl = null, TimeProvider? time = null)
        where T : notnull =>
        TestEngine.Of<T>(sourceControl ?? new SimulatedSourceControl(), time);

    /// <summary>
    /// Approves the committed plan as salon did before the check knew follow-ups: its branch and its record, with
    /// nothing of the check, so that a <c>human</c> step after the last gate may lack <c>Tell:</c>.
    /// </summary>
    public static void ApprovedBeforeFollowUps(SimulatedTestRepo repo, Address plan, long budget = 1000)
    {
        var document = PlanFiles.PathsOf(repo.Root, plan).Single();
        var steps = Plans.Read(plan, File.ReadAllText(Path.Combine(repo.Root, document))).Steps;
        repo.CreateBranch(plan.Branch);
        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new PlanApproved
        {
            Plan = plan.ToString(),
            Branch = plan.Branch,
            Document = document,
            Base = repo.Head(),
            Into = repo.CheckedOutBranch()!,
            Steps = [.. steps.Select(ApprovedStep.Of)],
            Budget = budget,
            Territory = ["src/**", "tests/**"],
        });
    }

    extension(OutsideMet)
    {
        public static bool Holds(IRepository repository, ISourceControl sourceControl, string tip, After after, ref bool unmetPlan) =>
            Of<OutsideMet>(sourceControl).Holds(repository, tip, after, ref unmetPlan);
    }

    extension(PlanActivityReading)
    {
        public static PlanView Tell(IRepository repository, ISourceControl sourceControl, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder = null, string? key = null) =>
            Of<PlanActivityReading>(sourceControl).Tell(repository, view, document, state, met, tip, from, dataFolder, key);
    }

    extension(PlanAddressing)
    {
        public static PlanAddressed Give(string folder, string file, ISourceControl sourceControl) =>
            Of<PlanAddressing>(sourceControl).Give(folder, file);
    }

    extension(PlanApprovals)
    {
        public static PlanApproved Approve(string folder, ISourceControl sourceControl, Address plan, long budget, IReadOnlyList<string> territory, TimeProvider time) =>
            Of<PlanApprovals>(sourceControl, time).Approve(folder, plan, budget, territory);

        public static PlanApproved Approve(IRepository repository, Address plan, long budget, IReadOnlyList<string> territory, TimeProvider time, ISourceControl sourceControl) =>
            Of<PlanApprovals>(sourceControl, time).Approve(repository, plan, budget, territory);

        public static ApprovalAsWritten AsWritten(string folder, ISourceControl sourceControl, Address plan, long? budget, TimeProvider time) =>
            Of<PlanApprovals>(sourceControl, time).AsWritten(folder, plan, budget);
    }

    extension(PlanBudgets)
    {
        public static PlanState Raise(IRepository repository, Address plan, long tokens, TimeProvider time) =>
            Of<PlanBudgets>(time: time).Raise(repository, plan, tokens);

        public static IReadOnlyList<string> Stopped(IRepository repository, PlanState state, ISourceControl sourceControl) =>
            Of<PlanBudgets>(sourceControl).Stopped(repository, state);
    }

    extension(PlanChanges)
    {
        public static (PlanChange? Change, IReadOnlyList<string> Refusals) Propose(IRepository repository, Address plan, string lines, IReadOnlyList<string>? territory, long budget, string why, TimeProvider time) =>
            Of<PlanChanges>(time: time).Propose(repository, plan, lines, territory, budget, why);

        public static ChangeApproved Approve(IRepository repository, Address plan, int number, TimeProvider time) =>
            Of<PlanChanges>(time: time).Approve(repository, plan, number, out _);

        public static void Reject(IRepository repository, Address plan, int number, string? reason, TimeProvider time) =>
            Of<PlanChanges>(time: time).Reject(repository, plan, number, reason);
    }

    extension(PlanDeclines)
    {
        public static Task<PlanDeclineEnd> DeclineAndEndAsync(
            IRepository repository, Address plan, string? reason, Func<string, string, Task<bool>> end, TimeProvider time,
            ISourceControl sourceControl, SpendingLimit? spending = null, Action<PlanDeclineResult>? declined = null) =>
            Of<PlanDeclines>(sourceControl, time).DeclineAndEndAsync(repository, plan, reason, end, spending ?? TestEngine.Counting(repository.MainRootFolder, sourceControl, time), declined);

        public static PlanDeclineResult Decline(IRepository repository, Address plan, string? reason, TimeProvider time) =>
            Of<PlanDeclines>(time: time).Decline(repository, plan, reason);
    }

    extension(PlanLandings)
    {
        public static Landed Approve(IRepository repository, Address plan, TimeProvider time, ISourceControl sourceControl, SpendingLimit? spending = null, string? dataFolder = null) =>
            Of<PlanLandings>(sourceControl, time).Approve(repository, plan, spending ?? TestEngine.Counting(repository.MainRootFolder, sourceControl, time), dataFolder, server: null);

        public static ChoiceAnswered Answer(IRepository repository, ISourceControl sourceControl, Address plan, string choice, IReadOnlyList<string> said, TimeProvider time, string? apart = null) =>
            Of<PlanLandings>(sourceControl, time).Answer(repository, plan, choice, said, apart);

        public static IReadOnlyList<PlanStep> Asked(IRepository repository, ISourceControl sourceControl, PlanState state, PlanDocument onBranch) =>
            Of<PlanLandings>(sourceControl).Asked(repository, state, onBranch);

        public static LandingRevision Revise(IRepository repository, Address plan, string note, TimeProvider time, DraftActs.Send? draft = null) =>
            Of<PlanLandings>(time: time).Revise(repository, plan, note, draft);

        public static LandingRejection Reject(IRepository repository, Address plan, string? reason, TimeProvider time) =>
            Of<PlanLandings>(time: time).Reject(repository, plan, reason);

        public static Landed Land(IRepository repository, PlanLog log, TimeProvider time, ISourceControl sourceControl, SpendingLimit? spending = null, string? dataFolder = null) =>
            Of<PlanLandings>(sourceControl, time).Land(repository, log, spending ?? TestEngine.Counting(repository.MainRootFolder, sourceControl, time), queues: null, dataFolder);
    }

    extension(PlanMarksDone)
    {
        public static StepMarkedDone Mark(IRepository repository, ISourceControl sourceControl, Address plan, string letter, string how, string note, TimeProvider time) =>
            Of<PlanMarksDone>(sourceControl, time).Mark(repository, plan, letter, how, note, out _);

        public static StepFailed Fail(IRepository repository, ISourceControl sourceControl, Address plan, string letter, string how, string note, TimeProvider time) =>
            Of<PlanMarksDone>(sourceControl, time).Fail(repository, plan, letter, how, note);

        public static StepDropped Drop(IRepository repository, ISourceControl sourceControl, Address plan, string letter, string how, string note, TimeProvider time) =>
            Of<PlanMarksDone>(sourceControl, time).Drop(repository, plan, letter, how, note, out _);
    }

    extension(PlanNoteFile)
    {
        public static string? FolderFor(string dataFolder, string repositoryRoot, ISourceControl sourceControl) =>
            Of<PlanNoteFolders>(sourceControl).For(dataFolder, repositoryRoot);
    }

    extension(PlanSummaries)
    {
        public static (string? Commit, bool InFolder) Declined(IRepository repository, Address plan, SpendingLimit? spending, TimeProvider time, ISourceControl sourceControl) =>
            Of<PlanSummaries>(sourceControl, time).Declined(repository, plan, spending ?? TestEngine.Counting(repository.MainRootFolder, sourceControl, time));
    }

    extension(PlanTasks)
    {
        public static PlanStart ForStart(IRepository repository, IReadOnlyList<string> given, string prefix, ISourceControl sourceControl) =>
            Of<PlanTasks>(sourceControl).ForStart(repository, given, prefix);

        public static (Address Plan, TaskNote Note)? SendBack(IRepository repository, string taskId, string note, TimeProvider time, ISourceControl sourceControl) =>
            Of<PlanTasks>(sourceControl, time).SendBack(repository, taskId, note);

        public static void DropCutOff(PlanLog log, TimeProvider time, string tasksDirectory) =>
            Of<PlanTasks>(time: time).DropCutOff(log, tasksDirectory);

        public static void DropEnded(PlanLog log, TimeProvider time, string tasksDirectory) =>
            Of<PlanTasks>(time: time).DropEnded(log, tasksDirectory);

        public static void Drop(PlanLog? log, TimeProvider time, string taskId, string reason, bool neverBegan = false) =>
            Of<PlanTasks>(time: time).Drop(log, taskId, reason, neverBegan);
    }
}
