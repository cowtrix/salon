---
plan: SAL-PL-64
outcome: finished
approved: 2026-12-22T08:09:31Z
ended: 2026-12-22T23:59:18Z
branch: sal/pl-64
into: main
base: 824a0cf9ada4ad611693237a9ff00b346e643865
tokens: 1715015
budget: 6798063
---

# Plan SAL-PL-64

Finished: its last gate, g, landed in main.

## Steps

- **a** **Reading `plans/declined/` as plans.** In `src/Salon.Core/Plans.cs`, `PlanDocument` gains `Declined`, `Plans.Binding` holds nothing against a declined plan, and `Plans.CheckTogether` gives a step that is neither ticked nor dropped and comes after a declined plan a new `PlanProblemCode.DeclinedPlan` with the message "Step b comes after SAL-PL-62, which was declined.", in place of the "there is no plan" message. In `src/Salon.Core/PlanChoices.cs`, a declined plan is not held as an unapproved one (the three places that test `!plan.Approved && !plan.Finished`). In `src/Salon.Engine/PlanFiles.cs`, this step defines `DeclinedFolder`, `IsDeclined(path)` and `Declined(path)`, and `Documents` reads the folder, so `PathsOf`, `HighestNumber`, `Texts` and `Read` find a declined document and `Read` sets `Declined`. `src/Salon.Engine/CurrentPlans.cs` sets `Declined` as it sets `Finished`. Tests: in `tests/Salon.Core.Tests/`, a step of an unapproved plan that comes after a declined plan is refused with the new message and the same step ticked is not; an approved plan's steps waiting on a plan with no document are still refused as unknown. In `tests/Salon.Engine.Tests/`, a document in `declined/` is found by `PathsOf` and counts in `HighestNumber`, so the next address is above it. The fault they catch is a declined plan's address being given to a new plan, or a plan that waits on a declined one passing its check.
  Size: unmarked. SAL-TK-675 (111,612 weighted tokens): merged.
- **b** **Refusals for a plan in `declined/`.** Each place that refuses a finished plan also refuses a declined one, with words that say it was declined: `PlanLog.RefuseFinished` in `src/Salon.Engine/PlanLog.cs` ("Plan X was declined, and a declined plan is not approved. Its document is ..."), `PlanTasks.Committed` in `src/Salon.Engine/PlanTasks.cs` (no task builds or rewrites it, so `ForRewriting`, `ForStart` and `ForReshaping` refuse it), the `plan_note` refusal in `src/Salon.Engine/StepTools.cs`, `PlanFinishing.Refusal` in `src/Salon.Engine/PlanFinishing.cs`, the pause refusal in `src/Salon.Engine/PauseMoves.cs`, and the two listings that skip `done/` in `src/Salon.Engine/SpecialistPictures.cs` and `src/Salon.Engine/SpecialistRoom.cs`. `PlanTasks` also gains a public `Unfinished(archive, plan)` that gives the ids of the unfinished tasks that write, rewrite or build the plan, which the next step uses; it keeps the existing private `Unfinished`'s reading. This step changes no document: `SAL-PL-64f` updates `SAL-CN-12-plan-owner.md` and `server.md` for the `plan_note` and Specialist changes. Tests in `tests/Salon.Engine.Tests/` (`PlanApprovalTests.cs`, `PlanBuildingTests.cs`, `PlanRewritingTests.cs`, `PlanFinishingTests.cs`, `PlanNoteTests.cs`): approving, building, rewriting and finishing a plan whose document is in `declined/` are each refused and change nothing; `Unfinished` names a task that rewrites the plan and one that builds a step of it, and not a finished task or a task of another plan. The fault they catch is a declined plan being approved or built, or a task started on it.
  Size: unmarked. SAL-TK-678 (182,318 weighted tokens): merged.
- **c** **Declining a plan not approved.** This step defines `PlanDocumentMoves` in `src/Salon.Engine/PlanDocumentMoves.cs`, which takes from `PlanFinishing.Finish` the working copy, move, commit and fast-forward or merge, with the refusals of the repository's state, and `src/Salon.Engine/PlanFinishing.cs` now calls it; its own tests keep what they assert. In `src/Salon.Engine/PlanDeclines.cs`, `DeclineAndEndAsync` takes the new path where the plan has a log that is not approved or none and a committed document in `plans/`: it finds the plan's unfinished tasks with `PlanTasks.Unfinished`, moves the document with `PlanDocumentMoves`, strands the waiting steps of approved plans by the same walk `Strand` makes (taking the document's text, and nothing landed), posts to the board, then ends each task through the callback with "Plan X was declined." It returns `PlanDeclineEnd` with no summary and a new field for the commit of the move. Where the document is already in `declined/` it ends what remains and moves nothing, or refuses with "Plan X is declined already." where none remains. The approved path, `Decline`, and the existing refusal for a plan with no document stay as they are. Tests in `tests/Salon.Engine.Tests/PlanDeclineTests.cs`, with the simulated repository: declining an unapproved plan moves its document to `declined/` in one commit whose message names the plan and holds the reason, and the plan check then refuses a step of another plan that waits on it with the new message; a task that rewrites it and a task that builds a step of it are ended and a task of another plan is not; an approved plan's step that comes after it is recorded stranded; a second decline with a task not ended ends the task and makes no second commit; a second decline with none left is refused; and an uncommitted document, no branch checked out, or a merge under way refuses and moves nothing. The fault they catch is a plan declined with its tasks left running, or its document left where it can be approved.
  Size: large. SAL-TK-684 (244,408 weighted tokens): merged.
- **d** **Host and CLI: decline unapproved plans.** In `src/Salon.Host/PlanMoves.cs`, `DeclineAsync` answers for the new path: "SAL-PL-62 declined. Its document is moved to docs/salon/plans/declined/." with the plans that have steps stranded as warnings, a fact "Document" with the new path, and the tasks not ended and "Decline again to end them." as now. In `src/Salon.Host/FolderTaskFeed.cs`, the plans listed to approve leave out a declined one, and `PlanView.TasksUnderWay` of an unapproved plan counts its unfinished tasks from `PlanTasks.Unfinished`; `src/Salon.Core/PlanView.cs` takes that count in `OfUnapproved`. In `src/Salon.Cli/PlanCheck.cs`, `Run` leaves a declined plan out of those it lists as unapproved, and `DeclineAsync` prints the move and the stranded steps as the approved path prints its tag; `src/Salon.Cli/Program.cs` help for `plan decline` says it ends an approved plan or declines one not approved. Tests in `tests/Salon.Host.Tests/` (`PlanCheckTests.cs` runs `salon plan check` as the command): `salon plan check` prints no budget or approval lines for a declined plan, and the page's feed has no plan to approve for it; `PlanMoves.DeclineAsync` on an unapproved plan answers with its document's new path and the number of tasks ended. The fault they catch is a declined plan still shown to the person as waiting for approval.
  Size: unmarked. SAL-TK-689 (344,439 weighted tokens): merged.
- **e** **Decline offered on a plan not approved.** In `src/Salon.UI/Components/Toolbar.razor`, `PlanStands` sets `Decline` for a plan with `Unapproved`, with the tip "Moves it to declined/ and ends its tasks", and `PlanRow` asks "Decline? Its document moves to plans/declined." followed by the number of tasks that end, with the Reason field, and `ConfirmPlanAsync` calls `IPlanMoves.DeclineAsync` as now. `src/Salon.UI/Acts.cs` is read for the order: Decline stays last and apart, after Approve and Other budget, and is offered when approval is refused. The page keeps the rules of `docs/salon/styles/layout.md`, "The toolbar". In `src/Salon.Mock/`, the mock's `DeclineAsync` for an unapproved plan moves it out of the list, so the `plans` scene can be looked at. Tests in `tests/Salon.UI.Tests/`: a plan not approved is offered Decline, last, whether or not its approval is refused; the question names the tasks that end; a plan already in `declined/` is offered none. The step calls `look` on the `plans` scene at `?at=demo%2F%40plan%2FDEM-PL-2`, presses Decline and says what the confirmation showed. The fault they catch is the person being unable to decline the plan in front of them, or Decline pressed without a question.
  Size: unmarked. SAL-TK-695 (202,376 weighted tokens): merged.
- **f** **Documents: declining an unapproved plan.** `docs/salon/concepts/SAL-CN-7-plan.md`, "Declined and ended", says that a plan not approved is declined by the same command: its document moves, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch, with the reason in the commit's message; the address stays taken; no task builds or rewrites it and `salon plan approve` refuses it; a task of the plan that is running or waits ends; an approved plan's steps that come after it are recorded as never to be met; and a plan that waits on it is refused by `salon plan check` as "which was declined". It says that undoing is moving the file back and committing. `docs/salon/manual/commands.md` changes the `salon plan decline` line and the `salon plan approve` line (a declined plan is refused). `docs/salon/manual/page.md` changes "A plan and its steps have the same toolbar": a plan not approved offers Approve, Other budget and Decline, and Decline asks with the number of tasks that end. `docs/salon/README.md` adds `plans/declined/` beside `plans/done/`, and `docs/salon/design.md` (the line that says finished plans are in `plans/done/`) names `plans/declined/` too. `docs/salon/concepts/SAL-CN-12-plan-owner.md` says that the note of a plan whose document is in `plans/done/` or `plans/declined/` is refused, which step `SAL-PL-64b` builds and leaves to this step to write. `docs/salon/manual/server.md` says that a Specialist's plans are looked for in the committed plans of `docs/salon/plans/` that are in neither `done/` nor `declined/`. No test.
  Size: small. SAL-TK-697 (136,946 weighted tokens): merged.
- **h** **Decline's answer counts the tasks ended.** In `src/Salon.Host/PlanMoves.cs`, `DeclineAsync`'s answer on both paths says how many tasks were ended (for example "2 tasks ended."), beside the tasks not ended; in `src/Salon.Cli/PlanCheck.cs`, `DeclineAsync` prints the same count. Tests in `tests/Salon.Host.Tests/`: `PlanMoves.DeclineAsync` on an unapproved plan with two tasks, one ended by the callback and one not, answers with "1 task ended" and names the other; `salon plan decline` run as the command on an unapproved plan prints the document's new path, the commit of the move and the count. The fault they catch is the person not told what the decline ended, or the command's output for the new path going unchecked.
  Size: small. SAL-TK-696 (135,844 weighted tokens): merged.
- **g** **Plans not approved can be declined.** The person can decline a plan that waits for approval from its page and with `salon plan decline`; its document moves to `docs/salon/plans/declined/`, its tasks end, and a plan that waits on it is refused.
  Landed 2026-12-22T23:59:18Z.

## Landings

- 2026-12-22T23:37:06Z gate g: approved by cowtrix.
- 2026-12-22T23:59:18Z gate g: landed.

## Carried after taking in

- 2026-12-22T16:14:37Z checks at 55e9c7c3db53. No check was run there. Carried: 'build' passed at 427efaf7357c (4 paths changed since); 'test' passed at 427efaf7357c (4 paths changed since).

## Changes

- 2026-12-22T16:10:54Z change 1 proposed: Step SAL-PL-64d's line asked for the answer to give the number of tasks ended, and it doesn't. No test runs `salon plan decline` on an unapproved plan either. One small step adds both, and the gate waits for it.
  - Added: - [ ] [[h]] {after d; small} **Decline's answer counts the tasks ended.** In `src/Salon.Host/PlanMoves.cs`, `DeclineAsync`'s answer on both paths says how many tasks were ended (for example "2 tasks ended."), beside the tasks not ended; in `src/Salon.Cli/PlanCheck.cs`, `DeclineAsync` prints the same count. Tests in `tests/Salon.Host.Tests/`: `PlanMoves.DeclineAsync` on an unapproved plan with two tasks, one ended by the callback and one not, answers with "1 task ended" and names the other; `salon plan decline` run as the command on an unapproved plan prints the document's new path, the commit of the move and the count. The fault they catch is the person not told what the decline ended, or the command's output for the new path going unchecked.
  - Changed g, which was: - [ ] [[g]] {after f; gate} **Plans not approved can be declined.** The person can decline a plan that waits for approval from its page and with `salon plan decline`; its document moves to `docs/salon/plans/declined/`, its tasks end, and a plan that waits on it is refused. - Read: account of SAL-PL-64c - Read: account of SAL-PL-64e
  - and would be: - [ ] [[g]] {after f, h; gate} **Plans not approved can be declined.** The person can decline a plan that waits for approval from its page and with `salon plan decline`; its document moves to `docs/salon/plans/declined/`, its tasks end, and a plan that waits on it is refused. - Read: account of SAL-PL-64c - Read: account of SAL-PL-64e
- 2026-12-22T16:14:13Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

1,715,015 of 6,798,063 weighted tokens used: 1,357,943 by its tasks, 357,072 by its owner's turns.
- Approved with 6,798,063 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from f61da6075a89 to 55e9c7c3db53.

By task, as each task's log shows it:

- SAL-TK-675: waited 1, review finding 1.
- SAL-TK-678: refused 2, waited 1, review finding 1.
- SAL-TK-684: refused 1, nothing new 1, passed unchanged 1, waited 1, review finding 1.
- SAL-TK-689: refused 3, repeated 1, review finding 1.
- SAL-TK-695: refused 2, review finding 1.
- SAL-TK-696: refused 2, review finding 1.
- SAL-TK-697: refused 1, repeated 1, review finding 1.
