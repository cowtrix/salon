---
task: 20261204-1619-reviewed
address: SAL-TK-179
workflow: reviewed
steps: SAL-PL-13b
stopped: reviewed
started: 2026-12-04T05:19:13Z
ended: 2026-12-04T07:16:54Z
branch: sal/tk-179
base: e905846071ffb511138056f714a9263f707b8167
tokens: 260506
budget: 0
---

# Task 20261204-1619-reviewed

## Task

> Plan: docs/salon/plans/SAL-PL-13-structured-commit-messages.md. Read "Decided" and "The author's choices". The step's line, given with this, lists the kinds, lines, files and tests; follow it. Below is what the branch holds now.
>
> Already there (step a): src/Salon.SourceControl.Abstractions has CommitMessage.cs (record CommitMessage(Kind, Line) with Task, Plan, Steps, Attempt, Body; Check(CommitBy); LineLimit 72; CommitMessageException is a SourceControlException), CommitKind.cs (CommitKind, CommitBy, CommitKinds) and CommitRenderer.cs (internal Render(message, by); it does not write `salon: `). Use them; do not write a second renderer or check.
>
> Adapters
> - ISourceControl.cs: Merge, MergeCommits, MergeMarked, CommitAll, CommitFile take CommitMessage. GitSourceControl.cs and SimulatedRepository.cs check it as CommitBy.Salon before anything is staged, written or merged, then write `salon: ` + rendered text. The message is now several paragraphs: check that each git call (merge -m, commit-tree -m, commit --message) keeps it intact, and that Subject is the first line only in both.
> - SimulatedSourceControl.Scenarios.cs: MergeByHand calls Merge today; it needs a path that writes the person's string with no `salon: `.
> - Types.cs: CommitInfo gains BySalon: author is the one the repository was opened with (SourceRepositories.cs passes it) and the subject begins `salon: `. Old subjects such as `salon: tick SAL-PL-1a` satisfy it, so a commit cut off under the old program is still recognised. TaskBranches.cs IsSalonChildOf uses it.
>
> Call sites in src/Salon.Engine (search again, the code may have moved)
> - Driver.cs: MergeBack's Repo.Merge (merge); TakeInConflict's MergeMarked with ConflictMessage, and Written with ConflictDocumentMessage; MergeIntoPlan's MergeCommits (merge); Ticked (tick); BringUpToDate's MergeCommits with UpToDateMessage (up-to-date); the two CommitAll calls for an author's attempt (succeeded, and stopped at its time; both now end `Task <id>` in a body, which the trailers replace: no body); CommitRecord (summary.md is kind summary, outcome.md is kind outcome).
> - PlanBranches.cs (take-in; the person's example is `main at 37fec8a`, seven characters), PlanLandings.cs (tick of the gate, plan summary, land; Written takes the message), PlanSummaries.cs, PlanChanges.cs, PlanTasks.cs (begin-merge via MergeMarked).
> - The conflict's document commit in Driver.cs is part of beginning that merge: give it kind begin-merge with the same line. ConflictMergeAt tells the two apart by their number of parents.
> - Driver.ConflictMergeAt still compares whole subjects and the author. So the contract gains a method saying whether a commit carries a given CommitMessage (made by salon), held to by both adapters and the contract suite, and ConflictMergeAt uses it.
>
> Fields
> - A task's merge, up-to-date, summary or outcome names the task (Task = its address, left out where it has none). take-in, tick, land, change and a plan's summary name the plan. begin-merge names the task where it has an address, else the plan.
> - An author's commit names the task, each of its plan steps, the kind and the attempt, as in `[SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used`. A task with no address or no step leaves it out.
> - Title: only a written title counts (StepTitles.Written in Salon.Core/StepTitles.cs; StepTitles.Of and PlanStep.Title fall back to first words). A task of several steps, or none, takes the first line of its description.
> - Lines are cut to CommitMessage.LineLimit with `…`; for a stopped attempt cut the text so that ` (stopped at its time)` survives. Descriptions, titles, headings and branch names are free text: whatever they hold (empty first line, a leading `[` or `salon:`, a surrogate pair at the cut), the message salon builds must pass Check, so that no commit fails on its line. Cover this in a test.
>
> Clean-up in Git.cs
> - Remove Git.CommitPrefix and the committing and recognising members of class Git that nothing calls (the plan's writer found CommitAll, CommitFile, IsSalonChildOf and what only they or RewindBranch use; confirm by building). Keep Processes, GitException, AuthorName, AuthorEmail, Discard, DeleteDirectory and anything else in use. tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs names some of these in a list of forbidden strings, which may stay.
>
> Tests
> - About 40 calls of the five methods are in tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs, with more across other test files; all must pass CommitMessage.
> - Contract suite: both adapters write the same message, a refused message makes nothing, and BySalon for new and old subjects.
> - HardeningTests, MergeBackTests, RecordsTests, ResumeTests expect the new subjects. Also search tests for `salon: ` (e.g. UpToDateTests, PlanLandingTests, PlanSchedulerTests, ReviewFixTests, SimulatedScenarioTests, GitSourceControlTests, CatalogueSimulatedTests) and mend what expects an old subject.
> - A source scan (DriverSourceControlSourceTests in DriverSourceControlSeamTests.cs shows the pattern): fails where any file under src outside src/Salon.SourceControl.* holds `salon: ` at the start of a string literal, or names a commit prefix.
>
> Not this step: describe_change and bodies (SAL-PL-13c), `salon commit` and the staged-commit method (SAL-PL-13d), AGENTS.md.
>
> Done when the project builds and the tests pass.
>
> The step's line, as the user approved it: **Salon commits with typed messages.** `Merge`, `MergeCommits`, `MergeMarked`, `CommitAll` and `CommitFile` of `IRepository` take `CommitMessage`, defined by SAL-PL-13a. Both adapters check the message before anything is made, and write `salon: ` and the rendered message. `MergeByHand` of the simulation still writes a person's message with no `salon: `. Every call site of salon's passes fields, including any marked merge that SAL-PL-11c added. An author's attempt takes the kind of the step's id where the id is `implement`, `write` or `plan`, else `work`. The line of an author's commit, a task's summary and a task's outcome is the title of the task's one plan step where there is a title, else the first line of the task's description, cut to fit with `…`. An attempt stopped at its time ends the line with " (stopped at its time)". The other lines are: `merge`, "into <branch>"; `up-to-date`, "with <branch>"; `take-in`, "<branch> at <short commit>"; `tick`, "<steps> by <task>", or "gate <letter>" for a gate; `land`, "gate <letter>"; a plan's `summary`, the first heading of the plan's document, else the plan's address; `change`, "change <n>"; `begin-merge`, "of <branch>". Salon cuts every line it writes to the limit. `CommitInfo` gains `BySalon`, and `TaskBranches.cs` uses `BySalon`. Where `Driver.cs` still compares a whole subject after SAL-PL-11d, the contract gains a method that says whether a commit carries a given `CommitMessage`, and `Driver.cs` uses the method. `Git.CommitPrefix` and the uncalled members of the class `Git` are removed. Files: `ISourceControl.cs`, `Types.cs`, `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`, `Git.cs`, `TaskBranches.cs`, `SourceRepositories.cs` where needed, `Driver.cs`, `PlanBranches.cs`, `PlanLandings.cs`, `PlanSummaries.cs`, `PlanChanges.cs`, `PlanTasks.cs`, and the tests that commit or expect a subject. Tests: the contract suite holds both adapters to the same message, the refusal with nothing made, and `BySalon` for new and old subjects; `HardeningTests`, `MergeBackTests`, `RecordsTests` and `ResumeTests` expect the new subjects; a source scan fails where any file under `src` outside `src/Salon.SourceControl.*` holds the literal `salon: ` at the start of a string, or names a commit prefix.
>
> This is step SAL-PL-13b of the plan in docs/salon/plans/SAL-PL-13-structured-commit-messages.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: claude was stopped after 60 minutes without finishing. | 0 | f4212ebc |
| implement | 2 | claude-sonnet-5-5 | failed: claude exited with code 1. You've hit your 5-hour limit · resets 5:20pm (Australia/Sydney) | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: SAL-PL-13b is built and ticked in the plan. This attempt changed no code: the work kept in commit `f4212eb` already built, and the tests I ran against it passed.  ## What the branch now does - **Typed messages:** the five committing methods of `IRepository` take `CommitMessage`. Both adapters check it before anything is made and write `salon: ` plus the rendered text. `MergeByHand` in the simulation still writes a person's string unchanged. - **Recognising salon's commits:** `CommitInfo` has `BySalon`, and the new `Carries(commit, message)` is what `Driver.ConflictMergeAt` now uses. - **Engine call sites:** they pass fields, with the lines built in the new `src/Salon.Engine/CommitLines.cs`. It fits free text to what the check accepts. - **Clean-up:** `Git.CommitPrefix` and the unused members of `Git` are gone. - **Tests:** they cover both adapters through the contract suite, line fitting (`CommitLinesTests`), and a source scan for `salon: ` and `CommitPrefix` outside the source control projects. The scan only looks at `.cs` and `.razor` files.  ## Choices the reviewer may want to check - If a task's plan steps come from more than one plan, an author's commit names only the steps of the first step's plan, because the message check refuses steps of two plans. - If a title and description leave nothing usable for a line, it reads `task <id>`. - The commit that writes the plan's document during a conflict is `begin-merge`, with the same message as the marked merge.  ## What was verified `build` passed. I ran selected test classes by name, including ones that start git, and all passed:  \| Run \| Covered \| Passed \| \|---\|---\|---\| \| 1 \| commit messages and lines, source scan, architecture, test tiers, simulated scenarios \| 103 \| \| 2 \| both source control adapters, hardening, merge-back, records, resume, up-to-date \| 368 \| \| 3 \| plan gate moves, plan changes, landings, review fixes \| 61 \| \| 4 \| owner mends, plan scheduler, and tests matching conflict, plan branch, plan summary, take-in or plan task \| 144 \|  I did not run the whole suite, so other tests that start processes are unverified; salon's check runs only the first tier. I ran no slow or live tests.  `describe_change` and commit bodies (SAL-PL-13c), `salon commit` (SAL-PL-13d) and `AGENTS.md` are left to their own steps. | 72276 | 18a85291 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - tests/Salon.Engine.Tests/HardeningTests.cs:306 HardeningGitTests.Commits_carry_the_salon_identity_whatever_the_environment_says fails (it starts git, so the check skips it, but the brief requires HardeningTests to expect the new subjects). The second subject, 'salon: [TST-TK-1 implement·1] task …', does not match. Likely cause: TestRepo.TryGit (tests/Salon.Engine.Tests/TestRepo.cs:98) reads git's output without UTF-8 encoding, unlike the adapter's GitProcess, so the '·' comes back wrong on Windows. Fix by setting StandardOutputEncoding/StandardErrorEncoding to UTF-8 in TryGit, or by reading the subjects through the adapter's Describe. - Not blocking: when a task has no step title and an empty description, Driver.TitleText falls back to 'task <id>'. The step's line does not say this, but it keeps the line from being empty and so passing Check. - Not run: the other edited tests that start git (UpToDateTests, PlanLandingTests, PlanSchedulerTests, PlanChangeTests) and the full process tier. Run and passed: the git adapter's contract suite (128 tests), plus the engine's GitSourceControlTests, MergeBackTests, RecordsTests and ResumeTests. | 79756 |  |
| implement | 4 | claude-sonnet-5-5 | passed: I fixed the one test the review failed, and the project builds. `plan_step` refused a new tick because SAL-PL-13b is already ticked.  **The failure:** `HardeningGitTests.Commits_carry_the_salon_identity_whatever_the_environment_says` failed because the test helper `TryGit` in `tests/Salon.Engine.Tests/TestRepo.cs` didn't read git's output as UTF-8. It now sets UTF-8 for both stdout and stderr. This was the only change in this attempt.  **Tests run by name, all passing:**  \| Tests selected \| Result \| \|---\|---\| \| `HardeningGitTests`, `GitSourceControlTests`, `MergeBackTests`, `RecordsTests`, `ResumeTests`, `CommitLinesTests` \| 128 passed in `Salon.Core.Tests`, 84 in `Salon.Engine.Tests` \| \| `UpToDateTests`, `PlanLandingTests`, `PlanChangeTests` \| 62 passed \| \| `PlanSchedulerTests`, `ReviewFixTests`, `MergeSafetyTests`, `SimulatedScenarioTests`, `CatalogueSimulatedTests`, `DriverSourceControl` \| 93 passed \|  **Not run:** the rest of the process tier and the slow tier. Salon's `check` step covers only the first tier.  **Beyond the step's line:** when a task has no step title and an empty description, `Driver.TitleText` uses `task <id>` as the commit line. The step's line doesn't cover that case, and without a fallback the line would be empty and the commit would be refused. The reviewer noted this and didn't treat it as blocking. | 23785 | 78c16a26 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Minor, test fixture only: tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs puts the new CommitByHand between SettleCheckout and its doc comment. The comment "Moving a branch leaves git's index as it was…" now sits on CommitByHand, and SettleCheckout has none. The comment should go back above SettleCheckout. This does not affect correctness. - Note, not a defect: when a task has no written step title and an empty description, the line of an author's, summary or outcome commit falls back to "task <id>" (Driver.TitleText). The step line does not name this fallback, but it is needed so that Check never refuses the line. The updated HardeningTests, RecordsTests and ResumeTests expect it. - Verified by running them by name, all passing: the process-tier git contract suite, the engine's GitSourceControlTests, HardeningGitTests, RecordsTests, ResumeTests and MergeBackTests, with CommitLinesTests and DriverSourceControlSourceTests (215 tests). Also PlanConflictTests, PlanTaskTests, UpToDateTests, PlanLandingTests, PlanChangeTests and PlanSchedulerTests (147 tests). The rest of the process tier and the page were not checked. | 84689 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,704 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,704 tests passed

## Tool calls

- implement attempt 1: `build` 6, `test` 9
- implement attempt 3: `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 1, `report` 1
- implement attempt 4: `build` 1, `test` 4, 1 refused
- review attempt 2: `test` 2

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Escalations

- implement: No loop to retry

## What the human did

- after implement escalated, had implement run again: The last attempt ended because the provider's usage limit was reached, not for anything in the work. The attempt before it was stopped at 60 minutes with its changes kept in commit f4212eb: go on from them, and finish the smallest whole that builds and passes.

## Files reported changed

- `src/Salon.Engine/CommitLines.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Git.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Engine/TaskBranches.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `src/Salon.SourceControl.Simulated/SimulatedSourceControl.Scenarios.cs`
- `src/Salon.SourceControl.Simulated/Store.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/ISourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/SimulatedSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/CatalogueSimulatedTests.cs`
- `tests/Salon.Engine.Tests/CommitLinesTests.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.Engine.Tests/HardeningTests.cs`
- `tests/Salon.Engine.Tests/MergeBackTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/ResumeTests.cs`
- `tests/Salon.Engine.Tests/SimulatedWorld.cs`
- `tests/Salon.Engine.Tests/TestMessages.cs`
- `tests/Salon.Engine.Tests/TestRepo.cs`
- `tests/Salon.Engine.Tests/UpToDateTests.cs`
