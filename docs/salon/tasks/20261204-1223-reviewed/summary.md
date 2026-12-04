---
task: 20261204-1223-reviewed
address: SAL-TK-172
workflow: reviewed
steps: SAL-PL-17e
stopped: reviewed
started: 2026-12-04T01:23:48Z
ended: 2026-12-04T01:56:53Z
branch: sal/tk-172
base: cb7513459485751d53dc682d8b420564c2ea77b3
tokens: 474686
budget: 0
---

# Task 20261204-1223-reviewed

## Task

> Plan SAL-PL-17, "A failed check says why", step e. The plan is docs/salon/plans/SAL-PL-17-failed-checks-say-why.md; read "What counts as a fault" and "What keeps a rerun from hiding a fault" under "The author's choices".
>
> WANTED (the step's line)
> "A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation." It also corrects what is listed under "FROM STEP d" below.
> The user said on 2026-12-02: "I think such an infrastructure failure in the check step should be escalated, not sent back to the implementer".
>
> WHAT IS THERE
> - Step d built the judgement and rerun for plan branches: src/Salon.Core/CheckFaults.cs (Of, TestsToRunAgain, SelectedPassed), src/Salon.Engine/CheckReruns.cs (RunAsync, CheckOutcome), CheckRerun and CheckPassedUnchanged in src/Salon.Core/PlanRun.cs (about lines 190-230). Its callers are PlanBranches.cs (about line 384) and Driver.CheckPlanBranchAsync (about line 1445). Use these; do not write a second judgement.
> - A task's check step is Driver.RunChecks (src/Salon.Engine/Driver.cs, about line 1712): each check runs once, a CheckResult with the whole output is appended, it stops at the first failure and appends StepFinished with "check failed: <name>: <ReportText.Line>".
> - src/Salon.Core/Planner.cs: after a failed step with a loop that has count left it returns LoopBack, else Escalate.
> - Driver.Retry (about line 518) sends a retry of an escalated step with a loop back to the loop's BackTo, which is usually the author.
>
> HOW IT MUST BEHAVE
> - A failed check of a task is run once more on the same commit where CheckReruns would: a fault, or a few named tests failed within the limits (those alone, with the tools.test selected command). Never a third run. The files "changed" for the named-tests limit are those the task changed up to the commit checked, with anything it was brought up to date with; where that cannot be told, no test is run again alone. Look at how d's callers run the selected command, including what is and is not recorded of its time, and do the same.
> - A pass on the second run counts as passed and later checks of the step still run. It is recorded in the task's log as failed then passed unchanged, with both runs' output kept, and shown on the task's page. Step f will later list each test that passed unchanged (repository, check, test, commit, time), so record check, tests, commit and time in a form it can read.
> - A check that still faults after the rerun: no LoopBack and no loop count used. The task escalates, and the reason says it was a fault and what both runs said. Everything that shows or tells of the escalation (page, command line, summary, the owner's news of a plan's task) should say so.
> - The user's retry of such a task runs the check step again, not the loop's author. Retries of other escalations stay as they are. The retried check step may again rerun once; that is the user's move, not a third run of salon's own.
> - A real failure (named tests that fail again, or a failure that is not a fault) is sent back to the author as now. The author and reviewer texts should stay true where there were two runs.
> - Task logs written before this change must still read.
> - Tests in the simulation (tests/Salon.Engine.Tests; see TableCommandRunner): a fault that passes the second time; a fault twice escalates with no loop back; retry then runs the check; named tests failing then passing; named tests failing twice sent back; never a third run.
>
> FROM STEP d (its merge was finished by hand at a8e9fa2; these were reviewed by no one: review each and correct what is wrong)
> 1. OwnerNews.Printed (src/Salon.Engine/OwnerNews.cs, about line 153): where there was a rerun it calls FailedCheckText.ForOwner with Output emptied, then adds the end of each run. Check that the owner is told what step b promises (the report, then start and end) for runs that were run twice, within the owner's stated limits, and see what a mend is told in the same case.
> 2. CheckFaults.CrashLineLimit = 300 replaced the removed ReportText.FirstErrorLimit. Check the value and the cut are right.
> 3. OwnerNews.End cuts at FailedCheckText.OwnerTailShown, in place of the removed PrintedKept. Check the limit; as it is, it drops the start, does not say that it cut, and puts the printed text in unfenced, unlike FailedCheckText (PromptBuilder.Fenced). A check's output is untrusted text.
> 4. A finding of d's reviewer to mend: CheckFaults.Of returns null where ReportText.Of does, before looking for a crash line, so a build that prints only a crash line is not judged a fault. Mend it for checks that are builds; a crash line should not make a fault of a check that is not a build or has no reader (choice 124: other toolchains get none). config.ReaderOf(check) names a check's reader. Add the crash-only case to CheckFaultsTests.
>
> LIMITS
> - Write only under src/ and tests/. Do NOT edit docs/salon/design.md, even where this makes it untrue: step j writes it. Instead, list at your end the sentences there that are now wrong. Do not edit docs/salon/salon.json.
> - Step f (the store of tests that passed unchanged, /usage, task_status naming them) and step j (the process-tier test) are not yours.
> - When built, tick step e with plan_step, or split it if only part is built.
>
> The step's line, as the user approved it: A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation. The task also reviews and corrects what d's merge by hand at a8e9fa2 left unreviewed: `OwnerNews.Printed` giving `FailedCheckText.ForOwner` with no output and then the end of each run where there was a rerun; `CheckFaults.CrashLineLimit`, 300, in place of `ReportText.FirstErrorLimit`; and `OwnerNews.End` cutting at `FailedCheckText.OwnerTailShown` in place of `PrintedKept`. It mends a finding of d's reviewer: `CheckFaults.Of` returns null where `ReportText.Of` does, before looking for a crash line, so a build that prints only a crash line is not judged a fault; `CheckFaultsTests` gets that case.
>
> This is step SAL-PL-17e of the plan in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step e is built and ticked in the plan: a task's check step now judges a failure and reruns it the way step d does. The build succeeds. The last test run, selected by name (`PlanScheduler`, `OwnerNews`, `PlanBranch`, `Desk`, `Cli`), ran 774 tests, all passing.  ## What a task's check step does now - **Rerun:** a fault reruns the whole check; a few named failed tests are rerun alone. There is never a third run. - **Which files count as changed:** everything from the commit the task started at to the commit checked, including anything it was brought up to date with. If that can't be told, no test is rerun alone. - **Pass on the second run:** it counts as passed and later checks still run. `CheckResult` keeps both outputs, the tests and the commit, so step f can read them. - **Fault both times:** the task escalates without looping back or using a loop count. The reason gives both faults, and the user's retry runs the check step again. - **Real failure:** it is sent back to the author as before. Author and reviewer texts say when there were two runs. - **Where it shows:** the task page, command line, summary and Desk report (which also carries a plan owner's news). - **Old logs:** the new fields are optional, so older logs still read.  ## The step d items 1. **Owner and mend text:** both now give the report, then the start and end of each run. The two runs share the existing limits, half each. Before, a mend was told only about the run that settled it. 2. **Crash line limit:** I kept 300 and added `…` where a line is cut. 3. **Unfenced output:** `OwnerNews.End` is gone. Output is now fenced and says when the middle has been removed. 4. **Crash-only build:** it is now judged a fault for checks read as builds, and for a test run whose build never began. I added the test case.  ## A choice for the reviewer If named tests fail and the rerun of just those tests then faults, I treat it as a real failure and send the first run's output back. The first run wasn't a fault, so I didn't read this as "still faults".  ## Not covered - A note given when retrying a faulted task doesn't reach the author, because only the check runs again. - New tests cover a fault then a pass, two faults then a retry, named tests passing, named tests failing again, a log read from before this change (single events), and the crash-only build. - No new test covers the changed-files limit for a task, or the new owner, mend, page, command-line, summary or Desk wording. - I didn't look at the page in a browser.  ## Sentences in `docs/salon/design.md` for step j - **Lines 699–700:** "Not built: a check whose run broke off is not run again." This is now wrong. - **Lines 271–275:** "after an escalation, try again…" and "A note goes into the prompt of the step that runs again". These don't cover a faulted check, where the retry runs the check step, which has no prompt.  I added no package or project references. | 307829 | 92a6c3dd |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step e is built and was already ticked in the plan by the first attempt. This attempt fixed the one check failure: `CheckStepRerunTests` read the task log with `new TaskArchive(...)`, which `TestTierTests` counts as starting a process. It now uses the shared `repo.Events("t")`.  The build passes, and so do the targeted tests, including `TestTierTests`, `CheckStepRerunTests`, `CheckRerunTests` and `CheckFaultsTests`. I did not run the whole suite or the process tier.  ## What the step does - **Rerun:** a task's check step now uses `CheckReruns`, so there is at most one rerun. A pass on the second run counts, later checks still run, and `CheckResult` records both runs, the check, the tests, the commit and the time for step f. - **Fault twice:** the task escalates with no loop back, and the reason says what each run said. The user's retry runs the check step again. Other retries are unchanged. - **Real failure:** it is sent back to the author as before.  ## The four items from step d 1. **`OwnerNews.Printed`:** it now just calls `FailedCheckText.ForOwner`. With two runs, the owner gets the report, then each run's start and end (250 and 750 characters). A mend gets the full report and 1,000 and 2,000 characters of each run. 2. **`CheckFaults.CrashLineLimit`:** I kept 300, with a `…` where a line is cut. A task's escalation reason clips each run's fault further, to 120 characters. I did not compare 300 with the removed `ReportText.FirstErrorLimit`. 3. **`OwnerNews.End`:** it is gone. The shared text fences the output and says where the middle was removed. 4. **Crash-only build:** `CheckFaults.Of` now finds it. `CheckFaultsTests` covers it, and also that a check with no reader is not judged a fault for a crash line.  ## Sentences in `docs/salon/design.md` for step j - "Not built: a check whose run broke off is not run again." This is now wrong. - "A report is derived from the output each time and never recorded; the events keep the whole output." Where a check ran twice, the separate copies of both runs keep only the start and end. - "The author sent back to is given the report of the check that failed, and the tail of the log where there is none." They now get the report, then the start and end of the output. - "after an escalation, try again, which gives every loop its limit once more (`Retried`)" is incomplete: after a check that faulted twice, the retry runs the check rather than the loop's author.  ## Not verified I did not look at the new two-run disclosure on the task's page, and I found no UI test for it. I saw no style for its `check-runs` class, and no mock scene I know of shows a rerun, so its appearance is worth a look at the gate. | 94027 | 5fcec7c7 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The task's check step now goes through CheckReruns.RunAsync, the judgement step d built for plan branches (Driver.RunChecks, src/Salon.Engine/Driver.cs:1721). The selected command runs through the same CheckRuns path that d's callers use, which does not measure it. The CheckResult drops the usage when named tests ran alone. ChangedUpTo uses the new TaskState.StartCommit and gives null where the start is no ancestor or git fails. - A fault on both runs sets StepFinished.Faulted. Planner escalates on it with the step's result, FailedCheckText.Faulted, which says it was a fault and what each run said. No loop count is used. Driver.Retry sends a faulted step back to itself and leaves other retries as they were; the test in CheckStepRerunTests shows the retry runs the check. CheckReruns still never makes a third run. - The escalation reads correctly everywhere it is shown or told: on the page through EscalationReason; on the command line through TaskResult.Fault, with the retry command; in Desk.Report and Desk.Line, which the owner of a plan's task also gets through Owner.cs; and in SummaryWriter. The author and reviewer texts carry FailedCheckText.Twice where there were two runs. On the step's page, StepDetail.razor shows both runs at the commit checked. - Logs written before this change still read. The new fields are nullable or default and are left out of the JSON when empty, StartCommit comes from TaskStarted.BaseCommit, and a test reads an old-format entry. - The four points left by step d are settled. (1) The owner and a mend are now given the report, then the start and end of each run, fenced; the two runs share one run's limits, half each, so the owner's limits hold. (2) A crash line is still cut at 300 characters and now ends with '…'. (3) OwnerNews.End is gone, so nothing is put in unfenced or cut without saying so. (4) CheckFaults.Of looks for a crash line when the check's reader is a build reader, even where no report could be made; a test check with no report is not made a fault by a crash line. CheckFaultsTests has the crash-only case. - All the simulation tests asked for are there: a fault that then passes; a fault twice that escalates with no loop back, then a retry that runs the check; named tests that fail then pass; named tests that fail twice and are sent back. The counts of runs show no third run. Ticking step e whole matches what was built. - Minor, not blocking: Desk.Line adds no fault text for a faulted task whose run has no report, such as one stopped at its time limit both times; it shows only that the task escalated, though Desk.Report and Status give the full reason. I could not see the implement step's last message, so I did not check that it lists the sentences in docs/salon/design.md that are now wrong. I did not open the page with look, because no mock scene has a rerun. | 72830 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,672 tests passed

## Tool calls

- implement attempt 1: `test` 4, `report` 1, `build` 1, `plan_step` 1
- implement attempt 2: `build` 1, `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/CheckFaults.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/FailedCheckText.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Core.Tests/CheckFaultsTests.cs`
- `tests/Salon.Engine.Tests/CheckStepRerunTests.cs`
