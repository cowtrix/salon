---
task: 20261231-2050-reviewed
address: SAL-TK-1235
workflow: reviewed
steps: SAL-PL-118a
stopped: reviewed
started: 2026-12-31T09:50:36Z
ended: 2026-12-31T10:36:35Z
branch: sal/tk-1235
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 617472
by-model: claude-opus-5-6=126113, claude-sonnet-5-6=365246
budget: 0
---

# Task 20261231-2050-reviewed

## Task

> Read "The author's choices" in `docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md` first: "Which commands go first", "What is still promised" and "Older builds" settle the rule. "Check turns" is the next step, SAL-PL-118b, and is not this task's: leave `CheckTurn` as it is.
>
> ## Where to start
>
> - `src/Salon.Engine/ResourceQueue.cs`: `ResourceRequest`, `QueueEntry`, `ClaimAsync`, `Look`, `Change`, `Ordered`. `Ordered` is the one place the order is made. `Read`, the admission, the told place and `Until` all go through it, so the forecast and the list of `src/Salon.Host/MachineFeed.cs` should follow without a rule of their own.
> - `src/Salon.Core/QueueOrder.cs`: `Sort`. Its summary says that no waiter is passed for ever, which now holds only among heads and among the others.
> - `src/Salon.Engine/MergeQueue.cs`: `MergeQueueReading.ReadWaited` already leaves out places whose process has gone. The new question builds on it. Holders are compared without regard to case, as `MergeQueueFile.Held` does.
> - `src/Salon.Core/TaskState.cs`: `Plan` and `PlanSteps`. `TaskView.Mends` in `src/Salon.Core/TaskView.cs` shows how a plan's mend is known: a task of a plan with no plan steps. `TaskState.Mend` is set only for the mend of a conflict, so it is not the test for "a plan's mend".
> - `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs`: makes the request for every check, and is told only a task id today.
> - `src/Salon.Engine/StepTools.cs`, where `new ResourceRequest` is made for an agent's call. The place may outlive the call (`WaitingPlace` in `src/Salon.Engine/WaitingPlaces.cs`) and goes on asking between calls, so the question it carries must stay good for that long.
> - `src/Salon.Engine/Factories.cs`: `PlanBranchesFactory` and `StepToolsFactory` are not given the merge queues today, `DriverFactory` is. `src/Salon.Engine/EngineServices.cs` registers `MergeQueuesMaker` and makes `PlanBranchesFactory`. `salon plan recheck` (`src/Salon.Cli/PlanCheck.cs`) and the page's recheck (`src/Salon.Host/PlanMoves.cs`) get their `PlanBranches` from that factory with a data folder, so wiring the factory covers both.
>
> ## Which holder a command names
>
> - `PlanBranches`' own runs of checks: the plan.
> - `Driver.RunCheckAsync` serves three callers. From `CheckPlanCommitAsync` it checks the plan's branch after a task's merge, so it names the plan, whichever task's driver runs it. From `RunChecks` and `RunOnBaseAsync` it works for the task, so it names what the new member of `TaskState` says.
> - An agent's calls: what the member of `TaskState` says.
> - A task of a plan that is no mend names none and is never a head, though it may head the queue of its plan's branch.
> - With no data folder there are no merge queues, and nobody is a head here.
>
> ## Traps
>
> - Ask the question before `Change`, never inside it: `Change` holds the resource queue's lock, and the question reads another file and looks at processes.
> - The answer must be in the waiter's own entry before the order is worked out in that same `Change`, and compared with what the file holds, not with what was last written. That is also what writes the member back after an older salon's rewrite dropped it.
> - Changing the entry keeps its position in the file and its `At`, so a former head returns to its old place.
> - The entry added on joining, or on joining again after being dropped, carries the answer of that look, not of the first.
> - An answer that cannot be had is false. It never ends the wait.
> - If you keep an answer between looks, do not time it by the queue's `TimeProvider` without care: the tests' clock moves only by hand, and a kept answer would then never be asked again. Asking at every look is allowed.
> - Nothing running is touched. A head decides only the order of waiters.
> - `head` is left out of the file where false. The file's `Json` options leave nothing out today, and the other members are to be written as they are now.
> - The member of `ResourceRequest` is required so that no caller can forget it. `tests/QueueProbe/Program.cs` and many tests make requests and need it too.
>
> ## Tests
>
> - Order: `tests/Salon.Core.Tests/QueueOrderTests.cs`.
> - The queue over a real file: in `tests/Salon.Engine.Tests/ResourceQueueTests.cs`, copy `A_short_claim_that_asked_later_is_granted_before_a_long_one_and_places_and_list_say_so`, with its `Request`, `WaitFor` and hand-moved clock. It already checks the places told, the list and the grants together. A test flips the answer while the claim waits, and rewrites the file without `head` to stand for an older salon.
> - The question itself: `tests/Salon.Engine.Tests/MergeQueueTests.cs`, whose `Left` writes places of processes that have gone, and whose last cases hold the file so that it cannot be read.
> - Which command names whom: `CheckQueueTests.FakeQueue` in `tests/Salon.Engine.Tests/CheckQueueTests.cs` keeps each `ResourceRequest`, so a test can ask the captured request whether it is a head, and ask again after the merge queue changes. `tests/Salon.Engine.Tests/PlanChecksPausedTests.cs` already gives that fake to a `PlanBranches` and to a `Driver` that checks a plan's branch. `tests/Salon.Engine.Tests/TaskMergeQueueTests.cs` has tasks of no plan at and behind the head.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-6-claim.md`: the new heading is exactly "Heads go first", since the plan's gate quotes it by that name. Say there which commands count, that headship is asked while a command waits, what is still promised and what is not (a waiter that is no head can be passed for as long as head commands keep being asked), and what an older salon does. The person reads this section at the gate, so it must stand alone. Mend the sentence under "Rules" that says short commands go first, so that the two agree.
> - `docs/salon/concepts/SAL-CN-20-merge-queue.md`: one sentence that cites SAL-CN-6.
> - `docs/salon/manual/architecture.md`, "Sharing the machine", first paragraph only. The paragraph on check turns belongs to SAL-PL-118b.
>
> The task's summary is shown to the person at the gate. Say in it, plainly, whether a head's command can still wait behind a command of no head and when, and whether a command of no head can go first by mistake.
>
> The step's line, as the user approved it: **Head commands first in machine queue.** `ResourceRequest` gains a required member that answers whether the asker works for a head now, `QueueEntry` gains `head`, left out of the file where false, and `QueueOrder.Sort` puts heads first. `ResourceQueue` asks the member again at each look, never more than a second stale, and writes its own entry when the answer changes. `MergeQueueReading` in `src/Salon.Engine/MergeQueue.cs` gains the question whether a holder is at the head, false where the queues cannot be read. A pure member in `src/Salon.Core/TaskState.cs` says which holder a task works for, and the callers in `PlanBranches.cs`, `StepTools.cs` and `Driver.cs` name the holder as "The author's choices" says. SAL-CN-6 states the rule and what is still promised under a new heading "Heads go first", SAL-CN-20 says the rule in a sentence that cites SAL-CN-6, and `docs/salon/manual/architecture.md` changes where the queue's order is described. Tests copy `tests/Salon.Core.Tests/QueueOrderTests.cs` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs`, and catch a head's command taken after a waiter that asked earlier, a holder that becomes the head while its command waits and stays behind, a former head that stays ahead, a running claim disturbed, another order where no head waits, a plan task that is no mend going first, a mend or a plan's branch check of the head not going first, a forecast or a told place in the old order, and an entry whose `head` an older rewrite dropped and that is not written back.
>
> This is step SAL-PL-118a of the plan in docs/salon/plans/SAL-PL-118-queue-heads-first-gates-say-why.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Head commands now go first in the machine's queue, and `SAL-PL-118a` is ticked. The build passes and the test selections I ran all passed, including the process-tier queue tests. I didn't run the whole suite in one go; the check step does that.  **What changed** - Each waiting command asks at every look whether it works for a head, and marks its own queue entry. A new head moves up, a former head moves back, and nothing already running is touched. - A plan's branch checks and a plan's mend count as the plan. A task of no plan counts as itself. No other task of a plan counts. - SAL-CN-6 has the new "Heads go first" section. SAL-CN-20 and the architecture manual mention it. - Making the question required meant updating the test files that build these objects.  **For the gate** - **Can a head's command still wait behind a command of no head?** Yes:   - something is already running;   - an older salon build passes it;   - a check is still waiting its turn behind other runs of the same check (that is the next step, `SAL-PL-118b`);   - it hasn't looked again since becoming head;   - the merge queues can't be read. - **Can a command of no head go first by mistake?** Yes, briefly, until the waiter concerned looks again. This can happen right after the head changes, after an older salon rewrites the queue file, or when the merge queues can't be read. A claim granted in that moment isn't taken back.  **Not verified** - No older salon build was run; a test rewrites the queue file without the `head` mark to stand in for one. - No real mend was driven end to end. The rule that a mend counts as its plan is tested on its own.  All changed files are within the plan's list, and there are no new packages or project references. | 365246 | ab1452bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No older salon build was run beside this one   That an older build still reads `resource-queue.json` with `head` in it, and that the waiter writes `head` back after that build rewrites the file, rests on reading the code and on `A_waiter_moves_ahead_while_it_works_for_a_head_and_back_after_also_past_a_rewrite_that_drops_the_mark`, which rewrites the file by hand. To prove it, have an installed older salon and this build wait for claims at once on one data folder, with a holder at the head of a merge queue. Expect no error from the older one, and `"head": true` back on the head's waiter within a moment of each rewrite. - unverified: No mend of a plan at the head was driven end to end   The mend is covered in two halves. `TaskWorksForTests` shows that a plan's task with no plan steps works for its plan. `HeadCommandTests` shows that the driver's agent calls and check steps use `TaskState.WorksFor`, but only for a task of no plan and for a plan task that builds a step. By reading, the halves join: `Driver.StartAsync` refuses a mend that has steps or builds, so its `PlanSteps` is empty, and all three task call sites pass `State.WorksFor`. To see it live, let a plan at the head start a mend while other commands wait. Expect the mend's waiter to carry `"head": true` in `resource-queue.json` and to stand first in the page's list, unless another head command stands before it. - follow-up: SAL-CN-6 does not say a dead holder's place is skipped   "Heads go first" calls a head "the holder of the first place in a merge queue". `HeadsAQueue` uses `ReadWaited`, so it takes the first place whose process still lives, while a dead holder's place stays in the file until the next join. The person reads this section alone at the gate, so SAL-PL-118b, which edits the same section, could say "the first place whose process still runs". | 252226 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,407 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 51, `build` 5, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 18, `search_files` 11, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 20 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No older salon build was run beside this one   That an older build still reads `resource-queue.json` with `head` in it, and that the waiter writes `head` back after that build rewrites the file, rests on reading the code and on `A_waiter_moves_ahead_while_it_works_for_a_head_and_back_after_also_past_a_rewrite_that_drops_the_mark`, which rewrites the file by hand. To prove it, have an installed older salon and this build wait for claims at once on one data folder, with a holder at the head of a merge queue. Expect no error from the older one, and `"head": true` back on the head's waiter within a moment of each rewrite. - unverified: No mend of a plan at the head was driven end to end   The mend is covered in two halves. `TaskWorksForTests` shows that a plan's task with no plan steps works for its plan. `HeadCommandTests` shows that the driver's agent calls and check steps use `TaskState.WorksFor`, but only for a task of no plan and for a plan task that builds a step. By reading, the halves join: `Driver.StartAsync` refuses a mend that has steps or builds, so its `PlanSteps` is empty, and all three task call sites pass `State.WorksFor`. To see it live, let a plan at the head start a mend while other commands wait. Expect the mend's waiter to carry `"head": true` in `resource-queue.json` and to stand first in the page's list, unless another head command stands before it. - follow-up: SAL-CN-6 does not say a dead holder's place is skipped   "Heads go first" calls a head "the holder of the first place in a merge queue". `HeadsAQueue` uses `ReadWaited`, so it takes the first place whose process still lives, while a dead holder's place stays in the file until the next join. The person reads this section alone at the gate, so SAL-PL-118b, which edits the same section, could say "the first place whose process still runs"."

## Files reported changed

- `docs/salon/concepts/SAL-CN-20-merge-queue.md`
- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Core/QueueOrder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/MergeQueue.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/QueueProbe/Program.cs`
- `tests/Salon.Core.Tests/QueueOrderTests.cs`
- `tests/Salon.Core.Tests/TaskWorksForTests.cs`
- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/DeskDraftToolTests.cs`
- `tests/Salon.Engine.Tests/DeskNoteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
- `tests/Salon.Engine.Tests/HeadCommandTests.cs`
- `tests/Salon.Engine.Tests/KeptSourcesTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/LostQueueFileTests.cs`
- `tests/Salon.Engine.Tests/MergeQueueTests.cs`
- `tests/Salon.Engine.Tests/ReadLogToolTests.cs`
- `tests/Salon.Engine.Tests/ReadSourcesTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Engine.Tests/RunCheckToolTests.cs`
- `tests/Salon.Engine.Tests/SearchThenFetchTests.cs`
- `tests/Salon.Engine.Tests/SearchToolTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
