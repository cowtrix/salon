---
plan: SAL-PL-90
outcome: landed
approved: 2026-12-26T10:40:29Z
ended: 2026-12-26T20:23:09Z
branch: sal/pl-90
into: main
base: 19ee80fe2b4d93e3be62336f9104bcbeb0a92097
tokens: 8199898
budget: 10062000
---

# Plan SAL-PL-90

Landed: its last gate, h, landed in main. At that landing these waited on the person to be marked done: SAL-PL-90j.

## Steps

- **a** **Record a failed step.** A new `stepFailed` event in `src/Salon.Core/PlanRun.cs` records the step, the note, who and whether by command or page. `PlanState` keeps every failure in the order made. The latest failure of a step stands while the step is neither ticked nor dropped. A failure made since the last landing stops standing on `LandingRejected`. `PlanMarksDone` defines the act that fails a step. The act is refused wherever `HumanSteps.Refusal` refuses the mark, and for an empty note. The act makes no commit and withdraws no landing. The command is `salon plan fail <step> --note <text>`. No agent gets a tool that fails a step. `salon plan show` and `PlanSummary` give each failure with its note. For a landed plan `salon plan show` lists the failed steps apart from the steps that wait on the person. Marking a failed step done works as now. The step updates SAL-CN-7 ("Human steps and landing", "Finished"), SAL-CN-8 and `docs/salon/manual/commands.md`. A new `PlanStepFailTests`, after `PlanMarkDoneTests`, catches: a later step or gate that starts after a failure; a plan finished with a failed step; a step failed that could not be marked done; an earlier note lost when the step is failed again; and a failure still standing after its landing is reverted.
  Size: unmarked. SAL-TK-947 (656,170 weighted tokens): merged.
- **b** **The Desk is told of a failed step.** A standing failure of `SAL-PL-90a` is a `PlanEscalation` with the key `failed:<letter>:<seq>`, defined in `src/Salon.Core/Escalations.cs`. The escalation's text gives the step's address and words, the note as a quotation, and the earlier notes. `Escalations.With` gives such a key to the Desk at once. `OwnerNews.Pass` tells the Desk of the failure under `Escalations.DeskKey`, which gives the Desk a turn, for every approved plan that is not declined, whether or not the plan has an owner. The Desk's text for a failure asks for a task that mends the fault. When the Desk's turn ends, the escalation goes to the person, as other escalations do. `pass_up` in `DeskRoom` takes the failure's `about` for a landed plan too. A plan's owner, where there is one, is told once that the step failed and that nothing is asked of the owner, and gets no `pass_up` for the failure. `PlanEscalations`, `FolderTaskFeed`, `PlanView.EscalationsOf` and `EscalationWidgets` show the escalation, open on a landed plan too. The escalation that has come to the person is a pending item in the command bar, in the Desk's conversation, as `docs/salon/styles/layout.md` says under "Where each thing is read and answered". The column of the plan and of the step shows the escalation's title and who has it, as "The right-hand column" of `layout.md` says. `desk.md` and `owner.md` each gain what a failed step is. The step updates SAL-CN-3 ("In a plan") with the failed step as a kind of escalation that begins with the Desk and stands on a landed plan with no owner. The step also updates SAL-CN-7, SAL-CN-12 and `docs/salon/manual/server.md`. Tests with the simulated repository and the fake provider, after `OwnerNewsTests`, catch: a Desk given no turn for a failure on a landed plan; an owner asked to settle a failure; a second failure of a step that gives no new turn; and an escalation still shown after the step is marked done.
  Size: large. SAL-TK-954 (818,138 weighted tokens): merged.
- **c** **Fail step on the page.** `src/Salon.UI/Acts.cs` offers Fail step beside Complete step, with a note's field that appears once the act is pressed, as the rules of "The toolbar" in `docs/salon/styles/layout.md` say. `IPlanMoves` gains the move, `PlanMoves` makes it with the act of `SAL-PL-90a`, and `PairedPage` passes it on. `PlanStepView` carries a step's failures and notes. A step with a standing failure is not `YourTurn`, and keeps Complete step and Fail step. `src/Salon.Core/WorldView.cs` gives the node of such a step `NodeState.Failed`, so that the page draws the step with the mark it draws what failed with. In the column, on the step's view, the standing failure's note stands below the toolbar and is never folded, and the earlier notes are folded beneath the standing note. "The right-hand column" of `docs/salon/styles/layout.md` orders what waits on the person, then findings, then what is folded away, and never puts a failure only in a hint. On a landed plan a failed step stays in `PlanView.LeftToYou`, so the plan does not finish. The plan's "your steps" line in `WorldView.cs` and the "Landed, waiting on you" list in `PlanCommands.razor` leave a failed step out, and each names the failed steps apart, as "failed steps: c" and under a "Failed" heading. A scene of `src/Salon.Mock/Scenes.cs` gains a failed step. The act, the note's field and the notes are usable at 640 pixels wide and below. The author and the reviewer look at the scene at 390 pixels and at full width. The step updates SAL-CN-7, `docs/salon/manual/page.md` and "Reach from away" in `docs/salon/manual/server.md`. Tests after `PairedPageTests` and `PlanColumnTests` catch: a paired device refused the act; a failed step counted as the person's turn; a failed step of a landed plan drawn as waiting or named among "your steps"; and a failed step that can no longer be marked done.
  Size: large. SAL-TK-960 (982,838 weighted tokens): merged.
- **d** **Fail a step, and the Desk hears.** The person merges Fail step, on the page and as a command, and the Desk's turn on a failure. From then the person can fail a step, and the Desk can propose a task that mends the fault. The person marks the step done after trying again.
  Landed 2026-12-26T16:17:09Z.
- **e** **A mend is tied to its failed step.** The Desk's `propose_task` takes `mends`, the address of a step with a standing failure. `TaskProposed` in `src/Salon.Core/Desk.cs` defines the field. `mends` is refused for a step with no standing failure, together with `builds`, `rewrites` or `reshapes`, for a workflow that writes nothing, and while another proposal or task that mends the step is open. The proposal shows the person the step that the task mends, at a terminal and on the page. On the page the proposal is a pending item in the command bar, in the Desk's conversation, and the item's body names the step (`src/Salon.UI/World/Widgets/ProposalView.razor`), as `docs/salon/styles/layout.md` says under "Where each thing is read and answered" and "The command bar". While such a proposal is open, or the proposal's task is neither merged nor ended, the failure of `SAL-PL-90b` is not passed to the person as an escalation. A declined proposal or an ended task puts the escalation with the person. The server records a new `stepMended` event, with the step, the failure, the task and the commit, once the task is merged into the branch the plan lands into. A failure with a `stepMended` event is no longer an escalation. The Desk's text for a failure says to give `mends`. The step updates SAL-CN-3 ("In a plan") with when a failure's escalation is held back and when it ends. The step also updates SAL-CN-7, `server.md` and `page.md`. Tests after `DeskRoomTests` catch: a mend accepted for a step that has not failed; a person shown both the proposal and the escalation; a failure lost when the proposal is declined; a task merged and no mend recorded, on a plan with no owner; and a mend recorded twice.
  Size: large. SAL-TK-976 (1,219,437 weighted tokens): merged.
- **f** **A mended step is yours again.** A step whose standing failure has the `stepMended` event of `SAL-PL-90e` is `YourTurn` again, so `WaitRule` counts it as waiting on the person. `salon plan show` and the page say that the step is mended, with the task and the commit, and keep every earlier note readable. In the column the step's view says so below the toolbar, where the standing note of `SAL-PL-90c` stands, never folded ("The right-hand column" of `docs/salon/styles/layout.md`). The mended step shows the sign, count and group of what waits on the person ("The page" of `layout.md`). Complete step passes the step. Fail step records a new failure, which gives the Desk a new turn. A plan's owner, where there is one, is told of the mend once. A mended step is no longer drawn as failed, and a landed plan names the mended step among "your steps" again. The step updates SAL-CN-7, SAL-CN-8 and `page.md`. Tests catch: a mended step not counted as waiting on the person; a step failed again that still reads as mended; and the Desk not told of the earlier notes.
  Size: unmarked. SAL-TK-982 (505,270 weighted tokens): merged.
- **g** **Drop a failed step.** Drop step is offered only on a step with a standing failure, on the page and as `salon plan drop <step> --note <text>`, and a paired device may use Drop step. Drop step writes the `dropped` mark on the step in a commit, on the branch that a mark of done would be written on, and records a new event with the note. `src/Salon.Core/Plans.cs` defines how the mark is written. A drop on a landed plan is read from the log, as a mark is, and finishes the plan where nothing else is left. A dropped `human` step holds nothing: `PlanSchedule.Done`, the plan check (both refusals of `DroppedStep`, for `human` steps only), `OutsideMet` and `ProposalWaits` count a wait on it as met. A drop made since the last landing is undone by `LandingRejected`. The page sets the Drop step button last and apart in the toolbar and asks again. The step adds Drop step to both lines of "The toolbar" in `docs/salon/styles/layout.md` that name such acts: the act that ends the thing, last and apart, and the acts that ask again. No agent gets a tool for Drop step. The step also updates SAL-CN-7, SAL-CN-8, `commands.md`, `page.md` and `server.md`. Tests after `PlanMarkDoneTests` catch: a step dropped that had not failed; a landed plan not finished after its last step is dropped; a step after the dropped one that never starts; a document that the plan check refuses after a drop; and a drop refused to a paired device.
  Size: large. SAL-TK-986 (1,324,057 weighted tokens): merged.
- **h** **Mend, retry and drop.** The person merges the tie from a mend to its step, the step's return to be tried again, and Drop step.
  Landed 2026-12-26T20:23:09Z.
- **j** **Try failing a step on your phone.** Install the build and start the server again. On the next `human` step you try from your phone, press Fail step when something is wrong, and see that the Desk answers, that the Desk's proposal names the step and that the step comes back after the merge. Where no step is waiting, fail this step with a note that says it is a test, then mark this step done. A fault found in this trial is reported with Fail step on this step. Where Fail step itself is what does not work, say so to the Desk in conversation.
  Not done.

## Mends

- SAL-TK-950: merged.
- SAL-TK-966: merged.
- SAL-TK-970: merged.
- SAL-TK-987: merged.

## Landings

- 2026-12-26T16:10:49Z gate d: checks at 3fdf227be40e. Carried, not run there: 'build' passed at 3fdf227be40e (0 paths changed since); 'test' passed at 3fdf227be40e (0 paths changed since).
- 2026-12-26T16:13:59Z gate d: approved by cowtrix.
- 2026-12-26T16:17:09Z gate d: landed.
- 2026-12-26T20:01:21Z gate h: checks at ffbcac0a62b6. Carried, not run there: 'build' passed at ffbcac0a62b6 (0 paths changed since); 'test' passed at ffbcac0a62b6 (0 paths changed since).
- 2026-12-26T20:22:01Z gate h: approved by cowtrix.
- 2026-12-26T20:23:09Z gate h: landed.

## Carried after a task's merge

- 2026-12-26T11:47:16Z checks of task 20261226-2144-reviewed's merge at c46a7f9804e3. No check was run there. Carried: 'build' passed at 84a9e4070f80 in task 20261226-2144-reviewed's check step (2 paths changed since); 'test' passed at 84a9e4070f80 in task 20261226-2144-reviewed's check step (2 paths changed since).
- 2026-12-26T12:17:30Z checks of task 20261226-2248-reviewed's merge at 31b056268125. No check was run there. Carried: 'build' passed at 981cbb3e433a in task 20261226-2248-reviewed's check step (2 paths changed since); 'test' passed at 981cbb3e433a in task 20261226-2248-reviewed's check step (2 paths changed since).
- 2026-12-26T13:39:02Z checks of task 20261226-2325-reviewed's merge at 42307ddda72d. No check was run there. Carried: 'build' passed at ca2346a2db73 in task 20261226-2325-reviewed's check step (2 paths changed since); 'test' passed at ca2346a2db73 in task 20261226-2325-reviewed's check step (2 paths changed since).
- 2026-12-26T14:45:52Z checks of task 20261227-0046-reviewed's merge at d200dd8f7b9a. No check was run there. Carried: 'build' passed at 4fe5ac76b50a in task 20261227-0046-reviewed's check step (2 paths changed since); 'test' passed at 4fe5ac76b50a in task 20261227-0046-reviewed's check step (2 paths changed since).
- 2026-12-26T15:17:18Z checks of task 20261227-0147-reviewed's merge at 78b51a120652. No check was run there. Carried: 'build' passed at 38837da088cf in task 20261227-0147-reviewed's check step (2 paths changed since); 'test' passed at 38837da088cf in task 20261227-0147-reviewed's check step (2 paths changed since).
- 2026-12-26T15:40:46Z checks of task 20261227-0218-reviewed's merge at 95a6f6324a2b. No check was run there. Carried: 'build' passed at da86341c5377 in task 20261227-0218-reviewed's check step (2 paths changed since); 'test' passed at da86341c5377 in task 20261227-0218-reviewed's check step (2 paths changed since).
- 2026-12-26T17:43:52Z checks of task 20261227-0323-reviewed's merge at 3669882a5fab. No check was run there. Carried: 'build' passed at 422d158840f8 in task 20261227-0323-reviewed's check step (2 paths changed since); 'test' passed at 422d158840f8 in task 20261227-0323-reviewed's check step (2 paths changed since).
- 2026-12-26T18:17:23Z checks of task 20261227-0446-reviewed's merge at 263603cabec4. No check was run there. Carried: 'build' passed at fd6f9455dd21 in task 20261227-0446-reviewed's check step (2 paths changed since); 'test' passed at fd6f9455dd21 in task 20261227-0446-reviewed's check step (2 paths changed since).
- 2026-12-26T19:36:53Z checks of task 20261227-0521-reviewed's merge at b35806c115f1. No check was run there. Carried: 'build' passed at c76e95df5a20 in task 20261227-0521-reviewed's check step (2 paths changed since); 'test' passed at c76e95df5a20 in task 20261227-0521-reviewed's check step (2 paths changed since).
- 2026-12-26T19:46:35Z checks of task 20261227-0637-reviewed's merge at ffbcac0a62b6. No check was run there. Carried: 'build' passed at 91a5a732427f in task 20261227-0637-reviewed's check step (2 paths changed since); 'test' passed at 91a5a732427f in task 20261227-0637-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

8,199,898 of 10,062,000 weighted tokens used: 6,139,426 by its tasks, 2,060,472 by its owner's turns.
- Approved with 10,062,000 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Core/PlanRun.cs.
- main conflicted with the plan's branch in docs/salon/manual/commands.md, src/Salon.Core/Texts/desk.md.
- main conflicted with the plan's branch in src/Salon.Engine/OwnerNews.cs.
- main conflicted with the plan's branch in src/Salon.Engine/Factories.cs.

By task, as each task's log shows it:

- SAL-TK-947: refused 2, waited 1, review finding 1.
- SAL-TK-950: waited 1.
- SAL-TK-954: waited 1, review finding 1, compressed 1.
- SAL-TK-960: refused 1, waited 1, review finding 1, compressed 1.
- SAL-TK-966: waited 1.
- SAL-TK-970: waited 1.
- SAL-TK-976: refused 1, waited 1, review finding 1, compressed 1.
- SAL-TK-982: waited 1, review finding 1, said 1.
- SAL-TK-986: refused 3, waited 1, review finding 1, compressed 1.
- SAL-TK-987: review finding 1.

Said by agents, in their own words:

- SAL-TK-982 implement attempt 1:
  > `look` on a mock scene pictured the first path of a call before the world had filled: the "waiting on you" count read 3 there and 5 on the second path, which looked like a bug in my change. Cost about four extra looks to rule out. A look that waits for the mock world to settle would have spared it.
