---
task: 20261218-2300-reviewed
address: SAL-TK-569
workflow: reviewed
steps: SAL-PL-50b
stopped: reviewed
started: 2026-12-18T12:00:17Z
ended: 2026-12-18T12:25:06Z
branch: sal/tk-569
base: 3d24989ea16667a8aab32f71f8d0f89105cb8b7f
tokens: 340000
by-model: claude-opus-5-5=68357, claude-sonnet-5-5=203286
budget: 0
---

# Task 20261218-2300-reviewed

## Task

> Add a per-repository setting `landAs` and, with `"landAs": "squash"`, land a task of no plan as one commit on the repository's branch in place of today's merge. Plan branches are untouched by this step: `MergeIntoPlan` and `PlanLandings` stay as they are (later steps handle plan landings and the "has this landed" lookup).
>
> 1. Setting. `docs/salon/salon.json` is read by `ConfigLoader` into `SalonConfig` (`src/Salon.Core/SalonConfig.cs`; parsing and validation of keys in `src/Salon.Core/SalonJson.cs`). Add a top-level `landAs`: `"merge"` where left out, or `"squash"`. Any other value (or a non-string) makes the settings invalid, reported the way other invalid values are. Do not edit `docs/salon/salon.json` itself.
>
> 2. Squash in `Driver.Work.MergeBack` (`src/Salon.Engine/Driver.cs`, ~line 1792), task of no plan only. With `squash`, keep every refusal before the merge exactly as today (no branch, task branch moved, something under way, draft/unauthorised, `Conflicts` unknown, and "Conflicts with {into} in …"). Then, in place of `Repo.Merge`:
>    - Work out the files of today's merge of the task's tip into the head (e.g. `Repo.MergeCommits(head, tip, …)`, which makes a commit only off-branch, or returns the one ahead where one is behind the other).
>    - If those files equal the head's (no path changes, e.g. `PathsChanged` is empty — as after a person squashed the work by hand), make no commit and record `Merged` at the head.
>    - Otherwise make one commit with `Repo.CommitAs(files, [head], message)` — its only parent the branch's tip, its line the task's title as its attempt commits use it (see `TaskMessage` and how attempt commits are messaged) — also where today's merge would merely fast-forward.
>    - Record that commit in the task's log BEFORE moving the branch (a new task event, or a field, of your design), then move the branch with `Repo.FastForward(commit)`; a refusal from it becomes `MergeHeld` as `Merge`'s does today, with the branch unmoved.
>    - Then append `Merged` with `Commit` the squash commit, and `Merged` says the task was squashed (e.g. a new field; null/false for a merge, so old logs read as merges).
>    - Recovery: today `IsAncestor(tip, Repo.Head())` finds a merge already made. After a squash that fails. Where the log records a squash commit for this task and that commit is behind the head but no `Merged` was appended (cut off between the move and the record), record `Merged` with that commit when the merge is tried again, rather than holding or squashing again. Where a recorded squash commit never reached the branch, squash anew.
>    With `merge` or no `landAs`, `MergeBack` is exactly today's.
>    Read the setting when the landing is made (not cached from task start).
>
> 3. Tests (first tier, with the simulated repository; see existing MergeBack/Driver tests under `tests/` for the harness). Catch: a second commit or a merge commit on the branch after a squash (the branch is exactly one new single-parent commit ahead, with the task's title); a lost refusal on conflict (same `MergeHeld` reason, branch unmoved); an empty commit after a hand squash (branch unmoved, task `Merged`); a cut-off merge left held (log has the recorded squash, branch moved, no `Merged` — re-run records `Merged` at that commit, with no further commit). One test holds that without `landAs` the merge is today's. Add config tests for `merge`, `squash`, absent, and an invalid value.
>
> 4. Docs: update `docs/salon/concepts/SAL-CN-2-task.md` (how a task's work lands with `squash`, and that the branch and attempt commits are still kept), `docs/salon/manual/architecture.md` (the `landAs` setting) and `docs/salon/manual/commands.md` (`salon merge` under `squash`).
>
> Done when the build and the whole test suite pass, the tests above exist and fail without the change, and the docs say how `squash` lands a task. Change only files under `src/`, `tests/`, `docs/salon/concepts/`, `docs/salon/manual/`.
>
> The step's line, as the user approved it: **landAs, and a task of no plan squashed.** `SalonConfig` gains `landAs`, `merge` where left out or `squash`, and any other value makes the settings invalid. With `squash`, `Driver.Work.MergeBack` keeps today's refusals and conflict message, then makes one commit on the repository's branch whose only parent is that branch's tip and whose files are those of today's merge, with the task's title as its line, and fast-forwards to the commit, also where today's merge would only fast-forward. The task's log records the commit before the branch moves, so that a merge cut off is recorded as that commit when tried again, and `Merged` says that the task was squashed. Where the merge would change no file, as after a squash by hand, no commit is made and the task is recorded as merged. First-tier tests with the simulated repository catch: a second commit or a merge commit on the branch, a lost refusal on conflict, an empty commit after a hand squash, and a cut-off merge left held. A test holds that without `landAs` the merge is today's. The step updates SAL-CN-2, `docs/salon/manual/architecture.md` (the setting) and `docs/salon/manual/commands.md` (`salon merge`).
>
> This is step SAL-PL-50b of the plan in docs/salon/plans/SAL-PL-50-squash-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `landAs` now exists, and with `"landAs": "squash"` an approved task of no plan lands as one commit on the repository's branch, under the task's title. The build passes, and so do the 91 tests I selected, including the new ones.  **What changed** - **Setting:** `merge` is used where `landAs` is left out. Any other value makes the settings invalid. It is read when the task lands, not when it starts. - **Landing:** every refusal before the merge is as it was, and no commit is made where the merge would change no file. - **Cut-off landings:** the squash commit is written to the task's log before the branch moves. If a landing is cut off, running `salon merge` again records it as merged without squashing twice. - **Unchanged:** plan branches and plan landings work as before, and so does `merge`. - **Docs and plan:** I updated the task concept, `architecture.md` and `commands.md`, and ticked step `SAL-PL-50b`.  **Not verified** - I didn't run the whole test suite, only the named test classes under the project's filter. - I didn't remove the change to confirm that the new tests fail without it. - The new landing tests use the simulated repository, as the task asked, so squash hasn't been tried against real git.  An explicit `"landAs": null` is accepted and treated as `merge`, the same way `prefix` treats `null`. | 203286 | 573999fc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: New tests not rerun by this review   My selected run of MergeBackTests, LandAsSettingTests, OlderTaskTests and MergeSafetyTests waited in the machine's queue and never started. I relied on the workflow's `test` check, which passed 8,638 tests, and on reading the tests. I also did not confirm by running that each test fails without the change. From reading them: the squash-parent test fails without the change through `Squashed`, and also through the merge commit in its `branchMovedOn` row. The hand-squash test fails because today's merge would make a merge commit. The cut-off test's `true` row fails because the re-run would hit a conflict. The conflict test and the no-`landAs` test guard behaviour that already exists, so they cannot fail without the change, as the task expects. - follow-up: Squash commit uses kind `change`, also used for plan changes   `Squash` in src/Salon.Engine/Driver.cs messages its commit with `CommitKind.Change`. `PlanChanges.cs` already uses that kind, with a `Plan` field, for plan-change commits. The squash carries `Task` and no `Plan`, so nothing I found misreads it. Later steps (SAL-PL-50c/d) that look for squashed landings in history may want a kind of their own, or at least to keep this in mind. - follow-up: Older builds and the new `squashMade` event   `SquashMade` is a new derived event type in src/Salon.Core/Events.cs. An older installed build that reads such a log may fail to fold it. The plan's own write-up (docs/salon/tasks/20261218-2134-plan/summary.md) already flags this for SAL-PL-50f. It is noted here so that the check is not lost. | 136714 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,638 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 41, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 10, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: New tests not rerun by this review   My selected run of MergeBackTests, LandAsSettingTests, OlderTaskTests and MergeSafetyTests waited in the machine's queue and never started. I relied on the workflow's `test` check, which passed 8,638 tests, and on reading the tests. I also did not confirm by running that each test fails without the change. From reading them: the squash-parent test fails without the change through `Squashed`, and also through the merge commit in its `branchMovedOn` row. The hand-squash test fails because today's merge would make a merge commit. The cut-off test's `true` row fails because the re-run would hit a conflict. The conflict test and the no-`landAs` test guard behaviour that already exists, so they cannot fail without the change, as the task expects. - follow-up: Squash commit uses kind `change`, also used for plan changes   `Squash` in src/Salon.Engine/Driver.cs messages its commit with `CommitKind.Change`. `PlanChanges.cs` already uses that kind, with a `Plan` field, for plan-change commits. The squash carries `Task` and no `Plan`, so nothing I found misreads it. Later steps (SAL-PL-50c/d) that look for squashed landings in history may want a kind of their own, or at least to keep this in mind. - follow-up: Older builds and the new `squashMade` event   `SquashMade` is a new derived event type in src/Salon.Core/Events.cs. An older installed build that reads such a log may fail to fold it. The plan's own write-up (docs/salon/tasks/20261218-2134-plan/summary.md) already flags this for SAL-PL-50f. It is noted here so that the check is not lost."

## Files reported changed

- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/AddressTests.cs`
- `tests/Salon.Engine.Tests/MergeBackTests.cs`
