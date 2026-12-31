---
task: 20261231-1955-assembled
address: SAL-TK-1230
workflow: assembled
stopped: gate
started: 2026-12-31T08:55:09Z
ended: 2026-12-31T09:26:21Z
branch: sal/tk-1230
base: 630c0f6d25c3325a6971b1133ae2f6c3fd75fa3d
tokens: 240056
by-model: claude-opus-5-6=56526, claude-sonnet-5-6=127004
budget: 0
---

# Task 20261231-1955-assembled

## Task

> The person, feedback 27, on an escalation card in the Desk's conversation: "Widget is static and does not link to the target object (SAL-PL-109)".
>
> Three cards in an agent's conversation draw their plan's address as a plain `span.tag`, which cannot be pressed:
> - the escalation card and the card of a Desk's offer, both in `src/Salon.UI/World/Widgets/EscalationView.razor` (`escalation.Plan`, and `address` in `Offered`)
> - the plan change card in `src/Salon.UI/World/Widgets/ChangeItemView.razor` (`change.Plan`)
>
> Draw each address with the existing component `src/Salon.UI/Components/WorkLink.razor`, given the card's repository and the plan's address. `ProposalView.razor` in the same folder shows its use. Add no second link component.
>
> What is wanted:
> - Pressing the address opens the plan it names. "Details" on the escalation and offer cards stays as it is: it opens the exact task or step where the world has one.
> - The link works on an open card and on one that has ended and been opened from its line. The press does not fold the card.
> - An address the world has no node for stays plain text, as `WorkLink` already does.
> - In a narrow window the press closes the bar's panel, as a proposal's link does.
>
> Tests: copy the shape of `tests/Salon.UI.Tests/ProposalLinkTests.cs`. For each of the three cards, catch an address that does not open its plan, and a press that folds an ended card that was open. `tests/Salon.UI.Tests/ChangeItemsTests.cs` has tests of the change card.
>
> Look at the mock scenes `escalation-chat`, `offers`, `change-refused` and `change-decided` at 390 by 844 and 1280 by 720. The address must fit beside its title and be easy to press on a phone.
>
> In `docs/salon/manual/page.md`, the part on pending items says what pressing an address on a proposal does. Say there that the plan's address on an escalation, an offer and a plan change opens the plan.
>
> Done when all three addresses open their plan in those scenes and the tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The plan's address on the escalation, offer and plan change cards is now a link that opens the plan.  **Changes** - All three cards use the existing `WorkLink`, in `EscalationView.razor` and `ChangeItemView.razor`. An address the page has no node for stays plain text. "Details" is unchanged. - Two rules in `salon.css` keep the address on one line, beside its title. - `docs/salon/manual/page.md` now says what pressing the address does. - `tests/Salon.UI.Tests/PlanCardLinkTests.cs` presses the link on each card, both open and ended then opened from its line. It checks that the plan opens and that an opened card stays open.  **Checks** - The build passes, and so do the tests I selected by name, including the new ones and the proposal link and change card tests. - I looked at `escalation-chat`, `offers`, `change-refused` and `change-decided` at 390×844 and 1280×720. The address fits beside its title in each. - I pressed the link in three of those scenes:   - **Escalation, at 390 wide:** the panel closed and the plan showed.   - **Offer, at 1280 wide:** the plan opened in the right-hand column.   - **Ended plan change, at both sizes:** it worked from the opened card. At 1280 the card stayed open. - I did not press the link in `change-refused`.  **One thing you might notice:** in a wide window, the plan owner's conversation usually has that plan selected already. Pressing the address on a plan change card there changes nothing you can see. | 127004 | d021af07 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 113052 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,404 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 11, `test` 1, `build` 1, `look` 11
- review attempt 1: `read_file` 19, `search_files` 6, `build` 1, `look` 13, `test` 1

## Friction

- waited: 8 min in all to start or for the machine's resources

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/World/Widgets/ChangeItemView.razor`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanCardLinkTests.cs`
