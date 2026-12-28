---
task: 20261228-0949-reviewed
address: SAL-TK-1070
workflow: reviewed
steps: SAL-PL-98a
stopped: reviewed
started: 2026-12-27T22:49:50Z
ended: 2026-12-27T23:39:36Z
branch: sal/tk-1070
base: c3e03015cd9691908f72b49643fdfe03c6938751
tokens: 848873
by-model: claude-opus-5-6=216077, claude-sonnet-5-6=416719
budget: 0
---

# Task 20261228-0949-reviewed

## Task

> Start here:
> - `SubjectWaits` and `DraftsOf` in `src/Salon.Host/DeskFeed.cs`: the judgment to move, and its one caller, which draws `DraftState.Moved`. The judgment reads the page's `TaskView` and `PlanView`, which the server's round does not have.
> - `DraftSends.Withdraw` in `src/Salon.Engine/DraftSends.cs`: the write under the log's lock. It checks the checkout (`Of`), refuses a draft being sent (`Sendable`), and first settles a claim whose process ended. `Why` there says "withdrawn by the Desk", which is no longer always true.
> - `WithdrawDraft` and the subject readers `TaskOf`, `GateSubject`, `EscalationSubject` and `LandingSubject` in `src/Salon.Engine/DeskRoom.cs`: how a subject is read from the logs, with "could not be read" kept apart from "does not wait".
> - `ProblemGone` in `src/Salon.Cli/MachineCommands.cs` and `PlanEscalations.Gone` in `src/Salon.Engine/PlanEscalations.cs`: whether a tied message's problem still stands. `Gone` answers false where that cannot be told.
> - `RunOnceAsync` in `src/Salon.Host/PlanRunner.cs`, and the method there that uses `_proposalWaits`: the pattern for something each round reads from the Desk's log, with one repository's failure logged and keeping no other from its turn. `ProposalWaits` in `src/Salon.Engine/ProposalWaits.cs` is the class to copy in shape, for its cached task reading and `_reader`. The round runs every 5 seconds, so read no task or plan where no open draft names it.
> - `DraftWithdrawn` in `src/Salon.Core/Desk.cs` and its fold in `src/Salon.Core/Conversation.cs`. A record in an old log has neither who nor why, and must still read, as withdrawn by the Desk.
> - `DraftView.razor` and `PendingItem.razor` in `src/Salon.UI/World/Widgets`: `PendingItem` already draws an ended item as one line that opens, with `Said` on it.
>
> What the line does not say, found in the code:
> - `SubjectWaits` gives false both where the subject moved on and where the task or the landing's plan is not found. The judgment needs three answers: waits, no longer waits, cannot be told. Only the second may close a draft.
> - A closed draft cannot be reopened, but the page's "moved on" can be undone. In `src/Salon.Core/PlanRun.cs` a failed `LandingChecked` or recheck clears `Landing`, and a later passing run on the same commit (`Rechecked`, `RecheckedAll`) sets the same gate and commit again. The draft's subject would then wait again. The person decided that salon closes "only the certain cases", a draft that "can never be sent". So a landing draft is not closed for a failed check or a held gate alone, while the same gate and commit may still be shown again. It is closed once that landing can no longer be the one that waits, for example because it was merged or sent back, or the plan was declined. The page may go on drawing such a draft as out of date, as `A_landing_draft_is_open_while_the_landing_waits_and_moved_on_once_its_checks_fail` expects.
> - Check the same for a tied message: see what `Open` of `PlanEscalationView` covers (`Escalations.Rechecking` is a passing state), and close only where the problem is gone, not while it is being rechecked.
>
> Settled:
> - There is one judgment, used by both the page and the round. `src/Salon.Engine/DraftSubjects.cs` is the place planned for it.
> - Closing a draft gives the Desk no turn.
> - `server.md`, under "A draft from the Desk", has two sentences to change, not one: "Salon withdraws no draft by itself", which is broken over two lines, and "Salon sends and withdraws nothing on this account" in the paragraph on tied messages. The `DraftWithdrawn { Id }` record is described there too.
> - `page.md`, under "Send a Desk's draft", says how an item ends and describes the `desk-drafts` scene. Keep the scene and that text in step, with a draft closed by salon in the scene.
>
> Tests:
> - Copy the fixture of `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs` (`StartAtGate`, `EscalatedPlan`, `Draft`, `Append`) for `DraftClosingTests.cs`. `A_tied_message_is_not_out_of_date_while_a_task_of_its_plan_cannot_be_read` shows how to make a log unreadable.
> - Beside the two cases the line names, cover a landing draft whose checks fail and then pass on the same commit, a draft being sent, a draft of another checkout, and an untied message.
> - `tests/Salon.Engine.Tests/DeskDraftToolTests.cs` and `EscalationTests.cs` call `withdraw_draft` with the draft's id alone, and `tests/Salon.Core.Tests/ConversationTests.cs` builds `DraftWithdrawn` with only an id.
>
> Say in your account which cases salon closes and which it leaves. The person judges from the account, at the gate after the next step, whether salon closes only drafts that can no longer be sent.
>
> The step's line, as the user approved it: **Salon closes overtaken drafts.** The judgment `SubjectWaits` of `src/Salon.Host/DeskFeed.cs` moves to where the server's round in `PlanRunner` can ask it too, and there is still one such judgment. The round records `DraftWithdrawn`, through `Salon.Engine`, for an open draft of this checkout whose subject no longer waits. `DraftWithdrawn` in `src/Salon.Core/Desk.cs` gains who closed the draft and why, and the ended draft shows both in `DraftView`. The draft is an item in the Desk's conversation in the bar, where `layout.md` says "Ended, it is one greyed line with no buttons". The one line therefore says who closed the draft and why, a long reason is cut short on the line, and the line opens to the whole reason and the text to copy. `withdraw_draft` takes a reason. Salon closes nothing where the task or plan was not found or not read in full, or where the draft is being sent. A message tied to no problem is never closed by salon. The step changes the line "Salon withdraws no draft by itself" of `docs/salon/manual/server.md`, adds to the pending item's shape in `layout.md` that an ended item says on its line who ended it and why, and updates `page.md`. A test, copied from the draft tests of the feed, is to catch a retry draft left open after its task merged, and a live draft closed because its task could not be read.
>
> This is step SAL-PL-98a of the plan in docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've finished the code, tests and docs, ticked the step and sent the report. This is the final account.  `SAL-PL-98a` is built: salon's round now withdraws open drafts that can never be sent. The build passes and the selected tests pass, including the five new ones in `DraftClosingTests.cs`. I didn't run the whole suite, which the check step does.  **What changed** - The page and the round now share one judgment, in `DraftSubjects.cs`, with a separate "cannot be told" answer that never closes a draft. - `DraftWithdrawn` records who and why, and old records read as the Desk's. The ended draft shows both, and `withdraw_draft` now requires a reason. - A withdrawal by salon gives the Desk no turn. - I updated `server.md`, `page.md`, `layout.md` and the `desk-drafts` scene.  **What salon closes**  \| Draft \| Closed when \| \|---\|---\| \| Send back or retry \| The task no longer waits at that gate opening or on that escalation (a paused task included) \| \| Landing send back \| The plan was declined; the landing was merged, sent back or reverted; or the plan's branch moved forward past the shown commit \| \| Message tied to a problem \| The plan was declined or has landed, or the problem is gone \|  **What it leaves open** - Drafts whose task or plan isn't found or can't be read in full. This includes a tied message while any open task of its plan is unreadable. - Drafts being sent, drafts of another checkout, replaced drafts and messages tied to no problem. - A landing draft while only a failed check, a held gate, an approval or a squash stands against it. - A tied message while its problem is being rechecked or a proposed mend holds it. - A tied message where a budget problem's spend can't be counted, or a failure's document can't be read.  The page may still show some of these as out of date.  **Not checked** - **The page itself:** `look` waited over 15 minutes for the machine and never started. Please open a withdrawn draft in `desk-drafts`: its one line should say who and why, cut short, and open to the whole reason and text. - **Assumptions:** closing relies on a task never waiting again on the same record, which I confirmed from the events. It also assumes nobody resets a plan's branch by hand. - **A returning problem:** if one comes back under the same key, such as a budget stop, its tied draft will already have been closed.  **Files changed outside the plan's list** - `TaskStates.cs`: reads which record opened the current gate or escalation. - `Factories.cs`: builds the round's new reader without changing `PlanRunner`'s constructor. - `salon.css`: styles the reason on the opened draft. - `DeskDraftToolTests.cs` and `EscalationTests.cs`: their `withdraw_draft` calls now pass a reason. | 416719 | 1ca6fe68 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: desk.md leaves out withdraw_draft's required reason   src/Salon.Core/Texts/desk.md describes withdraw_draft with "In `draft`, give the draft's address" and does not name `reason`, which McpToolServer.WithdrawDraft now requires and DeskRoom refuses when empty. It also does not say that salon now closes overtaken drafts itself. The tool's own schema does describe `reason`, so a Desk can still call it correctly. The files that SAL-PL-98a lists do not include desk.md, and SAL-PL-98b lists it, so that step can add both sentences. - follow-up: No test found that PlanRunner's round closes a draft   DraftClosingTests builds DraftClosings through ProposalWaitsFactory.Drafts and calls Close() itself, although its helper is named Round. My searches found no test that runs PlanRunner.RunOnceAsync with an overtaken draft, so the CloseDrafts call in src/Salon.Host/PlanRunner.cs could be removed and these tests would still pass. By reading, the call is there, runs every round (also while paused) and passes the same arguments as the tests. One case that drives RunOnceAsync once over a merged task's retry draft would hold it. - follow-up: No test found for a salon closing during a Desk's turn   In src/Salon.Core/Conversation.cs a DraftWithdrawn by salon leaves OpenActs as it is, so that closing a draft made in the open turn does not make that turn look as if it offered nothing and earn the Desk a follow-up turn. I found the rule sound by reading. The tests of this change do not cover it: dropping the `x.By == DraftWithdrawn.Salon` condition would fail none of the five in DraftClosingTests. - unverified: A budget stop that returns after its draft was closed   The author says that a problem which returns under the same key, such as a plan's budget stop, finds the message draft for it already closed. I did not reproduce this. The task asks for a tied message to close once its problem is gone, so the closing follows the task; the Desk would have to draft the message again. | 432154 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,354 tests passed

## Tool calls

- implement attempt 1: `read_file` 43, `search_files` 47, `build` 3, `test` 2, `look` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 20, `build` 1, `look` 5, `search_files` 23, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- refused: implement attempt 1: `read_file` refused 3 times: "line and lines do not go with count. Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166892, 166948
- waited: 8 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: desk.md leaves out withdraw_draft's required reason   src/Salon.Core/Texts/desk.md describes withdraw_draft with "In `draft`, give the draft's address" and does not name `reason`, which McpToolServer.WithdrawDraft now requires and DeskRoom refuses when empty. It also does not say that salon now closes overtaken drafts itself. The tool's own schema does describe `reason`, so a Desk can still call it correctly. The files that SAL-PL-98a lists do not include desk.md, and SAL-PL-98b lists it, so that step can add both sentences. - follow-up: No test found that PlanRunner's round closes a draft   DraftClosingTests builds DraftClosings through ProposalWaitsFactory.Drafts and calls Close() itself, although its helper is named Round. My searches found no test that runs PlanRunner.RunOnceAsync with an overtaken draft, so the CloseDrafts call in src/Salon.Host/PlanRunner.cs could be removed and these tests would still pass. By reading, the call is there, runs every round (also while paused) and passes the same arguments as the tests. One case that drives RunOnceAsync once over a merged task's retry draft would hold it. - follow-up: No test found for a salon closing during a Desk's turn   In src/Salon.Core/Conversation.cs a DraftWithdrawn by salon leaves OpenActs as it is, so that closing a draft made in the open turn does not make that turn look as if it offered nothing and earn the Desk a follow-up turn. I found the rule sound by reading. The tests of this change do not cover it: dropping the `x.By == DraftWithdrawn.Salon` condition would fail none of the five in DraftClosingTests. - unverified: A budget stop that returns after its draft was closed   The author says that a problem which returns under the same key, such as a plan's budget stop, finds the message draft for it already closed. I did not reproduce this. The task asks for a tied message to close once its problem is gone, so the closing follows the task; the Desk would have to draft the message again."

Said by agents, in their own words:

- implement attempt 1:
  > `look` waited in line for the machine's memory and processors for over 15 minutes (1 of 7), in three calls of 5 minutes, and never started, so the changed page was not looked at within the step's 30 minutes. An early place in line kept while the agent writes docs, or a smaller claim for one picture, would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/DraftSends.cs`
- `src/Salon.Engine/DraftSubjects.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/TaskStates.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/DraftView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/DeskDraftToolTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Host.Tests/DraftClosingTests.cs`
