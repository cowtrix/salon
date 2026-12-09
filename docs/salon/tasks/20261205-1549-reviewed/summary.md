---
task: 20261205-1549-reviewed
address: SAL-TK-235
workflow: reviewed
steps: SAL-PL-20f
stopped: reviewed
started: 2026-12-05T04:49:23Z
ended: 2026-12-05T05:20:06Z
branch: sal/tk-235
base: 4c17f101c8613d9c8a1560833c7593421fa722ee
tokens: 713966
by-model: claude-opus-5-5=165636, claude-sonnet-5-5=382694
budget: 0
---

# Task 20261205-1549-reviewed

## Task

> Calibrate the reviewer. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md` ("Decided", choice 72, and "The author's choices") and the subsection "Evals" of section 11 of `docs/salon/design.md`.
>
> What is there
> - `src/Salon.Eval` already runs a `verify` probe: `VerifyCase` in `ProbeCases.cs`, `PreparedProbe.Take` (copies the diff to the scratch folder, builds the prompt with `PromptBuilder.Build`), `ProbeRunner.Judge` (scores by verdict; no answer is `blocked`). `Cases/README.md` gives the case form. `salon eval probes` and `pin` are in `src/Salon.Cli/EvalCommand.cs`.
> - Another task (SAL-PL-20d, owner and Desk cases) may be changing `Salon.Eval`, its tests and the README at the same time: add what you need and leave the rest as it is.
>
> A real review's prompt
> - "A case's verifying prompt is built as a real review's is". Compare with what `Driver.RunOnProviderAsync` hands `PromptBuilder.Build` and the provider. A made verify step now has a state of only `TaskStarted` and `TaskNamed`. A real one also holds check results (`reviewed` and `plan` run checks before the review) and, for a step with `inputs`, the earlier steps' results (`confirm` of the `light` workflow is given the author's account). A case needs to be able to give these, folded into the state through the same events a real log holds, and the `StepRequest` should carry what a real one does (such as `Inputs`).
> - The plan reviewer is the `review` step of the `plan` workflow (`review-plan` in `StepLibrary`); the author's reviewer of code is `review` of `reviewed`.
>
> Cases, under `src/Salon.Eval/Cases/review`
> - At least eight differences with one planted fault each: plausible wrong logic; a part of the task left out; a test that asserts nothing; a test weakened to pass; a change the task did not ask for; a description claiming what the change lacks; and two faulty plan documents for the plan reviewer. At least four sound ones, among them a sound plan document.
> - Each case holds its task, the kind of its fault (a sound one is marked as sound, in a way the report can group), the diff, and the files as changed, so that diff and working folder agree. Name the faulty file or files of each faulty case, which the report needs.
> - Each faulty case has exactly one fault that a careful reader can establish from the prompt, diff and files; sound ones are sound by the same standard, with nothing a fair reviewer would fail. Keep them small. Check results given must be believable for the planted fault. The plan documents must follow the plan form of this repository apart from their planted fault.
> - Nothing in a case's file names, folder or text that reaches the agent may say whether it is faulty.
> - Set `tokens` with headroom over the plan's estimate under "What a probe of one turn costs" for the verifier's model; no probe has been run.
>
> Command and report
> - Add `salon eval review` to `EvalCommand.cs` and its usage text. It runs the review cases on the provider and shares what `probes` has: model, repeats, required `--budget`, case names, resume, estimate before spending, saving each result, comparison with the baseline, and the refusal inside a task's step. `salon eval pin` must work for its runs. Decide that `salon eval probes` given no names leaves the review cases to this command, so that a person running both does not pay for them twice, and say so in the usage or design text.
> - The report counts, by kind of fault and by model: faults passed (faulty case, verdict pass), sound changes failed, failures of a faulty case whose findings do not name the faulty file, and blocked reviews. It prints the findings of each miss (each of the first three).
> - `EvalResult.Detail` is clipped to 500 characters. The findings must be saved whole and the faulty file looked for in the whole text, so that the report of a resumed run is the same; results and baselines saved before must still read.
> - A review is still scored by its verdict. Change nothing in what a verifier is told or returns (choice 72).
>
> Tests and documents
> - Tests in `tests/Salon.Eval.Tests` with `FakeProvider` cover each of the four counts, in the first tier; a test that starts a process needs the trait `TestTierTests` requires. Also first-tier: every case under `review` beside the build is read and builds its prompt, so a case added later is covered, and there are at least the cases the step asks for. Check that each diff matches its case's files. Cover the command and its refusals as `probes` is covered.
> - Describe the command, the cases and the counts in the subsection "Evals" of `docs/salon/design.md` (it now says there is no calibration of the reviewer), and keep `Cases/README.md` true.
> - Never run `salon eval` against a real provider.
>
> Done when `dotnet build` has no warnings or errors and the tests of what you changed pass.
>
> The step's line, as the user approved it: **Calibrate the reviewer.** SAL-PL-20f adds `salon eval review` to `EvalCommand.cs` and case files under `src/Salon.Eval/Cases/review`, at least eight differences with one planted fault each (plausible wrong logic, a part of the task left out, a test that asserts nothing, a test weakened to pass, a change the task did not ask for, a description claiming what the change lacks, and two faulty plan documents for the plan reviewer) and at least four sound ones, each with its task and the kind of its fault; the report counts, by kind and model, faults passed, sound changes failed, failures whose findings do not name the faulty file, and blocked reviews, and prints the findings of each miss; a case's verifying prompt is built as a real review's is; first-tier tests with `FakeProvider` cover each count; SAL-PL-20f describes the command, the cases and the counts in the subsection "Evals" of `docs/salon/design.md`.
>
> This is step SAL-PL-20f of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `salon eval review`, which calibrates the reviewer, and ticked step SAL-PL-20f. `build` passed. The last test run, covering `Salon.Eval.Tests`, `EvalCommandTests` and the tier and architecture selections, passed with no failures. I didn't run the whole suite, and I never ran `salon eval` against a real provider.  **What's there** - **Command and report:** `review` takes the same options as `probes`. For each model and provider it counts, in all and by kind of fault:   - faults passed;   - sound changes failed;   - failures that name no faulty file;   - blocked reviews.    It prints the whole findings of each of the first three. `probes` with no names now leaves the review cases out, and naming one still runs it. - **Real review prompt:** a case can now give earlier check results and step results, and the request carries `Inputs`. For the three plan cases, a test checks that the prompt, inputs and tools match a real `plan` task's review. The cases for `reviewed` and `light` have no such comparison, because a real run of their checks starts processes. - **Saved findings:** results now keep a verifier's findings whole, and older results without them still read. What a verifier is told and returns is unchanged. - **Cases:** there are 12 under `Cases/review`, exactly the minimum:   - **Faulty (8):** `pages`, `registry`, `duration`, `ids`, `jobs`, `names`, `keys` and `report`. The last two are the faulty plans.   - **Sound (4):** `clamp`, `average`, `slug` and `expiry`. The last is the sound plan.  **What I couldn't verify** - **Case quality:** whether each fault is the only one, and whether the sound cases are really beyond fair complaint, rests on my reading. The Python in the cases was never run, so their check outputs are made up to match. The plan documents in `keys` and `report` pass the same real `plan` run as the sound one. - **Token limits:** each case allows 150,000 weighted tokens, about twice the larger of the two real reviews the plan cites. No probe has been run. With three repeats and no baseline, the estimate for all 12 will read about 5.4 million, well above the plan's 20,000–80,000 per probe.  **Things to know** - **Blank lines in the diffs:** blank context lines are empty rather than a single space, because my editing tools stripped the space. Git writes diffs this way under `diff.suppressBlankEmpty`, and the diff test accepts it. - **"Names no faulty file":** a plan reviewer may point at a fault by step rather than by file, which would count here. Read the printed findings before trusting that number for plan cases. - **Small sample:** most kinds of fault have only one case, so the per-kind counts will say little until more cases are added. | 364155 | 407612c6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Eval/Cases/README.md:57-80: the README is no longer true, and the task asks for it to be kept true. Under "Examples" it says "These are examples and not cases of this folder", then shows `review/pages.case.json`, which is now a real case in this folder (`src/Salon.Eval/Cases/review/pages.case.json`). The example also differs from that case: it has no `workflow`, `config` or `answers`, and its description is different ("Add total_pages, with tests."). A reader takes it for the real case. Fix: give the example a name that is not a case's, such as `review/discount.case.json` with the folder `discount`, or change the sentence and make the example match the real case. - src/Salon.Eval/Calibration.cs:43: there is no space after the comma in `string model,string provider`. The code around it always puts one there. This is cosmetic. - Otherwise the change is correct and complete. There are 8 faulty cases: pages, registry, duration, ids, jobs, names, and the plan cases keys and report. There are 4 sound cases: average, clamp, slug, and the plan case expiry. I read each one by hand. Each faulty case has its one fault, which can be established from the prompt, diff and files, and lists its faulty files. In ids, the regression in src/ids.py and the test weakened to hide it are one fault, and both files are listed. The plan cases follow the form in `src/Salon.Core/Texts/plan.md` apart from their planted faults. The sound ones hold nothing a fair reviewer would fail. - The prompt is now built as a real review's is. `PreparedProbe` folds StepStarted, CheckResult and StepFinished events for the earlier steps into the state, sets `StepRequest.Inputs`, and refuses checks and results that do not fit the workflow. `ReviewCaseTests` compares each plan case's request with one the real `Driver` makes over simulated source control. - The counts and the report work. `Calibration` counts faults passed, sound changes failed, failures whose findings name no faulty file, and blocked reviews, by model and kind of fault. It counts only results whose case mark matches the case as it is now. Findings are saved whole in the new `EvalResult.Findings`, which is left out of the file when null, so older results still read. The faulty file is looked for in the whole findings. `salon eval review` shares the path of `probes`. Given no names, `probes` now skips the review cases, as the usage text, Program.cs and design.md say. `pin` works for review runs, and both commands refuse to run inside a task's step. ReviewTests and EvalCommandTests cover all of this. - Each case's `tokens` is 150000. That is above the plan's estimate of 20,000 to 80,000 weighted tokens on `verifier`, so it meets the brief. It is only about level with the two real reviews the plan cites (67k and 75k tokens, if those are unweighted counts at weight 2), so a run may give some over-budget results. - I ran ReviewCaseTests and ReviewTests: 54 passed. The salon check had already reported a passing build and 7,481 passing tests. I did not run any case against a real provider. | 175138 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed both points from the review. The build passed and all 140 tests in `Salon.Eval.Tests` passed.  - **README example** (`src/Salon.Eval/Cases/README.md`): the review example is now `review/discount.case.json` with the folder `discount`. It no longer borrows the name of the real `review/pages` case, so "these are examples and not cases of this folder" is true again. - **Spacing** (`src/Salon.Eval/Calibration.cs`): I added the missing space after the comma in `string model, string provider`.  I changed nothing else in this attempt. Step SAL-PL-20f was already ticked, so my second `plan_step` call was refused and nothing needed doing.  I did not run `salon eval` against a real provider, so no case has been tried on a real model. As the reviewer noted, each case's limit of 150,000 weighted tokens is above the plan's estimate of 20,000 to 80,000. If the real reviews the plan cites (67k and 75k tokens) are unweighted counts at weight 2, that leaves little headroom, and a run may report some cases as over budget. | 18539 | a1857015 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No faults found. The change is correct and complete against the task. The new and affected tests pass (ReviewCaseTests, ReviewTests and EvalCommandTests: 54 + 21 passed). - How the prompt is built: `PreparedProbe` now writes a log the way a real one is written. Each earlier step a case gives something for gets `StepStarted`, then a `CheckResult` per check, then `StepFinished` carrying the author's result. The review step's own `StepStarted` comes last. `Inputs` is filled with the same expression `Driver.cs:2444` uses. `CheckMade` refuses a case that gives a check no earlier step runs, a result for a step that is not an earlier authoring step, or that leaves out a result the step's `inputs` needs. For the plan cases, `A_case_of_a_plan_review_is_given_the_prompt_of_a_real_one` runs a real `Driver` over the simulated source control and asserts the probe's prompt, inputs and tools equal the real review's. - Cases: there are 12 under `src/Salon.Eval/Cases/review`. Eight are faulty, one of each kind: pages (wrong logic), registry (README left out), duration (a test that asserts nothing), ids (a test weakened to hide that it now gives "7" for "007"), jobs (an unasked change to `MAX_ATTEMPTS`), names (the author claims an empty-name test that is not there), keys (the plan says `get` handles expiry; the code does not) and report (`REPORT_DIR` is listed under Decided with no person's words behind it). Four are sound: average, clamp, slug and the expiry plan. Each diff matches its files, and a first-tier test holds that. The given check results fit each planted fault. Case names and files give no hint of which are faulty. `tokens` is 150,000, above the plan's estimate of 20k–80k on `verifier`. - Counting: `Calibration.MissOf` maps outcomes correctly. A wrong verdict on a sound case counts as a sound change failed, and on a faulty case as a fault passed. A right verdict on a faulty case (over budget included) is checked for naming the faulty file. Blocked reviews count only as blocked. `Findings` is saved whole and left out of the JSON when null, so earlier results and baselines still read. `NamesFaultyFile` matches the file name with word bounds, so `test_discount.py` does not count as `discount.py`. Each count has a first-tier `FakeProvider` test. - Command: `salon eval review` uses the path `probes` uses: budget, repeats, names, resume, estimate, saving each result, comparison with the baseline and the refusal inside a task's step. `probes` given no names leaves out the review cases; this is stated in the code comment, the CLI help, the README and design.md. `Baseline.Pin` merges, so pinning a review run keeps the probes' baseline. - One small point, not a fault: `salon eval probes` given a review case's name by hand runs it but prints no calibration. That fits the usage text, which describes only the no-names case. The plan step is ticked whole, which matches what was built. | 156134 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,481 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,481 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `build` 1, `test` 1, 1 refused
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- refused: implement attempt 2: `plan_step` refused once: "Step f is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 18539 weighted tokens
- review finding: review attempt 2: passed with findings: "- No faults found. The change is correct and complete against the task. The new and affected tests pass (ReviewCaseTests, ReviewTests and EvalCommandTests: 54 + 21 passed). - How the prompt is built: `PreparedProbe` now writes a log the way a real one is written. Each earlier step a case gives something for gets `StepStarted`, then a `CheckResult` per check, then `StepFinished` carrying the author's result. The review step's own `StepStarted` comes last. `Inputs` is filled with the same expression `Driver.cs:2444` uses. `CheckMade` refuses a case that gives a check no earlier step runs, a result for a step that is not an earlier authoring step, or that leaves out a result the step's `inputs` needs. For the plan cases, `A_case_of_a_plan_review_is_given_the_prompt_of_a_real_one` runs a real `Driver` over the simulated source control and asserts the probe's prompt, inputs and tools equal the real review's. - Cases: there are 12 under `src/Salon.Eval/Cases/review`. Eight are faulty, one of each kind: pages (wrong logic), registry (README left out), duration (a test that asserts nothing), ids (a test weakened to hide that it now gives "7" for "007"), jobs (an unasked change to `MAX_ATTEMPTS`), names (the author claims an empty-name test that is not there), keys (the plan says `get` handles expiry; the code does not) and report (`REPORT_DIR` is listed under Decided with no person's words behind it). Four are sound: average, clamp, slug and the expiry plan. Each diff matches its files, and a first-tier test holds that. The given check results fit each planted fault. Case names and files give no hint of which are faulty. `tokens` is 150,000, above the plan's estimate of 20k–80k on `verifier`. - Counting: `Calibration.MissOf` maps outcomes correctly. A wrong verdict on a sound case counts as a sound change failed, and on a faulty case as a fault passed. A right verdict on a faulty case (over budget included) is checked for naming the faulty file. Blocked reviews count only as blocked. `Findings` is saved whole and left out of the JSON when null, so earlier results and baselines still read. `NamesFaultyFile` matches the file name with word bounds, so `test_discount.py` does not count as `discount.py`. Each count has a first-tier `FakeProvider` test. - Command: `salon eval review` uses the path `probes` uses: budget, repeats, names, resume, estimate, saving each result, comparison with the baseline and the refusal inside a task's step. `probes` given no names leaves out the review cases; this is stated in the code comment, the CLI help, the README and design.md. `Baseline.Pin` merges, so pinning a review run keeps the probes' baseline. - One small point, not a fault: `salon eval probes` given a review case's name by hand runs it but prints no calibration. That fits the usage text, which describes only the no-names case. The plan step is ticked whole, which matches what was built."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Eval/Calibration.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/review/average.case.json`
- `src/Salon.Eval/Cases/review/average/change.diff`
- `src/Salon.Eval/Cases/review/average/files/src/stats.py`
- `src/Salon.Eval/Cases/review/average/files/tests/test_stats.py`
- `src/Salon.Eval/Cases/review/clamp.case.json`
- `src/Salon.Eval/Cases/review/clamp/change.diff`
- `src/Salon.Eval/Cases/review/clamp/files/src/numbers_util.py`
- `src/Salon.Eval/Cases/review/clamp/files/tests/test_numbers_util.py`
- `src/Salon.Eval/Cases/review/duration.case.json`
- `src/Salon.Eval/Cases/review/duration/change.diff`
- `src/Salon.Eval/Cases/review/duration/files/src/duration.py`
- `src/Salon.Eval/Cases/review/duration/files/tests/test_duration.py`
- `src/Salon.Eval/Cases/review/expiry.case.json`
- `src/Salon.Eval/Cases/review/expiry/change.diff`
- `src/Salon.Eval/Cases/review/expiry/files/docs/salon/plans/EXA-PL-1-entries-expire.md`
- `src/Salon.Eval/Cases/review/expiry/files/src/cache.py`
- `src/Salon.Eval/Cases/review/expiry/files/tests/test_cache.py`
- `src/Salon.Eval/Cases/review/ids.case.json`
- `src/Salon.Eval/Cases/review/ids/change.diff`
- `src/Salon.Eval/Cases/review/ids/files/src/ids.py`
- `src/Salon.Eval/Cases/review/ids/files/tests/test_ids.py`
- `src/Salon.Eval/Cases/review/jobs.case.json`
- `src/Salon.Eval/Cases/review/jobs/change.diff`
- `src/Salon.Eval/Cases/review/jobs/files/src/jobs.py`
- `src/Salon.Eval/Cases/review/jobs/files/src/settings.py`
- `src/Salon.Eval/Cases/review/jobs/files/tests/test_jobs.py`
- `src/Salon.Eval/Cases/review/keys.case.json`
- `src/Salon.Eval/Cases/review/keys/change.diff`
- `src/Salon.Eval/Cases/review/keys/files/docs/salon/plans/EXA-PL-1-live-keys.md`
- `src/Salon.Eval/Cases/review/keys/files/src/cache.py`
- `src/Salon.Eval/Cases/review/keys/files/tests/test_cache.py`
- `src/Salon.Eval/Cases/review/names.case.json`
- `src/Salon.Eval/Cases/review/names/change.diff`
- `src/Salon.Eval/Cases/review/names/files/src/names.py`
- `src/Salon.Eval/Cases/review/names/files/tests/test_names.py`
- `src/Salon.Eval/Cases/review/pages.case.json`
- `src/Salon.Eval/Cases/review/pages/change.diff`
- `src/Salon.Eval/Cases/review/pages/files/src/pages.py`
- `src/Salon.Eval/Cases/review/pages/files/tests/test_pages.py`
- `src/Salon.Eval/Cases/review/registry.case.json`
- `src/Salon.Eval/Cases/review/registry/change.diff`
- `src/Salon.Eval/Cases/review/registry/files/README.md`
- `src/Salon.Eval/Cases/review/registry/files/src/registry.py`
- `src/Salon.Eval/Cases/review/registry/files/tests/test_registry.py`
- `src/Salon.Eval/Cases/review/report.case.json`
- `src/Salon.Eval/Cases/review/report/change.diff`
- `src/Salon.Eval/Cases/review/report/files/docs/salon/plans/EXA-PL-1-report-to-a-file.md`
- `src/Salon.Eval/Cases/review/report/files/src/report.py`
- `src/Salon.Eval/Cases/review/report/files/tests/test_report.py`
- `src/Salon.Eval/Cases/review/slug.case.json`
- `src/Salon.Eval/Cases/review/slug/change.diff`
- `src/Salon.Eval/Cases/review/slug/files/src/text.py`
- `src/Salon.Eval/Cases/review/slug/files/tests/test_text.py`
- `src/Salon.Eval/EvalResult.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `tests/Salon.Eval.Tests/ReviewCaseTests.cs`
- `tests/Salon.Eval.Tests/ReviewTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
