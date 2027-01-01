# Proposals link to the tasks, plans and other work they name

A proposal that has started work shows the task, and the plan that a planning task writes, as links. The other work a proposal names becomes a link too. The person asked in feedback 17 on 2026-12-29: "Proposals should link to the spawned work from their display in a conversation, or wherever they are shown".

Icon: 🔗

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/styles/layout.md

Specialist: friction

## What is there already

- `src/Salon.UI/World/Widgets/ProposalView.razor` draws a proposal from a `ProposalWidget`. The raw id of the started task is plain text in `Said`, on the state line, and again in the body as `Task <code>…</code>`. The badge "Waiting on …" holds the awaited addresses as text. A held proposal's badge says why, and its awaited addresses are not listed beside the forks. The facts `Mends`, `Builds` and `Rewrites` are plain text.
- Forks on a proposal are already links: `src/Salon.UI/Components/ForkWaits.razor` calls `WorldSession.ShowItem`.
- `src/Salon.UI/World/Widgets/PendingItem.razor` draws an answered or ended item as a line that is a button. `Said` is inside the button. The fragment `Stated` is outside the button. `Stated` also stands in the header of a card that has no line.
- `src/Salon.UI/Components/AddressBadge.razor` draws an address as a button that selects the node of the world, and as plain text where the world has no such node. Where the node is already selected, the badge only selects its own text.
- `ProposalWidget` in `src/Salon.UI/IWorldFeed.cs` holds the raw `TaskId`, no task address, no plan address and no repository. `Widget(...)` in `src/Salon.Host/DeskFeed.cs` builds the widget.
- `TaskState` and `TaskRecord` hold `WritesPlan`, the plan a planning task writes. `TaskView` does not.
- A proposal may rewrite one plan or several. `Rewrites` on the proposal holds the addresses, the lead first. The task writes every one of those plans, and `WritesPlan` holds the lead alone (`src/Salon.Engine/Driver.cs`, `src/Salon.Core/TaskState.cs`).
- `docs/salon/styles/layout.md` says "A view writes a plan's address once."
- `ITaskFeed` gives the tasks in `Tasks` and the archived ones in `Archived`. An archived task has no node in the world. The page `/r/{Repository}/tasks/{TaskId}` (`src/Salon.UI/Pages/TaskPage.razor`) shows an archived task too.
- `Details` in `src/Salon.UI/Layout/CommandBar.razor` selects a node, goes to the default skin from a page with no column, and closes the bar's panel in a narrow window.
- The terminal already gives the task's address for a proposal (`src/Salon.Cli/StatusCommand.cs`).

## Decided

- 2026-12-29: "Proposals should link to the spawned work from their display in a conversation, or wherever they are shown"
- 2026-12-29, the request: "A proposal that has started work shows that work by its address (`SAL-TK-n`), as a link that opens it. The link can be pressed on the folded line, without opening the card first."
- 2026-12-29, the request: "Where the task writes a plan, the proposal links to the plan too, once the page has the plan to show."
- 2026-12-29, the request: "The other work a proposal names is a link where the page can show it: what it waits on, what holds it, and the step it mends."
- 2026-12-29, the request: the folded line still opens the card by mouse and keyboard, with no button inside a button. "Start now", "Drop wait", "Approve" and "Decline" stay as and where they are. A proposal that started nothing shows no link to a task. An agent's words are never a link's target. On the phone a link is large enough to press and the line does not overflow.

## The author's choices

- **One view covers every place.** Proposals come from a Desk's or a Specialist's conversation. `layout.md` says that a conversation with an agent is never drawn in the right-hand column, so a proposal is drawn in the bar's panel, by `ProposalView`.
- **A task with no node.** An archived task's address links to the task's own page. A removed task has no page, so the id stands as plain text. A link never leads nowhere.
- **A new plan with no node.** A plan that the task writes anew gets no link and no text until the world has the plan. A declined planning task writes a plan that may never exist.
- **A rewriting proposal.** Once the task has started, `Stated` names every plan of `Rewrites`, the lead first, and the card has no `Rewrites` fact. Each of those addresses is a link where the world has the node, and plain text otherwise, because a rewritten plan is there already. Before the task starts, the `Rewrites` fact stays in the card. So the folded line and the opened card write each plan's address once, for one plan and for several.
- **Where the links stand.** Every link to work that was started or is awaited stands in `Stated`, outside the line's button. `Stated` shows on the folded line, above the opened card and in the header of a card with no line, so each link is written once. The body's `Task <code>…</code>` goes, because the address stands above the card.
- **Waiting and held.** The badge of a waiting proposal keeps "Waiting on", and the addresses follow as links. A held proposal keeps "Held: …", and its state line says "Waiting on" with the addresses and the forks. A dropped proposal lists nothing, as now. The text of why a proposal is held stays text.
- **An awaited proposal.** A started one links to its task. One not started opens in its conversation in the bar, as a fork does.
- **Narrow windows.** A press closes the bar's panel, as `Details` does, so that the person sees what was opened. At desk width the panel stays open, and the conversation in the panel follows the selection, as for any change of selection (`layout.md`).
- **No state of the work on the line.** "Merged" or "declined" was not asked for, and the line is already long on a phone.
- **Addresses in messages stay text.** Salon's lines such as "It is task `SAL-TK-n`." are drawn by `src/Salon.UI/Components/MarkdownText.cs`. Linking addresses in every message is a wider change and is not part of this plan.
- **The terminal does not change.** The terminal cannot link and already gives the address.
- **No wait on the `/handover` command.** The plan for the command, SAL-PL-109, was written by SAL-TK-1138. SAL-PL-109 draws a line of its own in a conversation, and its steps list files that SAL-PL-110a lists too: the host, the page, the mock, `salon.css` and `page.md`. Neither piece of work needs the other, so a merge settles neighbouring edits.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-1145; large} **Proposals link to their work.** `ProposalWidget` in `IWorldFeed.cs` gains the repository, the task's address, the address of the plan the task writes, and for each awaited address what opens that address: a task's id, or the agent and item of a proposal not started. `Widget(...)` in `DeskFeed.cs` fills each from salon's records, looks up tasks in `Tasks` and `Archived`, and takes nothing from an agent's words. `TaskView.cs` gains `WritesPlan`, and `TaskRecord.CurrentVersion` is raised. One component under `src/Salon.UI/Components/` draws each link. A task or plan step with a node opens that node in the column, also where the node is already selected. From a page with no column the link goes to the default skin, as `CommandBar.Details` does. In a narrow window the press closes and unpins the bar's panel. An archived task links to its task page, and a task that no feed holds is plain text. A plan that the task writes anew is left out while the plan has no node, and the plan's link appears when the world gains the node, without a reload. `ProposalView.razor` puts the task and plan links in `Stated` and drops the raw id from `Said` and from the body. For a started rewriting proposal, `Stated` names every plan of `Rewrites` as "The author's choices" says, the card drops the `Rewrites` fact, and the widget's plan address is not drawn a second time. The addresses of a waiting or held proposal stand in `Stated` as "The author's choices" says, and the badge of a waiting proposal reads "Waiting on". Each address under `Mends`, `Builds` and `Rewrites` is a link where the world has the node, and plain text otherwise. Pressing a link neither opens nor folds the card, and no button stands inside a button. The addresses stand next to the badge at desk width and on the phone, wrap without overflow, and are large enough to press on the phone. Add the scene `proposal-links` to `Scenes.cs`, with what `MockWorld.Propose` needs: an approved proposal with a task, one with a task and its plan, one with a task that rewrites two plans, one that waits on a task and on a proposal, and one whose task is archived. Component tests copy `ProposalViewTests.cs`. The tests catch a link missing from the folded line or from the opened card, a link that folds or opens the card when pressed, a press that does not open the task or plan, an archived task's link that opens nothing, a removed task drawn as a link, a task link on a proposal that is open, declined, withdrawn or dropped, a plan link that does not appear when the plan arrives, and a rewriting proposal that writes a plan's address twice or leaves a second plan off the folded line. The feed test copies `A_waiting_proposal_shows_what_it_awaits…` in `tests/Salon.Host.Tests/DeskTests.cs`, and catches a widget with no task address, a planning task with no plan, and an awaited proposal that opens the wrong thing. In `layout.md`, change the rule "Every pending item has one shape" to say where the links stand, and change the rule "Work that a fork holds says "Held by"", which says that the badge "Waiting on" names the fork. In `page.md`, say what the links do, add `proposal-links` to the scene list, and keep two passages true: "A proposal approved to wait" and "Work that a fork holds says so", which also says that the badge names the fork. Look at `proposal-links`, `waiting-proposals` and `long-conversation` at 390 by 844 and at 1280 by 720.
   - Files: `src/Salon.Core/TaskView.cs`, `src/Salon.Core/TaskRecord.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.UI/IWorldFeed.cs`, `src/Salon.UI/World/Widgets/ProposalView.razor`, `src/Salon.UI/World/Widgets/PendingItem.razor`, `src/Salon.UI/Components/**`, `src/Salon.UI/Layout/CommandBar.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
   - Same file: open steps of other plans also list the host, the page, the task view, the mock, the tests or the manual, for other work such as the `/handover` command, submodule libraries, approval summaries, the Desk's buttons, merge queues and step icons. This step changes how a proposal names its work, so a merge settles neighbouring edits.
- [x] [[b]] {after a; gate} **Land the links on proposals.** Judge from the account whether a proposal's links may land.
  - Read: account of SAL-PL-110a
- [x] [[c]] {after b; human} **Look at proposal links.** Look at the scene `proposal-links` at desk width, with `serve --mock proposal-links`. Then, on the installed build, open the Desk's conversation at desk width and on the phone. Press the task link and the plan link of an approved proposal on its folded line, and check that the right thing opens. The conversation in the bar follows the selection, so go back to the Desk's conversation and check that the card is still folded. Check that each link is large enough to press and that no line overflows. Record a bad result with Fail step.
