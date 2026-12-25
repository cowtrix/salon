---
task: 20261225-2152-light
address: SAL-TK-895
workflow: light
stopped: gate
started: 2026-12-25T10:52:49Z
ended: 2026-12-25T11:01:03Z
branch: sal/tk-895
base: 4216394261f25848d35d85cc772212d3743a8bca
tokens: 58114
by-model: claude-haiku-5-5=95813, claude-sonnet-5-6=53323
budget: 0
---

# Task 20261225-2152-light

## Task

> On salon's page, a person presses Retry on a task that escalated. The toolbar then says "Retrying" and hides Retry and Decline until the task is seen to stand otherwise than when the retry was sent. Where the task stops again before its step runs, nothing the page compares has changed: same outcome, same step, same number of attempts. If the page did not draw the task while it was briefly under way, it goes on saying "Retrying" until it is reloaded. This was found by reading the code and is not yet reproduced.
>
> Start here:
> - `src/Salon.UI/SentMoves.cs`, `Standing(TaskView? task)`: the tuple that says how a task stands. Its last member sums the attempts itself: `task.Steps.Sum(s => s.Attempts.Count)`. `SentMoves.On` lets go of a done move when this value differs from what it was when the move was sent.
> - `src/Salon.Core/Desk.cs`, `Attempts(TaskView task)`: the same sum, and while an escalation waits, also `TaskView.RepeatedEscalations`, the escalations that came with no new attempt. This is the count to use.
> - `src/Salon.UI/Components/Toolbar.razor`: the first block draws "Retrying" from the held move, and `InterveneAsync` sends the move with `SentMoves.Standing`. It is there to read; it should need no change.
> - `src/Salon.Engine/Driver.cs`, the three `Escalated` records with `BeforeRun = true`: the stops before a step runs, one of them for a missing search key. To read only.
>
> What is wanted:
> 1. First write the test and see it fail for the reason above. Say in your account how it failed.
> 2. Then have `SentMoves.Standing(TaskView?)` count with `Desk.Attempts` in place of its own sum. Change nothing else in how a move is held.
>
> The test goes in `SentMoveComponentTests` in `tests/Salon.UI.Tests/SentMoveUiTests.cs`. Copy the way of `An_intervention_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal` for pressing Retry, and use the class's `Reads` helper to publish the task's next reading and draw it. Answer the press as done with `_commands.Pending!.SetResult(new CommandOutcome(true, ""))`. Build the views with `Samples.Build` from events, not by setting `RepeatedEscalations` by hand, so that the test covers the real count. `Samples.ToTheGate(taskId)[0]` is the event that starts a task. `Only_an_escalation_repeated_with_no_new_attempt_adds_to_the_number_a_task_is_told_by` in `tests/Salon.Core.Tests/DeskTests.cs` shows the events of such a repeat: `Retried` with `BeforeRun = true`, then `Escalated` with `BeforeRun = true`.
>
> Make it a theory with two cases:
> - the step had made an attempt that failed and escalated, and the retry is stopped before a new attempt;
> - the step was stopped before its first attempt, as for a missing search key, and the retry is stopped the same way.
>
> Each case holds that:
> - after the retry is answered as done, and while the feed still shows the old escalation, the toolbar says "Retrying" and offers no Retry;
> - once the feed shows the repeated escalation, with no reading in between where the task was under way, "Retrying" is gone and Retry and Decline are offered again.
>
> Done when both cases failed before the change and pass after it, and the other tests of `Salon.UI.Tests` pass unchanged.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: The page's "Retrying" fault is fixed in `SentMoves.Standing`, and the new test fails without the fix and passes with it.  **What I did**  1. **Test first.** I added a theory, `A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown`, to `SentMoveComponentTests` in `tests/Salon.UI.Tests/SentMoveUiTests.cs`. It has two cases:    - **`attempted: true`:** an implement attempt failed and escalated. The retry is stopped before a new attempt (`Retried` and `Escalated`, both `BeforeRun = true`).    - **`attempted: false`:** the step was stopped before its first attempt, as for a missing search key. The retry is stopped the same way.     The views are built with `Samples.Build` from events. The test checks that, after the retry is answered as done and before the repeat is shown, the toolbar says "Retrying" and offers no Retry. Once the repeat is shown, it checks that "Retrying" is gone and Retry and Decline are offered.     **How it failed before the change:** both cases failed at the final step. After the repeated escalation was drawn, `.toolbar .muted` still held "Retrying", so the held move was not let go of. The tool's message was "Collection was not empty", with one span still present. The first assertion, that "Retrying" shows after the answer, passed in both cases.  2. **The change.** In `src/Salon.UI/SentMoves.cs`, `Standing(TaskView?)` now uses `Desk.Attempts(task)` in place of `task.Steps.Sum(s => s.Attempts.Count)`. Nothing else in how a move is held changed.  **Results** - Both cases of the new theory pass after the change. - `build` passes. - The whole `Salon.UI.Tests` first tier passes: 4105 passed, 0 failed. This run did not include the process tier, which I did not need because `SentMoves` starts no process.  **Choices I made** - The test asserts on the toolbar's `.toolbar .muted` span rather than `.sent`. The "Retrying" text is drawn in that span once the move is done, and the `.sent` marker is shown only while a move waits. - The stop reason in the `attempted: false` case is "No search key is set.", which stands in for the Driver's longer message.  **Not verified** - I reproduced the fault only in bUnit with the samples' events, not against a live salon server. | 4791 | 03497006 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: - unverified: New test's failure before the fix was not rerun   This step may not edit files, so the two cases of `A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown` were not run against the old `Standing`. From the code, the author's account holds: in both cases the first and repeated views have the same attempt sum (1 and 1, or 0 and 0), and only `RepeatedEscalations` differs. | 53323 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `25E93DB08A4A5C33`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,003 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 7, `test` 4, `report` 2, `build` 1, 2 refused
- confirm attempt 1: `read_file` 3, `search_files` 4, `test` 1

## Friction

- refused: implement attempt 1: `report` refused once: "'A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown' is not a failed test of call 1 (test). Failed tests it lists include: Salon.UI.Tests.SentMoveComponentTests.A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown(attempted: False); Salon.UI.Tests.SentMoveComponentTests.A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown(attempted: True)."
- refused: implement attempt 1: `test` refused once: "'SentMoveComponentTests,SentMoveTests,Sen…' is not a test name. A name is 1 to 200 letters, digits, '.' and '_'."
- review finding: confirm attempt 1: passed with findings: "- unverified: New test's failure before the fix was not rerun   This step may not edit files, so the two cases of `A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown` were not run against the old `Standing`. From the code, the author's account holds: in both cases the first and repeated views have the same attempt sum (1 and 1, or 0 and 0), and only `RepeatedEscalations` differs."

## Files reported changed

- `src/Salon.UI/SentMoves.cs`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
