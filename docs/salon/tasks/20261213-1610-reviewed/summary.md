---
task: 20261213-1610-reviewed
address: SAL-TK-354
workflow: reviewed
steps: SAL-PL-29d
stopped: reviewed
started: 2026-12-13T05:10:17Z
ended: 2026-12-13T05:29:32Z
branch: sal/tk-354
base: 4aacdaaffdecd10fb467ec7edc824bdd211414af
tokens: 137686
by-model: claude-opus-5-5=45808, claude-sonnet-5-5=46070
budget: 0
---

# Task 20261213-1610-reviewed

## Task

> In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, `Failed` (about line 224) appends the end of the process's error stream to every failure's result, so a harmless warning ends up as part of what a step said.
>
> - A step that salon stopped at its time (`end.TimedOutAfter`) takes nothing from the error stream into the result.
> - So does a step whose provider gave a result of its own (`_result`), including an error result and a non-zero exit code with a result.
> - Where the process ended with no result and salon did not stop it, the end of the error stream stays in the failure, since nothing else says why. Name it there as the provider's error stream.
> - The provider's usage limit is still found when only the error stream says it (`Limit`, about line 151, reads `end.ErrorOutput`; keep that).
> - `docs/salon/design.md` section 5 says this.
> - Tests in `tests/Salon.Providers.ClaudeCode.Tests` must catch a warning kept in a stopped step's result. Cover the other cases above too. Change existing tests that expect the old text.
>
> Done when the build succeeds and the tests pass.
>
> The step's line, as the user approved it: **The error stream is no result.** In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, a step that salon stopped at its time, and a step whose provider gave a result of its own, take nothing from the error stream into the result. Where the process ended with no result and salon did not stop it, the end of the error stream stays in the failure, named as the provider's error stream. The provider's usage limit is still found when only the error stream says it. `docs/salon/design.md` section 5 says so. The tests in `tests/Salon.Providers.ClaudeCode.Tests` catch a warning kept in a stopped step's result.
>
> This is step SAL-PL-29d of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The provider's error stream no longer becomes part of what a step said, except where nothing else explains the failure. The build behind the test run succeeded and the selected Claude Code provider tests passed (68 of 68), including `ProviderTests` and the turn test that starts the stub process.  **What changed** - **Stopped steps:** a step salon stopped at its time now takes nothing from the error stream. - **Steps with a result:** the same holds when the provider gave its own result, including an error result or a non-zero exit code. - **No result:** where salon didn't stop the process, the failure still ends with the last 2,000 characters of the stream, under "The provider's error stream ended:". - **Usage limit:** it is still found when only the error stream says it; I didn't touch `Limit`. - **Docs:** `docs/salon/design.md` section 5 now says this. - **Tests:** a new theory in `StreamAndCommandTests.cs` checks that a warning is left out of stopped steps and steps with a result. I extended the existing no-result test to check that the stream is named and cut to its end. - **Plan:** I ticked SAL-PL-29d.  I didn't run the full suite or try it against a real Claude Code process. Salon's checks run after this step. | 46070 | 652d5c18 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found in the change. In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, a step stopped at its time, a non-zero exit with a result and an error result all take nothing from the error stream. Only the branch with no result appends the stream's last 2,000 characters, under "The provider's error stream ended:". `Limit` is unchanged and still reads `end.ErrorOutput`. - The tests do their job. `A_stopped_step_or_one_with_a_result_takes_nothing_from_the_error_stream` has rows for a stopped step with and without a result, a non-zero exit with a result, and an error result. From reading the old code, each row would have failed on it. The no-result test checks that the stream is named and cut to its end. The limit found only on the error stream was already covered by `ProviderLimitTests.The_line_on_the_error_output_is_read_too`. - `docs/salon/design.md` section 5 says what the code does. `SAL-PL-29d` is ticked and is built whole. Nothing was left out for lying outside where the author could write. - Not a fault of this change: in my run of all of `Salon.Providers.ClaudeCode.Tests`, 101 passed and 1 failed. The failure was the process-tier test `TurnProviderTests.A_turn_that_outlives_its_timeout_fails`. Its stub has 2 seconds to start and write a line, and the line had not arrived; the stopped step's result text was right. `TurnProviderTests` then passed whole, 9 of 9, on a second run. The likely cause is a busy machine, so the test may deserve the `flaky` mark. - Not verified: the behaviour against a real Claude Code process. | 91616 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,065 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1
- review attempt 1: `test` 3

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No fault found in the change. In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, a step stopped at its time, a non-zero exit with a result and an error result all take nothing from the error stream. Only the branch with no result appends the stream's last 2,000 characters, under "The provider's error stream ended:". `Limit` is unchanged and still reads `end.ErrorOutput`. - The tests do their job. `A_stopped_step_or_one_with_a_result_takes_nothing_from_the_error_stream` has rows for a stopped step with and without a result, a non-zero exit with a result, and an error result. From reading the old code, each row would have failed on it. The no-result test checks that the stream is named and cut to its end. The limit found only on the error stream was already covered by `ProviderLimitTests.The_line_on_the_error_output_is_read_too`. - `docs/salon/design.md` section 5 says what the code does. `SAL-PL-29d` is ticked and is built whole. Nothing was left out for lying outside where the author could write. - Not a fault of this change: in my run of all of `Salon.Providers.ClaudeCode.Tests`, 101 passed and 1 failed. The failure was the process-tier test `TurnProviderTests.A_turn_that_outlives_its_timeout_fails`. Its stub has 2 seconds to start and write a line, and the line had not arrived; the stopped step's result text was right. `TurnProviderTests` then passed whole, 9 of 9, on a second run. The likely cause is a busy machine, so the test may deserve the `flaky` mark. - Not verified: the behaviour against a real Claude Code process."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
