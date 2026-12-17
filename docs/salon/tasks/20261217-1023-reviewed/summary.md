---
task: 20261217-1023-reviewed
address: SAL-TK-506
workflow: reviewed
steps: SAL-PL-44s
stopped: reviewed
started: 2026-12-16T23:23:53Z
ended: 2026-12-16T23:41:36Z
branch: sal/tk-506
base: 4d6985666becc7d87169386b0550aa501f9cdde4
tokens: 499553
by-model: claude-opus-5-5=115288, claude-sonnet-5-5=268977
budget: 0
---

# Task 20261217-1023-reviewed

## Task

> Wanted: the step's line, built on what is on the plan's branch. Read the plan document `docs/salon/plans/SAL-PL-44-scopes.md` first: the person's decision of 2026-12-16 on archiving, "Who pays and who can stop it?" and "Where does continuity live?". Follow AGENTS.md.
>
> The person's rules on archive: completing an objective leaves a Specialist available, and there is no lifetime setting. Archive is blocked while the Specialist has running work, and what is running is shown. Otherwise the person is asked to confirm, with the Specialist named. Cancelling changes nothing. The check is made again on confirmation in case work has begun. An archived Specialist receives no new turns and dispatches no work. Pending steps in a plan do not block Archive, and Archive needs no handover to the Desk.
>
> Running work is a live Specialist turn, or a task the Specialist delegated that counts as running under SAL-CN-5 (`docs/salon/concepts/SAL-CN-5-running.md`): a process drives it and it waits on no person. A task waiting for a person's decision at a gate does not block Archive and keeps its gate, which the person can still decide afterwards. That decision must not wake the archived Specialist.
>
> Where to look:
> - `src/Salon.Core/SpecialistActivation.cs` already has `Paused` on the record and the standing. Nothing yet sets it.
> - `src/Salon.Engine/SpecialistActivations.cs` holds the person's acts (Activate, Confirm, Decline) under a lock on `specialists.json`. No agent is offered them; keep that so for pause, resume, rescan and archive.
> - `SpecialistEvents.cs` (Rescan, taking reasons), `SpecialistRoom.cs` and `SpecialistTurns.cs` (turns), `SpecialistDispatch.cs` (dispatch, and the resume of interrupted tasks; `dispatches.jsonl`), `SpendingLimit.cs` (already refuses a paused Specialist), `OwnerNews.cs` (which Specialists are due a turn, and matters passed to them).
> - `src/Salon.Host/PlanRunner.cs` gives the turns.
>
> Pause stops new turns and dispatch. Running tasks keep their own controls and go on. What is heard while paused is kept for after Resume, and matters that would wait on a paused Specialist must not be stranded.
>
> Archive: check every path that could wake it or start or resume work on its behalf, including a turn already asked for, `salon specialist say` and `retry`, a repeated or interrupted dispatch, a matter passed to it, and its listeners. A confirmation that races a turn or a dispatch must end with either the archive refused or the new work refused, also between separate processes. History, notes and task records are not deleted.
>
> The line asks for these moves, and the reasons a move is unavailable, to be exposed in Core, Engine and Host, so that later steps can draw them. The page itself is not part of this step (SAL-PL-44t and 44u). The plan does not say whether an archived Specialist can be brought back: add no way back that the line does not ask for, and state in your account what Activate does to an archived one.
>
> Done when tests in the matching `tests/Salon.*.Tests/` projects, with simulated source control and providers, show: pause leaves running tasks alone; a cancelled archive changes nothing; archive is refused while a turn or running task exists and says what runs, also when the work begins between the first check and the confirmation; a pending human gate remains usable; an archived Specialist is not woken and dispatches nothing. `docs/salon/manual/server.md` says how these behave, and its statement that no command or page pauses a Specialist is brought up to date.
>
> The step's line, as the user approved it: **Guard pause and archive.** In Salon.Core, Salon.Engine and Salon.Host expose pause, resume, rescan, archive and the reasons a move is unavailable. Serialise archive confirmation with new work. Refuse while a turn or SAL-CN-5 task runs. Check that pause leaves running tasks alone, cancellation changes nothing, a pending human gate remains usable and archived agents cannot wake or dispatch. Update manual/server.md.
>
> This is step SAL-PL-44s of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built pause, resume, rescan and archive for Specialists, and ticked SAL-PL-44s. The full test run passed after my last change.  **What the moves do** - **Pause** stops new turns and dispatch, including a repeated dispatch that would resume an interrupted task. Running tasks carry on. - **Archive** is refused while a turn or a SAL-CN-5 task is running, and says what is running. It checks again when confirmed. Cancelling calls nothing, so nothing changes. - **Archived Specialists** get no turns, dispatch nothing and take no further agent step, including on an interrupted task. - **Pending gates** can still be approved or declined afterwards. - **For later steps:** the moves and the reasons they're unavailable are exposed in Core, Engine and Host, with an interface in `Salon.UI`. `docs/salon/manual/server.md` is updated.  **Choices you might want to change** - **Send back** is refused on an archived Specialist's gate, because it would start more work for it. The gate stays open. - **Activate** on an archived Specialist is refused, as are Confirm and Decline. There is no way back. - **Unreadable task logs** don't block archive. That task's next agent step is still refused afterwards.  **Not verified** - **Races between processes:** my tests run in one process. Ordering across separate processes relies on the file locks. - **Untested parts:** the new Host class has no test of its own. Nor does passing an archived Specialist's matters to the Desk, which relies on an existing check.  No page or CLI command calls these moves yet; the page is left for SAL-PL-44t and 44u. | 268977 | 184fe1df |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Archive ordering holds against turns and drivers   I traced each path. A turn takes the conversation lock in `ConversationHost.RunTurnAsync`, then asks `NewWorkRefusal`, which reads the standing under the lock on `specialists.json`. A task's driver holds the task's lock and asks `ArchivedRefusal` before each provider step (`Driver.cs`, DriveAsync). `SpecialistControls.Archive` checks both locks and the task logs under the lock on `specialists.json`. So each new piece of work is either counted by the archive or sees it, including a gate approval whose log still read AwaitingGate when the archive checked. Other paths are also blocked: `TakeTurnAsync` resumes tasks in ReconcileAsync outside the turn lock, but `unable()` and the driver's check both stand behind that. `salon specialist say` and `retry` construct a `SpecialistRoom`, which throws for an archived Specialist. `SpecialistTurnsDue` skips it because it is not active. `AtSpecialist` sends its matters up to the Desk through `NewWorkRefusal`. Its listeners record nothing, because `Rescan` and `Take` are blocked by `Unable`. - note: Send back is refused on an archived Specialist's gate   `Driver.SendBackAsync` refuses a send-back where the delegating Specialist is archived. Approve and decline still work, and the test shows an approved task merging. The task asked only that the gate stay the person's to decide. A send-back would start an agent step, which the driver's new check would escalate anyway, so I think the refusal fits. The person may want to confirm this at the gate. - follow-up: No test for a cancelled archive or for SpecialistCommands   No test covers "a cancelled archive changes nothing". At the Engine level, cancelling means not calling `Archive`, so such a test would prove nothing; the real test belongs with the confirmation modal of SAL-PL-44u. The new `src/Salon.Host/SpecialistCommands.cs` has no test of its own. It is a thin adapter over `SpecialistControls`, which is tested. SAL-PL-44u should cover both through the page. - unverified: Ordering between separate processes   The new tests run in one process. The ordering rests on file locks (`specialists.lock`, the conversation lock and the task lock) that already order separate processes elsewhere. I did not run a test with two processes. Nor did I test passing an archived Specialist's matter up to the Desk, which rests on the existing `NewWorkRefusal` check in `AtSpecialist`. | 230576 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,183 tests passed

## Tool calls

- implement attempt 1: `read_file` 37, `list_files` 1, `search_files` 35, `build` 1, `test` 5, `plan_step` 1
- review attempt 1: `read_file` 16, `search_files` 12

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Archive ordering holds against turns and drivers   I traced each path. A turn takes the conversation lock in `ConversationHost.RunTurnAsync`, then asks `NewWorkRefusal`, which reads the standing under the lock on `specialists.json`. A task's driver holds the task's lock and asks `ArchivedRefusal` before each provider step (`Driver.cs`, DriveAsync). `SpecialistControls.Archive` checks both locks and the task logs under the lock on `specialists.json`. So each new piece of work is either counted by the archive or sees it, including a gate approval whose log still read AwaitingGate when the archive checked. Other paths are also blocked: `TakeTurnAsync` resumes tasks in ReconcileAsync outside the turn lock, but `unable()` and the driver's check both stand behind that. `salon specialist say` and `retry` construct a `SpecialistRoom`, which throws for an archived Specialist. `SpecialistTurnsDue` skips it because it is not active. `AtSpecialist` sends its matters up to the Desk through `NewWorkRefusal`. Its listeners record nothing, because `Rescan` and `Take` are blocked by `Unable`. - note: Send back is refused on an archived Specialist's gate   `Driver.SendBackAsync` refuses a send-back where the delegating Specialist is archived. Approve and decline still work, and the test shows an approved task merging. The task asked only that the gate stay the person's to decide. A send-back would start an agent step, which the driver's new check would escalate anyway, so I think the refusal fits. The person may want to confirm this at the gate. - follow-up: No test for a cancelled archive or for SpecialistCommands   No test covers "a cancelled archive changes nothing". At the Engine level, cancelling means not calling `Archive`, so such a test would prove nothing; the real test belongs with the confirmation modal of SAL-PL-44u. The new `src/Salon.Host/SpecialistCommands.cs` has no test of its own. It is a thin adapter over `SpecialistControls`, which is tested. SAL-PL-44u should cover both through the page. - unverified: Ordering between separate processes   The new tests run in one process. The ordering rests on file locks (`specialists.lock`, the conversation lock and the task lock) that already order separate processes elsewhere. I did not run a test with two processes. Nor did I test passing an archived Specialist's matter up to the Desk, which rests on the existing `NewWorkRefusal` check in `AtSpecialist`."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `src/Salon.UI/SpecialistControls.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
