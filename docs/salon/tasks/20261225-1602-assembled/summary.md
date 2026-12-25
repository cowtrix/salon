---
task: 20261225-1602-assembled
address: SAL-TK-879
workflow: assembled
stopped: gate
started: 2026-12-25T05:02:31Z
ended: 2026-12-25T05:39:21Z
branch: sal/tk-879
base: d4922d52bd6708b78b3d454b85294b4b1bce90ff
tokens: 849732
by-model: claude-opus-5-6=171919, claude-sonnet-5-6=505894
budget: 0
---

# Task 20261225-1602-assembled

## Task

> A repository's Desk records texts for the person to send with the tool `draft_act`. Such a draft can go out of date and stay on offer. Example: a draft asked a plan's owner to name a failing check. Four minutes later the owner named the cause, and the draft still waited for the person.
>
> WANTED
>
> 1. The Desk can withdraw a draft of its own that is not sent, dismissed or being sent, as it can withdraw a proposal.
> 2. A `message` draft to a plan's owner, written for a problem passed up to the Desk, is tied to that problem. Once the problem is settled, or replaced by a later one, the page shows the draft as out of date and it no longer waits on the person.
>
> NOT WANTED
>
> - Salon sending, withdrawing or deleting a draft by itself.
> - A change to how the person sends or dismisses a draft, apart from the one refusal named in part 2.
> - A message draft for no particular problem, or to a Specialist, stays open as now. Logs written before this change must still read, and their drafts behave as now.
>
> WHAT EXISTS
>
> - Drafts for the other three acts (`send_back`, `retry_with_note`, `send_back_landing`) already go out of date: their subject names the record that opened it. `DraftState.Moved` in `src/Salon.UI/IWorldFeed.cs` is drawn by `src/Salon.UI/World/Widgets/DraftView.razor` as "Its subject has moved on", with no buttons and the text kept. Use this state for part 2.
> - A message's subject is only `message to <recipient>` (`DraftActs.RecipientSubject`, `src/Salon.Core/Desk.cs`), and `SubjectWaits` in `src/Salon.Host/DeskFeed.cs` answers true for it always.
> - No tool withdraws a draft. Only a later draft for the same target and act replaces one.
>
> PART 1: `withdraw_draft`
>
> - A tool for the Desk only, which takes the draft's address (`...-PR-n`). Add it where `withdraw_proposal` is: the tool names, `Desk.Tools` and the template values in `src/Salon.Core/Desk.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, and `Carry` in `src/Salon.Engine/DeskRoom.cs`.
> - A new event, `DraftWithdrawn`, beside `DraftDismissed` in `Desk.cs`. It must also be registered in `src/Salon.Core/Events.cs` and folded in `src/Salon.Core/Conversation.cs`.
> - Follow `ProposalAnswers.Withdraw` in `src/Salon.Engine/ForkAnswers.cs`: the check and the write are one act under the log's lock (`RecordIf`), so a withdrawal and a send pressed at the same moment cannot both hold.
> - Refuse, each with its own reason, a draft that is sent, dismissed, withdrawn already, being sent, replaced, of another checkout, unknown, or a fork option's draft that is not live yet. A claim left by a send that died is treated as `src/Salon.Engine/DraftSends.cs` treats it. A draft that is out of date may be withdrawn.
> - The page shows a withdrawn draft as ended, withdrawn by the Desk: no buttons, the text kept to copy. Edits the person had begun are treated as for a dismissed draft. A send or a dismissal of a withdrawn draft is refused in words that say it was withdrawn (`Why` in `DraftSends.cs`).
> - Check whether `WaysToAct.Offers` in `Conversation.cs`, which counts a `DraftMade`, should still count a draft withdrawn in the same turn. A withdrawn draft gives the person nothing to press.
>
> PART 2: the tie
>
> - An optional `about` on `draft_act`, and in a fork option's `draft`, which holds the name salon gave the matter, such as `SAL-PL-12/SAL-TK-5`. `DraftAct` and `Choose` in `DeskRoom.cs` share `CheckDraft`; put the check there. `OptionDraft` is in `src/Salon.Core/Questions.cs`.
> - Resolve `about` as `PassUp` in `DeskRoom.cs` does, through `PlanEscalations.Named`. Each occurrence of a problem has its own `Key`, so a later problem with the same name has another key. The tie must hold the key, not only the name.
> - It is allowed for a matter the Desk has already passed up to the person. It is refused for a matter salon has not told the Desk of, one that no longer stands, one of a plan other than the target, and with any act but `message`.
> - Keep the tie in the existing `Subject` string, through a helper in `DraftActs` that writes and reads it. `OptionDraft` and the send carry the subject already, so no log field is needed, and an older subject reads as tied to nothing.
> - Where `about` is left out while a matter of that plan stands with the Desk, the draft is still recorded, and the tool's answer says that it is tied to nothing and how to tie it.
> - In `SubjectWaits`, a tied message waits while the plan's open escalations hold its key (`Plan.Escalations`, `PlanEscalationView` in `src/Salon.Core/PlanView.cs`). Passing the matter to the person does not end the draft. A settled matter does, and so does a later one with another key.
> - Trap: the read of the escalations can fail or not have been made yet (`ReadEscalations` in `src/Salon.Host/FolderTaskFeed.cs`). That must not show the draft as out of date.
> - A send of a tied message whose problem no longer stands, for example from a page opened earlier, is refused as the other three acts are, and the draft stays unsent. See `TargetHolds` and `SayToOwnerAsync` in `src/Salon.Cli/MachineCommands.cs`. An untied message is sent as now.
>
> TEXTS, IN THE SAME CHANGE
>
> - `src/Salon.Core/Texts/desk.md`: describe the new tool beside `{{withdrawProposal}}`, and `about` beside `{{draftAct}}`. In the paragraph on drafting notes and messages, say to give `about` for a message written for a problem, and to withdraw a draft that is no longer needed and tell the person so.
> - `docs/salon/manual/server.md`: the `withdraw_proposal` entry and "A draft from the Desk". That section says that salon does not yet show drafts on the page. It does, so correct it.
> - `docs/salon/manual/page.md`, "Send a Desk's draft": when an item ends.
> - `src/Salon.Mock/Scenes.cs`, `DeskDrafts`: add a withdrawn draft and an out-of-date message. Look at the scene in the browser, wide and at 390 pixels.
>
> TESTS TO COPY
>
> - Out of date on the page: `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`, which uses real task and plan logs. Cover: the problem stands; it was passed to the person and stands; it is settled; a later one with the same name took its place; the read failed; an untied message.
> - Withdrawal and its refusals: the proposal withdrawal tests in `tests/Salon.Engine.Tests/DeskRoomTests.cs`, and `DraftSendsTests.cs` beside it for a claimed draft.
> - Fork option: `tests/Salon.Engine.Tests/DeskForkDraftTests.cs`. Escalations to the Desk: `EscalationTests.cs` in the same folder.
> - Refused send and older logs: `tests/Salon.Host.Tests/DraftCommandTests.cs`. Drawing: `tests/Salon.UI.Tests/DraftItemTests.cs`.
> - Two guard tests list every tool and need the new one: `tests/Salon.Core.Tests/DeskTests.cs` and `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`.
>
> DONE WHEN
>
> The Desk can withdraw an open draft and is refused with a reason otherwise. A tied message leaves the person's list when its problem is settled or replaced, and not before. Untied messages and older logs behave as before. The manual says what the code does. If the code turns out to contradict this description, say so in the report and do not work round it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both parts are in. The Desk can now withdraw an open draft with `withdraw_draft`, and a message tied to a problem stops waiting on the person once that problem is settled or replaced.  - **Withdrawing:** it is refused, with its own reason, for every case the task lists. The page shows a withdrawn draft as ended, with no buttons and the text kept to copy. - **Tying:** `draft_act` and a fork option's draft take an optional `about`. A tied message whose problem has gone is shown as out of date, and sending it is refused. Untied messages and older logs behave as before. - **Also updated:** the Desk's instructions, both manual pages, the `desk-drafts` mock scene and the tests.  The build passes, as do the tests I selected for drafts, the Desk tools, escalations, MCP, the text rules and the UI. I did not run the full filtered suite, which the check step runs, or try it with a real Desk agent.  Things to know:  - **Send check timing:** unlike the other three acts, the tied-message check is not made under the target log's lock. A problem that settles in the instant before sending still gets the message. - **Problem keys:** the task says each occurrence of a problem has its own key. That holds after a retry, but an escalation that came back without a new attempt would keep the same key. - **Drafts that stay open:** a tied draft stays open if the plan's problems can't be read in full, or the plan is no longer listed. - **Narrow screens:** at 390 pixels the ended reason is cut off ("Withdra…"). This comes from the shared item header and affects the older states too, so I left it as a follow-up. | 430145 | ac8bd130 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both parts of SAL-TK-879 are in, and the failure that sent the task back is fixed. I found one case where the code doesn't match the task's description (problem keys, below).  **The fix in this attempt:** `DraftSubjectFeedTests` built a `TaskArchive` directly, so the tier check counted it as starting a process, though it starts none. It now uses the shared `ArchiveAt` helper. That is the only change since the last attempt.  **What the task now does** - **Withdrawing:** the Desk has a `withdraw_draft` tool, refused with its own reason in each case the task lists. The page shows a withdrawn draft as ended, with no buttons and the text kept to copy. - **Tying:** `draft_act` and a fork option's draft take an optional `about`. Once that problem is settled or replaced, the message shows as out of date and sending it is refused. Untied messages and older logs behave as before. - **Also updated:** the Desk's instructions, `server.md`, `page.md`, the `desk-drafts` scene and the tests. No packages or project references were added.  **Checked:** the tier test and the draft, Desk, escalation, MCP and text-rule tests I selected pass (189 tests). I did not rerun the full filtered suite; on the last check run, the tier test was its only failure.  **Where the description and the code differ** - The task says each occurrence of a problem has its own key. A task that escalates again without starting a new step attempt keeps the same key. A tied draft written for the first occurrence would then be open again for the second. I found this by reading the code and did not reproduce it.  **Limits** - **Send check timing:** unlike the other three acts, the tied-message check isn't made under a log lock. A problem that settles just before sending still gets the message. - **Drafts that stay open:** a tied draft stays open if the plan's problems can't be read in full, or the plan is no longer listed. - **Narrow screens:** at 390 pixels the ended reason is cut off ("Withdra…"), as seen in the last attempt. It comes from the shared item header and affects the older ended states too, so I left it.  **Not verified:** no real Desk agent has used `withdraw_draft` or `about`. | 75749 | 0274ecae |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A repeated escalation can keep its key and reopen a draft   The task says each occurrence of a problem has its own key. Owner.TaskKey (src/Salon.Core/Owner.cs:73) is the task id, its standing and the count of attempts. Driver.cs can append Escalated before a step starts (for example `Unauthorised()` or a missing search key, about lines 1606-1624). A retry that stops there again adds no attempt, so the second escalation has the first one's key. A draft tied to the first is then open again and can be sent. The author reported this and did not work round it, as the task asks. I confirmed it by reading the code, not by running it. The mend belongs in the key, which other readers share, so it needs a task of its own. - follow-up: A partial read of escalations is not retried by itself   In src/Salon.Host/FolderTaskFeed.cs (about line 655) the retry with nothing moved looks at `Escalations.Failed` and `Escalations.Spent is not null`, and not at the new `Partial`. If a task's log could not be opened for a moment while the budget was counted, `EscalationsRead` can stay false until a log moves or the plan is read again in full. That full read comes after UnmetLook for most running plans, but not where tasks are under way and no step is next. Meanwhile a tied draft whose problem is settled still shows as open. This errs on the side the task asks for, and the send check reads the logs itself and still refuses. Adding `Partial` to that condition would close it. Found by reading, not reproduced. - follow-up: server.md lists withdraw_draft among the three commands   docs/salon/manual/server.md, "Sending, dismissing, returning and withdrawing a draft", opens with "Three commands act on a draft ... None needs a turn of the Desk". The list below it now also holds `withdraw_draft`, which is a tool the Desk calls in its own turn. The entry itself is correct. It would read better as a paragraph after the list. - unverified: No real Desk has used withdraw_draft or about   The tools were exercised with the fake provider and the MCP server tests only. Whether a Desk gives `about` when it should, and withdraws drafts it no longer needs, rests on the wording of desk.md. | 343838 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ED2BFECACF86C526`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,774 tests passed

## Tool calls

- implement attempt 1: `search_files` 52, `read_file` 72, `build` 2, `test` 5, `report` 1, `look` 5, 1 refused
- implement attempt 2: `read_file` 6, `search_files` 9, `test` 1
- review attempt 1: `read_file` 22, `build` 1, `search_files` 16, `test` 2, `look` 4, 3 refused

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166862, 169321
- waited: 7 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "This file has 6 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: A repeated escalation can keep its key and reopen a draft   The task says each occurrence of a problem has its own key. Owner.TaskKey (src/Salon.Core/Owner.cs:73) is the task id, its standing and the count of attempts. Driver.cs can append Escalated before a step starts (for example `Unauthorised()` or a missing search key, about lines 1606-1624). A retry that stops there again adds no attempt, so the second escalation has the first one's key. A draft tied to the first is then open again and can be sent. The author reported this and did not work round it, as the task asks. I confirmed it by reading the code, not by running it. The mend belongs in the key, which other readers share, so it needs a task of its own. - follow-up: A partial read of escalations is not retried by itself   In src/Salon.Host/FolderTaskFeed.cs (about line 655) the retry with nothing moved looks at `Escalations.Failed` and `Escalations.Spent is not null`, and not at the new `Partial`. If a task's log could not be opened for a moment while the budget was counted, `EscalationsRead` can stay false until a log moves or the plan is read again in full. That full read comes after UnmetLook for most running plans, but not where tasks are under way and no step is next. Meanwhile a tied draft whose problem is settled still shows as open. This errs on the side the task asks for, and the send check reads the logs itself and still refuses. Adding `Partial` to that condition would close it. Found by reading, not reproduced. - follow-up: server.md lists withdraw_draft among the three commands   docs/salon/manual/server.md, "Sending, dismissing, returning and withdrawing a draft", opens with "Three commands act on a draft ... None needs a turn of the Desk". The list below it now also holds `withdraw_draft`, which is a tool the Desk calls in its own turn. The entry itself is correct. It would read better as a paragraph after the list. - unverified: No real Desk has used withdraw_draft or about   The tools were exercised with the fake provider and the MCP server tests only. Whether a Desk gives `about` when it should, and withdraws drafts it no longer needs, rests on the wording of desk.md."

Said by agents, in their own words:

- implement attempt 2:
  > A new first-tier test failed `TestTierTests` at the check, costing an attempt: the scan counts the text `new TaskArchive(` as starting a process even over the simulated repository, and its failure names the class but not the text that matched. AGENTS.md or the failure message naming the match, and `ArchiveAt` in SimulatedHost.cs, would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Questions.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/DraftSends.cs`
- `src/Salon.Engine/PlanEscalations.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/DraftView.razor`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskDraftToolTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/DraftItemTests.cs`
