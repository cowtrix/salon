---
task: 20261227-2107-reviewed
address: SAL-TK-1043
workflow: reviewed
steps: SAL-PL-79t
stopped: reviewed
started: 2026-12-27T10:07:21Z
ended: 2026-12-27T11:09:59Z
branch: sal/tk-1043
base: 22b2e01cc47527c31c91dcf143585430e505c49c
tokens: 514388
by-model: claude-opus-5-6=90852, claude-sonnet-5-6=332684
budget: 0
---

# Task 20261227-2107-reviewed

## Task

> Where to start, read on the plan's branch at 22b2e01c. Nothing below was run.
>
> **The refusal**
> - `PairedSpecialists` in `src/Salon.Host/PairedPage.cs`: three members change from `Refused()` to passing on. Keep every member written out: the comment above `PairedCommands` says why.
> - `src/Salon.Host/SpecialistCommands.cs`: Activate, Confirm and Decline already refuse a difference that is no longer the one shown, through `SpecialistActivations`. Nothing new is needed there.
>
> **What is offered**
> - `Acts.For(SpecialistActState)` in `src/Salon.UI/Acts.cs`: the `if (state.Paired)` filter near its end removes the three acts. The main act is picked after the filter, so Activate and a waiting Confirm become the main act as at the machine. The comment on `SpecialistActState.Paired`, "which does not change a Specialist", stops being true.
> - `src/Salon.UI/Components/SpecialistToolbar.razor` sends `Row.Shown`, and `src/Salon.UI/World/SpecialistColumn.razor` keeps the drawn difference in `_drawn` until the column is opened again or an act is made. That is what makes the buttons send what was read. Leave it so.
>
> **What is done at the machine**
> - Rescan and Archive are the toolbar's, taken out by the same filter. The listener acts are in `src/Salon.UI/World/SpecialistListeners.razor`, behind `!Parts.Paired` in three places: Edit and Remove on a rule, Add listener with Preview rescan, and Promote.
> - Settled: the words about Rescan and Archive stand with the toolbar, and those about listeners in the Listeners tab, each only where the machine's page would offer such an act in that state. An inactive Specialist has no Rescan or Archive to name, one that cannot be rescanned has no Rescan, and Edit and Add listener are left out where `view.Unable` is set. Take the condition from the code that offers the act, so that the two cannot part.
> - `docs/salon/styles/layout.md` now says, under "Width", that a paired device is offered no control it would be refused. That still holds: these are words and not a disabled button.
>
> **The comparison**
> - `Compared` in `SpecialistColumn.razor` is drawn twice, for the rows that wait and for the same rows behind their count. The rules are at `.grant-comparison` in `src/Salon.UI/wwwroot/salon.css`. How it is drawn goes by the width and not by the device, so a narrow window at the machine gets it too. "(waits for you)" and "Declined" stay, and so does the list "Withdrawn already".
> - `SpecialistToolbarTests` finds the rows as `.specialist-difference > table tr.waits`, and the summary as "N the same".
> - A table restyled as blocks can lose its row and column meaning for a screen reader; check that each value is still tied to its field and to accepted or committed.
>
> **The mock scene**
> - `src/Salon.Mock/OperatedSpecialists.cs` builds `specialist-operations`: "dormant" is inactive with a difference, and "mixed" is active with one that waits. The two states to look at are there already.
> - No scene shows a paired device yet. `OptionalParts` in `src/Salon.UI/OptionalParts.cs` takes `paired`, and `MockApp` in `src/Salon.Cli/Program.cs` is where a scene's services are registered; `HostApp.BuildShown` adds them after the page's own, and adds no refusals. `src/Salon.Cli` is not in the step's list of files but is within the plan's territory, and a small change there may be the simplest way.
> - SAL-PL-97b plans a paired scene too. Look first whether it has brought a way of showing a paired device to this branch, and use it if so. If not, make the way one that any scene can ask for, not one for Specialists alone. The scene of a machine's page must stay as it is.
>
> **Tests to copy**
> - `tests/Salon.Host.Tests/PairedPageTests.cs`: add the three names to `Listed`. The test over it then catches a listed move that does not arrive and any other that does.
> - For a difference changed since it was shown: `tests/Salon.Host.Tests/PauseCommandsTests.cs`, `A_Specialists_pause_resume_and_abort_are_kept_with_its_activation`, has the real `SpecialistCommands` over a committed definition. Put it behind `PairedPage.Limit`, commit a changed definition after taking the difference, and check both that the move is refused and that the activation is unchanged.
> - `tests/Salon.UI.Tests/PairedPageControlTests.cs`: `A_Specialist_waiting_for_its_confirmation_can_be_paused_and_not_confirmed` asserts the old rule and is to be changed, with its name. The last test there shows how a paired page is made over `specialist-operations`. `SpecialistToolbarTests.cs` renders the whole column.
>
> **Documents**
> - `docs/salon/manual/server.md`, "Reach from away": the points that begin "A paired device may decide" and "It may not add or remove a repository". The second also says "raise a budget or a spending limit", which must not contradict that a definition's cap can be accepted.
> - `docs/salon/styles/layout.md`: the point on a Specialist's difference in the part on its column, "The toolbar", and "Width".
> - `docs/salon/manual/page.md`: under "A Specialist is operated from its column", where `specialist-operations` is named, and the list of scenes further down.
>
> **Done** when the tests the step names pass, the two Specialists have been looked at in the four views, light and dark at both sizes, and the documents agree with the page. If you cannot look at the page, say so in the account; do not describe what was not seen.
>
> The step's line, as the user approved it: **Activate a Specialist from the phone.** A paired device may activate a Specialist, and confirm or decline the waiting difference of its grant. The person decided this in SAL-PR-121 (2026-12-27), "Decide on the phone: Activate, Confirm and Decline". That answer replaces choice 146 of SAL-TK-825, "Refused from the phone: … changing Specialists", for these three moves only. By the same answer the three moves may accept the rights and the spending cap of the committed definition. Every other way of raising a budget or a limit stays refused. `PairedSpecialists` in `src/Salon.Host/PairedPage.cs` passes on `ActivateAsync`, `ConfirmAsync` and `DeclineAsync` with the difference that was shown, so that a difference changed since then is refused as at the machine. `Acts.For(SpecialistActState)` in `src/Salon.UI/Acts.cs` offers a paired device the three acts in the states where the machine's page offers them. Rescan, Archive, and setting, removing, promoting and previewing listeners stay refused. Where one of those would otherwise be offered, and only there, the column says in few words that it is done at the machine. The comparison of the definition (`Compared` in `src/Salon.UI/World/SpecialistColumn.razor`), a table of three fixed columns today, can be read whole at 390 x 844 with no sideways scrolling, and each value still shows whether it is accepted here or committed now. A mock scene shows a Specialist's column as a paired device gets it. The author and the reviewer look at an inactive Specialist and at one whose difference waits, in light and dark, at 390 x 844 and 1280 x 720, and the account says what was seen and quotes the words that name what is done at the machine. In `docs/salon/manual/server.md`, "Reach from away" says what a paired device may do to a Specialist and what it may not, and that whoever holds the unlocked phone can accept a definition's rights and spending cap. `docs/salon/styles/layout.md` says what a paired device is offered on a Specialist and how the comparison is drawn on a narrow screen, and `docs/salon/manual/page.md` names the new scene. Tests are to catch one of the three moves that does not reach the server from a paired page, any other change of a Specialist that does, a difference changed since it was shown that a paired page can still accept, and a paired column that lacks Activate, or Confirm and Decline, or does not name what is done at the machine.
>
> This is step SAL-PL-79t of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Writing my closing message now: the code, tests and documents are done.  The work for `SAL-PL-79t` is built. A paired device can now activate a Specialist and confirm or decline its waiting difference, and a difference changed since it was shown is refused. The other Specialist changes stay refused. I ticked the step, and posted a board note so `SAL-PL-97b` can reuse the paired scene.  **Checks** - The build passed. - The selected tests passed, with 0 failed: 608 in the main run, then 376 in a later run of the scene tests. The two runs overlap. The process, slow, live and flaky tiers were filtered out. - I changed only documents after the build and the main test run.  **What I saw**, on an inactive Specialist and on one whose difference waits, in the new `specialist-paired` scene: - **At 390 × 844, light and dark:** the comparison stacks, with each value under "Accepted here" or "Committed now". It reads whole with no sideways scrolling. - **At 1280 × 720, light and dark:** the three-column table is unchanged. - **Inactive:** the toolbar offers only Activate. Its Listeners tab says "At the machine: Preview rescan". - **Difference waiting:** the toolbar offers Confirm, Decline, Message, Pause and Abort, then "At the machine: Rescan, Archive". The Listeners tab says "At the machine: Add listener, Edit, Remove, Preview rescan".  **Not verified** - I did not try the stacked comparison with a screen reader or on a real phone. - At 390 dark I did not capture the Listeners tab wording for either Specialist. I saw it at 390 light and at both 1280 views.  **Files changed outside the plan's list** - `src/Salon.Host/HostApp.cs` and `src/Salon.Cli/Program.cs`: the mock scene now applies the real paired-device limits, so refused moves really are refused there. - `src/Salon.UI/Components/SpecialistToolbar.razor`: the words about Rescan and Archive belong beside the toolbar. | 332684 | a5791e0e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Stacked comparison not heard in a screen reader   At 640 px and below, `.grant-comparison` in src/Salon.UI/wwwroot/salon.css draws the table as blocks. SpecialistColumn.razor sets explicit table, row, columnheader, rowheader and cell roles, and each value gets its column's name from `data-label` through `::before`. By reading, that keeps each value tied to its field and to accepted or committed. No tool here reads the accessibility tree. To check: on a phone, or in a window 390 px wide, open view `specialist-paired` at /plane?at=demo%2F%40specialist%2Fmixed with a screen reader and move through the table under "Local grant". Expect the field Workflows, then "Accepted here: light", then "Committed now: light, reviewed (waits for you)"; the column's name may be spoken twice. | 181704 |  |

## Stopped attempts

- implement attempt 1: began anew

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,956 tests passed

## Tool calls

- implement attempt 1: `read_file` 55, `search_files` 39, `build` 2, `look` 8, `test` 2, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 24, `build` 2, `search_files` 6, `look` 8, `test` 1

## Session compressions

- implement attempt 1: 1

## Budget

- stopped at the budget of plan SAL-PL-79: 8823003 of 8461217 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- stopped: stopped at the budget of plan SAL-PL-79
- waited: the budget stop stood 2 min until it was acted on
- waited: 27 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Stacked comparison not heard in a screen reader   At 640 px and below, `.grant-comparison` in src/Salon.UI/wwwroot/salon.css draws the table as blocks. SpecialistColumn.razor sets explicit table, row, columnheader, rowheader and cell roles, and each value gets its column's name from `data-label` through `::before`. By reading, that keeps each value tied to its field and to accepted or committed. No tool here reads the accessibility tree. To check: on a phone, or in a window 390 px wide, open view `specialist-paired` at /plane?at=demo%2F%40specialist%2Fmixed with a screen reader and move through the table under "Local grant". Expect the field Workflows, then "Accepted here: light", then "Committed now: light, reviewed (waits for you)"; the column's name may be spoken twice."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/SpecialistToolbar.razor`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.UI.Tests/PairedPageControlTests.cs`
- `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`
