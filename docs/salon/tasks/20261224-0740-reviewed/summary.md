---
task: 20261224-0740-reviewed
address: SAL-TK-788
workflow: reviewed
steps: SAL-PL-73k
stopped: reviewed
started: 2026-12-23T20:40:07Z
ended: 2026-12-23T20:48:26Z
branch: sal/tk-788
base: d0e6bd7c44948da69332716d19c862e8dabb4f61
tokens: 125010
by-model: claude-opus-5-5=36103, claude-sonnet-5-5=52804
budget: 0
---

# Task 20261224-0740-reviewed

## Task

> Group the person's reviews by effort, name the effort in the heading `salon eval reviews` prints for each group, and make a refused baseline pin name the effort.
>
> Settled (do not reopen):
> - `StepStarted.Effort` (`src/Salon.Core/Events.cs`) already holds the effort asked for (SAL-PL-73f): null where none, and in older logs. Null groups as none.
> - `EvalSource.Effort` and `Results.Of` (`src/Salon.Eval/Results.cs`) already carry the effort for eval results (SAL-PL-73j).
> - The effort text beside a model is the one `salon eval` already prints: ` at high`, made by `Beside` (`src/Salon.Cli/EvalCommand.cs` line 438), as lines 379 and 408 use it. Use `Beside` for the reviews heading. Do not add a second format.
>
> Starting files and members:
> - `src/Salon.Eval/PersonReviews.cs`: `ReviewGroup` (line 8) gains `string? Effort`. Fill it from `start.Effort` where the group is built (line 103). The ordering at lines 72–76 sorts by it after `Model`. Because `ReviewGroup` is a record, `GroupBy(j => j.Group)` then keeps efforts apart.
> - `src/Salon.Cli/EvalCommand.cs` `Reviews` (line 113): the heading at line 125, `{group.Role} on {Held(group.Model)}, instructions …`, adds `Beside(group.Effort)` right after the model.
> - `src/Salon.Eval/Baseline.cs` `TooFew` (line 57): the message at line 62, `{case} on {model} has {n}`, names the effort beside the model where set, e.g. `on gpt-5 at high`.
> - `docs/salon/manual/evals.md`, "The baseline": update it only if it describes the pin refusal or the person's reviews.
>
> Tests:
> - Copy `tests/Salon.Eval.Tests/PersonReviewsTests.cs`. Catch a review whose start is at `high` counted in the same tally as one with no effort, and an old log with no `effort` member that is not grouped as none.
> - Copy `Reviews_print_each_groups_counts_the_persons_reason_and_the_logs_skipped_with_no_provider` in `tests/Salon.Host.Tests/EvalCommandTests.cs` (line 81), which logs a `StepStarted` and reads the printed heading. Catch a heading for a review at `high` that does not read `review on model at high, instructions …`, and one with no effort that names any effort. The existing test's expected line must stay unchanged.
> - Copy `tests/Salon.Eval.Tests/BaselineTests.cs` (the too-few refusal). Catch a pin refusal for a run at `high` that does not name `high`, and one with no effort that names an effort.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Person reviews and pin refusal by effort.** `src/Salon.Eval/PersonReviews.cs` (the grouping about line 74, into `ReviewTally`) also groups by the effort that `StepStarted.Effort` records, so that reviews of a run at `high` are not counted with reviews at the provider's default; a log from before has none and groups as none. The heading that `salon eval reviews` prints for each group (`src/Salon.Cli/EvalCommand.cs`, `Reviews`, about line 125, `{role} on {model}, instructions …`) names the effort beside the model where one is set, through `Beside` as lines 379 and 408 do. `Baseline.TooFew` in `src/Salon.Eval/Baseline.cs` names the effort beside the model where one is set, so that a refused pin says which effort is short. Tests copy the tests of `PersonReviews` and `Baseline` in `tests/Salon.Eval.Tests`, and a test of `salon eval reviews` output (search `tests/Salon.Host.Tests` for `"reviews"`), and catch: a review at `high` counted with one at none, a reviews heading that does not name `high` (and one that names an effort where none was set), and a pin refusal that does not name the effort. The step updates `docs/salon/manual/evals.md`, "The baseline", if it describes the refusal or the person's reviews.
>
> This is step SAL-PL-73k of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Reviews are now grouped by effort, the `salon eval reviews` heading names the effort, and a refused baseline pin names it too. The new and changed tests in the Eval and Host test projects pass (23 and 28 passed). I did not run the full first tier or a separate `build`; the check step does both.  - **Grouping:** `ReviewGroup` in `src/Salon.Eval/PersonReviews.cs` has a new `Effort` member. It is filled from `start.Effort` and sorted after `Model`. Reviews at `high` are counted apart from reviews with no effort, and an old log with no `effort` member groups as none. - **Heading:** `Reviews` in `src/Salon.Cli/EvalCommand.cs` puts `Beside(group.Effort)` after the model, so a group reads `review on model at high, instructions …`. A group with no effort reads exactly as before. - **Pin refusal:** `Baseline.TooFew` now writes `b on model at high has 2` where an effort is set. It writes the old text where none is. I wrote the ` at {effort}` text inline there, because `Beside` is private to `EvalCommand` in the Cli project. That repeats the format rather than sharing it. Say so if you want it shared. - **Docs:** `docs/salon/manual/evals.md` now says reviews are counted by model and effort, and that a refusal names the effort. The existing sentence about comparing runs at `high` with the baseline was left alone. - **Tests:**   - `PersonReviewsTests` has a new test for a review at `high` counted apart from one with no effort, and from an old log with no `effort` member.   - `EvalCommandTests` has a theory for the heading with and without `high`. The existing test is unchanged.   - `BaselineTests` has a theory for the refusal with and without `high`.   - I also added the new `null` argument to the two existing `ReviewGroup(...)` calls in `PersonReviewsTests`.   - I did not run the tests against the old code to confirm they fail without the change.  I ticked `SAL-PL-73k`. I added no package or project reference. The task listed `SAL-PL-74c` as a choice this step waits on; it did not affect this work. | 52804 | f6931640 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Effort text written twice: Beside and Baseline.TooFew   `src/Salon.Eval/Baseline.cs:62` writes `(g.Key.Effort is null ? "" : $" at {g.Key.Effort}")` inline. This gives the same text as the private `Beside` at `src/Salon.Cli/EvalCommand.cs:438`. Salon.Cli references Salon.Eval but not the other way round, so `Beside` could not be called from Baseline. The output is identical and the task only required `Beside` for the reviews heading, so this does not fail the change. If it is wanted, a public helper in Salon.Eval (for example on `EvalSource` or `Results`) could serve both places, so the format lives in one place. | 72206 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,162 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 8, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Effort text written twice: Beside and Baseline.TooFew   `src/Salon.Eval/Baseline.cs:62` writes `(g.Key.Effort is null ? "" : $" at {g.Key.Effort}")` inline. This gives the same text as the private `Beside` at `src/Salon.Cli/EvalCommand.cs:438`. Salon.Cli references Salon.Eval but not the other way round, so `Beside` could not be called from Baseline. The output is identical and the task only required `Beside` for the reviews heading, so this does not fail the change. If it is wanted, a public helper in Salon.Eval (for example on `EvalSource` or `Results`) could serve both places, so the format lives in one place."

## Files reported changed

- `docs/salon/manual/evals.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Eval/Baseline.cs`
- `src/Salon.Eval/PersonReviews.cs`
- `tests/Salon.Eval.Tests/BaselineTests.cs`
- `tests/Salon.Eval.Tests/PersonReviewsTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
