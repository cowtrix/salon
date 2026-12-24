---
task: 20261225-0030-reviewed
address: SAL-TK-835
workflow: reviewed
steps: SAL-PL-81b
stopped: reviewed
started: 2026-12-24T13:30:24Z
ended: 2026-12-24T13:49:25Z
branch: sal/tk-835
base: 86c8bd93a3c915da5447e63b3ad42e2e9c298fa5
tokens: 121789
by-model: claude-opus-5-6=36197, claude-sonnet-5-6=49395
budget: 0
---

# Task 20261225-0030-reviewed

## Task

> Goal: `ConversationRows.Of` can also give the rows for the coming one-column conversation, where neighbouring actions of one belonging share a row and rows stand by time. Nothing calls it that way yet: `SAL-PL-81c` will. Every present caller, and every row it gets, stays as it is.
>
> Starting files (a start, no limit on where to look):
> - `src/Salon.UI/ConversationRows.cs`: `Of` and the records `RowAction` and `ConversationRow`. The whole change of code is here.
> - `tests/Salon.UI.Tests/ConversationRowsTests.cs`: its tests cover `inline` false and stay as they are.
> - `src/Salon.UI/World/ConversationView.razor`, read only: the markup's opening block and `FocusAfter` call `Of`. Both pass the items REVERSED, newest first. The drafts come live ones first, then ended ones, each part newest first.
> - `src/Salon.UI/IWorldFeed.cs`, read only: `WorldMessage.At`, `Widget.At` and `DraftItem.At` are the times. They cannot be null; the default value means that the time is not known.
>
> Settled:
> - `inline` is a last argument, false by default. With it false the rows, their order and the order of actions in them are exactly today's.
> - With `inline` true, join first, in the order given, and order the rows afterwards. Rows that become neighbours only through the ordering are not joined.
> - Joined are neighbours with no message and the same `Belongs`. An action whose `Row` names no message in the list has no message, as today. An action that is drawn in a message's row has no place of its own in the list, so it does not part two neighbours. An action or draft with a null `Belongs` keeps a row of its own.
> - Oldest first within a row, a message's row included: order by the action's time, and where times are equal, take the reverse of the order given, items before drafts. The second part matters most: all choices of a gate carry one and the same time (`SAL-PL-81a`), and the caller gives them reversed, so a stable sort by time alone would show them backwards. They must read in the plan's order, c before d.
> - `ConversationRow` defines the row's time, null where not known: the message's time, or, with no message, the oldest known time among its actions and drafts. A default time is unknown and is never taken as the oldest.
> - Rows with no known time stand first, in the order they came. The others follow newest first, and rows of one time keep the order they came.
> - `long-conversation` has about 900 rows and `Of` runs at each drawing, so do not search the whole list again for each row.
> - Update the summaries of `Of` and `ConversationRow` to say what they now do.
>
> Tests, in `ConversationRowsTests.cs`, copying `An_action_with_no_message_has_a_row_of_its_own_headed_by_what_it_belongs_to`. Its helpers `Said`, `Ask`, `Choose` and `Draft` all use the one time `At`; let them take a time, with `At` as the default. Give the items newest first, as the view does. Faults to catch, each with `inline` true:
> - a gate's choices split over several rows;
> - two gates joined in one row;
> - actions joined across a message;
> - a row's actions in reverse order, with choices that share one time;
> - a gate's choices standing above a newer message.
> Cover the row with no known time in one of these or in a test of its own.
>
> Out of this step: `ConversationView`, `Conversation.Inline`, any drawing, and the documents.
>
> Done when: the new tests pass, the existing tests of `ConversationRowsTests.cs` and `ConversationRowsViewTests.cs` pass with their assertions unchanged, the build passes, and only the two files the step lists are changed.
>
> The step's line, as the user approved it: **Rows group and order by time.** `ConversationRows.Of` in `src/Salon.UI/ConversationRows.cs` takes an argument `inline`, false by default, and gives the rows it gives today where `inline` is false. Where `inline` is true, `Of` puts actions that have no message, that have the same `Belongs` and that stand next to each other into one row; an action of another belonging, or a message between two actions, ends the row, and an action with no `Belongs` keeps a row of its own. The actions within any row then stand oldest first. `ConversationRow` defines the row's time, which `SAL-PL-81c` shows: a message's time, or, for a row with no message, the oldest known time among its actions and drafts, a default time counting as unknown. The rows with no known time then stand first, in the order they came, and the other rows newest first by the row's time, rows of one time keeping the order they came. Tests in `tests/Salon.UI.Tests/ConversationRowsTests.cs`, copying its nearest test of an action with no message, catch a gate's choices split over several rows, two gates joined in one row, actions joined across a message, a row's actions in reverse order, and a gate's choices standing above a newer message.
>
> This is step SAL-PL-81b of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `ConversationRows.Of` now takes `inline`, false by default, and nothing passes it yet. With `inline` false, the rows and their order are as before. I ticked `SAL-PL-81b`.  **With `inline` true:** - Neighbouring actions that have no message and share a `Belongs` are joined into one row. They are joined first, and the rows are ordered afterwards. - Actions within a row stand oldest first. At equal times, items come before drafts, each in the reverse of the order given, so a gate's choices read c, d. - Rows with no known time stand first. The rest follow newest first. - `ConversationRow.At` gives the row's time, or null where it isn't known. I also added `RowAction.At` for each action's time.  I changed only `src/Salon.UI/ConversationRows.cs` and `tests/Salon.UI.Tests/ConversationRowsTests.cs`, and added six tests. The build passes, and all 27 tests in `ConversationRowsTests` and `ConversationRowsViewTests` pass with the existing assertions unchanged.  **A choice for `SAL-PL-81c` to know about:** the task doesn't say where an action with an unknown time goes inside a row. I put it first, as rows with no known time are. It never counts towards the row's time, and no test fixes its place. | 49395 | ec58fd23 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 72394 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,383 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 4, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 2, `test` 1

## Friction

- waited: 10 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.UI/ConversationRows.cs`
- `tests/Salon.UI.Tests/ConversationRowsTests.cs`
