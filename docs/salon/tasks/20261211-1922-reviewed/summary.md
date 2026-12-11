---
task: 20261211-1922-reviewed
address: SAL-TK-316
workflow: reviewed
steps: SAL-PL-21w
stopped: reviewed
started: 2026-12-11T08:22:58Z
ended: 2026-12-11T08:34:17Z
branch: sal/tk-316
base: dcc6a6868ce6aa97f5f1fb59545192a808ef4198
tokens: 361091
by-model: claude-opus-5-5=88360, claude-sonnet-5-5=184371
budget: 0
---

# Task 20261211-1922-reviewed

## Task

> Build step SAL-PL-21w of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`: bring `docs/salon/plans/test_tiers_plan.md` into line with the code. Change only that file. Read the step's line and "The author's choices" (the bullets on "Says why" and on section D) first.
>
> The changes:
> 1. The part "Tiers" states the rule on the comment above a `process` mark.
> 2. D1 and D2 each gain a note of what SAL-PL-21k and SAL-PL-21m moved to the simulation and the first tier, and what stayed on real git.
> 3. D3 is rewritten to say that the reason for each class that stays is that comment, held by `TestTierTests`.
> 4. D5 is rewritten to say that the scan requires the comment and does not refuse `TestRepo`.
> 5. D4 stays as written.
> 6. The status lines at the top of the file and under section D say what is now so.
>
> Tick no box in `test_tiers_plan.md`: that plan ticks a step only once a reader who did not build it has checked it. Do not correct other parts of that file, even where you see they are out of date; mention them in your last message instead.
>
> Where to look: the scan is `tests/Salon.Core.Tests/TestTierTests.cs` (see `A_process_class_or_test_on_TestRepo_says_why_above_its_mark`; read from it exactly what it holds and what it excepts, such as `tests/Salon.Core.Tests/SourceControl`, and do not claim more). The reports of the tasks that did SAL-PL-21k, SAL-PL-21m, SAL-PL-21u and SAL-PL-21v are under `docs/salon/tasks/*/summary.md` (search for the step addresses). Treat them as leads: the reviewer holds each changed sentence against the files under `tests/` as they are now, so check each sentence there. SAL-PL-21r (merging duplicate tests) may run beside you and change test files, so prefer statements that stay true to counts and long lists of names.
>
> No test changes, so there is nothing to run beyond the task's own check.
>
> The step's line, as the user approved it: **Bring the tiers plan into line.** `docs/salon/plans/test_tiers_plan.md` is changed to match the code: the part "Tiers" states the rule on the comment above a `process` mark; D1 and D2 gain a note of what SAL-PL-21k and SAL-PL-21m moved and what stayed; D3 is rewritten to say that the reason for each class that stays is that comment, held by `TestTierTests`; D5 is rewritten to say that the scan requires the comment and does not refuse `TestRepo`; D4 stays as written; and the status lines at the top and under section D say what is now so. No box of `test_tiers_plan.md` is ticked. A reviewer holds each changed sentence against the files under `tests/`.
>
> This is step SAL-PL-21w of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've brought `docs/salon/plans/test_tiers_plan.md` into line with the tests and ticked SAL-PL-21w. It's the only file I edited. I ran no build or tests, since only a document changed.  - **Tiers:** states that a `process` class or test using `TestRepo` needs a comment directly above its mark. It says `TestTierTests` checks that a comment is there, not what it says, and that `tests/Salon.Core.Tests/SourceControl` is excepted. - **D1 and D2:** each has a note on what moved to the simulation and what stayed on real git. I described these by kind and named few classes, so SAL-PL-21r's merging is less likely to make them wrong. - **D3 and D5:** rewritten around that comment. D4 is unchanged. - **Status lines:** I updated the top of the file and replaced the old file-by-file status under section D. No box in that file is ticked.  I checked the new statements by searching and reading the files under `tests/` and `src/`.  **Out of date elsewhere in that file, left as it was:** - The tier table, the three commands under "Tiers" and E1's quoted check don't mention the `flaky` tier, which `docs/salon/salon.json` now excludes. - A5 and E2 quote commands and line numbers from `CLAUDE.md`. Those commands are now mostly in `AGENTS.md`, which `CLAUDE.md` includes. - C3 and the 2026-11-30 notes name `SimulatedTestRepoDriverTests` and `SimulatedTestRepoTests`, and I found no file for either. | 147175 | 5baf2a0c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/plans/test_tiers_plan.md, the new status paragraph under section D: "A `process` test still on real git uses `TestRepo`, with its reason in a comment beside it." This is not true of the files under tests/. `InstallSourceTests` (tests/Salon.Host.Tests/InstallSourceTests.cs:46) and the class marked at tests/Salon.Host.Tests/InstallTests.cs:476 are `process` classes that start git themselves through `Commands.Run("git", …)`. Neither uses `TestRepo`, and neither has a comment above its mark. The contract suite in tests/Salon.Core.Tests/SourceControl also starts git through `GitSourceControlFixture`, not `TestRepo`. `TestTierTests.A_process_class_or_test_on_TestRepo_says_why_above_its_mark` only holds the converse, and the brief said to claim no more than the scan holds. A suggested fix: "A `process` class or test that still uses `TestRepo` says why in a comment above its mark (see \"Tiers\")." Also say "above its mark" rather than "beside it", because the scan reads only the line directly above the mark. - Checked and correct against the code: the new bullet under "Tiers". It matches `CommentAbove` (the line directly above the mark must start with `//`), the comment's wording is not read, and `Salon.Core.Tests/SourceControl/` is excepted. D3 and D5 are rewritten as asked. D4 is unchanged. The top status paragraph ticks no D box. The classes named in the D1 note exist and carry their comments: `EndToEndOnGitTests`, `HardeningGitTests`, `CatalogueMarkTests`, `RepositoryListTests`, `GitSourceControlTests` and `SimulatedVersusGitTests`. The D2 note matches the comments in MachineTests.cs:388/434, PageTimingTests.cs:16 and ServeTests.cs:112. - Holding the plan tick to the code: the tick of SAL-PL-21w in SAL-PL-21 is right only once the sentence above is corrected. Until then the step is not built whole: it asks that each changed sentence hold against tests/. | 85240 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the sentence the review failed in `docs/salon/plans/test_tiers_plan.md`. The status paragraph under section D now reads: "A `process` class or test that still uses `TestRepo` says why in a comment above its mark (see "Tiers")." That is what `TestTierTests` holds, with `tests/Salon.Core.Tests/SourceControl` excepted as "Tiers" says.  I also narrowed D3 from "stays on real git" to "stays on `TestRepo`". The old wording claimed the same too much, because the scan only requires the comment on `TestRepo` users.  SAL-PL-21w was already ticked in SAL-PL-21, so `plan_step` refused a second tick. No box in `test_tiers_plan.md` is ticked. I changed only text, so I ran no build or tests.  Two things I noticed and did not change, as they are outside this step: - **Uncommented `process` classes:** the review found that `InstallSourceTests` and the class marked at `tests/Salon.Host.Tests/InstallTests.cs:476` start `git` themselves and have no comment above their mark. The scan does not require one. - **Out-of-date parts of the tiers plan:** "Tiers" and some older notes in sections A to C no longer match the code. For example, the tier table and commands leave out `flaky`, and the notes still refer to `CLAUDE.md`. | 37196 | 08b233fe |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - I checked each changed sentence of docs/salon/plans/test_tiers_plan.md against tests/ as they are now. All of them hold, and I found nothing that fails the change. - Tiers (the new bullet): TestTierTests.A_process_class_or_test_on_TestRepo_says_why_above_its_mark fails a class or test that is marked process, uses TestRepo and has no comment above the mark. CommentAbove checks only the line directly above the mark and only that it starts with `//`, so the bullet's 'directly above' and 'does not read what the comment says' are right. The bullet also names the one exception the code makes, Salon.Core.Tests/SourceControl/, and claims nothing more. - D1 note: these classes are still on TestRepo with a process mark, and each falls into one of the note's groups: EndToEndOnGitTests, GitSourceControlTests, SimulatedVersusGitTests, HardeningGitTests/MergeSafetyGitTests/ReviewFixGitTests (git's own behaviour), the four PromptAndScratchTests tests (bytes that are not text, links), the two ReadingTests junction tests, AddressEngineTests/RetryAfterTests/SummaryAndCliTests (start salon), CheckQueueGitTests/ToolQueueGitTests/ToolsGitTests (real command or timeout), CatalogueMarkTests and RepositoryListTests. The Desk*, FrictionList and PlanAddressing tests are on SimulatedTestRepo, so they did move. - D2 note: the feed tests (FeedTests, DeskNotesFeedTests, DeskWakeTests, DeskGateWakeTests) are on SimulatedTestRepo. The host classes still on TestRepo with a process mark have comments that match the note's groups: the built server or commands that take no other source control, a started `salon`, what git itself does (FolderTaskFeedGitTests, MachineTests), and PageTimingTests. - D3 and D5: the rewritten text matches the code. A3's Starters list does not contain TestRepo, so the scan does not refuse it; it only requires the comment. D4 is unchanged, and no box in test_tiers_plan.md is ticked. Ticking [[w]] in SAL-PL-21 is right, because the whole step is built. - One thing for a later reader, which does not fail this step: the status line says SAL-PL-21 'has done the work of D1'. D1 still says a test of git's own behaviour is moved to the contract suite or beside the git implementation, but such tests (HardeningGitTests) stayed in Salon.Engine.Tests as process classes. The new D1 note does say this, and it matches SAL-PL-21's 'The author's choices', so a reader is not misled. I did not check the rest of test_tiers_plan.md for parts that are out of date. | 91480 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,924 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,924 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1
- implement attempt 2: none carried out, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step w is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 37196 weighted tokens
- review finding: review attempt 2: passed with findings: "- I checked each changed sentence of docs/salon/plans/test_tiers_plan.md against tests/ as they are now. All of them hold, and I found nothing that fails the change. - Tiers (the new bullet): TestTierTests.A_process_class_or_test_on_TestRepo_says_why_above_its_mark fails a class or test that is marked process, uses TestRepo and has no comment above the mark. CommentAbove checks only the line directly above the mark and only that it starts with `//`, so the bullet's 'directly above' and 'does not read what the comment says' are right. The bullet also names the one exception the code makes, Salon.Core.Tests/SourceControl/, and claims nothing more. - D1 note: these classes are still on TestRepo with a process mark, and each falls into one of the note's groups: EndToEndOnGitTests, GitSourceControlTests, SimulatedVersusGitTests, HardeningGitTests/MergeSafetyGitTests/ReviewFixGitTests (git's own behaviour), the four PromptAndScratchTests tests (bytes that are not text, links), the two ReadingTests junction tests, AddressEngineTests/RetryAfterTests/SummaryAndCliTests (start salon), CheckQueueGitTests/ToolQueueGitTests/ToolsGitTests (real command or timeout), CatalogueMarkTests and RepositoryListTests. The Desk*, FrictionList and PlanAddressing tests are on SimulatedTestRepo, so they did move. - D2 note: the feed tests (FeedTests, DeskNotesFeedTests, DeskWakeTests, DeskGateWakeTests) are on SimulatedTestRepo. The host classes still on TestRepo with a process mark have comments that match the note's groups: the built server or commands that take no other source control, a started `salon`, what git itself does (FolderTaskFeedGitTests, MachineTests), and PageTimingTests. - D3 and D5: the rewritten text matches the code. A3's Starters list does not contain TestRepo, so the scan does not refuse it; it only requires the comment. D4 is unchanged, and no box in test_tiers_plan.md is ticked. Ticking [[w]] in SAL-PL-21 is right, because the whole step is built. - One thing for a later reader, which does not fail this step: the status line says SAL-PL-21 'has done the work of D1'. D1 still says a test of git's own behaviour is moved to the contract suite or beside the git implementation, but such tests (HardeningGitTests) stayed in Salon.Engine.Tests as process classes. The new D1 note does say this, and it matches SAL-PL-21's 'The author's choices', so a reader is not misled. I did not check the rest of test_tiers_plan.md for parts that are out of date."

## Files reported changed

- `docs/salon/plans/test_tiers_plan.md`
