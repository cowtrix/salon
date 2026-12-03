---
task: 20261203-1821-reviewed
address: SAL-TK-117
workflow: reviewed
steps: SAL-PL-10a
stopped: reviewed
started: 2026-12-03T07:21:27Z
ended: 2026-12-03T07:24:47Z
branch: sal/tk-117
base: 137ff0edf4bacc659b0ad5a5570c34d9a8ef43f2
tokens: 84227
budget: 0
---

# Task 20261203-1821-reviewed

## Task

> Wanted: a check in `docs/salon/salon.json` may give `"ignores"`, a list of path patterns. A value that is not a list of non-empty strings is refused, with the right form said in the message. It is kept when `salon.json` is written back. This step only reads, holds and writes the value; a later step (b of docs/salon/plans/SAL-PL-10-checks-carried-over.md) uses it to carry a passed check over to a commit whose changed paths all match it, matched with `Globs` in `Salon.Core`.
>
> Where: `src/Salon.Core/SalonJson.cs`. `CheckForms` reads a check given as an object. It allows only `run`, `reads`, `claims` and `landing`, and its refusal message lists the allowed keys, so both need `ignores`. `Serialize` writes the object form back only for checks named in `CheckReaders`, `CheckClaims` or `LandingOnly`, and returns early when those and `Weights` are all empty: a check whose only extra is `ignores` must survive both. `src/Salon.Core/SalonConfig.cs` holds the per-check maps beside `Checks` (marked `JsonIgnore`); follow that pattern. Search for other places that describe or enumerate the keys a check takes and keep them true.
>
> Do not edit `docs/salon/salon.json` itself: it is protected, and giving salon's own checks `ignores` is a later step of the user's.
>
> Done when: tests in `Salon.Core.Tests` show that a list is read; that a non-list, a non-string item and an empty string are each refused with the right form; that a check given only `run` and `ignores`, and one with the other keys too, keep it through writing back and reading again; and that a check without it is unchanged. Build and tests pass.
>
> The step's line, as the user approved it: A check in `salon.json` may give `"ignores"`, a list of path patterns; one that is not a list of non-empty strings is refused, with the right form. It is kept when `salon.json` is written back. Tests in `Salon.Core.Tests`.
>
> This is step SAL-PL-10a of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A check in `salon.json` can now give `"ignores"`; the build and the selected tests pass, and step a is ticked. I'm finishing with my closing report.  A check in `salon.json` may now give `"ignores"`, a list of path patterns. This step only reads, holds and writes the value; nothing acts on it until step b.  **Changes** - `src/Salon.Core/SalonConfig.cs`: new `CheckIgnores` map, check name to patterns, marked `JsonIgnore` like the other per-check maps. - `src/Salon.Core/SalonJson.cs`:   - `ignores` is an allowed key and is named in the refusal of a malformed check object.   - A bad value is refused with the check's name and the right form, `["docs/**", "*.md"]`.   - `Serialize` writes it back, including where it is the check's only extra. - `tests/Salon.Core.Tests/CheckIgnoresTests.cs`: new tests for reading, refusal, writing back and reading again, and a check without `ignores`.  **Choices to check** - `"ignores": null` is refused because it is not a list, although `null` for `claims` or `landing` counts as left out. - A pattern of only spaces is refused as empty. - An empty list `[]` is accepted and kept.  **Verification:** `build` passed. The run selecting `CheckIgnoresTests`, `CheckFormTests`, `ClaimsConfigTests`, `RightsConfigTests`, `PlanTests` and `ArchitectureTests` passed with no failures. I did not run the whole first tier; salon's check step does that.  **Left undone:** `docs/salon/design.md` (around line 693) shows a check's object form as `{ "run", "reads" }`. It already omits `claims` and `landing`, and it is outside where this step may write, so I did not change it. `docs/salon/salon.json` is untouched. | 57897 | 20e9307e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, no change needed: `ReadIgnores` (src/Salon.Core/SalonJson.cs) also refuses a pattern that is only whitespace, which is stricter than 'non-empty'. That is reasonable for path patterns, and the message says so with 'none of them empty'. - I found no other place that lists every key a check takes. design.md:693 and CLAUDE.md:202 each describe only the key they were written for, and the docs for salon's own checks are a later step of the plan. So there was nothing else to update. | 26330 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,300 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `tests/Salon.Core.Tests/CheckIgnoresTests.cs`
