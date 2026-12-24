---
task: 20261225-0020-plan
address: SAL-TK-833
workflow: plan
stopped: gate
started: 2026-12-24T13:21:03Z
ended: 2026-12-24T13:50:08Z
branch: sal/tk-833
base: 86c8bd93a3c915da5447e63b3ad42e2e9c298fa5
tokens: 1309416
by-model: claude-opus-5-6=395393, claude-sonnet-5-6=518630
budget: 0
---

# Task 20261225-0020-plan

## Task

> **What is wanted.** A plan that redesigns what the right-hand column (the inspector) shows when a Specialist is selected. The user, 2026-12-25: "When specialists are selected, we don't follow the rule of state-change buttons living in the toolbar at the top. We also pack way too much into the inspector, the whole thing needs a revisit, putting into tabs, and a progressive disclosure pass."
>
> **Settled by that request**
> - The buttons that change a Specialist's state are in the toolbar under the title, as they are for a task, a plan, a Desk and a repository.
> - The body is in tabs.
> - Every part gets a progressive disclosure pass, as the style guide means it, and not only a move into tabs.
>
> **How it is now**
> - `src/Salon.UI/World/WorldColumn.razor` draws `Components/Toolbar.razor` where `tooled` holds. A Specialist gets no toolbar: it gets a loose Message button in `.talk`, its model, then under `case NodeKind.Specialist` the two parts below, one after the other with no tabs.
> - `src/Salon.UI/World/SpecialistPanel.razor`: the state banner, a failed turn with Retry, goal, progress, last turn, spending, plans, tasks, why it will take a turn, how many questions wait, and notes.
> - `src/Salon.UI/World/SpecialistOperations.razor`: the comparison of what is accepted here with what is committed, with Confirm and Decline or Activate; what was withdrawn; a list of "Moves" (Pause, Resume, Abort, Rescan, Archive), each with the reason it is unavailable written beside it; what runs; the listeners with Edit and Remove; a form to set a listener; promotion of local listeners; and a preview form. All of it is always open.
> - `src/Salon.UI/Acts.cs` says what each state offers for tasks and plans, apart from the drawing. It names no Specialist. `SpecialistControlState` in `src/Salon.Core/SpecialistActivation.cs` gives why each move is unavailable.
>
> **The rules to keep**
> - `docs/salon/styles/layout.md`, "The right-hand column", "A task's body" and "The toolbar". Two passages there need the plan's attention: "The toolbar" does not name a Specialist at all, and "The right-hand column" says of a Specialist only that "The person's moves on the Specialist are there too". The guide is therefore part of what allowed this, and a step must correct it.
> - `docs/salon/styles/visual.md`, rules 14 (one primary button, the ending act last and apart), 16 (a panel with several subjects is split into tabs), 17 (a closed control shows what it holds; what the reader needs in order to act is never closed) and 18. Rule 17 quotes the user on foldouts headed only by a title: do not answer this request by folding things away.
> - The Desk's column is the nearest precedent for the tabs: problems and what waits on the person first and in no tab, then tabs with their counts, and empty ones left out. A task's body is the other.
>
> **What the plan is to settle, with the user where the code and the guide do not answer it**
> 1. Which acts go in the toolbar, in which order and in which state: Message, Activate, Confirm, Decline, Pause, Resume, Abort, Rescan, Archive. For each, whether an act that cannot be made now is left out or shown disabled, and where its reason is then read.
> 2. How Activate, Confirm and Decline stand to the comparison they decide. The engine accepts only the difference the person was shown. The guide decides a plan's change beside the change, and other acts in the toolbar, so say which rule applies here and why.
> 3. The tabs, their order and which one opens first. Every item listed above is given one place, or is dropped with a reason.
> 4. What always stands above the tabs: at least why it cannot run, a failed turn with its Retry, a definition that waits to be confirmed, and questions that wait.
> 5. The listeners: what is read at a glance, and how the forms to set, promote and preview open when they are wanted. Ask whether all of them are still worth having in the column.
> 6. Which scenes the authors and reviewers look at. In `src/Salon.Mock/Scenes.cs` there are `specialists`, `specialist-states`, `specialist-operations`, `specialist-asks` and `specialist-failed`.
>
> **Order with other plans.** SAL-PL-81 (approved; the command bar's conversation) and SAL-PL-79 (approved; a paired phone) may also write `src/Salon.UI/**` and `docs/salon/styles/`. Read their steps' Files. Where a step of this plan would change the same file, such as `salon.css`, `layout.md` or `page.md`, order it with a wait (`after`) on the gate that carries the other plan's step, and not with a `human` step. Also say how the limits SAL-PL-79d sets on a paired phone apply to acts that move into the toolbar.
>
> **Shape of the plan.** Territory must cover `docs/salon/styles/layout.md` and `docs/salon/manual/page.md` as well as the code and tests. A step that changes what the page does changes the manual and the guide in the same step. What a Specialist may do, and what the engine refuses, does not change.
>
> **Done when** the plan passes its check, each item the column shows today has a named place or a reason to go, the six points above are settled, and each step can be built and looked at by itself.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I wrote the plan in `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`, except for one point that needs your answer: **which listener controls stay in the column (choice 105).** I recommend keeping them all, each opening only when you press its button, because I found no other way for you to make those changes yourself.  **What the plan settles:** - **Toolbar:** Activate, Confirm, Decline, Retry, Resume, Message, Pause, Abort, Rescan and Archive, with Archive last and apart. Acts that don't apply are left out. The exceptions are Resume while the repository is paused, and Archive while work is running, which is shown disabled. - **Comparison:** what you are asked to confirm or activate stays open above the tabs, so it is on view when you press the button. - **Tabs:** Status, Work, Notes and Listeners. Empty ones are left out, except Status. - **Paired phone:** it is offered only what SAL-PL-79d already allows. - **Steps:** there are three, and the last is the gate where you look at the result. They wait for SAL-PL-79e, so nothing here can start until that lands.  **Judgement calls you might want to change:** - I put **Retry** in the toolbar, as it is for a task. The task's wording could also be read as keeping it beside the failed turn. - A change you have **declined** stays above the tabs for as long as you can still confirm it.  **Not verified:** I couldn't run the plan check or look at the page; everything about current behaviour comes from reading the code. | 271333 | f5cad712 |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I finished the plan in `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`, with your answer to choice 105 recorded: all listener controls stay, and each form opens only when you press its button. I changed no code, and nothing is left open for you to decide.  **What the plan settles** - **Toolbar:** Activate or Confirm, Decline, Retry, Resume, Message, Pause, Abort, Rescan, then Archive last and apart. Acts that don't apply are left out, with two exceptions. Resume is withheld, with the reason, while the repository is paused. Archive is shown disabled while work is running. - **Above the tabs:** why it can't run, a failed turn, any change waiting for you to confirm or activate, and waiting questions. - **Tabs:** Status (opens first), Work, Notes and Listeners. Empty tabs are left out, except Status. - **Paired phone:** it is offered only what SAL-PL-79d already allows.  **Steps** \| Step \| What it does \| \| --- \| --- \| \| SAL-PL-82a \| Moves the acts into the toolbar. \| \| SAL-PL-82b \| Splits the body into tabs and shows long content only as far as asked. \| \| SAL-PL-82c \| Opens the listener forms only on request. \| \| SAL-PL-82d \| The gate where you look at the result. \|  Nothing can start until SAL-PL-79e lands.  **Changed since my last draft** - **A fault I fixed:** the listener work was inside the final gate step, and salon never starts a gate step as a task, so it would not have been built. It is now its own step, SAL-PL-82c. - **Scene:** SAL-PL-82c also adds a local listener to one test scene, so that the Promote button is there to look at. - **Title:** it is now "The Specialist's column: a toolbar, tabs and progressive disclosure", shown in lists as "Specialist column redesign".  **Judgement calls you might want to change** - **Retry** is in the toolbar, as it is for a task. The task's wording could also be read as keeping it beside the failed turn. - **Confirm, Decline and Activate** are in the toolbar rather than beside the comparison, which stays open above the tabs. - **A change you have declined** stays above the tabs for as long as you can still confirm it.  **Not verified:** I couldn't run the plan check or look at the page, so everything about current behaviour comes from reading the code and documents. | 111397 | c241a5e4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-82a gives two different toolbar orders   The author's choices put Activate/Confirm, Decline and Retry before Resume, and make the first of Activate, a waiting Confirm, Retry, Resume and Message the main act. Step SAL-PL-82a also says to take pauses "as `AddPauses` does". `AddPauses` in `src/Salon.UI/Acts.cs` clears `Main` on every act and inserts Resume first as the one main act when the thing is held by its own pause. For a paused Specialist with a waiting Confirm or an offered Retry the two instructions give a different first act and a different main act.      The written order also breaks rules the step says it keeps: `layout.md`, "The toolbar" ("The main act is first") and `visual.md` rule 14 ("the main act, first in its row"). After a Decline, Confirm still stands first but is not main, while Retry, Resume or Message further along is. A Resume withheld by the repository likewise stands before a main Message.      Mend: state one order in which the main act always comes first, say where Resume stands when a difference waits, and drop or limit the reference to `AddPauses`. Also point the step at the paragraph "The toolbar" for the order and the main act: the first table, which the step cites for them, holds only the offered and unavailable states. - to fix: Decline would be drawn as the act that ends   The plan makes Archive the act that ends the Specialist, last and apart, and puts Decline second. In `src/Salon.UI/Acts.cs`, `Act.Ends` is `Kind == ActKind.Decline`, and `Toolbar.razor` draws such an act as the ending one, apart and in the danger style. If SAL-PL-82a reuses the Decline kind, the Specialist's Decline sits in the middle of the row looking like the ending act, and Archive does not get that look. The step does not mention this. Mend: have SAL-PL-82a say that `Ends` covers a Specialist's Archive and not its Decline of a difference. - to fix: Shared files with SAL-PL-79g, 79j, 79m are not ordered   The task says that where a step changes the same file as a SAL-PL-79 step (it names `salon.css`, `layout.md` and `page.md`), the step is ordered with a wait on the gate that carries the other step. SAL-PL-82a, SAL-PL-82b and SAL-PL-82c share those files with SAL-PL-79g, SAL-PL-79j and SAL-PL-79m, which the gate SAL-PL-79n carries. The plan waits only on SAL-PL-79e and uses `Same file:` items for the rest, saying they "are not waited on". The plan check accepts `Same file:`, but the task asked for the wait, and the departure is neither put to the person nor listed under "Open". Mend: add the wait on SAL-PL-79n, or ask the person whether the plan may go ahead of it, since SAL-PL-79n also waits on a step a person does. - to fix: SAL-PL-82b hides two of five reasons against rule 17   SAL-PL-82b shows the first three reasons for a turn and puts the rest behind a control, and gives the scene `specialists` five reasons, so the scene shows a control that hides two short rows. The step says it keeps rule 17 of `visual.md`, which calls a foldout the wrong tool where "The content is about five lines or rows or fewer". The Desk's Status in `layout.md` keeps five in place and folds only the rest. Mend: keep five in place, fold only beyond that, and give the scene enough reasons to show the control. - to fix: SAL-PL-82c names no style rule it was checked against   SAL-PL-82c draws a list with Add, Edit, Remove, Promote and Preview and two forms in the Listeners tab, but names no rule of `layout.md` or `visual.md` for that place. SAL-PL-82a and SAL-PL-82b each do. Rules that bear on it are `visual.md` 13 (fields), 14 (one primary button in a view: the toolbar above already has one, so Set and Preview must not be a second) and 17, and "The right-hand column" of `layout.md`. Mend: name the rules the step keeps and say how the form's Set button stands to rule 14. - to fix: The comparison has no showing rule for a paired phone   "The author's choices" shows the comparison "whenever any of the three is offered" (Activate, Confirm, Decline). The paragraph "A paired phone" says none of the three is offered there, yet "the comparison is there to read without them". Built to the first sentence, a phone shows no comparison. Mend: tie the comparison to there being a difference, not to an act being offered. - to fix: One sentence of today's column has no place   `src/Salon.UI/World/SpecialistOperations.razor` draws "A permission withdrawn and committed again waits for you." beside the comparison. The plan's place table lists the two other sentences it drops, with a reason, but gives this one neither a place nor a reason, and the task wants one for each item. It tells the person why a permission they once accepted is waiting again. Mend: add it to the table, kept with the comparison or dropped with the reason. | 382644 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan is written in `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`, with the six review points mended and your answer to choice 105 recorded. I changed no code, and no question is left open.  **One thing to weigh before you approve:** nothing in this plan can start until SAL-PL-79n lands, and that waits on your trial on a phone (SAL-PL-79f). The task asked for this order, because both plans change the same page files. Moving the wait back to SAL-PL-79e would start it sooner, with a risk of the two plans merging over each other.  **What the plan settles** - **Toolbar:** the order is Activate (or Confirm and Decline), Retry, Resume, Message, Pause, Abort, Rescan, then Archive, last and apart.     - The main act is always first. A change you have declined loses that place, and its Confirm moves after Message.     - Archive is the only act drawn as the ending one.     - Acts that don't apply are left out, except two. Resume is withheld, with the reason, while the repository is paused. Archive is shown disabled while work is running. - **Above the tabs:** what the last act said, the model, why it can't run, a failed turn, any difference between what you accepted and what is committed, and waiting questions. - **Tabs:** Status (opens first), Work, Notes and Listeners. Empty tabs are left out, except Status. - **Listeners:** all the controls stay, and each form opens only when you press its button. - **Paired phone:** it is offered only what SAL-PL-79d already allows, and can still read that difference.  **Steps**  \| Step \| What it does \| \| --- \| --- \| \| SAL-PL-82a \| Moves the acts into the toolbar. \| \| SAL-PL-82b \| Splits the body into tabs; up to five reasons for a turn show before the rest are folded. \| \| SAL-PL-82c \| Opens the listener forms only on request, and adds a local listener to a test scene so Promote can be seen. \| \| SAL-PL-82d \| The gate where you look at the result. \|  **Changed since the review** - **Toolbar order:** there is now one order, with the main act first. - **Ending act:** Decline is now a plain button and Archive is the ending one. - **Wait:** the order with SAL-PL-79 is now a wait on SAL-PL-79n, not a note that the steps don't clash. - **Listener step:** it now names the style rules it follows. Set and Preview are not main buttons. - **Missing sentence:** "A permission withdrawn and committed again waits for you." becomes a tip on the "Withdrawn already" heading.  **Judgement calls you might want to change** - **Retry** is in the toolbar, as it is for a task, rather than beside the failed turn. - **Confirm, Decline and Activate** are in the toolbar rather than beside the comparison, which stays open above the tabs. - **A change you have declined** stays above the tabs for as long as the difference lasts.  **Not verified:** I couldn't run the plan check or look at the page, so everything about current behaviour comes from reading the code and documents. | 135900 | 01d08e92 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Plan read against the code only   I compared the claims of SAL-PL-82 with the source, the style guides, the manual and the plans it waits on by reading. I built and ran nothing and looked at no scene, so how the column looks today at 390 and 1280 pixels is not confirmed. Of SAL-PL-78 and SAL-PL-80 I read the steps, not the work they will leave. | 408142 |  |

## Texts that judged

- review attempt 2: role `FEDD2CB87A00D9A5`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 29, `search_files` 27, `list_files` 4, `plan_note` 1, 2 refused
- plan attempt 2: `list_files` 3, `read_file` 12, `search_files` 16, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 17, `list_files` 3, `search_files` 14
- plan attempt 3: `list_files` 2, `read_file` 9, `search_files` 7, `plan_note` 1
- review attempt 2: `read_file` 21, `search_files` 11, `list_files` 3

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1
- review attempt 2: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: plan attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- unverified: Plan read against the code only   I compared the claims of SAL-PL-82 with the source, the style guides, the manual and the plans it waits on by reading. I built and ran nothing and looked at no scene, so how the column looks today at 390 and 1280 pixels is not confirmed. Of SAL-PL-78 and SAL-PL-80 I read the steps, not the work they will leave."

## Files reported changed

- `docs/salon/plans/SAL-PL-82-specialist-column-redesigned.md`
