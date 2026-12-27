---
task: 20261227-1303-reviewed-2
address: SAL-TK-1003
workflow: reviewed
steps: SAL-PL-93d
stopped: reviewed
started: 2026-12-27T02:04:04Z
ended: 2026-12-27T02:53:54Z
branch: sal/tk-1003
base: dd3ebbcace3ab82bd19907a1f9b2e6a95bd2cee6
tokens: 1036677
by-model: claude-opus-5-6=279633, claude-sonnet-5-6=477411
budget: 0
---

# Task 20261227-1303-reviewed-2

## Task

> Start here; this is a start, not a limit on where to look:
> - `src/Salon.Core/SpecialistInbox.cs`: keep the waits here, so that a wait's end and its reason are one write. With two writes, a crash gives no turn or two.
> - `src/Salon.Engine/SpecialistEvents.cs`: `Tasks` marks a task that is not the Specialist's own `NotItsOwn` at its first read and then skips it. A wait must have such a task read again, also where the wait was recorded after the mark, and where the task ends between the tool's check and the next look. `Rescan` looks outside the lock and keeps the look where the cursor and task marks are unchanged; a wait recorded or dropped meanwhile changes neither, so judge ends by the waits held when it writes. `Preview`, `Rebaseline` and `Activated` handle the inbox too.
> - An own task that finishes with nothing approved is no event of `salon:own-tasks` today. A wait on it must still give its turn.
> - `src/Salon.Core/TaskState.cs`: `IsMerged` and `EndedUnmerged` say whether a task ended and how.
> - `src/Salon.Core/SpecialistListening.cs`: `Always` lists the intrinsic listeners, and names that begin `salon:` are already refused to edits. `Match` hears a `task-` event only of the Specialist's own task.
> - `src/Salon.Engine/SpecialistTurns.cs`: `Say` words what the turn is told. `Describe` in `src/Salon.Host/SpecialistCommands.cs` and `Reasons` in `src/Salon.Engine/SpecialistPictures.cs` word the same reasons elsewhere.
> - `src/Salon.Engine/SpecialistActivations.cs`: `Holding` reads and writes under the lock. `Read` checks the kept file's shape; a file kept before this step must still be read.
> - `src/Salon.Engine/SpecialistRoom.cs` (`CallAsync`), `src/Salon.Core/SpecialistAgent.cs` (`Tools`) and `src/Salon.Tools.Mcp/McpToolServer.cs`: where a Specialist's tool is added.
> - `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Core/SpecialistPicture.cs`, and `Specialist` and the making of nodes in `src/Salon.Host/DeskFeed.cs`: what the page is given.
> - `src/Salon.Core/WorldView.cs` (`SpecialistNode`), `src/Salon.UI/NodeTips.cs` (it has a "Waits on" row) and `SpokenName` in `src/Salon.UI/WorldSession.cs`: the tip and the name read aloud. Do not set `WorldNode.WaitingFor` for this: `Plane.razor` writes "(waiting)" under such a mark, which is a waiting sign.
> - `src/Salon.UI/World/SpecialistPanel.razor`: the default case is the Status tab. The task links of the "work" case are the ones to copy.
> - `src/Salon.Mock/Scenes.cs`, `Specialists`: Exports and Reports are the made-up Specialists; one task there is neither's.
> - `docs/salon/manual/server.md`, "Listeners" (it says there are four intrinsic listeners, and that a `task-` assignment is heard only of its own tasks) and "What a Specialist hears".
>
> Settled: a wait ends when the task merges, also into a plan's branch. Only a node's name is written under its mark.
>
> Tests: copy `tests/Salon.Engine.Tests/SpecialistEventsTests.cs` (`Settled`, `Writing`, and the tests of its own task's end and of a paused Specialist) and `SpecialistDefinitionNewsTests.cs`, whose `Told` gives the next turn's words and whose `Reasons_kept_before_changes_were_recorded_are_still_read` reads an older file. For the column, copy `tests/Salon.UI.Tests/SpecialistTests.cs`; its tests count four listeners, so a fifth intrinsic one changes those counts. `PauseTipTests.cs` makes a Specialist's node and reads its tip. `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` names the server's tools and is run by no check of the task: read it, and keep it true by hand.
>
> `SAL-PL-93a` may run at the same time and changes `withdraw` in `McpToolServer.cs` and the rule on settled questions in `specialist.md`; leave those to it.
>
> The step's line, as the user approved it: **A Specialist's wait is recorded.** A Specialist gets the tool `wait_on_task`, which takes a task's address and records that it waits on that task, or with `drop` takes the wait back. It refuses any agent but a Specialist, an address that names no task, and a task already merged or ended without merging, saying which. The wait ends when the task merges, or ends without merging: declined, given up or finished with nothing approved. The end gives the Specialist a turn that names the task and says which way it ended, also for a task it did not start. It is heard by a listener `salon:waits` that is always on and that no definition or edit can name. One end gives one reason: where `salon:own-tasks` hears it in the same look, nothing is added. The Specialist's node names the tasks in its tip and in the name read aloud. The Status tab of its right-hand column lists them under "Waits on", each selecting its task. Neither shows a task that has ended, also while the Specialist is paused. `layout.md`, "The page", keeps the sign on a mark, the count on a repository and the group in the list for what waits on the person, so a wait on a task has none of the three. `layout.md`, "The plane", says "A mark's tip gives the whole name": the tip still gives the name whole, and the step adds beside that line that a Specialist's tip also names the tasks it waits on. `specialist.md` says that a Specialist that waits records on what, not only in prose: an open question or choice, a proposal, a change asked of an owner, or a wait on a task. A made-up Specialist that waits lets `look` show both places. The step updates "The plane" and "The right-hand column" of `layout.md`, `server.md` ("Listeners", "What a Specialist hears") and `page.md`. The account quotes the new sentences of `specialist.md` and `layout.md` and the tool's description. Tests catch: a wait on an ended task that still shows or gives no turn; a wait on another's task that gives no turn; its own task's landing told twice; a wait counted as waiting on the person.
>
> This is step SAL-PL-93d of the plan in docs/salon/plans/SAL-PL-93-settled-questions-and-recorded-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `wait_on_task` and ticked step `SAL-PL-93d`. A Specialist can now record a wait, and it gets a turn when the task merges or ends without merging. The tip, the spoken name and the Status tab name the waited tasks, with no "waiting on you" sign.  The build passes, and so do the Specialist test classes I ran, the text rules and the MCP server tests. I didn't run the whole suite; the check step does that. On the made-up `specialists` scene, I saw the wait in both the tip and the right-hand column.  **Choices I made that you might change:** - A new activation keeps the waits a Specialist already had. - `drop` is also refused for a task that has already ended. - `salon:waits` shows up in the listener list, so every Specialist now has five intrinsic listeners.  **Not verified:** - **Finished with nothing approved:** I found no way to make the driver produce this other than giving up or declining the task, so the test writes the log entry by hand. - **Real host and real model:** the host's naming of waited tasks has no test, I saw it only on made-up data, and no real model has called the tool. - **Short delay:** a task that has just ended can stay listed for a few seconds, until the host rereads Specialists. - **Made-up scene:** approving the waited task there doesn't remove the wait, because that data is fixed.  All changed files are within the plan's list, and I added no package or project references.  **New in `specialist.md`:** > ## Waiting > > When you wait on something, record on what, not only in prose. Record one of these: > > - an open question or choice (`{{askTool}}`, `{{chooseTool}}`) > - a proposal (`{{proposeTool}}`) > - a change asked of an owner (`{{askChangeTool}}`) > - a wait on a task (`{{waitTool}}`) > > `{{waitTool}}` takes the task's address, yours or anyone's. When the task merges, or ends without merging, salon gives you a turn that says which.  **New in `layout.md`:** > Under "Waits on" it lists the tasks the Specialist waits on, each selecting its task. A task that has ended is not listed.  > A Specialist's tip also names the tasks it waits on.  **The tool's description:** > For a Specialist: records that you wait on a task, yours or anyone's, so that its end gives you a turn: that it merged, or was declined, given up or finished with nothing approved. With drop, takes the wait back. Refused for a task that has already ended, and from anything else. | 367452 | 95c7620d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test catches an ended task that still shows   The step's line says tests catch "a wait on an ended task that still shows or gives no turn", and that neither place shows an ended task "also while the Specialist is paused". Only the turn half is tested. What hides an ended task is `SpecialistEvents.OpenWaits` (src/Salon.Engine/SpecialistEvents.cs), read by `SpecialistPictures.WaitsOn`. No test under tests/ reaches either: the only test that reads `SpecialistPicture.WaitsOn` is `A_wait_on_a_task_is_named_and_selects_it_and_does_not_wait_on_the_person`, on fixed made-up data. If `OpenWaits` returned every kept wait, all tests would still pass. A paused Specialist would then go on naming an ended task until it is resumed, because `OwnerNews.SpecialistTurnsDue` skips a paused one before `Rescan`, so its kept waits are not cleaned.      Add a first-tier test that reads through `SpecialistPictures.Read`. `tests/Salon.Host.Tests/SpecialistCountsTests.cs` already does so on the simulated repository (`Pictures`, `Read`, `Of`). Record a wait on a running task and see that `WaitsOn` names it. Then end the task with no `Rescan` between, and see that `WaitsOn` is empty, for an active and for a paused Specialist. The step is ticked as built whole, and its line includes this test. - to fix: No test reads what the turn is told of a wait's end   The step asks that the end gives a turn that names the task and says which way it ended. The new branch of `SpecialistTurns.Line` (src/Salon.Engine/SpecialistTurns.cs) words the four ends, and no test reads it: the tests in SpecialistEventsTests.cs stop at the assignment words of the reasons. Two ends swapped in that switch, or the task left out, would pass. The task pointed to `Told` in `SpecialistDefinitionNewsTests.cs`, which gives the next turn's words through `SpecialistTurns.Say`. In the tests that already make each end (merged, declined, given up, finished with nothing approved), check that the words name the task's address and tell that end from the others. Do not assert the whole sentence. - unverified: A real model has not called wait_on_task   No tool of the task reaches a real model or a running server on real data. The person can check it after an install: ask a Specialist to wait on a running task it did not start, see the task under "Waits on" on its Status tab, then merge or decline the task. Expect the row to go within a few seconds, and one turn that names the task and says how it ended. | 320736 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `wait_on_task` is built and `SAL-PL-93d` is ticked. A Specialist can record a wait, and it gets a turn when the task merges or ends without merging. The tip, the spoken name and the Status tab name the waited tasks, with no "waiting on you" sign.  This attempt added the two tests the review asked for; the product code is unchanged: - **An ended task is hidden:** for an active and a paused Specialist, `SpecialistCountsTests` records a wait on a running task, declines it, and checks it is no longer listed before anything has cleared the wait. - **What the turn is told:** `SpecialistEventsTests` checks that the words name the task and say merged, declined, given up or nothing approved, and no other ending.  I broke the code on purpose (ended waits still listed, two endings swapped) and the new tests failed. With the code restored, the build passes, and so do the test classes I ran this time: `SpecialistEventsTests`, `SpecialistCountsTests`, `SpecialistDefinitionNewsTests`, `TestTierTests` and `RealUseTests`. I didn't run the whole suite; the check step does that. In the first attempt I also saw the wait in the tip and the right-hand column on the made-up `specialists` scene.  **Choices you might change:** - A new activation keeps the waits a Specialist already had. - `drop` is also refused for a task that has already ended. - `salon:waits` shows up in the listener list, so every Specialist now has five intrinsic listeners.  **Not verified:** - **Real model:** none has called the tool. My report says how to check it after an install. - **Finished with nothing approved:** I found no way to make the driver produce this other than giving up or declining the task, so the test writes the log entry by hand. - **Page host:** no test covers how the host puts the waited tasks on the Specialist's node; I saw that only on made-up data. - **Short delay:** a task that has just ended can stay listed for a few seconds, until the host rereads Specialists. - **Made-up scene:** approving the waited task there doesn't remove the wait, because that data is fixed.  All changed files are within the plan's list, and I added no package or project references.  **New in `specialist.md`:** > ## Waiting > > When you wait on something, record on what, not only in prose. Record one of these: > > - an open question or choice (`{{askTool}}`, `{{chooseTool}}`) > - a proposal (`{{proposeTool}}`) > - a change asked of an owner (`{{askChangeTool}}`) > - a wait on a task (`{{waitTool}}`) > > `{{waitTool}}` takes the task's address, yours or anyone's. When the task merges, or ends without merging, salon gives you a turn that says which.  **New in `layout.md`:** > Under "Waits on" it lists the tasks the Specialist waits on, each selecting its task. A task that has ended is not listed.  > A Specialist's tip also names the tasks it waits on.  **The tool's description:** > For a Specialist: records that you wait on a task, yours or anyone's, so that its end gives you a turn: that it merged, or was declined, given up or finished with nothing approved. With drop, takes the wait back. Refused for a task that has already ended, and from anything else. | 109959 | 94f09e77 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A real model has not called wait_on_task   No tool of the task reaches a real model or a running server on real data. After an install, ask a Specialist to wait on a running task it did not start. Expect the task, by address and name, under "Waits on" on its Status tab and in the tip of its mark, and no waiting sign on the mark. This also shows `DeskFeed.Linked` (src/Salon.Host/DeskFeed.cs), which turns the task's id into its node and name and which no test covers. Then merge or decline the task. Expect the row to go within a few seconds, and one turn that names the task and says how it ended. | 238530 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,810 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,813 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 49, `build` 3, `test` 8, `look` 3, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 20, `build` 1, `search_files` 15, `test` 2, `look` 2
- implement attempt 2: `search_files` 11, `read_file` 8, `test` 4, `build` 1
- review attempt 2: `read_file` 15, `search_files` 11, `test` 2, `build` 2, `look` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 18 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: A real model has not called wait_on_task   No tool of the task reaches a real model or a running server on real data. After an install, ask a Specialist to wait on a running task it did not start. Expect the task, by address and name, under "Waits on" on its Status tab and in the tip of its mark, and no waiting sign on the mark. This also shows `DeskFeed.Linked` (src/Salon.Host/DeskFeed.cs), which turns the task's id into its node and name and which no test covers. Then merge or decline the task. Expect the row to go within a few seconds, and one turn that names the task and says how it ended."

Said by agents, in their own words:

- implement attempt 1:
  > The test tool answered "The run passed" (exit code 1) for a selection that included UI tests, although Salon.UI.Tests had failed to compile: it listed only the projects that ran. It took three further calls and reading the raw log to find the compile error. Reporting a build error as a failed run would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Core/SpecialistListening.cs`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/NodeTips.cs`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Host.Tests/SpecialistCountsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
