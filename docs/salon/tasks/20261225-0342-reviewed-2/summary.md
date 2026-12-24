---
task: 20261225-0342-reviewed-2
address: SAL-TK-841
workflow: reviewed
steps: SAL-PL-82a
stopped: reviewed
started: 2026-12-24T16:42:59Z
ended: 2026-12-24T17:26:49Z
branch: sal/tk-841
base: 7a98afc6ddab268ec6d6800cf1714b457084cdd8
tokens: 1232019
by-model: claude-opus-5-6=357347, claude-sonnet-5-6=517325
budget: 0
---

# Task 20261225-0342-reviewed-2

## Task

> **What is wanted.** With a Specialist selected, its acts are in the toolbar under the title, and what needs the person stands above the body. The step's line is the measure. This brief adds where to start, what is settled, and what is easy to get wrong. The code was read for it; nothing was built, run or looked at on the page.
>
> **Read first**
> - `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`, headings "Decided" and "The author's choices": the paragraph "The toolbar", its first table, and the paragraphs from "Activate, Confirm and Decline are in the toolbar" to "Above the tabs", then "The overlap in `Toolbar.razor`" and "Scenes". These are settled.
> - `docs/salon/styles/layout.md`: "The right-hand column" and "The toolbar".
> - `docs/salon/styles/visual.md`: rules 13, 14, 16, 17 and 18.
>
> **Where to start** (a start, not a limit on where to look)
> - `src/Salon.UI/Acts.cs`: `Act` (`Main`, `Withheld`, `Disabled`, `Ends`), `ActKind`, `ActState` and `Acts.For`. `ActKind` has no Activate, Confirm or Rescan. `Ends` is `Kind == ActKind.Decline`. A task's Archive does not end today and must stay so; a task's and a plan's Decline does end and must stay so. So kind alone cannot tell a Specialist's Archive from a task's, nor its Decline from theirs. `AddPauses` shows how a withheld Resume is made, and why it does not fit here: it clears every main act.
> - `src/Salon.UI/Components/Toolbar.razor`: how the row draws main, withheld, disabled and ending acts, and `AbortQuestion()`, the question to repeat for a Specialist. `Css(Act)` is private there.
> - `src/Salon.UI/World/WorldColumn.razor`: `tooled` leaves a Specialist out; the `.talk` block draws the loose Message button; the model's line is drawn before the switch; `case NodeKind.Specialist` draws the two parts to be replaced.
> - `src/Salon.UI/World/SpecialistOperations.razor`: the comparison, the moves, the Abort and Archive dialogs, and the listeners with their forms, promotion and preview. This is the file that is split.
> - `src/Salon.UI/World/SpecialistPanel.razor`: the Why banner, the failed turn with Retry, the questions that wait, facts and notes.
> - `src/Salon.UI/SpecialistControls.cs` (`ISpecialistCommands`) and `src/Salon.UI/OptionalParts.cs`: `Parts.Specialists`, `Parts.Commands` and `Parts.Pauses` may each be null.
> - To read, not to change (outside the territory): `src/Salon.Core/SpecialistActivation.cs` (`SpecialistControlState.Of`, the refusals), `src/Salon.Core/SpecialistComparison.cs` (`GrantRow.Waits` says that a row differs), `src/Salon.Core/Pauses.cs` (`PauseHolds`), `src/Salon.Core/SpecialistPicture.cs`, and `src/Salon.Host/SpecialistCommands.cs` (what the engine refuses).
>
> **Easy to get wrong**
> - A Specialist's own pause comes from its standing. `WorldView` takes from the list of paused subjects only the repository's pause for it. `SpecialistControlState` knows nothing of the repository's pause, so its null refusal of Resume does not mean that Resume can be pressed.
> - Abort is offered while the Specialist is paused too, as today.
> - Activate, Confirm and Decline send the difference that is drawn. A drawn comparison is replaced only when it is opened again or after an act, and a refused act counts. State read again from the feed must update the acts and banners without swapping the comparison or what the buttons send.
> - `SpecialistOperations.razor` reads the state only when first drawn and after an act. The new column reads it again when the feed says the phase, turn, tasks or failure changed.
> - After a Retry that was done, `SpecialistPanel` hides the failure (`_given`, `_givenFrom`) until a later one shows. That must hold for both the words and the button once Retry is in the toolbar.
> - `Toolbar.razor` has an early branch for `commands is null`, which tests `ITaskCommands`. Most of a Specialist's acts need `Parts.Specialists` instead, so the hand-over must not fall behind that branch.
> - Archive can be refused at its confirmation, where work began meanwhile. The refusal stays in the dialog, as today; Escape and Cancel close it.
> - The reason that it cannot run is said once in the column, with the problems of the definition and `NotesProblem`. `SpecialistTests.cs` has tests for this.
> - The model's line comes after the toolbar and after what the last act said.
> - `SAL-PL-79a` may change `Toolbar.razor` while you work. Read it again before you edit it, and keep your change to the hand-over and what both files must share. Where merges meet in `salon.css`, `page.md` or `layout.md`, keep both sides.
>
> **Not in this step.** Tabs are step b. Listener forms that open on request, and a local listener in the scene, are step c. Here `SpecialistListeners.razor` keeps the listeners working as they do today, and `SpecialistPanel.razor` keeps the facts and notes, drawn one after the other below.
>
> **Scenes.** In `src/Salon.Mock/Scenes.cs` these have no record that the acts read: Exports and Reports in `specialists`; Exports in `specialist-asks`; Migration and Reports in `specialist-failed`; Dormant, Resting and Retired in `specialist-states`. `AddUnrunnable` in that file is the pattern to copy, with `MockOperated` and `Operate` in `src/Salon.Mock/MockWorld.Specialists.cs`. The phase and the Why of each picture must agree with its record. Leave the scene `actions` alone. The mock is not a full engine: its `ResumeAsync` does not refuse for a paused repository.
>
> **Tests.** Copy `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`, with its fixture `PlaneContext` (in `PlaneTests.cs`), `Open("specialist-operations")` and the mock world as `ISpecialistCommands`. For the acts of each state, `PauseActsTests` in `tests/Salon.UI.Tests/PauseToolbarTests.cs` has a helper, `Shown(acts)`, that writes a row as text with the main and withheld acts marked. `SpecialistTests.cs` renders `SpecialistPanel` directly in its Retry tests and waits on `.specialist-moves` elsewhere: those move with the code, and what they catch must still be caught. The last three tests of `SpecialistOperationsTests.cs` are the listeners' and stay there, for step c.
>
> **Documents.** `layout.md`: the Specialist's lines under "The right-hand column", and "The toolbar". `docs/salon/manual/page.md`: the lines on a Specialist's column and on how it is operated, which name `SpecialistOperations` and say that every move is always drawn.
>
> **How to tell it is done**
> - Each state of a Specialist gives the acts, order, main act and unavailable acts of the plan's paragraph and first table.
> - A test fails for each of the six faults that the step's line names.
> - No loose Message button and no list of moves is left, and no style rule in `src/Salon.UI/wwwroot/salon.css` that only they used.
> - The build and the tests pass.
> - The scenes `specialists`, `specialist-states`, `specialist-operations`, `specialist-asks` and `specialist-failed` were looked at, at 390 and 1280 pixels wide, and the account says what was seen or that it could not be looked at.
>
> The step's line, as the user approved it: **Specialist acts in the toolbar.** `src/Salon.UI/Acts.cs` defines what each state of a Specialist offers, in the order and with the main act of the paragraph "The toolbar" of "The author's choices", and offered and unavailable as the table of that heading says. `Acts.For` takes from `PauseHolds` whether Resume is withheld, and does not add a Specialist's pauses with `AddPauses`. `Act.Ends` covers a Specialist's Archive and not its Decline of a difference, and is unchanged for a task's and a plan's acts. A new `src/Salon.UI/World/SpecialistColumn.razor` reads the Specialist's state, again when the feed says its phase, turn, tasks or failure changed, draws `Components/Toolbar.razor` and then what stands above the body, and keeps a drawn comparison until it is opened again or an act is made. The comparison is drawn wherever the Specialist has a difference and is not archived, whether or not an act on the difference is offered. The comparison shows the rows that differ, with the rows that are the same behind a control that says how many there are. The sentence "A permission withdrawn and committed again waits for you." becomes a tip on the heading "Withdrawn already". The change to `Toolbar.razor` is kept small, as the paragraph "The overlap in `Toolbar.razor`" of "The author's choices" says: the file takes a Specialist and hands the row to a new `src/Salon.UI/Components/SpecialistToolbar.razor`, which makes the acts through `ISpecialistCommands`. `WorldColumn.razor` draws no loose Message button for a Specialist. `SpecialistOperations.razor` becomes `SpecialistListeners.razor`, which keeps the listeners only, and `SpecialistPanel.razor` keeps the facts and notes. The scenes named in "The author's choices" give every Specialist a record that the acts read, so that each shows its real toolbar. The step keeps the rules of "The toolbar" in `docs/salon/styles/layout.md` and adds the Specialist to them, with why its difference is decided there and not beside the change, and rewrites what "The right-hand column" says of a Specialist. `docs/salon/manual/page.md` is updated where it says how a Specialist is operated. Tests copy `tests/Salon.UI.Tests/SpecialistOperationsTests.cs` and catch an act offered that the engine would refuse, a main act that does not stand first, a Decline of a difference that takes the place of the act that ends the Specialist, a Confirm that sends another difference than the drawn one, an Archive made without its dialog, and a difference that stands with no comparison drawn.
>
> This is step SAL-PL-82a of the plan in docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-82a` is built and ticked. With a Specialist selected, its acts are now in the toolbar under the title, and what needs you stands above the body. The last run of the selected tests passed (273 UI tests and 1 engine test).  **What changed** - **Toolbar:** the acts come from the same list as other acts (`Acts.For`), in the plan's order, with the main act first. Archive stands last and apart, and asks in a dialog that names the Specialist. Abort asks in the toolbar. - **Above the body:** the column says why the Specialist is not working, any faults and failures, a waiting difference as a comparison table, and waiting questions. - **Removed:** the loose Message button, the list of moves, `SpecialistOperations.razor` and the style rules only they used. Listeners now live in `SpecialistListeners` and work as before. - **Also updated:** the mock scenes, the tests, `layout.md` and `page.md`. Every file I changed is on the plan's list.  One rule to know about: Retry is also left out when a spending limit would stop the turn.  **What I saw in the browser**  I looked at all five scenes at both 390 and 1280 px wide:  \| Scene \| What showed \| \|---\|---\| \| `specialists` \| Exports with Archive disabled and the running task listed; Reports with Message as the main act \| \| `specialist-states` \| Resting, Dormant, Broken and Retired, each with the expected acts; Broken has no main act and Retired has none at all \| \| `specialist-operations` \| A mixed difference with Confirm first and the unchanged rows folded away, the Archive dialog, and a busy Specialist \| \| `specialist-asks` \| The line saying two questions wait in the chat \| \| `specialist-failed` \| Retry first, above the failure message \|  At 390 px, Archive wraps onto its own line, aligned right.  **Left for later steps:** tabs are step b. Listener forms that open on request are step c.  **Not verified** - I did not see in the browser a Resume blocked by the repository's pause. - I did not look at the Specialist in `specialist-states` whose definition waits to be confirmed. - I did not hover over the disabled Archive button to see its tip. - I did not run the full test suite; the check step does that. | 399725 | a483ce7a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A state that cannot be read is said twice   Where the Specialist cannot be read, the column draws the same red banner twice: once above the body (`_problem` in src/Salon.UI/World/SpecialistColumn.razor) and once at the foot (`_problem` in src/Salon.UI/World/SpecialistListeners.razor). Seen in the scene `actions` at `/plane?at=demo%2F%40specialist%2Fexports`: "No Specialist 'Exports' is listed." stands above the waiting question and again under Notes. The server does the same: `LookAsync` and `ListenersAsync` in src/Salon.Host/SpecialistCommands.cs both open the repository first and answer with the exception's message. The deleted SpecialistOperations.razor said it once (`problem ?? (state is null ? listenersProblem : null)`), and the plan's second table puts "A state that cannot be read" above the tabs only. Let the listeners leave out a problem the column has already said, as `Cannot` does for `Unable`, and still say one that is theirs alone. Leave the scene `actions` as it is; add a test that the problem stands once. - to fix: No test holds what the column tells the toolbar   The step asks for a test that catches an act offered that the engine would refuse. `SpecialistActsTests` tests `Acts.For` with a state made by hand, so nothing tests `Row()` in src/Salon.UI/World/SpecialistColumn.razor, which decides that state. By reading the tests, each of these faults would leave them all passing: (1) `Pause` left null or read for the wrong repository, so that a paused Specialist in a paused repository is offered a Resume that is refused; (2) the `Spent` rule dropped, so that Retry is offered where the cap or the repository's limit is reached and `RetryTurnAsync` refuses. Add tests that render `SpecialistColumn`: one with the repository paused, which finds Resume withheld with its refusal as the tip (PauseToolbarTests.cs does this for the Desk), and one with a failed turn and the cap reached, which finds no Retry. - to fix: No test fails if the feed stops updating the acts   The step says that the column reads the state again when the feed reports a changed phase, turn, tasks or failure. `State_read_again_from_the_feed_leaves_the_drawn_difference_and_what_the_buttons_send` in tests/Salon.UI.Tests/SpecialistToolbarTests.cs asserts only that the comparison and the sent difference stay the same, which also holds if `OnParametersSetAsync` never reads again after the first time. Add a test where the state changes outside the column and the picture changes with it, and the toolbar follows: for example, the Specialist is paused through the mock world, the column is rendered with the new picture, and the row offers Resume and no longer Pause. - unverified: Resume withheld by a paused repository, in a browser   I tried to pause the repository in the scene `specialist-operations` and then select a Specialist, but my selector for the Specialist in `/list` matched nothing. The withheld Resume was checked by reading `Row()` and `Acts.For` only. - follow-up: A definition changed while the column is open   For an active Specialist whose accepted grant still holds, a newly committed definition changes neither phase, turn, tasks nor failure in `SpecialistPicture` (src/Salon.Engine/SpecialistPictures.cs). A column already open therefore shows no comparison and no Confirm until one of those changes, an act is made, or it is opened again. The step names exactly those four triggers, so this is not a fault of this change. A picture that says a difference waits would close the gap; that needs src/Salon.Core and src/Salon.Engine, outside this plan's territory. | 345592 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-82a` is built and ticked, and the three review findings are fixed. With a Specialist selected, its acts are now in the toolbar under the title, and what needs you stands above the body. The build passed, and the selected Specialist tests passed (48 UI tests and 1 engine test).  **What changed in the step** - **Toolbar:** the acts come from `Acts.For`, in the plan's order, with the main act first. Archive stands last and apart, and asks in a dialog that names the Specialist. Abort asks in the toolbar. - **Above the body:** the column says why the Specialist is not working, any faults and failures, a waiting difference as a comparison table, and waiting questions. - **Removed:** the loose Message button, the list of moves, `SpecialistOperations.razor` and the style rules only they used. Listeners now live in `SpecialistListeners` and work as before. - **Also updated:** the mock scenes, the tests, `layout.md` and `page.md`. Every changed file is on the plan's list.  Retry is also left out when a spending limit would stop the turn.  **Review fixes** - **Error said twice:** a Specialist that cannot be read is now reported once. A problem with only the listeners still shows. - **What the column tells the toolbar:** new tests check that a paused repository makes Resume unavailable, and that a reached spending limit removes Retry. - **Updates from the feed:** a new test checks that the acts follow a change in phase, turn, tasks or failure.  **Seen in the browser** - **Before these fixes:** I looked at the five scenes (`specialists`, `specialist-states`, `specialist-operations`, `specialist-asks`, `specialist-failed`) at 390 and 1280 px. Each showed the expected acts, and at 390 px Archive wrapped onto its own line. - **After these fixes, at 1280 px:**   - In `actions`, the error now shows once.   - With both Quiet and its repository paused, Resume shows as unavailable.   - Returned, whose definition waits to be confirmed, offers Confirm first.   - Busy's disabled Archive says what is running when hovered.  **Left for later steps:** tabs are step b. Listener forms that open on request are step c.  **Follow-ups, not fixed** - **New commits:** an already open column does not notice a newly committed definition until the phase, turn, tasks or failure change, you make an act, or you reopen it. Fixing this needs changes outside the plan's territory. - **Mock page only:** after Pause, the status pill still says "Active" while the banner says paused.  I did not run the full test suite; the check step does that. | 117600 | 43b57e13 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Withheld Resume was not seen in a browser   I did not look at the withheld Resume of a paused Specialist whose repository is paused too. The bUnit test A_paused_specialist_of_a_paused_repository_has_Resume_withheld_and_names_the_repository covers it, and the author reports seeing it at 1280 px. I also did not look at the scenes specialists and specialist-asks, and at 390 px I looked only at Mixed in specialist-operations. - follow-up: An open column misses a changed definition   While a Specialist's column is open, a definition that changes on the main branch shows no new difference until the phase, turn, tasks or failure changes, an act is made, or the column is reopened. The feed does not carry the change. A fix needs src/Salon.Core and src/Salon.Engine, which lie outside this plan's territory. - follow-up: Escape from the Archive dialog loses the focus   In specialist-operations, on Quiet, Escape closes the Archive dialog and leaves the focus on the page's body, not on the Archive button (src/Salon.UI/Components/SpecialistToolbar.razor, CloseArchive). Someone on the keyboard starts again from the top of the page. I found no code in src/Salon.UI that gives the focus back after a dialog, so this is best settled for all dialogs at once. - follow-up: The mock's pill stays Active after Pause   In the mock scene specialist-operations, after Pause on Quiet, the pill beside the name still says Active while the row offers Resume and the banner says Paused. The mock changes what it holds of the Specialist but not the phase in its picture. In specialist-states, where the scene sets the phase, Resting shows Paused in both places. | 369102 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,384 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,393 tests passed

## Tool calls

- implement attempt 1: `read_file` 63, `search_files` 33, `delete` 2, `build` 3, `test` 2, `look` 10, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 32, `build` 1, `look` 8, `search_files` 16, `test` 1, 3 refused
- implement attempt 2: `read_file` 13, `search_files` 15, `build` 1, `test` 1, `look` 7, 1 refused
- review attempt 2: `read_file` 33, `search_files` 7, `build` 1, `test` 1, `look` 6

## Session compressions

- implement attempt 1: 2
- review attempt 2: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 745317 of 643888 weighted tokens

## What the human did

- raised the budget by 300000 weighted tokens

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `test` refused once: "Give select. A call without names runs the whole suite, which the workflow's check runs after your step. Name the tests you added and those your change may have broken."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 166005, 173986
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 4 min until it was acted on
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Withheld Resume was not seen in a browser   I did not look at the withheld Resume of a paused Specialist whose repository is paused too. The bUnit test A_paused_specialist_of_a_paused_repository_has_Resume_withheld_and_names_the_repository covers it, and the author reports seeing it at 1280 px. I also did not look at the scenes specialists and specialist-asks, and at 390 px I looked only at Mixed in specialist-operations. - follow-up: An open column misses a changed definition   While a Specialist's column is open, a definition that changes on the main branch shows no new difference until the phase, turn, tasks or failure changes, an act is made, or the column is reopened. The feed does not carry the change. A fix needs src/Salon.Core and src/Salon.Engine, which lie outside this plan's territory. - follow-up: Escape from the Archive dialog loses the focus   In specialist-operations, on Quiet, Escape closes the Archive dialog and leaves the focus on the page's body, not on the Archive button (src/Salon.UI/Components/SpecialistToolbar.razor, CloseArchive). Someone on the keyboard starts again from the top of the page. I found no code in src/Salon.UI that gives the focus back after a dialog, so this is best settled for all dialogs at once. - follow-up: The mock's pill stays Active after Pause   In the mock scene specialist-operations, after Pause on Quiet, the pill beside the name still says Active while the row offers Resume and the banner says Paused. The mock changes what it holds of the Specialist but not the phase in its picture. In specialist-states, where the scene sets the phase, Resting shows Paused in both places."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/SpecialistToolbar.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
- `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`
