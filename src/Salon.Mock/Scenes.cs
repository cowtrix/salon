using System.Globalization;
using System.Text;
using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

internal static class MockWorkflows
{
    public static readonly Workflow Direct = new()
    {
        Id = "direct",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Do the task.", Model = "cheap", WriteScope = ["**"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    public static readonly Workflow Light = new()
    {
        Id = "light",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["src/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops = [new Loop("check", "implement", 2)],
    };

    public static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["src/**", "tests/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the change.", Model = "verifier", Verifies = ["implement"], Inputs = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops = [new Loop("check", "implement", 2), new Loop("review", "implement", 3)],
    };

    /// <summary>As <see cref="Reviewed"/>, with an author that may search and read pages of the web.</summary>
    public static readonly Workflow Research = Reviewed with
    {
        Id = "research",
        Steps =
        [
            .. Reviewed.Steps.Select(s => s.Id == "implement"
                ? s with { Rights = [new StepRight { Name = Rights.WebRead, Hosts = ["docs.example.com"] }, new StepRight { Name = Rights.Search }] }
                : s),
        ],
    };

    /// <summary>As <see cref="Research"/>, put together for one task from the library's steps, with a reviewer that may read any host.</summary>
    public static readonly Workflow ResearchAssembled = Research with
    {
        Id = Assembly.Id,
        Steps =
        [
            .. Research.Steps.Select(s => s with
            {
                Library = s.Id,
                Role = StepLibrary.Find(s.Id)!.Role,
                Rights = s.Id == "review" ? [new StepRight { Name = Rights.WebRead, Any = true }] : s.Rights,
            }),
        ],
    };

    /// <summary>As <see cref="Reviewed"/>, with an author whose role is long.</summary>
    public static readonly Workflow LongRole = Reviewed with
    {
        Steps = [.. Reviewed.Steps.Select(s => s.Id == "implement" ? s with { Role = LongTexts.Role } : s)],
    };

    /// <summary>As <see cref="Reviewed"/>, with an author that has a title beside a reviewer that has none.</summary>
    public static readonly Workflow Titled = Reviewed with
    {
        Steps = [.. Reviewed.Steps.Select(s => s.Id == "implement" ? s with { Title = "Implementer" } : s)],
    };

    /// <summary>A plan, five who work at once, a check, a review and a gate.</summary>
    public static readonly Workflow Swarm = Crew("swarm", 5, review: true);

    /// <summary>Six agents, a check and a gate.</summary>
    public static readonly Workflow Six = Crew("six", 5, review: false);

    /// <summary>
    /// Eight steps and five loops: two nested (the build's inside the review's), two crossing (the review's and the
    /// trial's), a short one for the documents, and one from the last step before the gate back to the first.
    /// </summary>
    public static readonly Workflow Loops = new()
    {
        Id = "loops",
        Steps =
        [
            new Step { Id = "design", Kind = StepKind.Author, Role = "Design the change.", Model = "strong", WriteScope = ["design/**"] },
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the design.", Model = "strong", WriteScope = ["src/**"], Inputs = ["design"] },
            new Step { Id = "build", Kind = StepKind.Check, Checks = ["build"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the design and the change.", Model = "verifier", Verifies = ["design", "implement"], Inputs = ["design", "implement"] },
            new Step { Id = "document", Kind = StepKind.Author, Role = "Write the documents.", Model = "cheap", WriteScope = ["guide/**"], Inputs = ["implement"] },
            new Step { Id = "trial", Kind = StepKind.Check, Checks = ["test"] },
            new Step { Id = "audit", Kind = StepKind.Verify, Role = "Check the whole against what was asked.", Model = "verifier", Verifies = ["implement", "document"], Inputs = ["implement", "document"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops =
        [
            new Loop("build", "implement", 2),
            new Loop("review", "design", 2),
            new Loop("document", "review", 2),
            new Loop("trial", "build", 2),
            new Loop("audit", "design", 2),
        ],
    };

    /// <summary>A planning task: the plan is written, reviewed and put at a gate.</summary>
    public static readonly Workflow Planning = new()
    {
        Id = "plan",
        Steps =
        [
            new Step { Id = "write", Kind = StepKind.Author, Role = "Write the plan.", Model = "strong", WriteScope = ["docs/salon/plans/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the plan.", Model = "verifier", Verifies = ["write"], Inputs = ["write"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
        Loops = [new Loop("review", "write", 2)],
    };

    /// <summary>What a page may start a task with.</summary>
    public static readonly Workflow[] Offered = [Direct, Light, Reviewed];

    public const string FirstWorker = "work-1";

    public static string LastWorker(Workflow crew) => crew.Steps.Last(s => s.Id.StartsWith("work-", StringComparison.Ordinal)).Id;

    private static Workflow Crew(string id, int workers, bool review)
    {
        string[] names = [.. Enumerable.Range(1, workers).Select(n => $"work-{n}")];
        return new Workflow
        {
            Id = id,
            Steps =
            [
                new Step { Id = "plan", Kind = StepKind.Author, Role = "Split the task.", Model = "strong", WriteScope = ["docs/**"] },
                .. names.Select(n => new Step { Id = n, Kind = StepKind.Author, Role = "Do one part.", Model = "cheap", WriteScope = ["src/**"], Inputs = ["plan"] }),
                new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
                .. review ? [new Step { Id = "review", Kind = StepKind.Verify, Role = "Review the whole.", Model = "verifier", Verifies = names, Inputs = names }] : Array.Empty<Step>(),
                new Step { Id = "approve", Kind = StepKind.HumanGate },
            ],
        };
    }
}

public sealed record SceneInfo(string Name, string About, bool Proposal);

/// <summary>The named made-up worlds. Each is the same every time it is loaded.</summary>
public static class Scenes
{
    private static readonly (SceneInfo Info, Action<MockWorld> Build)[] Known =
    [
        (new("quiet-task", "one quiet task", false), QuietTask),
        (new("transcript", "one task whose author has a long transcript: what it said, its tool calls, and calls of salon's tools in each state", false), LongTranscript),
        (new("looks", "one task whose author looked at pages with look: thumbnails of kept pictures, one of them since removed and one too large to keep", false), Looked),
        (new("approval", "one task waiting at approve: its summary, with chosen pictures, one of them since removed, and the follow-up it leaves", false), Approval),
        (new("plan-approval", "one planning task waiting at approve: its summary, with the plan it wrote, too long to be read as one Markdown message", false), PlanApproval),
        (new("actions", "conversations of the Desk, a plan's owner and a Specialist with actions inside their messages: stacked, tall, far up, ended, one with no message, and a gate's three choices", false), Actions),
        (new("handovers", "a Desk's conversation after a hand-over, with the reply of its turn and its note, a plan owner's after one that failed, another's with one under way and a Specialist's with one that waits", false), Handovers),
        (new("senders", "conversations of the Desk and a plan's owner with messages of salon's and of a Specialist's among the person's and the agent's own, short and long, one with an open action", false), Senders),
        (new("long-conversation", "for the speed of a long conversation: a Desk conversation of 900 rows with actions near the top, the middle and the end; open it in the chat panel", false), LongConversation),
        (new("inspector", "two tasks with a long brief and a long role: one waiting at its gate with a finished author's report, one with its author at work", false), Inspector),
        (new("queue", "two tasks hold the machine, a third waits for its memory and a branch check waits behind it", false), Queue),
        (new("half-held", "one task that builds and holds half the machine", false), HalfHeld),
        (new("fully-held", "two tasks that build and hold all of the machine, with none waiting", false), FullyHeld),
        (new("review-loop", "a review loop", false), ReviewLoop),
        (new("loops", "one task at its gate whose five loops have each sent work back", false), ManyLoops),
        (new("swarm", "a swarm of five with a board", true), Swarm),
        (new("three-repositories", "three repositories, twelve tasks, one waiting on you", true), ThreeRepositories),
        (new("concept", "an agent asking the Desk for a concept", true), Concept),
        (new("board-receipts", "a board whose posts show who was given them and the turns since, one from before receipts among them", false), Receipts),
        (new("message-reports", "a Desk conversation with two replies that carry a report and one that does not", false), MessageReports),
        (new("waiting-proposals", "a Desk with one proposal waiting on other work and one held", false), WaitingProposals),
        (new("proposal-links", "a Desk whose proposals link to their work: a task, a plan, two plans rewritten, awaited work and an archived task", false), ProposalLinks),
        (new("address-links", "a Desk whose messages hold each kind of address as a link, and those that stay text", false), AddressLinks),
        (new("recommendations", "a gate, a task, a proposal, a plan and a plan's change that agents recommend approving, one by two of them, and a task whose work changed since", false), Recommendations),
        (new("questions", "threads and choices raised by agents", true), Questions),
        (new("desk-drafts", "the Desk's drafts: one open of each act, a replaced one, an ended one, and a fork whose option carries a draft", false), DeskDrafts),
        (new("sixty-finished", "a repository with sixty finished tasks", false), SixtyFinished),
        (new("plan-among-finished", "one plan that runs, with a short title, among twenty finished tasks", false), PlanAmongFinished),
        (new("thirty-live", "one repository, thirty live tasks of mixed size", true), ThirtyLive),
        (new("fifty-live", "fifty live tasks and three hundred agents", true), FiftyLive),
        (new("exports", "three linked plans, running tasks and a question from the Exports Specialist", false), Exports),
        (new("crowded-repository", "one repository with ten Specialists, a board, many plans and many tasks of no plan", false), CrowdedRepository),
        (new("waiting-plans", "plans that wait on one another in a chain, on two and by two, among loose tasks, Specialists and a board", false), WaitingPlans),
        (new("connected-work", "three plans that wait on one, a chain of three and a pair, among unconnected plans and tasks, Specialists and a board", false), ConnectedWork),
        (new("repository-rows", "seven repositories, the lower row of them wider than the upper, and three tasks side by side that wait on the person", false), RepositoryRows),
        (new("failing-checks", "three tasks stopped at a check: a failed test, a build with errors, and a test run broken off", false), FailingChecks),
        (new("over-estimate", "a plan with a task under way past its step's estimate, and one stopped at twice its estimate", false), OverEstimate),
        (new("slow-check", "one task whose checks passed and were slower than usual, one of them after a second run", false), SlowChecks),
        (new("plans", "a plan that runs with a task under way, a plan that has ended, and two tasks of no plan", false), world => Plans(world, awaitsTurn: false)),
        (new("stalled-plan", "a plan whose task's process died twice with no step finished between, and waits to be resumed", false), StalledPlan),
        (new("plan-waits-on-you", "follow-ups ready, not yet due, failed, mended and of a part, a landed plan whose mend runs, a plan that runs, and a repository with none", false), world =>
        {
            Plans(world, awaitsTurn: false);
            const string Phone = "**Try it on a phone.** The person opens the page on a paired phone and presses through it.";
            var first = new StepFailure("c", "The buttons run off the side of the screen.", "Alex", "page", 41, MockWorld.Start.AddHours(1));
            var second = new StepFailure("c", "The page opens now, but the note's field is hidden behind the keyboard, so nothing typed can be seen.", "Alex", "page", 57, MockWorld.Start.AddHours(26));
            var once = new StepFailure("d", "The second page is blank.", "Alex", "page", 43, MockWorld.Start.AddHours(2));
            var again = new StepFailure("d", "Both pages print, but the headings are cut off at the top of each.", "Alex", "page", 61, MockWorld.Start.AddHours(27));
            world.AddPlan("demo", "The page is looked over", finished: true, budget: null,
                new PlanStepView { Letter = "a", Text = "**The new page.** The page lands.", State = PlanStepState.Done, Gate = true },
                new PlanStepView { Letter = "b", Text = "**Look at the page.** The person looks at the page as it landed.", State = PlanStepState.Waiting, After = ["a"], Build = new BuildHolding("867d7771a2b3", Holds: true) },
                new PlanStepView { Letter = "c", Text = Phone, State = PlanStepState.Failed, Standing = second, Failures = [first, second], After = ["a"] },
                new PlanStepView
                {
                    Letter = "d", Text = "**Print the page.** The person prints the page and reads it on paper.", State = PlanStepState.Waiting, After = ["a"],
                    Standing = again, Failures = [once, again], Mend = new StepMended { Step = "d", Failure = again.Seq, Task = "20261227-0900-reviewed", Commit = "3b9c41d0e7a2f5b8c6d1" },
                    // The build the server runs was made before the mend.
                    Build = new BuildHolding("867d7771a2b3", Holds: false),
                },
                new PlanStepView
                {
                    Letter = "e", Text = "**Check the exports.** Each kind of export is checked.", State = PlanStepState.Waiting, After = ["a"], Human = true,
                    Parts =
                    [
                        new PlanStepView { Letter = "e.1", Text = "**As text.** The page is saved as text.", State = PlanStepState.Done, Human = true },
                        new PlanStepView { Letter = "e.2", Text = "**As a picture.** The person saves the page as a picture and looks at it.", State = PlanStepState.Waiting, Human = true },
                    ],
                },
                new PlanStepView { Letter = "f", Text = "**Tell the readers.** The person tells them that the page has changed.", State = PlanStepState.Waiting, After = ["b"], Human = true });
            world.LeftToYou("b", "c", "d", "e.2");
            // Step f comes after step b, so it is not yet due.
            world.ShownAs(plan => plan with { LeftToYou = [.. plan.LeftToYou, "f"] });
            // Records of their own: one that is due and follows a task, and one not yet due that follows that plan.
            world.AddRecord("demo", new FollowUpRecord
            {
                Address = new Address("DEM", "FU", 1), Title = "Watch the nightly import", Follows = new Address("DEM", "TK", 1),
                Commits = ["3b9c41d0e7a2f5b8c6d1"], Try = "Read the log of the next few nightly imports.", Judge = "Good is a run with no row skipped.", Days = 2,
            }, TimeSpan.FromDays(3));
            world.AddRecord("demo", new FollowUpRecord
            {
                Address = new Address("DEM", "FU", 2), Title = "Measure how long the page takes to open", Follows = new Address("DEM", "PL", 3),
                Try = "Open the page on a phone a week from now and time it.", Judge = "Good is under two seconds.", Days = 14,
            }, TimeSpan.FromDays(1));
            world.Escalate(Escalations.FailureKey(second), "failed-c", Escalations.FailureText("DEM-PL-3c", Phone, second, [first]),
                Escalations.User, "The note's field is hidden on a phone", step: "c");

            // A landed plan stays while its mend runs.
            var dates = new StepFailure("b", "Dates before 2000 are read a century late.", "Alex", "page", 66, MockWorld.Start.AddHours(28));
            world.AddPlan("demo", "The importer reads dates", finished: false, budget: null,
                new PlanStepView { Letter = "a", Text = "**The reader.** Dates are read.", State = PlanStepState.Done, Gate = true },
                new PlanStepView { Letter = "b", Text = "**Import an old file.** The person imports a file from 1999.", State = PlanStepState.Failed, Standing = dates, Failures = [dates], After = ["a"] });
            world.LeftToYou("b");
            world.ShownAs(plan => plan with { TasksUnderWay = 1 });
            var mending = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
            world.Play(mending);
            mending.OfPlan = "DEM-PL-4";

            // A repository with no follow-ups.
            world.AddRepository("atlas");
        }),
        (new("merge-held", "one approved task merged, one whose merge is held because the checkout moved, and one under way", false), HeldMerge),
        (new("kept-reply", "a planning task under way with an option taken that is not yet recorded", false), KeptReply),
        (new("budgets", "four tasks with a budget: at its gate, waiting to start, under way, and under way with a raise kept", false), Budgets),
        (new("answer-not-in-plan", "a planning task at its gate with an answer that is not in its plan, and one task under way", false), AnswerNotInPlan),
        (new("planner-asks", "a planning task that waits on two choices, and one task under way", false), PlannerAsks),
        (new("friction", "two tasks with friction of several kinds, one under way with none, and one whose log is not read", false), WithFriction),
        (new("feedback", "pieces of feedback in each state, one that cannot be read, and one task under way", false), WithFeedback),
        (new("rights", "one task whose author holds rights to search and to read the web", false), HeldRights),
        (new("provider-limit", "two tasks stopped at the provider's limit, one with its reset time and one without", false), AtProviderLimit),
        (new("waiting-check", "the plans, with a landing's check waiting its turn", false), world => Plans(world, awaitsTurn: true)),
        (new("quiet-plans", "a plan that is checking after main moved, one whose next step waits for a free place, one whose owner waits for the usage limit, and one stopped by a failed check", false), QuietPlans),
        (new("merge-queue", "a merge queue into main: a plan at its head mends a conflict, and a plan and a task wait behind it", false), MergeQueueScene),
        (new("plan-tree", "a plan that runs, whose steps branch, join and skip a row on the way to its gate", false), PlanTree),
        (new("large-plans", "a plan of 53 steps with 12 gates, about twenty of them after one gate and one step after eleven, and a plan of 26 steps of the same kind", false), LargePlans),
        (new("plan-pair", "a plan of two steps, one after the other, the first done and the second under way", false), PlanPair),
        (new("tall-plan", "a plan of one column: steps with one to four tasks, a running gate, a human step and a dropped step", false), TallPlan),
        (new("wide-plan", "a plan with many steps side by side, with no task and with one to four tasks", false), WidePlan),
        (new("complete-link", "two plans, a step of one that came after a step of the other once done: the repository draws that link no more and the plan's scene draws it dimmed", false), CompleteLink),
        (new("external-links", "a plan whose steps wait on steps of another plan, drawn as curves from the marks that stand for them", false), PlanTree),
        (new("long-text", "a task with a long description, role and result, in a plan with a long escalation", false), LongText),
        (new("escalation-chat", "a Desk that has passed up two escalations to the person, one with a suggested amount to add", true), EscalationInChat),
        (new("escalations", "a plan out of budget with two escalations for the person: one from before, and one with a title and a suggested amount to add", false), EscalationsWithoutCommands),
        (new("held-by-gate", "a plan that runs, whose shown gate holds two steps", false), HeldByGate),
        (new("held-by-fork", "a held task, gate and landing, and a plan with held steps and a held part, beside a Desk's and a Specialist's proposals that forks hold: open, approved and waiting, one whose fork is answered and not acted on, and one held both ways", false), HeldByFork),
        (new("plan-task-at-gate", "a plan that runs, with the task of its step at its gate", false), PlanTaskAtGate),
        (new("plan-task-asks", "a plan that runs, with the task of its step waiting on a question", false), PlanTaskAsks),
        (new("waiting-inside", "a plan that runs, with the task of one part of a split step escalated and another step under way", false), WaitingInside),
        (new("plan-mend", "a plan that runs with a step under way, beside two mends of its branch: one under way and one escalated", false), PlanMend),
        (new("landing-checks", "a plan whose landing is part way through its checks: two carried, one from a task, two passed, an advisory check failed, one running and one left; one passed row and the failed one kept from before a restart", false), LandingChecks),
        (new("change-taken-back", "a plan that runs with a step under way, whose waiting change its owner took back", false), ChangeTakenBack),
        (new("change-decided", "a plan that runs, whose owner's conversation holds a change replaced, one declined and one approved", false), ChangesDecided),
        (new("change-paired", "a paired device's page of a plan whose waiting change adds tokens to the budget", false), ChangePaired),
        (new("behind-main", "a plan that runs with a step under way that started without main", false), BehindMain),
        (new("landing-failed", "a plan whose landing failed a check, opened with its report and its two runs, and one check left unrun", false), LandingFailed),
        (new("landing-refused", "a plan whose approved landing the checkout refused, three uncommitted files in its way", false), LandingRefused),
        (new("landing-skipped", "a plan whose landing waits with one check carried and one skipped, so that none was run", false), LandingSkipped),
        (new("landing-asks-again", "a plan at a gate shown again after its approval was withdrawn, with why", false), LandingAsksAgain),
        (new("landing-on-the-way-back", "a plan whose approval was withdrawn, on its way back to the gate with its checks under way", false), LandingOnItsWayBack),
        (new("gate-asks","a plan at a gate that asks two things to be read, one of them not found, and three choices, one of them of seven ticks, with what its owner found and added, and a choice asked away from it", false), GateAsks),
        (new("landing-shows", "gate-asks with a gate after two steps whose tasks chose pictures, one of them removed, and left findings, and with the landing's checks, size and diff", false), LandingShows),
        (new("landing-accounts", "a plan at a gate that quotes only accounts, three with one opening, and a plan whose gate mixes an account, a file passage with a wide table and a link, an account of another plan's step and one of a step it does not have", false), LandingAccounts),
        (new("landing-ask", "a plan at a gate that quotes a passage, names one that is not there and quotes a cut one, whose Desk has answered two questions about them in one reply, one source no longer readable", false), world => LandingAsk(world)),
        (new("landing-evidence", "landing-ask, whose account claims that the checks passed and the keyboard was tried, behind which the evidence of a restarted attempt of two starts bears out the checks only, with a made-up Desk reply that links to what it read, and an account taken from two attempts", false), LandingEvidence),
        (new("landing-paused", "landing-ask with the repository paused, so that a question to the Desk is saved and waits", false), world =>
        {
            LandingAsk(world);
            world.Pause("demo", PauseNode.Repository);
        }),
        (new("landing-requoted", "landing-ask, the landing quoted again as the first question is sent", false), world => LandingAsk(world, quotesAgain: true)),
        (new("reports", "four reviews: passed with findings, failed with findings, one with no report and one with no verdict, a task its author reports partly done, a review that suggests a retry and an author that suggests an amount to add", false), Reports),
        (new("write-scope", "a task whose author wrote outside its write scope on one try and had a file put back on the next", false), ScopeAndFiles),
        (new("toolbar", "a task for each set of acts: at its gate, escalated, over budget, with its merge held, finished, under way and stalled", false), Toolbars),
        (new("plan-toolbar", "a plan for each set of acts: not approved, at a gate with a choice unanswered, out of budget, running with a choice asked, approved and not merged with a change waiting, and with a failed check and a step that is the person's", false), PlanToolbars),
        (new("change-refused", "a plan that runs, whose waiting change can no longer be approved: one step it alters has been done since and a task is doing another", false), ChangeRefused),
        (new("plan-results", "a plan to approve with a long territory, one whose approval is refused, a landing that waits for the server to merge it and one that merges at once", false), PlanResults),
        (new("plan-budget", "plans whose columns give a budget: three to approve, with the document's budget, a worked one and none, one running, one out of budget, one at a gate and one landed", false), PlanBudgets),
        (new("plan-steps", "a plan of 20 steps under three gates, the first landed, with a choice waited on, a step that spends, the person's steps, one failed, and one after the last gate, beside a plan of 3 steps", false), PlanSteps),
        (new("long-names", "two repositories with long names: a task at its gate, and one that holds the machine", false), LongNames),
        (new("long-recipient", "long-names, with a missing repository and an agent with a long name that may be sent a message", false), LongRecipient),
        (new("plan-groups", "plans with long titles in each group of the list: one that waits on you, two under way with nothing at work, one finished and one declined", false), PlanGroups),
        (new("plan-states", "four plans: one running, one waiting for a free place, one paused and one at a gate that waits on you", false), PlanStates),
        (new("finished-plans", "a repository whose three plans are all finished", false), FinishedPlans),
        (new("long-history", "thirty finished plans, the last with a finished task, so that the list of them is longer than a window", false), LongHistory),
        (new("busy-desk","a Desk with long notes, commits, things that wait on the person, and plans that run, wait and have finished", false), BusyDesk),
        (new("specialists", "two Specialists of one repository: one with delegated tasks, notes, spending, a last sample with its cost and a question passed to the Desk, and one with a sample that waits for its turn", false), Specialists),
        (new("offers", "a Desk's offers of Approve and Complete step: a landing, one a choice holds off, a step to try with its build, a failed step, and one ended", false), Offers),
        (new("passed-up", "a Desk's conversation with matters its Specialists passed up: answered with the Desk's reply, not answered, ended, being answered and waiting for the Desk's turn", false), PassedUp),
        (new("specialist-asks", "a Specialist with an open question and an open fork, both answered in the chat bar, and a column that only says they wait", false), SpecialistAsks),
        (new("forks-set-aside", "a Desk's forks and questions: dismissed with and without a reason, answered and still holding work with a button to release it, and one that says what it blocks", false), ForksSetAside),
        (new("specialist-states", "five Specialists of one repository that do not work: one inactive, one paused, one archived, one whose definition has a problem and one whose definition waits to be confirmed", false), SpecialistStates),
        (new("specialist-operations", "five Specialists the person may operate: one to activate whose definition changes meanwhile, one with a mixed grant to confirm, one busy so that it cannot be archived, one quiet, and one that takes work as it is archived", false), SpecialistOperations),
        (new("specialist-paired", "specialist-operations, as a paired device is given it", false), world =>
        {
            world.Paired = true;
            SpecialistOperations(world);
        }),
        (new("specialist-failed", "a Specialist whose last turn failed on a launch fault, with its reason in one line and Retry, and one whose turn did not fail and offers none", false), SpecialistFailed),
        (new("usage", "spending in four repositories: one within its limit, one with none, one at its limit, one that has spent nothing and one with a long name and totals in the billions; tasks of two of them sent web searches", false), Usage),
        (new("long-change", "one task at its gate whose change edits a few words in long Markdown paragraphs and adds a long unbroken string", false), LongChange),
        (new("paused", "a paused plan with a task still pausing, one held and one held at its gate, beside a plan whose owner alone is paused", false), Paused),
    ];

    private static void SpecialistOperations(MockWorld world)
    {
        OperatedSpecialists.Build(world);
        // A task under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    private static void LongChange(MockWorld world)
    {
        world.AddRepository("demo");
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        world.Changes("demo", task.TaskId, LongTexts.Change);
    }

    /// <summary>
    /// The mock app gives the page this world as its usage feed, which holds the limits and the Desks' spending, and
    /// as its feed of Tavily's figures.
    /// </summary>
    private static void Usage(MockWorld world)
    {
        foreach (var repository in new[] { "demo", "atlas", "ledger", "orchard", "payments-reconciliation-service-and-provider-adapters" })
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Idle.");
        }

        // Made here, since a build with no globalisation data may not find it by name.
        world.UsageZone = TimeZoneInfo.CreateCustomTimeZone("Australia/Sydney", TimeSpan.FromHours(11), null, null);
        world.Limit("demo", 2_000_000);
        world.Limit("ledger", 200_000);
        world.Limit("orchard", 500_000);
        world.SearchCredits = new(
            MockWorld.Start - Minutes(3),
            KeyUsage: 8_412, KeyLimit: 10_000, KeyUnlimited: false,
            PlanUsage: 15_000, PlanLimit: 15_000,
            PaygoUsage: 212, PaygoLimit: 5_000);

        var implement = MockWorkflows.Reviewed.FindStep("implement")!;
        foreach (var (repository, n, ago, searches) in new[] { ("demo", 0, 30, 2), ("demo", 1, 3 * 24 * 60, 3), ("demo", 2, 20 * 24 * 60, 4), ("atlas", 3, 45, 1) })
        {
            var script = Scripts.Of(MockWorkflows.Reviewed);
            // The beat in which the author is at work.
            script[2] += task =>
            {
                for (var i = 1; i <= searches; i++)
                {
                    var call = task.Record(new ToolCallStarted { StepId = implement.Id, Attempt = task.Attempt(implement), Tool = Rights.SearchTool, Select = [$"resuming a broken export, part {i}"] });
                    task.Record(new ToolCallFinished { StepId = implement.Id, Attempt = task.Attempt(implement), Call = call, ExitCode = 0, DurationMs = 900 });
                }
            };
            world.AddTask(repository, MockWorkflows.Reviewed, Want(n), script, 100, Minutes(ago))
                .Decide(true, "you", "", MockWorld.Start - Minutes(ago) + Minutes(20));
        }

        world.DeskSpends("demo", "model-cheap", 40_000, 8_000, Minutes(60));
        world.DeskSpends("ledger", "model-strong", 180_000, 20_000, Minutes(90));
        world.Limit("payments-reconciliation-service-and-provider-adapters", 2_000_000_000);
        world.DeskSpends("payments-reconciliation-service-and-provider-adapters", "model-strong", 1_234_567_890, 123_456_789, Minutes(40));
        world.AddUnchangedPass("demo", "test", "Demo.Tests.QueueTests.A_waiting_claim_is_granted_in_turn", Minutes(900));
        world.AddUnchangedPass("atlas", "test", "Demo.Tests.PageTests.The_page_is_drawn_again_when_the_feed_changes", Minutes(300));
    }

    private static void LongNames(MockWorld world)
    {
        const string Unbroken = "internal_tooling_for_the_release_engineering_group";
        const string Hyphened = "payments-reconciliation-service-and-provider-adapters";
        foreach (var repository in new[] { Hyphened, Unbroken })
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Idle.");
        }

        world.ShowsMachine = true;
        world.AddTask(Hyphened, MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        world.Play(world.AddTask(Unbroken, MockWorkflows.Light, Want(1), Scripts.Of(MockWorkflows.Light), 5, Minutes(2)), Minutes(10));
    }

    /// <summary>What a narrow window has least room for.</summary>
    private static void LongRecipient(MockWorld world)
    {
        LongNames(world);
        world.AddRepository("retired-experiments");
        world.Lose("retired-experiments");
        // The page names a step's agent by the step's id.
        const string Author = "implement-reconciliation-adapters-and-provider-contract-tests";
        var workflow = MockWorkflows.Reviewed with
        {
            Steps =
            [
                .. MockWorkflows.Reviewed.Steps.Select(s => s.Id == "implement" ? s with { Id = Author }
                    : s.Id == "review" ? s with { Verifies = [Author], Inputs = [Author] }
                    : s),
            ],
            Loops = [new Loop("check", Author, 2), new Loop("review", Author, 3)],
        };
        var task = world.AddTask("payments-reconciliation-service-and-provider-adapters", workflow, Want(2), Scripts.Of(workflow), 2, Minutes(2));
        world.Play(task);
        world.MayTalkTo(world.StepNode(task, Author));
    }

    /// <summary>A scene has a task; this one is kept apart so that the list of plans holds plans only.</summary>
    private static void TaskElsewhere(MockWorld world)
    {
        world.AddRepository("atlas");
        world.AddDesk("atlas", "Idle.");
        world.Play(world.AddTask("atlas", MockWorkflows.Light, Want(0), Scripts.Of(MockWorkflows.Light), 5, Minutes(2)), Minutes(10));
    }

    private static void PlanGroups(MockWorld world)
    {
        const string Exports = "An export that breaks part way is taken up from the last row it wrote, ";
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");

        world.AddPlan("demo", Exports + "for reports", finished: true, budget: null,
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done));
        world.AddPlan("demo", "Old logs are removed", finished: false, budget: null,
            Step("a", "**Logs are dated.** A log carries the day it was made.", PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Declined = true, Runs = false });
        world.AddPlan("demo", Exports + "for invoices", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running));
        world.AddPlan("demo", Exports + "for statements", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running));
        world.AddPlan("demo", Exports + "for the yearly archive", finished: false, budget: (1_200, 20_000),
            Step("a", "**The landing.** The record lands.", PlanStepState.AtGate, gate: true));
        TaskElsewhere(world);
    }

    private static void PlanStates(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");

        // Its script ends before its gate, so that the plan stays running.
        var busy = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed)[..6], 2, Minutes(2));
        busy.OfPlan = "DEM-PL-1";
        world.AddPlan("demo", "Exports are taken up where they broke", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running, false, busy));
        world.AddPlan("demo", "Webhooks are kept", finished: false, budget: (300, 20_000),
            Step("a", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Waiting) with { Next = "No free place" });
        world.Doing(new(PlanDoingKind.Waiting, "Waiting for a free place") { State = "No free place", Cause = WaitCause.FreePlace, Next = [new("a", "Webhooks are retried")] });
        world.AddPlan("demo", "Old reports are cleared away", finished: false, budget: (900, 20_000),
            Step("a", "**Reports are dated.** A report carries the day it was made.", PlanStepState.Waiting));
        world.AddPlan("demo", "Old logs are removed", finished: false, budget: (500, 20_000),
            Step("a", "**The landing.** The removal lands.", PlanStepState.AtGate, gate: true));
        world.Pause("demo", PauseNode.Plan("DEM-PL-3"));
        world.Play(busy);
    }

    private static void Paused(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");

        var running = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        var held = world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(20));
        var gated = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        var stopped = world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(25));
        running.OfPlan = held.OfPlan = gated.OfPlan = stopped.OfPlan = "DEM-PL-1";
        // The one still driven has not reached the step it stops before; the others have, and nothing drives them.
        held.Driven = stopped.Driven = false;
        world.AddPlan("demo", "Exports are taken up where they broke", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running, false, running, held, gated),
            Step("b", "**Uploads show progress.** The page shows how far an upload got.", PlanStepState.Running, false, stopped));
        // A check under way, which the column of a held plan says, and a step ready, which it does not say is next.
        world.Doing(new(PlanDoingKind.Checking, "Checking after main moved")
        {
            State = "Checking",
            Check = "build",
            Next = [new("c", "Downloads are taken up again.")],
        });
        world.AddPlan("demo", "Old reports are cleared away", finished: false, budget: (1_200, 20_000),
            Step("a", "**Reports are dated.** A report carries the day it was made.", PlanStepState.Waiting));
        world.Pause("demo", PauseNode.Plan("DEM-PL-1"));
        world.Pause("demo", PauseNode.Owner("DEM-PL-2"));
    }

    private static void FinishedPlans(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");
        foreach (var title in new[] { "The importer reads dates", "Webhooks are retried", "The report has a totals row" })
        {
            world.AddPlan("demo", title, finished: true, budget: null,
                Step("a", "**Built.** It is built and tested.", PlanStepState.Done));
        }

        TaskElsewhere(world);
    }

    private static void LongHistory(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");
        for (var n = 1; n < 30; n++)
        {
            world.AddPlan("demo", $"{Want(n)}, round {n}", finished: true, budget: null,
                Step("a", "**Built.** It is built and tested.", PlanStepState.Done));
        }

        world.AddPlan("demo", "The export may be resumed", finished: true, budget: null,
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)));
        TaskElsewhere(world);
    }

    private static void BusyDesk(MockWorld world)
    {
        static PlanStepView[] Two(PlanStepState first, PlanStepState landing) =>
        [
            Step("a", "**Exports record progress.** An export records how far it got.", first),
            Step("b", "**The landing.** The record lands.", landing, gate: true) with { After = ["a"] },
        ];

        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching the exports.", NodeState.AwaitingHuman);
        world.Offer(
            desk,
            "Desk",
            "Where should the new report be written?",
            [
                new("docs", "docs/reports", "It is found with the other reports", "A move"),
                new("out", "out/", "It is kept out of the repository", "A move and a change to the ignore list"),
            ],
            "docs",
            "Every report so far lives there.",
            "A report in the wrong place is lost to the one who looks for it.",
            proceedsMeanwhile: false);

        world.AddPlan("demo", "Report clearing", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Running, PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Heading = "Reports are kept for a week and cleared away each night, and the clearing is logged" });
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: null, Two(PlanStepState.Waiting, PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Icon = "🔁", Runs = false, Unapproved = true, Budget = 20_000, Territory = ["src/**"] });
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Done, PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Change = new PlanChangeView(1, "One step more is needed.", ["Step c is added: the list is sorted."]) { Put = MockWorld.Start } });
        world.MayTalkTo(WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 3)));
        world.AddPlan("demo", "Webhooks are retried", finished: true, budget: null, Two(PlanStepState.Done, PlanStepState.Done));

        // One task at its gate, and one under way.
        world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));

        world.Note("demo",
        [
            .. Enumerable.Range(1, 10).Select(n => new Salon.UI.DeskNoteEntry(
                $"N{n}",
                n <= 3 ? "rules" : n <= 9 ? "incidents" : "facts",
                $"A check of the exporter failed while the machine was busy and passed when it ran again unchanged. Before asking for more budget, read the check's output and see whether the same test has passed unchanged before ({n}).",
                MockWorld.Start - TimeSpan.FromDays(13 - n))),
            new Salon.UI.DeskNoteEntry("N11", "facts", "Reports are written to docs/reports.", MockWorld.Start - TimeSpan.FromDays(1)),
            new Salon.UI.DeskNoteEntry(
                "N12",
                "facts",
                "# A check of the exporter failed\n\nBefore asking for more budget:\n\n- read the check's output\n- see whether the *same* test has passed unchanged before\n\nA `<b>` in a note stays text.",
                MockWorld.Start - TimeSpan.FromHours(5)),
        ]);
        foreach (var n in Enumerable.Range(1, 30))
        {
            world.Commit("demo", $"[DEM-PL-1 tick] step a, part {n} of the record of progress", "Robin Vale", "DEM-PL-1");
        }
    }

    /// <summary>Two Specialists in the Desk: Exports, busy and with a question for the Desk, and Reports, with only a sample to look at.</summary>
    private static void Specialists(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching the exports.");
        world.AddBoard("demo", "Board");
        var resumable = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        var retry = world.AddTask("demo", MockWorkflows.Reviewed, Want(10), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        world.Play(retry);
        var neither = world.AddTask("demo", MockWorkflows.Reviewed, Want(5), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(50));

        SpecialistTaskLink Link(MockTask task, int n) => new(WorldView.TaskNodeId("demo", task.TaskId), Named[Want(n)].Name);
        // A waited task is named by its address too, as the host names it.
        SpecialistTaskLink Waited(MockTask task, int n) =>
            Link(task, n) with { Label = $"{task.Shortcode} {Named[Want(n)].Name}", Address = task.Shortcode, Name = Named[Want(n)].Name };
        var exports = new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Icon = "📤",
            Goal = "Exports finish, and one that breaks is taken up where it stopped.",
            Progress = "Resuming works for invoices. Statements and the yearly archive are left.",
            Plans = ["DEM-PL-1-exports-resume"],
            Notes =
            [
                new("facts", "The invoice export writes a row count every thousand rows.", MockWorld.Start - TimeSpan.FromDays(3)),
                new("rules", "Ask the Desk before changing the export's file format.", MockWorld.Start - TimeSpan.FromDays(1)),
                new("facts",
                    "The yearly archive is written month by month, and each month is a part of its own.\n\n" +
                    "A part is either whole or written again, so resuming the archive needs the record to name the last month that was " +
                    "finished, not the last row. A row count alone would leave half a month in the file.",
                    MockWorld.Start - TimeSpan.FromHours(5)),
            ],
            Reasons =
            [
                "The task Resumable export is at its gate.",
                "The plan DEM-PL-1 has a step ready: src/Exports/**",
                "A commit changed src/Exports/Invoices.cs.",
                "A commit changed src/Exports/Statements.cs.",
                "The task Retry with a limit failed its check.",
                "The Desk sent it a message about the yearly archive.",
                "A commit changed src/Exports/Archive.cs.",
                "The plan DEM-PL-1 has a step ready: docs/exports.md",
            ],
            LastTurn = MockWorld.Start - TimeSpan.FromMinutes(12),
            Spend = new(180_000, 500_000, 420_000, 2_000_000),
            Sampling = new(new(MockWorld.Start - TimeSpan.FromDays(1), "DEM-TK-7", "Name the month each part of the archive holds", 8_400)),
            Questions = [new("gap:1", "Export file format", "The yearly archive may need a second file format. Should the Desk ask you?", MockWorld.Start - TimeSpan.FromMinutes(12))],
            Tasks = [Link(resumable, 2), Link(retry, 10)],
        };
        var reports = new SpecialistPicture("Reports", SpecialistPhase.Active)
        {
            Goal = "Reports carry a totals row and are written where they are found.",
            Progress = "Done: the totals row. Nothing is left to start.",
            Notes = [new("facts", "Reports are written to docs/reports.", MockWorld.Start - TimeSpan.FromDays(6))],
            Spend = new(12_000, 300_000, 420_000, 2_000_000),
            WaitsOn = [Waited(neither, 5)],
            Reasons = ["sample (DEM-TK-9)"],
            Sampling = new(new(MockWorld.Start - TimeSpan.FromMinutes(3), "DEM-TK-9", "Write the totals row under each report", Cost: null)),
        };
        var exportsNode = AddOperated(world, exports, held => held.Running = new SpecialistWork(false, [$"{resumable.TaskId} {Named[Want(2)].Name}"]));
        var reportsNode = AddOperated(world, reports);
        world.Say(exportsNode, "you", "How far is the yearly archive?", mine: true);
        world.Say(exportsNode, "Exports", "Invoices resume. I am waiting for the Desk to answer about the file format.");
        world.Say(reportsNode, "Reports", "Nothing is left for me to start. I will wake when a plan holds me or a sample is drawn.");
        world.Passed(desk, new PassedWidget("Exports", world.Clock, "Export file format",
            "The yearly archive may need a second file format. Should the Desk ask you?", PassedState.Waiting, PassedMatter.Gap));
    }

    /// <summary>
    /// A Desk's offers of the toolbar's buttons: a landing; one a choice holds off; a person's step to try, with its build; one
    /// that failed; and, ended, a landing another replaced.
    /// </summary>
    private static void Offers(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching the exports.");
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));

        static PlanStepView[] Gated() =>
        [
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done),
            Step("b", "**The landing.** The record lands.", PlanStepState.AtGate, gate: true) with { After = ["a"] },
        ];
        static PlanStepView[] Tried() =>
        [
            Step("a", "**Look at the page.** Open the exports page and resume a broken export. It goes on from its record.", PlanStepState.Waiting),
        ];
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: null, Gated());
        world.AddPlan("demo", "Reports are kept", finished: false, budget: null, Gated());
        world.AskingAtGate(new GateChoice("b", "How long is a record kept?",
        [
            new("a", true, "A week", "Older records are cleared each night", "A setting"),
            new("b", false, "For ever", "Nothing is cleared", "A clean-up to write"),
        ])
        {
            Text = "**How long is a record kept?**",
        });
        world.AddPlan("demo", "The page is looked over", finished: false, budget: null, Tried());
        world.LeftToYou("a");
        world.ShownAs(plan => plan with { Steps = [plan.Steps[0] with { Build = new BuildHolding("0a1b2c3", false) }] });
        world.AddPlan("demo", "The archive is read back", finished: false, budget: null, Tried());
        world.LeftToYou("a");
        var failure = new StepFailure("a", "The last month is missing from the archive.", "Robin Vale", "page", 3, MockWorld.Start - TimeSpan.FromHours(2));
        world.ShownAs(plan => plan with { Steps = [plan.Steps[0] with { Standing = failure, Failures = [failure] }] });
        world.AddPlan("demo", "The importer reads dates", finished: false, budget: null, Gated());

        static Address Plan(int number) => new("DEM", Addresses.Plan, number);
        void Offer(PassedOffer offer, string said, string line, string title = "") =>
            world.Offered(desk, world.Say(desk, "Desk", said), offer, title, line);

        world.Say(desk, "you", "What waits on me?", mine: true);
        Offer(new(Plan(5), "b", "1111aaaa2222"), "The importer's landing is ready.", "The dates are read in every format the old files use.");
        Offer(new(Plan(1), "b", "0a1b2c3d4e5f"), "The export record is ready to land.", "Its checks passed and no choice waits.", "Land the export record");
        Offer(new(Plan(2), "b", "0a1b2c3d4e5f"), "Reports asks something first.", "The landing waits on how long a record is kept.");
        Offer(new(Plan(3), "a", null), "The page is yours to look at.", "Resume a broken export on the page.");
        Offer(new(Plan(4), "a", null, 3), "The archive was tried once.", "It failed on the month boundary. Try it again, then complete it.");
    }

    /// <summary>
    /// The Desk's conversation with a passed matter in each standing: answered, with its reply; not answered, of a
    /// Specialist's own, of a task and of a plan's task; ended; being answered; and waiting for the Desk's turn.
    /// </summary>
    private static void PassedUp(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching the exports.");
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));

        string Pass(string from, string title, string line, PassedState state, PassedMatter matter, string? reason = null) =>
            world.Passed(desk, new PassedWidget(from, world.Clock, title, line, state, matter) { Reason = reason });

        world.Say(desk, "you", "Keep the exports moving, and tell me when one is stuck.", mine: true);
        world.Say(desk, "Desk", "I will. The Specialists pass up what they cannot settle themselves.");

        var answered = Pass("Exports", "Export file format",
            "The yearly archive may need a second file format. Should the Desk ask you?", PassedState.Answered, PassedMatter.Gap);
        world.Replied(desk, answered, world.Say(desk, "Desk",
            "Exports asks about the yearly archive. I would keep the one format for now: a second one is a new reader to keep. Say if you want it all the same."));
        world.Say(desk, "you", "Keep the one format.", mine: true);
        world.Say(desk, "Desk", "Kept. I have noted it for Exports.");

        Pass("Reports", "Where the totals go", "Reports wants a totals sheet, which its grant does not cover.",
            PassedState.Ended, PassedMatter.Task);
        Pass("Reports", "The report's folder", "Nothing under its grant may write docs/published.",
            PassedState.NotAnswered, PassedMatter.Gap, "The agent process exited before it answered.");
        Pass("Exports", "Archive check fails", "The archive check has failed twice on the month boundary.",
            PassedState.NotAnswered, PassedMatter.Task, "The agent process exited before it answered.");
        Pass("Exports", "Statement export over budget", "The statement export used its budget with one month left to write.",
            PassedState.NotAnswered, PassedMatter.Plan, "The agent process exited before it answered.");
        world.Say(desk, "you", "Anything else from the Specialists?", mine: true);
        Pass("Exports", "A second reader", "The importer reads only the first sheet, and it is not Exports' code.",
            PassedState.BeingAnswered, PassedMatter.Gap);
        Pass("Reports", "Old reports", "Reports older than a year are still listed. Should they be archived?",
            PassedState.Waiting, PassedMatter.Gap);
    }

    private static void Senders(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        world.Say(desk, "you", "Is the yearly export ready to try?", mine: true);
        world.Say(desk, "Desk", "Not yet. Its task is at the gate, and I will tell you when it lands.");
        world.Say(desk, "salon", "The person approved the gate of task DEM-TK-3.", voice: MessageVoice.Salon);
        world.Say(desk, "salon",
            "Task DEM-TK-3 merged at 3b9c41d0e7a2.\n\n- Each batch is recorded as it is written, so a broken export resumes where it stopped.\n- The totals row is written last.\n- The tests of the export pass, and the branch check passed on its second run.\n\nNothing waits on it.",
            voice: MessageVoice.Salon);
        world.Say(desk, "you",
            "Good. Before I try it: what happens if the store cuts the upload off half way? Last time I had to delete the half-written file by hand before it would start again, and I would rather not do that on a Friday afternoon.",
            mine: true);
        world.Say(desk, "Desk",
            "It resumes after the last batch that was written whole, and writes the half-written batch again.\n\nYou no longer delete anything by hand: the export reads its own record first, and starts from the beginning only where that record is gone.");
        var held = world.Say(desk, "salon",
            "The check of main failed after DEM-TK-4 landed.\n\n`ExportTests.A_broken_export_resumes` timed out after 30 seconds, on the second run as well, so no further task lands until it passes. The log of the run is kept with the task, and the Desk or the user says what to do.",
            voice: MessageVoice.Salon);
        world.Propose(desk, "Desk", "Give the export's test longer to run", "SAL-PR-1", ProposalState.Open, row: held);

        world.AddPlan("demo", "Exports can be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Record each batch.** The export records the last batch it wrote.", PlanStepState.Done),
            Step("b", "**Resume from the record.** A broken export starts after that batch.", PlanStepState.Running));
        var owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));
        world.MayTalkTo(owner);
        const string ownerFrom = "Owner of DEM-PL-1";
        world.Say(owner, "you", "Is step b still on course?", mine: true);
        world.Say(owner, ownerFrom, "Yes. Its task is under way and has used about half of its estimate.");
        var request = new PlanRequest(1, "Exports",
            "Step b resumes after the last batch written, but a correction made to an earlier batch while the export was stopped is then lost.\n\nPlease add a step, or widen step b, so that a resumed export reads the invoices as they stood when it began.");
        world.Say(owner, "Exports", PlanRequests.Said("DEM-PL-1", request), voice: MessageVoice.OtherAgent);
        world.Say(owner, ownerFrom, "I will put that to you as a change to step b.");
        world.Say(owner, "salon", "Step a of this plan is done.", voice: MessageVoice.Salon);
    }

    /// <summary>
    /// Actions drawn inside their messages: the conversations of the Desk, of the owner of DEM-PL-2 and of a Specialist, where
    /// every action and draft names a message of its conversation or says what it belongs to. DEM-PL-2 waits at a gate that asks three choices, the last of ticks, recorded before what its owner has said. The Desk
    /// has no escalations, which would add actions with neither.
    /// </summary>
    private static void Actions(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));

        // A long run of old messages, with an open question tied to an early one.
        string[] asked = ["Where is the export's record kept?", "Did the totals row land?", "Which tasks are waiting on me?", "Is the webhook retry safe to merge?", "What did the last gate say?"];
        string[] told =
        [
            "The record is kept beside the export, in a file of its own.",
            "The totals row landed with DEM-TK-3.",
            "Two tasks wait at a gate, and one plan waits on a landing.",
            "It is, once the retry has a limit.",
            "It passed, with one note on the report's wording.",
        ];
        string early = "";
        for (var i = 0; i < 14; i++)
        {
            world.Say(desk, "you", asked[i % asked.Length], mine: true);
            var said = world.Say(desk, "Desk", told[i % told.Length]);
            if (i == 1)
            {
                early = said;
            }
        }

        world.Ask(desk, "Desk", "Should the record survive a change of checkout?", "The export writes it beside the work, and a new checkout starts without it.", "DEM-TK-3", row: early);

        // A message with three actions that stack.
        var stack = world.Say(desk, "Desk", "Three things wait on you for the export.", prompt: "Waiting at a gate of DEM-PL-2");
        world.Propose(desk, "Desk", "Resume a broken export", "SAL-PR-1", ProposalState.Open, row: stack);
        world.Offer(desk, "Desk", "An invoice changed while the export was stopped. Which version goes in the file?",
            [
                new("record", "Keep the original figures",
                    "Resume after the last complete batch. Read the remaining invoices as they stood when the export began, even if someone has corrected them since.",
                    "Run a fresh export to include the corrections."),
                new("again", "Include the corrections",
                    "Start again with the latest figures. A correction could be in the first batch, so even a retry at 99% has to rewrite the whole file.",
                    "Rebuild the file from invoice history using the original cut-off time."),
            ],
            "record", "Billing already keeps every invoice revision. We can save the cut-off time alongside the last completed batch and use it on every retry.",
            "If we mix old and new figures, the archive may never match a total Billing reported.", proceedsMeanwhile: true, row: stack);
        world.Ask(desk, "Desk", "May the batch size be raised to a thousand rows?", "Five hundred is slow on the yearly archive.", "DEM-TK-4", row: stack);

        // A message taller than the list, with two actions.
        var longer = world.Say(desk, "Desk", string.Join("\n\n", Enumerable.Range(1, 12).Select(n => $"Part {n} of the account of the export: it reads the record, checks each batch against the totals, and writes the result beside the work, where the next run finds it.")), prompt: "Waiting at a gate of DEM-PL-2");
        world.Ask(desk, "Desk", "Should the account be kept with the export?", "It is long and few read it.", "DEM-TK-5", row: longer);
        world.Ask(desk, "Desk", "May the account be cut to its first part?", "The rest repeats the first.", "DEM-TK-6", row: longer);

        // A one-line message with a tall action.
        world.Say(desk, "you", "What do you make of the archive?", mine: true);
        var tall = world.Say(desk, "Desk", "The archive needs a choice.", prompt: "Escalated by SAL-TK-745");
        world.Offer(desk, "Desk", "How should the yearly archive be written, given that it may reach several gigabytes?",
            [
                new("split", "Split it into one file for each month and write an index file beside them", "Each month can be resumed on its own and a reader opens only the month it wants, but a tool that expects one file must read the index first", "Rewriting every archive already written, which takes a night"),
                new("single", "Keep one file for the year and stream it to the store as it is written", "A reader gets the whole year from one place, but a failure near the end costs the whole run", "Splitting it later, which means a migration"),
                new("both", "Write one file and the months beside it", "Both readers are served and the store holds twice as much", "Dropping one of the two, which is a deletion only"),
            ],
            "split",
            "The archive has grown past what one upload will hold in a single attempt. The store refuses an upload over five gigabytes, and the invoices of last year came to four. A larger customer would pass the limit in the first quarter. The monthly files also match how finance asks for the figures, and an export that stops can then take up at the month it reached, not at the start of the year.",
            "A customer finds the limit before we do.", proceedsMeanwhile: false, row: tall);

        // An action no message prompted.
        world.Offer(desk, "DEM-PL-2", "How should gate b treat the old report writer?",
            [
                new("remove", "Remove it", "The new writer is the only one", "Restoring it from history"),
                new("keep", "Keep it for a release", "Both writers run", "Removing it later"),
            ],
            "remove", "Two writers write the same file.", "A report is written twice.", proceedsMeanwhile: false, belongs: "Gate b of DEM-PL-2");

        // Answered and ended actions, each inside its message.
        var forked = world.Say(desk, "Desk", "The webhook retry has two ways to go.", prompt: "About DEM-TK-5");
        var fork = world.Offer(desk, "Desk", "How many times is a webhook retried?",
            [
                new("three", "Three times", "A failed webhook is tried three times", "A one-line change"),
                new("forever", "Until it works", "A failed webhook is retried without end", "A one-line change"),
            ],
            "three", "A limit stops a dead address being called for ever.", "A queue fills.", proceedsMeanwhile: true, row: forked);
        world.Take(desk, fork, "three", "you");

        var settled = world.Say(desk, "Desk", "I asked about the report's wording.");
        var question = world.Ask(desk, "Desk", "Is the report's heading to be kept?", "The manual quotes it.", "DEM-TK-6", row: settled);
        world.Reply(desk, question, "you", "Keep it.", mine: true);
        world.Settle(desk, question);

        var approved = world.Say(desk, "Desk", "I proposed a task for the totals.", prompt: "Escalated by SAL-TK-745");
        world.Propose(desk, "Desk", "Add a totals row", "SAL-PR-2", ProposalState.Approved, row: approved);

        var queued = world.Say(desk, "Desk", "I queued the retry of a broken upload behind the export.");
        world.Propose(desk, "Desk", "Retry an upload the store refused", "SAL-PR-4", ProposalState.Waiting, waits: ["SAL-PR-1"], row: queued);

        var passed = world.Say(desk, "Desk", "I passed a matter to the Exports Specialist.");
        world.Raise(desk, "Desk", "passed to a Specialist",
        [
            new("To", "Exports"),
            new("Matter", "The archive's file format"),
        ], row: passed);

        var drafted = world.Say(desk, "Desk", "I drafted a note for the owner of DEM-PL-2.");
        world.Draft(desk, new DraftItem("d1", "demo", "main", DraftActs.Message, "the owner of DEM-PL-2",
            "Gate b needs one thing from you before it can pass.\nPlease say whether the old report writer may go.", MockWorld.Start, DraftState.Open) { Row = drafted });

        // A proposal whose own workflow holds rights to the web.
        var researched = world.Say(desk, "Desk", "I put a workflow together for the export of a large year.");
        world.Propose(desk, "Desk", "Resume an export the store cut off", "SAL-PR-3", ProposalState.Open, row: researched,
            assembled: MockWorkflows.ResearchAssembled, why: "The store's limit is written only in its pages on the web.");

        // The owner of the second plan.
        var steps = new[]
        {
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done),
            Step("b", "**The landing.** The list lands.", PlanStepState.Waiting, gate: true),
        };
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000), steps);
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            steps[0],
            steps[1] with { State = PlanStepState.AtGate });
        world.AskingAtGate(
            new GateChoice("c", "How many exports does the page list?",
            [
                new("a", true, "The last fifty", "Older exports are found by search", "A setting"),
                new("b", false, "All of them", "The page slows as they grow", "Paging to write"),
            ])
            {
                Text = "**How many exports does the page list?**",
                Why = "Few look past the last week.",
            },
            new GateChoice("d", "Who sees another's export?",
            [
                new("a", false, "Its starter only", "Others ask for the file", "A check to remove"),
                new("b", false, "Anyone", "A list shows what everyone exported", "A check to add, and a migration"),
            ])
            {
                Text = "**Who sees another's export?**",
            },
            new GateChoice("e", "Which of these are done by this plan?", [])
            {
                Text = "**Which of these are done by this plan?**",
                Does = ["Does: DEM-PL-2a, DEM-PL-2b"],
                Ticks =
                [
                    new("a", new(new("DEM", "PL", 2), "a"), null, null) { Line = "- [ ] [[a]] **Exports are listed.** The page lists each export." },
                    new("b", null, "R1", "docs/export.md") { Line = "- [ ] R1. A person finds an export they started." },
                ],
            });
        world.ShownAs(plan => plan with { Landing = plan.Landing! with { QuotedAt = MockWorld.Start.AddMinutes(-10) } });
        var owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 2));
        world.MayTalkTo(owner);
        var ownerFrom = "Owner of DEM-PL-2";
        world.Say(owner, "you", "Where is step a?", mine: true);
        var ownerFirst = world.Say(owner, ownerFrom, "Step a is done and merged.", prompt: "About DEM-TK-8");
        world.Ask(owner, ownerFrom, "Should the list show exports that failed?", "The step does not say.", "b", row: ownerFirst);
        var ownerSecond = world.Say(owner, ownerFrom, "The page's width was settled before.");
        var sorted = world.Ask(owner, ownerFrom, "Is the list to be sorted by date?", "The designs differ.", "a", row: ownerSecond);
        world.Reply(owner, sorted, "you", "Yes, newest first.", mine: true);
        world.Settle(owner, sorted);

        // A Specialist.
        var specialist = world.AddSpecialist("demo", new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Goal = "Exports finish, and one that breaks is taken up where it stopped.",
            Progress = "Resuming works for invoices. Statements are left.",
        });
        world.Say(specialist, "you", "How far are the statements?", mine: true);
        var specialistFirst = world.Say(specialist, "Exports", "Invoices resume. Statements are not begun.", prompt: "About DEM-TK-2");
        world.Offer(specialist, "Exports", "Which format do statements take?",
            [
                new("csv", "Comma-separated", "Statements read as invoices do", "A rewrite"),
                new("json", "JSON lines", "Statements keep their nesting", "A rewrite"),
            ],
            "csv", "Invoices are already read that way.", "A format change later breaks readers.", proceedsMeanwhile: true, row: specialistFirst);
        var specialistSecond = world.Say(specialist, "Exports", "The record format is settled.");
        var done = world.Offer(specialist, "Exports", "Is the record kept in the export's folder?",
            [new("yes", "Yes", "It sits beside the export", "A move")], "yes", "It is found there.", "A lost record.", proceedsMeanwhile: true, row: specialistSecond);
        world.Take(specialist, done, "yes", "you");
    }

    /// <summary>
    /// The Desk's conversation after a hand-over, that of the owner of DEM-PL-1 after one that failed, that of the owner of
    /// DEM-PL-2 with one under way and a Specialist's with one that waits.
    /// </summary>
    private static void Handovers(MockWorld world)
    {
        world.AddRepository("demo");
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        world.Say(desk, "you", "What is left of the export?", mine: true);
        world.Say(desk, "Desk", "The resume of a broken upload. Its task waits to be proposed.");
        world.ShowHandover(desk, "Desk", HandoverState.Done, note: """
            ## Where things stand

            - The totals row landed with DEM-TK-3.
            - The resume of a broken upload is still to be proposed.

            ## What you asked me to keep

            The export's record stays beside the work.
            """);
        world.Say(desk, "Desk", "I have written the note. It keeps that the export's record stays beside the work.");
        world.Say(desk, "you", "What comes next?", mine: true);
        world.Say(desk, "Desk", "The resume of a broken upload. I will propose it now.");

        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done),
            Step("b", "**The landing.** The list lands.", PlanStepState.Waiting, gate: true));
        var owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));
        world.MayTalkTo(owner);
        world.Say(owner, "you", "Where is step a?", mine: true);
        world.Say(owner, "Owner of DEM-PL-1", "Step a is done and merged.");
        world.ShowHandover(owner, "Owner of DEM-PL-1", HandoverState.Failed, reason: "The agent wrote no note.");

        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            Step("a", "**The page lists exports.** Newest first.", PlanStepState.Waiting));
        var other = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 2));
        world.MayTalkTo(other);
        world.Say(other, "you", "How many exports does the page list?", mine: true);
        world.Say(other, "Owner of DEM-PL-2", "The last fifty.");
        world.ShowHandover(other, "Owner of DEM-PL-2", HandoverState.UnderWay);
        world.BeginTurn(other);

        var specialist = world.AddSpecialist("demo", new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Goal = "Exports finish, and one that breaks is taken up where it stopped.",
        });
        world.Say(specialist, "you", "How far are the statements?", mine: true);
        world.Say(specialist, "Exports", "Invoices resume. Statements are not begun.");
        world.ShowHandover(specialist, "Exports", HandoverState.Waiting);
    }

    /// <summary>
    /// A Desk conversation of 900 rows, for a fault of the page that only a long one shows: messages of mixed height, with calls
    /// and ended drafts here and there, and actions in the rows drawn about 20th, about 450th and among the last 10.
    /// </summary>
    private static void LongConversation(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Waiting),
            Step("b", "**Gate: resumed exports.** The person tries a resumed export.", PlanStepState.Waiting, gate: true));

        string[] asked =
        [
            "Where is the export's record kept?",
            "Go on.",
            "Did the totals row land? I would like to know before the next gate is put to me.",
            "Which tasks are waiting on me?",
            "Is the webhook retry safe to merge, or should it wait until a limit is set on how many times it tries? The last one ran all night.",
        ];
        string[] told =
        [
            "The record is kept beside the export, in a file of its own.",
            "It did.",
            "Two tasks wait at a gate, and one plan waits on a landing. Neither task holds the other up, so they may be taken in either order.",
            "It is, once the retry has a limit.",
            "It passed, with one note on the report's wording: the heading says totals where the manual says sums, and the manual is what people read first.",
            "I will look.",
            "The check failed on a test that has passed unchanged before.",
        ];

        // The oldest first, and drawn newest first. A turn of the loop makes one row and each of the three places two more: 900.
        int[] places = [3, 447, 875];
        string[] matters = ["the yearly export", "the statement export", "the invoice export"];
        for (var i = 0; i < 894; i++)
        {
            if (Array.IndexOf(places, i) is var place and >= 0)
            {
                ActionsAt(world, desk, place, matters[place]);
            }

            if (i % 31 == 13)
            {
                world.Raise(desk, "Desk", "passed to a Specialist",
                [
                    new("To", "Exports"),
                    new("Matter", told[i % told.Length]),
                ], belongs: $"DEM-TK-{3 + (i % 5)}");
            }
            else if (i % 3 == 0)
            {
                world.Say(desk, "you", asked[i % asked.Length], mine: true);
            }
            else
            {
                var said = world.Say(desk, "Desk", i % 4 == 1
                    ? string.Join("\n\n", Enumerable.Range(1, 2 + (i % 7)).Select(n => $"Part {n} of the account, on DEM-TK-1 for `DEM-PL-1a`. {told[(i + n) % told.Length]} {told[(i + (3 * n)) % told.Length]}"))
                    : $"{told[i % told.Length]} See PL-1b.");
                if (i % 47 == 4)
                {
                    world.Draft(desk, new DraftItem($"d{i}", "demo", "main", DraftActs.Message, "the owner of DEM-PL-2",
                        "Please say whether the old report writer may go.", MockWorld.Start, i % 2 == 0 ? DraftState.Sent : DraftState.Dismissed) { Row = said });
                }
            }
        }
    }

    /// <summary>
    /// Two rows of <see cref="LongConversation"/>: a message with an open question, fork and proposal stacked inside it, and one
    /// with an ended one of each.
    /// </summary>
    private static void ActionsAt(MockWorld world, string desk, int place, string matter)
    {
        var open = world.Say(desk, "Desk", $"Three things wait on you for {matter}.", prompt: "Waiting at a gate of DEM-PL-2");
        world.Ask(desk, "Desk", $"May the batch size be raised to a thousand rows for {matter}?", "Five hundred is slow.", "DEM-TK-4", row: open);
        world.Offer(desk, "Desk", $"How should {matter} resume?",
            [
                new("record", "From the record", "It reads where it stopped", "A retry"),
                new("again", "From the start", "It begins again", "A retry"),
            ],
            "record", "The record exists for this.", "A long run is lost.", proceedsMeanwhile: true, row: open);
        world.Propose(desk, "Desk", $"Resume {matter} where it stopped", $"SAL-PR-{(2 * place) + 1}", ProposalState.Open, row: open);

        var ended = world.Say(desk, "Desk", $"Three things about {matter} are settled.", prompt: "About DEM-TK-5");
        var fork = world.Offer(desk, "Desk", $"How many times is {matter} retried?",
            [
                new("three", "Three times", "A failed run is tried three times", "A one-line change"),
                new("forever", "Until it works", "A failed run is retried without end", "A one-line change"),
            ],
            "three", "A limit stops a lost cause.", "A queue fills.", proceedsMeanwhile: true, row: ended);
        world.Take(desk, fork, "three", "you");
        var question = world.Ask(desk, "Desk", $"Is the heading of {matter} to be kept?", "The manual quotes it.", "DEM-TK-6", row: ended);
        world.Reply(desk, question, "you", "Keep it.", mine: true);
        world.Settle(desk, question);
        world.Propose(desk, "Desk", $"Add a totals row to {matter}", $"SAL-PR-{(2 * place) + 2}", ProposalState.Approved, row: ended);
    }

    /// <summary>The Desk's drafts: one open of each act, one replaced, a send back and a message ended with their subjects moved on, one withdrawn, and a fork whose option carries one.</summary>
    private static void DeskDrafts(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Idle.");
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        world.Say(desk, "you", "Draft the notes for the things that wait on me.", mine: true);
        world.Say(desk, "Desk", "Here are the drafts. Edit any of them and send it from its item.");

        DraftItem Item(string id, string act, string target, string text, DraftState state = DraftState.Open) =>
            new(id, "demo", "main", act, target, text, MockWorld.Start, state);

        world.Draft(desk, Item("d1", DraftActs.SendBack, "DEM-TK-3 at gate review",
            "The change reads well, but the record is written after the batch, not before it.\nMove the write above the loop.\nAdd a test that stops an export part way and resumes it.\nLeave the report's wording as it is."));
        world.Draft(desk, Item("d2", DraftActs.Retry, "DEM-TK-4, step implement",
            "The attempt stopped at its time limit with the export half written.\nStart from the record it left, do not begin again.\nKeep each batch under 500 rows.\nSay in your report what you did not check."));
        world.Draft(desk, Item("d3", DraftActs.SendBackLanding, "DEM-PL-2, landing at gate b",
            "The landing leaves the old report writer in place beside the new one.\nRemove the old writer and its tests.\nThe manual still says the record is written at the end; correct it.\nThen ask for the landing again."));
        world.Draft(desk, Item("d4", DraftActs.Message, "the owner of DEM-PL-2",
            "Gate b needs one thing from you before it can pass.\nPlease say whether the record is meant to survive a change of checkout.\nThe answer decides whether step c is needed at all."));
        world.Draft(desk, Item("d5", DraftActs.Message, "the Specialist Exports",
            "Invoices resume now.\nStatements are next; take the same record format.\nThe yearly archive can wait until the statements are done."));
        world.Draft(desk, Item("d6", DraftActs.SendBack, "DEM-TK-5 at gate review",
            "This note was edited by the Desk after you asked for a shorter one.\nSend back only the missing test.", DraftState.Replaced));
        world.Draft(desk, Item("d7", DraftActs.Retry, "DEM-TK-6, step implement",
            "The task was retried from the toolbar before this note was used.\nIt is kept so that you can copy it.", DraftState.Moved));
        world.Draft(desk, Item("d9", DraftActs.Message, "the owner of DEM-PL-3",
            "Which check fails at gate a?\nThe owner named the cause since, so there is nothing left to ask.", DraftState.Moved));
        world.Draft(desk, Item("d10", DraftActs.Message, "the owner of DEM-PL-4",
            "Please hold step b until the record format is agreed.\nThe Desk took this back.", DraftState.Withdrawn) with { Why = "The format was agreed with the owner of the plan this morning, so step b need not be held for it any longer." });
        world.Draft(desk, Item("d11", DraftActs.Retry, "DEM-TK-8",
            "The store refused the last batch.\nRetry it once the store is back.", DraftState.Withdrawn) with { BySalon = true, Why = "The task has merged." });

        world.HoldDraft(Item("d8", DraftActs.SendBack, "DEM-TK-7 at gate review",
            "The checks pass, but the export still starts again after a restart.\nResume from the record.\nAdd a test of the restart."));
        world.Offer(
            desk,
            "Desk",
            "How should DEM-TK-7 go on?",
            [
                new("back", "Send it back", "The task tries again with a note", "A retry") { DraftId = "d8" },
                new("merge", "Merge it as it is", "The restart is left unresolved", "A revert"),
            ],
            "back",
            "A restart is the case the task was made for.",
            "A merged fault is found by a customer.",
            proceedsMeanwhile: false);
        var overtaken = world.Offer(
            desk,
            "Desk",
            "Should the old report writer go with this landing?",
            [
                new("go", "Remove it now", "One writer is left", "A revert"),
                new("stay", "Keep it", "Both writers are kept up", "A later task"),
            ],
            "go",
            "Nothing calls it since the new one landed.",
            "Two writers drift apart.",
            proceedsMeanwhile: true);
        world.Withdraw(desk, overtaken, "Withdrawn by the Desk: DEM-PL-2 has landed and removed the old writer, so there is nothing left to choose.");
    }

    /// <summary>One Specialist that has put an open question and an open fork, each citing sources, in its conversation.</summary>
    private static void SpecialistAsks(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");
        var node = AddOperated(world, new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Goal = "Exports finish, and one that breaks is taken up where it stopped.",
            Progress = "Resuming works for invoices. Statements and the yearly archive are left.",
            LastTurn = MockWorld.Start - TimeSpan.FromMinutes(12),
            Spend = new(180_000, 500_000, 420_000, 2_000_000),
        });
        world.Say(node, "Exports", "Invoices resume. Two matters wait on you before I go on with the yearly archive.");
        var question = world.Ask(
            node,
            "Exports",
            "Which day of the month does the yearly archive close?",
            "The archive is built from the monthly exports, and the last month is not known until it closes.",
            "The archive's schedule.");
        world.Sources(node, question, "docs/salon/design.md", "src/Exports/Archive.cs:40");
        var fork = world.Offer(
            node,
            "Exports",
            "How should a broken export be resumed?",
            [
                new("row", "From the last row written", "Fast, and trusts the row count", "A rewrite of the resume code"),
                new("file", "From the last whole file", "Slower, and never trusts a half-written file", "A change to one setting"),
            ],
            "file",
            "A half-written file has lost data before.",
            "A wrong resume is a wrong invoice.",
            proceedsMeanwhile: false);
        world.Sources(node, fork, "docs/salon/manual/exports.md");
        // A task under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    private static void ForksSetAside(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Idle.");
        world.Say(desk, "Desk", "These are the matters I put to you about the export.");
        string Question(string asked) => world.Ask(desk, "Desk", asked, "The export is written again each night.", "");
        string Fork(string asked) => world.Offer(
            desk,
            "Desk",
            asked,
            [
                new("row", "From the last row written", "Fast, and trusts the row count", "A rewrite of the resume code"),
                new("file", "From the last whole file", "Slower, and never trusts a half-written file", "A change to one setting"),
            ],
            "file",
            "A half-written file has lost data before.",
            "A wrong resume is a wrong invoice.",
            proceedsMeanwhile: false);
        void Dismissed(string item, string? why)
        {
            var said = why is null ? "Dismissed by you" : $"Dismissed by you: {why}";
            world.Redraw(desk, item, widget => widget switch
            {
                AskWidget ask => ask with { State = AskState.Withdrawn, Dismissed = true, Withdrawal = said },
                ChooseWidget choose => choose with { State = ChooseState.Withdrawn, Dismissed = true, Withdrawal = said },
                _ => widget,
            });
        }
        void Held(string item, ForkHolding holding) => world.Redraw(desk, item, widget => widget switch
        {
            AskWidget ask => ask with { State = AskState.Answered, Holding = holding },
            ChooseWidget choose => choose with { State = ChooseState.Chosen, Taken = "file", TakenBy = "you", Holding = holding },
            _ => widget,
        });

        Dismissed(Question("Which day does the yearly archive close?"), null);
        Dismissed(Question("Should the archive be signed?"), "The bank no longer asks for it.");
        Dismissed(Fork("Which format should the archive have?"), null);
        Dismissed(Fork("Where should the archive be kept?"), "Nothing is archived this year.");
        Held(Fork("How should a broken export be resumed?"), new("answered; the agent has still to act on the answer", false));
        Held(Question("Who is told when an export fails?"), new("answered; the agent has still to act on the answer, and no turn is coming: its turn failed", true));
        var blocking = Fork("How should a late export be named?");
        world.Redraw(desk, blocking, widget => widget is ChooseWidget choose ? choose with { Blocks = "The release of the yearly archive." } : widget);
        // A task under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>Migration, whose first turn failed on a fault of the server's launch, and Reports, which has no failure to retry.</summary>
    private static void SpecialistFailed(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");
        AddOperated(world, new SpecialistPicture("Migration", SpecialistPhase.Active)
        {
            Goal = "The old importer's data is moved to the new tables.",
            Progress = "Nothing is moved yet.",
            Problem = SpecialistTurnLine.Reason("The Specialist's turn could not be given: salon refused the command.\nsalon validate <workflow>\nsalon task <workflow> --provider fake --script <script.json>\nsalon decide <task-id> approve|decline [--reason <text>]"),
            TurnFailed = true,
            Spend = new(0, 300_000, 420_000, 2_000_000),
        });
        AddOperated(world, new SpecialistPicture("Reports", SpecialistPhase.Active)
        {
            Goal = "Reports carry a totals row.",
            Progress = "Done: the totals row.",
            LastTurn = MockWorld.Start - TimeSpan.FromMinutes(12),
            Spend = new(12_000, 300_000, 420_000, 2_000_000),
        });
        // A task under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>One Specialist in each state that takes no turn, with the reason each is told.</summary>
    private static void SpecialistStates(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.");
        world.AddBoard("demo", "Board");
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(10), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        AddOperated(world, new SpecialistPicture("Dormant", SpecialistPhase.Inactive)
        {
            Why = "Not Activated - will do nothing until you accept the pending definition.",
            Goal = "Invoices are archived each month.",
        }, held => (held.Active, held.Accepted) = (false, null));
        AddOperated(world, new SpecialistPicture("Resting", SpecialistPhase.Paused)
        {
            Why = "Paused. It takes no new turn and dispatches nothing. Its tasks stop at their next safe point.",
            Goal = "Statements are checked against the ledger.",
            Spend = new(40_000, 300_000, 420_000, 2_000_000),
        }, held => held.Paused = true);
        AddOperated(world, new SpecialistPicture("Retired", SpecialistPhase.Archived)
        {
            Why = "Archived on this machine. It takes no turn and dispatches nothing.",
            Goal = "The old importer is removed.",
        }, held => held.Archived = true);
        AddUnrunnable(world, "Broken", "The cap of 3000000 is above the repository's limit of 2000000.");
        // Sound again after it was broken, so what was accepted is gone and waits to be confirmed.
        AddUnrunnable(world, "Returned");
    }

    /// <summary>A Specialist with the record its acts are read from: accepted here as committed, unless <paramref name="set"/> says otherwise.</summary>
    private static string AddOperated(MockWorld world, SpecialistPicture picture, Action<MockOperated>? set = null)
    {
        var committed = new Specialist(
            $"{SpecialistDefinition.Folder}/{picture.Name}.json",
            new SpecialistDefinition
            {
                Name = picture.Name,
                Parent = SpecialistDefinition.DeskParent,
                Goal = picture.Goal,
                Progress = picture.Progress.Length > 0 ? picture.Progress : "Nothing is done yet.",
                Territory = "docs",
                Workflows = ["light"],
                Samples = picture.Sampling is null ? null : new SpecialistSamples { EveryHours = 24 },
                Cap = picture.Spend?.Cap ?? 300_000,
            },
            ["docs/**"]);
        var node = world.AddSpecialist("demo", picture);
        var held = new MockOperated(node, picture.Name, committed) { Active = true, Accepted = committed };
        set?.Invoke(held);
        world.Operate("demo", held);
        return node;
    }

    /// <summary>An active Specialist that cannot run, with the person's moves on it.</summary>
    private static void AddUnrunnable(MockWorld world, string name, params string[] problems)
    {
        var committed = new Specialist(
            $"{SpecialistDefinition.Folder}/{name}.json",
            new SpecialistDefinition
            {
                Name = name,
                Parent = SpecialistDefinition.DeskParent,
                Goal = "Exports finish.",
                Progress = "Every export can be resumed.",
                Territory = "docs",
                Workflows = ["light"],
                Cap = 300_000,
            },
            ["docs/**"]);
        var held = new MockOperated(WorldView.SpecialistNodeId("demo", name), name, committed) { Active = true, Problems = problems };
        world.AddSpecialist("demo", new SpecialistPicture(name, held.Phase)
        {
            Why = held.Standing.CannotRun()!,
            Goal = problems.Length == 0 ? committed.Definition.Goal : "",
        });
        world.Operate("demo", held);
    }

    private static void PlanResults(MockWorld world)
    {
        static PlanStepView[] Two(PlanStepState first, PlanStepState landing) =>
        [
            Step("a", "**Exports record progress.** An export records how far it got.", first),
            Step("b", "**The landing.** The record lands.", landing, gate: true) with { After = ["a"] },
        ];
        static PlanView Unapproved(PlanView plan) => plan with
        {
            Runs = false,
            Unapproved = true,
            Budget = 20_000,
            Territory = ["src/Salon.Exports/Resume/**", "src/Salon.Exports/Progress/**", "src/Salon.Reports/Totals/**", "tests/Salon.Exports.Tests/**", "tests/Salon.Reports.Tests/**", "docs/reports/**"],
        };

        world.AddRepository("demo");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: null, Two(PlanStepState.Waiting, PlanStepState.Waiting));
        world.ShownAs(Unapproved);

        world.AddPlan("demo", "Reports are kept", finished: false, budget: null, Two(PlanStepState.Waiting, PlanStepState.Waiting));
        world.ShownAs(Unapproved);
        world.RefusingApproval("docs/salon/plans/DEM-PL-2-reports.md has changes that are not committed. Commit them, or put them back, and approve again.");
        world.ShownAs(plan => plan with { TasksUnderWay = 2 });

        world.AddPlan("demo", "The page shows exports", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Done, PlanStepState.AtGate));
        world.AddPlan("demo", "Webhooks are retried", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Done, PlanStepState.AtGate));
        world.LandingAtOnce();
        // A task of no plan, under way, so that the scene moves.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(3)));
    }

    private static void PlanBudgets(MockWorld world)
    {
        static PlanStepView[] Three(PlanStepState first, PlanStepState second, PlanStepState landing) =>
        [
            Step("a", "**Exports record progress.** An export records how far it got.", first),
            Step("b", "**Resume an export.** A broken export goes on from its record.", second) with { After = ["a"] },
            Step("c", "**The landing.** The export lands.", landing, gate: true) with { After = ["b"] },
        ];
        static PlanBudget Worked(params long[] past)
        {
            var document = Salon.Core.Plans.Read(new Address("DEM", Addresses.Plan, 1), "- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n");
            return PlanBudget.Of(document, [document], [.. past.Select(tokens => new PastTask(PlanBudget.Workflow, tokens, default, []))]);
        }

        string[] territory = ["src/Salon.Exports/Resume/**", "src/Salon.Exports/Progress/**", "tests/Salon.Exports.Tests/**", "docs/exports/**"];

        void Unapproved(string title, long? budget, PlanBudget worked)
        {
            world.AddPlan("demo", title, finished: false, budget: null, Three(PlanStepState.Waiting, PlanStepState.Waiting, PlanStepState.Waiting));
            world.ShownAs(plan => plan with { Runs = false, Unapproved = true, Budget = budget, WorkedOut = worked, Territory = territory });
        }

        void Approved(string title, long used, PlanStepView[] steps)
        {
            world.AddPlan("demo", title, finished: false, budget: (used, 20_000_000), steps);
            world.ShownAs(plan => plan with { Territory = territory });
        }

        world.AddRepository("demo");
        Unapproved("The export may be resumed", 20_000_000, Worked(4_100_000, 6_200_000, 8_300_000));
        Unapproved("Reports are kept", null, Worked(4_100_000, 6_200_000, 8_300_000));
        Unapproved("The importer reads dates", null, Worked());
        Approved("Webhooks are retried", 6_350_000, Three(PlanStepState.Done, PlanStepState.Ready, PlanStepState.Waiting));
        Approved("The page shows exports", 21_400_000, Three(PlanStepState.Done, PlanStepState.Ready, PlanStepState.Waiting));
        Approved("The settings form is tidied", 11_800_000, Three(PlanStepState.Done, PlanStepState.Done, PlanStepState.AtGate));
        world.AddPlan("demo", "The start page greets", finished: true, budget: null, Three(PlanStepState.Done, PlanStepState.Done, PlanStepState.Done));
        world.ShownAs(plan => plan with { Landed = true, Territory = territory });
        // A task of no plan, under way, so that the scene moves.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(3)));
    }

    private static void PlanToolbars(MockWorld world)
    {
        static PlanStepView[] Two(PlanStepState first, PlanStepState landing) =>
        [
            Step("a", "**Exports record progress.** An export records how far it got.", first),
            Step("b", "**The landing.** The record lands.", landing, gate: true) with { After = ["a"] },
        ];
        static GateChoice Kept(string letter) => new(letter, "How long is a record kept?",
        [
            new("a", true, "A week", "Older records are cleared each night", "A setting"),
            new("b", false, "For ever", "Nothing is cleared", "A clean-up to write"),
        ])
        {
            Text = "**How long is a record kept?**",
        };
        void Talks(int number) => world.MayTalkTo(WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, number)));

        world.AddRepository("demo");
        world.AddPlan("demo", "Reports are kept", finished: false, budget: null, Two(PlanStepState.Waiting, PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Runs = false, Unapproved = true, Budget = 20_000, Territory = ["src/**"] });

        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Done, PlanStepState.AtGate));
        world.AskingAtGate(Kept("c"));
        Talks(2);

        world.AddPlan("demo", "The importer reads dates", finished: false, budget: (21_000, 20_000), Two(PlanStepState.Ready, PlanStepState.Waiting));
        Talks(3);

        world.AddPlan("demo", "Webhooks are retried", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Waiting, PlanStepState.Waiting));
        world.Asking(Kept("c"), "a");
        Talks(4);

        world.AddPlan("demo", "The page shows exports", finished: false, budget: (1_200, 20_000), Two(PlanStepState.Done, PlanStepState.AtGate));
        world.ShownAs(plan => plan with
        {
            Landing = plan.Landing! with { Approved = true },
            Change = new PlanChangeView(1, "One step more is needed.", ["Step c is added: the list is sorted."]) { Put = MockWorld.Start },
        });
        Talks(5);

        world.AddPlan("demo", "The page is looked over", finished: false, budget: (1_200, 20_000),
            Step("a", "**Look at the page.** The person looks at the page.", PlanStepState.Waiting) with { Human = true, YourTurn = true, MayMark = true },
            Step("b", "**The landing.** The page lands.", PlanStepState.Waiting, gate: true) with { After = ["a"] });
        world.ShownAs(plan => plan with { FailedChecks = [new PlanFailedCheckView(BranchFailure.ForLanding, "test", "867d7771a2b3")] });
        // A task of no plan, under way, so that the scene moves.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(3)));
    }

    private static void ChangeRefused(MockWorld world)
    {
        const string record = "**Exports record progress.** An export records how far it got.";
        const string resume = "**Resume an export.** A broken export goes on from its record.";
        world.AddRepository("demo");
        // The first task of the repository: DEM-TK-1, which the last reason names.
        var doing = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        world.Play(doing);
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", record, PlanStepState.Done),
            Step("b", resume, PlanStepState.Running, tasks: doing) with { After = ["a"] },
            Step("c", "**The landing.** The export lands.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
        world.ShownAs(plan => plan with
        {
            Change = new PlanChangeView(1, "The record is to say when it was written.",
            [
                $"Changed a, which was: - [ ] [[a]] {record}",
                $"  and would be: - [ ] [[a]] {record} It also records when.",
                $"Changed b, which was: - [ ] [[b]] {{after a}} {resume}",
                $"  and would be: - [ ] [[b]] {{after a}} {resume} It says how old the record is.",
            ])
            {
                Refusals =
                [
                    "Step a is done, and a step that is done is not changed.",
                    "Step b is not changed now: task DEM-TK-1 is doing it.",
                ],
                Put = MockWorld.Start,
                Ask = 1,
            },
        });
        OwnerSays(world, "The record is to say when it was written: I asked for a change to the plan.");
    }

    private static readonly string[] Wanted =
    [
        "Add a greeting to the start page", "Fix the importer's date parsing", "Make the export resumable", "Tidy the settings form",
        "Speed up the nightly index", "Give the report a totals row", "Stop the cache growing without bound", "Rename the billing module",
        "Cover the parser with tests", "Show progress while uploading", "Retry a failed webhook", "Drop the unused endpoints",
    ];

    /// <summary>What the agent of a made-up task calls it, by what was asked for.</summary>
    internal static IReadOnlyDictionary<string, (string Name, string Icon)> Named { get; } = new Dictionary<string, (string, string)>
    {
        [Wanted[0]] = ("Start page greeting", "👋"),
        [Wanted[1]] = ("Importer dates", "📅"),
        [Wanted[2]] = ("Resumable export", "📤"),
        [Wanted[3]] = ("Settings form", "🧹"),
        [Wanted[4]] = ("Faster nightly index", "⚡"),
        [Wanted[5]] = ("Report totals", "🧮"),
        [Wanted[6]] = ("Bounded cache", "📦"),
        [Wanted[7]] = ("Billing rename", "🏷️"),
        [Wanted[8]] = ("Parser tests", "🧪"),
        [Wanted[9]] = ("Upload progress", "📶"),
        [Wanted[10]] = ("Webhook retry", "🔁"),
        [Wanted[11]] = ("Unused endpoints", "🗑️"),
        [LongTexts.Description] = ("Broken export resumed", "🧵"),
    };

    public static IReadOnlyList<SceneInfo> All { get; } = [.. Known.Select(k => k.Info)];

    /// <summary>Null when there is no scene of that name.</summary>
    public static MockWorld? Load(string name)
    {
        if (Known.FirstOrDefault(k => k.Info.Name == name) is not { Info: { } info, Build: { } build })
        {
            return null;
        }

        var world = new MockWorld(info.Name, info.About, info.Proposal);
        build(world);
        world.Show();
        return world;
    }

    private static string Want(int n) => Wanted[n % Wanted.Length];

    private static TimeSpan Minutes(int n) => TimeSpan.FromMinutes(n);

    private static void QuietTask(MockWorld world)
    {
        world.AddRepository("demo");
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        world.Play(task);
        // The agent at work may be sent a message, which is answered late, so that the page can be seen holding it as sent.
        world.MayTalkTo(world.StepNode(task, "implement"));
        world.SendsAnswerAfter = TimeSpan.FromSeconds(8);
    }

    private static void Inspector(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.LongRole;
        world.Play(world.AddTask("demo", workflow, LongTexts.Description, Scripts.Of(workflow), 6, Minutes(20)));
        world.Play(world.AddTask("demo", workflow, Want(0), Scripts.Of(workflow), 2, Minutes(2)));
    }

    private static void LongTranscript(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;

        List<Beat> script =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                var attempt = task.Attempt(implement);
                void Tool(string name, string input) => task.Record(new AgentOutput { StepId = implement.Id, Attempt = attempt, Kind = "toolCall", Text = $"{name} {input}" });
                long Called(string tool, params string[] select) => task.Record(new ToolCallStarted { StepId = implement.Id, Attempt = attempt, Tool = tool, Select = select });
                void Ended(long call, int exit, string output, string end = ToolCallFinished.Completed, params string[] changed) =>
                    task.Record(new ToolCallFinished { StepId = implement.Id, Attempt = attempt, Call = call, ExitCode = exit, End = end, Output = output, ChangedPaths = changed, DurationMs = 12_400 });

                for (var i = 1; i <= 12; i++)
                {
                    task.Say(implement, $"Part {i}: the export keeps the last row it wrote, so that a broken run is taken up where it stopped. I am reading `Export{i}.cs` and what calls it before changing anything.");
                    Tool("Read", $"{{\"file_path\":\"src/Export/Part{i}.cs\"}}");
                }

                Tool("Grep", "{\"pattern\":\"ResumeFrom\",\"path\":\"src\",\"glob\":\"**/*.cs\",\"output_mode\":\"content\",\"head_limit\":50}");
                Ended(Called("build"), 0, "Build succeeded.");
                Ended(Called("build"), 1, MockOutput.BuildFailed);
                task.Record(new ToolCallRefused { StepId = implement.Id, Attempt = attempt, Tool = "delete", Reason = "These files are outside where this step may write: README.md." });
                Ended(Called("test", "ExportTests"), -1, "", ToolCallFinished.TimedOut);
                Ended(Called("test", "QueueTests", "ResumeTests"), 0, "All passed.", ToolCallFinished.Completed, "TestResults/run.trx");
                Tool("Edit", "{\"file_path\":\"src/Export.cs\",\"old_string\":\"var row = 0;\",\"new_string\":\"var row = state.LastRow + 1;\"}");
                Tool("Write", "{\n  \"file_path\": \"src/Export/State.cs\",\n  \"content\": \"namespace Export;\\n\\npublic record State(int LastRow);\"\n}");
                task.Say(implement, "## Where it stands\n\nThe build passes again. Two things are left:\n\n- a resume after a **failed write**;\n- the importer, which keeps its offset in memory.");
                task.Say(implement, "Next, a resume after a failed write.");
                Tool("Read", "{\"file_path\":\"src/Export/Resume.cs\"}");
                Ended(Called("build"), 0, "Build succeeded.");
                task.Say(implement, "That holds. Now the full run.");
                var queued = Called("test");
                task.Record(new ResourceQueued { StepId = implement.Id, Attempt = attempt, Check = "test", Call = queued, Claim = new Dictionary<string, int> { ["cpus"] = 4 }, Place = 2, Total = 3 });
            },
        ];
        world.AddTask("demo", workflow, Want(2), script, 1, Minutes(3));
    }

    private static void Looked(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;

        LookPicture[][] looks =
        [
            [new("1-1-1.png", "/", "home", 1440, 900, false), new("1-2-1.png", "/settings", "home", 1440, 900, false), new("1-3-1.png", "/settings?tab=export", "home", 1440, 900, false)],
            [new("2-1-1.png", "/", "home", 390, 844, true), new("2-2-1.png", "/settings", "home", 390, 844, true)],
            [new("3-1-1.png", "/long-report", "", 3840, 2160, false) { NotKept = "It is more than 5 MB." }, new("3-2-1.png", "/", "", 1440, 900, true)],
        ];
        // Recorded as kept, and no longer there.
        const string removed = "1-3-1.png";

        List<Beat> script =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                var attempt = task.Attempt(implement);
                task.Say(implement, "The settings page is built. I am looking at it before I finish.");
                foreach (var pictures in looks)
                {
                    var call = task.Record(new ToolCallStarted { StepId = implement.Id, Attempt = attempt, Tool = ToolCommands.Look, Select = [.. pictures.Select(picture => picture.Page)] });
                    task.Record(new ToolCallFinished { StepId = implement.Id, Attempt = attempt, Call = call, ExitCode = 0, End = ToolCallFinished.Completed, Output = $"Took {pictures.Length} pictures.", DurationMs = 8_200, Pictures = pictures });
                }

                task.Say(implement, "The page reads well in light and dark, and on a phone.");
                task.Finish(implement, true, "Added the settings page.");
                task.Start(workflow.FindStep("check")!);
            },
        ];
        var looked = world.AddTask("demo", workflow, Want(2), script, 1, Minutes(3));
        foreach (var picture in looks.SelectMany(pictures => pictures).Where(picture => picture.NotKept is null && picture.Name != removed))
        {
            var narrow = picture.Width < 640;
            world.Keeps("demo", looked.TaskId, picture.Name, MadeUpPicture.Screen(narrow ? 390 : 720, narrow ? 844 : 450));
        }
    }

    private static void Approval(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;
        var check = workflow.FindStep("check")!;
        var review = workflow.FindStep("review")!;

        LookPicture[] authors =
        [
            new("1-1-1.png", "/settings", "home", 1440, 900, false),
            new("1-1-2.png", "/settings", "home", 390, 844, true),
            new("1-1-3.png", "/settings?tab=export", "home", 1440, 900, false),
            new("1-1-4.png", "/", "home", 1440, 900, false),
        ];
        LookPicture[] reviewers = [new("2-1-1.png", "/settings", "home", 390, 844, false)];
        // Recorded as kept, and no longer there.
        const string removed = "1-1-3.png";

        static void Look(MockTask task, Step step, LookPicture[] pictures)
        {
            var attempt = task.Attempt(step);
            var call = task.Record(new ToolCallStarted { StepId = step.Id, Attempt = attempt, Tool = ToolCommands.Look, Select = [.. pictures.Select(picture => picture.Page)] });
            task.Record(new ToolCallFinished { StepId = step.Id, Attempt = attempt, Call = call, ExitCode = 0, End = ToolCallFinished.Completed, Output = $"Took {pictures.Length} pictures.", DurationMs = 8_200, Pictures = pictures });
        }

        List<Beat> script =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Touch(implement, "src/Web/Settings.razor");
                task.Touch(implement, "src/Web/Export.cs");
                Look(task, implement, authors);
                task.Record(new FollowUpLeft
                {
                    StepId = implement.Id,
                    Attempt = 1,
                    Title = "Watch the export of a large account",
                    Try = "Export an account with more than ten thousand messages, three nights in a row.",
                    Judge = "Good: each export ends within five minutes and holds every message.\nBad: it stops half way, or the file is short.",
                    Days = 3,
                });
                task.Record(new ReportSent
                {
                    StepId = implement.Id,
                    Attempt = 1,
                    Verdict = ReportVerdict.Done,
                    Findings =
                    [
                        new(FindingKind.Unverified, "Export was not tried with a large account", "No account of that size is at hand here."),
                        new(FindingKind.FollowUp, "The old settings file is still read", "It can go once the accounts have moved."),
                        new(FindingKind.Note, "Settings are saved as each is changed", ""),
                    ],
                    Shown = [new("1-1-1.png", "The settings page"), new("1-1-2.png", "On a phone, in dark"), new(removed, "The export tab")],
                });
                task.Finish(implement, true, "Added the settings page, with a tab that exports the account.\n\nEach setting is saved as it is changed, so there is no button to save.");
                task.Start(check);
                task.Check(check, "build", true);
                task.Check(check, "test", true);
                task.Finish(check, true, "Both checks passed.");
                // The branch took in main before the review.
                task.Start(review, onto: "9d41c07b52e8a3f6c1b0d9e7a4f2c6b8e1a3d5f7");
                Look(task, review, reviewers);
                task.Record(new ReportSent
                {
                    StepId = review.Id,
                    Attempt = 1,
                    Findings = [new(FindingKind.ToFix, "The export button has no spoken name", "A screen reader says only 'button'.")],
                    Shown = [new("2-1-1.png", "The export button")],
                });
                task.Finish(review, true, "The page does what was asked. One button has no spoken name, which does not block it.");
                task.Open(workflow.FindStep("approve")!);
            },
        ];
        var waiting = world.AddTask("demo", workflow, Want(2), script, 1, Minutes(9));
        foreach (var picture in authors.Concat(reviewers).Where(picture => picture.Name != removed))
        {
            var narrow = picture.Width < 640;
            world.Keeps("demo", waiting.TaskId, picture.Name, MadeUpPicture.Screen(narrow ? 390 : 720, narrow ? 844 : 450));
        }
    }

    private static void PlanApproval(MockWorld world)
    {
        world.AddRepository("demo");
        var write = MockWorkflows.Planning.FindStep("write")!;
        var review = MockWorkflows.Planning.FindStep("review")!;
        const string path = "docs/salon/plans/DEM-PL-1-export.md";
        List<Beat> script =
        [
            task =>
            {
                task.Begin("DEM-PL-1");
                task.Start(write);
                task.Touch(write, path);
                task.Record(new ReportSent
                {
                    StepId = write.Id,
                    Attempt = 1,
                    Verdict = ReportVerdict.Done,
                    Findings = [new(FindingKind.Unverified, "The size of a large export is a guess", "No account of that size is at hand here.")],
                });
                task.Finish(write, true, "Wrote the plan in eight parts.");
                task.Start(review);
                task.Finish(review, true, "Correct and complete.");
                task.Open(MockWorkflows.Planning.FindStep("approve")!);
            },
        ];
        var waiting = world.AddTask("demo", MockWorkflows.Planning, "Plan how a broken export is resumed", script, 1, Minutes(30));
        world.Writes("demo", waiting.TaskId, path, LongPlan());
    }

    private static string LongPlan()
    {
        string[] parts = ["Progress", "Resuming", "Errors", "The page", "The command", "Cleaning up", "Old exports", "Documents"];
        var plan = new StringBuilder(
            "# A broken export is resumed\n\nAn export that stops half way goes on from where it got to, and says so.\n\nTerritory: src/Export/**, src/Web/**, docs/**\nBudget: 12000000\n\n"
            + "## What was decided\n\n| Matter | Decision | Cost to undo |\n| --- | --- | --- |\n| Where progress is kept | Beside the export, in `exports/<account>/progress.json` | A move of one file |\n"
            + "| When a resume is offered | On the next visit to the export tab | Little |\n\n"
            + "## The progress file\n\n```json\n{\n  \"account\": \"a-4471\",\n  \"written\": [\"messages\", \"files\"],\n  \"next\": { \"part\": \"settings\", \"offset\": 0 }\n}\n```\n\n## Steps\n");
        for (var i = 0; i < parts.Length; i++)
        {
            var letter = (char)('a' + i);
            plan.Append(CultureInfo.InvariantCulture, $"\n### {parts[i]}\n\n");
            for (var j = 1; j <= 6; j++)
            {
                plan.Append(CultureInfo.InvariantCulture, $"- [{(i == 0 && j == 1 ? 'x' : ' ')}] [[{letter}{j}]] {{{(j == 1 ? "small" : $"after {letter}{j - 1}")}}} **{parts[i]}, part {j}.** The export writes each part whole before it says it is written, so that a stop at any moment leaves either the part or nothing of it. A second run reads what is written and begins at the first part that is not, and the person sees how far it got before pressing Resume.\n");
                plan.Append("  Files: `src/Export/Progress.cs`, `src/Export/Writer.cs`, `tests/Export.Tests/**`.\n  Read: the concept of an export, and how the page shows a job that runs.\n");
                plan.Append("  A test stops the export between two parts and finds that the next run neither writes a part twice nor leaves one out, however often it is stopped.\n");
            }
        }

        plan.Append("\n## After the plan\n\n- [ ] [[z]] {after h6; gate} **It lands.** The person resumes a broken export of their own account.\n");
        return plan.ToString();
    }

    private static void HeldRights(MockWorld world)
    {
        world.AddRepository("demo");
        world.Play(world.AddTask("demo", MockWorkflows.Research, Want(10), Scripts.Of(MockWorkflows.Research), 2, Minutes(2)));
    }

    /// <summary>What each check of the scene claims, and what the machine's budget is.</summary>
    internal const int ClaimMemoryMb = 4096;
    internal const int ClaimCpus = 4;
    internal const int BudgetMemoryMb = 8192;
    internal const int BudgetCpus = 8;

    /// <summary>The whole machine of a scene, what the rest of it uses, and what a check holding a claim holds of memory.</summary>
    internal const int MachineMemoryMb = 16384;
    internal const int MachineCpus = 16;
    internal const int OtherMemoryMb = 5120;
    internal const double OtherCpus = 3.5;
    internal const int ClaimHoldsMb = 2816;

    /// <summary>
    /// Three tasks of one repository that build and test. Two hold the machine; the third has a check queued at
    /// the third place, and is granted when the first of them ends.
    /// </summary>
    private static void Queue(MockWorld world)
    {
        world.AddRepository("demo");
        world.ShowsMachine = true;
        world.LineHeldBy = Lack.MachineMemory;
        world.BranchCheckWaits = true;
        var light = MockWorkflows.Light;
        var check = light.FindStep("check")!;

        // Five beats: the implement step is done and the check has started, holding its claim.
        var first = world.AddTask("demo", light, Want(0), Scripts.Of(light), 5, Minutes(2));
        var second = world.AddTask("demo", light, Want(1), Scripts.Of(light), 5, Minutes(2));

        var script = Scripts.Of(light);
        List<Beat> waiting = [.. script.Take(4)];
        waiting.Add(script[4] + (task => task.Queue(check, "build", 3, 3, ClaimMemoryMb, ClaimCpus)));
        waiting.Add(task => task.Grant(check, "build", ClaimMemoryMb, ClaimCpus));
        waiting.Add(script[5]);
        waiting.Add(script[6]);
        var third = world.AddTask("demo", light, Want(2), waiting, 5, Minutes(2));
        // The plan whose branch check waits.
        world.AddPlan("demo", "Exports are taken up where they broke", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running));

        world.Play(first, TimeSpan.FromSeconds(12));
        world.Play(second, TimeSpan.FromSeconds(20));
        world.Play(third, TimeSpan.FromSeconds(14));
    }

    private static void HalfHeld(MockWorld world)
    {
        world.ClaimCommand = "dotnet test -m:6 --filter \"Tier!=process&Tier!=slow&Tier!=live\" --logger \"trx;LogFileName=results.trx\"";
        Holding(world, 1);
    }

    private static void FullyHeld(MockWorld world) => Holding(world, 2);

    /// <summary>Tasks whose checks hold their claims for a long while, so that the machine stays as it is while it is looked at.</summary>
    private static void Holding(MockWorld world, int tasks)
    {
        world.AddRepository("demo");
        world.ShowsMachine = true;
        for (var n = 0; n < tasks; n++)
        {
            var task = world.AddTask("demo", MockWorkflows.Light, Want(n), Scripts.Of(MockWorkflows.Light), 5, Minutes(2));
            world.Play(task, Minutes(10));
            if (n == 0)
            {
                // A last word, so that the scene moves as the others do.
                world.At(TimeSpan.FromSeconds(4), () => world.Say(world.StepNode(task, "implement"), "implement", "It is written; the checks are running."));
            }
        }
    }

    private static void ReviewLoop(MockWorld world)
    {
        world.AddRepository("demo");
        Finished(world, "demo", MockWorkflows.Reviewed, 1, Minutes(90), approve: true);

        // Eleven beats: the review has failed and sent the work back, and the second try is under way.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed, failsOnce: "review"), 11, Minutes(6)));
    }

    /// <summary>Played to its gate, so that every loop has been taken and nothing on the plane moves.</summary>
    private static void ManyLoops(MockWorld world)
    {
        world.AddRepository("demo");
        var task = world.AddTask("demo", MockWorkflows.Loops, Want(2), Scripts.Of(MockWorkflows.Loops, everyLoopOnce: true), 1000, Minutes(40));

        // The audit has a last word, so that the scene moves as the others do.
        world.At(TimeSpan.FromSeconds(4), () => world.Say(world.StepNode(task, "audit"), "audit", "All of it holds up now; it is at the gate for you."));
    }

    private static void Swarm(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching one task.");
        var task = world.AddTask("demo", MockWorkflows.Swarm, Want(4), Scripts.Together(MockWorkflows.Swarm, MockWorkflows.FirstWorker, MockWorkflows.LastWorker(MockWorkflows.Swarm)), 5, Minutes(5));
        var plan = world.StepNode(task, "plan");
        var board = world.AddBoard("demo", "swarm", task);
        world.MayTalkTo(plan);
        world.Link(desk, plan, LinkKind.Spawned, LinkState.Done);
        foreach (var worker in task.Workflow.Steps.Where(s => s.Id.StartsWith("work-", StringComparison.Ordinal)))
        {
            var node = world.StepNode(task, worker.Id);
            world.Link(plan, node, LinkKind.Spawned, LinkState.Done);
            world.Link(node, board, LinkKind.TalksTo, LinkState.Live);
        }

        world.Post(board, "the step work-1 of DEM-TK-1", "I have the index; nobody else touch src/index.", about: ["src/index"]);
        world.Post(board, "the step work-3 of DEM-TK-1", "Taking the report. I need the index's new shape when it is settled.");
        world.Say(plan, "you", "Keep the public names as they are.", mine: true);
        world.Say(plan, "plan", "They are kept: only what is inside changes.");
        world.Play(task);
        world.At(TimeSpan.FromSeconds(3), () => world.Post(board, "the step work-1 of DEM-TK-1", "Settled: an entry is now (key, offset, length)."));
        world.At(TimeSpan.FromSeconds(7), () => world.Post(board, "the step work-3 of DEM-TK-1", "Using it. Thanks."));
    }

    private static void ThreeRepositories(MockWorld world)
    {
        string[] repositories = ["demo", "atlas", "garden"];
        foreach (var repository in repositories)
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Idle.");
            world.AddBoard(repository, "Board");
        }

        var gate = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(30));
        world.MayTalkTo(world.StepNode(gate, "implement"));
        for (var n = 0; n < 5; n++)
        {
            var workflow = n % 2 == 0 ? MockWorkflows.Reviewed : MockWorkflows.Light;
            var task = world.AddTask(repositories[n % 3], workflow, Want(n + 1), Scripts.Of(workflow), 2 + n, Minutes(4 + (3 * n)));
            world.MayTalkTo(world.StepNode(task, "implement"));
            if (n == 4)
            {
                task.Driven = false;
            }
            else
            {
                world.Play(task, TimeSpan.FromSeconds(3 + n));
            }
        }

        for (var n = 0; n < 6; n++)
        {
            Finished(world, repositories[n % 3], n % 2 == 0 ? MockWorkflows.Direct : MockWorkflows.Reviewed, n + 6, Minutes(120 + (40 * n)), approve: n != 5);
        }
    }

    private static void Concept(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Answering an agent.", NodeState.Running);
        var notes = world.AddBoard("demo", "notes");
        world.Post(notes, "the Desk", "The nightly index is rebuilt by hand this week.", TimeSpan.FromDays(120), Salon.UI.BoardStanding.Archived);
        world.Post(notes, "the person", "Hold the release until the charge work lands.", TimeSpan.FromDays(3), Salon.UI.BoardStanding.Expired, withdrawnBy: "the person");
        world.Post(notes, "the step implement of DEM-TK-1", "Payments: a retried charge keeps its first id.", about: ["DEM-DC-7"], tags: [BoardAgent.Desk]);
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(7), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3));
        var agent = world.StepNode(task, "implement");
        world.MayTalkTo(agent);
        var asking = world.Link(agent, desk, LinkKind.TalksTo, LinkState.Live);
        world.Say(asking.Id, "implement", "Is there an agreed name for the thing that takes a payment and may be retried?");
        world.At(TimeSpan.FromSeconds(4), () =>
        {
            world.Say(asking.Id, "Desk", "Yes: DEM-DC-7, a \"charge attempt\". Use that name.");
            world.Link(agent, desk, LinkKind.TalksTo, LinkState.Done);
            world.SetState(desk, NodeState.Waiting, "Idle.");
        });
        world.At(TimeSpan.FromSeconds(6), () => world.Play(task));
    }

    private static void Receipts(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Idle.", NodeState.Waiting);
        var notes = world.AddBoard("demo", "notes");
        world.AddTask("demo", MockWorkflows.Reviewed, Want(7), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3));
        var day = TimeSpan.FromDays(1);
        var hour = TimeSpan.FromHours(1);
        var (desk, docs, critic) = (BoardAgent.Desk, BoardAgent.Specialist("docs"), BoardAgent.Specialist("critic"));
        var (second, third) = (BoardAgent.Owner("DEM-PL-2"), BoardAgent.Owner("DEM-PL-3"));

        // The critic is no longer listed, so its mark has only its name to go by.
        world.AddSpecialist("demo", new SpecialistPicture("docs", SpecialistPhase.Active) { Icon = "📚", Goal = "The manual says what salon does." });

        // A post of a whole hour and a receipt some minutes after it are of one day in every time zone.
        BoardReceipt Given(BoardAgent agent, TimeSpan age, int minutes, int since) =>
            new(agent, new(BoardDeliveryState.Given, world.Clock - age + Minutes(minutes), since));
        BoardReceipt Not(BoardAgent agent, BoardDeliveryState state) => new(agent, new(state));

        world.Post(notes, "the person", "The retry key of a charge changes next week.", 3 * day,
            tags: [desk, docs],
            tagged: [Not(desk, BoardDeliveryState.NoRecord), Not(docs, BoardDeliveryState.NoRecord)],
            others: [Given(second, 3 * day, 7, 12)]);
        world.Post(notes, "the owner of DEM-PL-2", "Plan DEM-PL-2 moves the payments index.", 2 * day,
            tags: [desk], receipted: true,
            tagged: [new(desk, new(BoardDeliveryState.Given, world.Clock - day, 4))],
            others: [Given(docs, 2 * day, 10, 0)]);
        world.Post(notes, "the step implement of DEM-TK-1", "Payments: a retried charge keeps its first id.", 5 * hour,
            receipted: true,
            others:
            [
                Given(third, 5 * hour, 12, 0),
                Given(docs, 5 * hour, 9, 1),
                Given(desk, 5 * hour, 6, 3),
                Given(critic, 5 * hour, 4, 2),
                Given(second, 5 * hour, 2, 5),
            ]);
        world.Post(notes, "the Specialist critic", "The charge tests assume one currency. Check before you add another.", hour,
            tags: [desk, docs, second], receipted: true,
            tagged:
            [
                Given(desk, hour, 5, 1),
                Not(docs, BoardDeliveryState.NotYet),
                Given(second, hour, 11, 2),
            ]);
        world.Post(notes, "the person", "Hold the release until the charge work lands.", Minutes(10), receipted: true);
    }

    private static void MessageReports(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Answering the person.", NodeState.Waiting);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
        world.Say(desk, "you", "How did the export work go?", mine: true);
        world.Say(
            desk,
            "Desk",
            "The export is built and its tests pass. Two things need weighing before it lands: a resumed export writes its last row twice, and resuming after a full disk was not tried.",
            report: new MessageReport(
                ReportVerdict.PartlyDone,
                [
                    new Finding(FindingKind.ToFix, "A resumed export writes its last row twice", "`Export.Resume` starts at the offset of the last row written, not after it."),
                    new Finding(FindingKind.Unverified, "Resuming on a full disk was not tried", ""),
                ]));
        world.Say(desk, "you", "And the importer?", mine: true);
        world.Say(desk, "Desk", "It is untouched. Nothing is under way on it.");
        world.Say(desk, "you", "Then land the export.", mine: true);
        world.Say(
            desk,
            "Desk",
            "It needs you: the export's merge waits on your word, since the checkout moved.",
            report: new MessageReport(ReportVerdict.NeedsYou, [new Finding(FindingKind.Unverified, "The merge was not tried since the checkout moved", "")]));
        world.Propose(desk, "Desk", "Keep a retried charge's first id", "DEM-PR-1", Salon.UI.ProposalState.Approved, "DEM-TK-9");
    }

    private static void WaitingProposals(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Answering the person.", NodeState.Waiting);
        world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3));
        world.Say(desk, "you", "Queue the retry work behind the export.", mine: true);
        world.Propose(desk, "Desk", "Keep a retried charge's first id", "DEM-PR-1", Salon.UI.ProposalState.Waiting, waits: ["DEM-TK-5", "DEM-PR-2"]);
        world.Propose(desk, "Desk", "Resume the export where it stopped", "DEM-PR-3", Salon.UI.ProposalState.Held, waits: ["DEM-TK-6"], heldWhy: "DEM-TK-6 was declined");
    }

    private static void ProposalLinks(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Answering the person.", NodeState.Waiting);
        var implement = MockWorkflows.Reviewed.Steps[0];
        MockTask Writing(int want, string plan) => world.AddTask(
            "demo", MockWorkflows.Reviewed, Want(want), [task => task.Begin(plan), task => task.Start(implement)], 2, Minutes(3));

        var archived = world.AddTask("demo", MockWorkflows.Reviewed, Want(4), Scripts.Of(MockWorkflows.Reviewed), 40, Minutes(90));
        world.PutAway(archived);
        var fix = world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3));
        var planner = Writing(2, "DEM-PL-1");
        var rewriter = Writing(3, "DEM-PL-2");
        foreach (var title in new[] { "The export may be resumed", "The page shows exports", "Webhooks are retried" })
        {
            world.AddPlan("demo", title, finished: false, budget: (1_200, 20_000), Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Waiting));
        }

        world.Say(desk, "you", "Where has the work you proposed got to?", mine: true);
        world.Propose(desk, "Desk", "Log each retried charge", "DEM-PR-1", Salon.UI.ProposalState.Approved, archived.TaskId);
        world.Propose(desk, "Desk", "Keep a retried charge's first id", "DEM-PR-2", Salon.UI.ProposalState.Approved, fix.TaskId);
        world.Propose(desk, "Desk", "Plan resumable exports", "DEM-PR-3", Salon.UI.ProposalState.Approved, planner.TaskId);
        world.Propose(desk, "Desk", "Rewrite the page and webhook plans", "DEM-PR-4", Salon.UI.ProposalState.Approved, rewriter.TaskId, rewrites: "DEM-PL-2, DEM-PL-3");
        world.Propose(desk, "Desk", "Show a resumed export on the page", "DEM-PR-5", Salon.UI.ProposalState.Open);
        world.Propose(desk, "Desk", "Resume the export where it stopped", "DEM-PR-6", Salon.UI.ProposalState.Waiting, waits: [fix.Shortcode, "DEM-PR-5"]);
    }

    private static void AddressLinks(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        var archived = world.AddTask("demo", MockWorkflows.Reviewed, Want(4), Scripts.Of(MockWorkflows.Reviewed), 40, Minutes(90));
        world.PutAway(archived);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3)));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got, as DEM-TK-2 began.", PlanStepState.Waiting),
            Step("b", "**Gate: resumed exports.** The person tries a resumed export.", PlanStepState.Waiting, gate: true));

        world.Say(desk, "you", "Where has the export work got to?", mine: true);
        world.Say(desk, "Desk", "DEM-TK-2 builds step DEM-PL-1a of DEM-PL-1. Its part DEM-PL-1a.2 comes next, and the gate DEM-PL-1b waits after it.");
        world.Say(desk, "Desk", "In short: TK-2 builds PL-1a of PL-1, and `PL-1b` is the gate. DEM-TK-1 did the groundwork and is put away.");
        world.Propose(desk, "Desk", "Show a resumed export on the page", "DEM-PR-1", Salon.UI.ProposalState.Open);
        world.Addressed(desk, world.Offer(
            desk,
            "Desk",
            "How should the export's record be kept?",
            [
                new("file", "A file of its own", "The record stands beside the export", "A move") { DraftId = "DEM-PR-4" },
                new("row", "A row in the store", "The store holds the record", "A migration"),
            ],
            "file",
            "It needs no migration.",
            "A record that is lost starts the export again.",
            proceedsMeanwhile: false), "DEM-PR-2");
        DraftItem Item(string id, string target, string text) => new(id, "demo", "main", DraftActs.Message, target, text, MockWorld.Start, DraftState.Open);
        world.Draft(desk, Item("DEM-PR-3", "the owner of DEM-PL-1", "Please say whether the old report writer may go."));
        world.HoldDraft(Item("DEM-PR-4", "the owner of DEM-PL-1", "Keep the record in a file of its own."));
        world.Say(desk, "Desk", "The proposal is DEM-PR-1, the choice DEM-PR-2, the draft DEM-PR-3, and the note the choice carries is DEM-PR-4.");
        world.Say(desk, "Desk", """
            These stay as written: DEM-TK-99 and `DEM-TK-99`, which salon does not know, PR-12, SAL-PL-1, `git show DEM-TK-2`,
            docs/DEM-PL-1-exports.md and [the notes on DEM-TK-2](https://example.com/notes).

            ```
            git log --grep DEM-TK-2
            ```
            """);
    }

    private static void Recommendations(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        var waits = world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(40));
        var changed = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(90));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done),
            Step("b", "**Gate: resumed exports.** The person tries a resumed export.", PlanStepState.AtGate, gate: true) with { After = ["a"] });
        world.ShownAs(plan => plan with { Specialist = "Exports" });
        const string asked = "Show a resumed export on the page";
        world.Propose(desk, "Desk", asked, "DEM-PR-1", Salon.UI.ProposalState.Open);

        const string document = "# Reports are kept\n\n- [ ] [[a]] A report is kept for a week.\n";
        var unapproved = Recommendable.Plan(false, false, false, document)!;
        world.AddPlan("demo", "Reports are kept", finished: false, budget: null,
            Step("a", "**Reports are kept.** A report is kept for a week.", PlanStepState.Waiting));
        world.ShownAs(plan => plan with { Runs = false, Unapproved = true, Budget = 20_000, Territory = ["src/**"], ApprovalHolds = unapproved });

        world.AddPlan("demo", "The importer reads dates", finished: false, budget: (1_200, 20_000),
            Step("a", "**Dates are read.** The importer reads the date of a row.", PlanStepState.Ready));
        world.ShownAs(plan => plan with
        {
            Change = new PlanChangeView(1, "A row with a bad date is to be named.", ["Step b is added: a bad date is named."]),
        });
        var owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 3));
        world.MayTalkTo(owner);
        world.Say(owner, "Owner", "A bad date goes unnamed: I asked for a change to the plan.");

        var gate = Recommendable.Landing(new PlanLanding("b", "0a1b2c3d4e5f"), null)!;
        world.Recommends("demo", null, "DEM-PL-1b", gate, "The record lands as the plan says, and the checks passed.");
        world.Recommends("demo", "Exports", "DEM-PL-1b", gate, "A resumed export reads the record this gate lands.");
        world.Recommends("demo", null, waits.Shortcode, ShownRecommendations.Of(waits.View)!, "The change is small and the review found nothing to fix.");
        var view = changed.View;
        // Given at an earlier commit, before the task was worked on again.
        var earlier = Recommendable.Task(view.Outcome, view.CurrentStep, false, 1, "9f8e7d6c5b4a", finalGate: true, summaryRecorded: true)!;
        world.Recommends("demo", null, changed.Shortcode, earlier, "It does what the task asked.");
        // No agent recommends its own proposal, so a Specialist speaks for the Desk's.
        var proposal = new Salon.Core.Proposal(new TaskProposed { Id = "DEM-PR-1", Name = asked, Description = "", Workflow = "" }, null);
        world.Recommends("demo", "Exports", "DEM-PR-1", Recommendable.Proposal(proposal)!, "The page is where a resumed export is looked for.");
        world.Recommends("demo", null, "DEM-PL-2", unapproved, "The plan is small and says what it keeps.");
        world.Recommends("demo", null, "DEM-PL-3", Recommendable.Change(true, false, false, 1)!, "A bad row is easier to mend once it is named.");
    }

    private static void Questions(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Watching one task.");
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(3));
        var agent = world.StepNode(task, "implement");
        world.MayTalkTo(agent);

        world.Say(agent, "implement", "The importer reads the file; I am on its error path now.");
        world.Ask(agent, "implement", "When a row of the import is bad, should the import skip it or stop?", "Some rows have a date that cannot be read. A skipped row is lost quietly; a stop leaves the rest unread.", "the importer's error path");
        var settled = world.Ask(agent, "implement", "Is the export's column order part of the public contract?", "A test pins the order, and nothing else says why.", "the export's tests");
        world.Reply(agent, settled, "you", "Yes: other tools read it by position.", mine: true);
        world.Reply(agent, settled, "implement", "Understood. I will keep the order and say so in the test.");
        world.Settle(agent, settled);
        world.Offer(
            agent,
            "implement",
            "How should a retried charge be stored?",
            [
                new("one-row", "One row, updated", "A retry changes the row it retries", "Cheap: a migration back"),
                new("row-per-try", "A row for each try", "Every attempt is kept, and the latest is the one that counts", "A migration and a backfill"),
                new("event-log", "An event log", "The state is folded from what happened", "Costly: the readers change too"),
            ],
            "row-per-try",
            "Support asks which attempt failed, and only this keeps the answer.",
            "",
            proceedsMeanwhile: true);

        world.Say(desk, "you", "What is the state of the charge work?", mine: true);
        world.Say(desk, "Desk", "One task is under way on it, and it has two questions for you.");
        var taken = world.Offer(
            desk,
            "Desk",
            "Where should the new report be written?",
            [
                new("docs", "docs/reports", "It is found with the other reports", "A move"),
                new("out", "out/", "It is kept out of the repository", "A move and a change to the ignore list"),
            ],
            "docs",
            "Every report so far lives there.",
            "A report in the wrong place is lost to the one who looks for it.",
            proceedsMeanwhile: false);
        world.Take(desk, taken, "docs", "you");
        var settledChoice = world.Offer(
            desk,
            "Desk",
            "Should the nightly index run before or after the backup?",
            [
                new("before", "Before", "The backup holds a fresh index", "A schedule change"),
                new("after", "After", "The backup is not slowed by it", "A schedule change"),
            ],
            null,
            "",
            "A stale index would make the morning's search wrong.",
            proceedsMeanwhile: false);
        world.Take(desk, settledChoice, "before", "you");
        world.Raise(desk, "Desk", "estimate", [new("task", "Make the export resumable"), new("size", "about two hours")]);
        world.Offer(
            desk,
            "Desk",
            "Should the report's name carry the date?",
            [
                new("dated", "With the date", "Old reports are kept", "A rename"),
                new("plain", "Without it", "The latest report overwrites the last", "A rename"),
            ],
            "dated",
            "Two reports of one week are told apart.",
            "",
            proceedsMeanwhile: false,
            advice: true);

        world.Play(task);
        world.At(TimeSpan.FromSeconds(4), () => world.Ask(agent, "implement", "May the importer write its rejects to a file in the repository?", "A rejects file would let the user fix the rows by hand.", "the importer's output"));
    }

    private static void SixtyFinished(MockWorld world)
    {
        world.AddRepository("demo");
        for (var n = 0; n < 60; n++)
        {
            Finished(world, "demo", n % 3 == 0 ? MockWorkflows.Reviewed : n % 3 == 1 ? MockWorkflows.Light : MockWorkflows.Direct, n, Minutes(60 + (45 * n)), approve: n % 7 != 3);
        }

        world.Play(world.AddTask("demo", MockWorkflows.Light, Want(5), Scripts.Of(MockWorkflows.Light), 2, Minutes(1)));
        // Older than the rest, and added last so that the others keep their addresses.
        for (var n = 60; n < 64; n++)
        {
            world.PutAway(Finished(world, "demo", MockWorkflows.Light, n, Minutes(60 + (45 * n)), approve: true));
        }
    }

    private static void PlanAmongFinished(MockWorld world)
    {
        world.AddRepository("demo");
        for (var n = 0; n < 20; n++)
        {
            Finished(world, "demo", n % 2 == 0 ? MockWorkflows.Light : MockWorkflows.Direct, n, Minutes(60 + (45 * n)), approve: n % 7 != 3);
        }

        world.AddPlan("demo", "Resumable exports", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running),
            Step("b", "**The landing.** The record lands.", PlanStepState.Waiting, gate: true) with { After = ["a"] });
        world.ShownAs(plan => plan with { Heading = "A broken export is taken up again where it stopped" });
    }

    private static void ThirtyLive(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Watching thirty tasks.", NodeState.Running);
        Workflow[] workflows = [MockWorkflows.Direct, MockWorkflows.Light, MockWorkflows.Reviewed, MockWorkflows.Swarm];
        var playing = new List<MockTask>();
        for (var n = 0; n < 30; n++)
        {
            var workflow = workflows[n % workflows.Length];
            var script = n switch
            {
                4 => Scripts.Of(MockWorkflows.Reviewed, escalatesAt: "review"),
                5 => Scripts.Of(MockWorkflows.Light, overBudgetAt: "implement"),
                _ when workflow == MockWorkflows.Swarm => Scripts.Together(workflow, MockWorkflows.FirstWorker, MockWorkflows.LastWorker(workflow)),
                _ => Scripts.Of(workflow, failsOnce: n % 6 == 2 ? "review" : null),
            };

            // Four are played to the end of their scripts: two at a gate, one escalated, one over budget.
            var played = n is 4 or 5 or 6 or 7 ? 100 : 1 + (n % 5);
            var task = world.AddTask("demo", n is 4 ? MockWorkflows.Reviewed : n is 5 ? MockWorkflows.Light : workflow, Want(n), script, played, Minutes(2 + n), n is 5 ? 1000 : 0);
            world.MayTalkTo(world.StepNode(task, task.Workflow.Steps[0].Id));
            if (n == 8)
            {
                task.Driven = false;
            }
            else if (task.BeatsLeft > 0)
            {
                playing.Add(task);
            }
        }

        for (var n = 0; n < 4; n++)
        {
            Finished(world, "demo", MockWorkflows.Light, n + 3, Minutes(100 + (30 * n)), approve: n != 2);
        }

        world.Every(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), beat =>
        {
            playing.RemoveAll(t => t.BeatsLeft == 0);
            if (playing.Count > 0)
            {
                playing[beat % playing.Count].Step(world.Clock);
            }

            return playing.Count > 0;
        });
    }

    /// <summary>A chain of plans, a plan that waits on two and a plan two wait on, among loose tasks, Specialists and a board.</summary>
    private static void WaitingPlans(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Keeping the plans in order.", NodeState.Running);
        foreach (var name in (string[])["Billing", "Exports", "Search"])
        {
            AddOperated(world, new SpecialistPicture(name, SpecialistPhase.Active) { Goal = $"{name} are looked after." });
        }

        world.AddBoard("demo", "notes");
        for (var n = 0; n < 4; n++)
        {
            world.Play(world.AddTask("demo", MockWorkflows.Light, Want(n), Scripts.Of(MockWorkflows.Light), 2, Minutes(40 - n)));
        }

        // 1, 2 and 3 are a chain, 6 waits on 4 and 5, and both 8 and 9 wait on 7.
        int[][] after = [[], [1], [2], [], [], [4, 5], [], [7], [7]];
        for (var n = 0; n < after.Length; n++)
        {
            world.AddPlan("demo", Want(n), finished: false, budget: (1_200, 20_000),
                Step("a", "**Built.** It is built and tested.", after[n].Length == 0 ? PlanStepState.Running : PlanStepState.Waiting) with
                {
                    AfterElsewhere = [.. after[n].Select(on => StepOfPlan(on, "a"))],
                });
        }
    }

    /// <summary>
    /// Three plans that wait on one, a chain of three and a pair whose addresses alternate, among eleven plans and tasks
    /// that nothing joins. A plan is as old as the task inside it, and one with none is the newest.
    /// </summary>
    private static void ConnectedWork(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Keeping the work in order.", NodeState.Running);
        foreach (var name in (string[])["Billing", "Search"])
        {
            AddOperated(world, new SpecialistPicture(name, SpecialistPhase.Active) { Goal = $"{name} are looked after." });
        }

        world.AddBoard("demo", "notes");

        MockTask Task(int n, int age)
        {
            var task = world.AddTask("demo", MockWorkflows.Light, Want(n), Scripts.Of(MockWorkflows.Light), 2, Minutes(age));
            world.Play(task);
            return task;
        }

        for (var n = 0; n < 6; n++)
        {
            Task(n, 20 + (35 * n));
        }

        // By plan number from 1: 2, 5 and 11 wait on 4; 6, 8 and 10 are a chain; 9 waits on 7.
        int[][] after = [[], [4], [], [], [4], [], [], [6], [7], [8], [4], [], [], []];
        // The minutes since each plan's first task began; 0 for a plan with none yet.
        int[] ages = [210, 0, 0, 90, 0, 165, 130, 0, 0, 0, 0, 55, 0, 5];
        for (var n = 0; n < after.Length; n++)
        {
            MockTask[] under = ages[n] == 0 ? [] : [Task(n + 6, ages[n])];
            world.AddPlan("demo", Want(n), finished: false, budget: (1_200, 20_000),
                Step("a", "**Built.** It is built and tested.", after[n].Length == 0 ? PlanStepState.Running : PlanStepState.Waiting, false, under) with
                {
                    AfterElsewhere = [.. after[n].Select(on => StepOfPlan(on, "a"))],
                });
        }
    }

    private static void Exports(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Preparing the yearly archive.", NodeState.Running);
        world.AddBoard("demo", "Board");
        var exports = AddOperated(world, new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Icon = "📤",
            Goal = "An interrupted export can resume without losing a row.",
        });
        world.Ask(exports, "Exports", "Should a resumed export include later corrections?",
            "An invoice may have changed since the export began.", "The yearly archive");
        AddOperated(world, new SpecialistPicture("Billing", SpecialistPhase.Active)
        {
            Icon = "🧾",
            Goal = "Each invoice is counted once.",
            Turning = true,
        });
        AddOperated(world, new SpecialistPicture("Reports", SpecialistPhase.Active)
        {
            Icon = "📊",
            Goal = "Report totals agree with the invoices.",
        });

        foreach (var n in (int[])[5, 9, 10])
        {
            world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(n), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(n)));
        }

        world.AddPlan("demo", "Invoice history", false, (1_200, 20_000),
            Step("a", "Keep each revision of an invoice.", PlanStepState.Running));
        world.ShownAs(plan => plan with { Icon = "🗂️" });
        world.AddPlan("demo", "Yearly archive", false, (0, 20_000),
            Step("a", "Export the invoices as they stood at year end.", PlanStepState.Waiting) with { AfterElsewhere = [StepOfPlan(1, "a")] });
        world.ShownAs(plan => plan with { Icon = "📦" });
        world.AddPlan("demo", "Audit trail", false, (0, 20_000),
            Step("a", "List the corrections to each invoice.", PlanStepState.Waiting) with { AfterElsewhere = [StepOfPlan(1, "a")] });
        world.ShownAs(plan => plan with { Icon = "🔍" });
    }

    private static void CrowdedRepository(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddDesk("demo", "Looking after a full repository.", NodeState.Running);
        string[] names = ["Billing", "Exports", "Imports", "Reports", "Search", "Alerts", "Ledger", "Mailer", "Backups", "Audits"];
        for (var n = 0; n < names.Length; n++)
        {
            var phase = n == 7 ? SpecialistPhase.Paused : SpecialistPhase.Active;
            AddOperated(world, new SpecialistPicture(names[n], phase) { Goal = $"{names[n]} are looked after.", Turning = n is 1 or 4 }, held => held.Paused = phase == SpecialistPhase.Paused);
        }

        world.AddBoard("demo", "notes");
        for (var n = 0; n < 9; n++)
        {
            var finished = n < 2;
            world.AddPlan("demo", $"{Want(n)}, in full", finished, budget: finished ? null : (1_200, 20_000),
                Step("a", "**Built.** It is built and tested.", finished ? PlanStepState.Done : PlanStepState.Running));
        }

        Workflow[] workflows = [MockWorkflows.Direct, MockWorkflows.Light, MockWorkflows.Reviewed];
        for (var n = 0; n < 16; n++)
        {
            var workflow = workflows[n % workflows.Length];
            // Two are played to their gates.
            world.AddTask("demo", workflow, Want(n), Scripts.Of(workflow), n is 3 or 7 ? 100 : 1 + (n % 4), Minutes(2 + n));
        }

        for (var n = 0; n < 3; n++)
        {
            Finished(world, "demo", MockWorkflows.Light, n + 3, Minutes(100 + (30 * n)), approve: n != 2);
        }
    }

    private static void RepositoryRows(MockWorld world)
    {
        foreach (var repository in new[] { "website", "mobile", "handbook", "tooling" })
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Idle.");
            world.AddTask(repository, MockWorkflows.Light, Want(0), Scripts.Of(MockWorkflows.Light), 2, Minutes(2));
        }

        // The second row of repositories: enough tasks in each for two circles of them, which makes it the wider.
        foreach (var repository in new[] { "payments-gateway", "ledger", "warehouse" })
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Idle.");
            for (var n = 0; n < 13; n++)
            {
                // Places go by age, so in the first of these the sixth to the eighth are neighbours on the outer circle.
                var waits = repository == "payments-gateway" && n is >= 5 and <= 7;
                world.AddTask(repository, MockWorkflows.Light, Want(n), Scripts.Of(MockWorkflows.Light), waits ? 100 : 1 + (n % 3), Minutes(60 - n));
            }
        }
    }

    private static void FiftyLive(MockWorld world)
    {
        string[] repositories = ["demo", "atlas"];
        foreach (var repository in repositories)
        {
            world.AddRepository(repository);
            world.AddDesk(repository, "Watching twenty-five tasks.", NodeState.Running);
        }

        var live = new List<MockTask>();
        for (var n = 0; n < 50; n++)
        {
            live.Add(Six(world, repositories[n % 2], n, 1 + (n % 9), Minutes(1 + n)));
        }

        // Twice a second one task moves on. One that has reached its gate is approved, and another begins in its place.
        var begun = 50;
        var done = new Queue<MockTask>();
        world.Every(TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(500), beat =>
        {
            var at = beat % live.Count;
            if (!live[at].Step(world.Clock))
            {
                live[at].Decide(true, "you", "", world.Clock);
                done.Enqueue(live[at]);
                if (done.Count > 40)
                {
                    world.Forget(done.Dequeue());
                }

                live[at] = Six(world, live[at].Repository, begun++, 1, TimeSpan.Zero - world.Elapsed);
            }

            return true;
        });
    }

    /// <summary>Each task has played to the check that stopped it, the output of which the readers turn into a report.</summary>
    private static void FailingChecks(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddTask("demo", MockWorkflows.Light, Want(0), Scripts.Of(MockWorkflows.Light, escalatesAt: "check", failingCheck: "test", checkOutput: MockOutput.TestFailed), 100, Minutes(30));
        world.AddTask("demo", MockWorkflows.Light, Want(1), Scripts.Of(MockWorkflows.Light, escalatesAt: "check", failingCheck: "build", checkOutput: MockOutput.BuildFailed), 100, Minutes(20));
        world.AddTask("demo", MockWorkflows.Light, Want(2), Scripts.Of(MockWorkflows.Light, escalatesAt: "check", failingCheck: "test", checkOutput: MockOutput.TestBrokenOff), 100, Minutes(10));

        // A fourth task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));

        world.AddUnchangedPass("demo", "test", "Demo.Tests.QueueTests.A_waiting_claim_is_granted_in_turn", Minutes(900));
        world.AddUnchangedPass("demo", "test", "Demo.Tests.QueueTests.A_waiting_claim_is_granted_in_turn", Minutes(45));
        world.AddUnchangedPass("demo", "test", "Demo.Tests.PageTests.The_page_is_drawn_again_when_the_feed_changes", Minutes(300));
    }

    private static void SlowChecks(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;
        var check = workflow.FindStep("check")!;
        var review = workflow.FindStep("review")!;

        List<Beat> slow =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Finish(implement, true, "Done.");
                task.Start(check);
                task.Record(new CheckResult
                {
                    StepId = check.Id, Attempt = task.Attempt(check), Name = "build", ExitCode = 0, Commit = "c1",
                    Rerun = new CheckRerun { Check = "build", Fault = "the build server stopped", First = "MSB4166: Child node exited prematurely.", Second = "" },
                    Slower = new SlowCheck(192_000, 74_000, []),
                });
                task.Record(new CheckResult
                {
                    StepId = check.Id, Attempt = task.Attempt(check), Name = "test", ExitCode = 0,
                    Output = "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 7 m - Demo.Tests.dll (net10.0)",
                    Slower = new SlowCheck(431_000, 185_000, []),
                });
                task.Finish(check, true, "pass");
                task.Start(review);
                task.Finish(review, true, "pass");
            },
        ];

        world.AddTask("demo", workflow, Want(0), slow, 100, Minutes(20));

        // A second task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", workflow, Want(1), Scripts.Of(workflow), 2, Minutes(2)));
    }

    /// <summary>
    /// A review drawn each way: passed with findings, failed with findings, unreported, and with no verdict. The last task's
    /// author reports it partly done.
    /// </summary>
    private static void Reports(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;
        var check = workflow.FindStep("check")!;
        var review = workflow.FindStep("review")!;
        var gate = workflow.FindStep("approve")!;

        // Each beat is 20 seconds after the one before, which gives the review its time.
        List<Beat> Reviewed(params Beat[] after) =>
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Touch(implement, "src/Export.cs");
                task.Finish(implement, true, "Done.");
                task.Start(check);
                task.Check(check, "test", passed: true);
                task.Finish(check, true, "pass");
                task.Start(review);
            },
            task =>
            {
                task.Record(new ToolCallStarted { StepId = review.Id, Attempt = task.Attempt(review), Tool = "test" });
                task.Record(new ToolCallFinished
                {
                    StepId = review.Id, Attempt = task.Attempt(review), Call = task.View.EventCount, ExitCode = 0,
                    Output = "Passed!  - Failed:     0, Passed:    88, Skipped:     0, Total:     88, Duration: 7 m - Demo.Tests.dll (net10.0)",
                });
            },
            _ => { },
            _ => { },
            task => task.Use(review, 48_000, 3_200),
            .. after,
        ];

        void Report(MockTask task, params Finding[] findings) =>
            task.Record(new ReportSent { StepId = review.Id, Attempt = task.Attempt(review), Findings = findings });

        List<Beat> passed = Reviewed(task =>
        {
            Report(task,
                new Finding(FindingKind.Unverified, "Resuming was not tried on a full disk", "No test fills the disk. The write of the offset could fail after the rows are written."),
                new Finding(FindingKind.FollowUp, "The importer has the same fault", "`Import.cs` keeps its offset in memory too."));
            task.Finish(review, true, "- unverified: Resuming was not tried on a full disk");
            task.Open(gate);
        });

        List<Beat> failed = Reviewed(task =>
        {
            Report(task,
                new Finding(FindingKind.ToFix, "A resumed export writes its last row twice", "`Export.Resume` starts at the offset of the last row written, not after it.\n\nStart at the offset plus one, and test a resume after one row."),
                new Finding(FindingKind.ToFix, "The offset file is never deleted", ""));
            task.Finish(review, false, "- to fix: A resumed export writes its last row twice\n- to fix: The offset file is never deleted");
            task.Back(workflow.Loops.First(l => l.From == review.Id));
            task.Start(implement);
        });

        List<Beat> unreported = Reviewed(task =>
        {
            task.Finish(review, true, "The export resumes where it stopped, and the tests cover a resume after one row and after none.\n\nThe importer keeps its offset in memory too, which is outside this task.");
            task.Open(gate);
        });

        List<Beat> unanswered = Reviewed(task =>
        {
            task.Record(new StepFinished
            {
                StepId = review.Id, Attempt = task.Attempt(review), Succeeded = false, NoAnswer = true,
                Result = "the provider failed: the connection was closed before an answer came",
            });
            task.Escalate(review, "The review gave no verdict.");
        });

        // An author that built only part of what was asked, and says so.
        List<Beat> partly =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
            },
            task => task.Use(implement, 61_000, 5_400),
            task =>
            {
                task.Touch(implement, "src/Export.cs");
                task.Record(new ReportSent
                {
                    StepId = implement.Id, Attempt = task.Attempt(implement), Verdict = ReportVerdict.PartlyDone,
                    Findings =
                    [
                        new Finding(FindingKind.ToFix, "A resume after a failed write is not built", "The offset is saved after the rows. A write that fails between the two repeats them."),
                        new Finding(FindingKind.Unverified, "The importer was not run", ""),
                        new Finding(FindingKind.FollowUp, "The offset file could live beside the export", ""),
                    ],
                });
                task.Finish(implement, true, "The export now resumes from the last row it wrote.\n\nResuming after a failed write is left undone: it needs the offset and the rows written together.");
                task.Start(check);
                task.Check(check, "test", passed: true);
                task.Finish(check, true, "pass");
                task.Start(review);
                task.Finish(review, true, "pass");
                task.Open(gate);
            },
        ];

        List<Beat>[] scripts = [passed, failed, unreported, unanswered, partly];
        for (var i = 0; i < scripts.Length; i++)
        {
            world.AddTask("demo", workflow, Want(i), scripts[i], scripts[i].Count, Minutes(60 - (10 * i)), budget: 100);
        }

        // A review that gave no verdict, whose agent suggests running it again.
        List<Beat> retry = Reviewed(task =>
        {
            task.Record(new ReportSent
            {
                StepId = review.Id, Attempt = task.Attempt(review), Findings = [],
                Suggestion = new SuggestedAct("retry", null, "The connection dropped; the code was not at fault"),
            });
            task.Record(new StepFinished
            {
                StepId = review.Id, Attempt = task.Attempt(review), Succeeded = false, NoAnswer = true,
                Result = "the provider failed: the connection was closed before an answer came",
            });
            task.Escalate(review, "The review gave no verdict.");
        });
        world.AddTask("demo", workflow, Want(scripts.Length), retry, retry.Count, Minutes(25), budget: 100);

        // An author that ran out of budget part-way, and suggests how much to add.
        List<Beat> short_ =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
            },
            task => task.Use(implement, 61_000, 5_400),
            task =>
            {
                task.Touch(implement, "src/Export.cs");
                task.Record(new ReportSent
                {
                    StepId = implement.Id, Attempt = task.Attempt(implement), Verdict = ReportVerdict.PartlyDone,
                    Findings = [new Finding(FindingKind.ToFix, "The importer is not changed", "")],
                    Suggestion = new SuggestedAct("add budget", 25_000, "The importer needs about this much"),
                });
                task.Finish(implement, true, "The export resumes. The importer is left.");
                task.GoOverBudget();
            },
        ];
        world.AddTask("demo", workflow, Want(scripts.Length + 1), short_, short_.Count, Minutes(15), budget: 50_000);

        // A task under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", workflow, Want(scripts.Length + 2), Scripts.Of(workflow), 2, Minutes(2)));
    }

    /// <summary>A plan with a task under way past its step's estimate, and one stopped at twice its estimate.</summary>
    private static void OverEstimate(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;

        MockTask Task(int n, long estimate, TimeSpan age, params Beat[] then)
        {
            var task = world.AddTask("demo", workflow, Want(n),
            [
                task =>
                {
                    task.Begin(expectedCost: estimate);
                    task.Start(implement);
                    task.Use(implement, 61_000, 5_400);
                },
                .. then,
            ], 100, age, budget: 200_000);
            task.OfPlan = "DEM-PL-1";
            return task;
        }

        var past = Task(2, 50_000, Minutes(8));
        var within = Task(3, 200_000, Minutes(4));
        var stopped = Task(9, 30_000, Minutes(20), task =>
        {
            task.Finish(implement, true, "The page shows progress. The check is next.");
            task.StopAtTwiceEstimate();
        });
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 400_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Running, false, past, within),
            Step("b", "**Upload progress.** The page shows progress while it uploads.", PlanStepState.Running, false, stopped),
            Step("c", "**The landing.** The record and the progress land.", PlanStepState.Waiting, gate: true) with { After = ["a", "b"] });
    }

    private static void AtProviderLimit(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;

        List<Beat> Stopped(TimeSpan? resetsIn) =>
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Use(implement, 42_000, 6_000);
                task.ReachProviderLimit(implement, resetsIn);
            },
        ];

        world.AddTask("demo", workflow, Want(0), Stopped(Minutes(160)), 100, Minutes(20));
        world.AddTask("demo", workflow, Want(1), Stopped(null), 100, Minutes(45));

        // A third task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", workflow, Want(2), Scripts.Of(workflow), 2, Minutes(2)));
    }

    /// <summary>
    /// Two tasks with friction of several kinds, in long and awkward text, one with none, and one whose log is not read.
    /// </summary>
    private static void WithFriction(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        var implement = workflow.FindStep("implement")!;
        var check = workflow.FindStep("check")!;
        var review = workflow.FindStep("review")!;

        List<Beat> rough =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                for (var i = 0; i < 3; i++)
                {
                    task.Record(new ToolCallRefused
                    {
                        StepId = implement.Id, Attempt = task.Attempt(implement), Tool = "test", Select = ["QueueTests"],
                        Reason = "The selection <b>QueueTests</b> names no test.\nName a test class or a method, made of letters, digits, '.' and '_'.",
                    });
                }

                var call = task.Record(new ToolCallStarted { StepId = implement.Id, Attempt = task.Attempt(implement), Tool = "build" });
                task.Record(new ToolCallFinished { StepId = implement.Id, Attempt = task.Attempt(implement), Call = call, ExitCode = -1, End = ToolCallFinished.TimedOut });
                task.Record(new FrictionReported
                {
                    StepId = implement.Id, Attempt = task.Attempt(implement),
                    Text = "The instructions name a file that is not there.\n\n# Not a heading\n[not a link](https://example.invalid)\n" + new string('x', 180) + "\n" + string.Join('\n', Enumerable.Range(1, 14).Select(i => $"line {i} of a long report")),
                });
                task.Use(implement, 42_000, 6_000);
                task.Touch(implement, "src/Queue.cs");
                task.Finish(implement, true, "Done.");
                task.Start(check);
                task.Check(check, "test", false, MockOutput.RerunFailed);
                task.Check(check, "test", true);
                task.Check(check, "build", true);
                task.Finish(check, true, "pass");
                task.Start(review);
                task.Finish(review, true, "pass\n\nOne thing to mend later: `Queue.Claim` holds the lock while it writes to <script>alert(1)</script> the log.");
                task.Record(new ResourceGranted { StepId = review.Id, Attempt = task.Attempt(review), Check = "build", Claim = new Dictionary<string, int> { ["cpus"] = 4 }, WaitedMs = 725_000 });
                task.Escalate(review, "The reviewer could not read the diff.");
                task.Record(new Retried { StepId = implement.Id, From = review.Id, By = "you" });
                task.Start(implement);
            },
        ];
        List<Beat> flaky =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Touch(implement, "src/Export.cs");
                task.Finish(implement, true, "Done.");
                task.Start(check);
                task.Check(check, "test", false, MockOutput.RerunFailed);
                task.Check(check, "build", false, MockOutput.BuildFailed);
                task.Check(check, "test", true);
                task.Check(check, "build", true);
                task.GoOverBudget();
            },
        ];

        world.AddTask("demo", workflow, Want(0), rough, 100, Minutes(90));
        world.AddTask("demo", workflow, Want(1), flaky, 100, Minutes(30), budget: 1_000);
        world.Play(world.AddTask("demo", workflow, Want(3), Scripts.Of(workflow), 2, Minutes(2)));
        world.AddUnread("demo", "20261124-0800-reviewed", "Line 14 of events.jsonl is not an event.");
        foreach (var (test, n) in MockOutput.RerunTests.Select((test, n) => (test, n)))
        {
            world.AddUnchangedPass("demo", "test", test, Minutes(45 + (200 * n)));
        }

        world.AddUnchangedPass("demo", "test", MockOutput.RerunTests[0], Minutes(900));
    }

    /// <summary>A piece of feedback in each state, in long and awkward text, one that cannot be read, and one task under way.</summary>
    private static void WithFeedback(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddFeedback(FeedbackKind.Friction, "I could not find where a task's budget is raised.", Minutes(4000), "demo", state: FeedbackState.Done);
        world.AddFeedback(FeedbackKind.DesignIdea, "Let the list of tasks be sorted by what each has spent.", Minutes(2900), "demo",
            state: FeedbackState.SetAside("The Usage page already shows it."));
        world.AddFeedback(FeedbackKind.Friction, "The gate's quoted passage is cut off before the part I need to read.", Minutes(1500), "demo",
            state: FeedbackState.TakenUp("SAL-TK-7"));
        world.AddUnreadFeedback();
        world.AddFeedback(FeedbackKind.DesignIdea,
            "A wider column.\n\n# Not a heading\n[not a link](https://example.invalid) <script>alert(1)</script>\n```\n" + new string('x', 180),
            Minutes(300));
        world.AddFeedback(FeedbackKind.Friction, "On the phone the toolbar pushes the task's name out of sight, and I have to scroll back up to see which task I decide.", Minutes(20), "demo",
            new FeedbackPlace
            {
                Address = "/plane?at=demo%2F20261125-0830-reviewed",
                Node = "demo/20261125-0830-reviewed",
                Selection = "Decline and archive",
                Focus = new FeedbackElement { Tag = "button", Classes = "danger ends", Label = "Decline" },
                ByButton = true,
                Plane = new FeedbackPlaneView { X = 120, Y = -40, Scale = 0.8 },
                Window = new FeedbackWindow { Width = 390, Height = 844 },
                Scheme = "dark",
                Area = new FeedbackArea
                {
                    Elements =
                    [
                        new FeedbackElement { Text = "Add a filter to the history page", Tag = "h2" },
                        new FeedbackElement { Shortcode = "SAL-TK-7", Text = "SAL-TK-7", Tag = "code", Classes = "address" },
                        new FeedbackElement { Text = "Decline", Tag = "button", Label = "Decline", Classes = "danger ends" },
                        new FeedbackElement { Tag = "button", Label = "Archive the task", Classes = "icon-button" },
                    ],
                    LeftOut = 3,
                },
            },
            picture: MadeUpPicture.Screen(390, 260));
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>One task approved and merged, and one approved whose merge is held because the checkout moved.</summary>
    private static void HeldMerge(MockWorld world)
    {
        world.AddRepository("demo");
        Finished(world, "demo", MockWorkflows.Reviewed, 1, Minutes(90), approve: true);
        world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(40))
            .Decide(true, "you", "Looks right.", MockWorld.Start - Minutes(40) + Minutes(20), holdMerge: true);

        // A third task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>A task whose first try wrote where it may not, and whose second kept its work with one file put back.</summary>
    private static void ScopeAndFiles(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed with
        {
            Steps = [.. MockWorkflows.Reviewed.Steps.Select(s => s.Id == "implement" ? s with { WriteScope = ["src/**", "tests/**/*.cs", "guide/export.md", "samples/**"] } : s)],
        };
        var implement = workflow.FindStep("implement")!;

        List<Beat> strayed =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                task.Touch(implement, "src/Export.cs");
                task.Record(new ScopeViolation { StepId = implement.Id, Attempt = task.Attempt(implement), Paths = ["docs/notes.md"] });
                task.Finish(implement, false, "scope violation: docs/notes.md");
                task.Start(implement);
                task.Touch(implement, "src/Export.cs");
                task.Touch(implement, "src/Export/Resume.cs");
                task.Touch(implement, "src/Export/Formats/CommaSeparatedValuesWithAHeaderRowAndQuotedFieldsWriterForResumedExports.cs");
                task.Touch(implement, "tests/ExportTests.cs");
                task.Record(new FilesPutBack { StepId = implement.Id, Attempt = task.Attempt(implement), Paths = ["README.md"] });
                task.Finish(implement, true, "The export resumes where it stopped.");
            },
        ];

        world.AddTask("demo", workflow, Want(2), strayed, 100, Minutes(12));

        // A second task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    private static void Toolbars(MockWorld world)
    {
        HeldMerge(world);
        var workflow = MockWorkflows.Reviewed;
        world.AddTask("demo", workflow, Want(4), Scripts.Of(workflow), 100, Minutes(30));
        world.AddTask("demo", workflow, Want(5), Scripts.Of(workflow, escalatesAt: "check"), 100, Minutes(20));
        world.AddTask("demo", workflow, Want(6), Scripts.Of(workflow, overBudgetAt: "review"), 100, Minutes(10));

        // Two beats leave its first step under way, where its process died.
        var stalled = world.AddTask("demo", workflow, Want(7), Scripts.Of(workflow), 2, Minutes(6));
        stalled.Driven = false;
        stalled.Record(new DriverDied());

        // Stays under way: the merge-held scene's own running task reaches its gate within seconds.
        world.AddTask("demo", workflow, Want(8), Scripts.Of(workflow), 2, Minutes(8));
    }

    /// <summary>A planning task whose author asked two choices, and waits for both before anything else runs.</summary>
    private static void PlannerAsks(MockWorld world)
    {
        world.AddRepository("demo");
        var write = MockWorkflows.Planning.FindStep("write")!;
        List<Beat> script =
        [
            task => task.Begin("DEM-PL-1"),
            task => task.Start(write),
            task =>
            {
                task.Offer(
                    write,
                    "Where should an export record how far it got?",
                    [
                        new("a", "Beside the export", "A progress file is written next to each export", "A move"),
                        new("b", "In the database", "Progress is a row that is updated as the export runs", "A migration"),
                    ],
                    "a",
                    meanwhile: false);
                task.Offer(
                    write,
                    "How long should a broken export stay resumable?",
                    [
                        new("a", "A day", "Older ones start over", "A setting"),
                        new("b", "For ever", "Nothing is cleared away", "A clean-up to write"),
                    ],
                    "a",
                    meanwhile: false);
                task.Use(write, 2400, 600);
                task.Finish(write, true, "Two choices are yours before the plan can be finished.", asking: true);
            },
        ];
        world.AddTask("demo", MockWorkflows.Planning, "Plan how a broken export is resumed", script, 100, Minutes(30));

        // A second task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>
    /// A planning task wrote its plan on a choice, as an earlier log has it, and is at its gate. The person has
    /// taken the other option, which only the planner can write into the plan.
    /// </summary>
    private static void AnswerNotInPlan(MockWorld world)
    {
        world.AddRepository("demo");
        var write = MockWorkflows.Planning.FindStep("write")!;
        var review = MockWorkflows.Planning.FindStep("review")!;
        var gate = MockWorkflows.Planning.FindStep("approve")!;
        long taken = 0;
        List<Beat> script =
        [
            task => task.Begin("DEM-PL-1"),
            task =>
            {
                task.Start(write);
                task.Say(write, "Reading the code around the export.");
            },
            task =>
            {
                task.Touch(write, "docs/salon/plans/DEM-PL-1-export.md");
                taken = task.Offer(
                    write,
                    "Where should an export record how far it got?",
                    [
                        new("a", "Beside the export", "A progress file is written next to each export", "A move"),
                        new("b", "In the database", "Progress is a row that is updated as the export runs", "A migration"),
                    ],
                    "a");
                task.Use(write, 2400, 600);
                task.Finish(write, true, "The plan is written on option a.");
            },
            task =>
            {
                task.Start(review);
                task.Say(review, "Reading the plan against what was asked.");
            },
            task =>
            {
                task.Use(review, 1500, 200);
                task.Finish(review, true, "Correct and complete.");
            },
            task => task.Open(gate),
            task => task.Take(taken, "b", "you"),
        ];
        world.AddTask("demo", MockWorkflows.Planning, "Plan how a broken export is resumed", script, 100, Minutes(30));

        // A second task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>
    /// Four tasks with a budget, each of which may be added to: at its gate, waiting to start, under way, and under way
    /// with a raise that is not yet recorded.
    /// </summary>
    private static void Budgets(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.Reviewed;
        world.AddTask("demo", workflow, Want(1), Scripts.Of(workflow), 100, Minutes(40), budget: 2_000_000);
        var queued = world.AddTask("demo", workflow, Want(2), Scripts.Of(workflow), 1, Minutes(3), budget: 2_000_000);
        queued.Record(new StartQueued { Running = 2, Limit = 2 });
        world.Play(world.AddTask("demo", workflow, Want(3), Scripts.Of(workflow), 2, Minutes(2), budget: 2_000_000));
        var held = world.AddTask("demo", workflow, Want(4), Scripts.Of(workflow), 2, Minutes(1), budget: 2_000_000);
        held.KeepRaise(500_000, "you");
        world.Play(held);
    }

    private static void KeptReply(MockWorld world)
    {
        world.AddRepository("demo");
        var write = MockWorkflows.Planning.FindStep("write")!;
        List<Beat> script =
        [
            task => task.Begin("DEM-PL-1"),
            task =>
            {
                task.Start(write);
                var offered = task.Offer(
                    write,
                    "Where should an export record how far it got?",
                    [
                        new("a", "Beside the export", "A progress file is written next to each export", "A move"),
                        new("b", "In the database", "Progress is a row that is updated as the export runs", "A migration"),
                    ],
                    "a");
                task.KeepTaken(offered, "b", "you");
                task.Say(write, "Writing the plan on option a meanwhile.");
            },
        ];
        world.AddTask("demo", MockWorkflows.Planning, "Plan how a broken export is resumed", script, 2, Minutes(5));

        // A second task is under way, so that the scene moves as the others do.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2)));
    }

    /// <summary>
    /// Four plans that run no task: one checking after <c>main</c> moved, one whose next step waits for a free place, one
    /// whose owner waits for the usage limit, one stopped by a failed check.
    /// </summary>
    private static void QuietPlans(MockWorld world)
    {
        world.AddRepository("demo");

        world.AddPlan("demo", "The tests run faster", finished: false, budget: (1_200, 20_000),
            Step("a", "**Builds are shared.** Two checks of one commit build once.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Commands run inside the test.** A test runs a command in its own process.", PlanStepState.Waiting) with { After = ["a"], Next = PlanActivity.Next },
            Step("c", "**Slow tests are named.** The run says which tests are slow.", PlanStepState.Waiting) with { After = ["a"], Next = PlanActivity.Next },
            Step("d", "**Landing.** The faster tests land.", PlanStepState.Waiting, gate: true) with { After = ["b", "c"] });
        world.Doing(new(PlanDoingKind.Checking, "Checking after main moved")
        {
            State = "Checking", Check = "test", Since = MockWorld.Start.AddMinutes(-2), Tip = "Commit 59e2620",
            Next = [new("b", "Commands run inside the test"), new("c", "Slow tests are named")],
        });

        world.AddPlan("demo", "Webhooks are kept", finished: false, budget: (300, 20_000),
            Step("a", "**Webhooks are stored.** A webhook is kept before it is sent.", PlanStepState.Done, false, Merged(world, 5, 170)),
            Step("b", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Waiting) with { After = ["a"], Next = "No free place" },
            Step("c", "**Landing.** The webhooks land.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
        world.Doing(new(PlanDoingKind.Waiting, "Waiting for a free place") { State = "No free place", Cause = WaitCause.FreePlace, Next = [new("b", "Webhooks are retried")], Tip = "4 tasks may run at once" });

        world.AddPlan("demo", "Reports are cached", finished: false, budget: (500, 20_000),
            Step("a", "**Reports are keyed.** A report has a key of what it was made from.", PlanStepState.Done, false, Merged(world, 7, 160)),
            Step("b", "**Reports are cached.** A report made before is read back.", PlanStepState.Waiting) with { After = ["a"], Next = "Owner's brief" });
        world.Doing(new(PlanDoingKind.Waiting, "The owner waits for the usage limit")
        {
            State = PlanDoing.UsageLimit, Cause = WaitCause.UsageLimit, OwnerAtLimit = true, Resumes = MockWorld.Start.AddHours(2), Next = [new("b", "Reports are cached")],
        });

        world.AddPlan("demo", "Old logs are removed", finished: false, budget: (900, 20_000),
            Step("a", "**Logs are dated.** A log carries the day it was made.", PlanStepState.Done, false, Merged(world, 6, 190)),
            Step("b", "**Old logs are removed.** A log older than a month is removed.", PlanStepState.Waiting) with { After = ["a"] });
        world.Doing(new(PlanDoingKind.Stopped, "test failed on the plan's branch") { OwnerMends = true });
        world.ShownAs(plan => plan with { FailedChecks = [new PlanFailedCheckView(BranchFailure.AfterTask, "test", "867d7771a2b3")] });
    }

    /// <summary>A queue into main: a plan at its head mends a conflict, and a plan and a task wait behind it.</summary>
    private static void MergeQueueScene(MockWorld world)
    {
        world.AddRepository("demo");

        world.AddPlan("demo", "Webhooks are kept", finished: false, budget: (900, 20_000),
            Step("a", "**Webhooks are stored.** A webhook is kept before it is sent.", PlanStepState.Done, false, Merged(world, 5, 170)),
            Step("b", "**Landing.** The webhooks land.", PlanStepState.Waiting, gate: true) with { After = ["a"] });

        world.AddPlan("demo", "Reports are cached", finished: false, budget: (500, 20_000),
            Step("a", "**Reports are keyed.** A report has a key of what it was made from.", PlanStepState.Done, false, Merged(world, 7, 160)),
            Step("b", "**Landing.** The cached reports land.", PlanStepState.Waiting, gate: true) with { After = ["a"] });

        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 3, Minutes(12));
        var mend = world.AddTask("demo", MockWorkflows.Reviewed, "Mend the merge of main into dem/pl-1", Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(4));
        mend.OfPlan = "DEM-PL-1";
        world.Play(mend);
        world.Queue("demo", "main", "mending", "DEM-PL-1", "DEM-PL-2", export.TaskId);
    }

    /// <summary>The repository's Desk with two plans beneath it: one ended, one with steps done, under way, ready and waiting.</summary>
    private static void Plans(MockWorld world, bool awaitsTurn)
    {
        world.AddRepository("demo");

        world.AddPlan("demo", "The importer reads dates", finished: true, budget: null,
            Step("a", "**Dates in three forms.** The importer reads a date in any of three forms.", PlanStepState.Done, false, Merged(world, 1, 600)),
            Step("b", "**Unread dates are reported.** A date it cannot read is reported with its line.", PlanStepState.Done, false, Merged(world, 8, 560), Merged(world, 10, 530)) with { After = ["a"] },
            Step("c", "**The new dates.** The importer's dates land.", PlanStepState.Done, gate: true) with { After = ["b"] });

        var export = world.AddTask("demo", MockWorkflows.Titled, Want(2), Scripts.Of(MockWorkflows.Titled), 4, Minutes(6));
        var progress = world.AddTask("demo", MockWorkflows.Titled, Want(9), Scripts.Of(MockWorkflows.Titled, failsOnce: "review"), 9, Minutes(9));
        var stopped = Merged(world, 6, 120);
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**A totals row.** The report has a totals row.", PlanStepState.Done, false, Merged(world, 5, 170)),
            Step("c", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, stopped, export) with
            {
                After = ["a"],
                Parts =
                [
                    Step("c.1", "**Find the break.** A broken export is found where it stopped.", PlanStepState.Done, false, stopped) with { By = Addresses.Parse(stopped.Shortcode) },
                    Step("c.2", "It is taken up from there.", PlanStepState.Running, false, export),
                ],
            },
            Step("d", "**Upload progress.** The page shows progress while it uploads.", PlanStepState.Running, false, progress) with { After = ["b"] },
            Step("e", "**First landing.** The record and the resuming land.", PlanStepState.Waiting, gate: true) with { After = ["c", "d"] },
            Step("f", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Waiting) with { After = ["e"] },
            Step("g", "The cache is bounded.", PlanStepState.Dropped) with { After = ["e"], Dropped = true },
            Step("h", "**Last landing.** The rest lands.", PlanStepState.Waiting, gate: true) with { After = ["f", "g"] });
        world.CheckingLanding("e", awaitsTurn);
        world.LeaveOwnerNote("demo", "DEM-PL-2", "Resuming and progress both write the export's record.\nLand c before d where they meet.\n\n- Dropped: resuming from the last whole row. A row may be half written.\n- Watch `src/Salon.Exports/Resume/`: its tests need a broken file.");

        Finished(world, "demo", MockWorkflows.Direct, 3, Minutes(300), approve: true);
        world.Play(world.AddTask("demo", MockWorkflows.Light, Want(11), Scripts.Of(MockWorkflows.Light), 2, Minutes(2)));
        world.Play(export);
        world.Play(progress);

        // Oldest first: each commit goes above the ones before it.
        world.Commit("demo", "Read me says how to run the exports", "Robin Vale", null);
        world.Commit("demo", "[DEM-PL-2 plan] The export may be resumed", "Robin Vale", "DEM-PL-2");
        world.Commit("demo", $"[{stopped.Shortcode} DEM-PL-2c.1 implement·1] A broken export is found where it stopped", "salon", stopped.Shortcode);
        world.Commit("demo", "[DEM-TK-999 outcome] A task that is no longer listed", "salon", "DEM-TK-999");
        world.Commit("demo", $"[{export.Shortcode} DEM-PL-2c.2 implement·1] It is taken up from there, shown whole: src/Salon.Exports/Resume/BrokenExportResumptionCoordinator.cs", "salon", export.Shortcode);
    }

    private static void ChecksPlan(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddPlan("demo", "The tests run faster", finished: false, budget: (1_200, 20_000),
            Step("a", "**Builds are shared.** Two checks of one commit build once.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Landing.** The faster tests land.", PlanStepState.Waiting, gate: true) with { After = ["a"] });
    }

    /// <summary>A landing's checks part way: two carried, two passed, an advisory one failed, one running and one left.</summary>
    private static void LandingChecks(MockWorld world)
    {
        ChecksPlan(world);
        world.CheckingLanding("b", awaitsTurn: false);
        world.ShowRun(new PlanChecksRun("867d7771a2b3", BranchFailure.ForLanding,
        [
            new PlanCheckRow("format", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("format", "59e2620f13aa", 3) },
            new PlanCheckRow("lint", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("lint", "4c1f09d2e7b8", 1) { Task = "DEM-TK-4" } },
            new PlanCheckRow("build", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 74_000, KeptFromBefore = true },
            new PlanCheckRow("test", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 185_000 },
            new PlanCheckRow("browser", PlanCheckState.Failed)
            {
                Advisory = AdvisedOutcome.Failed,
                KeptFromBefore = true,
                ExitCode = 1,
                DurationMs = 251_000,
                Output = MockOutput.TestFailed,
                Report = new FailureReport("Failed: 1 of 12 tests.\nDemo.Tests.PageTests.The_queue_page_shows_each_waiting_claim_in_the_order_it_will_be_granted", "1 test failed"),
            },
            new PlanCheckRow("process", PlanCheckState.Running),
            new PlanCheckRow("slow", PlanCheckState.ToRun),
        ])
        {
            Gate = "b",
            At = MockWorld.Start.AddMinutes(-3),
        });
    }

    /// <summary>A landing's checks that ended with a failed check, which ran twice, and one left unrun.</summary>
    private static void LandingFailed(MockWorld world)
    {
        ChecksPlan(world);
        world.Doing(new(PlanDoingKind.Stopped, "test failed for the landing at b") { OwnerMends = true });
        world.ShowRun(new PlanChecksRun("867d7771a2b3", BranchFailure.ForLanding,
        [
            new PlanCheckRow("build", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 74_000 },
            new PlanCheckRow("test", PlanCheckState.Failed)
            {
                ExitCode = 1,
                DurationMs = 431_000,
                Output = MockOutput.TestFailed,
                Report = new FailureReport("Failed: 1 of 88 tests.\nDemo.Tests.QueueTests.A_waiting_claim_is_granted_in_turn", "1 test failed"),
                Rerun = new CheckRerun { Check = "test", First = MockOutput.TestFailed, Second = MockOutput.TestFailed },
            },
            new PlanCheckRow("process", PlanCheckState.ToRun),
        ])
        {
            Gate = "b",
            At = MockWorld.Start.AddMinutes(-1),
            End = PlanRunEnd.Failed,
        });
    }

    /// <summary>A landing that waits for approval, with one check carried and one skipped: nothing ran on its commit.</summary>
    private static void LandingSkipped(MockWorld world)
    {
        ChecksPlan(world);
        var carried = new CarriedCheck("build", "59e2620f13aa", 2);
        world.ShowRun(new PlanChecksRun("867d7771a2b3", BranchFailure.ForLanding,
        [
            new PlanCheckRow("build", PlanCheckState.Carried) { CarriedBy = carried },
            new PlanCheckRow("test", PlanCheckState.Skipped),
        ])
        {
            Gate = "b",
            At = MockWorld.Start.AddMinutes(-2),
            End = PlanRunEnd.Passed,
        });
        world.ShownAs(plan => plan with
        {
            Landing = new PlanLandingView("b", "**Landing.** The faster tests land.", "867d7771a2b3", true, false)
            {
                Carried = new CarriedRun("867d7771a2b3", [carried], true) { Skipped = ["test"] },
            },
            Steps = [.. plan.Steps.Select(s => s.Gate ? s with { State = PlanStepState.Running } : s)],
        });
    }

    /// <summary>A landing the person approved that the checkout refused: three of the folder's changes, with long paths, stand in its way.</summary>
    private static void LandingRefused(MockWorld world)
    {
        ChecksPlan(world);
        var refusal = new LandingRefusal("b", "Your local changes to the following files would be overwritten by merge.",
            ["src/Salon.Engine/PlanLandings.cs", "src/Salon.Core/PlanRun.cs", "tests/Salon.Engine.Tests/PlanMovesTests.cs"]);
        world.ShownAs(plan => plan with
        {
            Landing = new PlanLandingView("b", "**Landing.** The faster tests land.", "0a1b2c3d4e5f", true, true) { Refused = refusal },
            Doing = new(PlanDoingKind.Stopped, $"Landing at b approved, not merged. {refusal.Clears}"),
            Steps = [.. plan.Steps.Select(s => s.Gate ? s with { State = PlanStepState.Running } : s)],
        });
    }

    /// <summary>A gate shown again after the plan's branch was changed by hand under an approval.</summary>
    private static void LandingAsksAgain(MockWorld world)
    {
        ChecksPlan(world);
        world.ShownAs(plan => plan with
        {
            AsksAgain = new WithdrawnApproval("b", MockWorld.Start.AddMinutes(-40), AsksAgainWhy.MovedByHand),
            Landing = new PlanLandingView("b", "**Landing.** The faster tests land.", "867d7771a2b3", true, false),
            Steps = [.. plan.Steps.Select(s => s.Gate ? s with { State = PlanStepState.AtGate } : s)],
        });
    }

    /// <summary>A plan on its way back to a gate that was approved: its landing is checked again, and none is shown yet.</summary>
    private static void LandingOnItsWayBack(MockWorld world)
    {
        ChecksPlan(world);
        world.CheckingLanding("b", awaitsTurn: false);
        world.ShownAs(plan => plan with { AsksAgain = new WithdrawnApproval("b", MockWorld.Start.AddMinutes(-40), AsksAgainWhy.LandingFailed) });
    }

    private static void StalledPlan(MockWorld world)
    {
        world.AddRepository("demo");
        // Two beats leave its first step under way.
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(6));
        task.Driven = false;
        task.OfPlan = "DEM-PL-1";
        task.Record(new DriverDied());
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, task) with { After = ["a"] },
            Step("c", "**The landing.** The record and the resuming land.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
    }

    /// <summary>
    /// A running plan for its shape: c and d each come after both a and b, and the gate comes after d directly as
    /// well as after e, which is a row below d. A second plan waits on it and is waited on: its b comes after d of the
    /// first, and e of the first after its a. The first's owner is taking a turn and the second's waits on the person.
    /// </summary>
    private static void PlanTree(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        var progress = world.AddTask("demo", MockWorkflows.Reviewed, Want(9), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(4));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**A totals row.** The report has a totals row.", PlanStepState.Done, false, Merged(world, 5, 170), Merged(world, 6, 150)),
            Step("c", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export) with { After = ["a", "b"] },
            Step("d", "**Upload progress.** The page shows progress while it uploads.", PlanStepState.Running, false, Merged(world, 8, 90), progress) with { After = ["a", "b"] },
            Step("e", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Waiting) with { After = ["c"], AfterElsewhere = [StepOfPlan(2, "a")] },
            Step("f", "**The landing.** The export and its page land.", PlanStepState.Waiting, gate: true) with { After = ["d", "e"] });
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done, false, Merged(world, 10, 130)),
            Step("b", "**Progress is shown.** The list shows how far each export got.", PlanStepState.Waiting) with { After = ["a"], AfterElsewhere = [StepOfPlan(1, "d")] },
            Step("c", "**The page lands.** The list lands.", PlanStepState.Waiting, gate: true) with { After = ["b"] });

        // The first plan's owner is taking a turn; the second's has asked something.
        var (first, second) = (new Address("DEM", Addresses.Plan, 1), new Address("DEM", Addresses.Plan, 2));
        var busy = WorldView.PlanNodeId("demo", first);
        world.MayTalkTo(busy);
        world.Say(busy, $"Owner of {first}", "The broken exports are next.");
        world.BeginTurn(busy);
        var asking = WorldView.PlanNodeId("demo", second);
        world.MayTalkTo(asking);
        world.Ask(asking, $"Owner of {second}", "Should the list show exports that failed?", "The step does not say.", "b");

        world.Play(export);
        world.Play(progress);
    }

    /// <summary>Two running plans whose first steps are both done, the second's after the first's: that link is complete.</summary>
    private static void CompleteLink(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export) with { After = ["a"] },
            Step("c", "**The landing.** The export lands.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done, false, Merged(world, 10, 130)) with { AfterElsewhere = [StepOfPlan(1, "a")] },
            Step("b", "**The page lands.** The list lands.", PlanStepState.Waiting, gate: true) with { After = ["a"], AfterElsewhere = [StepOfPlan(1, "b")] });
        world.Play(export);
    }

    private static void EscalationInChat(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting for the person.", NodeState.Waiting);
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (60_000, 60_000),
            Step("a", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Waiting, false));
        world.Play(task);
        world.Say(desk, "Desk", "The plan has used its budget, and I cannot add to it. It is yours to settle.");
        world.Say(desk, "Desk", "The branch check passed on the second run, so the earlier failure is cleared.", outcome: new MessageActOutcome(ActOutcomeKind.Confirmed, "The failure was a busy machine, and the second run passed."));
        world.Say(desk, "Desk", "Step b was merged before the plan ran out of budget.", outcome: new MessageActOutcome(ActOutcomeKind.Unanswered));
        world.Escalate(
            "budget:plan:suggested",
            Escalations.Budget,
            "The plan has used its budget with step a not done.",
            Escalations.User,
            "Step a needs more budget",
            new SuggestedAct("add budget", 25_000, "The review found two gaps, and fixing them needs about this much."));
        world.Escalate("branch:task:867d7771a2b3", Escalations.Branch, "A check failed on the plan's branch.", Escalations.User, "A check fails");
    }

    private static void EscalationsWithoutCommands(MockWorld world)
    {
        world.AddRepository("demo");
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(0), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(2));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (60_000, 60_000),
            Step("a", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Waiting, false));
        world.Play(task);
        world.Escalate("budget:plan", Escalations.Budget, "The plan has used its budget. Run `salon plan budget 20000` to add to it.", Escalations.User);
        world.Escalate(
            "budget:plan:suggested",
            Escalations.Budget,
            "The plan has used its budget with step a not done. Half of the rest is the review, which found two gaps.",
            Escalations.User,
            "Step a needs more budget",
            new SuggestedAct("add budget", 25_000, "The review found two gaps, and fixing them needs about this much."));
    }

    private static void LongText(MockWorld world)
    {
        world.AddRepository("demo");
        var workflow = MockWorkflows.LongRole;
        var implement = workflow.FindStep("implement")!;
        var script = Scripts.Of(workflow);

        // The fourth beat is the end of the author's step.
        script[3] = task =>
        {
            task.Use(implement, 42_000, 6_000);
            task.Finish(implement, true, LongTexts.Result);
        };

        // Six beats: the author has ended, the checks have passed and the review is about to begin.
        var export = world.AddTask("demo", workflow, LongTexts.Description, script, 6, Minutes(8));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 200_000),
            Step("a", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export),
            Step("b", "**The landing.** The resuming lands.", PlanStepState.Waiting, gate: true) with { After = ["a"] });
        world.Escalate("branch:task:867d7771a2b3", Escalations.Branch, LongTexts.Escalation);
        world.Play(export);
    }

    /// <summary>Forks, open and answered, that hold a Desk's and a Specialist's proposals and a plan's steps and parts.</summary>
    private static void HeldByFork(MockWorld world)
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Waiting on you.", NodeState.AwaitingHuman);
        string Put(string address, string question) => world.Addressed(desk, world.Offer(desk, "Desk", question,
            [
                new("record", "From the record", "The export reads where it stopped", "A retry"),
                new("again", "From the start", "The export begins again", "A retry"),
            ],
            "record", "The record exists for this.", "A long export is lost.", proceedsMeanwhile: false), address);

        var open = new ForkWait(Put("DEM-FK-1", "How should a broken export resume?"), desk, "");
        var answered = new ForkWait(Put("DEM-FK-2", "Which store holds the record?"), desk,
            "answered; the agent has still to act on the answer, and no turn is coming: its turn failed");

        world.Holds(desk, world.Propose(desk, "Desk", "Resume a broken export", "SAL-PR-1", ProposalState.Open), open);
        world.Holds(desk, world.Propose(desk, "Desk", "Retry a refused upload", "SAL-PR-2", ProposalState.Waiting), open);
        world.Holds(desk, world.Propose(desk, "Desk", "Keep the record with the export", "SAL-PR-3", ProposalState.Waiting), answered);
        // Held both ways: what it waited on ended unmerged, and a fork holds it too.
        world.Holds(desk, world.Propose(desk, "Desk", "Show the export's progress", "SAL-PR-4", ProposalState.Held, waits: ["DEM-TK-6"], heldWhy: "DEM-TK-6 was declined"), open);

        var specialist = world.AddSpecialist("demo", new SpecialistPicture("Exports", SpecialistPhase.Active)
        {
            Goal = "Exports finish, and one that breaks is taken up where it stopped.",
            Progress = "Resuming works for invoices. Statements are left.",
        });
        var statements = world.Addressed(specialist, world.Offer(specialist, "Exports", "Are statements one export or one for each month?",
            [
                new("one", "One export", "A statement resumes as a whole", "A long retry"),
                new("month", "One a month", "A month resumes by itself", "More records"),
            ],
            "month", "A broken month costs little.", "Statements are cut in the wrong places.", proceedsMeanwhile: false), "DEM-FK-3");
        world.Holds(specialist, world.Propose(specialist, "Exports", "Plan the statement exports", "SAL-PR-5", ProposalState.Waiting), new ForkWait(statements, specialist, ""));

        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Ready) with { After = ["a"], Forks = [open] },
            Step("c", "**The record is kept.** It is stored beside the export.", PlanStepState.Waiting) with { After = ["b"], Forks = [answered] },
            Step("d", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Waiting) with
            {
                Parts =
                [
                    Step("d.1", "**The failure is kept.**", PlanStepState.Ready) with { Forks = [open, answered] },
                    Step("d.2", "**It is tried again.**", PlanStepState.Waiting),
                ],
            });
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**First landing.** The list lands.", PlanStepState.AtGate, gate: true) with { After = ["a"] });
        world.HoldLanding(open);
        world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(9)).HeldBy(open);
        world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 200, Minutes(30)).HeldBy(answered);
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(3), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(3)));
    }

    /// <summary>A running plan at its first gate: c comes after the done a and d after nothing, and the gate holds both.</summary>
    private static void HeldByGate(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**First landing.** The record lands.", PlanStepState.AtGate, gate: true) with { After = ["a"] },
            Step("c", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Held) with { After = ["a"], HeldBy = "b" },
            Step("d", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Held) with { HeldBy = "b" },
            Step("e", "**Upload progress.** The page shows progress while it uploads.", PlanStepState.Waiting) with { After = ["c"] },
            Step("f", "**Last landing.** The rest lands.", PlanStepState.Waiting, gate: true) with { After = ["d", "e"] });
        // A task of no plan, under way, so that the scene moves.
        world.Play(world.AddTask("demo", MockWorkflows.Reviewed, Want(1), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(3)));
    }

    /// <summary>A running plan of 20 steps, its first gate landed and its choice m asked, beside one of 3 steps.</summary>
    private static void PlanSteps(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        var failure = new StepFailure("u", "The export stops half way on a phone.", "Alex", "page", 41, MockWorld.Start.AddHours(1));
        PlanStepView Work(string letter, string title, PlanStepState state, params string[] after) =>
            Step(letter, $"**{title}.** {title}, and what reads it is changed with it.", state) with { After = after };
        PlanStepView Gate(string letter, string title, PlanStepState state, params string[] after) => Work(letter, title, state, after) with { Gate = true };

        world.AddPlan("demo", "Exports take one shape", finished: false, budget: (1_200, 200_000),
            Work("a", "Exports record progress", PlanStepState.Done),
            Work("b", "The record is kept beside the export", PlanStepState.Done, "a"),
            Gate("c", "The record lands", PlanStepState.Done, "b"),
            Work("d", "Broken exports resume", PlanStepState.Running, "c") with { TaskIds = [export.TaskId] },
            Work("e", "Resuming is tried against a real provider", PlanStepState.Ready, "c") with { Spends = true },
            Work("f", "Records are cleared", PlanStepState.Waiting, "d", "e", "m") with { AfterChoices = ["m"] },
            Work("g", "Try it on a phone", PlanStepState.Waiting, "c") with { Human = true, YourTurn = true, MayMark = true },
            Work("h", "A statement of many months, each of them long enough to break on its own, is taken up at the month where it stopped and not from the first of them", PlanStepState.Waiting, "d"),
            Work("i", "The page says how far an export got", PlanStepState.Waiting, "f", "g", "h"),
            Gate("j", "Resuming lands", PlanStepState.Waiting, "i"),
            Work("k", "Reports are resumed too", PlanStepState.Waiting, "j") with { AfterElsewhere = [StepOfPlan(2, "a")] },
            Work("l", "Uploads are resumed too", PlanStepState.Waiting, "j") with { AfterWhole = [new Address("DEM", Addresses.Plan, 2)] },
            Work("n", "Webhooks are retried", PlanStepState.Waiting, "k"),
            Work("o", "The manual says how", PlanStepState.Waiting, "l"),
            Work("p", "The cache is bounded", PlanStepState.Dropped, "j") with { Dropped = true },
            Work("q", "Old records are read", PlanStepState.Waiting, "n"),
            Gate("r", "The rest lands", PlanStepState.Waiting, "o", "p", "q"),
            Work("s", "Read the manual's new page", PlanStepState.Waiting, "r") with { Human = true },
            Work("t", "Say which exports to keep", PlanStepState.Waiting) with { Human = true },
            Work("u", "Resume an export by hand", PlanStepState.Failed, "c") with { Human = true, MayMark = true, Standing = failure, Failures = [failure] });
        world.Asking(new GateChoice("m", "How long is a record kept?",
        [
            new("a", true, "A week", "Older records are cleared each night", "A setting"),
            new("b", false, "For ever", "Nothing is cleared", "A clean-up to write"),
        ])
        {
            Text = "**How long is a record kept?**",
        }, "f");
        world.AddPlan("demo", "The page shows exports", finished: false, budget: (300, 10_000),
            Step("a", "**Exports are listed.** The page lists each export.", PlanStepState.Done, false, Merged(world, 10, 130)),
            Step("b", "**Progress is shown.** The list shows how far each export got.", PlanStepState.Ready) with { After = ["a"] },
            Step("c", "**The page lands.** The list lands.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
        world.Play(export);
    }

    /// <summary>
    /// A running plan at a gate that quotes one passage, names another that is not there and asks three choices, the
    /// last of them of ticks, and that asks a fourth away from the gate. Its owner's conversation holds the choices.
    /// </summary>
    private static void GateAsks(MockWorld world) => GateAsks(world, []);

    /// <summary>
    /// gate-asks, its gate after two steps whose tasks chose pictures, one of them removed since, and whose author
    /// and reviewer left findings, with the diff the landing brings.
    /// </summary>
    private static void LandingShows(MockWorld world)
    {
        GateAsks(world, Step("i", "**The export shows.** The page shows how far an export got.", PlanStepState.Done) with { After = ["a"] });
        // Recorded as kept, and no longer there.
        const string removed = "1-1-2.png";
        var record = Picturing(world, 5, 150,
            [new("1-1-1.png", "/exports", "home", 1440, 900, false), new(removed, "/exports?id=7", "home", 1440, 900, false)],
            [new("1-1-1.png", "The list of exports"), new(removed, "One export")],
            [new(FindingKind.Unverified, "A resume was not tried on a large export", "No export of that size is at hand here.")],
            [],
            removed);
        var page = Picturing(world, 6, 90,
            [new("1-1-1.png", "/exports", "home", 390, 844, true)],
            [new("1-1-1.png", "The progress, on a phone in dark")],
            [new(FindingKind.FollowUp, "The old progress bar is still drawn elsewhere", "The import page has its own.")],
            [new(FindingKind.ToFix, "The progress bar has no spoken name", "A screen reader says only that it is a progress bar.")],
            null);
        world.ShownAs(shown => shown with
        {
            Landing = shown.Landing! with
            {
                Carried = new CarriedRun(shown.Landing.Commit, [new CarriedCheck("build", "59e2620f13aa", 2)], false) { Skipped = ["test"] },
                LeftOut = ["slow"],
            },
        });
        var plan = new Address("DEM", Addresses.Plan, 1);
        world.Lands("demo", plan, "b",
            [new($"{plan}a", record.TaskId, record.TaskId), new($"{plan}i", page.TaskId, page.TaskId)],
            """
            diff --git a/src/Export/Progress.cs b/src/Export/Progress.cs
            new file mode 100644
            --- /dev/null
            +++ b/src/Export/Progress.cs
            @@ -0,0 +1,3 @@
            +namespace Demo.Export;
            +
            +public sealed record Progress(string Export, int Row);
            diff --git a/src/Web/Exports.razor b/src/Web/Exports.razor
            --- a/src/Web/Exports.razor
            +++ b/src/Web/Exports.razor
            @@ -1,2 +1,2 @@
             <h1>Exports</h1>
            -<p>Running</p>
            +<p>Running, row @progress.Row of the export that was started last, and written after each batch of five hundred rows</p>

            """.ReplaceLineEndings("\n"));
    }

    /// <summary>A task whose author and reviewer reported, the author choosing pictures to show, merged into the plan's branch.</summary>
    private static MockTask Picturing(
        MockWorld world, int n, int minutes, LookPicture[] pictures, ChosenPicture[] shown, Finding[] authors, Finding[] reviewers, string? removed)
    {
        var workflow = MockWorkflows.Reviewed;
        var (implement, check, review) = (workflow.FindStep("implement")!, workflow.FindStep("check")!, workflow.FindStep("review")!);
        List<Beat> script =
        [
            task =>
            {
                task.Begin();
                task.Start(implement);
                var attempt = task.Attempt(implement);
                var call = task.Record(new ToolCallStarted { StepId = implement.Id, Attempt = attempt, Tool = ToolCommands.Look, Select = [.. pictures.Select(picture => picture.Page)] });
                task.Record(new ToolCallFinished { StepId = implement.Id, Attempt = attempt, Call = call, ExitCode = 0, End = ToolCallFinished.Completed, Output = $"Took {pictures.Length} pictures.", DurationMs = 8_200, Pictures = pictures });
                task.Record(new ReportSent { StepId = implement.Id, Attempt = attempt, Verdict = ReportVerdict.Done, Findings = authors, Shown = shown });
                task.Finish(implement, true, "Done as the step asks.");
                task.Start(check);
                task.Check(check, "build", true);
                task.Finish(check, true, "The check passed.");
                task.Start(review);
                task.Record(new ReportSent { StepId = review.Id, Attempt = task.Attempt(review), Findings = reviewers });
                task.Finish(review, true, "The work does what was asked.");
                task.Open(workflow.FindStep("approve")!);
            },
        ];
        var made = world.AddTask("demo", workflow, Want(n), script, 1, Minutes(minutes));
        made.Decide(true, "you", "", MockWorld.Start - Minutes(minutes) + Minutes(20));
        foreach (var picture in pictures.Where(picture => picture.Name != removed))
        {
            var narrow = picture.Width < 640;
            world.Keeps("demo", made.TaskId, picture.Name, MadeUpPicture.Screen(narrow ? 390 : 720, narrow ? 844 : 450));
        }

        return made;
    }

    private static void GateAsks(MockWorld world, params PlanStepView[] between)
    {
        world.AddRepository("demo");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            [
                Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
                .. between,
                Step("b", "**First landing.** The record lands.", PlanStepState.AtGate, gate: true) with { After = [between is [.., var last] ? last.Letter : "a"] },
                Step("f", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Waiting),
            ]);
        world.Quoting(
            new GateQuote("`docs/export.md`, \"What a record holds\"",
                "A record names the export and the last row written:\n\n- `export`: the export's id\n- `row`: the last row written, counted from **one**\n\nA record is written after each batch of 500 rows, so a broken export repeats at most one batch.",
                true),
            new GateQuote("account of DEM-PL-1a", "", false));
        world.AskingAtGate(
            new GateChoice("c", "How long is a record kept?",
            [
                new("a", true, "A week", "Older records are cleared each night", "A setting"),
                new("b", false, "For ever", "Nothing is cleared", "A clean-up to write"),
            ])
            {
                Text = "**How long is a record kept?**",
                Why = "An export is rarely taken up after a few days.",
            },
            new GateChoice("d", "Who may resume an export?",
            [
                new("a", false, "Its starter", "Others start over", "A check to remove"),
                new("b", false, "Anyone", "A broken export is open to all", "A check to add, and a migration"),
            ])
            {
                Text = "**Who may resume an export?**",
            },
            new GateChoice("g", "Which of these are done by this plan?", [])
            {
                Text = "**Which of these are done by this plan?**",
                Does = ["Does: DEM-PL-2a, DEM-PL-2b", "Does: R1, R2, R3, R4, R9 of `docs/hand.md`"],
                Ticks =
                [
                    new("a", new(new("DEM", "PL", 2), "a"), null, null) { Line = "- [ ] [[a]] **Exports resume.** A broken export is taken up again." },
                    new("b", new(new("DEM", "PL", 2), "b"), null, null) { Line = "- [ ] [[b]] {after a} **Records are cleared.** Old records go each night." },
                    new("c", null, "R1", "docs/hand.md") { Line = "- [ ] R1. An export says how far it got." },
                    new("d", null, "R2", "docs/hand.md") { Line = "- [x] R2. A record names its export." },
                    new("e", null, "R3", "docs/hand.md") { Line = "- [ ] R3. A person may stop an export, and start it again from the page or the command line." },
                    new("f", null, "R4", "docs/hand.md"),
                    new("g", null, "R9", "docs/hand.md") { Line = "- [ ] R9. Nothing is written twice.", LastOpen = true },
                ],
            });
        world.Found(
            ["A resumed export of 40,000 rows took as long as a new one."],
            new GateChoice("h", "Is a resume worth keeping for small exports?",
            [
                new("a", false, "Keep it", "One way for every export", "Nothing"),
                new("b", false, "Large ones only", "Small exports start over", "A limit to set"),
            ])
            {
                Text = "**Is a resume worth keeping for small exports?**",
            },
            "f");
        world.Asking(
            new GateChoice("e", "Where is a resumed export written?",
            [
                new("a", false, "The same file", "The file grows", "A setting"),
                new("b", false, "A new file", "Two files for one export", "A tool that joins them"),
            ])
            {
                Text = "**Where is a resumed export written?**",
            },
            "f");
        world.MayTalkTo(WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1)));
    }

    /// <summary>
    /// A running plan at a gate that quotes accounts of its steps f and g, which open alike, a file passage with a wide
    /// table and a web link, an account of a step of another plan, and one of a step this plan does not have.
    /// </summary>
    private static void LandingAccounts(MockWorld world)
    {
        world.AddRepository("demo");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("f", "**Task facts beside the toolbar.** The facts stand beside the toolbar.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("g", "**Plan results below the toolbar.** The results stand below the toolbar.", PlanStepState.Done, false, Merged(world, 5, 170)),
            Step("h", "**The landing.** The facts and the results land.", PlanStepState.AtGate, gate: true) with { After = ["f", "g"] });
        const string Opening = "The summary shows workflow, branch and start time, and says where each of them is read from when the task is opened.";
        world.Quoting(
            new GateQuote("account of DEM-PL-1f", $"{Opening}\n\n# What changed\n\nThe facts are drawn beside the toolbar.", true),
            new GateQuote("account of DEM-PL-1g",
                $"{Opening}\n\n## What changed\n\nThe approval *now* shows the branch and budget:\n\n- the branch the plan lands on\n- the budget left\n\n```\nsalon plan show DEM-PL-1\n```\n\nSee [the manual](https://example.com/docs/manual/page) for more.\n\nThe last paragraph says what was not done.",
                true,
                1_234),
            new GateQuote("account of DEM-PL-1h", "The gate's own account.\n\nIt is an account too.", true));

        world.AddPlan("demo", "Webhooks are retried", finished: false, budget: (300, 10_000),
            Step("a", "**Webhooks are kept.** A webhook is kept before it is sent.", PlanStepState.Done, false, Merged(world, 10, 130)),
            Step("b", "**The landing.** The webhooks land.", PlanStepState.AtGate, gate: true) with { After = ["a"] });
        world.Quoting(
            new GateQuote("account of DEM-PL-2a", "The webhooks are kept before they are sent.\n\nThey are tried again after a failure.", true),
            new GateQuote("`docs/export.md`, \"What a record holds\"",
                "| Field | Meaning | Where it is written |\n|---|---|---|\n| `export` | The export's id, as the page lists it | `exports/<id>/record.json` beside the export's own file |\n| `row` | The last row written, counted from one | `exports/<id>/record.json` after each batch of five hundred rows |\n\nhttps://example.com/a/very/long/address/that/does/not/break/the/page/width/when/the/window/is/narrow",
                true),
            new GateQuote("account of DEM-PL-1f", "An account of a step of another plan.\n\nIt is named by its address.", true),
            new GateQuote("account of DEM-PL-2z", "", false));
    }

    /// <summary>A plan at a gate whose quotations may be asked about, with a Desk that has answered two questions at once.</summary>
    private static void LandingAsk(MockWorld world, bool quotesAgain = false, string account = "The build passed. The record is written after each batch.\n\nThe account says nothing of the keyboard.")
    {
        world.AddRepository("demo");
        var desk = world.AddDesk("demo", "Idle.");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**First landing.** The record lands.", PlanStepState.AtGate, gate: true) with { After = ["a"] });
        world.Quoting(
            new GateQuote("`docs/salon/manual/exports_and_their_records_after_a_restart.md`, \"What a record holds after an export has broken part way\"",
                "A record names the export and the last row written.\n\nIt is written after each batch of 500 rows.", true),
            new GateQuote("account of DEM-PL-1z", "", false),
            new GateQuote("account of DEM-PL-1a", account, true, 1_234));
        world.MayTalkTo(WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1)));
        var about = world.Askable(quotesAgain);
        var first = world.Question(about(0), "What does a record hold?");
        var second = world.Question(about(2), "Did the reviewer try the keyboard?", QuoteRefusal.Unreadable);
        world.Say(desk, "Desk", "This Desk is made up. It answers both questions at once.", sources: [first, second]);
    }

    /// <summary>
    /// landing-ask, whose account of step a claims that the checks passed and that the keyboard was tried, behind which is
    /// one restarted attempt, so that it has two starts, and a second task's attempt. The evidence bears out the checks
    /// only: a review leaves the keyboard unverified, and no recorded tool use is a trial of it.
    /// </summary>
    private static void LandingEvidence(MockWorld world)
    {
        LandingAsk(world, account: "The checks passed and the keyboard was tried.\n\nThe record is written after each batch.");
        var about = world.Askable()(2);
        const string Commit = "5f3a9c1e7b2d4a60918c3e5d7f1b2a4c6e8d0f12";
        const string Task = "DEM-TK-3";
        const string Id = "20261220-1010-export";
        const string Other = "DEM-TK-5";
        const string OtherId = "20261220-1130-export";

        EvidenceEnd End(long seq, bool succeeded, bool timedOut = false) =>
            new(seq, succeeded, succeeded ? Commit : null, false, false, false, timedOut, false, false, false);
        var first = new EvidenceStart(12, Commit[..8] + "0000", End(20, false, timedOut: true), false, [], [], new(null, null, null, null), [new("Read", [("completed with exit code 0", 9)])], []);
        var second = new EvidenceStart(
            31,
            Commit,
            End(40, true),
            false,
            [new("check", 1, 41, Commit, CommitMatch.Same, End(46, true),
                [new(42, "build", 0, null, "Built, 0 warnings"), new(43, "test", 0, null, "412 passed, 0 failed")], [])],
            [new("review", 1, 47, Commit, CommitMatch.Same, true, 50,
                [new(FindingKind.Unverified, "The keyboard was not tried", "No page was looked at with the keyboard alone.")], null)],
            new(40, "The checks passed and the keyboard was tried.", null, null),
            [new("Edit", [("completed with exit code 0", 6)]), new("Read", [("completed with exit code 0", 14)]), new("Bash", [("completed with exit code 0", 2)])],
            []);
        AttemptEvidence Of(string task, string id, IReadOnlyList<EvidenceStart> starts, int attempts) => new()
        {
            Task = task, TaskId = id, Log = "made-up", Step = "implement", Kind = StepKind.Author, Attempt = 1, Attempts = attempts,
            Latest = false, Starts = starts, Gate = [], Doubts = [],
        };
        var restarted = new StartEvidence(Of(Task, Id, [first, second], 1), second);
        var other = new StartEvidence(Of(Other, OtherId, [second with { Seq = 7 }], 1), second with { Seq = 7 });

        world.TakenFrom(about, new QuoteEvidence(
            [
                new(new QuoteOrigin(new("demo", "made-up", Id, "made-up", 40), Task, "implement", 1, false), restarted),
                new(new QuoteOrigin(new("demo", "made-up", OtherId, "made-up", 12), Other, "implement", 1, true), other),
            ],
            []));
        var desk = WorldView.DeskNodeId("demo");
        var asked = world.Question(about, "Which attempt says the keyboard was tried?");
        world.Say(desk, "Desk", "This Desk is made up. It read the start of the restarted attempt. These are links to what it read, not its judgement.", sources: [asked], evidence: [restarted]);
    }

    /// <summary>A running plan whose step a has a task that waits at its gate.</summary>
    private static void PlanTaskAtGate(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(20));
        export.OfPlan = "DEM-PL-1";
        PlanOfOneTask(world, export);
    }

    /// <summary>A running plan whose step a has a task that waits on what its planner asked.</summary>
    private static void PlanTaskAsks(MockWorld world)
    {
        world.AddRepository("demo");
        var write = MockWorkflows.Planning.FindStep("write")!;
        List<Beat> script =
        [
            task => task.Begin("DEM-PL-1"),
            task => task.Start(write),
            task =>
            {
                task.Offer(
                    write,
                    "Where should an export record how far it got?",
                    [
                        new("a", "Beside the export", "A progress file is written next to each export", "A move"),
                        new("b", "In the database", "Progress is a row that is updated as the export runs", "A migration"),
                    ],
                    "a",
                    meanwhile: false);
                task.Finish(write, true, "One choice is yours.", asking: true);
            },
        ];
        var planner = world.AddTask("demo", MockWorkflows.Planning, "Plan how a broken export is resumed", script, 100, Minutes(20));
        planner.OfPlan = "DEM-PL-1";
        PlanOfOneTask(world, planner);
    }

    private static void PlanOfOneTask(MockWorld world, MockTask task)
    {
        world.AddDesk("demo", "Idle.");
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, task),
            Step("b", "**The landing.** The resuming lands.", PlanStepState.Waiting, gate: true) with { After = ["a"] });
    }

    /// <summary>A running plan whose step b is split, with the task of its second part escalated, and c under way.</summary>
    private static void WaitingInside(MockWorld world)
    {
        world.AddRepository("demo");
        var found = Merged(world, 6, 120);
        var escalated = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed, escalatesAt: "review"), 100, Minutes(25));
        // Its script ends before its gate, so that the stopped task stays the only one counted as waiting.
        var progress = world.AddTask("demo", MockWorkflows.Reviewed, Want(9), Scripts.Of(MockWorkflows.Reviewed)[..6], 4, Minutes(6));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b","**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, found, escalated) with
            {
                After = ["a"],
                Parts =
                [
                    Step("b.1", "**Find the break.** A broken export is found where it stopped.", PlanStepState.Done, false, found) with { By = Addresses.Parse(found.Shortcode) },
                    Step("b.2", "It is taken up from there.", PlanStepState.Running, false, escalated),
                ],
            },
            Step("c", "**Upload progress.** The page shows progress while it uploads.", PlanStepState.Running, false, progress) with { After = ["a"] },
            Step("d", "**The landing.** The resuming and the progress land.", PlanStepState.Waiting, gate: true) with { After = ["b", "c"] });
        world.Play(progress);
    }

    /// <summary>
    /// Two running plans shaped as large plans are: DEM-PL-1 of 53 steps and 12 gates, DEM-PL-2 of 26 steps. Each opens
    /// with a gate that many steps come straight after, and has a step that comes after all its other gates but the last.
    /// </summary>
    private static void LargePlans(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        LargePlan(world, "Documents take one shape", export, first: 3, fan: 20, second: 13, gates: 10, last: 4);
        LargePlan(world, "The export takes one shape", null, first: 2, fan: 9, second: 4, gates: 5, last: 3);
        world.Play(export);
    }

    /// <summary>
    /// In the order of its letters: <paramref name="first"/> steps and a gate after them, <paramref name="fan"/> steps
    /// after that gate, <paramref name="second"/> steps each after one of those, <paramref name="gates"/> gates that
    /// share what is left open, a step after every gate, <paramref name="last"/> steps after it and the landing.
    /// </summary>
    private static void LargePlan(MockWorld world, string title, MockTask? running, int first, int fan, int second, int gates, int last)
    {
        string[] works = ["The index is written", "Each page says what it is for", "Old links are followed to their new place", "The check refuses a page with no heading", "Terms are moved to a page each", "The manual is split by command", "Plans are listed by state"];
        var steps = new List<PlanStepView>();
        string Add(bool gate, PlanStepState state, params string[] after)
        {
            var n = steps.Count;
            var letter = n < 26 ? $"{(char)('a' + n)}" : $"{(char)('a' + (n / 26) - 1)}{(char)('a' + (n % 26))}";
            var work = gate ? $"Part {steps.Count(s => s.Gate) + 1} lands" : works[n % works.Length];
            steps.Add(Step(letter, $"**{work}.** {work}, and what reads it is changed with it.", state, gate) with { After = after });
            return letter;
        }

        List<string> opening = [.. Enumerable.Range(0, first).Select(_ => Add(false, PlanStepState.Done))];
        var open = Add(true, PlanStepState.Done, [.. opening]);
        List<string> fanned = [.. Enumerable.Range(0, fan).Select(i => Add(false, i < 3 ? PlanStepState.Done : PlanStepState.Waiting, open))];
        List<string> followed = [.. Enumerable.Range(0, second).Select(i => Add(false, PlanStepState.Waiting, fanned[i]))];
        List<string> left = [.. fanned.Skip(second), .. followed];
        List<string> landed = [.. Enumerable.Range(0, gates).Select(g => Add(true, PlanStepState.Waiting, [.. left.Where((_, i) => i % gates == g)]))];
        var joined = Add(false, PlanStepState.Waiting, [open, .. landed]);
        for (var i = 0; i < last; i++)
        {
            joined = Add(false, PlanStepState.Waiting, joined);
        }

        Add(true, PlanStepState.Waiting, joined);
        if (running is not null)
        {
            var at = first + 4;
            steps[at] = steps[at] with { State = PlanStepState.Running, TaskIds = [running.TaskId] };
        }

        world.AddPlan("demo", title, finished: false, budget: (12_000, 200_000), [.. steps]);
    }

    /// <summary>A running plan of two consecutive steps, the shortest tree with a link.</summary>
    private static void PlanPair(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export) with { After = ["a"] });
        world.Play(export);
    }

    /// <summary>A running plan of one column. Its step d has four tasks, of which the oldest three are shown.</summary>
    private static void TallPlan(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        var landing = world.AddTask("demo", MockWorkflows.Reviewed, Want(8), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(4));
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 600)),
            Step("b", "**A totals row.** The report has a totals row.", PlanStepState.Done, false, Merged(world, 5, 560), Merged(world, 6, 540)) with { After = ["a"] },
            Step("c", "**Uploads show progress.** The page shows progress while it uploads.", PlanStepState.Done, false, Merged(world, 9, 500), Merged(world, 10, 480), Merged(world, 11, 460)) with { After = ["b"] },
            Step("d", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false,
                export, Merged(world, 1, 420), Merged(world, 3, 400), Merged(world, 7, 380)) with { After = ["c"] },
            Step("e", "**The landing.** The export lands.", PlanStepState.Running, true, landing) with { After = ["d"] },
            Step("f", "**Try it on a phone.** The person resumes an export on a phone.", PlanStepState.Waiting) with { After = ["e"], Human = true },
            Step("g", "**The cache is bounded.** The cache stops growing.", PlanStepState.Dropped) with { After = ["f"], Dropped = true });
        world.Play(export);
        world.Play(landing);
    }

    /// <summary>
    /// A running plan with seven steps side by side. Its step a leads to four bundles, so that it has a way out far
    /// to its left, where its letter's circle stands. Its step d has four tasks, and its step f one that has no icon.
    /// </summary>
    private static void WidePlan(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        var landing = world.AddTask("demo", MockWorkflows.Reviewed, Want(8), Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(4));
        var unnamed = world.AddTask("demo", MockWorkflows.Reviewed, "Note what the trial showed", Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(300));
        unnamed.Decide(true, "you", "", MockWorld.Start - Minutes(280));
        world.AddPlan("demo", "The reports are made faster", finished: false, budget: (1_200, 20_000),
            Step("a", "**Reports are keyed.** A report has a key of what it was made from.", PlanStepState.Done, false, Merged(world, 7, 700)),
            Step("b", "**Logs are dated.** A log carries the day it was made.", PlanStepState.Done, false, Merged(world, 6, 680), Merged(world, 5, 660)),
            Step("c", "**Builds are shared.** Two checks of one commit build once.", PlanStepState.Done, false, Merged(world, 4, 640), Merged(world, 3, 620), Merged(world, 1, 600)),
            Step("d", "**A cache of reports.** A report made once is kept.", PlanStepState.Done, false, Merged(world, 9, 560), Merged(world, 10, 540), Merged(world, 11, 520), Merged(world, 0, 500)) with { After = ["a"] },
            Step("e", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export) with { After = ["a", "b"] },
            Step("f", "**The trial.** The new reports are tried.", PlanStepState.Done, false, unnamed) with { After = ["a", "c"] },
            Step("g", "**Old keys are cleared.** A key no report has is cleared.", PlanStepState.Waiting) with { After = ["b"] },
            Step("h", "**Try it on a phone.** The person opens a report on a phone.", PlanStepState.Waiting) with { After = ["c"], Human = true },
            Step("i", "**Webhooks are retried.** A failed webhook is tried again.", PlanStepState.Dropped) with { After = ["c"], Dropped = true },
            Step("j", "**Names are checked.** Each report's name is checked.", PlanStepState.Waiting) with { After = ["a", "b", "c"] },
            Step("k", "**The landing.** The reports land.", PlanStepState.Running, true, landing) with { After = ["d", "e", "f", "g", "j"] });
        world.Play(export);
        world.Play(landing);
    }

    private static void ChangeTakenBack(MockWorld world)
    {
        PlanPair(world);
        OwnerSays(world, "One step more is needed: I asked for a change to the plan.");
        world.ShownAs(plan => plan with
        {
            PastChanges =
            [
                new PastChange(1, MockWorld.Start.AddMinutes(-20), 1, ChangeOutcomeKind.TakenBack, MockWorld.Start.AddMinutes(-5)) { Reason = "The step it added is already done by another plan." },
            ],
        });
    }

    private static void ChangesDecided(MockWorld world)
    {
        PlanPair(world);
        OwnerSays(world, "The list is to be sorted: I asked for a change to the plan.");
        world.ShownAs(plan => plan with
        {
            PastChanges =
            [
                new PastChange(1, MockWorld.Start.AddMinutes(-40), 1, ChangeOutcomeKind.Replaced, MockWorld.Start.AddMinutes(-30)) { ReplacedBy = 2 },
                new PastChange(2, MockWorld.Start.AddMinutes(-30), 0, ChangeOutcomeKind.Declined, MockWorld.Start.AddMinutes(-20)) { Reason = "Sort it when it is shown, not when it is stored." },
                new PastChange(3, MockWorld.Start.AddMinutes(-10), 0, ChangeOutcomeKind.Approved, MockWorld.Start.AddMinutes(-5)),
            ],
        });
    }

    private static void ChangePaired(MockWorld world)
    {
        PlanPair(world);
        OwnerSays(world, "The export needs one step more: I asked for a change to the plan.");
        world.ShownAs(plan => plan with
        {
            Change = new PlanChangeView(1, "A resumed export is to be checked before it is served.", ["Step c is added: a resumed export is checked."])
            {
                Budget = 8_000,
                Put = MockWorld.Start,
                Ask = 1,
            },
        });
        world.Paired = true;
    }

    /// <summary>The owner of the first plan of the repository may be talked to and has said this, its first message.</summary>
    private static void OwnerSays(MockWorld world, string text)
    {
        var owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));
        world.MayTalkTo(owner);
        world.Say(owner, "Owner", text);
    }

    private static void BehindMain(MockWorld world)
    {
        PlanPair(world);
        world.Doing(new(PlanDoingKind.Waiting, "main not taken in") { UpToDateAsOf = MockWorld.Start.AddHours(-2) });
    }

    /// <summary>A running plan with a step under way, and two mends of its branch, which are of no step: one under way and one escalated.</summary>
    private static void PlanMend(MockWorld world)
    {
        world.AddRepository("demo");
        var export = world.AddTask("demo", MockWorkflows.Reviewed, Want(2), Scripts.Of(MockWorkflows.Reviewed), 4, Minutes(6));
        var conflict = world.AddTask("demo", MockWorkflows.Reviewed, "Mend the merge of main into dem/pl-1", Scripts.Of(MockWorkflows.Reviewed), 2, Minutes(4));
        var check = world.AddTask("demo", MockWorkflows.Reviewed, "Mend the branch of plan DEM-PL-1", Scripts.Of(MockWorkflows.Reviewed, escalatesAt: "review"), 100, Minutes(25));
        conflict.OfPlan = check.OfPlan = "DEM-PL-1";
        world.AddPlan("demo", "The export may be resumed", finished: false, budget: (1_200, 20_000),
            Step("a", "**Exports record progress.** An export records how far it got.", PlanStepState.Done, false, Merged(world, 4, 200)),
            Step("b", "**Broken exports resume.** A broken export is taken up where it stopped.", PlanStepState.Running, false, export) with { After = ["a"] },
            Step("c", "**The landing.** The record and the resuming land.", PlanStepState.Waiting, gate: true) with { After = ["b"] });
        world.Play(export);
        world.Play(conflict);
    }

    /// <summary>A task begun that many minutes before the scene, and approved twenty minutes later.</summary>
    private static MockTask Merged(MockWorld world, int n, int minutes)
    {
        var task = world.AddTask("demo", MockWorkflows.Reviewed, Want(n), Scripts.Of(MockWorkflows.Reviewed), 100, Minutes(minutes));
        task.Decide(true, "you", "", MockWorld.Start - Minutes(minutes) + Minutes(20));
        return task;
    }

    private static PlanStepView Step(string letter, string text, PlanStepState state, bool gate = false, params MockTask[] tasks) =>
        new() { Letter = letter, Text = text, State = state, Gate = gate, TaskIds = [.. tasks.Select(t => t.TaskId)] };

    private static StepAddress StepOfPlan(int plan, string letter) => new(new Address("DEM", Addresses.Plan, plan), letter);

    private static MockTask Six(MockWorld world, string repository, int n, int played, TimeSpan age) =>
        world.AddTask(repository, MockWorkflows.Six, Want(n), Scripts.Together(MockWorkflows.Six, MockWorkflows.FirstWorker, MockWorkflows.LastWorker(MockWorkflows.Six)), played, age);

    private static MockTask Finished(MockWorld world, string repository, Workflow workflow, int n, TimeSpan age, bool approve)
    {
        var task = world.AddTask(repository, workflow, Want(n), Scripts.Of(workflow), 100, age);
        task.Decide(approve, "you", approve ? "Looks right." : "Not wanted after all.", MockWorld.Start - age + Minutes(20));
        return task;
    }
}
