---
task: 20261205-1512-reviewed
address: SAL-TK-232
workflow: reviewed
steps: SAL-PL-19e
stopped: reviewed
started: 2026-12-05T04:12:49Z
ended: 2026-12-05T04:52:15Z
branch: sal/tk-232
base: fea2fb316b4b95dbc299e484cbb749420e549df6
tokens: 675682
by-model: claude-opus-5-5=84291, claude-sonnet-5-5=507100
budget: 0
---

# Task 20261205-1512-reviewed

## Task

> Why: the person asked: "Web UX Performance: worth a pass. Make sure we are running an asynchronous display over a model, not waiting for things to happen". Today click handlers await the move, buttons are merely disabled until the answer, and nothing held outside the component says that a move was sent. The plan's choices: a sent move is shown as sent, never as done (the page does not guess an outcome salon may refuse); and a command's answer no longer waits for the feed to be read again, so the page may have the answer a moment before the change, which the sent state is to cover.
>
> Where the code is:
> - src/Salon.UI/Components: DecideCommands.razor, AllowMore.razor (uses ISpendingCommands), StartTask.razor, InterveneCommands.razor, ArchiveControl.razor, and PlanMoveState.cs (used by PlanCommands.razor; World/WorldColumn.razor keeps one per plan in _planMoves).
> - src/Salon.UI/World/ConversationView.razor: SendAsync, and AnswerAsync, which the widgets under World/Widgets (AskView, ChooseView, ProposalView) call.
> - src/Salon.Host/HostApp.cs registers the page's services (WorldSession is scoped there); src/Salon.Host/FreshCommands.cs now returns before the feed is read again. DeskFeed gives the conversations.
>
> The words on the page: "Sent", beside a move that salon has not yet answered.
>
> What is wanted is what the step's line says: one held model in src/Salon.UI of moves sent and not yet answered, keyed by what each move is on; each of the places above records a move there before awaiting, shows "Sent", refuses a second send, still does both after the person selects something else and returns, and shows salon's refusal when one comes (a command that throws should not leave a move sent for ever). A message sent in a conversation is listed at once as sent; when the conversation itself comes to hold it, it should not be listed twice. A move on one thing must not block or mark a move on another.
>
> The mock: the serve --mock scene quiet-task is to show the state, with a mock command in src/Salon.Mock (MockWorld implements the commands; scenes are in Scenes.cs) that answers late. The mock does no I/O and reads no clock (a test scans the assembly); it keeps its own time, as MockWorld.At and Advance do. Existing tests that use quiet-task may expect an answer at once; bring them in line.
>
> Done when: UI tests under tests/Salon.UI.Tests hold the command open and check each of the places named, including leaving and coming back, the refused second send and a refusal; the whole test suite passes.
>
> Another task of this plan is changing src/Salon.UI/Plane at the same time (the routing of links); stay out of it.
>
> The step's line, as the user approved it: **A sent move shows at once.** `src/Salon.UI` defines one held model of moves sent and not yet answered, keyed by what each move is on; `DecideCommands`, `InterveneCommands`, `AllowMore`, `StartTask`, `ArchiveControl`, `PlanMoveState` and the send and answer of `ConversationView` record a move there before awaiting, show "Sent" and refuse a second send, still do so after the person selects something else and returns, and show salon's refusal when one comes. A message sent in a conversation is listed at once as sent. UI tests hold the command open and check each. The `serve --mock` scene `quiet-task` shows the state, with a mock command in `src/Salon.Mock` that answers late.
>
> This is step SAL-PL-19e of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-19e and ticked it in the plan. In the last run of all UI tests, 3529 passed and 1 failed. I fixed that test, and the `WorldColumnTests` and new sent-move tests then passed (68 of 68).  **What changed** - **One held model:** `SentMoves` in `src/Salon.UI` keeps moves sent and not yet answered, keyed by what each is on. It is registered per page in `HostApp`. - **Where it is used:** decisions, interventions, allowances, task starts, archiving, plan moves, conversation messages, widget answers and the command bar's messages. Each shows "Sent", refuses a second send and shows salon's refusal. A command that throws counts as refused. - **After salon says yes:** where the page can tell how the thing stands (such as a task or widget), the move stays marked until that changes. This covers the moment between the answer and the feed catching up. - **Messages:** a sent message is listed at once, and dropped from the "Sent" listing once the conversation holds it. - **Mock:** `quiet-task` had nothing you could send a message to, so its working agent can now be sent one. The answer comes 8 seconds late.  **Tests** - New tests in `SentMoveUiTests.cs` and `PlanColumnTests.cs` hold commands open for each place the task names, covering leaving and coming back, refusals and second sends. - `The_full_width_page_of_a_task_with_no_agent_to_talk_to_has_no_conversation` now uses the `review-loop` scene, since `quiet-task` has a talkable agent. - One test in `ChatTests.cs` now lets go of the held answer between two answers to the same made-up widget.  **Limits** - On the New task control, every button for the same repository shows "Sent" while a start is waiting. - If salon refuses a message from the command bar after you have switched to another listener, the refusal shows but the typed text is not put back in the box.  **Not verified** - I didn't run the test projects outside `Salon.UI.Tests`, or the full UI set again after the last test fix; the check step runs the suite. - I didn't look at `quiet-task` in a browser, so the placement and styling of "Sent" haven't been seen. | 507100 | 977dc0c6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: in src/Salon.Mock/Scenes.cs (QuietTask), the comment says 'The agent at work may be sent a message', but when the scene opens the implement step has already passed. The comment should say 'the author' or 'implement' rather than 'the agent at work'. - Not blocking: tests/Salon.UI.Tests/BunitContext.cs makes a class named BunitContext, the same name as bUnit's own context. Every test class in the namespace then quietly gets SentMoves registered. The comment explains this, but a reader of a test file will not see that its base class is not bUnit's. | 168582 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,364 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `report` 1, `plan_step` 1
- review attempt 1: `build` 1, `look` 7

## Session compressions

- implement attempt 1: 2

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Not blocking: in src/Salon.Mock/Scenes.cs (QuietTask), the comment says 'The agent at work may be sent a message', but when the scene opens the implement step has already passed. The comment should say 'the author' or 'implement' rather than 'the agent at work'. - Not blocking: tests/Salon.UI.Tests/BunitContext.cs makes a class named BunitContext, the same name as bUnit's own context. Every test class in the namespace then quietly gets SentMoves registered. The comment explains this, but a reader of a test file will not see that its base class is not bUnit's."

## Files reported changed

- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AllowMore.razor`
- `src/Salon.UI/Components/ArchiveControl.razor`
- `src/Salon.UI/Components/DecideCommands.razor`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/Components/SentMark.razor`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/SendingComponent.cs`
- `src/Salon.UI/SentMoves.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.UI.Tests/BunitContext.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
