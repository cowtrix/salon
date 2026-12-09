---
plan: SAL-PL-19
outcome: finished
approved: 2026-12-04T13:09:47Z
ended: 2026-12-09T12:08:23Z
branch: sal/pl-19
into: main
base: d31f3ae6a32d5c637b447bbfeba766a6933b1b03
tokens: 6559693
budget: 7288701
---

# Plan SAL-PL-19

Finished: its last gate, s, landed in main.

## Steps

- **a** **The page's work is timed.** A test under `tests/` builds a large world (fifty live tasks, three hundred agents, a plan of forty steps), times `FolderTaskFeed.Refresh`, `WorldView.Of` and `PlaneLayout.Of` over it, and writes the three times to the test's output; the step's result states the times and which of the three is slow enough to be felt.
  Size: small. SAL-TK-198 (188,285 weighted tokens): merged.
- **b** **What the times show is mended.** The slow work that `SAL-PL-19a` names, timed again over the code as `SAL-PL-19r` leaves the code, is moved off the page's drawing or made cheaper under `src/Salon.Host`, `src/Salon.Core` or `src/Salon.UI`, with a test that shows each mend holds.
  Dropped.
- **c** **Nothing waits on a refresh.** In `src/Salon.Host`, `FolderTaskFeed.ChangeAsync` and `RecordAsync` find the archive without taking `_gate`; `FolderTaskFeed` gains a request for a refresh that returns at once, and a request made during a refresh causes one more; `FreshCommands` and the wiring of `PlanMoves` in `HostApp.cs` use the request; `FreshCommands` runs each inner command, with its file reads and writes, off the caller's thread. Tests show that each of those calls returns while a refresh is held open, and that the change reaches the feed afterwards.
  Size: unmarked. SAL-TK-224 (251,008 weighted tokens): merged.
- **d** **Usage is drawn from held values.** In `src/Salon.Host`, what `UsageFeed`, `UnchangedPassFeed` and `ITaskCommands.Workflows` give is read in the background, held, and raised as a change when different; a call from the page reads no file and lists no folder. Tests show that a changed file is not seen by a call alone and is seen after the background read.
  Size: unmarked. SAL-TK-228 (338,219 weighted tokens): merged.
- **e** **A sent move shows at once.** `src/Salon.UI` defines one held model of moves sent and not yet answered, keyed by what each move is on; `DecideCommands`, `InterveneCommands`, `AllowMore`, `StartTask`, `ArchiveControl`, `PlanMoveState` and the send and answer of `ConversationView` record a move there before awaiting, show "Sent" and refuse a second send, still do so after the person selects something else and returns, and show salon's refusal when one comes. A message sent in a conversation is listed at once as sent. UI tests hold the command open and check each. The `serve --mock` scene `quiet-task` shows the state, with a mock command in `src/Salon.Mock` that answers late.
  Size: large. SAL-TK-232 (675,682 weighted tokens): merged.
- **f** **Scenes for these observations.** `src/Salon.Mock/Scenes.cs` gains a scene `plan-tree` (a plan where steps c and d each come after a and b, a step that skips a row, a step with exactly one task, a step with none, and a gate) and a scene `long-text` (a long Markdown task description, role, step result and escalation). A test checks that both are listed and hold what is named here.
  Size: small. SAL-TK-225 (251,631 weighted tokens): merged.
- **g** **Plan steps stand in a tree.** `PlanScene` in `src/Salon.UI/Plane` places steps in rows from the top down by depth, orders each row to lessen crossings, sets a step under the middle of what the step comes after, keeps the gate last, and moves the flow proxies to the top and bottom. Layout tests check that a later step is lower, that no two marks overlap, and that links which can be drawn without crossing do not cross. Shown by the scenes `plan-tree` and `plans`.
  Size: large. SAL-TK-226 (310,891 weighted tokens): merged.
- **h** **Arrows join at a shared gate.** A router in `src/Salon.UI/Plane` draws links between steps at right angles: targets that come after the same set of steps share one bar and one trunk, which then splits to each target; no line runs through a mark; lines of different groups do not lie on one another; each link can still be selected. Layout tests check the four links of c and d after a and b, and the row-skipping link. Shown by `plan-tree`.
  Size: large. SAL-TK-231 (301,619 weighted tokens): merged.
- **j** **Dependencies show as proxies.** `PlanStepView` in `src/Salon.Core/PlanView.cs` keeps waits on steps of other plans, and `WorldView` links them; `PlaneLayout.PlaceProxies` in `src/Salon.UI/Plane` stands, in a step's scene and in the scene of a step's task, a proxy for each step that the step comes after (above) and each step that comes after the step (below), and in a plan's scene a proxy for each step of another plan that is waited on. Core and layout tests check each. `plan-tree` in `src/Salon.Mock` gains the second plan.
  Size: unmarked. SAL-TK-237 (734,731 weighted tokens): merged.
- **k** **The owner stands atop the plan.** `src/Salon.UI/Plane` draws a mark labelled "Owner" at the top middle of an approved plan's square, clear of the plan's name and of every step and proxy, showing whether the owner is taking a turn or waits on the person; selecting the mark selects the plan. A plan with no owner has no mark. Layout and component tests check this. Shown by `plan-tree`.
  Size: unmarked. SAL-TK-241 (580,553 weighted tokens): merged.
- **m** **One task skips the step scene.** In `src/Salon.UI/WorldSession.cs`, choosing a step that holds exactly one task selects the task, leaving that task goes to the plan, and a step with none or several is as now; `World/WorldColumn.razor` shows the step's title, text and moves above such a task; an address that names such a step opens the task. Session and component tests check each, including a step that gains a second task while shown. Shown by `plan-tree`.
  Size: unmarked. SAL-TK-242 (497,707 weighted tokens): merged.
- **n** **The queue shows the command.** `ResourceRequest` and `QueueEntry` in `src/Salon.Engine/ResourceQueue.cs` gain an optional command, which `StepTools.cs` and `PlanBranches.cs` fill with the command line to be run; `MachineFeed` and `MachineEntry` carry the command to `MachineBlock.razor`, which heads running claims "Active" and shows each one's command, cut in the row and whole in the tip. Tests check that the command is written, that a queue file without one still reads, and what the block shows. `src/Salon.Mock` gives the claims of `half-held` commands.
  Size: unmarked. SAL-TK-236 (200,947 weighted tokens): merged.
- **p** **Long text opens in a modal.** `src/Salon.UI/Components` defines one component that shows the first line of a long text with an "Open" button, and a modal that renders the whole through `MarkdownText`, shows text past its limit as characters, closes on Escape or "Close", and returns focus to the button. A short single line is shown in place through `MarkdownText`. `TaskDetail`, `StepDetail` (role, result, decision reason, said text), `RecordsView` (summary, outcome), `ProposalView` (description, reason), `PlanCommands` (landing text, a change's reason) and `World/WorldColumn.razor` (step text, escalation text) use the component. Component tests check each place and that an agent's HTML stays characters. Shown by `long-text`.
  Size: large. SAL-TK-243 (498,679 weighted tokens): merged.
- **q** **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. `TooltipService.cs` is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
  Size: large. SAL-TK-244 (469,580 weighted tokens): merged. SAL-TK-245 (8,686 weighted tokens): ended unmerged. It was declined. SAL-TK-248 (64,268 weighted tokens): merged.
- **q.1** **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. The `TooltipService` class is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
  Done, and by no task of the plan.
- **q.2** **The emptied file goes.** `src/Salon.UI/TooltipService.cs`, now empty, is deleted.
  SAL-TK-245: ended unmerged. It was declined. SAL-TK-248: merged.
- **r** **Tips show structured facts.** Plane marks and proxies in `src/Salon.UI/Plane` (address or name, state, tokens, what is waited on), the claims of `MachineBlock.razor` (task, step, command, memory, processors, since), `UsageMeter` and `MachineMeter` (used, limit, left) and the steps listed in `World/WorldColumn.razor` (state, tasks, waits on) give titled tips with the value that `SAL-PL-19q` defines; a fact that is not known has no row. SVG `<title>` stays as the spoken name. Component tests check the rows. Shown by `plan-tree` and `half-held`.
  Size: unmarked. SAL-TK-249 (367,931 weighted tokens): merged.
- **s** **The page as observed is looked at.** Every test passes, and the person looks at the scenes `plan-tree`, `plans`, `half-held`, `quiet-task` and `long-text` against the words quoted above.
  Landed 2026-12-09T12:08:23Z.

## Landings

- 2026-12-09T12:08:19Z gate s: approved by cowtrix.
- 2026-12-09T12:08:23Z gate s: landed.

## Carried after taking in

- 2026-12-05T04:57:22Z checks at 5b44227d2f61. No check was run there. Carried: 'build' passed at bc89ea1858fb (1 path changed since); 'test' passed at bc89ea1858fb (1 path changed since).
- 2026-12-09T10:54:02Z checks at b6e3e6ab7d3a. No check was run there. Carried: 'build' passed at b50805165905 (3 paths changed since); 'test' passed at b50805165905 (3 paths changed since).

## Changes

- 2026-12-09T10:20:21Z change 1 proposed: Salon starts no plan step; b's work is written as a plan of its own, so b is dropped and gate s now comes after r.
  - Dropped: - [ ] [[b]] {after a, r; plan} **What the times show is mended.** The slow work that `SAL-PL-19a` names, timed again over the code as `SAL-PL-19r` leaves the code, is moved off the page's drawing or made cheaper under `src/Salon.Host`, `src/Salon.Core` or `src/Salon.UI`, with a test that shows each mend holds.
  - Added: - [ ] [[q.1]] **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. The `TooltipService` class is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
  - Added: - [ ] [[q.2]] **The emptied file goes.** `src/Salon.UI/TooltipService.cs`, now empty, is deleted.
  - Changed s, which was: - [ ] [[s]] {after b; gate} **The page as observed is looked at.** Every test passes, and the person looks at the scenes `plan-tree`, `plans`, `half-held`, `quiet-task` and `long-text` against the words quoted above.
  - and would be: - [ ] [[s]] {after r; gate} **The page as observed is looked at.** Every test passes, and the person looks at the scenes `plan-tree`, `plans`, `half-held`, `quiet-task` and `long-text` against the words quoted above.
- 2026-12-09T10:53:22Z change 1: approved by cowtrix.

## Escalations

- Task `SAL-TK-245` (Delete emptied TooltipService file): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: This step cannot delete a file. It has no shell, and its tools (Read, Write, Edit, Glob, Grep and salon's tools) can create or change files but not remove them. `src/Salon.UI/TooltipService.cs` is still in the worktree, and a search finds no use of `TooltipService` under `s…" It changed no files. It used 8686 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "No task here can delete a file (no shell or delete tool), so a new brief won't help. Someone must delete the empty src/Salon.UI/TooltipService.cs on branch sal/pl-19; nothing under src/ or tests/ names the class. Part q.2 of SAL-PL-19 is only that deletion. I have not retried."
  The Desk passed it up, saying: "Delete src/Salon.UI/TooltipService.cs on sal/pl-19 by hand; don't retry first. Salon's authors have only Read, Glob, Grep, Edit and Write, so none can delete a file: a gap in salon, not in this plan. Then update SAL-TK-245 and retry it so its author ticks q.2. The Desk's reply gives the commands."
- The plan has used 6407596 weighted tokens of its budget of 6288701: 5590595 by its tasks and 817001 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "Plan SAL-PL-19 used 6398196 of 6288701 tokens. Step r is briefed but cannot start; b and gate s follow. I have no tool to raise the budget (propose_change tokens would add it). Please raise it with `salon plan budget`."

## Budget

6,559,693 of 7,288,701 weighted tokens used: 5,740,417 by its tasks, 819,276 by its owner's turns.
- Approved with 6,288,701 weighted tokens by cowtrix.
- 1,000,000 weighted tokens added by the Desk.

## Friction

- Task SAL-TK-245 ended unmerged.
- The budget was added to by the Desk.

By task, as each task's log shows it:

- SAL-TK-198: review finding 1.
- SAL-TK-224: broke off 1, review finding 1.
- SAL-TK-225: waited 1, review finding 1.
- SAL-TK-226: waited 1, review finding 1.
- SAL-TK-228: broke off 1, review finding 1.
- SAL-TK-231: review finding 1.
- SAL-TK-232: waited 1, review finding 1.
- SAL-TK-236: review finding 1.
- SAL-TK-237: refused 2, broke off 1, nothing new 1, waited 1, review finding 1.
- SAL-TK-241: refused 1, nothing new 1, review finding 1.
- SAL-TK-242: refused 1, review finding 1.
- SAL-TK-243: refused 1, review finding 1.
- SAL-TK-244: refused 1, review finding 1, said 1.
- SAL-TK-245: waited 1, stopped 1.
- SAL-TK-248: review finding 1.
- SAL-TK-249: review finding 1.

Said by agents, in their own words:

- SAL-TK-244 implement attempt 1:
  > No tool deletes a file. The step required removing src/Salon.UI/TooltipService.cs; it could only be emptied, so the plan step had to be split and someone must still delete it. A delete-file tool would have spared this.
