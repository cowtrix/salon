---
task: 20261224-0153-reviewed
address: SAL-TK-778
workflow: reviewed
steps: SAL-PL-73j
stopped: reviewed
started: 2026-12-23T14:53:32Z
ended: 2026-12-23T15:06:15Z
branch: sal/tk-778
base: 12e436dbefdab386574eafc83ce7cd112bdad5d4
tokens: 145211
by-model: claude-opus-5-5=35344, claude-sonnet-5-5=74523
budget: 0
---

# Task 20261224-0153-reviewed

## Task

> Make each saved eval result record the effort it ran at. Results count as alike, for resume, for standing results and for the baseline comparison, only where the effort is the same too.
>
> Settled (do not reopen):
> - The effort already reaches the requests (SAL-PL-73c): `ProbeSettings.Effort` (`src/Salon.Eval/ProbeRunner.cs` line 15) for probes and reviews, and `TaskSettings.Efforts` (`src/Salon.Eval/TaskEvals.cs` line 20, level to effort) for task evals. `EvalCommand.cs` (`src/Salon.Cli`) fills both. Do not change how the effort reaches the requests.
> - Null means no effort, i.e. the provider's default. Results saved before this change have no `effort` member and must read as null.
> - Weight stays by model id: do not touch `Spending.Weighted` calls (e.g. `ProbeRunner.cs` line 241).
>
> Starting files and members:
> - `src/Salon.Eval/EvalResult.cs` `EvalSource` (line 40): add `public string? Effort { get; init; }` beside `Model` (line 54), with a doc comment. For task evals, write it in the same form as `TaskSettings.Model` (`TaskEvals.cs` line 45, `level=id, level=id` in name order): the levels that have an effort as `level=effort`, or null where none has. Fill it where each source is built: `ProbeRunner.cs` about line 136 (`Model = settings.Model`) and `TaskEvals.cs` about line 108.
> - `src/Salon.Eval/Results.cs`: `Alike` (line 10) also compares `Effort`. `Of` (line 46) groups by effort too, and so does the ordering in `Standing` where it helps.
> - `src/Salon.Eval/ProbeRunner.cs` line 91: a saved-result match on model and provider. Add effort.
> - `src/Salon.Eval/Comparison.cs` lines 73–76: group by `(Model, Provider, Effort)` and pick baseline results with the same three. `Comparison` (line 37) gains `Effort`, so the printed comparison can name it. Find where a comparison is printed (search `src/` for `Comparison.Of` or `PinnedRate`) and show the effort beside the model where set.
> - `src/Salon.Eval/Calibration.cs` line 35 and `src/Salon.Eval/PersonReviews.cs` line 74 also group by model and provider. Group by effort too, so a reckoning at `high` is not merged with one at the default.
> - `src/Salon.Cli/EvalCommand.cs` line 308: the first line, `run …: … on {model} ({provider.Name}).`, shows the effort beside the model where set (for probes, the choice's effort; for tasks, the joined form above).
>
> Tests: copy `tests/Salon.Eval.Tests/ProbeTests.cs` (and the comparison or results tests beside it: search `tests/Salon.Eval.Tests` for `Comparison` and `Results.Holds`). Catch:
> 1. a result saved without its effort, for a probe run at `high`;
> 2. a saved result line from before, with no `effort` member, that fails to read or that is not reused by a resume of a run with no effort;
> 3. a comparison that sets a `high` run beside a baseline with no effort, which must come out as nothing to compare, the cases not pinned;
> 4. a `salon eval tasks` run on a model entry with an effort whose step request carries none. Copy a task-eval test in `tests/Salon.Host.Tests/EvalTasksCommandTests.cs` that runs on the fake provider, and read the effort the fake provider recorded per step (SAL-PL-73c added that record to `src/Salon.Providers.Fake/FakeProvider.cs`).
>
> Docs: `docs/salon/manual/evals.md`, "Cost and results" and "The baseline": a result records its effort, and runs at different efforts are not compared or reused for one another.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Eval results keep the effort they ran at.** `EvalSource` in `src/Salon.Eval/EvalResult.cs` gains `Effort` (null where none, and in results saved before), filled from `ProbeSettings.Effort` and, for task evals, from the level's effort in `TaskSettings.Efforts`. A comparison with the pinned baseline (`Comparison.cs`), and the reuse of saved results on `--resume`, set results beside each other only where model, provider and effort are the same, so a run at `high` is not judged against a baseline run at the provider's default. `salon eval` prints the effort beside the model in its first line where one is set. Tests copy `tests/Salon.Eval.Tests/ProbeTests.cs` and catch: a result saved without its effort, a saved result from before that fails to read, a comparison that sets a `high` run beside a baseline of no effort, and a `salon eval tasks` run on a model entry with an effort whose request carries none. The step updates `docs/salon/manual/evals.md` where results and the baseline are described.
>
> This is step SAL-PL-73j of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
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
| implement | 1 | claude-sonnet-5-5 | passed: Each saved eval result now records the effort it ran at, and results only count as alike when the effort is the same too. The build passes, and the selected first-tier tests pass: `ProbeTests`, `ResumeTests`, `ComparisonTests` and `EvalTasksCommandTests` (a `CalibrationTests` selection also ran and passed). I did not run the whole first tier, only the selected classes.  - **Recording:** `EvalSource` has `Effort`, which is null where none was set. It is left out of the saved line when null, so results saved before this change read as null. Probes fill it from `ProbeSettings.Effort`. Task evals fill it from a new `TaskSettings.Effort`, written `level=effort` in name order, or null where no level has one. - **Alike and reuse:** `Alike`, the grouping in `Of`, and the ordering in `Standing` now include effort. The saved-result match in the estimate (`ProbeRunner.cs`) does too, so `--resume` and the estimate only reuse results at the same effort. - **Comparison:** it groups and picks baseline results by model, provider and effort, and `Comparison` gained `Effort`. A `high` run against a baseline with no effort comes out as nothing to compare, with its cases not pinned. - **Calibration:** it groups by effort and `Calibration` gained `Effort`. I left `PersonReviews` unchanged: it groups task-log step data, not saved eval results, and that data has no effort. - **Printing:** the first line of a run now reads `on {model} at {effort} ({provider})`. The comparison and calibration lines name the effort in the same way where one is set. - **Docs:** `docs/salon/manual/evals.md` says in "Cost and results" and "The baseline" that a result records its effort and runs at different efforts are not compared or reused. - **Tests added:**   - A probe run at `high` saves its effort, and a resume at the same effort holds the result while one at no effort does not (`ProbeTests`).   - A result saved with no effort reads as null and is reused by a run with none (`ResumeTests`). I made that old-style line by saving a null-effort result, since null is left out of the line, rather than hand-writing JSON.   - A `high` run against a baseline with no effort gives nothing to compare (`ComparisonTests`).   - A `salon eval tasks` run on a model entry with an effort sends `high` in the implement step's request and saves `strong=high` (`EvalTasksCommandTests`). It reads the effort from `FakeProvider.Requests`, so I added a `Fake` field to `EvalTasksCase` to hold the provider.  I added no packages or project references. I ticked `SAL-PL-73j` in the plan.  I did not run the process tier. | 74523 | 378347dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: PersonReviews left out until step logs carry effort   The task said to group `src/Salon.Eval/PersonReviews.cs` (line 74) by effort too. The author left it alone, and the reason holds: it groups `StepStarted` data from task logs, not `EvalSource`, and `StepStarted` has no `Effort` until SAL-PL-73f adds it. SAL-PL-73f, or a step after it, should add effort to `ReviewTally`'s group so that reviews at `high` are not merged with reviews at the default. - follow-up: Baseline pin refusal does not name the effort   `Baseline.TooFew` (`src/Salon.Eval/Baseline.cs`) now groups by `Results.Of`, which includes effort. But its message says only `{case} on {model} has {n}`. Where a run holds results at two efforts, the refusal cannot say which one is short. This is minor and outside what the step asked for. | 70688 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,082 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 16, `build` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 3, `search_files` 3, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: PersonReviews left out until step logs carry effort   The task said to group `src/Salon.Eval/PersonReviews.cs` (line 74) by effort too. The author left it alone, and the reason holds: it groups `StepStarted` data from task logs, not `EvalSource`, and `StepStarted` has no `Effort` until SAL-PL-73f adds it. SAL-PL-73f, or a step after it, should add effort to `ReviewTally`'s group so that reviews at `high` are not merged with reviews at the default. - follow-up: Baseline pin refusal does not name the effort   `Baseline.TooFew` (`src/Salon.Eval/Baseline.cs`) now groups by `Results.Of`, which includes effort. But its message says only `{case} on {model} has {n}`. Where a run holds results at two efforts, the refusal cannot say which one is short. This is minor and outside what the step asked for."

## Files reported changed

- `docs/salon/manual/evals.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Eval/Calibration.cs`
- `src/Salon.Eval/Comparison.cs`
- `src/Salon.Eval/EvalResult.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/Results.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `tests/Salon.Eval.Tests/ComparisonTests.cs`
- `tests/Salon.Eval.Tests/Made.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
- `tests/Salon.Eval.Tests/ResumeTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
