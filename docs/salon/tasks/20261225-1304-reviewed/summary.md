---
task: 20261225-1304-reviewed
address: SAL-TK-868
workflow: reviewed
steps: SAL-PL-81m
stopped: reviewed
started: 2026-12-25T02:04:56Z
ended: 2026-12-25T02:29:14Z
branch: sal/tk-868
base: c476fbf4fbbe71f264a86121aae24f86d8d40edf
tokens: 283536
by-model: claude-opus-5-6=101744, claude-sonnet-5-6=80048
budget: 0
---

# Task 20261225-1304-reviewed

## Task

> Where to start; the list is no limit within the step's files.
>
> - `src/Salon.Core/PlanView.cs`
>   - `PlanChoiceView` (line 106) gets the gate's letter and the time, both null for a choice away from a gate or one no record asks. Its `Same` must compare both: `src/Salon.Host/FolderTaskFeed.cs`, line 965, uses it to decide whether the page is told of a change.
>   - `EndedChoices` is built at line 398. `document.GateOfChoice(step)` gives the gate. `state.Quoted` (`src/Salon.Core/PlanRun.cs`, line 1201, only to be read) holds the `GateQuoted` records in the order recorded, each with `Gate`, `Choices` and `At`; the last one of that gate whose `Choices` hold the choice gives the time.
>   - The summary of `EndedChoices` (253-256) says "written away from a gate", which is not all it holds. Say what is so.
> - `src/Salon.Host/DeskFeed.cs`, lines 460-462: the three groups of a plan's choices. The second gives a waiting gate's choices `Gate <letter> of <plan>` and `plan.Landing.QuotedAt`. The third, `EndedChoices`, always gives `Choice <letter> of <plan>` and no time. It gives the same words and time as the second where the view has them, and stays as it is where not.
> - `src/Salon.Mock/MockWorld.cs`, lines 364-366: the same three groups, with a local `Asked` in place of `Asking`.
>
> Settled
>
> - Only what `EndedChoices` holds changes. A waiting gate's choices, and those asked away from a gate, are as today.
> - A choice whose gate is known but that no record asks keeps "Choice <letter> of <plan>" and no time.
>
> Test
>
> Copy `A_gates_choice_has_the_time_the_gate_recorded_it_whether_open_or_answered` in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`, line 248. Its fixture has the plan with the choice `n` at gate `b`, `StoppedAt` for the time of a record, and `Shown()` for the item on the page. The new test compares both the time and `Belongs` of the item while the gate waits with those after the plan has ended, once for an answered choice and once for one with no answer. Check that it fails without the change.
>
> Done when that test and the tests of `Salon.Host.Tests` and `Salon.UI.Tests` pass. No scene needs a change.
>
> `SAL-PL-81q` runs beside this step and changes how a conversation is drawn, in other files. The person reads this step's account at gate `SAL-PL-81k`.
>
> The step's line, as the user approved it: **Ended gate choices keep time and gate.** Once a plan has landed or been declined, a choice that was asked at a gate keeps the time and the `Belongs` words it had while the gate waited ("Gate b of DEM-PL-2"), answered or not, so that its gate's message neither splits nor moves when the plan ends. `src/Salon.Core/PlanView.cs` gives each of `EndedChoices` that is written at a gate the letter of that gate and the time of the gate's last `GateQuoted` record that asks the choice; a choice that no record asks, and one written away from a gate, stay as they are today. `src/Salon.Host/DeskFeed.cs` and `src/Salon.Mock/MockWorld.cs` pass both on. A test of the first tier in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`, copying that file's test of a gate choice's time, catches a gate's choice whose time or words change when its plan ends.
>
> This is step SAL-PL-81m of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A choice asked at a gate now keeps the gate's time and its "Gate b of …" words after the plan has ended, whether or not it was answered. I ticked `SAL-PL-81m` and changed only the four files the plan lists for it.  - **`PlanView.cs`:** each ended gate choice now carries the gate's letter and the time of the gate's last `GateQuoted` record that asks it. Records are matched to the choice by its letter. `Same` compares both, and the `EndedChoices` summary now says what the list holds. - **`DeskFeed.cs` and `MockWorld.cs`:** both use the gate's words and time where the view has them. Otherwise they show "Choice n of …" as before. - **Test:** `A_gates_choice_keeps_its_time_and_gate_when_its_plan_ends` covers an answered and an unanswered choice. Unlike the test it copies, it records the choice as the plan's document writes it, because an answer to a different version no longer counts once the plan has ended.  **Checks:** the build passes, as do the first-tier tests of `Salon.Host.Tests`, `Salon.UI.Tests` and `Salon.Core.Tests`. With the old line put back in `DeskFeed.cs`, both cases of the new test failed; I then restored the change.  **Not verified:** the test ends the plan by declining it, so I haven't tried a really landed plan. I also didn't view the made-up page.  **Possible gap, from reading the code only:** a choice the plan's owner adds at a gate seems not to be listed in `EndedChoices` at all. If so, it disappears from the conversation when the plan ends. That was already true before this change, so I left it and noted it in the report as a follow-up. | 80048 | 0bce92b0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Choices the owner added vanish when the plan ends   Found by reading, not run. `EndedChoices` (src/Salon.Core/PlanView.cs, line 404) lists only choices whose letter is in `state.Steps`. Those steps are set when the plan or a change to it is approved. A `GateAdded` choice goes only into `state.Added`, and `LandingMerged` clears that and does not touch `Steps`. So a choice the plan's owner adds at a gate is in the owner's conversation while the gate waits, and is gone once the plan lands or is declined, unless a later approved change took it into the steps. This was so before SAL-PL-81m, and the step's line speaks only of what is already in `EndedChoices`, so it is not held against this change. It matters at SAL-PL-81k, whose text says a gate's choices "stay where they are when the plan ends": that is not true of these choices. - follow-up: A choice written between a gate's choices splits them   Found by reading, not run. While a gate waits, its choices come together from `Landing.Choices`. Once the plan has ended, they come from `EndedChoices` in the order of the document, and `ConversationRows.Ordered` (src/Salon.UI/ConversationRows.cs) joins only neighbours with the same `Belongs`. Where the document has a choice at gate b, then one away from a gate or at another gate, then a second at gate b, the ended plan shows two messages headed "Gate b of ...". Each choice does keep its time and words, which is what SAL-PL-81m says to build, and I found no plan in docs/salon/plans written in such an order. Listing the ended choices of one gate together, in `EndedChoices` or in the two feeds, would close it. - unverified: Time and words after a landing are not asserted   `A_gates_choice_keeps_its_time_and_gate_when_its_plan_ends` ends the plan by declining it. For a landed plan, I read that `LandingMerged` leaves `Quoted` as it is and that `Ended` takes the same path, so the result should be the same. `PlanChoiceChatTests` has a test that lands a plan with a gate's choice, but this change adds no assertion of the choice's time or `Belongs` there. I did not look at the page: no scene was changed for this step. | 203488 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,569 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 10, `test` 4, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 16, `search_files` 13, `test` 3

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Choices the owner added vanish when the plan ends   Found by reading, not run. `EndedChoices` (src/Salon.Core/PlanView.cs, line 404) lists only choices whose letter is in `state.Steps`. Those steps are set when the plan or a change to it is approved. A `GateAdded` choice goes only into `state.Added`, and `LandingMerged` clears that and does not touch `Steps`. So a choice the plan's owner adds at a gate is in the owner's conversation while the gate waits, and is gone once the plan lands or is declined, unless a later approved change took it into the steps. This was so before SAL-PL-81m, and the step's line speaks only of what is already in `EndedChoices`, so it is not held against this change. It matters at SAL-PL-81k, whose text says a gate's choices "stay where they are when the plan ends": that is not true of these choices. - follow-up: A choice written between a gate's choices splits them   Found by reading, not run. While a gate waits, its choices come together from `Landing.Choices`. Once the plan has ended, they come from `EndedChoices` in the order of the document, and `ConversationRows.Ordered` (src/Salon.UI/ConversationRows.cs) joins only neighbours with the same `Belongs`. Where the document has a choice at gate b, then one away from a gate or at another gate, then a second at gate b, the ended plan shows two messages headed "Gate b of ...". Each choice does keep its time and words, which is what SAL-PL-81m says to build, and I found no plan in docs/salon/plans written in such an order. Listing the ended choices of one gate together, in `EndedChoices` or in the two feeds, would close it. - unverified: Time and words after a landing are not asserted   `A_gates_choice_keeps_its_time_and_gate_when_its_plan_ends` ends the plan by declining it. For a landed plan, I read that `LandingMerged` leaves `Quoted` as it is and that `Ended` takes the same path, so the result should be the same. `PlanChoiceChatTests` has a test that lands a plan with a gate's choice, but this change adds no assertion of the choice's time or `Belongs` there. I did not look at the page: no scene was changed for this step."

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
