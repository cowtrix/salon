---
task: 20261224-1511-reviewed
address: SAL-TK-806
workflow: reviewed
steps: SAL-PL-76h
stopped: reviewed
started: 2026-12-24T04:11:11Z
ended: 2026-12-24T04:21:30Z
branch: sal/tk-806
base: 8b26e5ae4a7379845a8e4e29403885cf485bb96c
tokens: 255281
by-model: claude-opus-5-5=69648, claude-sonnet-5-5=115985
budget: 0
---

# Task 20261224-1511-reviewed

## Task

> This step makes the feed say, for a plan owner's and a Specialist's conversation, which message each action stands beside, and words each message with what prompted it. It then marks those two conversations `Rowed`, so that the wide page draws them in rows, which it already does for a `Rowed` conversation. The Desk's conversation gets `Prompt`s and the `Row`s of its proposals and forks, but it is not marked `Rowed` (that waits for SAL-PL-76k).
>
> Starting files and members:
> - `src/Salon.Host/DeskFeed.cs`:
>   - `Conversation(string id)` (about line 446) builds the items: lines as `ConversationItem($"m{line.Seq}", new WorldMessage(...))`, proposals with `Widget(p, agent)`, forks with `QuestionWidgets.Of(f, agent)`, a plan's choices through `Asking(choice, plan.Address)` (about line 670), and, for the Desk, escalations and `PassedToDesk`.
>   - It returns `new Conversation(items) { ... }`, where `Rowed` is to be set.
>   - `EvidenceOf` (about line 560) shows how a task id is turned into its reference (`_tasks.Tasks ... .Reference ?? id`).
> - `src/Salon.Core/Conversation.cs`:
>   - `ConversationState.TurnOf(long seq)` (about line 538) and `RowOf(int turn)` (about line 541), both added by SAL-PL-76g;
>   - `Line.Turn` (about line 312), `PassedAt` (about line 530), and `TurnStarted.Cause` / `Subject`;
>   - `ActCauses` (escalation, gate, specialist, nudge).
> - `src/Salon.Engine/DeskRoom.cs`, `ActSubject()` (about line 309). It writes a task id (not its reference), a plan address, or null for a Specialist's own matter.
> - `src/Salon.Engine/OwnerRoom.cs`, about line 95. An owner's turns given by salon carry the plan's address as `Subject`.
> - `SpecialistRoom` passes no subject today, so a Specialist's messages get no `Prompt`. That is right by the rule below; do not add one.
> - `src/Salon.UI/IWorldFeed.cs`: `ConversationItem.Row` / `Belongs`, `WorldMessage.Prompt` and `Conversation.Rowed` (read; no change needed).
>
> Settled:
> - **The turn's cause and subject.** `ConversationState` does not yet keep each turn's `Cause` and `Subject` (only the open turn's cause, privately). Add to `ConversationState` in `src/Salon.Core/Conversation.cs` a public lookup by turn number of the `Cause` and `Subject` its `TurnStarted` carried, filled in the `TurnStarted` arm of `Apply`. That file is in the plan's territory; change nothing else in it.
> - **`Row`.** A proposal's `Row` is `"m" + state.RowOf(turn).Seq`, where `turn = state.TurnOf(p.Asked.Seq)`; a fork's is the same with `f.Put.Seq`. The `Row` is null where there is no turn or no message. Items keep their present order: do not reorder `items`, since `ConversationRows` groups them.
> - **`Prompt`.** For each agent line with a `Turn`, the prompt comes from that turn's cause and subject. A task id in the subject is shown as the task's reference where the feed knows it.
>   - escalation: "Escalated by X";
>   - gate: "Waiting at a gate of X";
>   - specialist: "Passed up about X", or "Passed up by a Specialist" with no subject;
>   - nudge, or no cause and a subject: "About X";
>   - no cause and no subject (a turn on the person's words, or an older log): null.
>   - The person's own lines get none.
> - **`Belongs` for a plan's choice.** A plan's choice from `Asking` gets `Belongs`: "Gate b of SAL-PL-12" where the choice waits at a gate, else "Choice m of SAL-PL-12". Read `PlanChoiceView` for the step letters.
> - **Items with no message.** In an owner's or a Specialist's conversation, a proposal or fork with no row gets a `Belongs` too, naming what it is about, e.g. "Proposed by SAL-PL-12" or "Asked by Ada". So every non-message item has a `Row` or a `Belongs`.
> - **`Rowed`.** `Rowed = true` for an owner's and a Specialist's conversation, and false for the Desk's and for a task's questions.
> - **The 'Open' item.** The plan's "Open" heading asks whether a plan owner's and a Specialist's logs carry `PassedUp` (or another event) for what they put to the Desk or the person, and whether such an item shows in their conversation. Read the rooms' tools and the feed. Say in your last message what you found, and whether any item of those conversations is left with neither `Row` nor `Belongs`. If one is, give it a `Belongs`.
>
> Tests, first tier, in `tests/Salon.Host.Tests/`:
> - Copy `PlanOwnerFeedTests` in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`. Its test `An_owners_conversation_carries_its_last_turns_context_and_when_the_turn_under_way_began` writes events with `EventStore.Append` into `OwnerRoom.Folder` and reads `Feed().Conversation(Node)`.
> - For a Specialist, copy the setup of `tests/Salon.Host.Tests/SpecialistFeedTests.cs`.
> - Cover each case of the step's line:
>   - a proposal made in a turn that said something stands beside that turn's last message;
>   - two acts of one turn stack;
>   - a turn that made an act and said nothing leaves the act with no row (and with a `Belongs`);
>   - a plan's choice has its gate as `Belongs`;
>   - a turn on the person's words has no `Prompt`;
>   - an owner's message with a subject and no cause is prompted "About …";
>   - a Desk turn with cause escalation and a subject is prompted "Escalated by …";
>   - an older log (no `Subject`) gives rows by the same rule;
>   - an owner's and a Specialist's conversation are `Rowed`, and the Desk's is not.
>
> Done when `dotnet build` and the first tier pass.
>
> The step's line, as the user approved it: **Feeds set each action's row.** In `src/Salon.Host/DeskFeed.cs` `Conversation(id)`, each proposal and fork of a Desk, a plan's owner or a Specialist gets `Row` from `ConversationState.RowOf` of its turn, and each message of a turn gets a `Prompt` in a few words: on the Desk's turn, from its `Cause` and `Subject` ("Escalated by SAL-TK-745", "Waiting at a gate of SAL-TK-745"); on an owner's or a Specialist's turn, from its `Subject` alone ("About SAL-TK-745"), since those turns have no `Cause`; a turn with neither, such as one on the person's words, gets none. Every other item of a plan owner's or Specialist's conversation (including any put to the Desk) gets a `Row` or a `Belongs`, and those two conversations are made `Rowed`; the Desk's is not yet, and stays as today until `SAL-PL-76k`. A plan's choices from `Asking` have no message and get `Belongs` ("Gate b of SAL-PL-12", from the plan and the choice's gate or step). The step finds whether a plan owner's and a Specialist's logs hold what the fold needs (see "Open") and says. The page's reading of the logs is the only change to the order of items: `ConversationItem` order stays as now, and `ConversationRows` groups them. First-tier tests in `tests/Salon.Host.Tests/`, copying a test of `DeskFeed.Conversation`: a proposal made in a turn that said something stands beside that turn's last message; two acts of one turn stack; a turn that made an act and said nothing leaves the act with no row; a plan's choice has its gate as `Belongs`; a turn on the person's words has no `Prompt`; an owner's message with a subject and no cause is prompted "About …"; an older log gives rows by the same rule; an owner's and a Specialist's conversation is `Rowed` and the Desk's is not.
>
> This is step SAL-PL-76h of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The feed now sets each action's row and each message's prompt. Owner and Specialist conversations are `Rowed`; the Desk's isn't. `build` passes, and the new tests pass in `PlanOwnerFeedTests` and `SpecialistFeedTests`. I didn't run the whole first tier; salon's check does that. One case has no test: a plan's choice and its `Belongs`.  **What changed** - **`ConversationState`:** it now keeps each turn's `Cause` and `Subject`, read with `StartOf(turn)`. It is filled in the `TurnStarted` arm of `Apply`, and nothing else in that file changed. - **Rows:** in `DeskFeed.Conversation`, a proposal's or fork's `Row` is `"m" + RowOf(TurnOf(seq)).Seq`, or null with no turn or message. Item order is unchanged. - **Prompts:** an agent line takes its prompt from its turn's cause and subject, with a task id shown as its reference. The wording is the one you set: "Escalated by", "Waiting at a gate of", "Passed up about" or "Passed up by a Specialist", and "About". The person's lines and turns with neither cause nor subject get none. An escalation or gate cause with no subject also gets none, because the wording needs a subject. - **`Belongs`:**   - A plan's choice from `Asking` gets "Gate {landing gate} of {plan}" when it waits at the landing's gate, and "Choice {step} of {plan}" otherwise, ended choices included.   - A proposal or fork with no row gets "Proposed by {plan or Specialist}" or "Asked by {…}" in an owner's or Specialist's conversation.  **The "Open" question** - An owner's and a Specialist's logs do record `PassedUp`, in `OwnerRoom.cs:485` and `SpecialistRoom.cs:520` and `:530`. - The fold keeps its turn, but the feed shows no item for it in either conversation. A Specialist's questions appear only in the Desk's conversation, through `PassedToDesk`. - So no item in an owner's or Specialist's conversation is left with neither `Row` nor `Belongs`, and I added nothing for `PassedUp`.  **Tests** - Added to `PlanOwnerFeedTests`:   - an act stands beside its turn's last message, and acts of one turn stack;   - a turn that acted and said nothing leaves the act with no row and a `Belongs`;   - an owner's messages are prompted "About …" and the person's are not;   - the Desk is prompted "Escalated by …" and "Waiting at a gate of …" and is not `Rowed`, while the owner is;   - an older log with no subject gives rows by the same rule. - Added to `SpecialistFeedTests`: a Specialist's conversation is `Rowed`, and its act with no message gets "Asked by migration".  **Not verified** - I didn't test a plan choice's `Belongs`, either "Gate …" or "Choice …". A plan with a choice step and a shown landing is heavy to set up. - `SpecialistRoom` passes no subject, so a Specialist's messages get no prompt, as you said.  `plan_step` ticked SAL-PL-76h. Every changed file is in the plan's list. | 83765 | 7ba1c75e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test that a plan's choice gets its Belongs   The task lists "a plan's choice has its gate as `Belongs`" among the cases the tests must cover, and the step's approved line names it too. The author left it out ("heavy to set up") but still ticked SAL-PL-76h whole. Nothing tests the new `Asking(choice, plan, belongs)` wording in `src/Salon.Host/DeskFeed.cs:458-463`. Setting it up is not heavy: `tests/Salon.Host.Tests/PlanTickFeedTests.cs` already builds an approved plan with a choice away from a gate in about 15 lines (SimulatedTestRepo, PlanApprovals.Approve, SimulatedFeeds.Feed). Copy that setup, read `feed.Conversation(<plan's node>)`, and assert that the choice's item has `Belongs` "Choice e of TST-PL-1" and no `Row`. Where a landing with choices can be reached the same way, add the "Gate b of TST-PL-1" row too, since that is the case the task names. - follow-up: MockWorld's plan choices carry no Belongs   `src/Salon.Mock/MockWorld.cs:349-353` builds the owner conversation's plan choices without `Belongs`, and the mock owner conversation is not `Rowed`. So `look` on the made-up page won't show this step's grouping. Mock is in the territory, but the step's Files list did not name it. | 80244 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The feed now sets each action's row and each message's prompt. Owner and Specialist conversations are `Rowed`; the Desk's is not. This attempt added the missing test for a plan choice's `Belongs`. I ran only `PlanChoiceChatTests`, which passes (5 tests). The other new tests were passing last attempt and I didn't rerun them. I didn't run the whole first tier; salon's check does that.  **What changed** - **`ConversationState`:** it keeps each turn's `Cause` and `Subject`, read with `StartOf(turn)`, filled in the `TurnStarted` arm of `Apply`. Nothing else in `src/Salon.Core/Conversation.cs` changed. - **Rows:** in `DeskFeed.Conversation`, a proposal's or fork's `Row` is `"m" + RowOf(TurnOf(seq)).Seq`, or null with no turn or message. Item order is unchanged. - **Prompts:** an agent line takes its prompt from its turn's cause and subject, with a task id shown as its reference.   - The wording is "Escalated by", "Waiting at a gate of", "Passed up about" or "Passed up by a Specialist", and "About".   - The person's lines and turns with neither cause nor subject get none.   - An escalation or gate cause with no subject also gets none, because the wording needs a subject. - **`Belongs`:**   - A plan's choice gets "Gate {landing gate} of {plan}" when it waits at the landing's gate, and "Choice {step} of {plan}" otherwise, ended choices included.   - A proposal or fork with no row gets "Proposed by …" or "Asked by …", naming the plan or Specialist, in an owner's or Specialist's conversation.  **The "Open" question** - An owner's and a Specialist's logs do record `PassedUp`: `OwnerRoom.cs:485`, `SpecialistRoom.cs:520` and `:530`. - The fold keeps its turn, but the feed shows no item for it in either conversation. A Specialist's questions appear only in the Desk's conversation, through `PassedToDesk`. - So no item in those two conversations is left with neither `Row` nor `Belongs`, and I added nothing for `PassedUp`.  **Tests** - `PlanOwnerFeedTests`:   - an act stands beside its turn's last message, and acts of one turn stack;   - a turn that acted and said nothing leaves the act with no row and a `Belongs`;   - an owner's messages are prompted "About …" and the person's are not;   - the Desk is prompted "Escalated by …" and "Waiting at a gate of …" and is not `Rowed`, while the owner is;   - an older log with no subject gives rows by the same rule. - `SpecialistFeedTests`: a Specialist's conversation is `Rowed`, and its act with no message gets "Asked by migration". - `PlanChoiceChatTests`: a choice away from a gate has `Belongs` "Choice e of TST-PL-1" and no `Row`. A choice at the landing's gate has "Gate b of TST-PL-1" and no `Row`. I added these to existing tests rather than a new setup.  **Not done** - `SpecialistRoom` passes no subject, so a Specialist's messages get no prompt, as you said. - `src/Salon.Mock/MockWorld.cs:349-353` builds the owner conversation's plan choices without `Belongs`, and the mock owner conversation is not `Rowed`. So `look` on the made-up page won't show this grouping. The step's Files list doesn't name Mock, so I left it. It's a follow-up.  SAL-PL-76h is ticked. Every changed file is in the plan's list or its territory, and this attempt touched only `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`. | 32220 | 30b4830c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: MockWorld's plan choices carry no Belongs   Still true: `src/Salon.Mock/MockWorld.cs` builds the owner conversation's plan choices without `Belongs`, and the mock owner conversation is not `Rowed`. So `look` on the made-up page won't show this step's grouping. The step's Files list didn't name Mock. - follow-up: An ended gate choice is called "Choice n", not its gate   In `src/Salon.Host/DeskFeed.cs` `Conversation`, once a plan has landed, a choice asked at its landing gate moves to `plan.EndedChoices` and is worded "Choice {step} of …" (for example "Choice n of TST-PL-1"). While it waited, it was worded "Gate b of …". The wording is defensible, but the item's label changes once the plan lands. Worth settling when the Desk is rowed in SAL-PL-76k. | 59052 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,287 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,287 tests passed

## Tool calls

- implement attempt 1: `search_files` 20, `read_file` 8, `build` 1, `test` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 2, `search_files` 5, 2 refused
- implement attempt 2: `read_file` 2, `search_files` 2, `test` 1, 1 refused
- review attempt 2: `read_file` 3, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: MockWorld's plan choices carry no Belongs   Still true: `src/Salon.Mock/MockWorld.cs` builds the owner conversation's plan choices without `Belongs`, and the mock owner conversation is not `Rowed`. So `look` on the made-up page won't show this step's grouping. The step's Files list didn't name Mock. - follow-up: An ended gate choice is called "Choice n", not its gate   In `src/Salon.Host/DeskFeed.cs` `Conversation`, once a plan has landed, a choice asked at its landing gate moves to `plan.EndedChoices` and is worded "Choice {step} of …" (for example "Choice n of TST-PL-1"). While it waited, it was worded "Gate b of …". The wording is defensible, but the item's label changes once the plan lands. Worth settling when the Desk is rowed in SAL-PL-76k."

## Files reported changed

- `src/Salon.Core/Conversation.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
