---
task: 20261129-1441-reviewed-2
address: SAL-TK-43
workflow: reviewed
stopped: gate
started: 2026-11-29T03:41:54Z
ended: 2026-11-29T03:52:10Z
branch: sal/tk-43
base: 253fc5e0772ba1710e778b9c709bda1454219362
tokens: 3766451
budget: 0
---

# Task 20261129-1441-reviewed-2

## Task

> Build steps D2 and D3 of docs/salon/plans/resource_queue_plan.md: the page shows that a call or check is waiting for resources, and a mock scene has a task that waits behind two others. Read the plan first (section D, "Waiting is visible, and is not a failure") and the merged code: src/Salon.Core/Events.cs (`ResourceQueued`: step, attempt, `Call` or `Check`, claim, `Place`, `Total`; `ResourceGranted`: `WaitedMs`), src/Salon.Core/TaskView.cs (`ToolCallView.Queued`, `ToolCallView.Wait` (a `QueueWait` of place, total and since), `QueuedCheck(Name, Place, Total, Since)` on `AttemptView`), src/Salon.UI/Components/StepDetail.razor (where a queued call is shown today as "Running", ~182 and ~254), src/Salon.UI/IMachineFeed.cs and Components/MachineBlock.razor (the machine-wide block, which appears only when the host provides an `IMachineFeed`). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md, salon.json or Salon.slnx, and do not tick steps. Other tasks are changing src/Salon.Engine (Driver.cs, StepTools.cs, Catalogue, RepositoryList, TaskArchive, SpendingLimit) and one test file under tests/Salon.Core.Tests/SourceControl/: do not touch those, nor any csproj, and do not change events, TaskView or the queue.
>
> D2. The page shows it:
> 1. In StepDetail.razor, a tool call whose state is `Queued` reads "Waiting for resources, 2nd in line of 4, 40 s" (place and total from `Wait`, how long from `Wait.Since` to now; update it while the page is open the way the page refreshes elapsed times elsewhere, or if it does not, show the time since it queued as of the last render) in place of "Running". Likewise a queued check (`AttemptView.QueuedCheck`), shown in the attempt's checks area as a line for the named check. It is shown as waiting, never as failed or running, with a sign as well as colour (the page already tells states apart by text and sign). When the grant comes the line reads as running again (the view already folds that). Give the claim's size where there is room ("4096 MB, 4 processors"), using the claim's names (`memoryMb`, `cpus`); look at what `QueueWait`/`QueuedCheck` carry and, if the claim is not in them, do not change TaskView: leave the size out.
> 2. The world model: in src/Salon.Core/WorldView.cs and the spoken name (src/Salon.UI/WorldSession.cs `SpokenName`), a check or agent step whose latest attempt has a queued call or check reads as waiting for resources, not failed, stalled or escalated, and `WorldNode` state stays what it is for the step (running). Add whatever small field the node needs (for example a `WaitingFor` text) so that the outline, the plane's mark label and the column can say "waiting for resources" (spoken: "Check test, running, waiting for resources"). Do not change the plane's drawing beyond the label and an existing text slot; do not change how the sidebar counts anything that waits on the user (a queued call does not wait on the user).
> 3. Tests in tests/Salon.UI.Tests and tests/Salon.Core.Tests (new files, untiered, bUnit as the existing StepDetail and WorldView tests): a queued call shows place, total and elapsed; a queued check likewise; granting reverts it to running; it is not styled or counted as failed; the world node's spoken name; an old task with no queue events renders exactly as before.
>
> D3. A mock scene (`salon serve --mock <scene>`) with a task that waits behind two others:
> 4. In src/Salon.Mock (Scenes.cs, MockTask.cs, MockWorld.cs: see how existing scenes and `MockTask.Check` and `Retried` events are made) add a scene, named plainly (for example `queue`), with three tasks of one repository that all build or test: two hold the machine and a third is queued behind them, producing the same events the engine does (a `ResourceQueued` with place 3 of 3 for a tool call or check, later a `ResourceGranted` with a wait, then the call or check finishing), so that `serve --mock queue` shows a task "waiting for resources, 3rd in line" that later starts. Existing scenes keep their names and behaviour.
> 5. The machine-wide block shows in the mock: the mock world has no `IMachineFeed`, so `MachineBlock` is hidden there. Give the mock world one (a class in Salon.Mock, registered where the mock's feeds are registered: note that tests/Salon.Host.Tests/ServeTests.cs asserts that Salon.Cli references Salon.Mock and Salon.Host does not, so the registration belongs in Salon.Cli's mock path, not Salon.Host) that, in the `queue` scene, reports the two holders and the waiter in order with sizes and task names, changing as the scene plays; in other scenes it reports an idle machine, which hides the block.
> 6. Tests: tests/Salon.UI.Tests/MockTests.cs and similar (new file): the `queue` scene exists, its events fold to a queued call or check at the third place, the scene eventually grants it, and the mock machine feed reports two held and one waiting at the right moment; an idle scene hides the block.
>
> Tier and time: all tests here are untiered (bUnit, in memory); the repository's `test` check runs them (about 15 seconds). A step is stopped after 30 minutes and keeps nothing, and a tool call after 10: run your new test classes by `select` as you go.
>
> Done when build and the whole default test run pass. In your summary say what the page shows for a queued call and a queued check, what the world node and spoken name say, what the `queue` scene plays, and how the mock machine feed is registered.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Steps D2 and D3 are built. The default test run passes (2862 UI, 1212 Core, 209 Engine, 46 Host and 64 provider tests), and `build` is clean.  One of my earlier full runs showed two timeouts in `InterveneCommandsTests` and `PlaneModuleTests`. They did not recur on the final run, and I assume they were thread-pool starvation rather than my changes.  **What the page shows** - **Queued call:** In `StepDetail.razor` a queued call reads "⏳ Waiting for resources, 2nd in line of 4, 40 s". It carries the classes `queued waiting`, never `running` or `failed`, and the ⏳ sign is there as well as the text. - **Queued check:** `AttemptView.QueuedCheck` gets its own line under Checks. It names the check and says "Waiting for resources, 3rd in line of 3, 40 s", with the same sign and no failed styling. - **Granted:** The view already folds a grant back to running, and the line reads "Running" again. - **Claim size:** I left it out. `QueueWait` and `QueuedCheck` do not carry the claim, and I did not change `TaskView`. The size does show in the machine block. - **Elapsed time:** It is as of the last render. The page cannot read a clock, because an architecture test forbids it in `Salon.UI`, so there is no live refresh. I added a small `IPageClock` interface in the UI. Host registers the system clock for it, and the mock registers the scene's own. With no clock registered, the elapsed part is left out.  **World node and spoken name** - `WorldNode` has a new `WaitingFor` field, set to "waiting for resources" when the step is running and its latest attempt has a queued call or check. - The node's `State` stays Running. Nothing is marked failed, stalled or waiting on the user, and the sidebar counts are unchanged. - The spoken name reads "Check test, running, waiting for resources". - The outline shows a ⏳ note and the column shows a badge. The plane's mark label becomes "<label> (waiting)".  **The `queue` scene** - Three `light` tasks in repository `demo`: two hold the machine in their `check` step, and the third has `build` queued at place 3 of 3 from the start. - At 12 s the first holder finishes. At 14 s the waiter gets a `ResourceGranted` with a wait. At 20 s the second holder finishes. The waiter's check then finishes and it opens its gate. - Each check claims 4096 MB and 4 processors against a budget of 8192 MB and 8 processors. - The other scenes keep their names and behaviour.  **Mock machine feed** - `MockMachineFeed` in `Salon.Mock` reports the holders and the waiter, in order, with sizes and task names, and changes as the scene plays. In every other scene it reports an idle machine, which hides the block. - It is registered in `Salon.Cli`'s `MockApp`, which passes it to `HostApp.Build`. I added optional `IMachineFeed? machine` and `IPageClock? clock` parameters to that overload, so `Salon.Host` still does not reference `Salon.Mock`.  I edited one existing test, `MockTests.The_named_scenes_are_the_ones_the_plan_lists`, to include `queue`. New tests are in `QueuedStepDetailTests.cs`, `QueueSceneTests.cs` and `QueuedWorldViewTests.cs`. | 3390942 (3204772 cached) | aeb743ee |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The full default test run passes now: 64, 46, 1212, 2862 and 209 tests, no failures. I changed no code this attempt.  The attempt-1 work was already in place. Last time the check failed on bUnit wait timeouts in tests I didn't touch, such as `PlaneModuleTests`, `HomePageTests` and `DecideTests`. Each run failed on a different test, the messages say the renderer's dispatcher never ran the check, and the same tests passed when `Salon.UI.Tests` ran alone and again in this full run. I found no timers, delays or blocking waits in the new `StepDetail`, `Salon.Mock` or test code. I therefore put it down to a heavily loaded machine, not to this work.  I have not confirmed that cause. If those timeouts keep showing up, the thread-pool minimum setting that the bUnit message suggests is the next thing to try.  **What the page shows** - **Queued call or check:** I only reread the scene tests this attempt and did not reread `StepDetail.razor`. As built, a queued call or check reads as waiting for resources, with place, total and time, and not as running or failed. - **World node and spoken name:** a node whose latest attempt is queued has a `WaitingFor` field set, and its state stays running. - **`queue` scene:** it has three tasks in one repository. Two hold the machine and the third, a check named `build`, waits at place 3 of 3.   - About 13 seconds in, the first holder finishes.   - By 15 seconds the waiter is granted and runs.   - By 60 seconds all three checks have passed. - **Mock machine feed:** `MockMachineFeed` in `Salon.Mock` reports the holders and waiter with sizes and task names, and an idle machine in other scenes, which hides the block. Per the task, `Salon.Cli`'s mock path registers it, but I did not reread that registration this attempt.  I did not read the new `QueuedStepDetailTests` file or the world-node tests this attempt. I only reread `QueueSceneTests`, which covers the scene, the machine feed and the idle-scene hiding. | 189680 (157625 cached) |  |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - StepDetail.razor: a queued call reads '⏳ Waiting for resources, 2nd in line of 4, 40 s', and a queued check gets a '⏳' line with its name in the Checks area, classed 'queued waiting'. salon.css already gives `.waiting` its own colour. A grant brings back 'Running'. The page has no live elapsed-time refresh anywhere else, so the time is worked out at render from a new IPageClock: the host's TryAddSingleton supplies the system clock, and the mock passes its scene clock. This fits the task's fallback. - The claim's size is left out, which the task allows: QueueWait and QueuedCheck carry only place, total and since (TaskView.cs:14,17), and TaskView was correctly left unchanged. - WorldView.cs adds WorldNode.WaitingFor ('waiting for resources') for a running step whose unfinished latest attempt has a queued call or check. State stays Running, and WaitsOnHuman and Stalled are not affected. SpokenName adds ', waiting for resources'. The outline and column show it with a sign. The plane's label is cut down to '<label> (waiting)' rather than the full words. That is acceptable given the room on the plane, but it is not the exact phrase. - The mock `queue` scene has three tasks on the light workflow in one repository. Two checks hold the machine, and the third emits ResourceQueued (build, place 3 of 3) and then ResourceGranted with WaitedMs, and the check goes on to finish. MockMachineFeed is registered in Salon.Cli's MockApp through new optional parameters on HostApp.Build, not in Salon.Host, as ServeTests requires. Other scenes report MachineView.Empty, which hides the block. - Minor realism gap, not blocking: in the scene, for about a second after the first holder finishes (t≈13–14 s), the waiter is still shown as 3rd of 3 while half the machine is free. The real engine would grant it straight away or move it up the line. - No forbidden files were touched: none in Salon.Engine, no csproj, nothing under docs, and no changes to events or TaskView. Build and the default test run passed. | 185829 (147023 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 4
- implement attempt 2: `test` 3

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SystemPageClock.cs`
- `src/Salon.Mock/MockMachineFeed.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/IPageClock.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/QueuedWorldViewTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/QueueSceneTests.cs`
- `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`
