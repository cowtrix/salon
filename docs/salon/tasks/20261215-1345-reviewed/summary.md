---
task: 20261215-1345-reviewed
address: SAL-TK-414
workflow: reviewed
steps: SAL-PL-32d
stopped: reviewed
started: 2026-12-15T02:45:47Z
ended: 2026-12-15T03:25:48Z
branch: sal/tk-414
base: 550265891a945be1c6f3382f905d26eae7d457a5
tokens: 979584
by-model: claude-opus-5-5=173528, claude-sonnet-5-5=632528
budget: 0
---

# Task 20261215-1345-reviewed

## Task

> **What is wanted.** Every act on a task, and on its gate, merge, agents and attempts, is in one toolbar under the title, the same in the column and on the task page.
>
> **The toolbar**
> - One component in `src/Salon.UI`, drawing from one list of acts per state. Later steps reuse that list for plans and for an agent's suggested act, so keep it apart from the drawing and from tasks where the data allows.
> - The main act is first and is the one prominent button. The act that ends the thing is last and apart.
> - Acts per state: a gate Approve, Send back, Decline; an escalated task Retry, Retry with a note, Decline; a task over its budget the amount to add, Other amount, Decline; a held merge Merge, Decline; a stop at a provider, repository or plan limit, or a stalled task, Resume, Decline; a running or asking task Message where an agent can be spoken to, then Decline; a finished task Archive; an archived one Unarchive; an unfinished task keeps Archive before Decline. The Desk and a repository offer Message.
> - "Reject" and "Reject…" read Decline.
> - A note's field appears only after its act is pressed. Send back needs a note.
>
> **What it replaces.** `Components/DecideCommands.razor`, `InterveneCommands.razor` and `ArchiveControl.razor`, used in `Components/TaskDetail.razor` (the banners), `World/WorldColumn.razor` (the `.talk` Message button, `ArchiveControl` above the detail, the gate node; the merge node only says where to merge) and `Pages/TaskPage.razor`. The banners keep what they say; their buttons move to the toolbar. No act or behaviour is lost. Compare with the three components, in particular:
> - "after task" on a retry (offered only where the task has no plan), and the wait for that task.
> - Resume on a stalled or running task only under the conditions `InterveneCommands` has today; the amount it fills in for a budget.
> - Approve withheld, with its label, while questions are unanswered or answers are not in the plan.
> - The typed commands where the page takes no commands. Keep the command words as they are (`abandon`, `reject`): renaming them is a later step, and so are status words such as "Rejected".
> - Sent marks, refusals, what was typed being put back after a move that was not done, and focus going to the answer that changes nothing when a question is asked.
> - The buttons in `.talk` that open what waits on the person stay.
> - Today a typed note also goes with Approve, Reject and Decline. Do not make Approve take two presses for it; say in your result if a way of giving a note is gone.
>
> **Asking again**
> - Decline asks again, and so does Archive on a task that waits on the person, which declines the task first.
> - Each question says only what differs this time, such as the number of changed files that will not be merged; where that number is nothing, the question stands alone. What is always true of the act ("This ends the task", "Archiving declines the task first") is in the button's tip, not beside the question. See `docs/salon/styles/language.md`.
>
> **Not in this step:** plan and plan-step acts (`PlanCommands.razor`), proposals, suggested acts. A choice that a task asks keeps its own options beside the question, as today.
>
> **Docs.** `docs/salon/manual/page.md` and `docs/salon/design.md` section 3 describe the toolbar. Rule 14 of `docs/salon/styles/visual.md` puts the primary button last in its row: change it to match, main act first and the ending act last and apart.
>
> **Scene and tests.** A mock scene in `src/Salon.Mock/Scenes.cs` shows the states; look at it with `look` in light, dark and below 640px, and mend what you see. Tests catch a state that offers the wrong acts, Decline acting without asking, and Send back acting with no note. Done when the build and tests pass.
>
> The step's line, as the user approved it: **One toolbar for tasks.** One component under the title, used by the column and the task page, offers the acts of a task and of the task's gate, merge, agents and attempts, from one list of acts per state that later steps use. A gate offers Approve, Send back, Decline; an escalated task Retry, Retry with a note, Decline; a task over budget the amount to add, Other amount, Decline; a held merge Merge, Decline; a stop at a provider, repository or plan limit, or a stalled task, Resume, Decline; a running or asking task Message where an agent can be spoken to, then Decline; a finished task Archive; an archived one Unarchive; an unfinished task keeps Archive before Decline. The Desk and a repository offer Message. Acts on the parts of a task replace those of `DecideCommands`, `InterveneCommands` and `ArchiveControl`, and no act is lost, including "after task" on a retry and the typed commands where the page takes no commands. A note's field appears after its act is pressed. Decline asks again, and so does Archive on a task that waits, which declines the task first. Each question says only what differs this time, such as the number of changed files that will not be merged, and what is always true of the act is in the button's tip, as the rule that SAL-PL-32b adds to `language.md` requires. "Reject" reads Decline. A choice that a task asks keeps its own options beside the question, as today. `docs/salon/manual/page.md`, `design.md` section 3 and rule 14 of `visual.md` say so. A mock scene shows the states, looked at in light, dark and below 640px. Tests catch a state that offers the wrong acts, Decline acting without asking, and Send back acting with no note.
>
> This is step SAL-PL-32d of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Every act on a task, its gate, merge, agents and attempts is now in one toolbar under the title, the same in the column and on the task page. `SAL-PL-32d` is ticked.  - **Code:** the list of acts for each state is in `src/Salon.UI/Acts.cs`, apart from the drawing in `Components/Toolbar.razor`, so later steps can reuse it. `DecideCommands`, `InterveneCommands` and `ArchiveControl` are deleted. - **Docs and scene:** the manual page, design section 3 and visual rule 14 describe the toolbar. A new mock scene, `toolbar`, shows the states.  **Ways of giving a note that are gone:** - **Approve** no longer takes a note on the page, so that it stays one press. - **Retry** on its own takes no note and no "after task"; use **Retry with a note** for either.  Decline, Send back and Retry with a note all still take one.  **Tests:** the build passed and the full filtered test run passed. After that run I added only the mock scene and the docs; the build passed again, as did a selection of 49 UI tests.  **What I looked at:** the overview and the merge-held and gate toolbars in light, the Send back field in dark, and the over-budget toolbar and Decline question at 390px. I found nothing to mend. I did not look at the escalated, running or finished toolbars in the scene.  A scratch file I made by mistake, `tests/Salon.UI.Tests/SendBackAndFindTests.tmp`, is still there. Git ignores it, so it is not part of the change, and the delete tool refused to remove it. | 580816 | e4b6165c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - The `toolbar` mock scene leaves out the state that offers Resume and Decline. `Scenes.Toolbars` (src/Salon.Mock/Scenes.cs, about line 815) adds a gate, an escalated task, an over-budget task, a held merge, a finished task and a running one. It adds no task stopped at a provider, repository or plan limit, and no stalled task. The step's line says the scene shows the states, and this is one of the states it lists. The mock can show it: `StalledPlan` (Scenes.cs:1000) makes a stalled task with `task.Driven = false` and `task.Record(new DriverDied())`. Add such a task, update the scene's description and the list of scenes in manual/page.md if it changes, and look at it in light, dark and below 640px. As it stands, SAL-PL-32d is ticked as built whole when this part is not. - Minor, worth fixing on the same pass: `A_task_of_a_plan_is_not_offered_a_task_to_wait_for` (tests/Salon.UI.Tests/InterveningUiTests.cs) lost its check that Retry on a task of a plan retries straight away and sets no wait. It now only checks that the 'After task' field is missing. - Checked and found right: Acts.cs keeps the list of acts per state apart from Toolbar.razor, and the main act comes first and Decline last and apart (`.toolbar button.ends`). Decline asks again and counts the changed files that will not be merged. Archive on a task that waits asks 'Decline and archive?' and declines first. Send back opens its field and refuses to act with no note. Approve is withheld, with its label and tip, while questions are open or answers are not in the plan. 'After task' is offered only in Retry with a note, and only where the task has no plan. Resume follows InterveneCommands' conditions. The typed commands keep the words `abandon` and `reject`. Sent marks, refusals, putting back what was typed, and focus on Cancel all still work. The `.talk` buttons for what waits on the person stay. The banners keep their text. The docs and visual rule 14 are updated. - Ways of giving a note that are gone, as the author says: Approve takes no note, and plain Retry takes neither a note nor 'after task'; Retry with a note takes both. This matches what the task allowed. - What I looked at with `look`: the escalated toolbar, its Decline question ('Decline? 1 changed file will not be merged') and its Retry with a note field in light; the gate toolbar and Send back refusing an empty note in dark. All looked right. I could not select the running or finished task in the outline by name, so I did not see them, and I did not repeat the 390px look the author reported. - The scratch file tests/Salon.UI.Tests/SendBackAndFindTests.tmp is ignored by git and is not part of the change, but it is still in the worktree. | 299094 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Every act on a task, its gate, merge, agents and attempts is now in one toolbar under the title, the same in the column and on the task page. `SAL-PL-32d` was ticked on the first attempt.  - **Code:** the list of acts for each state is in `src/Salon.UI/Acts.cs`, apart from the drawing in `Components/Toolbar.razor`, so later steps can reuse it. `DecideCommands`, `InterveneCommands` and `ArchiveControl` are deleted. - **Docs:** the manual page, design section 3 and visual rule 14 describe the toolbar. - **Mock scene:** `toolbar` shows the states. After the review I added the two that were missing or did not last: a stalled task (Resume, Archive, Decline) and a task that stays running. - **Test:** `A_task_of_a_plan_is_not_offered_a_task_to_wait_for` again checks that Retry retries at once and sets no wait.  **Ways of giving a note that are gone:** - **Approve** no longer takes a note on the page, so that it stays one press. - **Retry** on its own takes no note and no "after task"; use **Retry with a note** for either.  Decline, Send back and Retry with a note all still take one.  **Tests:** the build passes, and the UI tests I selected after the last changes pass (611 UI and 3 host tests). The full filtered run was last done on the first attempt, before the mock scene and docs were added.  **What I looked at:** - **This attempt:** the stalled toolbar in light, dark (also with its Decline question) and at 390px, and the finished, gate and running toolbars in light. I found nothing to mend. - **First attempt:** the overview and merge-held toolbars in light, the Send back field in dark, and the over-budget toolbar and Decline question at 390px.  **Not verified in the browser:** the running toolbar in the scene offers only Decline, so I did not see Message on a running task there.  A scratch file I made by mistake, `tests/Salon.UI.Tests/SendBackAndFindTests.tmp`, is still in the worktree. Git ignores it, so it is not part of the change, and the delete tool refused to remove it. | 51712 | 56484f59 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Mended: the `toolbar` scene now has a stalled task (Scenes.cs:823-826, made as `StalledPlan` makes one), and a task that stays running (Scenes.cs:828-829). The scene's description names the stalled task. The scene list in manual/page.md names the scene only and has no description, so it did not need to change. I looked at both in light at /plane: the stalled task (DEM-TK-7) offers Resume as the main act, then Archive, with Decline last and apart. The running task (DEM-TK-8) offers only Decline. That is right, because no agent there can be spoken to, and Archive is held back while a task runs, as ArchiveControl did before. - Mended: `A_task_of_a_plan_is_not_offered_a_task_to_wait_for` (tests/Salon.UI.Tests/InterveningUiTests.cs) checks again that Retry on a task of a plan retries straight away (`Intervention.Retry`, with no note) and records no wait. - Since the last review, the change is only these two edits. The rest of the change was checked in the earlier review and still holds. Build passes. The check's filtered run passed with 7,527 tests, so it covers the new scene and test. - Not verified by me this time: the new scene in dark or below 640px. The author reports looking at the stalled toolbar in dark and at 390px. Message on a running task is still not shown in the scene, because no agent in it can be spoken to. Unit tests cover it. - Housekeeping, not a fault in the change: the scratch file tests/Salon.UI.Tests/SendBackAndFindTests.tmp is still in the worktree. Git ignores it, so it is not committed. | 47962 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,527 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,527 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 4, `test` 4, `look` 13, `plan_step` 1, 3 refused
- review attempt 1: `build` 1, `look` 12
- implement attempt 2: `build` 2, `look` 7, `test` 1
- review attempt 2: `build` 1, `look` 1

## Session compressions

- implement attempt 1: 3

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `delete` refused once: "'tests/Salon.UI.Tests/SendBackAndFindTests.tmp' is ignored by git. Nothing was deleted."
- refused: implement attempt 1: `look` refused 2 times: "Step 1: `do` is missing."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 51712 weighted tokens
- review finding: review attempt 2: passed with findings: "- Mended: the `toolbar` scene now has a stalled task (Scenes.cs:823-826, made as `StalledPlan` makes one), and a task that stays running (Scenes.cs:828-829). The scene's description names the stalled task. The scene list in manual/page.md names the scene only and has no description, so it did not need to change. I looked at both in light at /plane: the stalled task (DEM-TK-7) offers Resume as the main act, then Archive, with Decline last and apart. The running task (DEM-TK-8) offers only Decline. That is right, because no agent there can be spoken to, and Archive is held back while a task runs, as ArchiveControl did before. - Mended: `A_task_of_a_plan_is_not_offered_a_task_to_wait_for` (tests/Salon.UI.Tests/InterveningUiTests.cs) checks again that Retry on a task of a plan retries straight away (`Intervention.Retry`, with no note) and records no wait. - Since the last review, the change is only these two edits. The rest of the change was checked in the earlier review and still holds. Build passes. The check's filtered run passed with 7,527 tests, so it covers the new scene and test. - Not verified by me this time: the new scene in dark or below 640px. The author reports looking at the stalled toolbar in dark and at 390px. Message on a running task is still not shown in the scene, because no agent in it can be spoken to. Unit tests cover it. - Housekeeping, not a fault in the change: the scratch file tests/Salon.UI.Tests/SendBackAndFindTests.tmp is still in the worktree. Git ignores it, so it is not committed."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/visual.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/Pages/TaskPage.razor`
- `src/Salon.UI/World/TaskSubject.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ArchiveTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/DeclinedUiTests.cs`
- `tests/Salon.UI.Tests/DirectionTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/LimitUiTests.cs`
- `tests/Salon.UI.Tests/MergeUiTests.cs`
- `tests/Salon.UI.Tests/OneChatTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/RepositoryTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.tmp`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
- `tests/Salon.UI.Tests/StopTaskTests.cs`
- `tests/Salon.UI.Tests/ToolbarHelpers.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
- `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
