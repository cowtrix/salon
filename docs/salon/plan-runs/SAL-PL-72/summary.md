---
plan: SAL-PL-72
outcome: finished
approved: 2026-12-23T12:05:58Z
ended: 2026-12-23T20:47:45Z
branch: sal/pl-72
into: main
base: b2bdae702b239742ae1abb0a246a0965dca197c6
tokens: 1954960
budget: 2997750
---

# Plan SAL-PL-72

Finished: its last gate, j, landed in main.

## Steps

- **a** **Disclosure definition in the style files.** In `docs/salon/styles/visual.md`, under the unchanged heading "LongText previews and foldouts", rule 17 becomes the definition of progressive disclosure, quoting the person's note of 2026-12-23: a closed control shows a count, a state or the first meaningful line of what it holds; what the reader needs to act on is never closed; a foldout is the wrong tool where the closed label is only a title, where the content is about five lines or rows or fewer, where the parts are peers (use tabs, whose labels carry counts), and where the content is what the reader came for. It gives a right and a wrong example. The two bullets on `LongText` previews and foldouts move under a new rule 18 and the foldout bullet says its closed heading must pass rule 17. Rule 16 names tabs as the way a panel with several subjects is split. In `docs/salon/styles/language.md`, rule 1 says a disclosure there is one that passes visual.md rule 17, and a rule is added that a hint opens with a fact and names its subject, never says "it" and never says what something does not do, and that the hint of a long-standing agent (Desk, Specialist, plan owner) gives its powers and its responsibility, quoting the person, 2026-12-23. Documents only; no test.
  Size: small. SAL-TK-766 (67,303 weighted tokens): merged.
- **b** **Shortcode badge component.** `src/Salon.UI/Components/AddressBadge.razor` defines the badge: a `code` in `var(--mono)` on `--soft`, text the exact shortcode, a button that selects the node where the world has a node with that address (the lookup is `CommitHistory.NodeOf`, which moves into the badge), a plain mark where it has none, and a select-the-text act where the address is the selected node's own. The style is one rule in `src/Salon.UI/wwwroot/salon.css`, replacing `code.address`, using variables and the 4px corner. `docs/salon/styles/visual.md` gains the rule "A shortcode is drawn as the badge", with its three states. `docs/salon/concepts/SAL-CN-1-address.md` gains a short "On the page" section saying so. Tests in `tests/Salon.UI.Tests/`, copying the setup of `DeskPlansTests` in `WorldColumnTests.cs`: pressing the badge of a task that the world holds selects that task; a badge of an address the world lacks has no button; the badge of the selected node's own address selects no other node; a plan step's address such as `SAL-PL-1a` finds its step node. The tests catch a person pressing an address and landing on the wrong node or on none.
  Size: unmarked. SAL-TK-767 (264,775 weighted tokens): merged.
- **c** **Address badge across the page.** `AddressBadge` replaces `AddressCode` and the bare `code.address` in `src/Salon.UI/World/WorldColumn.razor` and `src/Salon.UI/World/Outline.razor`, the address button and `<code>` in `src/Salon.UI/World/CommitHistory.razor`, and the plain-text address beside a waiting step in the Desk's "Waiting on you" list of `WorldColumn.razor`. The step searches `src/Salon.UI` for each other place that writes an address (`Address`, `Format.Address`) as text, draws each as the badge, and lists the places it changed. The step's last message names, as a follow-up, shortcodes inside `LongText` prose. Tests in `tests/Salon.UI.Tests/` copy the badge tests of `SAL-PL-72b`: the Desk's waiting list and the commit history each give a badge that selects its node. Updates the paragraph on addresses in `docs/salon/manual/page.md` where it names how an address is drawn.
  Size: unmarked. SAL-TK-772 (274,078 weighted tokens): merged.
- **d** **Desk panel: no New task, new tooltip.** In `src/Salon.UI/World/WorldColumn.razor`, the `StartTask` use in `case NodeKind.Desk:` goes; `RepositoryDetail.razor` and `Pages/TasksPage.razor` keep theirs. `AboutDesk` is replaced by the words the person approved in choice 268, exactly: "Powers: reads the repository, proposes tasks, puts choices to you. Responsibility: repository-level orchestration, project management, holistic design." The step's last message names, as a follow-up, the same tip for `NodeKind.Specialist` and a plan owner in the one `<header>` of `WorldColumn.razor`. Test in `tests/Salon.UI.Tests/WorldColumnTests.cs`, copying `DeskColumnTests` with a page that may write: the Desk's column has no "New task" button, and a repository's own panel still has it. The test catches a second place to start a task by hand beside the Desk's conversation. No document describes the button on the Desk's panel, so the step changes none.
  Size: small. SAL-TK-781 (130,000 weighted tokens): merged.
- **e** **Desk panel in tabs.** In `src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk:` draws, after the toolbar: the `node.Problem` banner and the banner of a failed notes read (both above the tabs, never inside one), the "Waiting on you" list, then a `TabStrip` with the tabs Status, Plans, Notes and Commits as in "The author's choices", and the chosen tab's panel. Status draws the task rows as in "The author's choices", "Status lists the tasks that are not finished" and "A long list is kept short by rule 17", using `AddressBadge` from `SAL-PL-72b`. The chosen tab is kept for each Desk in the way `_unfolded` is. `DeskNotesPanel.razor` and `CommitHistory.razor` stop using `Fold`; `Fold.razor` is deleted where nothing else uses it. Styles go in `src/Salon.UI/wwwroot/salon.css`, with no new colour. Tests in `tests/Salon.UI.Tests/WorldColumnTests.cs`, copying `DeskPlansTests`: the waiting list is drawn whichever tab is chosen; a notes read that failed and a Desk with a `node.Problem` are drawn outside the tabs, whichever tab is chosen; a tab with no entries is not drawn; Status lists each running, paused and stalled task as a row with its badge, name and current step, pressed to select the task, and Finished is a count; with eight such tasks five rows are drawn and the rest are behind one foldout whose closed label gives the count and the states ("and 3 more: …"), and with five or fewer there is no foldout; a task that waits on the person is not also a row; the chosen tab is the same on coming back to the Desk; a plan listed as waiting is not in the Plans tab. `tests/Salon.UI.Tests/PlanOwnerTests.cs` lines 169 and 188 read `.desk-facts`; the step keeps them true. The step looks at the Desk scenes of `src/Salon.Mock/Scenes.cs` with `look`, in light and dark and at 1280 and 640 pixels, and says what it saw. Updates "A Desk's column" in `docs/salon/manual/page.md` and the bullet "A Desk's column shows what needs attention before what has happened" of `docs/salon/styles/layout.md`.
  Size: large. SAL-TK-782 (366,383 weighted tokens): merged.
- **f** **Pending widget heads show the question.** `src/Salon.UI/World/Widgets/PendingItem.razor` takes a `Headline` parameter, and its `<details class="fold">` summary shows the headline instead of "Details". `AskView`, `ChooseView`, `DraftView`, `EscalationView` and `ProposalView` in the same folder pass the question, the fork, the draft's act and target, the escalation's title and the proposal's name. The decision's own state stays in the header as now. The step checked the widget bullets of `docs/salon/styles/layout.md`, "A sent draft folds to one line" and the draft bullet above it: a sent or ended widget still folds to one line and a decision is still never folded, so the change keeps to them; a closed head now holds the question, which the rule's one line allows. Test in `tests/Salon.UI.Tests/`, copying the test of an answered widget there: an answered choice closed shows its fork in the summary without opening it. The test catches a reader scanning ended items who sees only "Details". Updates `docs/salon/manual/page.md` where it says an ended widget is folded behind "Details".
  Size: unmarked. SAL-TK-783 (105,559 weighted tokens): merged.
- **g** **Plan answer and budget foldout counts.** In `src/Salon.UI/Components/PlanAnswer.razor` each detail's summary carries its line count beside the title, and a detail of up to five lines is drawn open. In `src/Salon.UI/Components/PlanCommands.razor` the "How it is worked out" summary carries the reckoned total, or says there is none. Tests in `tests/Salon.UI.Tests/`, copying the nearest `PlanAnswer` and `PlanCommands` tests: a detail of two lines is open, and a detail of eight is closed with "8" in its summary; the budget summary shows the total. The step checked `docs/salon/styles/layout.md`, "The right-hand column" (the lines "then what is folded away" and "Decisions and errors are never folded into it"): the plan's answer lines and the budget account are what is folded away, no decision or error is moved into a foldout, and a short detail is now open, so the change keeps to the rule. The tests catch a reader who must open a foldout to learn whether it is worth reading.
  Size: small. SAL-TK-784 (133,867 weighted tokens): merged.
- **h** **Options, Log and Full name summaries.** In `src/Salon.UI/Components/StartTask.razor` the "Options" summary names the chosen workflow and the budget where either is not the default. In `src/Salon.UI/Components/ReportView.razor` the "Log" summary carries the log's line count. In `src/Salon.UI/Components/TestName.razor` the full name, which is one line, is shown in place and the `<details>` goes. Tests in `tests/Salon.UI.Tests/`, copying the nearest tests of each: with another workflow chosen the closed summary names it; the log's summary shows its count; the full test name is readable without a click. `docs/salon/styles/layout.md`, under "Usage", says a test that passed on rerun is drawn "with the exact name behind \"Full name\""; this step breaks that line, so it changes it in the same step to say the exact name is shown after the class. Updates `docs/salon/manual/page.md` (line 225 says the same) where it names any of the three.
  Size: small. SAL-TK-785 (211,069 weighted tokens): merged.
- **j** **Disclosure rule applied.** The definition stands in `visual.md`, the Desk's panel is in tabs with what waits on the person first, shortcodes are badges, and the page's failing foldouts are mended.
  Landed 2026-12-23T20:47:45Z.

## Landings

- 2026-12-23T20:33:59Z gate j: approved by cowtrix.
- 2026-12-23T20:47:45Z gate j: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

1,954,960 of 2,997,750 weighted tokens used: 1,553,034 by its tasks, 401,926 by its owner's turns.
- Approved with 2,997,750 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-766: refused 1, repeated 1, review finding 1.
- SAL-TK-767: refused 3, waited 1, review finding 1.
- SAL-TK-772: refused 1, repeated 1, waited 1, review finding 1.
- SAL-TK-781: refused 1, review finding 1.
- SAL-TK-782: refused 4, review finding 1.
- SAL-TK-783: refused 1, repeated 1, review finding 1.
- SAL-TK-784: review finding 1.
- SAL-TK-785: review finding 1.
