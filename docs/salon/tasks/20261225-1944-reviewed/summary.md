---
task: 20261225-1944-reviewed
address: SAL-TK-891
workflow: reviewed
stopped: gate
started: 2026-12-25T08:44:53Z
ended: 2026-12-25T09:14:36Z
branch: sal/tk-891
base: f6d799d7b42500c146b47240825d4b512ca40ad9
tokens: 534326
by-model: claude-opus-5-6=122234, claude-sonnet-5-6=289858
budget: 0
---

# Task 20261225-1944-reviewed

## Task

> Three related faults in how a task that stopped is retried and told of. All were found by reading the code and none has been reproduced, so confirm each with a failing test first. If one proves not to be a fault, say so and leave it.
>
> 1. A step barred before it ran is retried from the wrong place. `docs/salon/concepts/SAL-CN-3-escalation.md` says that a step stopped before it ran runs on a retry as it was about to. In `src/Salon.Engine/Driver.cs`, in the loop that starts steps, the stop for a missing search key appends `Escalated` with `BeforeRun = true`. Two stops beside it do not set it: the one for a step whose Specialist was archived, and the `RunStep step when Unauthorised() is { } barred` stop for a delegated grant that no longer allows the work. A retry of those is treated as a failure of the step and may go back to the author. Set `BeforeRun = true` on both. Leave the `Unauthorised()` stop at the task's finish as it is: that is no step stopped before it ran. `Retry` in the same file and the folding of `Escalated` and `Retried` in `src/Salon.Core/TaskState.cs` already handle the flag.
> Done when: after an archived-Specialist stop, and after a grant stop at a check or a review, a retry with the cause removed runs that same step and does not run the author again; with the cause still there it stops again with the same reason.
> Tests to follow: `SearchToolTests.A_step_holding_search_calls_no_model_while_no_key_is_set_and_runs_on_a_retry_once_it_is`, `SpecialistDispatchTests.A_task_interrupted_before_the_archive_takes_no_further_agent_step` and `DelegatedAuthorityTests.Work_the_grant_no_longer_allows_is_stopped_before_it_is_reviewed`, all in `tests/Salon.Engine.Tests`.
>
> 2. An escalation repeated with no new attempt counts as the old one. `Desk.Attempts` in `src/Salon.Core/Desk.cs` sums the attempts of a task's steps, and with the task's standing it tells one escalation from the next: in `EscalationsDue` and `GatesDue` there, in `Owner.TaskKey` in `src/Salon.Core/Owner.cs`, and in `src/Salon.Host/DeskRoom.cs` and `DeskFeed.cs`. A task that stops before a step ran, is retried and stops again has made no new attempt, so its key is the same: the Desk or the plan's owner is not told, a matter already passed up counts as passed up still, and a sent draft tied to the first stop can return. Tell the second stop from the first in one place that all of those use. A task that never stopped twice without a new attempt must keep the key it has now, so that nothing already told is told again after an upgrade.
> Done when: the second such stop is told to the Desk or the owner once, a draft for the first stop is out of date, and existing keys are unchanged. `tests/Salon.Engine.Tests/EscalationTests.cs` and `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs` have tests of the keys. In Host tests reach an archive with `Source.ArchiveAt`, not `new TaskArchive(`, which `TestTierTests` counts as starting a process.
>
> 3. A partly read list of a plan's escalations is not read again. In `src/Salon.Host/FolderTaskFeed.cs`, the condition that skips a plan with nothing moved looks at `Escalations.Failed` and at whether `Escalations.Spent` is null, but not at `Escalations.Partial`, which is also set where a task's log could not be read. Such a plan stays partly read until a log changes. Try it again after `UnmetLook`, as one that could not be counted is.
> Done when: a plan whose task log was unreadable once shows its escalations after that time, with nothing else moved.
>
> Keep the change small, and add no setting.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All three faults were real. Each had a failing test before its fix and passes now. The build passes, and so do all first-tier tests in the Core, Engine, Host and UI test projects. I did not run the process, slow or live tiers.  **1. Steps barred before they ran** - The archived-Specialist stop and the grant stop in `Driver.cs` now set `BeforeRun = true`, so a retry runs the same step and not the author. - While the cause remains, the retry stops again with the same reason. The stop at the task's finish is unchanged. - The fault only shows in workflows with a loop back to the author, such as `reviewed`; `direct` reran the step anyway. - Salon has no action that undoes an archive. The test removes the cause by deleting the machine's activation file and activating the Specialist again.  **2. Repeated escalations** - `TaskView` now counts escalations that came with no new attempt. `Desk.Attempts` adds that count only while an escalation is waiting, and every user of the key goes through it. - A task that never stopped twice without a new attempt keeps its key. One that already did, and is still waiting at upgrade, will be told once more. - `DeskRoom.cs` is in `Salon.Engine`, not `Salon.Host` as the task says.  **3. Partly read escalation lists** - A partly read plan is now tried again after `UnmetLook` (5 seconds). - The fault only showed where the plan was not being re-read anyway, for example when every step that could start already had a task. - A plan with a permanently broken task log will now have its escalations re-checked every 5 seconds. Unchanged logs are not parsed again.  **Follow-ups, found by reading the code and not reproduced** - **Specialist retries:** a Specialist is now told of each repeat stop and has no limit on retries other than its spending cap. While a cause remains, it could retry again and again. A plan's owner is limited by its count of escalation actions. - **Retry button:** `SentMoves.Standing` in `Salon.UI` counts attempts itself. After a fast repeat stop, the page may still show the retry as sent. Using `Desk.Attempts` there would likely fix it, but the task did not name that place. | 289858 | 81d23863 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Retry may stay hidden after a quick repeat stop   Found by reading, not reproduced. After a retry that was done, `src/Salon.UI/Components/Toolbar.razor` (lines 24-50) says "Retrying" and offers only Message, Archive and Unarchive until `SentMoves.Standing` differs from what it was when the retry was sent. `Standing` (`src/Salon.UI/SentMoves.cs:204`) sums the attempts itself. A step barred before it ran stops again with the same outcome, step and attempts, so where the page never draws the task while it runs, the Retry button stays away until the page is loaded again. The search-key stop could already do this before the change. The task did not name this place. Using `Desk.Attempts(task)` in `Standing` would tell the two stops apart. - unverified: Process tier not run on the driver change   `src/Salon.Engine/Driver.cs` changed, but only in the two `Escalated` records that now set `BeforeRun`. The new first-tier tests drive both stops through `RetryAsync` on the simulated repository and pass. Neither the author nor this review ran the `process` tier, and no check of the task runs it. | 244468 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,985 tests passed

## Tool calls

- implement attempt 1: `search_files` 52, `read_file` 34, `list_files` 2, `test` 9, `build` 1, 2 refused
- review attempt 1: `read_file` 23, `search_files` 12, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Retry may stay hidden after a quick repeat stop   Found by reading, not reproduced. After a retry that was done, `src/Salon.UI/Components/Toolbar.razor` (lines 24-50) says "Retrying" and offers only Message, Archive and Unarchive until `SentMoves.Standing` differs from what it was when the retry was sent. `Standing` (`src/Salon.UI/SentMoves.cs:204`) sums the attempts itself. A step barred before it ran stops again with the same outcome, step and attempts, so where the page never draws the task while it runs, the Retry button stays away until the page is loaded again. The search-key stop could already do this before the change. The task did not name this place. Using `Desk.Attempts(task)` in `Standing` would tell the two stops apart. - unverified: Process tier not run on the driver change   `src/Salon.Engine/Driver.cs` changed, but only in the two `Escalated` records that now set `BeforeRun`. The new first-tier tests drive both stops through `RetryAsync` on the simulated repository and pass. Neither the author nor this review ran the `process` tier, and no check of the task runs it."

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`
- `tests/Salon.Host.Tests/PlanLogReadTests.cs`
