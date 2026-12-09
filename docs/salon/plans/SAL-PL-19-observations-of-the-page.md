# Observations of the page, 2026-12-04

The page draws from what is already held, shows a move the moment the move is made, and the plan view,
the machine queue, tips and long text change as the person asked.

The human, 2026-12-04: "Web UX Performance: worth a pass. Make sure we are running an asynchronous
display over a model, not waiting for things to happen"

The human, 2026-12-04: "Plan View:
- We should rearrange the plan view to be a vertical tree, and focus more on the layout so that:
  - Arrows do not overlap whenever possible
  - When a group of tasks depends on another group of tasks (e.g. C depends on A and B, D depends on A and B) the arrows should join together before splitting back off to their target, to show the gated nature (like a tree bracket graph)
- Show proxies for dependent tasks/steps
- Show the plan owner agent in the plane view (shown at top of square, as opposed to center of desk circle)
- When a step contains only one task, skip the step scene and go straight to the task"

The human, 2026-12-04: "Resource Queue Display
- Rename "Holding" to "Active"
- Show running command"

The human, 2026-12-04: "Tooltip system:
- Inconsistent usage, and could be extended to show deeper and more structured data"

The human, 2026-12-04: "General UX pattern: showing long paragraphs of text in the base layer UX is unwieldy (e.g. task descriptions, long role briefs). We're also inconsistent in our markdown -> html formatting. For these long strings we should open up a "text" modal for dedicated viewing."

Territory: src/**, tests/**

## What is there already

Performance:

- `Salon.Host/FolderTaskFeed.cs` refreshes in the background every 500 ms, and the page reads a held
  snapshot. A refresh holds `_gate` while reading task folders, plan logs, `salon.json`, spending logs
  and git. `ChangeAsync` and `RecordAsync` take the same `_gate`, through the private `Archive`, on the
  caller's thread, so a page asking for a diff or a record waits for a running refresh.
- `Salon.Host/FreshCommands.cs` calls `FolderTaskFeed.Refresh()` after most commands, on the thread the
  command's answer comes back on. That refresh reads files and runs git, and may also wait 5 s for
  repositories being looked for. The circuit is held meanwhile.
- `Salon.Host/PlanMoves.cs` runs moves off the circuit, but answers only after the same refresh.
- `Salon.Cli/TaskLauncher.cs` reads configuration and writes files before its first await, then waits up
  to a minute for the started process to say it drives. `Salon.Cli/MachineCommands.cs` reads the
  repository list, writes the archive and changes the list on the caller's thread.
  `TaskLauncher.Workflows` lists a folder each time it is asked.
- `Salon.Host/UsageFeed.cs` reads configuration and the allowed spending while the usage page draws.
  `Salon.Host/UnchangedPassFeed.cs` reads its store each time the page draws.
- Click handlers await the move in `Salon.UI/Components`: `DecideCommands.razor`, `AllowMore.razor`,
  `StartTask.razor`, `InterveneCommands.razor`, `ArchiveControl.razor`, `PlanMoveState.cs`, and
  `Salon.UI/World/ConversationView.razor`. Buttons are disabled until the answer. Nothing held outside
  the component says that a move was sent.
- `Salon.UI/TaskWorldFeed.cs` maps the world in memory when first read after a change, and
  `Salon.UI/Plane/Plane.razor` lays the scene out again on each new world. Their cost is not known
  without measuring.

The plan view:

- `PlaneLayout.PlanScene` in `Salon.UI/Plane/PlaneLayout.cs` places steps in columns, left to right, by
  depth over `LinkKind.ComesBefore`. `Plane.razor` draws each link as its own bend, so arrows cross and
  lie over one another and over marks.
- `PlaneLayout.PlaceProxies` stands a proxy for the far end of a link with one end in the scene. The
  thing the scene is inside has no mark, so a step's or a task's scene shows nothing of what the step
  waits on. `PlanView` in `Salon.Core/PlanView.cs` keeps only the `after` entries of the same plan, so a
  step of another plan that is waited on reaches neither the world nor the page.
- A plan's scene has no mark for the plan's owner. The Desk stands at the centre of a repository's
  circle.
- `WorldSession.Scope` and `WorldSession.Leave` in `Salon.UI/WorldSession.cs` make any step with a child
  the scene, so a step with one task shows that task alone in a ring.

The machine:

- `Salon.UI/Components/MachineBlock.razor` heads the claims "Holding" and "Waiting".
- `QueueEntry` and `ResourceRequest` in `Salon.Engine/ResourceQueue.cs` do not record a command. Claims
  are made in `Salon.Engine/StepTools.cs` and `Salon.Engine/PlanBranches.cs`, which both know the
  command. `MachineEntry` in `Salon.UI/IMachineFeed.cs` has no field for one.

Tips:

- Most tips are a plain string in `data-tip`, read by `Salon.UI/wwwroot/tooltip.js` in the browser. Some
  places add a hidden span with the same words and `aria-describedby`, others do not. `UsageMeter` and
  `MachineMeter` take a `Tip` parameter. `TaskGraph.razor` and `Plane/PlaneMark.razor` use an SVG
  `<title>` as spoken text. `Salon.UI/TooltipService.cs`, which gives a tip from code, is called only by
  its own plumbing.

Long text:

- `Salon.UI/Components/MarkdownText.cs` is the only Markdown renderer. It shows an agent's HTML as
  characters and is used by `World/ConversationView.razor` and for the reason in
  `World/Widgets/ProposalView.razor`.
- Prose is shown raw: the description in `TaskDetail.razor` and `ProposalView.razor`; the role, result,
  decision reason and said text in `StepDetail.razor`; the summary and outcome in `RecordsView.razor`;
  step text and escalation text in `World/WorldColumn.razor`; landing text and a change's reason in
  `PlanCommands.razor`.

## Decided

- The plan view is a vertical tree; arrows do not overlap whenever possible; arrows of a group that
  depends on a group join before splitting. The human, 2026-12-04: "(like a tree bracket graph)".
- Dependent tasks and steps show as proxies, and the plan's owner shows at the top of the plan's square.
  The human, 2026-12-04: "shown at top of square, as opposed to center of desk circle".
- A step with one task goes straight to the task.
- "Holding" is renamed "Active", and the running command is shown.
- Long strings open in a modal. The human, 2026-12-04: "we should open up a "text" modal for dedicated
  viewing".

## The author's choices

- One plan, not two. The plan view's steps share only the mock project, the world column and the world's
  model with the others, so ordering within one plan is enough.
- The mends that the timing calls for come after the other steps, so that they are made to the code as
  those steps leave it.
- A sent move is shown as sent, never as done: the page does not guess an outcome that salon may refuse.
  This rests on the person's "asynchronous display over a model".
- A command's answer no longer waits for the feed to be read again. The page may show the answer a
  moment before the change, which the sent state covers.
- The running command is the command line salon runs, cut in the row and whole in the tip. This rests on
  "Show running command".
- Arrows are routed at right angles with shared bars, because a bracket graph is drawn so.
- The owner's mark stands only on a plan that has an owner. Selecting the mark selects the plan, which
  is already how the owner is talked to.
- `TooltipService` goes, since nothing gives a tip from code.
- `MarkdownText` stays the one renderer, because it already refuses an agent's HTML.
- Logs, diffs, check output and conversations stay as they are.

## Open

- **Choice 67 of SAL-TK-194: what a structured tip holds.** Written on option a. Holds up
  `SAL-PL-19q` and `SAL-PL-19r`.
- **Choice 68 of SAL-TK-194: which long texts open the modal.** Written on option a. Holds up
  `SAL-PL-19p`.
- **Choice 69 of SAL-TK-194: what the column shows for a step with one task.** Written on option a.
  Holds up `SAL-PL-19m`.

## The words

- "Active", the heading over the claims that run.
- "Sent", beside a move that salon has not yet answered.
- "Open", the button that opens a long text.
- "Close", the button that closes the modal.
- "Owner", the label of the owner's mark.

## Steps

- [x] [[a]] {by SAL-TK-198; small} **The page's work is timed.** A test under `tests/` builds a large world (fifty live tasks, three hundred agents, a plan of forty steps), times `FolderTaskFeed.Refresh`, `WorldView.Of` and `PlaneLayout.Of` over it, and writes the three times to the test's output; the step's result states the times and which of the three is slow enough to be felt.
- [ ] [[b]] {after a, r; plan, dropped} **What the times show is mended.** The slow work that `SAL-PL-19a` names, timed again over the code as `SAL-PL-19r` leaves the code, is moved off the page's drawing or made cheaper under `src/Salon.Host`, `src/Salon.Core` or `src/Salon.UI`, with a test that shows each mend holds.
- [x] [[c]] {after SAL-PL-18b, SAL-PL-18r; by SAL-TK-224} **Nothing waits on a refresh.** In `src/Salon.Host`, `FolderTaskFeed.ChangeAsync` and `RecordAsync` find the archive without taking `_gate`; `FolderTaskFeed` gains a request for a refresh that returns at once, and a request made during a refresh causes one more; `FreshCommands` and the wiring of `PlanMoves` in `HostApp.cs` use the request; `FreshCommands` runs each inner command, with its file reads and writes, off the caller's thread. Tests show that each of those calls returns while a refresh is held open, and that the change reaches the feed afterwards.
- [x] [[d]] {after c; by SAL-TK-228} **Usage is drawn from held values.** In `src/Salon.Host`, what `UsageFeed`, `UnchangedPassFeed` and `ITaskCommands.Workflows` give is read in the background, held, and raised as a change when different; a call from the page reads no file and lists no folder. Tests show that a changed file is not seen by a call alone and is seen after the background read.
- [x] [[e]] {after d, f, SAL-PL-14e, SAL-PL-18g; by SAL-TK-232; large} **A sent move shows at once.** `src/Salon.UI` defines one held model of moves sent and not yet answered, keyed by what each move is on; `DecideCommands`, `InterveneCommands`, `AllowMore`, `StartTask`, `ArchiveControl`, `PlanMoveState` and the send and answer of `ConversationView` record a move there before awaiting, show "Sent" and refuse a second send, still do so after the person selects something else and returns, and show salon's refusal when one comes. A message sent in a conversation is listed at once as sent. UI tests hold the command open and check each. The `serve --mock` scene `quiet-task` shows the state, with a mock command in `src/Salon.Mock` that answers late.
- [x] [[f]] {after SAL-PL-14e, SAL-PL-15f, SAL-PL-18f, SAL-PL-18g; by SAL-TK-225; small} **Scenes for these observations.** `src/Salon.Mock/Scenes.cs` gains a scene `plan-tree` (a plan where steps c and d each come after a and b, a step that skips a row, a step with exactly one task, a step with none, and a gate) and a scene `long-text` (a long Markdown task description, role, step result and escalation). A test checks that both are listed and hold what is named here.
- [x] [[g]] {after f; by SAL-TK-226; large} **Plan steps stand in a tree.** `PlanScene` in `src/Salon.UI/Plane` places steps in rows from the top down by depth, orders each row to lessen crossings, sets a step under the middle of what the step comes after, keeps the gate last, and moves the flow proxies to the top and bottom. Layout tests check that a later step is lower, that no two marks overlap, and that links which can be drawn without crossing do not cross. Shown by the scenes `plan-tree` and `plans`.
- [x] [[h]] {after g; by SAL-TK-231; large} **Arrows join at a shared gate.** A router in `src/Salon.UI/Plane` draws links between steps at right angles: targets that come after the same set of steps share one bar and one trunk, which then splits to each target; no line runs through a mark; lines of different groups do not lie on one another; each link can still be selected. Layout tests check the four links of c and d after a and b, and the row-skipping link. Shown by `plan-tree`.
- [x] [[j]] {after h, c, n, SAL-PL-18b, SAL-PL-18r; by SAL-TK-237} **Dependencies show as proxies.** `PlanStepView` in `src/Salon.Core/PlanView.cs` keeps waits on steps of other plans, and `WorldView` links them; `PlaneLayout.PlaceProxies` in `src/Salon.UI/Plane` stands, in a step's scene and in the scene of a step's task, a proxy for each step that the step comes after (above) and each step that comes after the step (below), and in a plan's scene a proxy for each step of another plan that is waited on. Core and layout tests check each. `plan-tree` in `src/Salon.Mock` gains the second plan.
- [x] [[k]] {after j; by SAL-TK-241} **The owner stands atop the plan.** `src/Salon.UI/Plane` draws a mark labelled "Owner" at the top middle of an approved plan's square, clear of the plan's name and of every step and proxy, showing whether the owner is taking a turn or waits on the person; selecting the mark selects the plan. A plan with no owner has no mark. Layout and component tests check this. Shown by `plan-tree`.
- [x] [[m]] {after k, e, SAL-PL-14e; by SAL-TK-242} **One task skips the step scene.** In `src/Salon.UI/WorldSession.cs`, choosing a step that holds exactly one task selects the task, leaving that task goes to the plan, and a step with none or several is as now; `World/WorldColumn.razor` shows the step's title, text and moves above such a task; an address that names such a step opens the task. Session and component tests check each, including a step that gains a second task while shown. Shown by `plan-tree`.
- [x] [[n]] {after f, e, SAL-PL-14b, SAL-PL-14d, SAL-PL-15c; by SAL-TK-236} **The queue shows the command.** `ResourceRequest` and `QueueEntry` in `src/Salon.Engine/ResourceQueue.cs` gain an optional command, which `StepTools.cs` and `PlanBranches.cs` fill with the command line to be run; `MachineFeed` and `MachineEntry` carry the command to `MachineBlock.razor`, which heads running claims "Active" and shows each one's command, cut in the row and whole in the tip. Tests check that the command is written, that a queue file without one still reads, and what the block shows. `src/Salon.Mock` gives the claims of `half-held` commands.
- [x] [[p]] {after e, m, f, SAL-PL-15f, SAL-PL-18f; by SAL-TK-243; large} **Long text opens in a modal.** `src/Salon.UI/Components` defines one component that shows the first line of a long text with an "Open" button, and a modal that renders the whole through `MarkdownText`, shows text past its limit as characters, closes on Escape or "Close", and returns focus to the button. A short single line is shown in place through `MarkdownText`. `TaskDetail`, `StepDetail` (role, result, decision reason, said text), `RecordsView` (summary, outcome), `ProposalView` (description, reason), `PlanCommands` (landing text, a change's reason) and `World/WorldColumn.razor` (step text, escalation text) use the component. Component tests check each place and that an agent's HTML stays characters. Shown by `long-text`.
- [x] [[q]] {after p, n; large} **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. `TooltipService.cs` is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
  - [x] [[q.1]] {by SAL-TK-244} **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. The `TooltipService` class is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
  - [x] [[q.2]] {by SAL-TK-248} **The emptied file goes.** `src/Salon.UI/TooltipService.cs`, now empty, is deleted.
- [x] [[r]] {after q, k; by SAL-TK-249} **Tips show structured facts.** Plane marks and proxies in `src/Salon.UI/Plane` (address or name, state, tokens, what is waited on), the claims of `MachineBlock.razor` (task, step, command, memory, processors, since), `UsageMeter` and `MachineMeter` (used, limit, left) and the steps listed in `World/WorldColumn.razor` (state, tasks, waits on) give titled tips with the value that `SAL-PL-19q` defines; a fact that is not known has no row. SVG `<title>` stays as the spoken name. Component tests check the rows. Shown by `plan-tree` and `half-held`.
- [x] [[s]] {after r; gate} **The page as observed is looked at.** Every test passes, and the person looks at the scenes `plan-tree`, `plans`, `half-held`, `quiet-task` and `long-text` against the words quoted above.
