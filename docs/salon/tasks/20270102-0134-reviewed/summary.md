---
task: 20270102-0134-reviewed
address: SAL-TK-1309
workflow: reviewed
stopped: gate
started: 2027-01-01T14:34:19Z
ended: 2027-01-01T14:48:38Z
branch: sal/tk-1309
base: 820dd78e501029d7a83a8e6da016a575c3eeae24
tokens: 144115
by-model: claude-opus-5-6=42975, claude-sonnet-5-6=58165
budget: 0
---

# Task 20270102-0134-reviewed

## Task

> Make the header's machine meters name a reservation as a reservation.
>
> WHY
>
> The person's words, feedback 45, 2027-01-01: "In the expanded resource queue, show specific figures for RAM and CPU utilization." SAL-TK-1306 built that: the open machine panel now gives measured use, its split into Salon and Other, and what salon has reserved. The tips of the two meters on the header's button still call the reserved amount "Used", and their spoken labels call it "held". So for memory the tip can say "Used 8,192 MB" while the panel says "Salon 5.5 GB". The review of SAL-TK-1306 reported this as a follow-up.
>
> WHAT IS THERE (from reading the code; nothing was run)
>
> - `src/Salon.UI/Components/MachineBlock.razor`: `MeterTip` adds the row "Used" with what the claims reserve, then "Limit" and "Left", then "Other use" and "Machine" where the load was read. `Meters` writes the spoken labels, such as "4096 of 8192 MB of memory held; other use 4096 MB; machine 16384 MB" and "2 of 8 processors held".
> - `src/Salon.UI/IMachineFeed.cs`: the comment on `MachineLoad.Salon` says "It is measured, and is not what they claim." Where a command's own use cannot be read, `src/Salon.Host/MachineFeed.cs` counts its claim instead, so the comment is not always true.
>
> WHAT IS WANTED
>
> 1. The tip's row "Used" reads "Reserved". The other rows, their order and their figures stay.
> 2. The spoken labels say "reserved" where they say "held" of the total. "Holding the line" stays.
> 3. The comments in `MachineBlock.razor` and `MachineMeter.razor` that call the amount "held" agree with the new word. Do not rename members or parameters for this.
> 4. The comment on `MachineLoad.Salon` says that it is what salon's commands use as measured, and that a command whose use cannot be read counts as its claim.
>
> The meters' drawing, colours and size stay as they are, and so does the open panel. A claim's own entry ("700 of 2,048 MB held") stays too: that figure is measured. So do other tips with a row "Used", such as a plan's budget.
>
> TESTS
>
> Change the expectations in `tests/Salon.UI.Tests/MachineBlockTests.cs` that read these tips and labels. They are to catch a meter's tip or label that calls the reserved amount used. No new test is needed beyond that. Look at the header's tip in a mock scene with claims, at 1280 by 720.
>
> No follow-up is needed. `docs/salon/manual/page.md` already calls these meters "claimed" and needs no change.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The header's two machine meters now call the reserved amount reserved. The build passes, and so do all 32 tests in `MachineBlockTests`.  - **Tips:** the row "Used" now reads "Reserved". The other rows, their order and their figures are unchanged. - **Spoken labels:** they say "reserved" where they said "held", including when the budget is unknown. "Holding the line" is unchanged. - **Comments:** those in `MachineBlock.razor` and `MachineMeter.razor` use the new word. The comment on `MachineLoad.Salon` now says it is measured use, and that a command whose use can't be read counts as its claim. No members or parameters were renamed. - **Tests:** I updated the expected tips and labels, and renamed one test from "used row" to "reserved row".  I checked both tips in the `queue` mock scene, which has claims, at 1280 × 720. Both read "Reserved". I didn't hear the spoken labels through a screen reader; the tests check their text.  I didn't change the claim entries ("700 of 2,048 MB held"), other "Used" tips, the meters' drawing or the open panel, as the task asked. The first-tier test run is left to the `check` step. | 58165 | 648a59c3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 85950 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,122 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 9, `build` 1, `test` 1, `look` 2
- review attempt 1: `read_file` 9, `search_files` 4, `build` 1, `look` 1, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/MachineMeter.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
