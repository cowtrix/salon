---
plan: SAL-PL-110
outcome: landed
approved: 2026-12-29T01:53:58Z
ended: 2026-12-31T06:23:37Z
branch: sal/pl-110
into: main
base: e858e0e7fdc3f0b6eca856a95b24075470c952a4
tokens: 2144230
budget: 2415887
---

# Plan SAL-PL-110

Landed: its last gate, b, landed in main. At that landing these waited on the person to be marked done: SAL-PL-110c.

## Steps

- **a** **Proposals link to their work.** `ProposalWidget` in `IWorldFeed.cs` gains the repository, the task's address, the address of the plan the task writes, and for each awaited address what opens that address: a task's id, or the agent and item of a proposal not started. `Widget(...)` in `DeskFeed.cs` fills each from salon's records, looks up tasks in `Tasks` and `Archived`, and takes nothing from an agent's words. `TaskView.cs` gains `WritesPlan`, and `TaskRecord.CurrentVersion` is raised. One component under `src/Salon.UI/Components/` draws each link. A task or plan step with a node opens that node in the column, also where the node is already selected. From a page with no column the link goes to the default skin, as `CommandBar.Details` does. In a narrow window the press closes and unpins the bar's panel. An archived task links to its task page, and a task that no feed holds is plain text. A plan that the task writes anew is left out while the plan has no node, and the plan's link appears when the world gains the node, without a reload. `ProposalView.razor` puts the task and plan links in `Stated` and drops the raw id from `Said` and from the body. For a started rewriting proposal, `Stated` names every plan of `Rewrites` as "The author's choices" says, the card drops the `Rewrites` fact, and the widget's plan address is not drawn a second time. The addresses of a waiting or held proposal stand in `Stated` as "The author's choices" says, and the badge of a waiting proposal reads "Waiting on". Each address under `Mends`, `Builds` and `Rewrites` is a link where the world has the node, and plain text otherwise. Pressing a link neither opens nor folds the card, and no button stands inside a button. The addresses stand next to the badge at desk width and on the phone, wrap without overflow, and are large enough to press on the phone. Add the scene `proposal-links` to `Scenes.cs`, with what `MockWorld.Propose` needs: an approved proposal with a task, one with a task and its plan, one with a task that rewrites two plans, one that waits on a task and on a proposal, and one whose task is archived. Component tests copy `ProposalViewTests.cs`. The tests catch a link missing from the folded line or from the opened card, a link that folds or opens the card when pressed, a press that does not open the task or plan, an archived task's link that opens nothing, a removed task drawn as a link, a task link on a proposal that is open, declined, withdrawn or dropped, a plan link that does not appear when the plan arrives, and a rewriting proposal that writes a plan's address twice or leaves a second plan off the folded line. The feed test copies `A_waiting_proposal_shows_what_it_awaits…` in `tests/Salon.Host.Tests/DeskTests.cs`, and catches a widget with no task address, a planning task with no plan, and an awaited proposal that opens the wrong thing. In `layout.md`, change the rule "Every pending item has one shape" to say where the links stand, and change the rule "Work that a fork holds says "Held by"", which says that the badge "Waiting on" names the fork. In `page.md`, say what the links do, add `proposal-links` to the scene list, and keep two passages true: "A proposal approved to wait" and "Work that a fork holds says so", which also says that the badge names the fork. Look at `proposal-links`, `waiting-proposals` and `long-conversation` at 390 by 844 and at 1280 by 720.
  Size: large. SAL-TK-1145 (1,259,726 weighted tokens): merged.
- **b** **Land the links on proposals.** Judge from the account whether a proposal's links may land.
  Landed 2026-12-31T06:23:37Z.
- **c** **Look at proposal links.** Look at the scene `proposal-links` at desk width, with `serve --mock proposal-links`. Then, on the installed build, open the Desk's conversation at desk width and on the phone. Press the task link and the plan link of an approved proposal on its folded line, and check that the right thing opens. The conversation in the bar follows the selection, so go back to the Desk's conversation and check that the card is still folded. Check that each link is large enough to press and that no line overflows. Record a bad result with Fail step.
  Not done.

## Mends

- SAL-TK-1170: merged.
- SAL-TK-1196: merged.
- SAL-TK-1205: merged.

## Landings

- 2026-12-30T16:38:29Z gate b: checks at ea1b34c6fb46. Carried, not run there: 'build' passed at ea1b34c6fb46 (0 paths changed since); 'test' passed at ea1b34c6fb46 (0 paths changed since).
- 2026-12-31T00:32:16Z gate b: approved by cowtrix.
- 2026-12-31T02:47:26Z gate b: checks at 09a64ea115e5. Carried, not run there: 'build' passed at 09a64ea115e5 (0 paths changed since); 'test' passed at 09a64ea115e5 (0 paths changed since).
- 2026-12-31T03:17:09Z gate b: approved by cowtrix.
- 2026-12-31T06:22:46Z gate b: checks at 7ea80ecb41e9. Carried, not run there: 'build' passed at 7ea80ecb41e9 (0 paths changed since); 'test' passed at 7ea80ecb41e9 (0 paths changed since).
- 2026-12-31T06:23:37Z gate b: landed.

## Carried after a task's merge

- 2026-12-30T13:29:41Z checks of task 20261229-1255-reviewed's merge at f36293bc49ef. No check was run there. Carried: 'build' passed at f56e4e50f1c1 in task 20261229-1255-reviewed's check step (2 paths changed since); 'test' passed at f56e4e50f1c1 in task 20261229-1255-reviewed's check step (2 paths changed since).
- 2026-12-31T02:25:02Z checks of task 20261231-1241-reviewed's merge at 09a64ea115e5. No check was run there. Carried: 'build' passed at 25e2829fa31d in task 20261231-1241-reviewed's check step (2 paths changed since); 'test' passed at 25e2829fa31d in task 20261231-1241-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

2,144,230 of 2,415,887 weighted tokens used: 1,634,584 by its tasks, 509,646 by its owner's turns.
- Approved with 2,415,887 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md, src/Salon.Host/DeskFeed.cs.

By task, as each task's log shows it:

- SAL-TK-1145: refused 1, waited 1, review finding 1, compressed 1, said 1.
- SAL-TK-1170: waited 1, review finding 1.
- SAL-TK-1196: refused 1, waited 1, review finding 1.
- SAL-TK-1205: waited 1.

Said by agents, in their own words:

- SAL-TK-1145 implement attempt 1:
  > A test run of one test waited over 5 minutes in line for the machine's memory and processors, and had to be called again. On a 30-minute step that is a large share. A short single-test run that may go ahead of whole runs would have spared it.
