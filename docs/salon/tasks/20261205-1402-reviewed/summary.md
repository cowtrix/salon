---
task: 20261205-1402-reviewed
address: SAL-TK-223
workflow: reviewed
steps: SAL-PL-20a
stopped: reviewed
started: 2026-12-05T03:02:44Z
ended: 2026-12-05T03:31:17Z
branch: sal/tk-223
base: 60a9968ccc8580ae92c93c1a065afe678be305e6
tokens: 269783
by-model: claude-opus-5-5=52439, claude-sonnet-5-5=164905
budget: 0
---

# Task 20261205-1402-reviewed

## Task

> Build the base of salon's evals: cases, results, saving, resuming and the baseline. Read the plan, `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, above all "The author's choices". Later steps add the `salon eval` command, the runners, the cases and the reviewer's calibration. Do not build those.
>
> Code
> - A new library `src/Salon.Eval` and a new test project `tests/Salon.Eval.Tests`, both added to `Salon.slnx`. Take the shape of the test project from `tests/Salon.Core.Tests/Salon.Core.Tests.csproj`.
> - `Salon.Eval` may reach a model only through `Salon.Providers.Abstractions`; it references no adapter. Add no reference you do not need, and say why for each in your last message.
> - Case files will live in `src/Salon.Eval/Cases`, copied beside the build and not compiled (later ones include a fixture repository). Define the form of a case file and how it is read, so that later steps can add kinds of case: probes in pairs (SAL-PL-20c to 20e), reviewer cases with a task and a kind of planted fault (20f), fixed tasks tagged `regression` or `failure-mode` (20j). A case has a limit in weighted tokens.
> - Four results: `pass`, `over budget` (right, but above the case's weighted tokens), `fail`, `blocked` (no answer: a broken process, a provider's limit, a time limit, a missing verdict). A blocked result counts neither way.
> - The record of a result holds what gave it: the salon commit and whether the checkout was changed, a mark of the text or prompt with working folders replaced by fixed names, the case's mark, the model and the provider. The code has marks of this kind as shortened SHA-256, e.g. the standing text's in `src/Salon.Engine/ConversationHost.cs`.
> - A writer saves each result as its case ends, under `evals/results` of the repository, so that a broken run keeps what it had.
> - A resume skips a case only when its saved results hold every repeat asked for.
> - The pinned baseline is `evals/baseline.json`. Pinning is refused where a case has fewer than three repeats.
> - The comparison is with the pinned baseline, never with the run before. The noise floor is measured: the difference between the best and worst repeat's pass rate, and never less than one case. A difference no larger than the floor is reported as noise. State in the code and in `design.md` how `over budget` and `blocked` enter a pass rate.
>
> Tests
> First-tier tests in `tests/Salon.Eval.Tests` cover each of: the case file's form, the four results, the record and its marks, the writer, the resume, the baseline and its refusal under three repeats, and the comparison with the floor (a difference within it, one beyond it, and blocked results). They use temporary folders, start no process and spend nothing. `TestTierTests` in `tests/Salon.Core.Tests` scans every test project. Create no `evals/` folder or file in this repository.
>
> Documents (British spelling, plain short sentences)
> - `AGENTS.md`, "Where things are": name both new projects.
> - `docs/salon/design.md`, section 11: add `Salon.Eval` to the "Projects" table, and begin a new subsection "Evals" with the results, the baseline and the noise floor. Describe only what is built.
>
> Done when `dotnet build` has no warnings or errors, and the new tests and `Salon.Core.Tests` pass in the first tier.
>
> The step's line, as the user approved it: **Cases, scores and baselines.** SAL-PL-20a defines, in a new project `src/Salon.Eval` added to `Salon.slnx`, the form of a case file, the four results `pass`, `over budget`, `fail` and `blocked`, the record of a result with the marks and names listed under "The author's choices", a writer that saves each result as its case ends under `evals/results` of the repository, a resume that skips a case only when its saved results hold every repeat asked for, the pinned baseline `evals/baseline.json`, refused for fewer than three repeats, and a comparison with the baseline that applies the noise floor; first-tier tests in a new `tests/Salon.Eval.Tests` cover each; SAL-PL-20a names both new projects under "Where things are" in `AGENTS.md`, adds `Salon.Eval` to the "Projects" table of `docs/salon/design.md` and begins the subsection "Evals" of section 11 of `design.md` with the results, the baseline and the noise floor.
>
> This is step SAL-PL-20a of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The build is clean, the new tests and `Salon.Core.Tests` pass, and step `a` is ticked. I'm writing my final report now.  **SAL-PL-20a is built.** The last `build` passed, and with warnings treated as errors that means no warnings. `Salon.Eval.Tests` passed 55 of 55 and `Salon.Core.Tests` passed 2342 of 2342. I selected both projects by name, so no tier filter applied to that run.  ## What was added - **Case files:** a case is `*.case.json` under `src/Salon.Eval/Cases`. It gives `kind`, `tokens` (the weighted limit) and optionally `uses`, the files and folders it is made of. Later steps add a record derived from `EvalCase` and register it with `CaseReader.Knowing<T>("kind")`. Unknown or repeated properties are refused. I defined no real kinds; the tests use made ones shaped like paired probes, reviewer cases and tagged tasks. - **Results and marks:** the four results, the result record, and 16-character SHA-256 marks. A case's mark also covers what it `uses`, such as a fixture repository. - **Saving and resuming:** each run is saved to `evals/results/<run>.jsonl`, one line per result. `Results.Holds` says whether a resume may skip a case. - **Baseline and comparison:** `evals/baseline.json`, and a comparison per model with the noise floor. - **Documents:** `AGENTS.md`, `design.md` (the "Projects" table and a new "Evals" subsection) and a short `Cases/README.md`.  ## References - `Salon.Eval` has no project or package references. Nothing here calls a model, so SAL-PL-20c can add `Salon.Providers.Abstractions` when it needs it. - `Salon.Eval.Tests` references `Salon.Eval` and the same three test packages as `Salon.Core.Tests`.  ## Choices I made where the plan was silent Please check these in review. - **Pass rate:** `over budget` counts as an answer that did not pass, and `blocked` is left out. - **Blocked repeats:** they don't count towards a resume or towards the three repeats needed to pin, so a resume runs them again. - **Resuming:** a saved result counts only if its case mark, text mark, model and provider match. A different commit alone does not rule it out. - **Noise floor:** it applies to the whole set of compared cases, not to each case. A side's rate is the mean of its cases' rates, and "one case" is 1 divided by the number of compared cases. - **Cases left out:** a case whose file has changed since pinning, or that has only blocked results, is named but not compared. - **Pinning:** it replaces the cases in the pinned run, per model and provider, and keeps the others. This lets probe, review and task runs share one baseline. A case later deleted stays in the file and shows as "not run".  ## Not done or not checked - The command, runners, cases and calibration are left to later steps. So is finding the salon commit and whether the checkout was changed; the record only has fields for them. - No real case file exists yet. The tests read cases from temporary folders, and I did not separately check that files under `Cases` land beside the build. - I created no `evals/` folder or file in the repository. | 164905 | b787b116 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: `Comparison.Of` in `src/Salon.Eval/Comparison.cs` is public and accepts any `Baseline`. If a hand-built baseline has a compared case with no answered repeat, `c.Pinned.PassRate!.Value` throws, and so does `rates.Max()` in `FloorOf`. `Baseline.Read` refuses such a file, so a baseline read from disk is safe. A guard can wait for the step that wires the command. - Not blocking: in `src/Salon.Eval/Comparison.cs`, a run case that is all blocked and also missing from the baseline is listed under both `NotPinned` and `Unanswered`. Harmless, but the report step may want to pick one. - Not blocking: one case of the theory `A_difference_beyond_the_floor_is_better_or_worse` in `tests/Salon.Eval.Tests/ComparisonTests.cs` expects `Noise`. It checks the edge where the difference equals the floor, so the test's name says less than the test does. - `Salon.Eval.csproj` references nothing, not even `Salon.Providers.Abstractions`. That is right for this step: nothing here reaches a model yet, and the brief says to add no reference that is not needed. The test project references only `Salon.Eval`, and its form matches `Salon.Core.Tests.csproj`. - Checked against the brief and "The author's choices": - Case file form: extensible kinds, `tokens`, `uses`, unknown properties refused, files copied beside the build and not compiled. - The four results, and a pass rate that counts `over budget` as an answer that did not pass and leaves `blocked` out. This is stated in the code (`Tally.PassRate`, `EvalOutcome`) and in `design.md`. - The record holds the commit, whether the checkout was changed, the text mark (with working folders replaced by fixed names), the case mark, the model and the provider. Marks are shortened SHA-256, as in `ConversationHost`. - The writer flushes each result under `evals/results`. - A resume skips a case only when every repeat is answered alike. - `evals/baseline.json` is refused under three answered repeats. - The comparison is with the baseline only. The floor is measured on the baseline's best and worst repeat, at least one case. A difference no larger than the floor is noise. - `AGENTS.md`, `Salon.slnx` and section 11 of `design.md` (Projects row and the new "Evals" subsection) are updated. - The plan tick for step a is justified. - Ran `Salon.Eval.Tests` and `TestTierTests`: 55 and 4 passed. `TestTierTests` scans every `*.csproj` under `tests/`, so it covers the new project. No `evals/` folder exists in the worktree. Salon's own build and test checks passed. | 104878 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,352 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Not blocking: `Comparison.Of` in `src/Salon.Eval/Comparison.cs` is public and accepts any `Baseline`. If a hand-built baseline has a compared case with no answered repeat, `c.Pinned.PassRate!.Value` throws, and so does `rates.Max()` in `FloorOf`. `Baseline.Read` refuses such a file, so a baseline read from disk is safe. A guard can wait for the step that wires the command. - Not blocking: in `src/Salon.Eval/Comparison.cs`, a run case that is all blocked and also missing from the baseline is listed under both `NotPinned` and `Unanswered`. Harmless, but the report step may want to pick one. - Not blocking: one case of the theory `A_difference_beyond_the_floor_is_better_or_worse` in `tests/Salon.Eval.Tests/ComparisonTests.cs` expects `Noise`. It checks the edge where the difference equals the floor, so the test's name says less than the test does. - `Salon.Eval.csproj` references nothing, not even `Salon.Providers.Abstractions`. That is right for this step: nothing here reaches a model yet, and the brief says to add no reference that is not needed. The test project references only `Salon.Eval`, and its form matches `Salon.Core.Tests.csproj`. - Checked against the brief and "The author's choices": - Case file form: extensible kinds, `tokens`, `uses`, unknown properties refused, files copied beside the build and not compiled. - The four results, and a pass rate that counts `over budget` as an answer that did not pass and leaves `blocked` out. This is stated in the code (`Tally.PassRate`, `EvalOutcome`) and in `design.md`. - The record holds the commit, whether the checkout was changed, the text mark (with working folders replaced by fixed names), the case mark, the model and the provider. Marks are shortened SHA-256, as in `ConversationHost`. - The writer flushes each result under `evals/results`. - A resume skips a case only when every repeat is answered alike. - `evals/baseline.json` is refused under three answered repeats. - The comparison is with the baseline only. The floor is measured on the baseline's best and worst repeat, at least one case. A difference no larger than the floor is noise. - `AGENTS.md`, `Salon.slnx` and section 11 of `design.md` (Projects row and the new "Evals" subsection) are updated. - The plan tick for step a is justified. - Ran `Salon.Eval.Tests` and `TestTierTests`: 55 and 4 passed. `TestTierTests` scans every `*.csproj` under `tests/`, so it covers the new project. No `evals/` folder exists in the worktree. Salon's own build and test checks passed."

## Files reported changed

- `AGENTS.md`
- `Salon.slnx`
- `docs/salon/design.md`
- `src/Salon.Eval/Baseline.cs`
- `src/Salon.Eval/CaseReader.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Comparison.cs`
- `src/Salon.Eval/EvalCase.cs`
- `src/Salon.Eval/EvalJson.cs`
- `src/Salon.Eval/EvalResult.cs`
- `src/Salon.Eval/Marks.cs`
- `src/Salon.Eval/Results.cs`
- `src/Salon.Eval/RunResults.cs`
- `src/Salon.Eval/Salon.Eval.csproj`
- `tests/Salon.Eval.Tests/BaselineTests.cs`
- `tests/Salon.Eval.Tests/CaseReaderTests.cs`
- `tests/Salon.Eval.Tests/ComparisonTests.cs`
- `tests/Salon.Eval.Tests/Made.cs`
- `tests/Salon.Eval.Tests/ResultTests.cs`
- `tests/Salon.Eval.Tests/ResumeTests.cs`
- `tests/Salon.Eval.Tests/RunResultsTests.cs`
- `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj`
