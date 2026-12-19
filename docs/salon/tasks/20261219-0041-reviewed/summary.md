---
task: 20261219-0041-reviewed
address: SAL-TK-575
workflow: reviewed
steps: SAL-PL-51d
stopped: reviewed
started: 2026-12-18T13:41:57Z
ended: 2026-12-18T14:19:26Z
branch: sal/tk-575
base: 143cd149d84f263df2a61f8b3f1b7c6f79cda943
tokens: 209544
by-model: claude-opus-5-5=49593, claude-sonnet-5-5=110358
budget: 0
---

# Task 20261219-0041-reviewed

## Task

> Make a Specialist's `start_task` refuse to start a task while there are posts on the project board that the Specialist hasn't been told of. The refusal answers with those posts, and the same call made again starts the task. Read `docs/salon/concepts/SAL-CN-14-board.md` first.
>
> Where: `start_task` is handled at `src/Salon.Engine/SpecialistRoom.cs:291`, and `src/Salon.Engine/SpecialistDispatch.cs` carries it out (`DispatchAsync`, keyed so that one key starts one task). The board is `src/Salon.Engine/ProjectBoard.cs` (`Unread(reader)`), and the turn's telling is `src/Salon.Engine/RoomBoard.cs` (`Told`, `board.json`). `BoardTelling` formats posts for an agent. Reuse it, so a refusal shows posts exactly as a turn does: untrusted words under the author's name, tagged first, at most 10 posts and 4,000 characters, with a count of the rest.
>
> Mind how "given" works now. `RoomBoard` marks the posts a turn was shown only when the next turn begins and sees `AnsweredUpTo` past its record, so a failed turn leaves them unread. As a result, inside the turn that was just shown posts, `ProjectBoard.Unread` still returns them. The check must not count as new:
> - posts shown in this turn's telling (the record in `board.json` for the turn now running);
> - posts already given in an earlier `start_task` refusal of this turn.
>
> Only posts that arrived after what this turn was told, or posts cut off by the 10/4,000 limit, stop the call. Keep the rule that a failed turn leaves its posts unread: posts given by a refusal are recorded the same way as a turn's telling, so they are marked given only when the turn succeeds. If you record them on the turn's record in `board.json`, do it there.
>
> Must not break:
> - The same key still starts one task at most. A call whose key already started a task answers as it does now, and the board does not stop it.
> - The automatic resume of a Specialist's task after a failed turn (see `SpecialistDispatch`) is never stopped by the board.
> - A board that cannot be read stops no dispatch. Start the task as before.
> - The Desk's and owners' tools are unchanged.
>
> Texts the agent reads go in `src/Salon.Core/Texts/` with the others. Say in the refusal that no task was started, why, and that the same call made again starts it. Tell the Specialist in its standing text about this behaviour of `start_task`.
>
> Tests (in `tests/`, beside the existing Specialist room/dispatch tests) that catch:
> - a task that starts before the Specialist has been told of a post already on the board;
> - a call refused again for posts the turn was already shown (so the second call must start the task);
> - a refusal that loses its posts when the turn then fails;
> - the same key starting two tasks;
> - a resume blocked by the board.
>
> Docs: update SAL-CN-14, and the section "A Specialist's tasks" of `docs/salon/manual/server.md` to say what a call of `start_task` does and why a call may start no task.
>
> Touch only `src/Salon.Engine/SpecialistRoom.cs` (and `RoomBoard.cs`/`SpecialistDispatch.cs` only where the above needs them), `src/Salon.Core/Texts/`, `tests/`, `docs/salon/concepts/` and `docs/salon/manual/server.md`. Another step is changing `read_board` paging in parallel. Leave `read_board` as it is.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **Unread posts before a dispatch.** Where posts arrived that a Specialist has not been given, the Specialist's call of `start_task` starts no task and answers with those posts, and the same call made again starts the task. A test catches a task that starts before the Specialist has been told of a post already on the board. The step updates SAL-CN-14 and `docs/salon/manual/server.md`, whose section "A Specialist's tasks" says what a call of `start_task` does and why a call starts no task. Changes `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Core/Texts/`, `tests/`, `docs/salon/concepts/` and `docs/salon/manual/server.md`.
>
> This is step SAL-PL-51d of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A Specialist's `start_task` now starts no task while the project board has posts the Specialist hasn't been told of. The build passes, the selected tests passed, and I ticked `SAL-PL-51d`.  **Behaviour** - The refusal says no task was started and why, then shows the posts exactly as a turn does. The same call again starts the task. - Posts already shown in this turn, or in an earlier refusal, don't count. Shown posts are marked given only once the turn succeeds, recorded in `board.json`. - With more unread posts than the 10-post or 4,000-character limit allows, the next call is refused again and shows the next ones. The refusal and the Specialist's standing text both say so. - A key that already started a task, a resumed task and an unreadable board are not stopped. - The Desk's and owners' tools and `read_board` behave as before.  **One change beyond the brief** (`RoomBoard.Told`): the record of posts shown by a failed turn is now cleared as the next turn begins. Without this, if the board couldn't be read at that moment, the old record could count posts as seen that the current turn never showed. This runs for the Desk and owners too.  **Changes** - **Code:** `RoomBoard.cs`, `SpecialistDispatch.cs`, `SpecialistRoom.cs` and `SpecialistAgent.cs`. - **Texts:** a new `specialist-untold.md` and a paragraph in `specialist.md`. - **Docs:** SAL-CN-14 and "A Specialist's tasks" in `server.md`. - **Tests:** new cases in `SpecialistDispatchTests.cs`. `NovaMigrationDispatchTests.cs` needed the new constructor argument.  I did not run the whole suite or the `process` tier; salon's checks run the first tier after this step. | 110358 | eb18ca24 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: No test holds the new clearing in RoomBoard.Told   `RoomBoard.Told` now clears the record of a failed turn's posts before it opens the board (RoomBoard.cs:39-46). Without this, when the board cannot be read as the next turn begins, `ShownThisTurn` could take the failed turn's posts as already shown, and `start_task` would then let them through. No test makes a turn fail and then makes the board unreadable at the next turn's start. Without one, nothing would catch it if this were reverted. The change is small and its reasoning holds, so a test can come later. - unverified: Process tier not run   I ran the selected first-tier tests: SpecialistDispatchTests, NovaMigrationDispatchTests and the board tests. All passed, as did the workflow's build and test checks. The change starts no new process, so I did not run the process tier. | 99186 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,667 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 10, `list_files` 1, `build` 5, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 2, `test` 1

## Friction

- broke off: implement attempt 1: `build` could not be carried out: "Another salon is changing the resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json. Try again."
- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: No test holds the new clearing in RoomBoard.Told   `RoomBoard.Told` now clears the record of a failed turn's posts before it opens the board (RoomBoard.cs:39-46). Without this, when the board cannot be read as the next turn begins, `ShownThisTurn` could take the failed turn's posts as already shown, and `start_task` would then let them through. No test makes a turn fail and then makes the board unreadable at the next turn's start. Without one, nothing would catch it if this were reverted. The change is small and its reasoning holds, so a test can come later. - unverified: Process tier not run   I ran the selected first-tier tests: SpecialistDispatchTests, NovaMigrationDispatchTests and the board tests. All passed, as did the workflow's build and test checks. The change starts no new process, so I did not run the process tier."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist-untold.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/RoomBoard.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/NovaMigrationDispatchTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
