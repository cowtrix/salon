---
task: 20261215-1040-reviewed
address: SAL-TK-407
workflow: reviewed
steps: SAL-PL-31d
stopped: reviewed
started: 2026-12-14T23:40:05Z
ended: 2026-12-14T23:59:14Z
branch: sal/tk-407
base: 0ed05a096f15bf55438d49e5b172fd82098abdfd
tokens: 636690
by-model: claude-opus-5-5=163375, claude-sonnet-5-5=309940
budget: 0
---

# Task 20261215-1040-reviewed

## Task

> **Why.** Time a step spends waiting in the machine's queue counts against the step, and the limit the prompt states is not the limit that holds: `PromptBuilder` states `StepTimeoutMinutes`, while `Driver.StepTime` adds a flat `ResourceQueue.LongestWait` (30 minutes) for a step offered `build`, `test` or `look`. Waiting is not to be counted, with no cap of its own, and the flat extra goes.
>
> **What to do.**
>
> 1. `StepRequest` in `src/Salon.Providers.Abstractions/IAgentProvider.cs` gains a way to ask how long the step has waited in the queue so far, including a wait still under way. A request that sets none (the evals, for one) has waited no time.
> 2. `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs` sets one fixed deadline today (`deadline.CancelAfter(timeout)`). It moves the deadline on by the waited time. `src/Salon.Providers.Fake/FakeProvider.cs` honours the same, so that tests can show a step stopped or not stopped.
> 3. `src/Salon.Engine/StepTools.cs` counts the time during which at least one of the step's calls was waiting in the queue (`build`, `test` and `look`; see `WaitingPlaces.cs`). Overlapping waits count once. Time between a "still waits" answer and the agent's next call is the agent's own, though the place is kept in the line meanwhile. The time a command runs after its claim is granted is counted as today.
> 4. `src/Salon.Engine/Driver.cs`: `StepTime` no longer adds `LongestWait`, so a step has `StepTimeoutMinutes`, and the request is given the waited time of that step's tools. `ToolTimeout` keeps its `CallWait` allowance.
> 5. The "Time" section of the prompt in `src/Salon.Core/PromptBuilder.cs` says that waits in the queue are not counted. So does what the Desk is told in `src/Salon.Core/Texts/desk-conditions.md`, which has to pass the rules of `TextRulesTests`.
> 6. `docs/salon/concepts/SAL-CN-6-claim.md` and section 11 ("Sharing the machine") of `docs/salon/design.md` replace the extra half hour with this rule. SAL-PL-31c has just changed both, about when no time is given; keep that.
>
> **Watch for.** `tests/Salon.Engine.Tests/PromptAndScratchTests.cs` expects the added `LongestWait` today. The plan was written before SAL-PL-30 landed, so read the code as it is now.
>
> **Done when** tests catch a step stopped for time it spent waiting, and a step that gets extra time without having waited, and show that two overlapping waits count once. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **Waiting stops the step's clock.** `StepRequest` in `IAgentProvider.cs` gains a way to ask how long the step has waited in the queue. `ClaudeCodeProvider` moves its deadline on by that time, and the fake provider honours the same. `StepTools` counts the time during which a call waits, overlapping waits once. `Driver.StepTime` no longer adds `LongestWait`, so a step has `StepTimeoutMinutes`. The prompt's "Time" section in `PromptBuilder.cs` says that waits in the queue are not counted, and so does what the Desk is told in the template `src/Salon.Core/Texts/desk-conditions.md`, which has to pass the rules of `TextRulesTests`. SAL-CN-6 and section 11 of `docs/salon/design.md` replace the extra half hour with this rule. Tests catch a step stopped for time it spent waiting, and a step that gets extra time without having waited.
>
> This is step SAL-PL-31d of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Waits in the machine's queue no longer count against a step's time, and the work is built, tested and ticked. I'm writing up the result now.  **What changed (SAL-PL-31d)** - `StepRequest` has a new `Waited` property, which defaults to zero. - A new `StepDeadline` in `Salon.Providers.Abstractions` moves the deadline on by the waited time. The Claude Code and fake providers both use it. The fake ignored `Timeout` before and now honours it. - `StepTools.Waited` counts the time a call waits in the line, including a wait still under way. It doesn't count the time after a "still waits" answer, or the time a granted command runs. - A step now gets `StepTimeoutMinutes` only. `Driver.StepTime` and `ResourceQueue.LongestWait` are gone, and `ToolTimeout` keeps `CallWait`. - The prompt's "Time" section, `desk-conditions.md`, SAL-CN-6 and section 11 of the design state the new rule. The prompt says it only to steps offered `build`, `test` or `look`, since only those can wait.  **Overlapping waits:** `StepTools` already runs one call at a time, so two waits can't overlap inside it. I added no extra counter. A test sends two calls at once and checks the time is counted once.  **Checks:** the build passed, and so did the selected test classes, including the `ProviderTests` process tests with a new one for the moved deadline. I didn't run the whole suite or the rest of the process tier. | 148712 | f719544f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - To fix: `tests/Salon.Engine.Tests/ToolQueueTests.cs:509`, `A_step_is_not_stopped_for_time_its_call_waited_in_the_line`, can fail when the code is right. It gives the step a real 2 seconds. Everything outside the counted wait must fit in that: starting the fake, the changed-path and ignored-file reads before the claim, resuming after the grant, the runner and the reads afterwards. On a starved machine this takes longer than 2 seconds and the step is rightly stopped. The same file says so at line 14: "under the whole tier, work that takes seconds alone has taken minutes". AGENTS.md says "A test fails only where the code is wrong, on a busy machine too". The test also sleeps 2.5 seconds on a real clock in the first tier. AGENTS.md gives a test that "waits seconds on a real clock" the `process` tier. This test would run in every task's `test` check, so a flake would send unrelated work back. It is also the only first-tier test that catches a step stopped for time it waited, so moving it to the `process` tier alone would leave that uncovered in the checks. Make it independent of the machine's speed, for example by giving `StepDeadline` and the waited count in `StepTools` a required `TimeProvider` (no fallback, as the invariant says) and moving a test clock by hand. - To fix with it: `tests/Salon.Engine.Tests/ToolQueueTests.cs:542`, `Calls_that_wait_over_the_same_time_count_it_once`, has a smaller form of the same fault. `FakeQueue.Waiting` is released inside `ClaimAsync`, before `StepTools` calls `Waiting(true)`. The test then allows only 100 ms of slack (at least 900 ms counted out of a 1 second sleep). A thread held up for longer between those two points fails it with correct code. `A_steps_request_says_how_long_its_calls_waited_in_the_queue` in `PromptAndScratchTests.cs` has the same 100 ms slack (200 ms of 300 ms). A hand-moved clock settles these too. - No change needed: I read the rest of the change against the task and found it correct. `StepRequest.Waited` defaults to zero. `StepDeadline` asks again when the time seems to be up, and both providers use it. `StepTools` counts only the wait for the claim, not the time after a "still waits" answer or the command's run. Calls run one at a time, so overlapping waits count once. `Driver.StepTime` and `ResourceQueue.LongestWait` are gone, and `ToolTimeout` keeps `CallWait`. The prompt, `desk-conditions.md`, SAL-CN-6 and section 11 of the design state the rule and keep SAL-PL-31c's text. The tick of SAL-PL-31d matches what was built. - Verified: I ran `ToolQueueTests`, `PromptAndScratchTests`, `ProviderTests` (process tier), `TextRulesTests`, `DeskTests`, `PromptTests` and `TestTierTests` once, and all passed. The failures on a busy machine described above come from reading the tests; I did not reproduce one. I did not run the rest of the process tier. | 178592 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Waits in the machine's queue no longer count against a step's time (SAL-PL-31d). The build passes, the selected tests pass, and the step is ticked in the plan. The reviewer's two timing faults are fixed.  **What the work does** - **Request:** `StepRequest.Waits` carries how long the step has waited so far, including a wait under way, and the clock it is measured on. A request without it, such as an eval's, has waited no time and gets an ordinary deadline. - **Providers:** `StepDeadline` moves the deadline on by the waited time. The Claude Code and fake providers both use it, so the fake now honours `Timeout`. - **Counting:** `StepTools.Waited` counts the time a call waits in the line. It leaves out the time after a "still waits" answer and the time a granted command runs. Calls run one at a time, so overlapping waits count once. - **Step time:** a step gets `StepTimeoutMinutes` only. `Driver.StepTime` and `ResourceQueue.LongestWait` are gone, and `ToolTimeout` keeps `CallWait`. - **Texts and documents:** the prompt's "Time" section, `desk-conditions.md`, SAL-CN-6 and section 11 of the design state the rule. The prompt says it only to steps offered `build`, `test` or `look`, since only those can wait.  **Fixes since the review** - **Clock:** `StepTools` now requires a `TimeProvider`, with no fallback. `Driver` passes its own to both `StepTools` and the request. - **Tests:** a new `tests/Salon.Engine.Tests/HandTime.cs` is a clock the test moves by hand. The tests for a step stopped or not stopped, overlapping waits, time after "still waits", and the request's waited time now use it. None of them depends on how busy the machine is to get its figures right, and the 2.5-second sleep and 100 ms margins are gone.  **Checks** - The last full selection covered the queue, prompt, tool, provider, architecture, driver, eval and server test classes, including the `ProviderTests` process tests. - After it I simplified one test in `PromptAndScratchTests`. I re-ran `ToolQueueTests` and that test, and they passed. - I didn't run the whole suite or the rest of the process tier. | 161228 | a9b20ece |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Both findings of the last review are mended. `StepTools` takes a required `TimeProvider`, and `StepDeadline` measures on the clock that comes with the waits. The tests in `ToolQueueTests.cs` and `PromptAndScratchTests.cs` move a clock by hand (`tests/Salon.Engine.Tests/HandTime.cs`). The 2.5 second sleep and the 100 ms margins are gone. The figures asserted no longer depend on how busy the machine is; the 5 minute limits only end a hung test. - No change needed: I read the whole change against the task and found it correct. A request without `Waits` has an ordinary deadline. With `Waits`, `StepDeadline` asks again each time the step's time seems to be up, and both providers use it. `StepTools.Waited` counts only the wait for the claim. It leaves out the time after a "still waits" answer and the command's run. Calls run one at a time, so overlapping waits count once. `Driver.StepTime` and `ResourceQueue.LongestWait` are gone, and `ToolTimeout` keeps `CallWait`. - No change needed: the new tests cover what the task asked for. They catch a step stopped for time it waited, a step given extra time without having waited, overlapping waits counted twice, and time counted after a "still waits" answer. A process test shows the Claude Code provider moving its deadline on. - No change needed: the prompt, `desk-conditions.md`, SAL-CN-6 and section 11 of the design state the rule and keep the text of SAL-PL-31c. The prompt says it only to steps offered `build`, `test` or `look`, which are the only steps that can wait. The tick of SAL-PL-31d matches what was built. - Verified: I ran `ToolQueueTests`, `PromptAndScratchTests`, `ProviderTests` (with its process tests), `TextRulesTests` and `RegisteredThingsSourceTests` once, and all passed. I did not run the rest of the process tier, and did not try the tests on a busy machine. | 148158 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,442 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,442 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `build` 2, `test` 2, 1 refused
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `test` refused once: "At most 20 names can be selected; 22 were given."
- review finding: review attempt 2: passed with findings: "- Both findings of the last review are mended. `StepTools` takes a required `TimeProvider`, and `StepDeadline` measures on the clock that comes with the waits. The tests in `ToolQueueTests.cs` and `PromptAndScratchTests.cs` move a clock by hand (`tests/Salon.Engine.Tests/HandTime.cs`). The 2.5 second sleep and the 100 ms margins are gone. The figures asserted no longer depend on how busy the machine is; the 5 minute limits only end a hung test. - No change needed: I read the whole change against the task and found it correct. A request without `Waits` has an ordinary deadline. With `Waits`, `StepDeadline` asks again each time the step's time seems to be up, and both providers use it. `StepTools.Waited` counts only the wait for the claim. It leaves out the time after a "still waits" answer and the command's run. Calls run one at a time, so overlapping waits count once. `Driver.StepTime` and `ResourceQueue.LongestWait` are gone, and `ToolTimeout` keeps `CallWait`. - No change needed: the new tests cover what the task asked for. They catch a step stopped for time it waited, a step given extra time without having waited, overlapping waits counted twice, and time counted after a "still waits" answer. A process test shows the Claude Code provider moving its deadline on. - No change needed: the prompt, `desk-conditions.md`, SAL-CN-6 and section 11 of the design state the rule and keep the text of SAL-PL-31c. The prompt says it only to steps offered `build`, `test` or `look`, which are the only steps that can wait. The tick of SAL-PL-31d matches what was built. - Verified: I ran `ToolQueueTests`, `PromptAndScratchTests`, `ProviderTests` (with its process tests), `TextRulesTests` and `RegisteredThingsSourceTests` once, and all passed. I did not run the rest of the process tier, and did not try the tests on a busy machine."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/design.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/desk-conditions.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.Abstractions/StepDeadline.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Engine.Tests/DeskNoteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
- `tests/Salon.Engine.Tests/HandTime.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs`
