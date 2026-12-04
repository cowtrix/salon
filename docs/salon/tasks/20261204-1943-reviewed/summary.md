---
task: 20261204-1943-reviewed
address: SAL-TK-189
workflow: reviewed
steps: SAL-PL-14b
stopped: reviewed
started: 2026-12-04T08:43:31Z
ended: 2026-12-04T08:55:58Z
branch: sal/tk-189
base: 4677da0b72f7fb0fef481f8c372ca5f22c0f6778
tokens: 352624
by-model: claude-opus-5-5=56798, claude-sonnet-5-5=239028
budget: 0
---

# Task 20261204-1943-reviewed

## Task

> You are building step b of plan SAL-PL-14, `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md`. Read it first, above all "What is there already", "The author's choices" and "The words". The step's line, added with this brief, is what is to be built; the notes below help you build it and ask for nothing beyond it.
>
> Why: a person's reply to a planner's question lives in the task's log, and a plan's document can fall behind it. This step makes the checks and the approval refuse such a plan. Salon writing the record itself and holding the gate is step c, telling the planner the form is step d; build neither.
>
> What step a left (`src/Salon.Core/PlanQuestions.cs`):
> - `PlanQuestions.Read(text)` gives the `QuestionEntry` list (Task, Number, Section, Title...), skipping fenced blocks.
> - `PlanQuestions.Refusals(text, task, threads)` gives the refusals of a document against a task's threads. It needs the document's text, which a `PlanDocument` does not hold.
>
> Where to wire it:
> - `Plans.Report` in `src/Salon.Core/Plans.cs`: its only caller is `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs`, for `Plans.CheckName`. Core does no I/O, so what Report needs is passed in. The refusals concern the plan the task writes, against that task's own threads (`TaskState.Threads`) and own address.
> - `src/Salon.Engine/Driver.cs`, `RunCheckAsync`: calls `CheckRuns.RunAsync` with `State.WritesPlan` and the rewritten plan; the threads go the same way. The other caller of `CheckRuns.RunAsync` in `PlanBranches.cs` writes no plan.
> - A new file in `Salon.Engine` reads the logs. `TaskArchive.TaskIdOf(address)` finds a task by its address and `TaskArchive.Events(id).ReadFrom(0)` reads its log; `TaskState.Fold` gives the threads. `OutsideMet.cs` shows this pattern with its error handling. Logs are gitignored, so an absent task or log is normal and refuses nothing.
> - Only a reply in the log refuses, for an entry under "Open" that names that task and question number. An unanswered choice under "Open" goes through.
> - `PlanApprovals.Approve(IRepository, ...)` in `src/Salon.Engine/PlanLog.cs`: refuse before the branch is cut or anything is appended, so nothing changes. `salon plan approve` (`src/Salon.Cli/PlanCheck.cs`) and the page (`src/Salon.Host/PlanMoves.cs`) both reach it through `AsWritten`; `PlanMoves.cs` needs no change. Read the logs at the repository's `MainRootFolder`.
> - `PlanCheck.Run` in `src/Salon.Cli/PlanCheck.cs`: a refusal names the plan, the question and the task, and counts in what makes the command fail. It takes an optional `ISourceControl`, and existing callers may run it on folders with no entries to look up, so open the repository only as far as that needs (see how `OnBranches` there opens it lazily).
>
> Tests: as the line lists, in `tests/Salon.Core.Tests` and `tests/Salon.Engine.Tests`. Existing tests that run planning tasks with `ask` or `choose` will now be held to the form; look at `QuestionAnswerTests`, `QuestionToolTests`, `DeskRoomTests`, `Scripts/ScriptFixture.cs`, and search both test projects for others (for example the plan workflow and question round tests), and have their scripted documents written in the form of "The words".
>
> Done when the build is clean and all tests pass.
>
> The step's line, as the user approved it: **The checks refuse stale plans.** They refuse a plan behind its log. The `plans` check of a task that writes a plan is given the task's threads, and `Plans.Report` fails with each refusal that SAL-PL-14a defines. `salon plan check` and `PlanApprovals.Approve` refuse a plan that has an entry under "Open" whose named task's log holds a reply to the named question, naming the plan, the question and the task. `salon plan approve` and the page's approval thereby refuse the same, with nothing changed. Where the named task or its log is not on the machine, nothing is refused for the entry. A new file in `Salon.Engine` reads the logs through `TaskArchive`. Changes that new file, `src/Salon.Core/Plans.cs`, `src/Salon.Engine/PlanBranches.cs`, `Driver.cs`, `PlanLog.cs` and `src/Salon.Cli/PlanCheck.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` cover the check of a planning task that leaves an answered question under "Open", `salon plan check` and `salon plan approve` refusing such a plan, an approval that goes through with an unanswered choice under "Open", and one that goes through where the log is gone. Tests that run a planning task with questions write documents in the form.
>
> This is step SAL-PL-14b of the plan in docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step b of SAL-PL-14: the `plans` check, `salon plan check` and plan approval now refuse a plan whose document has fallen behind its task's questions. The build passed, and so did the selected test classes (257 tests, none failed). I didn't run the whole suite; the task's check step runs the filtered suite.  **What changed** - **Planning task's check:** the plan the task writes is now held to that task's own questions, using `PlanQuestions.Refusals`. - **`salon plan check` and approval:** both refuse an "Open" entry whose question has a reply in the named task's log. The refusal names the plan, the question and the task. This logic is in the new `src/Salon.Engine/AnsweredOpen.cs`. A refused approval cuts no branch and records nothing. - **What still goes through:** an unanswered choice under "Open", and an entry whose task or log can't be read on this machine, including a log with a read problem. - **Signature changes:** `PlanApprovals.Approve(IRepository, …)` and `CheckRuns.RunAsync` each take a new optional argument. I added no package or project references. - **Tests:** there's a new `tests/Salon.Engine.Tests/PlanBehindLogTests.cs` and one new test in `tests/Salon.Core.Tests/PlanWorkflowTests.cs`. - **Plan:** I ticked step b with `plan_step`.  **Existing tests:** I left the older tests that use `ask` or `choose` as they were. The ones I looked at run the `direct` template under the planning workflow's name, so their checks are build and test rather than `plans`. They passed where I included them (`QuestionAnswerTests`, `QuestionToolTests`, `QuestionWaitTests`, `SummaryAndCliTests`).  I built neither salon writing the record and holding the gate (step c) nor telling the planner the form (step d).  **Not verified:** SAL-PL-14's own document lists choices 61–63 of SAL-TK-141 under "Open". I didn't check that task's log. If it holds replies to any of them, `salon plan check` on that machine will now refuse the plan until they are moved to "Decided". | 204038 | 5fd9aee8 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The checks now refuse a plan that has fallen behind its log (step SAL-PL-14b). The build passes, and the 82 selected tests in `Salon.Core.Tests` and `Salon.Engine.Tests` pass, including `TestTierTests`.  **The change** - The `plans` check of a task that writes a plan is given that task's threads. It fails with each refusal that SAL-PL-14a defines. - `salon plan check` and plan approval, from the command or the page, refuse a plan with an entry under "Open" whose named task's log holds a reply. The refusal names the plan, question and task, and approval changes nothing. - If the named task or its log isn't on the machine, nothing is refused for that entry. - The new file `src/Salon.Engine/AnsweredOpen.cs` reads the logs through `TaskArchive`.  **Fix on this attempt:** the last check failed because the test-tier scan treats `new TaskArchive(` in a test as starting a process. `PlanBehindLogTests` now deletes the log by its path under the test repository's tasks folder, as other tests do.  The plan document already shows step b as ticked. I added no package or project references. I did not run the whole suite, which salon's checks cover. | 34990 | 165602f1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: AskedOfPlan in src/Salon.Core/Plans.cs:60 documents Document and Task but not Threads. - The existing question tests (QuestionAnswerTests, QuestionToolTests, QuestionWaitTests, SummaryAndCliTests) give planning tasks the 'direct' workflow renamed to the plan workflow's id, which runs no plans check. None is held to the form, so leaving them unchanged is right; the new PlanBehindLogTests write their documents in the form. - Not verified: the process-tier tests were not run. | 113596 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,922 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `plan_step` 1
- implement attempt 2: `build` 1, `test` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/AnsweredOpen.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanLog.cs`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/PlanBehindLogTests.cs`
