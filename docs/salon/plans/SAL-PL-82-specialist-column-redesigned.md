# The Specialist's column: a toolbar, tabs and progressive disclosure

Display title: Specialist column redesign

With a Specialist selected, the right-hand column puts the acts on it in the toolbar, keeps what needs
the person above the body, and splits the rest into tabs that show as much as is asked for. The person's
words (2026-12-25): "When specialists are selected, we don't follow the rule of state-change buttons
living in the toolbar at the top. We also pack way too much into the inspector, the whole thing needs a
revisit, putting into tabs, and a progressive disclosure pass."

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Icon: 🎛️

## What is there already

Read from the code at `86c8bd93`. Nothing was run, and the page was not looked at.

- `src/Salon.UI/World/WorldColumn.razor` draws `Components/Toolbar.razor` for a task, its steps, a Desk
  and a repository. A Specialist gets a loose Message button, its model's line, then `SpecialistPanel`
  and `SpecialistOperations`, one after the other.
- `src/Salon.UI/World/SpecialistPanel.razor` draws why the Specialist is not working, a failed turn with
  Retry, goal, progress, last turn, spending, plans, tasks, why it will take a turn, the count of
  questions that wait, and notes.
- `src/Salon.UI/World/SpecialistOperations.razor` draws the comparison with Confirm and Decline or
  Activate, a list of moves with the reason each unavailable one is off, what runs, the listeners with
  Edit and Remove, a form to set one, promotion, and a preview form. It reads the Specialist's state when
  it is first drawn and after each act.
- `src/Salon.UI/Acts.cs` names no Specialist. `SpecialistControlState` in
  `src/Salon.Core/SpecialistActivation.cs` says why Pause, Resume, Rescan and Archive are unavailable.
- In `src/Salon.UI/Acts.cs`, `Act.Ends` holds for the Decline kind alone, and `Components/Toolbar.razor`
  draws such an act apart and in the danger style. `AddPauses`, for a thing that a pause holds, clears
  every main act and puts Resume first as the main one, or adds it withheld where a parent's pause holds.
- `ISpecialistCommands` in `src/Salon.UI/SpecialistControls.cs` takes, for Activate, Confirm and
  Decline, the difference the person was shown, and refuses where the definition changed since.
- `docs/salon/styles/layout.md`: "The toolbar" names no Specialist, and "The right-hand column" says only
  that "The person's moves on the Specialist are there too".
- In `src/Salon.Mock`, only the scene `specialist-operations` and two Specialists of `specialist-states`
  have a record that the person's acts read. `LookAsync` answers the others with "No Specialist is
  listed".
- No command of salon's command line for a listener was found. `docs/salon/manual/server.md` says the
  person's side is an engine operation that the page offers.
- `SpecialistListening.Rules` in `src/Salon.Core/SpecialistListening.cs` always gives three rules of salon's
  own, which cannot be removed or changed.
- `src/Salon.Mock/OperatedSpecialists.cs` gives each of the five Specialists of `specialist-operations` one
  shared listener and no local one, so that scene has nothing to promote.

## Decided

- The person (2026-12-25), quoted above.
- The task that asks for this plan settles from those words: the buttons that change a Specialist's state
  are in the toolbar under the title, the body is in tabs, and every part gets a progressive disclosure
  pass as the style guide means it, not only a move into tabs.
- The person (2026-12-24, choice 146 of SAL-TK-825): "Refused from the phone: adding a repository or
  browsing folders, raising a budget, changing Specialists, and starting a task from the form."
- **Choice 105 of SAL-TK-833: The listener controls in a Specialist's column.** 2026-12-25, cowtrix took
  "Keep all, opened when wanted": "A Listeners tab lists each rule: name, what it hears, origin. Add,
  Edit, Remove, Promote and Preview are buttons; a form opens only when its button is pressed."
- The person (2026-12-25), on the order of this plan: "The person wants this redesign before the phone plan,
  2026-12-25." With it: "SAL-PL-82a waits on no step of SAL-PL-79 and on no open gate, so that it can start
  when the plan is approved." and "SAL-PL-79d will wait on SAL-PL-82d instead: the owner of SAL-PL-79 is
  asked for that change once this plan is on main."

## The author's choices

**The toolbar.** A difference waits until it is declined. The order is: Activate, or Confirm and Decline while the difference waits; Retry;
Resume; Message; Confirm, once the difference is declined; Pause; Abort; Rescan; then Archive, last and
apart. The main act is the first that is offered of Activate, a Confirm that waits, Retry, a Resume that
can be pressed, and Message, so the main act always stands first in the row. Where none of those is
offered, no act is the main one, and Decline is never the main one. A Resume that the repository's pause
withholds stands after Message. A waiting Confirm and an offered Retry therefore stay ahead of Resume,
which is why a Specialist's pauses are not added by `AddPauses`.

Archive is the act that ends a Specialist: it alone is drawn as the ending act. Decline refuses one
difference and ends nothing, so it is a plain button that acts at once, as today.

An act that does not apply in the Specialist's state is left out, as the toolbar does for a task: the
state badge and the banner under the toolbar already say why. Two acts differ, Resume and Archive.

| Act | Offered | Unavailable |
| --- | --- | --- |
| Activate | Not active, with a difference | Left out |
| Confirm, Decline | Active, with a difference; Decline left out once declined | Left out |
| Retry | The last turn failed and nothing holds the next one | Left out |
| Resume | Active, and held by its own pause or its repository's | Held by the repository's pause: withheld with that refusal, as a task's Resume is |
| Message | The Specialist may be talked to | Left out |
| Pause | Active and not paused by itself | Left out |
| Abort | Active; asks in the toolbar first, as for a task | Left out |
| Rescan | Active and able to run | Left out |
| Archive | Active; asks in a dialog that names the Specialist | Work runs: shown disabled, with the refusal as its tip, and what runs is listed in Status |

Archive is shown disabled for running work so that it does not come and go as turns start and end.

**Activate, Confirm and Decline are in the toolbar, not beside the change.** `layout.md` decides a plan's
change beside the change, because a plan may hold several things to decide. A Specialist has at most one
difference at a time, so a toolbar button cannot mean another one, and the person's words put state
buttons at the top. The comparison stands open above the tabs whenever the Specialist has a difference
and is not archived, as today, whether or not the page offers an act on the difference. So what a button
accepts is on view, and the comparison can be read without an act being offered.

**Retry is in the toolbar too.** A task's Retry is there, and the failure stays in words above the tabs.

**A declined difference stays above the tabs**, marked "Declined", for as long as the difference lasts.

**A comparison that is drawn is not swapped under the person.** The column follows the Specialist's state
as it changes, but replaces a drawn comparison only when it is opened again or after an act.

**Above the tabs**, in order: the toolbar, what the last act said, the model's line, why it cannot run
(with the definition's problems and notes that cannot be read), a failed turn, the comparison, and the
questions that wait.

**Tabs.** Status, Work, Notes and Listeners. Status is always drawn and opens first: it answers what the
Specialist is for and what it is doing. Each other tab carries its count and is left out when empty, as in
the Desk's column. Listeners is left out only where the listeners cannot be read, as salon itself gives every
Specialist three rules. The chosen tab is kept for each Specialist.

| What the column shows today | Place |
| --- | --- |
| Why it is not working, problems, failed turn, questions that wait | Above the tabs |
| A state that cannot be read, and what the last act said | Above the tabs |
| Retry, Message, the moves | Toolbar |
| The comparison, what was withdrawn, that it was declined | Above the tabs |
| "A permission withdrawn and committed again waits for you." | A tip on the heading "Withdrawn already", which is drawn only where something was withdrawn, as today: the sentence explains that list, and no explaining sentence stands on a view |
| Why a move is unavailable | The banner, the withheld Resume or the tip of Archive, as in the first table |
| Model | Above the tabs, as for a Desk |
| Goal, progress, last turn, taking a turn, what runs, why it will take a turn, spending | Status |
| Plans and tasks | Work, one count for both |
| Notes | Notes |
| Listeners, what was withdrawn from one, promotion, the forms | Listeners |
| "Accepted here, and committed now." and "As committed, with its cap..." | Dropped: the column headings and the banner say both |
| "No plan holds it.", "None delegated.", "No notes yet." | Dropped: an empty tab is left out |

**Listeners.** Under a rule's name, what it hears and its origin, a muted line says whether salon gives the
rule, the definition shares it or it is local, and who changed a local one last, as today. Edit and Remove
stay on the rules that salon does not give. Add and Edit open one form, which Cancel or a Set that was done
closes. A refused Set keeps the form open with what was typed. Where the listeners cannot be changed
(`ListenerView.Unable`), Add and Edit are left out, as today's form is, and the tab says why unless the
banner above already does. Promote stands beside each change that promotion would make, and is drawn only
where there is one. Preview is offered wherever it is today.

**A paired phone.** This plan gives a paired phone no limits of its own, and changes nothing of what the
engine refuses. `SAL-PL-79d` applies its limits to the toolbar and the Listeners tab afterwards. The
comparison can be read without an act being offered.

**Order with other plans.** The person wants this redesign before the phone plan, so no step of this plan
waits on a step of SAL-PL-79 or on an open gate of another plan, and `SAL-PL-82a` can start when the plan
is approved. `SAL-PL-79d` is to wait on `SAL-PL-82d` instead: the owner of SAL-PL-79 is asked for that
wait once this plan is on main. Steps of this plan therefore run beside open steps of SAL-PL-78,
SAL-PL-79, SAL-PL-80 and SAL-PL-81, and each shared path has its reason in a "Same file" item.

**The overlap in `Toolbar.razor`.** `SAL-PL-79a` changes what a decision names in
`src/Salon.UI/Components/Toolbar.razor`. To keep this plan's change to that file small, `Toolbar.razor`
takes a Specialist and hands the row to a new `src/Salon.UI/Components/SpecialistToolbar.razor`, which
draws the row as `Toolbar.razor` draws it for a task and holds everything that is a Specialist's: its
acts, the question before Abort, the Archive dialog and what the last act said.

**Scenes.** Authors and reviewers look at `specialists`, `specialist-states`, `specialist-operations`,
`specialist-asks` and `specialist-failed`, at 390 and 1280 pixels wide.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-841; large} **Specialist acts in the toolbar.** `src/Salon.UI/Acts.cs` defines what each state of a Specialist offers, in the order and with the main act of the paragraph "The toolbar" of "The author's choices", and offered and unavailable as the table of that heading says. `Acts.For` takes from `PauseHolds` whether Resume is withheld, and does not add a Specialist's pauses with `AddPauses`. `Act.Ends` covers a Specialist's Archive and not its Decline of a difference, and is unchanged for a task's and a plan's acts. A new `src/Salon.UI/World/SpecialistColumn.razor` reads the Specialist's state, again when the feed says its phase, turn, tasks or failure changed, draws `Components/Toolbar.razor` and then what stands above the body, and keeps a drawn comparison until it is opened again or an act is made. The comparison is drawn wherever the Specialist has a difference and is not archived, whether or not an act on the difference is offered. The comparison shows the rows that differ, with the rows that are the same behind a control that says how many there are. The sentence "A permission withdrawn and committed again waits for you." becomes a tip on the heading "Withdrawn already". The change to `Toolbar.razor` is kept small, as the paragraph "The overlap in `Toolbar.razor`" of "The author's choices" says: the file takes a Specialist and hands the row to a new `src/Salon.UI/Components/SpecialistToolbar.razor`, which makes the acts through `ISpecialistCommands`. `WorldColumn.razor` draws no loose Message button for a Specialist. `SpecialistOperations.razor` becomes `SpecialistListeners.razor`, which keeps the listeners only, and `SpecialistPanel.razor` keeps the facts and notes. The scenes named in "The author's choices" give every Specialist a record that the acts read, so that each shows its real toolbar. The step keeps the rules of "The toolbar" in `docs/salon/styles/layout.md` and adds the Specialist to them, with why its difference is decided there and not beside the change, and rewrites what "The right-hand column" says of a Specialist. `docs/salon/manual/page.md` is updated where it says how a Specialist is operated. Tests copy `tests/Salon.UI.Tests/SpecialistOperationsTests.cs` and catch an act offered that the engine would refuse, a main act that does not stand first, a Decline of a difference that takes the place of the act that ends the Specialist, a Confirm that sends another difference than the drawn one, an Archive made without its dialog, and a difference that stands with no comparison drawn.
  - Files: `src/Salon.UI/Acts.cs`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.UI/Components/SpecialistToolbar.razor`, `src/Salon.UI/World/SpecialistColumn.razor`, `src/Salon.UI/World/WorldColumn.razor`, `src/Salon.UI/World/SpecialistPanel.razor`, `src/Salon.UI/World/SpecialistOperations.razor`, `src/Salon.UI/World/SpecialistListeners.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/Scenes.cs`, `src/Salon.Mock/MockWorld.Specialists.cs`, `src/Salon.Mock/OperatedSpecialists.cs`, `tests/Salon.UI.Tests/SpecialistTests.cs`, `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`, `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79a` changes what a decision on a task's gate or a plan's landing names in `Toolbar.razor`, and this step adds a branch for a Specialist there, so where the two change the same lines both changes are kept. `SAL-PL-79a`, `SAL-PL-79c`, `SAL-PL-80b` and `SAL-PL-80c` change what `page.md` says of a changed gate, pairing and a task's change, and `SAL-PL-79c` names the pairing page in `layout.md`, while this step changes what both documents say of a Specialist. `SAL-PL-80b` changes how the sign of a changed file is drawn in `salon.css`, which a Specialist's column does not use. `SAL-PL-81c`, `SAL-PL-81d`, `SAL-PL-81e`, `SAL-PL-81g`, `SAL-PL-81h` and `SAL-PL-81j` change the conversation, its widgets, their rules in `salon.css`, the command bar section of `layout.md`, the conversation's lines in `page.md` and the scenes `actions` and `long-conversation`, while this step changes a Specialist's rules, sections and scenes; both sides may add to the list of scenes in `page.md`, where both lines are kept. `SAL-PL-79a` lists `src/Salon.UI/**`, `src/Salon.Mock/**` and `tests/Salon.UI.Tests/**`, and `SAL-PL-81g`, `SAL-PL-81h` and `SAL-PL-81j` list `tests/Salon.UI.Tests/**`, which cover other files listed here; none of those four steps is about a Specialist's column. `SAL-PL-79d`, `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` also share paths with this step: `SAL-PL-79d` is to wait on `SAL-PL-82d`, and the other three wait on `SAL-PL-79d` through other steps, so none of the four runs beside this step once that wait is written.
- [x] [[b]] {after a; by SAL-TK-845} **Specialist body in tabs.** `SpecialistColumn.razor` draws the tabs Status, Work, Notes and Listeners with `Components/TabStrip.razor`, as `WorldColumn.razor` draws the Desk's, with the items the second table of "The author's choices" gives each. `WorldColumn.razor` keeps the chosen tab for each Specialist, as it keeps the Desk's, so that the choice is still there after another node was selected. A goal, a progress or a note longer than a few lines is shown with `Components/LongText.razor`. Why it will take a turn keeps up to five reasons in place; where there are more, a control that says how many more there are shows the rest, as the Desk's tasks under way do under "The right-hand column" of `docs/salon/styles/layout.md`. Spending shows what the Specialist spent of its cap, and the repository's line under it. The listeners are drawn in their tab as `SAL-PL-82a` left them, except that `SpecialistListeners.razor` changes as far as the tab's count and leaving the tab out need. The step keeps rules 16, 17 and 18 of `docs/salon/styles/visual.md`: no part is folded under a title alone. The scene `specialists` gains a long note and eight reasons for a turn. In the mock, the pill beside a Specialist's name follows an act such as Pause, as the banner does. "The right-hand column" of `layout.md` and the lines of `page.md` on what the column shows name the tabs. Tests copy `tests/Salon.UI.Tests/SpecialistTests.cs` and catch an item lost or in the wrong tab, a reason past the fifth that cannot be reached, an empty tab drawn, a chosen tab carried to another Specialist or left on a tab that is gone, and a chosen tab lost when another node is selected and the Specialist is selected again.
  - Files: `src/Salon.UI/World/SpecialistColumn.razor`, `src/Salon.UI/World/SpecialistPanel.razor`, `src/Salon.UI/World/SpecialistListeners.razor`, `src/Salon.UI/World/WorldColumn.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/Scenes.cs`, `src/Salon.Mock/MockWorld.Specialists.cs`, `tests/Salon.UI.Tests/SpecialistTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79a`, `SAL-PL-79c`, `SAL-PL-80b` and `SAL-PL-80c` change what `page.md` says of a changed gate, pairing and a task's change, and `SAL-PL-79c` names the pairing page in `layout.md`, while this step changes what both documents say of a Specialist's column. `SAL-PL-80b` changes how the sign of a changed file is drawn in `salon.css`, which a Specialist's column does not use. `SAL-PL-81c`, `SAL-PL-81d`, `SAL-PL-81e`, `SAL-PL-81g`, `SAL-PL-81h` and `SAL-PL-81j` change the conversation's rules in `salon.css`, the command bar section of `layout.md`, the conversation's lines in `page.md` and the scenes `actions` and `long-conversation`, while this step changes a Specialist's rules, sections and scenes. `SAL-PL-79a` lists `src/Salon.UI/**`, `src/Salon.Mock/**` and `tests/Salon.UI.Tests/**`, and `SAL-PL-81g`, `SAL-PL-81h` and `SAL-PL-81j` list `tests/Salon.UI.Tests/**`, which cover other files listed here; none of those four steps is about a Specialist's column. `SAL-PL-79d`, `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` also share paths with this step: `SAL-PL-79d` waits on `SAL-PL-82d`, and the other three wait on `SAL-PL-79d` through other steps, so none of the four runs beside this step.
- [x] [[c]] {after b; by SAL-TK-848} **Listener forms on request.** `src/Salon.UI/World/SpecialistListeners.razor` keeps every listener control and opens no form until a button asks for the form, as the entry on the listener controls under "Decided" and the paragraph "Listeners" of "The author's choices" say. Each rule reads at a glance as its name, what it hears and its origin, with the muted line under them. Add and Edit open the form that sets a listener, Preview opens the form that previews a rescan with its result, and Remove and Promote are buttons. The step keeps "The right-hand column" of `docs/salon/styles/layout.md` and rules 13, 14 and 17 of `docs/salon/styles/visual.md`. Each field of a form is a label above its control, and one form is open at a time, so opening a form closes the other. The one primary button of the view is the main act of the toolbar above, so Add, Edit, Remove, Promote, Preview and Set are not primary buttons. The list of rules is never folded, and each button that opens a form is named for what the form does. `src/Salon.Mock/OperatedSpecialists.cs` gives one Specialist of the scene `specialist-operations` a local listener, so that the scene shows Promote. `docs/salon/manual/page.md` says what the tab offers. Tests copy the listener tests of `tests/Salon.UI.Tests/SpecialistOperationsTests.cs` as `SAL-PL-82a` leaves them, and catch a form drawn before it is asked for, an Edit that opens another listener's values, a refused Set that loses what was typed and a listener that cannot be removed.
  - Files: `src/Salon.UI/World/SpecialistListeners.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/OperatedSpecialists.cs`, `tests/Salon.UI.Tests/SpecialistOperationsTests.cs`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79a`, `SAL-PL-79c`, `SAL-PL-80b` and `SAL-PL-80c` change what `page.md` says of a changed gate, pairing and a task's change, while this step changes what `page.md` says of a Specialist's listeners. `SAL-PL-80b` changes how the sign of a changed file is drawn in `salon.css`, which a Specialist's column does not use. `SAL-PL-81c`, `SAL-PL-81d`, `SAL-PL-81e`, `SAL-PL-81g` and `SAL-PL-81h` change the conversation's rules in `salon.css` and the conversation's lines in `page.md`, while this step changes a listener's rules and lines. `SAL-PL-79a` lists `src/Salon.UI/**`, `src/Salon.Mock/**` and `tests/Salon.UI.Tests/**`, and `SAL-PL-81g`, `SAL-PL-81h` and `SAL-PL-81j` list `tests/Salon.UI.Tests/**`, which cover other files listed here; none of those four steps is about a Specialist's column. `SAL-PL-79d`, `SAL-PL-79g`, `SAL-PL-79j` and `SAL-PL-79m` also share paths with this step: `SAL-PL-79d` is to wait on `SAL-PL-82d`, and the other three wait on `SAL-PL-79d` through other steps, so none of the four runs beside this step once that wait is written.
- [x] [[d]] {after c; gate} **The redesigned Specialist column lands.** The toolbar, the tabs and the listener controls of a Specialist's column land. The person looks at the scenes `specialists`, `specialist-states`, `specialist-operations`, `specialist-asks` and `specialist-failed` at 390 and 1280 pixels wide.
  - Read: account of SAL-PL-82a
  - Read: account of SAL-PL-82b
  - Read: account of SAL-PL-82c
