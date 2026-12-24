---
task: 20261225-0519-reviewed
address: SAL-TK-848
workflow: reviewed
steps: SAL-PL-82c
stopped: reviewed
started: 2026-12-24T18:19:58Z
ended: 2026-12-24T18:33:02Z
branch: sal/tk-848
base: 3f22f255e33b3908287cb438ad2449ffdc402d35
tokens: 371067
by-model: claude-opus-5-6=105291, claude-sonnet-5-6=160485
budget: 0
---

# Task 20261225-0519-reviewed

## Task

> **What is wanted.** In a Specialist's Listeners tab the rules are listed, and no form is drawn until a button asks for it. Everything the tab can do today it can still do. The step's line is the measure. This brief adds where to start, what is settled and what is easy to get wrong. The code was read for it; nothing was built, run or looked at on the page.
>
> **Read first**
> - `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`: under "Decided", the entry on the listener controls; under "The author's choices", the paragraph "Listeners" and that table's row for "Listeners". These are settled.
> - `docs/salon/styles/visual.md`, rules 13, 14 and 17, and `docs/salon/styles/layout.md`, "The right-hand column".
>
> **Where to start** (a start, not a limit on where to look)
> - `src/Salon.UI/World/SpecialistListeners.razor`: the whole tab. Today `.listener-form` and `.listener-preview` are always drawn. `Edit` fills the fields of the one form; `SetAsync`, `RemoveAsync` and `PromoteAsync` go through `Do`, which keeps the outcome in `_message`.
> - `src/Salon.UI/World/SpecialistColumn.razor`: draws that part under every tab with `Shown`, because it reads the listeners for the tab's count (`OnRead`) and keeps what was typed. Keep both.
> - `src/Salon.UI/wwwroot/salon.css`: the rules for `.specialist-listeners`, `.listener-form`, `.listener-preview`, `.listener-promotion` and `.specialist-preview`.
> - `src/Salon.Mock/OperatedSpecialists.cs`: the scene. `MockOperated.Edits`, in `src/Salon.Mock/MockWorld.Specialists.cs`, holds the local listeners; `SetListenerAsync` there shows how one is made with `SpecialistListening.Set`.
> - To read, not to change (outside the territory): `src/Salon.Core/SpecialistListening.cs`, for `ListenerView`, `ListenerRule`, `ListenerChange` and what `Set`, `Remove` and `Promotion` do.
>
> **Easy to get wrong**
> - `Do` does not look at whether the act was done. A Set that was done closes the form; a refused Set keeps it open with every field as typed, and the refusal in the engine's words. The listeners are read again after either, and that must not reset an open form.
> - Add after an Edit opens an empty form, with the origin at its default. Edit after another Edit, or while the form is already open, shows the listener that was pressed.
> - An open form and what was typed in it survive a change of tab, as now: `SpecialistTests.cs` has a test that types in the form in the column (about line 393), which now has to open the form first.
> - Where the listeners cannot be changed (`ListenerView.Unable`), Add and Edit are left out, and the tab says why unless the banner above does (`Cannot`). Preview is still offered there, as today: an inactive Specialist is told why it needs a commit to look from.
> - Removing a listener that the definition shares takes it out of the list, but leaves a change that can be promoted ("Remove ..."). So Promote stands beside each change of `view.Promotion`, not beside the rules, and nothing of it is drawn where there is none.
> - Salon's own rules (`SpecialistListening.Intrinsic`) have neither Edit nor Remove.
> - What was withdrawn from a listener is still said.
> - None of the buttons here is a primary one. Edit and Remove are repeated on every rule, so each needs a spoken name that says which listener it is for.
>
> **The scene.** One Specialist of `specialist-operations` gets a local listener, inside what it concerns (`docs/**`). Which one is yours to choose; the tests that count or name the listeners of a Specialist in that scene must still say what they say now, or be put right with the reason. The scene should show a rule with "last changed by" and a Promote button.
>
> **Not in this step.** The toolbar, what stands above the tabs, and the other three tabs are done.
>
> **Tests.** Copy the three tests in `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`, with its constructor and its `Listeners(name)` helper. They fill the forms as they are drawn today, so each has to open its form first.
>
> **Documents.** `docs/salon/manual/page.md`, under "A Specialist is operated from its column": the item "Listeners", and the sentence on the scene `specialist-operations` if the local listener belongs there. Other plans change that file and `salon.css` too: where a merge meets, keep both sides.
>
> **How to tell it is done**
> - Opening the tab draws the rules and buttons and no form. One form is open at a time, and Cancel closes it.
> - Add, Edit, Remove, Promote and Preview each still do what they did.
> - A test fails for each of the four faults that the step's line names, and for two forms open together.
> - The build and the tests pass.
> - The Listeners tab of `specialist-operations` was looked at, at 390 and 1280 pixels wide, with no form open, with each form open and with a refused Set, and the account says what was seen or that it could not be looked at.
>
> The step's line, as the user approved it: **Listener forms on request.** `src/Salon.UI/World/SpecialistListeners.razor` keeps every listener control and opens no form until a button asks for the form, as the entry on the listener controls under "Decided" and the paragraph "Listeners" of "The author's choices" say. Each rule reads at a glance as its name, what it hears and its origin, with the muted line under them. Add and Edit open the form that sets a listener, Preview opens the form that previews a rescan with its result, and Remove and Promote are buttons. The step keeps "The right-hand column" of `docs/salon/styles/layout.md` and rules 13, 14 and 17 of `docs/salon/styles/visual.md`. Each field of a form is a label above its control, and one form is open at a time, so opening a form closes the other. The one primary button of the view is the main act of the toolbar above, so Add, Edit, Remove, Promote, Preview and Set are not primary buttons. The list of rules is never folded, and each button that opens a form is named for what the form does. `src/Salon.Mock/OperatedSpecialists.cs` gives one Specialist of the scene `specialist-operations` a local listener, so that the scene shows Promote. `docs/salon/manual/page.md` says what the tab offers. Tests copy the listener tests of `tests/Salon.UI.Tests/SpecialistOperationsTests.cs` as `SAL-PL-82a` leaves them, and catch a form drawn before it is asked for, an Edit that opens another listener's values, a refused Set that loses what was typed and a listener that cannot be removed.
>
> This is step SAL-PL-82c of the plan in docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All done; writing up now.  **`SAL-PL-82c`, listener forms on request, is built.** The build passes, and so do all the UI tests plus the skin-seam and architecture tests (4,031 in total). I did not run the process tier, as nothing I changed starts a process.  **What the tab does now** - It draws the rules and buttons with no form. **Add listener** and **Edit** open the set form, and **Preview rescan** opens the preview form with its result. Only one is open at a time. - **Cancel** closes a form, and so does a Set that succeeds. A refused Set keeps the form open with what was typed. Opening a form moves focus to its first field. - **Edit**, **Remove** and **Promote** are plain buttons, each spoken with its listener's name. No button in the tab is primary. - Where listeners can't be changed, **Add listener** and **Edit** are hidden. **Remove** is still shown on rules salon doesn't give, as before. - In the scene `specialist-operations`, Quiet now has a local listener `notes` (`docs/notes/**`), so Promote shows. `docs/salon/manual/page.md` says the same.  **One change the brief didn't ask for:** a refused Set now shows its reason inside the form, not at the top of the tab. At 390 pixels the top was out of view, so pressing Set seemed to do nothing. Other outcomes still show at the top.  **Tests** - The new tests catch the four faults in the step's line, and two forms open at once. - I also changed `tests/Salon.UI.Tests/SpecialistTests.cs`, which the step's `Files:` item doesn't list. Its listener-count test types into the form, so it has to open it first. It now also checks that what was typed survives a change of tab.  **What I saw on the page** (light mode, 390 and 1280 pixels) - With no form open, and with Add, Edit and Preview open, everything fitted the column. - A refused Set kept its fields and showed the engine's words. At 1280 × 1000 only the first line of the refusal was above the bottom edge, so you scroll to read the rest. - On an inactive Specialist, Preview said it needs a commit to look from (1280 only).  **Left as it is** - **Promote in the made-up page:** every promotion is answered "There is no workflow 'specialist'", as it was before this step, because the mock doesn't offer that workflow. The new Promote test relies on that answer, so it will need updating when the mock is fixed. - **Keyboard focus:** closing a form doesn't return focus to the button that opened it. I read this from the code and didn't try it with a keyboard.  **Not checked:** dark mode, and pressing Remove or Promote in the browser (tests cover both).  I ticked `SAL-PL-82c` in the plan. | 160485 | 054ce7a5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Enter in a field can leave the refusal out of view   Scene specialist-operations, Quiet, 1280 x 900, Listeners tab: press Add listener, type 'far' as the name and '../outside/**' in Paths, then press Enter in Paths. The Set is refused and the form stays as typed, but the refusal is drawn below Origin, under the bottom edge of the column, and nothing visible changes. It is in view when Set itself is pressed (seen at 1280 x 900), and after Enter at 390 x 900. It has role=alert, so a screen reader is told of it. SpecialistListeners.razor could scroll the refusal into view when it appears, or draw it at the head of the form. - follow-up: Focus falls to the page when a form closes   Open() moves focus into the form's first field, but Close() and a Set that was done remove the focused element and give focus to nothing. A keyboard user starts again from the top of the page. LongText.razor returns focus to its opener (_leave and _opener); the same would do here. Read from the code, and also stated by the author; not tried by keyboard. - follow-up: The made-up page refuses every promotion   In specialist-operations, Promote on 'notes' answers "There is no workflow 'specialist'.", because the mock does not offer that workflow. The scene now shows Promote, so the person will meet this at the gate SAL-PL-82d. The mock did this before the step. The test Removing_a_listener_the_definition_shares_leaves_a_change_that_may_be_promoted asserts that refusal, so it must change when the mock offers the workflow. | 210582 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,413 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 23, `build` 2, `test` 3, `report` 1, `look` 6, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 17, `search_files` 10, `build` 1, `look` 6, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Enter in a field can leave the refusal out of view   Scene specialist-operations, Quiet, 1280 x 900, Listeners tab: press Add listener, type 'far' as the name and '../outside/**' in Paths, then press Enter in Paths. The Set is refused and the form stays as typed, but the refusal is drawn below Origin, under the bottom edge of the column, and nothing visible changes. It is in view when Set itself is pressed (seen at 1280 x 900), and after Enter at 390 x 900. It has role=alert, so a screen reader is told of it. SpecialistListeners.razor could scroll the refusal into view when it appears, or draw it at the head of the form. - follow-up: Focus falls to the page when a form closes   Open() moves focus into the form's first field, but Close() and a Set that was done remove the focused element and give focus to nothing. A keyboard user starts again from the top of the page. LongText.razor returns focus to its opener (_leave and _opener); the same would do here. Read from the code, and also stated by the author; not tried by keyboard. - follow-up: The made-up page refuses every promotion   In specialist-operations, Promote on 'notes' answers "There is no workflow 'specialist'.", because the mock does not offer that workflow. The scene now shows Promote, so the person will meet this at the gate SAL-PL-82d. The mock did this before the step. The test Removing_a_listener_the_definition_shares_leaves_a_change_that_may_be_promoted asserts that refusal, so it must change when the mock offers the workflow."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/OperatedSpecialists.cs`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
