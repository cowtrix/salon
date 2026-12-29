---
task: 20261229-1142-plan
address: SAL-TK-1139
workflow: plan
stopped: gate
started: 2026-12-29T00:42:37Z
ended: 2026-12-29T00:55:17Z
branch: sal/tk-1139
base: f995a937e7635a9d5fba783a008c236df50d4223
tokens: 953524
by-model: claude-opus-5-6=270344, claude-sonnet-5-6=412836
budget: 0
---

# Task 20261229-1142-plan

## Task

> Write a small plan that takes up feedback 17, a design idea the person gave on 2026-12-29 while the Desk's conversation was open in the bar. Its words, whole:
>
> > Proposals should link to the spawned work from their display in a conversation, or wherever they are shown
>
> ## What is there now (read in main on 2026-12-29; check it again)
>
> - `src/Salon.UI/World/Widgets/ProposalView.razor` draws a proposal. Once approved, it writes the started task's raw id as plain text on its state line (`Said`), and `Task <code>…</code>` in its body. Neither is a link. The badge "Waiting on SAL-TK-5, SAL-PR-24" and the lines for what the proposal mends, builds or rewrites are plain text too.
> - `src/Salon.UI/World/Widgets/PendingItem.razor` folds an answered item to one line that is itself a button, with `Said` inside it. A link cannot stand inside a button. Its fragment `Stated` stands outside the button and is meant for what can be pressed, so it may be the place for the link.
> - `src/Salon.UI/Components/AddressBadge.razor` already draws an address as a button that selects its node, and as plain text where the world holds no such node. It needs the `WorldSession` and the repository, which `ProposalView` is not given as a parameter.
> - `ProposalWidget` (`src/Salon.UI/IWorldFeed.cs`) carries `TaskId`, the raw id and not the `SAL-TK-n` address. `src/Salon.Host/DeskFeed.cs` builds it in `Widget(...)`.
> - `docs/salon/manual/page.md` says that a proposal approved to wait shows "its task's address once it starts". The page shows the id.
> - A planning task's record holds the address of the plan it writes (`WritesPlan` in `src/Salon.Core/TaskState.cs` and `TaskRecord.cs`).
>
> ## What is wanted
>
> 1. A proposal that has started work shows that work by its address (`SAL-TK-n`), as a link that opens it. The link can be pressed on the folded line, without opening the card first.
> 2. Where the task writes a plan, the proposal links to the plan too, once the page has the plan to show. For a planning proposal the plan is what the person usually wants.
> 3. This holds wherever the page draws a proposal: the bar's panel, the conversation in the right-hand column, and any other place the author finds.
> 4. The other work a proposal names is a link where the page can show it: what it waits on, what holds it, and the step it mends.
>
> ## For the author to settle, with a reason for each
>
> - What the link does where the task has no node on the page, because it is archived or was removed. I suggest the task's own page where it has one, and otherwise the plain address. A link must never lead nowhere.
> - Whether the line shows how the work stands, such as merged or declined. It is not asked for. Leave it out unless it comes at almost no cost.
> - Salon's own lines in a conversation, "The user approved proposal SAL-PR-n. It is task `SAL-TK-n`.", are text drawn by `src/Salon.UI/Components/MarkdownText.cs`, which makes no link of an address. Linking every address in every message is a wider change. Say whether it belongs here; I suggest not, and that the plan says so.
> - What the terminal shows. It cannot link, so check only that it gives the task's address.
>
> ## What must stay
>
> - The folded line still opens the card, by mouse and by keyboard, with no button inside a button.
> - "Start now", "Drop wait", "Approve" and "Decline" stay as and where they are.
> - A proposal that started nothing (open, declined, withdrawn, dropped) shows no link to a task.
> - An agent's words are never taken as a link's target: the link is made from salon's own record.
> - On the phone the link is large enough to press and the line does not overflow.
>
> ## How to tell it is done
>
> - Tests show the link on the folded line and in the opened card; that pressing it selects the task or the plan and does not fold or open the card; the case with no node; and that proposals which started nothing have no link.
> - A test of the feed shows that the widget carries the task's address and, for a planning task, the plan's.
> - A mock scene shows an approved proposal with a task, one with a task and its plan, one that waits on other work, and one whose task is archived. The person looks at it at desk width and on the phone.
> - `docs/salon/manual/page.md` says what the links do.
>
> Keep the plan to one building step and one look by the person, unless the code gives a reason for more. The `/handover` command (feedback 16, SAL-TK-1138) is separate work. It may also change how a conversation is drawn, so check whether its plan touches the same files.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan for feedback 17 in `docs/salon/plans/SAL-PL-110-proposals-link-to-their-work.md` and left a note for its owner. I changed no code.  **Steps** - **a:** proposals link to the task, the plan it writes, and the other work they name. It includes tests, the mock scene `proposal-links` and the two documents. - **b:** a gate to land the links. - **c:** your look, at desk width and on the phone.  **Choices to check before you approve** - **Task with no node:** an archived task links to its own page, as you suggested. A removed one shows its plain id. - **Plan not on the page yet:** nothing shows until the plan appears. - **Where the links sit:** they sit beside the folded line and stay there when the card opens. The `Task …` line inside the card goes, so each link appears once. - **Waiting proposals:** the badge reads "Waiting on", and the addresses follow it as links. - **Left out:** how the work stands (merged, declined), and links from addresses inside ordinary messages. - **Terminal:** no change, as it already gives the task's address.  **One correction to the task:** proposals are never drawn in the right-hand column. The layout rules put those conversations in the command bar, so changing the one proposal view covers them.  **Not verified** - The plan check has not run, and I ran no tests or builds. - The `/handover` plan (SAL-PL-109) is not in this copy of the repository. Its check output shows both plans touch some of the same files. I added no wait, because the two pieces of work are separate. - I don't know whether your phone can reach the mock server. Step c uses the mock scene at desk width only, and your real proposals on the phone, so you may not see the archived or waiting cases there. | 293139 | 5d0118c4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A rewriting proposal shows its plan twice   SAL-PL-110a puts the address of the plan the task writes in `Stated`, and also makes each address under `Rewrites` a link in the card's body. For a proposal that rewrites plans in place these are the same plan: `src/Salon.Engine/Driver.cs:394` and `:461` set `WritesPlan` to the first plan named in `rewrites`, and `src/Salon.Core/TaskState.cs` says of `RewrittenPlans` "the lead first: WritesPlan". So once such a proposal has started, its opened card writes the lead plan's address above the card and again under `Rewrites`.      This contradicts "so each link is written once" in "Where the links stand". It also breaks the rule in `docs/salon/styles/layout.md` line 38, "A view writes a plan's address once", which the step neither names nor changes.      A task may also rewrite several plans, and `WritesPlan` holds only the lead. The plan does not say whether the folded line links the lead alone or all of them.      To mend: say in "The author's choices" and in SAL-PL-110a what a started rewriting proposal shows, on the folded line and in the opened card, for one plan and for several. For example, `Stated` links every rewritten plan and the `Rewrites` fact goes once the task has started. Or keep both places, and change the layout rule's line in the same step and say so. - to fix: The fork passage of page.md is left untrue   SAL-PL-110a changes the badge of a waiting proposal to "Waiting on" alone, with the addresses, forks included, following in `Stated`. `docs/salon/manual/page.md` describes that badge in two passages. The step names only one, "the passage on a proposal approved to wait". The next passage, "Work that a fork holds says so" (about line 804), says of an approved proposal: "An approved one says \"Waiting on\" the fork in its badge and under its state line". After the step the badge no longer names the fork, so that sentence is untrue.      To mend: have SAL-PL-110a name this passage of `page.md` too, beside the one on a proposal approved to wait. - follow-up: A press at desk width can change the conversation   The plan says "At desk width the panel stays". The panel does stay open, but the conversation in it can change. `WorldSession.Select` ends a pointing or a hold, and the bar then listens to `WorldSession.Own`, the nearest agent to the new selection. A plan that has an owner turns the panel to that owner. A press in a Specialist's conversation on a task of no plan turns it to the Desk or to the task's own agent. The proposal's card is then no longer on show, so in SAL-PL-110c the person cannot check there that "the card stays folded".      It is worth saying in the plan that the conversation follows the selection, as `layout.md` has it for any change of selection, and wording the check of SAL-PL-110c to suit, for example by going back to the Desk's conversation before looking at the card. The check holds as written where the Desk stays the listener, such as for a plan that is not yet approved. - unverified: Overlap with the /handover plan, SAL-PL-109   The document of SAL-PL-109 is not in this checkout, so I could not compare its `Files:` items with those of SAL-PL-110a. The plan says only that the work of SAL-TK-1138 may touch `DeskFeed.cs`, `salon.css` and the mock. Once both documents are on one branch, run `salon plan check`. Expect no `SharedFile` problem, since SAL-PL-110a has a `Same file:` item. That item does not name the `/handover` work among its examples. | 325866 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I revised the plan in `docs/salon/plans/SAL-PL-110-proposals-link-to-their-work.md` to fix what the review found, and updated the note for its owner. I changed no code.  **Steps** - **SAL-PL-110a:** proposals link to the task, the plan it writes and the other work they name. It includes tests, the mock scene `proposal-links`, `page.md` and `layout.md`. - **SAL-PL-110b:** a gate to land the links. - **SAL-PL-110c:** your look, at desk width and on the phone.  **Fixed since the review** - **Proposals that rewrite plans:** once the task starts, every rewritten plan is named beside the folded line, lead plan first, and the card's `Rewrites` line goes. Each plan is written once. The mock scene and tests now cover a proposal that rewrites two plans. - **Waiting proposals held by a fork:** the step now updates the sentences in `page.md` and `layout.md` that say the badge names the fork. - **Your look:** pressing a link can change which conversation the bar shows, so SAL-PL-110c now has you go back to the Desk's conversation before checking the card.  **Choices to check before you approve** - **Task with no node:** an archived task links to its own page, as you suggested. A removed one shows its plain id. - **Plan not on the page yet:** a new plan shows nothing until it appears. A rewritten plan shows as plain text. - **Where the links sit:** they sit beside the folded line and stay there when the card opens. The `Task …` line inside the card goes. - **Waiting proposals:** the badge reads "Waiting on", and the addresses follow it as links. - **Left out:** how the work stands (merged, declined), and links from addresses inside ordinary messages. - **Terminal:** no change, as it already gives the task's address.  **One correction to the task:** proposals are never drawn in the right-hand column. The layout rules put those conversations in the command bar, so changing the one proposal view covers them.  **The `/handover` plan (SAL-PL-109):** its check output shows it lists some of the same files, including the host, the mock, `salon.css` and `page.md`. I added no wait, because neither piece of work needs the other.  **Not verified** - The plan check has not run on this revision, and I ran no tests or builds. - SAL-PL-109's document is not in this copy of the repository, so I compared only against its task's log, and read just the first part of that log. - I don't know whether your phone can reach the mock server. SAL-PL-110c uses the mock scene at desk width only, and your real proposals on the phone, so you may not see the archived or waiting cases there. | 119697 | 7ffd6807 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Awaited plan steps are missing from the scene and tests   `After` in `src/Salon.Core/Desk.cs` may name a plan step or gate (`SAL-PL-na`) as well as a task or a proposal. SAL-PL-110a says what opens an awaited address only for "a task's id, or the agent and item of a proposal not started". A plan step is covered only by the general sentence "A task or plan step with a node opens that node in the column". The step does not say that an awaited plan step with no node is plain text, and the scene `proposal-links` waits only on a task and on a proposal. The builder should draw an awaited step or gate as a link where the world has its node and as plain text otherwise, and add one to the waiting proposal of the scene and to the component tests. - unverified: Shared files with SAL-PL-109 once both are on one branch   The document of SAL-PL-109 is not in this checkout. The first part of the log of SAL-TK-1138 shows that SAL-PL-109b and SAL-PL-109c list `src/Salon.Host/**`, `src/Salon.Mock/**`, `src/Salon.UI/World/**`, `salon.css` and `page.md`, which agrees with what SAL-PL-110 says of it. I did not read the second part. Once both documents are on one branch, run `salon plan check`. Expect no complaint that SAL-PL-110a and a step of SAL-PL-109 share a file, since the `Same file:` item of SAL-PL-110a now names the `/handover` command. | 214822 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 47, `search_files` 66, `list_files` 2, `read_board` 1, `read_log` 1, `plan_note` 1
- review attempt 1: `read_file` 26, `search_files` 29, `list_files` 1
- plan attempt 2: `read_file` 6, `search_files` 16, `list_files` 1, `read_board` 1, `read_log` 1, `plan_note` 1
- review attempt 2: `read_file` 18, `search_files` 16, `list_files` 1, `read_log` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- follow-up: Awaited plan steps are missing from the scene and tests   `After` in `src/Salon.Core/Desk.cs` may name a plan step or gate (`SAL-PL-na`) as well as a task or a proposal. SAL-PL-110a says what opens an awaited address only for "a task's id, or the agent and item of a proposal not started". A plan step is covered only by the general sentence "A task or plan step with a node opens that node in the column". The step does not say that an awaited plan step with no node is plain text, and the scene `proposal-links` waits only on a task and on a proposal. The builder should draw an awaited step or gate as a link where the world has its node and as plain text otherwise, and add one to the waiting proposal of the scene and to the component tests. - unverified: Shared files with SAL-PL-109 once both are on one branch   The document of SAL-PL-109 is not in this checkout. The first part of the log of SAL-TK-1138 shows that SAL-PL-109b and SAL-PL-109c list `src/Salon.Host/**`, `src/Salon.Mock/**`, `src/Salon.UI/World/**`, `salon.css` and `page.md`, which agrees with what SAL-PL-110 says of it. I did not read the second part. Once both documents are on one branch, run `salon plan check`. Expect no complaint that SAL-PL-110a and a step of SAL-PL-109 share a file, since the `Same file:` item of SAL-PL-110a now names the `/handover` command."

## Files reported changed

- `docs/salon/plans/SAL-PL-110-proposals-link-to-their-work.md`
