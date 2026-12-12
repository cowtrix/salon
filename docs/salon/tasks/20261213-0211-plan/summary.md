---
task: 20261213-0211-plan
address: SAL-TK-347
workflow: plan
stopped: gate
started: 2026-12-12T15:11:18Z
ended: 2026-12-12T15:22:40Z
branch: sal/tk-347
base: efff8380215426d5de6b8970bc88974956257e72
tokens: 872166
by-model: claude-opus-5-5=262077, claude-sonnet-5-5=348012
budget: 0
---

# Task 20261213-0211-plan

## Task

> Write one plan: small mends, and the source control seam finished.
>
> This plan takes groups 4 and 5 of "To take up" in `docs/salon/plans/open_steps_triage.md`, as offered to the person on 2026-12-10. Both groups were to wait until SAL-PL-21 landed, and it has now landed. The person agreed on 2026-12-13 ("Yes, you can proceed").
>
> ## What is still missing
>
> Each point was read from the code on 2026-12-13, and only briefly. Read each again before you write a step for it. Points that turn out to be built are left out of the plan, and the plan says so.
>
> ### Group 4: small mends
>
> 1. **Tests that fail unfairly.** This is R9 of `docs/salon/plans/desk_and_dogfooding_plan.md`, about the tests named in its point 9. `PlaneModuleTests` and `OneChatBarTests` may have been renamed or removed since then. `It_does_not_lead_anywhere_until_it_has_read_the_choice` is now in `tests/Salon.UI.Tests/PlanePageTests.cs`, and `While_a_listing_is_awaited_nothing_more_is_asked_or_sent` is in `FolderTests.cs`. For each test, find out first why it waits and what it waits on, and write that in the plan. Then fix the test, or mark it as AGENTS.md says to. SAL-PL-21 may already have dealt with some of them. Check its document in `docs/salon/plans/done/`.
> 2. **The small things of point 11.** This is R12 of `desk_and_dogfooding_plan.md`. Each needs a test:
>    - When `report` is given a test's name, it answers from the latest call that has a report. Look at `src/Salon.Engine/StepTools.cs`, about lines 547 to 590.
>    - Anything the provider writes to its error stream is not taken as the step's result.
>    - When a driver ends without finishing, the next driver writes an event about it as it resumes.
>    - Salon commits the summary of a declined task.
> 3. **The time of a commit.** This is H2 of `desk_and_dogfooding_plan.md`. The Desk's `repository_state` should say when the last commit was made. `CommitInfo` in `src/Salon.SourceControl.Abstractions/Types.cs` has no time in it.
> 4. **The readers tried on real logs.** This is A1 of `docs/salon/plans/command_reports_plan.md`. `DotnetTestReader` and `DotnetBuildReader` have not been tested on real recorded output. If the outputs of SAL-TK-4 and SAL-TK-5 that the plan names are no longer kept, use output saved from recent checks. Write those outputs as test data.
> 5. **Two findings from the review of SAL-TK-346.**
>    - `plan_note`, in `src/Salon.Engine/StepTools.cs` at about line 905, refuses a plan only if the plan is approved. It also needs to refuse a finished plan, one in `plans/done/` (`PlanFiles.IsFinished`), as `PlanTasks.Committed` already does.
>    - The summary comment on `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs`, at about line 650, does not say that finished plans are left out. Correct it.
>
> ### Group 5: the source control seam
>
> These are B2, B3 and B5 of `docs/salon/plans/test_tiers_plan.md`. That plan's "Not ticked" notes say what is done and what is left.
>
> 6. **B2.** `src/Salon.Engine/Git.cs` is still there, beside `Salon.SourceControl.Git`. Move what it holds that is still used behind the contract, or into `Salon.SourceControl.Git`, and delete what is no longer used.
> 7. **B3.** `SourceRepositories.Default()` in `src/Salon.Engine/SourceRepositories.cs` returns `new GitSourceControl()`, so the engine falls back to git. Make the CLI and the host give the source control, and give the engine no default.
> 8. **B5.** Write the test that scans for the invariant: nothing in `Salon.Engine` reaches git except through the contract. Then say so in `AGENTS.md`'s invariants and in `design.md` sections 5 and 9. `DriverSourceControlSeamTests.cs` and `CommandRunnerSourceTests` already scan part of this. Widen what exists rather than starting again.
>
> ## Points to settle with the person
>
> Ask these with `choose`, each with a recommendation:
>
> - If a test of point 1 can't be fixed quickly, is it marked `flaky` and left for later, or is it fixed in this plan whatever that costs?
> - After B3, may `Salon.Engine` reference `Salon.SourceControl.Git` at all, for example in a test helper? Or may only the CLI and the host reference it?
>
> ## Shape
>
> - The two groups touch different files, so they can run side by side. Within each group, steps that change the same files come one after another, with `after`. Points 2, 5 and 6 may all change `StepTools.cs` or `Driver.cs`.
> - Tests of salon's logic run on the simulated repository, in the first tier. A test starts git only where git is what it tests, and it says why. Follow "What to test" in `AGENTS.md`: write no test that restates the code.
> - Each change to what salon does changes its concept or the manual in the same step.
> - The plan ends with a gate for the person.
> - When the plan lands, these are done: R9, R12 and H2 of `desk_and_dogfooding_plan.md`, A1 of `command_reports_plan.md`, and B2, B3 and B5 of `test_tiers_plan.md`. Say so in the plan. Do not tick them; the person does.
>
> ## Not this plan
>
> - Group 6 (faster tests) and the rest of `test_tiers_plan.md`.
> - R5 and R7 (measuring from task to task, group 3).
> - R4 and R8, which wait on the person's choice.
>
> ## Budget
>
> Give each step a budget, in raw tokens, based on the cost of recent tasks of a similar size in `docs/salon/tasks/*/events.jsonl`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote SAL-PL-29, "Small mends, and the source control seam finished", in `docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md`. It has twelve steps ending in a gate for you, and I left the owner's note. I changed no code.  **What reading the code turned up:** - **`report` by test name** is already built. Only a test for it is missing, and that is part of SAL-PL-29a. - **The tests that failed unfairly** appear already dealt with: bUnit now waits 10 seconds instead of 1. One of the five tests no longer exists. SAL-PL-29g runs the other four to confirm it. - **`Git.cs`** no longer runs git, so B2 is mostly moving and deleting what is left. Two engine files still look for `.git` themselves. - **Removing the engine's git default (B3)** is the big job, about 200 places in 87 files. I split it into two large steps. - **The two groups** can't run wholly side by side, because B3 changes files that the small mends also change.  **Waiting on you:** both are written on option a. - **Choice 76:** a test that can't be mended quickly is marked `flaky` and left for later. - **Choice 77:** only the programs (and tests that need real git) reference the git implementation, not the engine.  **Left out:** the task asked for a budget on each step, but this planning step's instructions say salon works budgets out and to write none. The steps are marked `small` or `large` instead.  **Not verified:** - I built and ran nothing, so I don't know whether the four tests still fail under load. - The logs from SAL-TK-4 and SAL-TK-5 aren't in this working copy, so SAL-PL-29f records fresh output if they can't be read. | 268818 | 6f1beb81 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I've put the two open choices under "Open" in the form the plan check asks for, both written on option a, and I'm finishing with my account of the plan.  I wrote SAL-PL-29, "Small mends, and the source control seam finished", in `docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md`. It has twelve steps, ending in a gate for you. I also left the owner's note and changed no code.  **What reading the code turned up:** - **`report` by test name** is already built. Only its test is missing, and SAL-PL-29a adds it. - **The tests that failed unfairly** appear already dealt with, since bUnit now waits 10 seconds instead of 1. One of the five tests no longer exists. SAL-PL-29g runs the other four to confirm it. - **`Git.cs`** no longer runs git, so B2 is mostly moving and deleting what is left. Two engine files still look for `.git` themselves. - **Removing the engine's git default (B3)** is the big job, about 200 places in 87 files. I split it into two large steps. - **The two groups** can't run wholly side by side, because B3 changes files that the small mends also change.  **Waiting on you** (neither is answered, and the plan is written on option a of both): - **Choice 76:** a test that can't be mended quickly is marked `flaky` and left for later. - **Choice 77:** only the programs, and tests that need real git, reference the git implementation; the engine does not.  **Left out:** you asked for a budget on each step, but this planning step is told to write none because salon calculates them. The steps are marked `small` or `large` instead, and unmarked where in between.  **Not verified:** - I built and ran nothing, so I don't know whether the four tests still fail under load. - I haven't re-run the plan check after the fix; salon runs it next. - The logs from SAL-TK-4 and SAL-TK-5 aren't in this working copy, so SAL-PL-29f records fresh output if they can't be read. | 33168 | 471c7029 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - The plan names a test class that no longer exists. "What is there already" (The source control seam) says `CommandRunnerSourceTests` scans `Driver.cs` and `StepTools.cs` for started processes, and SAL-PL-29m says to widen that class. `tests/Salon.Engine.Tests/CommandRunnerSeamTests.cs` now holds only `TableCommandRunnerTests` and `CommandRunnerSeamTests`, and no .cs file contains the name `CommandRunnerSourceTests`. SAL-TK-335 (SAL-PL-21r.14) removed the scan as having no fault a user could meet; see `docs/salon/tasks/20261212-0127-reviewed/summary.md`. The request and the notes in `test_tiers_plan.md` are out of date on this. The plan should say that the scan was removed, and SAL-PL-29m should say that it writes the process scan new, because the invariant now needs it. - The same bullet of "What is there already" says `DriverSourceControlSeamTests` scans the two files for git. That class runs a task and records its calls on the contract. The scan is in `DriverSourceControlSourceTests`, in the same file (`DriverSourceControlSeamTests.cs:109`). SAL-PL-29m names the right class, so the plan disagrees with itself. - SAL-PL-29a changes when `plan_note` is refused but names no document to update. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", describes the tool and its refusals: the note "is not written again once the plan is approved". The step must say that it adds the refusal for a finished plan there. The territory already covers `docs/salon/concepts/**`. | 299018 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the reviewer's three points in SAL-PL-29, "Small mends, and the source control seam finished" (`docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md`):  - **Process scan:** `CommandRunnerSourceTests` no longer exists, as SAL-TK-335 removed it. The plan now says so, and SAL-PL-29m writes a new scan for processes started outside the command runner. - **Git scan:** the plan now names the right class, `DriverSourceControlSourceTests`, for the existing git scan. - **Finished plans:** SAL-PL-29a now says to add the new `plan_note` refusal to `SAL-CN-12-plan-owner.md`.  The plan has twelve steps and ends in a gate for you. I also replaced the owner's note and changed no code.  **What reading the code turned up:** - **`report` by test name** is already built. Only its test is missing, and SAL-PL-29a adds it. - **The tests that failed unfairly** appear already dealt with, since bUnit now waits 10 seconds instead of 1. One of the five no longer exists, and SAL-PL-29g runs the other four to confirm it. - **`Git.cs`** no longer runs git, so B2 is mostly moving and deleting what is left. Two engine files still look for `.git` themselves. - **Removing the engine's git default (B3)** is the big job, at about 200 places in 87 files. I split it into two large steps. - **The two groups** can't run wholly side by side, because B3 changes files that the small mends also change.  **Waiting on you** (neither is answered, and the plan is written on option a of both): - **Choice 76:** a test that can't be mended quickly is marked `flaky` and left for later. - **Choice 77:** only the programs, and tests that need real git, reference the git implementation; the engine does not.  **Left out:** you asked for a budget on each step, but this planning step is told to write none because salon calculates them. Steps are marked `small` or `large` instead, and left unmarked where in between.  **No document to update for two changes:** I found nothing in the concepts or manual that describes what `repository_state` returns (SAL-PL-29e). SAL-PL-29d updates `design.md` for the error stream, as I found no concept or manual page about it.  **Not verified:** - I built and ran nothing, so I don't know whether the four tests still fail under load. - I haven't re-run the plan check on these edits; salon runs it next. - The logs from SAL-TK-4 and SAL-TK-5 aren't in this working copy, so SAL-PL-29f records fresh output if they can't be read. | 46026 | b1662960 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The three findings of the last review are mended. The plan now says that `CommandRunnerSourceTests` was removed by SAL-TK-335 and that SAL-PL-29m writes the process scan new. It names `DriverSourceControlSourceTests` as the class that holds the git scan. SAL-PL-29a now updates "Its note" in `SAL-CN-12-plan-owner.md`. No finding stands against the plan. - Checked against the code and found true: the claims about `Git.cs`, `Catalogue.cs`, `RepositoryList.cs`, `SourceRepositories.Default()`, the two `SpendingLimit` calls, `Driver.Settle`, `Driver.ResumeAsync`, `TaskLock`, `ClaudeStream.cs`, `plan_note`, `report`, `CommitInfo`, `RefreshUnapproved` and the bUnit wait of 10 seconds. No two steps without an order between them were found to change the same file. Questions 76 and 77 have no answer and are under "Open". - Not verified: the count of about 200 places in 87 files was not recounted. The bodies of the four UI tests were not read again, only where they are. The tests of the two readers were not read. Nothing was built or run. | 225136 |  |

## Texts that judged

- review attempt 2: role `08CBA4E4FD3F427B`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 33168 weighted tokens
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 46026 weighted tokens
- review finding: review attempt 2: passed with findings: "- The three findings of the last review are mended. The plan now says that `CommandRunnerSourceTests` was removed by SAL-TK-335 and that SAL-PL-29m writes the process scan new. It names `DriverSourceControlSourceTests` as the class that holds the git scan. SAL-PL-29a now updates "Its note" in `SAL-CN-12-plan-owner.md`. No finding stands against the plan. - Checked against the code and found true: the claims about `Git.cs`, `Catalogue.cs`, `RepositoryList.cs`, `SourceRepositories.Default()`, the two `SpendingLimit` calls, `Driver.Settle`, `Driver.ResumeAsync`, `TaskLock`, `ClaudeStream.cs`, `plan_note`, `report`, `CommitInfo`, `RefreshUnapproved` and the bUnit wait of 10 seconds. No two steps without an order between them were found to change the same file. Questions 76 and 77 have no answer and are under "Open". - Not verified: the count of about 200 places in 87 files was not recounted. The bodies of the four UI tests were not read again, only where they are. The tests of the two readers were not read. Nothing was built or run."

## Files reported changed

- `docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md`
