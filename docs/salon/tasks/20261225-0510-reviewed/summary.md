---
task: 20261225-0510-reviewed
address: SAL-TK-847
workflow: reviewed
steps: SAL-PL-81n
stopped: reviewed
started: 2026-12-24T18:10:43Z
ended: 2026-12-24T18:22:55Z
branch: sal/tk-847
base: e8d7834b5f473dea651cc562540ba2876897ce01
tokens: 268374
by-model: claude-opus-5-6=69329, claude-sonnet-5-6=129716
budget: 0
---

# Task 20261225-0510-reviewed

## Task

> What is wanted: a person who approves an open proposal with an assembled workflow sees, without opening "Details", which rights its steps would hold and for which hosts.
>
> The files below are a start, not a limit.
>
> **The view: `src/Salon.UI/World/Widgets/ProposalView.razor`**
> - `inFull` marks the full drawing of an open proposal. `Steps(workflow)` draws an assembled workflow's steps, with each right as a tag (`RightText`, `RightNote`); in the full drawing it is called inside `details.proposal-details`.
> - The list to use is `ul.assembled.rights`, "Rights this workflow grants". Today it is drawn only where `proposal.Assembled is null`, from `proposal.Named`. In the full drawing it is to list an assembled workflow's rights too, one line for each step that holds any. Keep one drawing of that list, not two.
> - It stands outside "Details", with the banner "Approving grants unrestricted web access.", which stays as it is. The steps keep their own tags.
> - Where no step holds a right there is no list.
> - The compact form does not change. An answered, ended, waiting or held proposal, which shows its steps unfolded in its body, needs no second list.
>
> **The scene: `Actions` in `src/Salon.Mock/Scenes.cs`**
> - Add one open proposal with an assembled workflow, a reason, a right for named hosts and a right for any host. `MockWorkflows.Research`, in the same file, shows how a step is given `Rights`; the reviewed workflow there has a loop too.
> - `MockWorld.Propose` in `src/Salon.Mock/MockWorld.cs` takes neither a workflow nor a reason yet: it passes an empty reason to `ProposalWidget`. Its other callers must keep what they show.
> - Every action of this scene names a message (`row:`) or says what it belongs to (`belongs:`); keep to that. Give the proposal a message of its own, so that the message with three stacked actions stays as it is.
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs` runs on this scene and looks for items by place and count in some tests. Where one fails only because the scene has one more action, mend the test without weakening what it catches.
>
> **Tests: `tests/Salon.UI.Tests/ProposalViewTests.cs`, class `AssembledProposalViewTests`**
> - Copy `An_assembled_step_shows_each_right_it_would_hold_with_its_hosts`, with its fixture `WithRight`. `A_named_workflow_shows_the_rights_its_steps_hold_and_the_web_line_for_any` shows how the list is read.
> - Catch three things: a right shown only inside `details.proposal-details`; the unrestricted-access banner shown only inside it; and the steps (`ol.assembled`) drawn outside it. The present tests find these anywhere on the card, so they pass in all three cases: assert where the element stands.
>
> **Documentation.** `docs/salon/manual/page.md`, "Every pending item has one shape", says what an open proposal shows and what is behind "Details". Say there that the rights stay in sight, if it does not. Change the scene list's words on `actions` only if they no longer hold.
>
> **Not in this step.** Lines of answered items, a waiting proposal's buttons and drafts belong to SAL-PL-81p, which comes next. Do not change `ConversationView.razor`, `PendingItem.razor` or `DraftView.razor`.
>
> **Look before you finish** (`AGENTS.md`, "Looking at the page"). Scene `actions`, the Desk (`/plane?at=demo%2F%40desk`), at widths 1400 and 390, on the new proposal with Details closed and open. No one has yet seen in a browser how assembled steps look inside "Details", or how the reason and the red banner sit above it, so look at those too.
>
> The person reads your account at the gate. Say in plain words what the card shows before anything is opened, what you saw at each width, and what you could not check.
>
> The step's line, as the user approved it: **A proposal's rights stay in sight.** In the full drawing of an open proposal, `src/Salon.UI/World/Widgets/ProposalView.razor` lists the rights that each step of an assembled workflow would hold, with their hosts, outside "Details", in the list that a named workflow's rights already have (`ul.rights`). Today such a right, such as `web-read: github.com`, is drawn only on its step, which `SAL-PL-81e` put behind "Details", so a person can approve without seeing it. The steps keep their own tags. The warning about unrestricted web access stays outside "Details", and the compact form is not changed. The scene `actions` of `src/Salon.Mock/Scenes.cs` gets an open proposal with an assembled workflow, a reason, a right for named hosts and a right for any host, so that the person sees such a card at `SAL-PL-81f`. Tests in `tests/Salon.UI.Tests/ProposalViewTests.cs`, copying `An_assembled_step_shows_each_right_it_would_hold_with_its_hosts`, catch a right or the warning that is shown only inside "Details", and a workflow's steps drawn outside it. The author looks at the scene at widths 1400 and 390.
>
> This is step SAL-PL-81n of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: An open proposal with an assembled workflow now shows the rights its steps would hold, and their hosts, without opening "Details". The build passes, all 4026 tests in `Salon.UI.Tests` pass, and `SAL-PL-81n` is ticked.  **What the card shows before anything is opened**, using the new proposal in the `actions` scene: - "Proposed task", "Waiting on you", the title and `SAL-PR-3` - Budget and run location - `implement`: `web-read: docs.example.com`, `search` - `review`: `web-read: any host` - The red banner "Approving grants unrestricted web access." - "Why here" and the reason - "Details" (closed), then Approve and Decline  **What I saw in the browser** (scene `actions`, the Desk): - **1400, closed:** the whole card fits in the conversation panel, in the order above. Each step with a right has its own line. - **390, closed:** the same, all on one screen. The banner wraps to two lines. `SAL-PR-3` breaks in the middle, after "SAL-PR-". - **Details open:** the four steps appear with their own tags, then the two loops (`check → implement ×2`, `review → implement ×3`) and the description box. They read cleanly at both widths; at 390 some tags wrap to a second line. I saw this before renaming the proposal, and only checked the closed card again afterwards. - **Spacing:** the reason and red banner sit clearly above "Details". There is a noticeably wide gap between the budget line and the rights list.  The rights list has no visible heading, only a spoken one, so it reads as step names beside small grey tags. Named workflows already look this way, but you may want a heading.  **What changed** - `ProposalView.razor` uses the same `ul.rights` list for both kinds of workflow. An assembled one gets it only in the full drawing, so answered, waiting and held cards don't list rights twice. - The scene has one new message with the proposal. It uses a new mock workflow, `MockWorkflows.ResearchAssembled`, and `MockWorld.Propose` now takes a workflow and a reason. - I added one test for where the rights, banner and steps stand, and that an answered card has no second list. I also extended the no-rights test to expect no list. - `page.md` now says the rights stay in sight. The scene list's words on `actions` still hold.  All changed files are on the plan's list, and `salon.css` and `ConversationRowsViewTests.cs` needed no change.  **Not yet fixed for real conversations:** until `SAL-PL-81g`, those at 1100px or wider still use the compact side column. There an open proposal keeps its rights and the warning behind "Details". I left that alone, as the step asked.  **Not checked:** the dark page, screen reader output, and a proposal built by salon's real workflow assembly rather than the scene's hand-written one. | 129716 | cd4c27e2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "9 below" marker covers part of Decline at 390   Scene actions, the Desk, width 390, new proposal with Details closed: the "9 below" marker of the conversation list lies over the right part of the card's Decline button until the list is scrolled. The marker belongs to the conversation view, which this step was told not to change. Worth settling before or at SAL-PL-81f, where the person sees this card. - follow-up: SAL-PR-3 breaks in two at 390   Beside the title of the new proposal at width 390 the address tag wraps inside itself, as "SAL-PR-" and "3". The tag's markup in ProposalView.razor (p.fork) is older than this change; the longer title in the scene only shows it. Keeping an address tag on one line in salon.css would mend it. - follow-up: No test holds the compact form to no rights list   The new test in AssembledProposalViewTests covers an open card in full and an approved one. Nothing renders an open assembled proposal with Compact set, so listing the rights twice there would go unseen. The code is right today (inFull is false when compact), and the plan removes the compact form later, so a test is worth adding only if that form stays. - unverified: Card not seen in a real conversation   The card was seen only in the made-up scene actions, whose workflow is written by hand in MockWorkflows.ResearchAssembled. The component test does build its workflow through Assembly.Build. A proposal that a real Desk made was not looked at, nor was a screen reader's reading of the list. | 138658 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,415 tests passed

## Tool calls

- implement attempt 1: `read_file` 20, `search_files` 18, `build` 2, `test` 2, `look` 7, `plan_step` 1
- review attempt 1: `read_file` 15, `build` 1, `look` 7, `search_files` 5, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: "9 below" marker covers part of Decline at 390   Scene actions, the Desk, width 390, new proposal with Details closed: the "9 below" marker of the conversation list lies over the right part of the card's Decline button until the list is scrolled. The marker belongs to the conversation view, which this step was told not to change. Worth settling before or at SAL-PL-81f, where the person sees this card. - follow-up: SAL-PR-3 breaks in two at 390   Beside the title of the new proposal at width 390 the address tag wraps inside itself, as "SAL-PR-" and "3". The tag's markup in ProposalView.razor (p.fork) is older than this change; the longer title in the scene only shows it. Keeping an address tag on one line in salon.css would mend it. - follow-up: No test holds the compact form to no rights list   The new test in AssembledProposalViewTests covers an open card in full and an approved one. Nothing renders an open assembled proposal with Compact set, so listing the rights twice there would go unseen. The code is right today (inFull is false when compact), and the plan removes the compact form later, so a test is worth adding only if that form stays. - unverified: Card not seen in a real conversation   The card was seen only in the made-up scene actions, whose workflow is written by hand in MockWorkflows.ResearchAssembled. The component test does build its workflow through Assembly.Build. A proposal that a real Desk made was not looked at, nor was a screen reader's reading of the list."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
