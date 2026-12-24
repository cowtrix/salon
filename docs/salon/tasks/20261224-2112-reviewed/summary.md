---
task: 20261224-2112-reviewed
address: SAL-TK-816
workflow: reviewed
steps: SAL-PL-77d
stopped: reviewed
started: 2026-12-24T10:12:02Z
ended: 2026-12-24T10:18:50Z
branch: sal/tk-816
base: 7c16ac90542851bfae917b4997742de5db537410
tokens: 143769
by-model: claude-opus-5-6=49184, claude-sonnet-5-6=45401
budget: 0
---

# Task 20261224-2112-reviewed

## Task

> **What is wanted.** A check in `salon.json` that runs only at a plan's landing may carry `"advisory": <minutes>`. This step makes salon read the mark, refuse a wrong one and write it back. Nothing acts on it yet: a later step of the plan runs such a check with that limit and lets its failure hold nothing. Do not change how a landing runs its checks.
>
> Example: `"checks": { "process": { "run": "p", "landing": true, "advisory": 20 } }, "landing": ["process"]`.
>
> **Start here**
> - `src/Salon.Core/SalonConfig.cs`, `LandingOnly` and `Alone` (about lines 79 to 85): add `Advisory` beside them, check name to its limit in whole minutes, with `[JsonIgnore]` and an empty default as they have. `CheckClaims` just above is the example of a map by check name. The summary says what the number means: the check's own limit in minutes, and that its failure does not hold a landing.
> - `src/Salon.Core/SalonJson.cs`, five places that must all know the mark:
>   - `Parse` (about lines 163 to 177): the `out` values of `CheckForms` and the `config with { ... }` that takes them.
>   - `CheckForms` (about line 605): the allowed keys and the refusal's sentence that lists them, and the reading, beside `Marked(form, "landing", name)`.
>   - `ReadClaims` (about line 731) is the example of reading a whole number from JSON with a refusal for each wrong kind.
>   - `Serialize`, its early return (about line 775): a configuration that sets only `Advisory` must not take it, or the mark is lost.
>   - `Serialize`, the `objects` list (about line 819) and the writing of `landing` and `alone` (about line 844).
> - `tests/Salon.Core.Tests/PlanTests.cs`, `A_check_for_landings_only_is_run_by_no_task_and_must_be_named_by_landing` (about line 862): the test to copy.
>
> **Settled**
> - The value is a number of minutes, not true or false. Refuse zero, a negative number, a fraction, text, `true`, `null`, and a number too large for an `int`. For `null`, test `form.ContainsKey("advisory")` as `ignores` does: `form["advisory"]` alone cannot tell `null` from absent.
> - Refuse `advisory` on a check without `"landing": true`, also where `landing` is `false`. Each refusal names the check and says what is wrong, as the ones beside it do.
> - The plan sets no upper limit on the minutes. Add none.
> - A landing-only check is already refused as a check of a workflow step (`Preflight.Check`, `SalonConfig.cs` about line 411), left out of `OrdinaryChecks`, and refused where `landing` does not name it. Every advisory check is landing-only, so these hold already. Add neither code nor tests for them.
> - Agents may not write `docs/salon/salon.json`. Do not mark a check in it.
> - Later steps of the plan write the documents. If you see a passage that this step makes untrue, name it in your last message.
>
> **Why writing it back matters.** The server tells one reading of a configuration from the next by `SalonJson.Serialize` (the comment above `A_change_to_any_one_setting_of_a_configuration_raises_a_change` in `tests/Salon.Host.Tests/HeldFeedTests.cs`). A mark that is read and not written would change without the page being told.
>
> **Tests.** First tier, in `PlanTests.cs`, a row for each branch:
> - a check with the mark is read with its minutes;
> - each wrong value is refused, and the message names the check;
> - the mark on a check that is not landing-only is refused;
> - a configuration with the mark, written by `Serialize` and read again, has the same minutes, and its check is still landing-only with the same command.
>
> **Done when** the build has no warnings, the first tier passes, and a `salon.json` without the mark is read and written exactly as before.
>
> The step's line, as the user approved it: **Advisory mark of a landing check.** In `src/Salon.Core/SalonConfig.cs`, add `Advisory` (check name to minutes limit) beside `LandingOnly`. In `src/Salon.Core/SalonJson.cs`, read `"advisory": <minutes>` beside `landing` and `alone` (allowed key at line 625) and write it back (line 844). Refuse: an `advisory` that is not a positive whole number; an `advisory` on a check not given `"landing": true`. The refusal of a workflow step that names a landing-only check (a preflight error over `config.LandingOnly` at `src/Salon.Core/SalonConfig.cs:411`) and the leaving of landing-only checks out of `OrdinaryChecks` (line 92) already hold for every advisory check, because each is landing-only; this step adds neither. Tests copy the one at `tests/Salon.Core.Tests/PlanTests.cs` line 864: each refusal is a test, and a file with the mark reads and writes back unchanged.
>
> This is step SAL-PL-77d of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `salon.json` now accepts `"advisory": <minutes>` on a landing-only check. Nothing acts on it yet, and how a landing runs its checks is unchanged. The build passed, as did the first-tier tests of the classes I selected, including `PlanTests`; the workflow's `check` step runs the whole tier.  - **Reading:** the minutes are kept in `SalonConfig.Advisory`, by check name. - **Refusals:** zero, negative numbers, fractions, text, `true`, `null` and numbers too large for an `int` are refused. So is the mark on a check without `"landing": true`, including `"landing": false`. Each message names the check. - **Writing:** `Serialize` writes the mark back. A file without it takes the same path as before. - **Unrequested detail:** `20.0` is accepted as 20, as `claims` does with whole numbers. - **Tests:** they are in `PlanTests.cs` and cover the round trip and each refusal.  I changed only the three files the plan lists, and ticked `SAL-PL-77d`. I did not mark a check in `docs/salon/salon.json`, and I saw no documentation that this step makes untrue. | 45401 | 5fa69cd3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 98368 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,325 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 2, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 5, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `tests/Salon.Core.Tests/PlanTests.cs`
