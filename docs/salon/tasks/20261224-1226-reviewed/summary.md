---
task: 20261224-1226-reviewed
address: SAL-TK-797
workflow: reviewed
steps: SAL-PL-76a
stopped: reviewed
started: 2026-12-24T01:26:49Z
ended: 2026-12-24T01:33:12Z
branch: sal/tk-797
base: 07096259f2430b2a91d40f03537a47874fc07076
tokens: 122470
by-model: claude-opus-5-5=33617, claude-sonnet-5-5=55236
budget: 0
---

# Task 20261224-1226-reviewed

## Task

> This step adds the data and the grouping that a later step uses to draw each pending action beside the agent message that prompted it. The page does not change in this step: no .razor, .css or .js file changes.
>
> Starting files:
> - `src/Salon.UI/IWorldFeed.cs`. `WorldMessage` is at about line 6. It is a positional record, and its optional data is init properties such as `Sources`, `Evidence` and `ActOutcome`. Add `Prompt` (string?) the same way. `DraftItem` is at about line 246, `ConversationItem` at about line 272 and `Conversation` at about line 278.
>   - `ConversationItem` and `DraftItem` each gain `Row` (string?: the id of the message item the action stands beside) and `Belongs` (string?: a few words, such as "Gate b of SAL-PL-12"). Add them as optional init properties, or as optional positional parameters placed after every existing one, so that every existing constructor call still compiles.
>   - `Conversation` gains `bool Rowed { get; init; }`, false by default. This is settled: `Rowed` is a flag that the feed sets. It is not worked out from the items. No real feed sets it in this step.
>   - `Drafts` stays a separate list beside `Items`. Do not move drafts into `Items`.
> - `src/Salon.UI/ConversationRows.cs` (new). Add the one static function `ConversationRows.Of`. It groups a conversation's items and drafts into rows. The function needs the drafts as well as the items, because drafts are not in `Items`. Take them as a second parameter, or take the `Conversation` itself; you choose.
>   - Rows come in the order of the sequence passed in. The caller passes items in the order they are shown, and `Of` does not reorder them.
>   - Each message item heads a row. The row holds the actions (widget items and drafts) whose `Row` is that message's id, in the order they were passed.
>   - An action with no `Row`, or whose `Row` names no message in the list, gets a row of its own, headed by its `Belongs` (which may be null). It stands where it falls in the sequence. Drafts take this place after the items, in the order of their list. An action is never dropped.
>   - Each row reports which of its actions are open: a widget whose `Open` is true, or a draft whose `Live` is true. Answered and ended actions stay in their row and are not reported as open.
>   - An empty conversation gives no rows.
>   - The shape of the row type is yours. Keep it a small public record that the view in step c can loop over. A widget item and a draft both need to be representable as an action.
> - `src/Salon.Mock/MockWorld.cs`. Carry the new fields through so that a later step can set them in a scene:
>   - `Say` (about line 1210) takes an optional `prompt`.
>   - The `Raise` / `Append` path (about lines 1279–1287) and the public helpers that call it (`Ask`, `Offer`, `Propose`, `Raise`) take an optional `row` and `belongs`, which go onto the `ConversationItem`.
>   - `Conversation(id)` (about line 332) keeps any of these values. Nothing builds a scene with them yet, and no scene sets `Rowed`.
>   - `DraftItem` is passed whole to `Draft` (about line 611), so it needs no change there.
> - `tests/Salon.UI.Tests/ConversationRowsTests.cs` (new). Copy the style of `tests/Salon.UI.Tests/ConversationModelTests.cs`, which has a fixed `At` and small helpers that make `AskWidget` and `ChooseWidget`. Write first-tier xUnit tests that cover:
>   - three actions of one message stack in its row, in order;
>   - a draft with a `Row` stands in that message's row;
>   - an action with no message has a row of its own, headed by its `Belongs`;
>   - an action whose `Row` names an absent message is not lost and has its own row;
>   - answered and ended actions stay in their row and are not reported open, while open ones are;
>   - an empty conversation gives no rows.
>
> Done when `dotnet build` passes and the first tier passes, including the new tests.
>
> The step's line, as the user approved it: **Rows of messages and their actions.** In `src/Salon.UI/IWorldFeed.cs`, `ConversationItem` and `DraftItem` gain optional `Row` (the id of the message the item stands beside; null where none) and `Belongs` (a few words for an action no message prompted, such as "Gate b of SAL-PL-12"), and `WorldMessage` gains optional `Prompt` (a few words of what prompted it; null where salon does not know). `Conversation` gains `Rowed` (false by default; true where every item carries a `Row` or `Belongs`), which `SAL-PL-76c` reads. The step defines in the new `src/Salon.UI/ConversationRows.cs` the one function `ConversationRows.Of(items)` that groups a conversation's items, in the order they are shown, into rows: a message with the actions whose `Row` is its id, in order; and a row of its own for each action with no message, headed by `Belongs`. An action whose `Row` names no message in the list gets its own row. Drafts are placed by the same `Row` as the other items. It reports for each row which actions are open. `src/Salon.Mock/MockWorld.cs` carries the new fields through. The step adds first-tier tests in `tests/Salon.UI.Tests/` for `ConversationRows.Of`: several actions of one message stack in order; a draft with a `Row` stands in that row; an action with no message has a row and its belonging; an action whose message is absent is not lost; answered ones stay in their row; an empty conversation gives no rows. No page change in this step.
>
> This is step SAL-PL-76a of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The new fields and `ConversationRows.Of` are in, and the page doesn't change. `dotnet build` passes and the 6 new tests pass. I ran only the new test class, not the whole first tier.  - **Feed types** (`src/Salon.UI/IWorldFeed.cs`): `WorldMessage.Prompt`, `Row` and `Belongs` on both `ConversationItem` and `DraftItem`, and `Conversation.Rowed` (false by default; no feed sets it). All are optional init properties, so existing constructor calls still compile. - **Grouping** (`src/Salon.UI/ConversationRows.cs`): `Of(items, drafts)` returns `ConversationRow(Message, Belongs, Actions)`. Each action is a `RowAction(Item, Draft)`, with `Open` true for an open widget or a live draft. A row also has `OpenActions`. - **Mock world** (`src/Salon.Mock/MockWorld.cs`): `Say` takes `prompt`, and `Ask`, `Offer`, `Raise` and `Propose` take `row` and `belongs`, which go onto the `ConversationItem` through `Append`. `Conversation(id)` needed no change, because it already rebuilds from the stored items, which now carry the new fields. - **Tests** (`tests/Salon.UI.Tests/ConversationRowsTests.cs`): the six cases you listed.  An action can stand in a message's row even when the message comes later in the list. An action stays in its row once answered or ended, and it just isn't reported as open.  Nothing sets the new fields in a scene yet, so I haven't looked at them on the page. I ticked `SAL-PL-76a` in the plan. | 55236 | 699e184f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Rowed's summary repeats the plan's rule   `Conversation.Rowed` in `src/Salon.UI/IWorldFeed.cs` says the feed sets it where every item and draft carries a Row or Belongs. That matches the plan, and nothing computes it, as the task settled. `SAL-PL-76b`, which sets it in the `actions` scene, should keep each item of that scene within this rule. Otherwise step c will draw a lane where some action has no heading. | 67234 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,235 tests passed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 3, `test` 2, `build` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Rowed's summary repeats the plan's rule   `Conversation.Rowed` in `src/Salon.UI/IWorldFeed.cs` says the feed sets it where every item and draft carries a Row or Belongs. That matches the plan, and nothing computes it, as the task settled. `SAL-PL-76b`, which sets it in the `actions` scene, should keep each item of that scene within this rule. Otherwise step c will draw a lane where some action has no heading."

## Files reported changed

- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/ConversationRows.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `tests/Salon.UI.Tests/ConversationRowsTests.cs`
