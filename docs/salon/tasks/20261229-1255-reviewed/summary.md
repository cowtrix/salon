---
task: 20261229-1255-reviewed
address: SAL-TK-1145
workflow: reviewed
steps: SAL-PL-110a
stopped: reviewed
started: 2026-12-29T01:55:44Z
ended: 2026-12-30T13:29:08Z
branch: sal/tk-1145
base: e858e0e7fdc3f0b6eca856a95b24075470c952a4
tokens: 1259726
by-model: claude-opus-5-6=304167, claude-sonnet-5-6=651392
budget: 0
---

# Task 20261229-1255-reviewed

## Task

> Read "The author's choices" in `docs/salon/plans/SAL-PL-110-proposals-link-to-their-work.md` first. It settles where each link stands and what is plain text. Line numbers below are from the plan's branch as it stands now.
>
> ## Where to start
>
> Data
> - `src/Salon.UI/IWorldFeed.cs`, `ProposalWidget`: the record to extend. Tests and the mock build it by position, so new members with defaults avoid breaking them.
> - `src/Salon.Host/DeskFeed.cs`, `Widget(Proposal, string)` (about line 1236): it is static and is given neither the repository nor the tasks. Its one caller is in `Conversation(...)` (about line 590), which also serves Specialists' and plan owners' conversations. The repository must be right for each of them. `Waits` is filled only while a proposal is waiting, held or dropped.
> - An awaited address is a task's or a proposal's. Resolve it by matching it to salon's own records: a started proposal gives its task, and one not started gives its agent's node id and its item id, the pair that `WorldSession.ShowItem(agent, item)` takes. The awaited proposal may be in another agent's conversation than the one drawn. An address that matches nothing stays text.
> - `src/Salon.Core/TaskView.cs` and `TaskRecord.cs`: `TaskState.WritesPlan` is the source. `CurrentVersion` is 3 now. `SalonJson.ParseRecord` ignores a record of another version, which is why the number must rise.
> - `Plans.Named` in `src/Salon.Core/Plans.cs` splits `Rewrites`, the lead first. Use it rather than a new split.
>
> Drawing
> - `src/Salon.UI/World/Widgets/ProposalView.razor`: `Stated` today draws only the forks, `Said` holds the raw task id, `awaited` feeds the badge, and the body has `Task <code>`. An open proposal's "Held by" line with its forks stays as it is.
> - `src/Salon.UI/World/Widgets/PendingItem.razor`: `Stated` is drawn beside the line's button, or in the header where there is no line. It is already outside the button in both, so the links need no new slot.
> - `src/Salon.UI/Components/AddressBadge.razor`: copy `NodeOf` and `Find`, which also find a step's part in its step. Do not use the badge itself for these links: where the node is already selected, it only selects its own text. `WorldSession.Select(id)` opens the column again for a node already selected.
> - `src/Salon.UI/Components/ForkWaits.razor`: the pattern for a link that opens an item in a conversation.
> - `src/Salon.UI/Layout/CommandBar.razor`, `Details(WorldNode)` (about line 599): the pattern for the press. It tells pages with a column from the others, moves the focus out of the panel with `_goTo`, and unpins. `_pinned` is private to the bar, so the link needs a way to ask the bar, for example a callback that the bar cascades. Unlike `Details`, which always unpins, the link closes and unpins only where `Session.Narrow` is true. At desk width the panel stays as it was.
> - `src/Salon.UI/wwwroot/salon.css`: `button.as-link` has no padding, so it is too small to press on the phone. The line's layout is under `.widget.pending > .ended-row`.
>
> Two places where a mistake is easy
> - A plan's link must appear when only the world changes. The conversation's item is the same then, so check that the view is drawn again, and do not take this from a test that renders it anew.
> - An archived task has no node. Its page is `/r/{Repository}/tasks/{TaskId}`, by the task's id and not its address.
>
> ## Tests to copy
>
> - `tests/Salon.UI.Tests/ProposalViewTests.cs`: `Render`, `Open()`, `Waiting()` and `Held()`. `OneConversationFeed` there has an empty world that cannot change, so the link tests need a feed whose world has nodes and can gain one. `An_approved_proposal_has_no_form_and_shows_the_task_it_started_and_what_it_was_asked` covers the text that this step moves.
> - `tests/Salon.UI.Tests/PlanOwnerTests.cs`, `Details_in_a_phones_chat_opens_the_listeners_column`: copy it for the press on a phone and from pages with and without a column.
> - `tests/Salon.Host.Tests/DeskTests.cs`, `A_waiting_proposal_shows_what_it_awaits_a_held_one_shows_why_and_only_the_held_one_is_open`: `Feed()`, `Settings(key)` and `ConversationHost.Record` set up the feed test.
>
> ## The mock
>
> `MockWorld.Propose` (`src/Salon.Mock/MockWorld.cs`, about line 1355) builds the widget. `waiting-proposals` in `src/Salon.Mock/Scenes.cs` is the scene to copy: it is registered at about line 175 and calls `Propose` at about lines 1569 and 1570. `MockWorld.Archived` gives the archived tasks.
>
> ## Settled
>
> - Links in message text, the state of the work on the line (such as "Merged"), and the terminal are left out on purpose.
> - `docs/salon/manual/page.md` is said to leave `feedback`, `held-by-fork` and `forks-set-aside` out of its scene list. That gap is not part of this step. Adding `proposal-links` is.
>
> ## Done when
>
> The tests that the step names exist and pass, and the three scenes have been looked at in both sizes. Say in the account what was seen in each scene at each size, and name any that could not be looked at: the person decides the landing from that account alone.
>
> The step's line, as the user approved it: **Proposals link to their work.** `ProposalWidget` in `IWorldFeed.cs` gains the repository, the task's address, the address of the plan the task writes, and for each awaited address what opens that address: a task's id, or the agent and item of a proposal not started. `Widget(...)` in `DeskFeed.cs` fills each from salon's records, looks up tasks in `Tasks` and `Archived`, and takes nothing from an agent's words. `TaskView.cs` gains `WritesPlan`, and `TaskRecord.CurrentVersion` is raised. One component under `src/Salon.UI/Components/` draws each link. A task or plan step with a node opens that node in the column, also where the node is already selected. From a page with no column the link goes to the default skin, as `CommandBar.Details` does. In a narrow window the press closes and unpins the bar's panel. An archived task links to its task page, and a task that no feed holds is plain text. A plan that the task writes anew is left out while the plan has no node, and the plan's link appears when the world gains the node, without a reload. `ProposalView.razor` puts the task and plan links in `Stated` and drops the raw id from `Said` and from the body. For a started rewriting proposal, `Stated` names every plan of `Rewrites` as "The author's choices" says, the card drops the `Rewrites` fact, and the widget's plan address is not drawn a second time. The addresses of a waiting or held proposal stand in `Stated` as "The author's choices" says, and the badge of a waiting proposal reads "Waiting on". Each address under `Mends`, `Builds` and `Rewrites` is a link where the world has the node, and plain text otherwise. Pressing a link neither opens nor folds the card, and no button stands inside a button. The addresses stand next to the badge at desk width and on the phone, wrap without overflow, and are large enough to press on the phone. Add the scene `proposal-links` to `Scenes.cs`, with what `MockWorld.Propose` needs: an approved proposal with a task, one with a task and its plan, one with a task that rewrites two plans, one that waits on a task and on a proposal, and one whose task is archived. Component tests copy `ProposalViewTests.cs`. The tests catch a link missing from the folded line or from the opened card, a link that folds or opens the card when pressed, a press that does not open the task or plan, an archived task's link that opens nothing, a removed task drawn as a link, a task link on a proposal that is open, declined, withdrawn or dropped, a plan link that does not appear when the plan arrives, and a rewriting proposal that writes a plan's address twice or leaves a second plan off the folded line. The feed test copies `A_waiting_proposal_shows_what_it_awaits…` in `tests/Salon.Host.Tests/DeskTests.cs`, and catches a widget with no task address, a planning task with no plan, and an awaited proposal that opens the wrong thing. In `layout.md`, change the rule "Every pending item has one shape" to say where the links stand, and change the rule "Work that a fork holds says "Held by"", which says that the badge "Waiting on" names the fork. In `page.md`, say what the links do, add `proposal-links` to the scene list, and keep two passages true: "A proposal approved to wait" and "Work that a fork holds says so", which also says that the badge names the fork. Look at `proposal-links`, `waiting-proposals` and `long-conversation` at 390 by 844 and at 1280 by 720.
>
> This is step SAL-PL-110a of the plan in docs/salon/plans/SAL-PL-110-proposals-link-to-their-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-110a is built and ticked: proposals now link to their work. A started proposal links to its task and to the plan or plans that task writes. A waiting or held one links to what it awaits.  The host fills the links from salon's records, `TaskView` gained `WritesPlan`, and the task record version went from 3 to 4. I added the `proposal-links` scene, component tests and a host feed test, and updated `layout.md` and `page.md`. Every file I changed is in the plan's list.  **Checks** - The build passed. My only change after it was one CSS selector. - Every selected test passed on its final run, and the whole UI test project (829 tests) passed earlier in the step. - Process, slow, live and flaky tests were left out by the project's filter.  **What I saw in the scenes**  \| Scene \| 1280 by 720 \| 390 by 844 \| \|---\|---\|---\| \| `proposal-links` \| Links sit beside the badge, long titles are cut short and nothing overflows. \| Links sit on the line under the badge and wrap without overflow. An opened rewrite card shows them and has no "Rewrites" fact. Pressing `DEM-PL-2` closed the panel and opened that plan in the column. \| \| `waiting-proposals` \| The held and waiting proposals show "Waiting on" and the addresses. These are plain text because the scene has no such records. \| The same, with the addresses under the badge and no overflow. \| \| `long-conversation` \| It drew and scrolled from top to bottom. Its proposals are open ones, so it has no links and looked unchanged. \| The same. \|  All three scenes were looked at in both sizes. I did not measure the speed of the long conversation.  **For you to judge or check** - **Phone layout:** the step asks for the addresses next to the badge. On the phone they are directly under it, because at pressable size they don't fit beside it in `proposal-links`. - **Not tried:** I did not use an installed build or a real phone; SAL-PL-110c covers that. - **Tests only:** pressing an archived task's link, and a press at desk width leaving the panel open, were not tried in a browser. - **Spacing:** a small space shows before the comma between two addresses (`DEM-TK-2 , DEM-PR-5`). | 491267 | f8f90b98 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: On the phone the links stand under the badge, not beside it   The approved step says "The addresses stand next to the badge at desk width and on the phone, wrap without overflow". At 390 by 844 in `proposal-links`, every folded proposal draws its links on a third row below the badge. This includes those with a single link ("Keep a retried charge's first id", DEM-TK-2; "Log each retried charge", DEM-TK-1).      The account says they do not fit beside the badge at a pressable size. The picture shows otherwise. The card is about 317 px wide inside, the "Approved" badge takes about 87 px of it, one link about 67 px and two links about 140 px. The rest of the badge's row is empty.      The cause is in `salon.css`: `.widget.pending > .ended-row > .ended-line` has a flex basis of 24rem, so in a narrow window the button takes the whole row and `Stated` always wraps under it.      In the narrow layout, let the links share the badge's row, and wrap only those that do not fit. One way is a smaller basis for the button with the links aligned to the bottom of the row. Another is one grid cell for both, with the links at its bottom right. Keep the 2.5rem press height, the title readable, and the buttons of a waiting proposal on their own row. Then correct the last sentence added to `layout.md` ("Where the row has no room they wrap under the badge"), which is untrue of what is drawn now, and look again at `proposal-links`, `waiting-proposals` and `held-by-fork` at 390 by 844. - to fix: No test or scene covers links under Mends, Builds, Rewrites   The step asks that each address under `Mends`, `Builds` and `Rewrites` is a link where the world has the node, and plain text otherwise. `Listed` in `ProposalView.razor` does this by reading, but nothing shows it. `A_proposal_that_builds_steps_of_a_plan_names_them_and_one_that_builds_none_does_not` gives no repository, so it covers only plain text. `ProposalLinkTests` never sets `Mends` or `Builds`, and uses `Rewrites` only on a started proposal, where the fact is gone. The scene `proposal-links` has no such fact on an open card either. The three facts could go back to plain text and every test would still pass.      Add one component test to `ProposalLinkTests` for an open proposal. Its facts should name a plan step the world has (`TST-PL-1a`), a part of that step (`TST-PL-1a.1`, which must open the step), a plan under `Rewrites`, and an address the world does not have, which must be text. Press one link and check what is selected. - to fix: Overlong lines and a doubled blank line left by the edits   `page.md` and `layout.md` wrap their prose at about 95 characters. The edited passages were not wrapped again. In `page.md`, see the line beginning `buttons are "Start now" and "Drop wait"` and the line beginning `addresses after it, the item is open` under "A proposal approved to wait", and the line beginning `among whatever else it awaits` under "Work that a fork holds says so". In `layout.md`, see the line beginning `the fork's address follows it`. In `Scenes.cs`, `ProposalLinks` has two blank lines before `world.Say`. - unverified: Links not tried on an installed build or a real phone   I could look only at the mock. SAL-PL-110c covers the rest: on the installed build, press the task link and the plan link of an approved proposal in the Desk's conversation, at desk width and on a phone. Expect the task or plan in the column, the bar's panel closed only on the phone, and the card still folded on return. An ended task's record is made again at version 4 on its first reading, so also check that an older planning task's proposal shows its plan's address. | 292304 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-110a is built and ticked: proposals now link to their work. All three review findings are fixed.  **What it does** - A started proposal links to its task and to the plan or plans that task writes. A waiting or held one links to what it awaits. - The addresses under "Mends", "Builds" and "Rewrites" are links where the page has the thing, and plain text otherwise. - The host fills the links from salon's records. `TaskView` gained `WritesPlan`, and the task record version went from 3 to 4. - I added the `proposal-links` scene, component tests and a host feed test, and updated `layout.md` and `page.md`. Every file I changed is in the plan's list.  **Fixed since the review** - **Phone layout:** the links now share the badge's row, and only a link that doesn't fit wraps. - **One change in behaviour:** to do that, on a folded line with links the badge is now outside the line's button. Pressing the badge no longer opens the card, and the button's spoken name no longer includes the badge's words. - **Missing test:** added one for the links under "Mends", "Builds" and "Rewrites". - **Tidying:** re-wrapped the long lines in both documents and removed the doubled blank line.  **Checks** - The build passed, and the UI test project passed (4618 tests, none failed). - I didn't rerun the host tests this time; I haven't changed the host since the last attempt, and the task's `check` step runs them. - Process, slow, live and flaky tests are left out by the project's filter.  **What I saw in the scenes**  \| Scene \| 1280 by 720 \| 390 by 844 \| \|---\|---\|---\| \| `proposal-links` \| Links sit beside the badge. Where a title and its links don't fit on one row, the badge and links move under the title together. \| Links sit beside the badge. The rewrite with three addresses wraps the third. An opened rewrite card has no "Rewrites" fact, and pressing `DEM-PL-2` closed the panel and opened that plan. \| \| `waiting-proposals` \| "Waiting on" and the addresses sit together. The addresses are plain text, as the scene has no such records. \| The same, with "Start now" and "Drop wait" on their own row. \| \| `long-conversation` \| It drew. It has no links, so it looked unchanged. \| The same. \|  I also looked at `held-by-fork` at 390 by 844. A long explanation after a fork's address wraps in the narrower space beside the badge: readable, but taller than it is wide.  **Not tried** - I did not use an installed build or a real phone; SAL-PL-110c covers that. - Pressing an archived task's link, and a desk-width press leaving the panel open, are covered by tests but were not tried in a browser. - I did not measure the speed of the long conversation. | 160125 | f56e4e50 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Links not tried on an installed build or a real phone   Only the mock was looked at. SAL-PL-110c covers the rest. On the installed build, press the task link and the plan link of an approved proposal in the Desk's conversation, at desk width and on a phone. Expect the task or plan in the column, the bar's panel closed only on the phone, and the card still folded on return. Also press the address of an archived task (expect its task page), which only component tests cover, and check that an older planning task's proposal shows its plan's address, as its record is made again at version 4. - unverified: Two scenes not looked at again in this review   This review saw `proposal-links` at 390 by 844 and 1280 by 720, and `held-by-fork` at 390 by 844. Its look at `waiting-proposals` never got its turn in the machine's queue, and `long-conversation` was not opened. For those two the author's account stands alone. To check: open the Desk's "Message" in each at both sizes. Expect "Waiting on" with plain addresses beside it and the buttons on their own row in `waiting-proposals`, and a page that answers in seconds in `long-conversation`. - follow-up: Pressing the badge no longer opens a folded proposal   To let the links share the badge's row, a folded proposal with links now has its badge outside the line's button (`BadgeBesideLine` in `PendingItem.razor`). A press on "Approved" or "Waiting on" does nothing, while on other pending items, such as a declined proposal, it still opens the card. The button's spoken name also no longer says the state; the badge is read after it. `layout.md` records the new shape. The person may want to judge this at SAL-PL-110b. - follow-up: A fork's explanation is narrow beside the badge on a phone   In `held-by-fork` at 390 by 844, the folded "Waiting on" line of DEM-FK-2 wraps "(answered; the agent has still to act on the answer, and no turn is coming: its turn failed)" over three lines beside the badge. It is readable and does not overflow, but it would be shorter if that explanation took the full width under the badge. | 316030 |  |

## Stopped attempts

- review attempt 2: began anew

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,699 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,700 tests passed

## Tool calls

- implement attempt 1: `read_file` 69, `search_files` 100, `build` 3, `look` 19, `test` 7, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 29, `build` 1, `search_files` 16, `look` 11, `test` 1
- implement attempt 2: `search_files` 12, `read_file` 32, `list_files` 2, `build` 4, `look` 18, `test` 1
- review attempt 2: `read_file` 38, `build` 5, `look` 28, `search_files` 12, `test` 4

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 168873, 168132
- waited: 1 h 41 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Links not tried on an installed build or a real phone   Only the mock was looked at. SAL-PL-110c covers the rest. On the installed build, press the task link and the plan link of an approved proposal in the Desk's conversation, at desk width and on a phone. Expect the task or plan in the column, the bar's panel closed only on the phone, and the card still folded on return. Also press the address of an archived task (expect its task page), which only component tests cover, and check that an older planning task's proposal shows its plan's address, as its record is made again at version 4. - unverified: Two scenes not looked at again in this review   This review saw `proposal-links` at 390 by 844 and 1280 by 720, and `held-by-fork` at 390 by 844. Its look at `waiting-proposals` never got its turn in the machine's queue, and `long-conversation` was not opened. For those two the author's account stands alone. To check: open the Desk's "Message" in each at both sizes. Expect "Waiting on" with plain addresses beside it and the buttons on their own row in `waiting-proposals`, and a page that answers in seconds in `long-conversation`. - follow-up: Pressing the badge no longer opens a folded proposal   To let the links share the badge's row, a folded proposal with links now has its badge outside the line's button (`BadgeBesideLine` in `PendingItem.razor`). A press on "Approved" or "Waiting on" does nothing, while on other pending items, such as a declined proposal, it still opens the card. The button's spoken name also no longer says the state; the badge is read after it. `layout.md` records the new shape. The person may want to judge this at SAL-PL-110b. - follow-up: A fork's explanation is narrow beside the badge on a phone   In `held-by-fork` at 390 by 844, the folded "Waiting on" line of DEM-FK-2 wraps "(answered; the agent has still to act on the answer, and no turn is coming: its turn failed)" over three lines beside the badge. It is readable and does not overflow, but it would be shorter if that explanation took the full width under the badge."

Said by agents, in their own words:

- implement attempt 1:
  > A test run of one test waited over 5 minutes in line for the machine's memory and processors, and had to be called again. On a 30-minute step that is a large share. A short single-test run that may go ahead of whole runs would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/TaskRecord.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/OpenNode.cs`
- `src/Salon.UI/Components/WorkLink.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.UI.Tests/ProposalLinkTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
