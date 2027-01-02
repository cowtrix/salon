---
task: 20270102-1230-light
address: SAL-TK-1321
workflow: light
stopped: gate
started: 2027-01-02T01:30:47Z
ended: 2027-01-02T01:53:12Z
branch: sal/tk-1321
base: 6cab5ee840416f817cfc7a1c1ca81c9c12edfecb
tokens: 39120
by-model: claude-haiku-5-5=49076, claude-sonnet-5-6=36666
budget: 0
---

# Task 20270102-1230-light

## Task

> Read the reset time in Claude Code's usage limit line where more words follow the time, so that salon resumes the stopped task after the reset.
>
> ## What is wrong
>
> Claude Code now adds words after the reset time. The whole line is:
>
> `You've hit your 5-hour limit · resets 3am (Australia/Sydney) · out of usage credits`
>
> In `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`, `LimitLine` recognises the line, but its `reset` group takes everything after "resets". `NextReset` then gives "3am (Australia/Sydney) · out of usage credits" to `ResetTime`, which is anchored at its end and does not match. The limit is recorded with no time, and `src/Salon.Engine/LimitResets.cs` resumes only a stop that has one. On 2027-01-02 five tasks stopped with this line between 02:40 and 02:48, and none was resumed after 3am.
>
> ## What is wanted
>
> - The reset time is read where more words follow it after a separator. The separators are the ones that `LimitLine` already takes before "resets".
> - The line is still recognised as a limit, and `AgentFinished.Result` keeps the whole line, the added words included.
> - Lines that are read today are read as before, with and without minutes or a zone.
> - A reset that cannot be read still gives a limit with no time. That includes a date, such as `resets Oct 9, 5am`, also with the added words after it: never take the "5am" as today's or tomorrow's.
> - Text that only mentions a limit is still no limit.
>
> Take care with `-`, which is one of the separators and also stands inside zone names such as `America/Port-au-Prince`. A zone in brackets must not be cut there.
>
> Change only how the line is read. `LimitResets` and the event are right as they are.
>
> ## Tests
>
> All in `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`:
>
> 1. A test with the real line above, word for word. Copy `A_reset_that_names_a_zone_gives_a_time_whether_or_not_the_zone_can_be_found`, with its custom zone of eleven hours as the machine's zone, because the tests run with invariant globalisation. With the clock at 2027-01-01 15:41 UTC, expect the reset at 2027-01-02 03:00 +11:00, and `Result` equal to the whole line.
> 2. A row in `A_limit_whose_reset_cannot_be_read_carries_no_time` for `You've hit your weekly limit · resets Oct 9, 5am · out of usage credits`.
>
> The summary at the top of the class says that no recording of a limit's ending was to be had. Correct it: the real line above is now known.
>
> ## Show that test 1 catches the fault
>
> Write test 1 first and run `ProviderLimitTests` before you change `ClaudeStream.cs`: test 1 must fail. Then make the change and run the class again: all must pass. Give both results in your account.
>
> ## Done when
>
> Both runs are reported as above, and the real line gives its time. Tasks that stopped before this change stay without a time, and nothing is to be done for them.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: The reset time is now read when words follow it after a separator, so the real line gives 2027-01-02 03:00 +11:00 with `Result` equal to the whole line.  **Test 1 before the change:** `ProviderLimitTests` ran with test 1 in place and `ClaudeStream.cs` unchanged. It failed as required: `Expected: 2027-01-02T03:00:00+11:00, Actual: null`. The other 14 passed.  **Test 1 after the change:** `ProviderLimitTests` passed, 15 of 15. The build passed. `ClaudeStreamTests` and `LimitResetsTests` were named in the selection but have no tests in the first tier, so that run covered only `ProviderLimitTests`.  **What changed** - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: the `ResetTime` pattern now ends with an optional `\s*[·∙•\|-]\s*.*` group rather than requiring the end of the text. The bracketed zone is matched whole before any separator, so a hyphen inside brackets is not cut. `LimitLine` is unchanged, so the line is still recognised and `Result` keeps the whole line. - `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`:   - The class summary now says the harness may add words after the reset time, and gives the real line.   - New test `A_reset_followed_by_words_after_a_separator_gives_a_time`, using the real line with the eleven-hour machine zone.   - A row `You've hit your weekly limit · resets Oct 9, 5am · out of usage credits` in `A_limit_whose_reset_cannot_be_read_carries_no_time`.  **Why nothing else is affected:** only reset parsing changed. Lines that parsed before still parse the same, and a date fails the anchored start of the pattern, so it still gives no time.  **Not covered:** no test for a bracketed zone with a hyphen, such as `America/Port-au-Prince`. The expected time depends on whether Windows finds the zone under invariant globalisation, so I did not add a row. This is checked by reading the pattern only.  **Not done:** tasks that stopped before this change stay without a time, as the brief said. | 2454 | 424c8603 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: pass | 36666 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `D590579F04DECAA1`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,127 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `test` 3, `build` 1, 1 refused
- confirm attempt 1: `read_file` 3, `search_files` 4, `test` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- refused: implement attempt 1: `test` refused once: "Give select. A call without names runs the whole suite, which the workflow's check runs after your step. Name the tests you added and those your change may have broken."

## Files reported changed

- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`
