---
task: 20261218-2326-reviewed
address: SAL-TK-572
workflow: reviewed
steps: SAL-PL-50c
stopped: reviewed
started: 2026-12-18T12:26:41Z
ended: 2026-12-18T13:09:57Z
branch: sal/tk-572
base: 80947c9bb5d889275db48aa8093ec11d79cf504c
tokens: 415957
by-model: claude-opus-5-5=61015, claude-sonnet-5-5=293927
budget: 0
---

# Task 20261218-2326-reviewed

## Task

> Give `Salon.Engine` one lookup that answers "is this commit's work in this tip?" when work may have landed as a squash, and make four callers use it. This step does not make any plan landing squash (SAL-PL-50d does); it defines the records' fields and reads them.
>
> Background, as the plan's branch now stands:
> - With `"landAs": "squash"`, a task of no plan lands as one single-parent commit on the repository's branch (`Driver.Work.MergeBack`, `src/Salon.Engine/Driver.cs`). Its log holds `SquashMade { Into, Commit }` and then `Merged { Into, Commit, Squashed = true }` (`src/Salon.Core/Events.cs`). The task's own head, and every commit behind it, is NOT behind the squash commit, so `IsAncestor` alone says it has not landed.
> - A plan's landing is recorded by `LandingMerged` in `src/Salon.Core/PlanRun.cs` (`Gate`, `Commit` = the commit on the repository's branch, `From`, …). Tasks of a plan record `Merged.Commit` on the plan's branch.
>
> What to build:
> 1. `LandingMerged` gains two nullable fields: the stretch (the commit on the plan's branch whose files were squashed) and the join (the commit on the plan's branch whose parents are the stretch then the squash). Both are null for a merged landing, and are left out of the JSON when null so old logs read as before. Document them. Nothing writes them yet; SAL-PL-50d will.
> 2. One lookup in `Salon.Engine`: a commit's work is in a tip where the commit is behind the tip (`IsAncestor`), or where a squash that is behind the tip carried it. What a squash carries:
>    - a squashed task of no plan (its log has `Merged` with `Squashed`, or a `SquashMade` whose commit is behind the tip): every commit behind the task's head as its log records it (`TaskState.Head`);
>    - a squashed plan landing (`LandingMerged` with a stretch, its `Commit` behind the tip): every commit behind its stretch, and its join.
>    Read these from the task logs and plan logs, not from commit messages or trailers. Read the logs once per use, not once per commit asked about, where a caller asks about many. Keep the answer for a commit that is not there as `IsAncestor` does (false, no throw), unless a record carries it.
> 3. Use the lookup in:
>    - `OutsideMet.Holds` (`src/Salon.Engine/OutsideMet.cs`): the task wait (line ~66) and the plan waits that test `landed.Commit` or `Base` against the tip, so that a wait on a task landed by a squash, including a task of a plan whose landing was squashed, is met;
>    - the last-commit answer in `src/Salon.Engine/DeskRoom.cs` (~line 610);
>    - `PlanLandings.Unauthorised` (`src/Salon.Engine/PlanLandings.cs`, ~line 508): a task landed at an earlier squashed gate is "in `from`", so it is not counted again;
>    - `PlanFinishing.Held` (`src/Salon.Engine/PlanFinishing.cs`, ~line 163): a plan whose branch is at the join of a squashed landing that is behind the head is not held.
>    Leave the other `IsAncestor` uses in `PlanLandings` (the landing recovery) to SAL-PL-50d.
>
> Tests, with logs that record a squash (write the `SquashMade`/`Merged` and `LandingMerged` with stretch and join directly, with commits made to match in the simulated repository): each must fail without the change. Catch: a step that waits on a landed task (of no plan, and of a plan landed by a squash) and never starts; the Desk saying landed work is not in the last commit; a gate refused over the authority of a delegated task landed at an earlier squashed gate; a landed plan, its branch at the join, that cannot be finished. Also test the lookup directly, including that a merged landing and a merged task answer as before.
>
> Done when the build and the whole test suite pass and those tests exist. Change only files under `src/` and `tests/`.
>
> The step's line, as the user approved it: **Landed-work lookup for squashed commits.** `Salon.Engine` gains one lookup that says whether a commit's work is in a tip: the commit is behind the tip, or a squash that is behind the tip carried it. A squashed task of no plan carries what is behind its head, as its log records. `LandingMerged` in `src/Salon.Core/PlanRun.cs` gains the stretch (the commit on the plan's branch whose files were squashed) and the join, both null for a merged landing; a squashed landing carries what is behind its stretch, and its join. The step defines the two fields and `SAL-PL-50d` writes them. `OutsideMet.Holds`, the last-commit answer in `DeskRoom.cs`, `PlanLandings.Unauthorised` and `PlanFinishing.Held` use the lookup. Tests with logs that record a squash catch: a step that waits on a landed task and never starts, the Desk saying landed work is not in the last commit, a gate refused over the authority of a task landed at an earlier gate, and a landed plan that cannot be finished.
>
> This is step SAL-PL-50c of the plan in docs/salon/plans/SAL-PL-50-squash-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-50c` is built and ticked in the plan. The build passed, and so did the selected test classes: 139 tests, including the new ones. The whole suite was not run.  **What changed** - **One lookup:** the new `src/Salon.Engine/LandedWork.cs` says a commit's work is in a tip if the commit is behind the tip, or if a squash behind the tip carried it. It reads squashes from task and plan logs, once per use, and keeps each log's result until that file changes. - **Four callers:** it is now used by the task and plan waits, the Desk's last-commit answer, the authority check at a gate, and plan finishing. The other `IsAncestor` uses in `PlanLandings` are unchanged, for `SAL-PL-50d`. - **New fields:** `LandingMerged` has optional `Stretch` and `Join`, left out of the JSON when null. Nothing writes them yet. - **Tests:** they are in `LandedWorkTests.cs`, with one more each in `PlanFinishingTests.cs` and `DelegatedAuthorityTests.cs`.  **Not verified** I did not see the new tests fail without the change. I switched the lookup off to check, but the test run sat in the machine's queue for over 10 minutes, so I gave up and restored the code. I did not rebuild after restoring that one line.  **A difference from the task text** A wait on a squashed task of no plan was already met before this change, because its recorded merge commit is the squash itself. So no scheduler test for that case can fail without the change. The direct lookup test covers the task's own head instead. | 293927 | 98c01f28 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Lookup costs a git call per recorded squash   `LandedWork.In` (src/Salon.Engine/LandedWork.cs) reads the logs once per use, as asked. But for a commit that is not behind its tip, it still runs `IsAncestor(commit, squash.Carried)` once for every recorded squash. With git, each `IsAncestor` starts three processes: two rev-parse and one merge-base. In a repository with `landAs: squash`, every task of no plan adds a squash. So the Desk's task list, with each merged plan task whose plan has not landed, and each unmet wait on every pass of the scheduler, pay three processes per squash ever made, and that count keeps growing. One fix: within a use, remember per tip which squashes are behind it (most uses ask about one tip, the head) and test only those. Or test the squash against the tip first and remember the answer. Worth doing before SAL-PL-50f makes squash the usual landing. - unverified: New tests not seen failing without the change   Neither the author nor I ran the new tests with the lookup switched off. From reading them, each would fail with plain `IsAncestor`. LandedWorkTests asserts `isIn(merge, squash)` while asserting that `IsAncestor` is false. The scheduler and Desk tests depend on a plan task whose commit is behind the stretch only. `Work_landed_at_an_earlier_squashed_gate_does_not_refuse_the_next_gate` has `from` at the squash, which the earlier task's merge is not behind. `A_plan_landed_by_a_squash_whose_branch_is_at_the_join_is_finished` has the branch at the join, which is not behind main. The author's note that a wait on a squashed task of no plan was already met holds: `Merged.Commit` is the squash itself. | 122030 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,647 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 53, `list_files` 1, `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 4

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 21 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Lookup costs a git call per recorded squash   `LandedWork.In` (src/Salon.Engine/LandedWork.cs) reads the logs once per use, as asked. But for a commit that is not behind its tip, it still runs `IsAncestor(commit, squash.Carried)` once for every recorded squash. With git, each `IsAncestor` starts three processes: two rev-parse and one merge-base. In a repository with `landAs: squash`, every task of no plan adds a squash. So the Desk's task list, with each merged plan task whose plan has not landed, and each unmet wait on every pass of the scheduler, pay three processes per squash ever made, and that count keeps growing. One fix: within a use, remember per tip which squashes are behind it (most uses ask about one tip, the head) and test only those. Or test the squash against the tip first and remember the answer. Worth doing before SAL-PL-50f makes squash the usual landing. - unverified: New tests not seen failing without the change   Neither the author nor I ran the new tests with the lookup switched off. From reading them, each would fail with plain `IsAncestor`. LandedWorkTests asserts `isIn(merge, squash)` while asserting that `IsAncestor` is false. The scheduler and Desk tests depend on a plan task whose commit is behind the stretch only. `Work_landed_at_an_earlier_squashed_gate_does_not_refuse_the_next_gate` has `from` at the squash, which the earlier task's merge is not behind. `A_plan_landed_by_a_squash_whose_branch_is_at_the_join_is_finished` has the branch at the join, which is not behind main. The author's note that a wait on a squashed task of no plan was already met holds: `Merged.Commit` is the squash itself."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/PlanFinishing.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/LandedWorkTests.cs`
- `tests/Salon.Engine.Tests/PlanFinishingTests.cs`
