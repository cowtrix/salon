---
task: 20261226-1342-reviewed
address: SAL-TK-921
workflow: reviewed
stopped: gate
started: 2026-12-26T02:42:38Z
ended: 2026-12-26T03:33:01Z
branch: sal/tk-921
base: f66201809d4e1578e762a4e06c5507537422e1f7
tokens: 570893
by-model: claude-opus-5-6=134007, claude-sonnet-5-6=302879
budget: 0
---

# Task 20261226-1342-reviewed

## Task

> The plan check that salon runs inside a task must refuse a plan the task writes for whatever `salon plan check` refuses that plan for. Today it can pass a plan that waits in a circle with a running plan.
>
> **What happened (the user's account, 2026-12-26, in another project)**
>
> A planning task wrote a new plan. The new plan's first step waited on a step of a running plan, and the running plan waited on the new plan's gate. `salon plan check` on the task's branch refused it: "These steps come after one another in a circle through more than one plan". The task had passed its check and its review, and stood at its approve gate.
>
> **Two causes, found by reading the code. Nothing was run, and which of them hit in that case is not known**
>
> 1. `Plans.Report` in `src/Salon.Core/Plans.cs` keeps only the problems whose `Plan` is one the task writes. `Plans.CheckTogether` records a circle between plans against the plan of the first step on the circle alone. Where that is the older plan, the problem is dropped. The problem `NoGateAfter` is recorded in the same way against the plan that is waited on, not the plan that waits.
> 2. `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` reads every plan from the task's worktree (`PlanFiles.Read(folder)`). A running plan's current document is on that plan's own branch, and reaches the repository's branch only when a gate lands. So a wait that a plan change added to the running plan is not seen. `salon plan check` (`src/Salon.Cli/PlanCheck.cs`) reads running plans from their branches, through `CurrentPlans.Read` in `src/Salon.Engine/CurrentPlans.cs`.
>
> **What is wanted**
>
> - A problem between plans counts against every plan it involves: each plan on a circle, and both the waiting plan and the plan waited on for `NoGateAfter`. Look at the other problems that `CheckTogether` finds between plans (`CheckChoicesTogether`, `CheckUnwrittenWaits`, `CheckSharedFiles`) for the same loss, and mend them or say in your account why they are right as they are.
> - One problem is still printed once, in the words it has now.
> - A problem between plans that involves none of the plans the task writes is still dropped. The task cannot mend it.
> - In the task's check, the plans the task writes are read from its worktree. Every other approved plan that has not ended is read as its branch has it. All others are read from the worktree as now.
> - Where a running plan's branch cannot be read, the check uses the worktree's copy and says so in its output. It does not fail for that alone.
> - A check that is given no list of written plans keeps its present verdicts.
>
> **Tests**
>
> Copy the pattern of `tests/Salon.Core.Tests/PlanWorkflowTests.cs` for `Plans.Report`, and the fixture of `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs` (`ApprovedBeforeTheRule`, `PlansCheck`) for the check in a worktree. `PlansCheck` gives no written plans today, so it needs a way to give them. The tests are to catch:
>
> - a task that writes the plan with the higher number, in a circle with an approved plan with the lower number, and passes;
> - a circle that only the running plan's document on its branch shows, while the worktree's older copy does not, and the check passes;
> - a task that writes a plan which waits on a step that no gate of the other plan lands, and passes;
> - a task refused for a circle between two other plans.
>
> It is done when these tests fail on the code as it was where they name a fault, and pass now, and the existing tests of plans pass. If a page of `docs/salon/manual/` says something of this check that is no longer true, name the page and the sentence in your account; this task does not write the manual.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The task's `plans` check now refuses a written plan for the problems between plans that involve it, and for answered questions still listed as open. The selected plan and check tests pass (the process, slow, live and flaky tiers are excluded). The last full run had one failure, in a new test's own setup; I fixed it and reran that test class, which passed.  **Changes** - **Both sides of a problem:** every plan on a circle is now counted, and so are both plans for a missing gate. Each problem is still printed once, in the same words. - **Running plans:** they are read from their branches. If a branch can't be read, the check uses the worktree's copy and says so. - **Answered questions (not in your list):** `salon plan check` also refuses a plan that lists an answered question as open. The task check didn't, so I added it, since you asked for whatever that command refuses.  **The other checks between plans** - **Same loss, now mended:**   - A missing or dropped step in another plan.   - Choices that aren't waited on, or are marked `unawaited` but waited on elsewhere.   - Unwritten waits, shared files, and `Does` naming another plan's step. - **A plan is not blamed for what its document can't change:** a step that is already ticked, or an approval. - **Left as they were:**   - Unknown or declined plan: a task doesn't write either one.   - A choice nothing waits on, and a settled choice: `salon plan check` doesn't pin these on a second plan that the task could mend.  **Tests** With the two original faults put back, the ten between-plan cases, the branch-only circle and the unreadable-branch test all failed. I did not run the answered-question test against the old code, which never ran that rule in a task.  **Manual** I found no sentence that is now untrue. The line in `docs/salon/manual/workflows.md` saying the check is "what `salon plan check` says of the plan the task writes" is now closer to the truth.  **Follow-ups** - The answered-question refusal doesn't quote the reply, so an agent rewriting the plan may not be able to fix it. I'd quote the reply there. - Changes to an approved plan may still miss a problem recorded against the other plan. I found this by reading the code and haven't tested it. - Where circles overlap, one of the plans involved may not be named; `salon plan check` has the same gap. | 302879 | cdc44898 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: commands.md says the task check refuses unaddressed plans   docs/salon/manual/commands.md, under Plans, says of a document in docs/salon/plans/ with no address in its file name: "The refusal runs where `salon plan check` runs: the `check` step of the `plan` workflow, and by hand." That is not so. PlanAddressing.Unaddressed is called only from src/Salon.Cli/PlanCheck.cs:70, and CheckRuns.RunAsync does not call it. It was untrue before this change too, but the author's account says no sentence of the manual is untrue. Either the sentence is corrected, or the task's check also refuses an unaddressed document that the task adds. The change is not failed for it: the task asks about the plan the task writes, which has an address. - follow-up: Answered-question refusal does not give the reply   The task's check now runs AnsweredOpen.Refusals on the plans the task writes. Its message tells the agent to "Write the reply under Decided", but does not quote the reply, which is in an earlier task's log. A planner that rewrites the plan and was not given that reply can only guess it or use up its retries. Quoting the reply in the message (src/Salon.Engine/AnsweredOpen.cs) would mend this. `salon plan check` and the approval would gain by it too. - follow-up: Overlapping circles can leave one circle unreported   Plans.Circles (src/Salon.Core/Plans.cs) does not walk a finished step again. With A waiting on B and C, B on A, and C on B, it reports the circle A, B and never A, C, B. A task that writes only C then passes, though C is on a circle. This needs a circle between the other two plans to be there already, and `salon plan check` names only A, B as well, so the two agree. It was so before this change. - unverified: New tests were not run against the old code   I had no way to put the old code back. From reading it, the circle, NoGateAfter and branch-only circle tests would fail there, since the old filter compared only p.Plan and the old check read every plan from the worktree. The test of a circle between two other plans would pass on the old code as well: it guards the new filter against counting too much, as the task asked. The author says the two original faults were put back and the tests then failed. | 268014 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,219 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 39, `build` 1, `test` 6, `report` 1, 4 refused
- review attempt 1: `read_file` 17, `search_files` 10, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 19 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: commands.md says the task check refuses unaddressed plans   docs/salon/manual/commands.md, under Plans, says of a document in docs/salon/plans/ with no address in its file name: "The refusal runs where `salon plan check` runs: the `check` step of the `plan` workflow, and by hand." That is not so. PlanAddressing.Unaddressed is called only from src/Salon.Cli/PlanCheck.cs:70, and CheckRuns.RunAsync does not call it. It was untrue before this change too, but the author's account says no sentence of the manual is untrue. Either the sentence is corrected, or the task's check also refuses an unaddressed document that the task adds. The change is not failed for it: the task asks about the plan the task writes, which has an address. - follow-up: Answered-question refusal does not give the reply   The task's check now runs AnsweredOpen.Refusals on the plans the task writes. Its message tells the agent to "Write the reply under Decided", but does not quote the reply, which is in an earlier task's log. A planner that rewrites the plan and was not given that reply can only guess it or use up its retries. Quoting the reply in the message (src/Salon.Engine/AnsweredOpen.cs) would mend this. `salon plan check` and the approval would gain by it too. - follow-up: Overlapping circles can leave one circle unreported   Plans.Circles (src/Salon.Core/Plans.cs) does not walk a finished step again. With A waiting on B and C, B on A, and C on B, it reports the circle A, B and never A, C, B. A task that writes only C then passes, though C is on a circle. This needs a circle between the other two plans to be there already, and `salon plan check` names only A, B as well, so the two agree. It was so before this change. - unverified: New tests were not run against the old code   I had no way to put the old code back. From reading it, the circle, NoGateAfter and branch-only circle tests would fail there, since the old filter compared only p.Plan and the old check read every plan from the worktree. The test of a circle between two other plans would pass on the old code as well: it guards the new filter against counting too much, as the task asked. The author says the two original faults were put back and the tests then failed."

## Files reported changed

- `src/Salon.Core/PlanChoices.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/AnsweredOpen.cs`
- `src/Salon.Engine/CurrentPlans.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
- `tests/Salon.Engine.Tests/PlanBehindLogTests.cs`
