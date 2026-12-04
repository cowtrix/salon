---
task: 20261204-2037-reviewed
address: SAL-TK-193
workflow: reviewed
steps: SAL-PL-14e
stopped: reviewed
started: 2026-12-04T09:37:40Z
ended: 2026-12-04T09:48:53Z
branch: sal/tk-193
base: aab98458198482321dc2f4c83ef5c243ba5987f2
tokens: 245715
by-model: claude-opus-5-5=43093, claude-sonnet-5-5=159529
budget: 0
---

# Task 20261204-2037-reviewed

## Task

> You are building step e of plan SAL-PL-14, `docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md`. Read it first, above all "What is there already" and "The words". The step's line, added with this brief, is what is to be built; the notes below help you build it and ask for nothing beyond it.
>
> Why: salon now refuses to approve a task's gate while a reply or withdrawal of a planning task's question is not in the plan's document. The page should say so instead of offering an Approve that will be refused.
>
> Already built (step c):
> - `src/Salon.Core/TaskState.cs`: `NotInPlan` gives the replies and withdrawals not in the plan, empty for a task that writes no plan. `Recorded` and the event salon appends when it writes one are what make a reply "in the plan".
> - `src/Salon.Engine/Driver.cs`: the gate's approval is refused while `NotInPlan` is not empty (read it, so that the page agrees with it, withdrawals included, and names each question once).
>
> Where to look:
> - `src/Salon.Core/TaskView.cs`: the view built from `TaskState` (see where `Questions = state.Threads` is set). Add what is carried there, from `NotInPlan`; do not work the rule out a second time.
> - `src/Salon.UI/Components/DecideCommands.razor`: Approve, Send back and Reject…. Show "Answers not in the plan" (those words) in place of Approve, with the question numbers as a tip (`data-tip` is how the component gives tips), and keep Send back and Reject… working. It is used by `src/Salon.UI/Components/TaskDetail.razor` and `src/Salon.UI/World/WorldColumn.razor`; both need to pass the questions.
> - `src/Salon.Mock/`: `Scenes.cs` lists the scenes of `serve --mock`; `MockTask.cs` makes a task's events (`Open` opens a gate, `Intervene` handles a send-back). Make a scene show a planning task (one that writes a plan) at its gate with such a reply. Existing tests may count or walk the scenes; keep them holding.
>
> Tests: in `tests/Salon.UI.Tests`, the gate with and without such a reply. If you can look at the page, check the scene both in the task's detail and in the world column. Done when the build is clean and all tests pass.
>
> The step's line, as the user approved it: **The page says why a gate waits.** `TaskView` carries which questions of a task that writes a plan have a reply not in the plan, using what SAL-PL-14c defines. `DecideCommands` then shows "Answers not in the plan" in place of Approve, with the question numbers as a tip, and keeps Send back and Reject…. A scene of `serve --mock` shows such a gate. Changes `src/Salon.Core/TaskView.cs`, `src/Salon.UI/Components/DecideCommands.razor`, `TaskDetail.razor` and `src/Salon.UI/World/WorldColumn.razor` as far as passing the questions needs, and `src/Salon.Mock/`. Tests in `Salon.UI.Tests` cover the gate with and without such a reply.
>
> This is step SAL-PL-14e of the plan in docs/salon/plans/SAL-PL-14-answered-choices-recorded-by-code.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task's gate now shows "Answers not in the plan" in place of Approve while a reply or withdrawal isn't in the plan it writes. The question numbers are in a tip, and Send back and Reject… still work. The build is clean, the test classes I ran by name pass, and I ticked step SAL-PL-14e. I didn't run the whole suite; salon's check step does that.  **Changes** - `TaskView.QuestionsNotInPlan` lists each question number once, taken from `TaskState.NotInPlan`, so withdrawals are included and the rule isn't worked out twice. - `DecideCommands` takes those numbers, and both `TaskDetail` and `WorldColumn` pass them. Where the page takes no commands, it also leaves out `salon decide … approve`. - A new mock scene, `answer-not-in-plan`, shows a planning task at its gate. One choice was answered with the other option and a second is still open, so the engine wouldn't send the task back yet. - I added tests for the gate with and without such a reply, and updated the two lists of scene names. No packages or project references were added.  **Checked on the page:** I looked at the scene in the task's detail (in the column and at full width) and on the gate itself in the world column. The tip reads "Question 6".  **Limits** - If salon failed to commit a reply it could have written itself, the page still hides Approve, although `salon decide … approve` would retry the commit and might succeed. - The mock host doesn't itself refuse an approval for this task; the page just doesn't offer one. - `CLAUDE.md` has a list of scene names that doesn't include the new one. It's outside what this task may write. | 159529 | 357da25d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. TaskView.QuestionsNotInPlan comes from TaskState.NotInPlan, the same list Driver.RequireRepliesInPlan refuses on, so withdrawals count and each question is named once (Distinct().Order()); the rule is not worked out a second time. - DecideCommands.razor shows 'Answers not in the plan' in place of Approve, with the tip 'Question N' or 'Questions N, M' in data-tip, both with page commands and in the terminal-commands fallback. Send back and Reject… still work. TaskDetail.razor and WorldColumn.razor both pass task.QuestionsNotInPlan. - The new mock scene 'answer-not-in-plan' shows a planning task at its gate with the other option taken on one choice and a second choice unanswered, so step c keeps the gate rather than sending the task back. On the page, with the task selected, the gate showed the note field, 'Answers not in the plan', Send back and Reject…, and no Approve. The tip was not seen on hover; a test checks its text. - Tests: component tests and a world-column test on the scene cover the gate with such a reply. The gate without one is covered by the existing tests that expect Approve. The tests that list the scene names were updated. Build and the step's tests passed. - Minor, not a reason to fail: the label is a plain span with data-tip, so a look hover by name cannot find it, only a CSS selector. In the scene the taken choice also shows 'No replies yet', which comes from the existing thread view, not this change. - The plan ticks step e, and the diff builds all of it. | 86186 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,964 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `look` 6, `plan_step` 1
- review attempt 1: `build` 1, `look` 4

## Files reported changed

- `src/Salon.Core/TaskView.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/DecideCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
