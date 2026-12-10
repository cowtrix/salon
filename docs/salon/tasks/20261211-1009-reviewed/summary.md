---
task: 20261211-1009-reviewed
address: SAL-TK-301
workflow: reviewed
stopped: gate
started: 2026-12-10T23:09:53Z
ended: 2026-12-10T23:23:35Z
branch: sal/tk-301
base: 17b11d3da9b9df63a2bbfe3725b7d00dda546569
tokens: 159539
by-model: claude-opus-5-5=34376, claude-sonnet-5-5=90787
budget: 0
---

# Task 20261211-1009-reviewed

## Task

> Failed tests are not run again alone when a file that cannot affect them shares their name.
>
> `CheckReruns.RunAsync` (`src/Salon.Engine/CheckReruns.cs`) runs a check's few failed tests again alone, unless `CheckFaults.TestsToRunAgain` (`src/Salon.Core/CheckFaults.cs`) finds that a failed test's class is named for a changed file: `Catalogue` for `CatalogueTests`. On SAL-PL-26's landing check at 7aa30521, four `process` tests failed under load: `CatalogueTests`, `CheckQueueTests`, `UsageHostTests` and `FolderTaskFeedTests`. None was run again, because `docs/salon/catalogue.json` had changed. That file changes with every task's address, and every check's `ignores` in `docs/salon/salon.json` lists it. The plan's landing then waited on a recheck by hand.
>
> `CheckReruns.Changed` also counts every file changed since the plan's base. That includes what the plan's branch took in from the branch it lands in. On SAL-PL-26, 59 files were counted, and the plan itself changed 19 of them.
>
> Wanted:
> - A changed file that the check's `ignores` matches names no test: it does not keep a failed test from being run again alone.
> - For a plan's branch, the files counted are those the branch changed against the branch it lands in, not what it took in from that branch. Where that cannot be told, nothing is run again alone, as now.
> - Tests in the first tier, on the simulated repository: a failed `CatalogueTests` test is run again alone where only `docs/salon/catalogue.json` changed and `ignores` lists it, and is not where `src/Salon.Engine/Catalogue.cs` changed; a plan's branch that took in a change to `Catalogue.cs` from the branch it lands in still has `CatalogueTests` run again alone.
> - The concept or manual page that describes running a check's failed tests again says what counts as changed. Find it; if none does, say so in your last message.
>
> Not wanted:
> - No change to how many tests may be run again (`MostTestsRunAgain`), to there being at most two runs, or to which faults lead to a whole second run.
> - No change to any test of the `process` tier. SAL-TK-293 mends those separately.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both fixes are in. The `CheckRerunTests`, `CheckFaultsTests`, `PlanBranchTests` and `PlanCarryTests` runs passed (57 tests). I did not run the rest of the suite or the `process` tier.  **What changed** - **Ignored files:** `CheckFaults.TestsToRunAgain` now skips changed files that the check's `ignores` matches. This applies to task checks as well as plan branches. - **Plan branches:** `CheckReruns.Changed` now merges the checked commit with the branch the plan lands in, and counts only what differs from that branch. It no longer looks at the last landing or the plan's base. - **Tests:** I added them to `tests/Salon.Engine.Tests/CheckRerunTests.cs`, on the simulated repository. They cover the ignored catalogue file, a change to `Catalogue.cs`, and a plan branch that took in `Catalogue.cs`.  **One limit to check** If the branch the plan lands in has moved on and now conflicts with the plan's branch, the changed files count as unknown, so nothing is run again alone. Counting them anyway would need a new merge-base operation on `IRepository`. I reused the existing `MergeCommits`, which `PlanHolds` already uses the same way. Like there, it can leave an unreferenced merge commit in the repository.  **Documentation** No concept or manual page describes running a check's failed tests again, and `docs/salon/design.md` doesn't say what counts as changed either. I can't write there from this step. If you want it written down, this wording would do:  > A check's few failed tests are run again alone unless one's class is named for a changed file. A file the check ignores is not counted. On a plan's branch, the changed files are those that differ from the branch it lands in, not what it took in from there. Where that cannot be told, nothing is run again alone. | 90787 | 921c68a1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Ignored files: correct. `CheckFaults.TestsToRunAgain` (src/Salon.Core/CheckFaults.cs:102-103) now drops a changed file that the check's `ignores` matches (`config.CheckIgnores`, `Globs.MatchesAny`) before it takes the stems. So `docs/salon/catalogue.json` no longer stops `CatalogueTests` from being run again alone, and `src/Salon.Engine/Catalogue.cs` still does. - Plan branch: correct. `CheckReruns.Changed` (src/Salon.Engine/CheckReruns.cs:89-107) merges the commit checked with the tip of the branch the plan lands in, then lists the paths that differ from that tip. What the branch took in, and what that branch changed after the last take-in, are not counted. What the plan itself changed is, including a file both branches changed. Where the merge would conflict, or `Into` is missing, or the repository fails, it returns null and nothing is run again alone, as before. On a landing check the commit already contains that tip, so `MergeCommits` returns the commit unchanged and the diff is the plan's own work. - Minor, not blocking: with the git adapter, each call where the two branches have diverged writes a dangling merge commit (`commit-tree`). No branch is moved, and it happens only after a failed check that had no fault. - Tests: the new tests in tests/Salon.Engine.Tests/CheckRerunTests.cs cover each case the task asked for, in the first tier. One test, with a row each for `catalogue.json` and `Catalogue.cs`, goes through `RunAsync` with a list of changed files given directly. The other builds a plan branch on the simulated repository that took in `Catalogue.cs`, checks that `Changed` leaves out both that file and a later change to the branch it lands in, and that `CatalogueTests` is then run again alone. `CheckRerunTests` and `CheckFaultsTests` passed when I ran them (19 + 23). No process-tier test, `MostTestsRunAgain`, the limit of two runs, or how faults are handled was changed. - Docs: nothing in docs/salon/manual/ or docs/salon/concepts/ describes running a check's failed tests again, and design.md mentions it only in passing (around lines 1630 and 1254). So no page needed the change, and the diff rightly changes no document. I could not see whether the implement step said this in its last message, as the task asked. The user should know that no manual or concept page describes the rerun or what counts as changed. | 68752 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,808 tests passed

## Tool calls

- implement attempt 1: `test` 2
- review attempt 1: `test` 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Ignored files: correct. `CheckFaults.TestsToRunAgain` (src/Salon.Core/CheckFaults.cs:102-103) now drops a changed file that the check's `ignores` matches (`config.CheckIgnores`, `Globs.MatchesAny`) before it takes the stems. So `docs/salon/catalogue.json` no longer stops `CatalogueTests` from being run again alone, and `src/Salon.Engine/Catalogue.cs` still does. - Plan branch: correct. `CheckReruns.Changed` (src/Salon.Engine/CheckReruns.cs:89-107) merges the commit checked with the tip of the branch the plan lands in, then lists the paths that differ from that tip. What the branch took in, and what that branch changed after the last take-in, are not counted. What the plan itself changed is, including a file both branches changed. Where the merge would conflict, or `Into` is missing, or the repository fails, it returns null and nothing is run again alone, as before. On a landing check the commit already contains that tip, so `MergeCommits` returns the commit unchanged and the diff is the plan's own work. - Minor, not blocking: with the git adapter, each call where the two branches have diverged writes a dangling merge commit (`commit-tree`). No branch is moved, and it happens only after a failed check that had no fault. - Tests: the new tests in tests/Salon.Engine.Tests/CheckRerunTests.cs cover each case the task asked for, in the first tier. One test, with a row each for `catalogue.json` and `Catalogue.cs`, goes through `RunAsync` with a list of changed files given directly. The other builds a plan branch on the simulated repository that took in `Catalogue.cs`, checks that `Changed` leaves out both that file and a later change to the branch it lands in, and that `CatalogueTests` is then run again alone. `CheckRerunTests` and `CheckFaultsTests` passed when I ran them (19 + 23). No process-tier test, `MostTestsRunAgain`, the limit of two runs, or how faults are handled was changed. - Docs: nothing in docs/salon/manual/ or docs/salon/concepts/ describes running a check's failed tests again, and design.md mentions it only in passing (around lines 1630 and 1254). So no page needed the change, and the diff rightly changes no document. I could not see whether the implement step said this in its last message, as the task asked. The user should know that no manual or concept page describes the rerun or what counts as changed."

## Files reported changed

- `src/Salon.Core/CheckFaults.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
