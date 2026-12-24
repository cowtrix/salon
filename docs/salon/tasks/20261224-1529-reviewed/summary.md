---
task: 20261224-1529-reviewed
address: SAL-TK-808
workflow: reviewed
steps: SAL-PL-76k
stopped: reviewed
started: 2026-12-24T04:29:10Z
ended: 2026-12-24T04:36:20Z
branch: sal/tk-808
base: 9924f2e358390efbed0c89841bec59b8c5812b29
tokens: 182671
by-model: claude-opus-5-5=45531, claude-sonnet-5-5=91609
budget: 0
---

# Task 20261224-1529-reviewed

## Task

> This step places the last unplaced items: a planning task's questions and the Desk's drafts. It then marks the Desk's conversation and a task agent's conversation `Rowed`, so that every real conversation draws its actions in the lane beside the message that prompted each.
>
> Starting files and members:
> - `src/Salon.UI/QuestionWidgets.cs`, `Of(TaskView task)` (about line 54). It makes `ConversationItem($"q{thread.Number}", ...)` for each thread.
>   - `Of(QuestionThread)` (line 19) reads `QuestionAsked.StepId` / `ChoicesOffered.StepId`. See whether the thread or `TaskView` holds the attempt.
>   - Each item gets `Belongs` "Step plan of SAL-TK-796", adding the attempt where known, e.g. "Step plan of SAL-TK-796, attempt 2". Use the task's `Reference`, else its id.
>   - A task's conversation has no messages, so every item has its own row.
> - `src/Salon.Host/DeskFeed.cs`:
>   - `Conversation(id)` (about line 446). It returns `new Conversation(QuestionWidgets.Of(task))` for a task (about line 476); set `Rowed = true` there.
>   - The local `RowOf(long seq)` and `Unrowed(how)` (about lines 480–481) give proposals and forks their `Row`, or a `Belongs` from `ofWhom`, which is null for the Desk. Give the Desk's unrowed proposals and forks a `Belongs` too (e.g. "Proposed by the Desk").
>   - `PassedToDesk` (about line 664) items need a `Belongs` (e.g. "Passed up by Ada", from the Specialist's name).
>   - Escalations already carry `Row`/`Belongs` (SAL-PL-76j).
>   - `DraftsOf` (about line 515) builds `DraftItem`s. Give each `Row = RowOf(d.Made.Seq)`, else a `Belongs` such as "Draft for SAL-TK-745" (from `Made.Target`).
>   - Then set `Rowed = true` for the Desk too. After this, `Rowed` is true for every conversation `Conversation(id)` returns.
> - `src/Salon.UI/World/ConversationView.razor` and `src/Salon.UI/World/Widgets/DraftView.razor`:
>   - A draft keeps its text box and its three buttons (Return to Desk, the send button, Dismiss) in the lane, open at once, with no Details.
>   - A draft that has ended (subject moved on, replaced, dismissed, sent) is drawn as one line under its message, as other ended actions in the lane are. Check how the view draws ended lane items and follow it.
>   - Edits are kept in `Parts.Session.DraftEdits` under the key `salon draft {repository} {checkout} {id}` (DraftView, about lines 67–75). Moving the draft from above the list into the lane remounts it. Make sure it reads the kept edit and does not reset to the Desk's text.
> - **Ended plan choices.** `DeskFeed.Conversation` words a plan's choice asked at its landing gate "Gate {gate} of …" while it waits (about line 461). Once the plan lands, the same choice, now in `plan.EndedChoices` (about line 462), is worded "Choice {step} of …". Where `PlanChoiceView` or the plan tells that an ended choice was asked at a gate, keep "Gate {gate} of …" so the label does not change on landing. Say in your last message whether it could.
>
> Settled:
> - Item order and ids stay as they are; `ConversationRows` groups them.
> - A draft with neither `Row` nor `Belongs` must not remain.
> - Do not change `layout.md` or the manual in this step.
>
> Tests, first tier:
> - `tests/Salon.Host.Tests/`:
>   - copy `TaskQuestionChatTests.An_open_question_of_a_task_is_in_its_conversation_and_counts_as_open` (`tests/Salon.Host.Tests/TaskQuestionChatTests.cs`, line 84) to show a task's question has its step as `Belongs` and the conversation is `Rowed`;
>   - copy a test of `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs` (e.g. `A_send_back_draft_is_open_while_its_gate_waits_and_has_moved_on_once_the_gate_is_decided`, line 72) to show that a draft made in a turn has the `Row` of that turn's last message, and that the Desk's conversation is `Rowed`.
> - `tests/Salon.UI.Tests/`:
>   - copy `DraftItemTests.An_edit_is_kept_over_a_new_selection_a_Desk_reply_and_a_reload` (`tests/Salon.UI.Tests/DraftItemTests.cs`, line 188). Show that an edit made while the draft stood above the list is still in its box once the conversation is spread and `Rowed` and the draft stands in the lane;
>   - show that a draft whose subject has moved on is one line in its message's row;
>   - show that a task's question stands in a row of its own headed by its step.
> - Existing tests that assumed the Desk's conversation was not `Rowed` may need the spread off, or their expectations updated. Say which you changed and why.
>
> Done when `dotnet build` and the first tier pass.
>
> The step's line, as the user approved it: **Task agent and drafts join rows.** In `src/Salon.UI/QuestionWidgets.cs` and `src/Salon.Host/DeskFeed.cs`, each question or choice a planning task's agent put gets `Belongs` from its step (and attempt where known) because a task's conversation holds no messages; each Desk draft gets its `Row` from `ConversationState.RowOf` of the turn of its `DraftMade` (as `SAL-PL-76h` does for proposals), drawn in the actions lane as `SAL-PL-76c` set. A draft keeps its box and three buttons. Questions that no message prompted say so ("Step plan of SAL-TK-796"). With escalations (`SAL-PL-76j`), proposals (`SAL-PL-76h`) and drafts now all placed, the step makes the Desk's conversation and a planning task's agent's conversation `Rowed`; from here every real conversation is. First-tier tests in `tests/Salon.UI.Tests/` and `tests/Salon.Host.Tests/`: a task's question has its step as `Belongs` and a row of its own; a draft made in a turn stands beside that turn's last message; a draft whose subject has moved on is one line under its message; edits to a draft kept in the browser are not lost when the draft moves from the top to the lane; the Desk's and a task agent's conversations are `Rowed`.
>
> This is step SAL-PL-76k of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Task questions and the Desk's drafts now join rows, and every conversation `DeskFeed.Conversation` returns is `Rowed`. The build and the first-tier tests pass. I ran the UI and Host test projects in full, and I did not run the other test projects.  **Source changes** - **Task questions:** in `src/Salon.UI/QuestionWidgets.cs`, each question or choice gets `Belongs` "Step {step} of {Reference}". I add ", attempt N" only when N is above 1, because the example in the task shows no attempt for the first one. The attempt was always known, since `QuestionPut.Attempt` holds it. - **Rowed conversations:** in `src/Salon.Host/DeskFeed.cs`, a task's conversation, the Desk's and the other conversations are all `Rowed = true`. - **Drafts:** each draft takes `Row` from the turn of its `DraftMade`, as proposals do. A draft made outside any turn gets `Belongs` "Draft for {target}". - **Proposals and forks:** the Desk's unrowed ones now get "Proposed by the Desk" or "Asked by the Desk". - **Passed-up items:** they get "Passed up by {name}". - **Views:** `ConversationView.razor` and `DraftView.razor` needed no change. They already draw a rowed draft in the lane, and an ended one as a single line. `DraftView` reads the kept edit when it mounts.  **Tests added or changed** - **Host:**   - A task's question has its step as `Belongs`, and the conversation is `Rowed`.   - A draft made in a turn has the `Row` of that turn's last message, and the Desk is `Rowed`.   - A draft made outside a turn has "Draft for t". - **UI:**   - An edit made while the draft stood above the list is still in its box once it stands in the lane, with its three buttons.   - A draft whose subject has moved on is one line under its message.   - A task's question stands in a row headed by its step. - **Changed existing test:** `The_desks_turn_is_prompted_by_its_cause_and_its_conversation_is_not_in_rows` asserted that the Desk was not rowed. I renamed it to "…is_in_rows" and flipped the assertion.  **Ended plan choices:** I could not keep "Gate {gate} of …" after landing. Neither `PlanChoiceView` nor `EndedChoices` records which gate a choice was asked at, so after landing the label reads "Choice {step} of …". Fixing it means changing `src/Salon.Core/PlanView.cs`, which is outside this step's territory. I put this in the report as a follow-up.  I changed no package or project reference, and I did not touch `layout.md` or the manual. I ticked step `SAL-PL-76k` in the plan. | 91609 | 466c6765 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Ended gate choice still renamed on landing   `DeskFeed.Conversation` still labels `plan.EndedChoices` as "Choice {step} of …" even when the choice was asked at a gate. Before landing, the same choice reads "Gate {gate} of …". I agree with the author that nothing in territory could fix this. `PlanChoiceView` and `GateChoice` (`src/Salon.Core/PlanView.cs:106`, `PlanRun.cs:540`) don't record the gate, and `PlanStepView` has no `At`. Only `PlanDocument.GateOfChoice` knows, and `PlanView.Of` reads it at line 398 but drops the answer. A later step could give `PlanChoiceView` the letter of the gate it was asked at (`document.GateOfChoice(step)?.Letter`), and `DeskFeed` could then keep "Gate {gate} of …". - follow-up: Doc comments still say drafts are in the bar   `src/Salon.UI/IWorldFeed.cs:317` says the Desk's drafts "are drawn in the command bar and are no part of Items". The comment at `src/Salon.UI/World/ConversationView.razor:28` says "A draft is edited and sent in the bar only". Now that the Desk's conversation is always `Rowed`, a draft stands in the actions lane whenever the view is spread. These comments predate this task, but this change makes them wrong in the usual case. Step `SAL-PL-76m`, which updates the manual and `layout.md`, could fix these too. | 91062 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,296 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 15, `build` 1, `test` 3, `plan_step` 1, 6 refused
- review attempt 1: `read_file` 5, `search_files` 7, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Ended gate choice still renamed on landing   `DeskFeed.Conversation` still labels `plan.EndedChoices` as "Choice {step} of …" even when the choice was asked at a gate. Before landing, the same choice reads "Gate {gate} of …". I agree with the author that nothing in territory could fix this. `PlanChoiceView` and `GateChoice` (`src/Salon.Core/PlanView.cs:106`, `PlanRun.cs:540`) don't record the gate, and `PlanStepView` has no `At`. Only `PlanDocument.GateOfChoice` knows, and `PlanView.Of` reads it at line 398 but drops the answer. A later step could give `PlanChoiceView` the letter of the gate it was asked at (`document.GateOfChoice(step)?.Letter`), and `DeskFeed` could then keep "Gate {gate} of …". - follow-up: Doc comments still say drafts are in the bar   `src/Salon.UI/IWorldFeed.cs:317` says the Desk's drafts "are drawn in the command bar and are no part of Items". The comment at `src/Salon.UI/World/ConversationView.razor:28` says "A draft is edited and sent in the bar only". Now that the Desk's conversation is always `Rowed`, a draft stands in the actions lane whenever the view is spread. These comments predate this task, but this change makes them wrong in the usual case. Step `SAL-PL-76m`, which updates the manual and `layout.md`, could fix these too."

## Files reported changed

- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
- `tests/Salon.UI.Tests/DraftItemTests.cs`
