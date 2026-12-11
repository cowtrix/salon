---
task: 20261212-0227-reviewed
address: SAL-TK-340
workflow: reviewed
steps: SAL-PL-28d
stopped: reviewed
started: 2026-12-11T15:28:04Z
ended: 2026-12-11T15:41:00Z
branch: sal/tk-340
base: 764ba8e9dddbf5893d5a52b026991cf5fc2fa08e
tokens: 197090
by-model: claude-opus-5-5=28285, claude-sonnet-5-5=140520
budget: 0
---

# Task 20261212-0227-reviewed

## Task

> This is step d of plan SAL-PL-28 (`docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`): a later review is given what changed since the last one. Steps a to c are merged.
>
> What is there now:
> - `Driver.RunOnProviderAsync` (`src/Salon.Engine/Driver.cs`) writes `change.diff` for a Verify step into the step's scratch folder with `Repo.WriteDiff(State.BaseCommit, head, ...)` and cuts it with `CutTo(..., PromptBuilder.DiffLimit)`.
> - `TaskState.AttemptHistory` keeps each finished attempt as `FinishedAttempt`, whose `BaseCommit` is the head when the attempt began.
> - `PromptBuilder.EarlierReviews` (`src/Salon.Core/PromptBuilder.cs`) shows the earlier reviews. An attempt is a review only where `NoAccount` is null and `Asking` is false.
>
> Wanted, on a Verify step's second or later review (there is an earlier review by that rule):
> - Beside `change.diff`, a second file with the change from the commit the last review began at to the commit now reviewed, cut at the same limit. The "last review" is the last attempt that gave a review, not merely the last finished attempt. Where the log holds no commit for it, there is no second file and the prompt names none.
> - The prompt names the second file, and says so where nothing changed.
> - The prompt says so where the file also holds what was merged in from the branch the task started from. `BroughtUpToDate` and `ConflictBegun` move `State.BaseCommit`, so a task base that is not an ancestor of the last review's commit is one sign of such a merge. Check that this holds for both.
> - Words from a template in `src/Salon.Core/Texts/` tell the reviewer to check first whether each finding of the last review is mended, to report each one that is not mended among its findings, and to read the whole change once before the reviewer passes the work. They must agree with the words of `earlier-reviews`: the work is judged as it is now.
> - The rule holds for every Verify step. A first review gets no second file and none of these words.
>
> `src/Salon.Eval/PreparedProbe.cs` also calls `PromptBuilder.Build` and must go on working. Check that the reviewer's agent may read the second file as it may `change.diff`.
>
> Tests find the second file's name and the words in the prompt, and check with the simulated source control (`tests/Salon.Engine.Tests`, `SimulatedTestRepo`) that the file holds only the change since the last review. Cover too the cases where nothing changed and where the base was merged in.
>
> `docs/salon/manual/workflows.md` and `docs/salon/design.md` (under "A step's prompt") say what a later review is given.
>
> Done when the project builds, the tests pass and both documents say it.
>
> The step's line, as the user approved it: **A reviewer is given what changed since.** On a Verify step's second or later review, `src/Salon.Engine/Driver.cs` writes beside `change.diff` a second file with the change from the commit the last review began at to the commit now reviewed, cut at the same limit as `change.diff`. `src/Salon.Core/PromptBuilder.cs` names the second file, and says so where nothing changed, or where the file also holds what was merged in from the branch the task started from. Words in a template of `src/Salon.Core/Texts/` tell the reviewer to check first whether each finding of the last review is mended, to report each one that is not mended among its findings, and to read the whole change once before the reviewer passes the work. The rule holds for every Verify step. Tests find the second file's name and the words in the prompt, and check with the simulated source control that the file holds only the change since the last review. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what a later review is given.
>
> This is step SAL-PL-28d of the plan in docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step d is built and ticked. On a Verify step's second or later review, salon now writes `since-last-review.diff` beside `change.diff`, and the prompt names it.  **What changed** - `Driver.cs` writes the file from the commit the last review began at to the commit now reviewed, cut at the same limit as `change.diff`. If the log holds no such commit, there is no file and the prompt names none. - `TaskState.ReviewsBy` now holds the one rule for what counts as a review. The earlier-reviews list and the new file both use it. - `PromptBuilder` names the file, and says where nothing changed or where it also holds merged-in work. If both apply, it says only that nothing changed. - A new template, `Texts/later-review.md`, follows the earlier reviews. It tells the reviewer to check the last review's findings first, report the ones not mended, and read the whole change once before passing. "Not mended" means what the finding says is wrong still holds of the work as it is now, so it agrees with `earlier-reviews`. - `workflows.md` and `design.md` describe what a later review is given.  **The two merge cases:** the "base is not an ancestor of the last review's commit" sign holds for both. There is a test for bringing a task up to date, and an added assertion in the existing conflict test.  **Tests:** the new tests are in `ChangeSinceReviewTests.cs` and use the simulated source control. They and the other tests I selected pass; I did not run the whole suite.  **Not verified** - **Reading the file:** the Claude Code adapter grants the whole scratch folder (`--add-dir`), so the agent should read the new file just as it reads `change.diff`. I checked this in the code, not with a real agent. - **No stored commit:** no test covers a log with no commit for the last review.  `PreparedProbe.cs` needed no change, since the new `Build` parameter is optional. | 140520 | a27f0f38 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The second file is written only where it should be. `Driver.RunOnProviderAsync` (src/Salon.Engine/Driver.cs:2468) writes `since-last-review.diff` only when the last attempt that gave a review (`TaskState.ReviewsBy`, the same rule `EarlierReviews` now uses) holds a commit. It runs the diff from that commit to the head and cuts it at `DiffLimit`. Where the log holds no commit, there is no file and the prompt names none. - It counts from the last attempt that gave a review, not merely the last finished one. `The_change_is_counted_from_the_last_attempt_that_gave_a_review` puts a silent attempt in between, so the test would fail if the code used the last finished attempt. - The emptiness check works for both kinds of repository. It reads the file's size before the cut. Git's `diff --output` writes an empty file when nothing changed, and the simulated repository does the same. - The merge check holds for both cases. `MergedIn` is true where `State.BaseCommit` is not an ancestor of the last review's commit. `BroughtUpToDate` and `ConflictBegun` both set `BaseCommit` (TaskState.cs:396, 400). The new test covers bringing a task up to date, and the line added to PlanConflictTests covers a conflict's merge. - The new template `later-review.md` is shown only where there are earlier reviews, so a first review gets no file and none of the words (the first test asserts this). It agrees with `earlier-reviews`: a finding is not mended only where it still holds of the work as it is now. - The reviewer's agent may read the second file. It is in the step's scratch folder, beside `change.diff`, and the agent may already read that folder. - `PromptBuilder.Build` takes the new `since` parameter as an optional last argument, so `PreparedProbe` still builds unchanged. - The tests are run through the simulated source control and the real driver. They check that the file holds only the change since the last review, the case where nothing changed and the case where the base was merged in. - Both documents now say what a later review is given: `docs/salon/manual/workflows.md` and `docs/salon/design.md` (under "A step's prompt"). The plan ticks step d, which this change builds in full. - Not verified: the change was not run against real git; no process-tier test was needed, since the change starts no new process. I did not re-run the tests myself; the build passed and all 7,881 first-tier tests passed in the `check` step. | 56570 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,881 tests passed

## Tool calls

- implement attempt 1: `test` 2, `report` 1, `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The second file is written only where it should be. `Driver.RunOnProviderAsync` (src/Salon.Engine/Driver.cs:2468) writes `since-last-review.diff` only when the last attempt that gave a review (`TaskState.ReviewsBy`, the same rule `EarlierReviews` now uses) holds a commit. It runs the diff from that commit to the head and cuts it at `DiffLimit`. Where the log holds no commit, there is no file and the prompt names none. - It counts from the last attempt that gave a review, not merely the last finished one. `The_change_is_counted_from_the_last_attempt_that_gave_a_review` puts a silent attempt in between, so the test would fail if the code used the last finished attempt. - The emptiness check works for both kinds of repository. It reads the file's size before the cut. Git's `diff --output` writes an empty file when nothing changed, and the simulated repository does the same. - The merge check holds for both cases. `MergedIn` is true where `State.BaseCommit` is not an ancestor of the last review's commit. `BroughtUpToDate` and `ConflictBegun` both set `BaseCommit` (TaskState.cs:396, 400). The new test covers bringing a task up to date, and the line added to PlanConflictTests covers a conflict's merge. - The new template `later-review.md` is shown only where there are earlier reviews, so a first review gets no file and none of the words (the first test asserts this). It agrees with `earlier-reviews`: a finding is not mended only where it still holds of the work as it is now. - The reviewer's agent may read the second file. It is in the step's scratch folder, beside `change.diff`, and the agent may already read that folder. - `PromptBuilder.Build` takes the new `since` parameter as an optional last argument, so `PreparedProbe` still builds unchanged. - The tests are run through the simulated source control and the real driver. They check that the file holds only the change since the last review, the case where nothing changed and the case where the base was merged in. - Both documents now say what a later review is given: `docs/salon/manual/workflows.md` and `docs/salon/design.md` (under "A step's prompt"). The plan ticks step d, which this change builds in full. - Not verified: the change was not run against real git; no process-tier test was needed, since the change starts no new process. I did not re-run the tests myself; the build passed and all 7,881 first-tier tests passed in the `check` step."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/later-review.md`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Engine.Tests/ChangeSinceReviewTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
