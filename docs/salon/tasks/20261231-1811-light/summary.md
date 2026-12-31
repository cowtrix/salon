---
task: 20261231-1811-light
address: SAL-TK-1222
workflow: light
stopped: gate
started: 2026-12-31T07:11:13Z
ended: 2026-12-31T09:40:49Z
branch: sal/tk-1222
base: f892b571f13a48ab4d7193c2f348a512c7cecd85
tokens: 98622
by-model: claude-haiku-5-5=87810, claude-sonnet-5-6=94231
budget: 0
---

# Task 20261231-1811-light

## Task

> This task comes from feedback 31. After the person confirmed a changed definition of the Specialist `critic`, the banner in its column said "critic now holds what was shown." The person wrote: "Bad status message - 'what was shown'. Prefer 'Critic definition updated' or something that sounds more like a status message." The message for Decline has the same fault.
>
> ## The words, which are settled
>
> `{name}` is the Specialist's name as the code has it now; do not change its case.
>
> - Confirm: `{name} definition updated.`
> - Decline: `{name} definition update declined. Anything already withdrawn stays withdrawn.`
> - Activate: `{name} is activated on this machine.` The real page says this already. Only the mock is wrong.
>
> ## The change
>
> 1. `src/Salon.Host/SpecialistCommands.cs`: change the words in `ConfirmAsync` and `DeclineAsync`. Leave `ActivateAsync` as it is.
> 2. `src/Salon.Mock/MockWorld.Specialists.cs`, the last line of `Decide`: the mock gives the Confirm message for Activate too. Give the three messages above, using the parameters `activating` and `accept`.
> 3. `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`:
>    - `Confirm_sends_the_difference_that_is_drawn_and_then_nothing_waits` looks for "now holds what was shown" in `.banner.passed`. Make it expect the whole new Confirm message, with the name as the mock gives it.
>    - `Declining_a_difference_acts_at_once_and_leaves_it_drawn_as_declined_and_open_to_confirm`: also expect the whole Decline message in `.banner.passed`.
>    - Add one short test beside them that presses Activate on `Column("dormant")`, without calling `_commands.Change`, and expects the Activate message in `.banner.passed`.
>
> Refusal messages, code comments and the manual need no change: none of them quotes the old messages.
>
> ## Done when
>
> "now holds what was shown" and "What was shown for" are nowhere in `src` or `tests`, the project builds, and the class `SpecialistToolbarTests` passes. Run that class and give its result in your account. No other proof is asked for.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: The Confirm and Decline banners now read as status messages, and the mock's Activate has its own message. The build passes and `SpecialistToolbarTests` passes (24 of 24, first tier). The new Activate test is not in the change, because the task's conditions cannot be met as written.  **Changes** - `src/Salon.Host/SpecialistCommands.cs`: Confirm now says `{name} definition updated.`. Decline now says `{name} definition update declined. Anything already withdrawn stays withdrawn.`. `ActivateAsync` is unchanged. - `src/Salon.Mock/MockWorld.Specialists.cs`: the last line of `Decide` gives Activate `{name} is activated on this machine.`, then Confirm and Decline as above. - `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`:   - The Confirm test asserts the full banner `mixed definition updated.` in `.banner.passed`.   - The Decline test asserts the full banner `mixed definition update declined. Anything already withdrawn stays withdrawn.` in `.banner.passed`.   - The name is lowercase `mixed` because the mock uses the name it was given, not the Specialist's display name.  **Not done: the Activate test** I added an Activate test on `Column("dormant")` with no `Change` call. It failed: the page's banner said "dormant has changed since it was shown". In the mock, the first act on `dormant` commits a new definition before the check (`Meanwhile` in `OperatedSpecialists.cs`), so Activate is refused without a prior `Change`. I removed the test rather than add the `Change` call the task rules out or change the mock's behaviour. Someone needs to decide which of those to do.  **Done-when checks** - "now holds what was shown" and "What was shown for" appear nowhere in `src` or `tests`. - The project builds. - `SpecialistToolbarTests` passes.  I added no package or project references. The Confirm and Decline banners' wording is not in the manual or code comments, so none of those needed changes. | 2488 | ac866a79 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | failed: - to fix: The required Activate test is missing, and can be written   The task asks for a test in `tests/Salon.UI.Tests/SpecialistToolbarTests.cs` that presses Activate on `Column("dormant")`, does not call `_commands.Change`, and expects the Activate message in `.banner.passed`. The change has none, so the new `activating` branch of `Decide` in `src/Salon.Mock/MockWorld.Specialists.cs` is untested. The account says the task cannot be met as written and that someone must decide. That is not so: press Activate twice.      1. The first press is refused ("... has changed since it was shown"), because `held.Race()` runs `Meanwhile` and uses it up.   2. `SpecialistColumn.RunAsync` then calls `ReadAsync(redraw: true)`, so the column draws the new difference and Activate is still offered. `State_read_again_from_the_feed_...` already asserts this redraw (300,000 tokens).   3. The second press sends the new difference. Nothing is left to race, so it succeeds.      So: click Activate, wait for `.banner.failed`, click Activate again, then `column.WaitForAssertion(() => Assert.Equal("dormant is activated on this machine.", column.Find(".banner.passed").TextContent));`. No `Change` call and no change to the mock's scene is needed. I found this by reading; I could not run it, as this step may not write files. Run `SpecialistToolbarTests` with the new test and give the result. | 49438 |  |
| implement | 2 | claude-haiku-5-5 | passed: The banners now read as status messages, and the missing Activate test is in. `SpecialistToolbarTests` passes: 25 of 25 in the first tier, including the new test. The project builds with no errors.  **What changed** - `src/Salon.Host/SpecialistCommands.cs`: Confirm now says `{name} definition updated.` Decline now says `{name} definition update declined. Anything already withdrawn stays withdrawn.` `ActivateAsync` is unchanged. - `src/Salon.Mock/MockWorld.Specialists.cs`: the last line of `Decide` gives Activate `{name} is activated on this machine.`, Confirm `{name} definition updated.` and Decline the Decline message, using `activating` and `accept`. This was already in place from the last attempt. - `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`:   - The Confirm test asserts the full `mixed definition updated.` in `.banner.passed`.   - The Decline test asserts the full Decline message in `.banner.passed`.   - New test `Activate_on_a_dormant_specialist_is_refused_once_its_definition_changed_then_sent_again_from_the_redrawn_difference`, beside the Confirm test. It presses Activate on `Column("dormant")` and waits for `.banner.failed` to contain "has changed since it was shown". It then presses Activate again with `Button(column, "Activate")` and waits for `.banner.passed` to equal "dormant is activated on this machine." It does not call `_commands.Change`, and the mock's scene is unchanged.  **Done-when checks** - "now holds what was shown" and "What was shown for" appear nowhere in `src` or `tests`. Both searches return no matches. - The build passes with exit code 0. - `SpecialistToolbarTests`: 25 passed, 0 failed, 0 skipped. That is the 24 from before plus the new Activate test. The run used the project's first-tier filter.  **Not changed, and why** - Refusal messages, code comments and the manual are untouched, as the task says none of them quotes the old messages. - No package or project references were added. | 1904 | 5e8acd70 |
| check | 2 | driver | passed: checks passed | 0 |  |
| confirm | 2 | claude-sonnet-5-6 (high) | passed: pass | 44793 |  |

## Texts that judged

- confirm attempt 2: role `633ED7594A27B64A`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,251 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,252 tests passed

## Tool calls

- implement attempt 1: `search_files` 7, `read_file` 4, `build` 1, `test` 9, `report` 2
- confirm attempt 1: `read_file` 5, `search_files` 7, `list_files` 1
- implement attempt 2: `search_files` 3, `read_file` 2, `build` 1, `test` 1
- confirm attempt 2: `read_file` 5, `search_files` 4, `test` 1

## Escalations

- confirm: The workflow does not send the work back by itself

## What the human did

- after confirm escalated, had implement run again: Everything you wrote is right and stays. Only the Activate test is missing, and it can be written: press Activate twice.  The brief was wrong to suggest one press is enough. In the mock, the first act on `dormant` commits another definition (`held.Race()` in `Decide`), so the first press is refused with "has changed since it was shown". The column then draws the new difference (`SpecialistColumn.RunAsync` reads again with `redraw: true`), and the second press sends that one.  Add one test to `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`, beside the Confirm and Decline tests: 1. `var column = Column("dormant");` 2. Click Activate, then wait for `.banner.failed` to contain "has changed since it was shown". 3. Click Activate again, then wait for `.banner.passed` to equal "dormant is activated on this machine."  Find the button again for the second press, with `Button(column, "Activate")`. `State_read_again_from_the_feed_leaves_the_drawn_difference_and_what_the_buttons_send` shows the refused first press. Do not call `_commands.Change`, and do not change the mock's scene.  Run the class `SpecialistToolbarTests` and give its result in your account. If the second press is still refused, say what the banner says.

## Friction

- waited: 1 h 6 min in all to start or for the machine's resources
- stopped: confirm attempt 1: escalated: "The workflow does not send the work back by itself"
- waited: confirm attempt 1: the escalation stood 50 min until it was acted on

## Files reported changed

- `src/Salon.Host/SpecialistCommands.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`
