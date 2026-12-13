---
task: 20261214-0108-reviewed
address: SAL-TK-364
workflow: reviewed
stopped: escalated
started: 2026-12-13T14:09:18Z
ended: 2026-12-13T14:13:47Z
branch: sal/tk-364
base: 4b0722be1da2eab3c5acc139f4fc3f406ffb0cba
tokens: 0
by-model: none
budget: 0
---

# Task 20261214-0108-reviewed

## Task

> A planning task cannot be approved while a question or choice it asked is unanswered.
>
> The person, 2026-12-14: "we should probably block approval on plans without necessary choices made so we don't just automatically pick the recommended option".
>
> That day SAL-TK-360 and SAL-TK-361 were approved with five and three choices unanswered. Both plans went to `main` written on the option their planner recommended, and nothing said so at the gate. A task's questions close when it ends, so its gate is the last place to answer them.
>
> What is wanted:
>
> 1. **Approve is refused** at the gate of a task that writes a plan while any question or choice it asked is open, that is neither answered nor withdrawn. `RequireRepliesInPlan` in `src/Salon.Engine/Driver.cs` already refuses for an answer that is not in the plan, and this belongs beside it. The refusal names the open questions by number and gives the command that answers one. Send back and Reject stay open. Taking the recommended option is an answer like any other, but the person must give it.
> 2. **The page does not offer Approve** while one is open. `src/Salon.UI/Components/DecideCommands.razor` already replaces Approve with "Answers not in the plan", and says which in a tip. Do the same with a label as short, such as "2 choices to answer", which takes the person to the first of them if that is simple to do. The label holds only what differs this time; what is always true goes in the tip.
> 3. **An answer given at the gate leads on.** Check that once the last one is answered, an option the plan was written on is committed to the plan and Approve is offered, and that another option sends the work back to the planner, as `DueBack` does today. Mend it if it does not.
> 4. The concept for a question or a planning task, and `docs/salon/manual/commands.md`, should say this. You may not write under `docs/`: give the words in your last message. The reviewer should not fail the work for those documents.
>
> Leave alone the gates of a running plan: SAL-PL-30d and SAL-PL-30e do the same there. Leave alone the approval of a plan (`PlanLog.Approve`): the questions of a plan already merged can no longer be answered, so refusing there would strand it.
>
> Test from the first tier, on the simulated repository: approval refused with one open, allowed once answered or withdrawn, and what the page offers in each case. Look at the page with `look`, in a scene whose planning task is at its gate with choices open.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: Stopped while it ran, by cowtrix. | 0 |  |

## Tool calls

- implement attempt 1: `build` 1, `test` 1, 1 refused

## Escalations

- implement: Stopped while it ran, by cowtrix.

## What the human did

- declined the task: Replaced by a task that holds the planner's choices before the review, as the person asked.

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 26 were given."
- stopped: implement attempt 1: escalated: "Stopped while it ran, by cowtrix."
- waited: implement attempt 1: the escalation stood under a minute until it was acted on

## Files reported changed

- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/DecideCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskQuestions.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/RecordedReplyTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
- `tests/Salon.UI.Tests/TaskQuestionsUiTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
