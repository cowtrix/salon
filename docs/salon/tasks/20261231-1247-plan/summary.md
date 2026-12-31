---
task: 20261231-1247-plan
address: SAL-TK-1206
workflow: plan
stopped: gate
started: 2026-12-31T01:47:07Z
ended: 2026-12-31T02:05:50Z
branch: sal/tk-1206
base: f9fbd75d4f49ac3628362a5b2bdc995e3f1f8303
tokens: 1055936
by-model: claude-opus-5-6=357168, claude-sonnet-5-6=341600
budget: 0
---

# Task 20261231-1247-plan

## Task

> Find out what `tests/Salon.Engine.Tests` spends its processor time on, mend the largest shared cause if there is one, and measure the saving. Every test goes on running.
>
> ## The problem, as measured
>
> From `docs/salon/manual/plugins/evidence.md`, "What verification costs", taken on 30 December 2026 at commit `ced17c8af035` with salon stopped (Core i7-14700K, 28 logical processors):
>
> - `Salon.Engine.Tests` run alone with the filter of the `test` check: a median of 485.4 processor seconds, 71.3 seconds elapsed and 538 MiB peak, without `RegisteredConstructionTests`. With that class: 495.3 s, 73.5 s and 744 MiB.
> - The eight test projects run one at a time add up to 719.4 processor seconds, so this project is about two thirds of them. `Salon.UI.Tests` and `Salon.Host.Tests` come next at about 105 s each.
> - The whole `test` command with `--no-build` took a median of 90.0 seconds elapsed.
>
> `docs/salon/plans/test_tiers_plan.md` records the whole first tier on 29 November 2026 as 4,219 tests in 12 seconds elapsed. That is the plan's own figure, not measured again by a reader, and the method and the number of tests differ. So the tier has probably become much slower, and nobody has established why. It may be more tests, dearer tests, or the engine doing more work for each task. `test` runs at the check steps of tasks on this repository, so the cost is paid many times a day.
>
> Only totals by project are known. Nothing says which classes, or which code, the time goes to.
>
> ## What the plan is to achieve
>
> 1. **A measurement that names the causes.** Two views of `Salon.Engine.Tests` with the filter of `test` in `docs/salon/salon.json`: time by test class with the number of tests in each, and a sampled processor profile of the test host that shows which methods the time is in, grouped by the code that owns them (engine, core, source control simulation, test helpers, JSON, file system, garbage collection, test runner). The durations that a parallel run prints are elapsed time on a contended machine, so consider a run with one thread for the view by class, and say in the plan what each figure can and cannot show. An agent's steps can only run the repository's checks, so the person will probably have to take the profile. If so, make it one script with exact commands that runs unattended and writes a short text summary to commit. Traces and dumps stay out of the repository. The script "How to measure" in `docs/salon/plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md` counts the processor time and peak memory of a command and everything it starts: reuse it.
> 2. **A gate where the person sees the largest causes and decides** whether to mend one, and which. Set the stop rule in the plan before measuring: if no single shared cause accounts for a worthwhile share of the project's processor time, record that and stop. Propose the threshold and give the reason for it.
> 3. **A mend of the chosen cause,** in the test helpers or in the product code, wherever it is. A cause in the engine is worth more, since salon pays for it when running tasks too.
> 4. **The same measurement again,** by the same method and on the same machine, set beside the first.
>
> Look first at what many tests share, by reading, so that the measurement can confirm or rule it out: `tests/Salon.Engine.Tests/SimulatedTestRepo.cs` and its other parts, `TestEngine.cs`, `tests/Shared` and `src/Salon.SourceControl.Simulated`. Each simulated repository writes files to a temporary folder. State anything found by reading as a suspicion until the measurement bears it out.
>
> ## What must hold
>
> - No test is removed, skipped, weakened or moved to another tier, and no check, filter or `ignores` in `docs/salon/salon.json` changes. This is not about choosing which tests to run.
> - If the mend shares something between tests, the plan says how one test is kept from affecting another.
> - A mend in product code changes no behaviour, and the existing tests show it.
> - `RegisteredConstructionTests` stays. Its cost is already known and was accepted in SAL-PL-100.
> - `docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md` is running and changes how the engine reads conversation logs. Say how the two measurements are kept comparable if it lands between them, for example by taking both at commits that differ only by the mend.
>
> ## Where it is recorded
>
> The figures and what they show go into `docs/salon/manual/plugins/evidence.md`, under "What verification costs", with source, date, sample and commit. Add no new document. A small documentation task may be changing the same file at the time, in other passages.
>
> ## How to tell it is done
>
> `evidence.md` names where the processor time of `Salon.Engine.Tests` goes, by class and by the code that owns it. Then either it gives the processor time, peak memory and elapsed time before and after a mend, with the same tests passing and the same number of them, or it says that the stop rule was met and why.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: plugins

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan, `docs/salon/plans/SAL-PL-117-engine-test-processor-time.md`. I measured nothing and changed no code.  **How the plan runs** 1. An agent writes a script and a small program that profiles the engine tests, and you approve it at a gate. 2. You run it once. An agent then records where the time goes, by test class and by owning code, with up to three candidate causes. 3. At a gate you pick which cause to mend, or stop. 4. After the mend, you measure the commits just before and after it in one sitting.  **What to check before approving** - **Stop rule:** nothing is mended unless one shared cause takes at least 10% of the run's sampled processor time. Three earlier runs of this suite ranged over 6%, so a smaller saving might not show. - **Your part:** you run the script twice, the first time from an administrator PowerShell, and the second time too. A Windows processor profile that includes kernel file work needs those rights. - **Temporary tool:** `tests/TestCost/` adds the `Microsoft.Diagnostics.Tracing.TraceEvent` package and a line in `Salon.slnx`. The last agent step removes all of it. - **Wait on other work:** your first measurement waits for `SAL-PL-115e` to land, so the profile does not point at log-reading code that is about to be replaced.  **Suspicions from reading the code, none measured** - The tests build and validate a new service provider on each helper call. - The simulated source control reads every file of a checkout for each status check. - Its merge-base search repeats work as history grows. - Each test makes and deletes temporary folders. - The engine rereads whole event logs.  **Not verified** - I did not run `salon plan check`; the `check` step does that. - No one has run the profiling approach yet. The package may not build with warnings as errors, and the test-runner setting or runtime symbols may not work on your machine. The script reports a part that did not work.  **Left out:** the plan does not explain why the first tier took 12 seconds on 29 November. That would mean measuring an old commit, which the task did not ask for. I asked you no questions. | 203002 | f71a47fc |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-117` (`docs/salon/plans/SAL-PL-117-engine-test-processor-time.md`) and fixed what the `plans` check refused. I changed no code and measured nothing.  **The fix:** three steps (a, d and j) listed files that steps of other open plans also cover, with no reason given. Each now has a `Same file:` item saying why sharing is safe. I added no waits, so the plan doesn't have to wait on those other plans.  **How the plan runs** 1. An agent writes a script and a small program that profiles the engine tests, and you approve it at a gate. 2. You run it once. An agent then records where the time goes, by test class and by owning code, with up to three candidate causes. 3. At a gate you pick which cause to mend, or stop. 4. After the mend, you measure the commits just before and after it in one sitting.  **What to check before approving** - **Stop rule:** nothing is mended unless one shared cause takes at least 10% of the run's sampled processor time. Three earlier runs of this suite ranged over 6%, so a smaller saving might not show. - **Your part:** you run the script twice, both times from an administrator PowerShell. A Windows processor profile that includes kernel file work needs those rights. - **Temporary tool:** `tests/TestCost/` adds the `Microsoft.Diagnostics.Tracing.TraceEvent` package and a line in `Salon.slnx`. The last agent step removes both and the tool. - **Wait on other work:** your first measurement waits for `SAL-PL-115e` to land, so the profile doesn't point at log-reading code that is about to be replaced.  **Suspicions from reading the code, none measured** - The tests build and validate a new service provider on each helper call. - The simulated source control reads every file of a checkout for each status check. - Its merge-base search repeats work as history grows. - Each test makes and deletes temporary folders. - The engine rereads whole event logs.  **Not verified** - I couldn't run the `plans` check, so the `check` step will be the first test of the fix. - No one has run the profiling approach yet. The package may not build with warnings as errors, and the test-runner setting or runtime symbols may not work on your machine. The script reports a part that didn't work.  **Left out:** the plan doesn't explain why the first tier took 12 seconds on 29 November. That would mean measuring an old commit, which the task didn't ask for. I asked you no questions. | 73014 | 00e1188d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-117d makes the page's opening untrue   The opening of `docs/salon/manual/plugins/evidence.md` says "**Proposed**: suggested and not made. This document proposes nothing." (line 13). It also says that the raw lines of the runs are those of 30 December under "Figures taken for SAL-PL-100" (lines 15 to 18). `SAL-PL-117d` writes "the mend proposed" for each of three causes, and `SAL-PL-117c` appends raw figures under a new heading, "Figures taken for SAL-PL-117". The step corrects only "the statements of the section that the figures overtake", and its `Same file` item says that it writes only under "What verification costs". So the step as written leaves the opening wrong, and an author who corrected it would go against the step.      Mend: let `SAL-PL-117d` also bring the opening of the page into step (its date line, the `Proposed` mark, and where the raw figures are), mark the three mends **Proposed**, and say so in its `Same file` item. `SAL-PL-117j` needs the same leave, since one proposed mend is made by then or none is. - to fix: SAL-PL-117g leaves out projects sharing the helpers   `Files:` of `SAL-PL-117g` lists `src/**`, `tests/Salon.Engine.Tests/**` and `tests/Shared/**`. The helpers that the plan suspects are also compiled into two other test projects by single `<Compile Include>` lines. `tests/Salon.Host.Tests/Salon.Host.Tests.csproj` (lines 31 to 42) links `TempFolder.cs`, `SimulatedTestRepo*.cs` and `TestEngine*.cs`. `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj` (lines 23 and 24) links `TestEngine.cs` and `TempFolder.cs`. Where the mend puts shared state of these helpers in a new file, both projects stop compiling until they link that file. A changed signature can likewise reach their tests. This applies only if the chosen cause is in these helpers, which the plan's own suspicions make likely.      Mend: add `tests/Salon.Host.Tests/**` and `tests/Salon.Eval.Tests/**` to `Files:`, bring the `Same file` item into step, and say in the step that these two projects compile the same helpers, so that what is shared between tests must hold there too. The plan's territory covers them already. - unverified: Whether the Stop path passes in SAL-PL-117g   On Stop, `SAL-PL-117g` "changes no file and says so". `src/Salon.Engine/Driver.cs` (lines 4636 to 4639) fails an author step that leaves no commit: "The step changed nothing, so there is nothing to check or review." The step escapes that only if its author ticks the step with `plan_step`, which changes the plan's document and so makes a commit. The prompt asks for a tick on each step "that you built whole" (`src/Salon.Core/PromptBuilder.cs`, line 419), so a tick is likely, but an author who takes "changes no file" literally would escalate and hold up `SAL-PL-117h`, `SAL-PL-117j` and `SAL-PL-117k`. I could not run this. One added sentence would settle it: on Stop the author changes no code and still ticks the step. - unverified: Profiling package and elevated run not tried   No tool of this review can restore the TraceEvent package, build `tests/TestCost/TestCost.csproj` with warnings as errors, or take an ETW profile. The plan names these under "Open", with `SAL-PL-117a` and `SAL-PL-117c` to find out. | 446318 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I revised the plan `SAL-PL-117` (`docs/salon/plans/SAL-PL-117-engine-test-processor-time.md`) to fix the review's two faults. I changed no code and measured nothing.  **This attempt's changes** - **Evidence page opening:** `SAL-PL-117d` and `SAL-PL-117j` may now update the opening of `evidence.md`, including its date line, the "This document proposes nothing" sentence and where the raw figures are. The candidate mends are marked **Proposed**. - **Shared test helpers:** `Salon.Host.Tests` and `Salon.Eval.Tests` compile some of the engine test helpers. The mend step (`SAL-PL-117g`) now says so and may write anywhere under `tests/**`, since which files need changing depends on the cause. - **If you choose Stop:** `SAL-PL-117g` changes no code but still ticks itself, because salon fails a step that changes nothing. I updated `SAL-PL-117h` to match, and to compare only code and project files between the two commits.  **How the plan runs** 1. An agent writes a script and a small program that profiles the engine tests, and you approve it at a gate. 2. You run it once. An agent then records where the time goes, by test class and by owning code, with up to three candidate causes. 3. At a gate you pick which cause to mend, or stop. 4. After a mend, you measure the commits just before and after it in one sitting.  **What to check before approving** - **Stop rule:** nothing is mended unless one shared cause takes at least 10% of the run's sampled processor time. Three earlier runs of this suite ranged over 6%, so a smaller saving might not show. - **Your part:** you run the script twice (once if you choose Stop), from an administrator PowerShell. A Windows processor profile that includes kernel file work needs those rights. - **Temporary tool:** `tests/TestCost/` adds the `Microsoft.Diagnostics.Tracing.TraceEvent` package and a line in `Salon.slnx`. The last agent step removes the tool and both additions. - **Wait on other work:** your first measurement waits for `SAL-PL-115e` to land, so the profile doesn't point at log-reading code that is about to be replaced.  **Suspicions from reading the code, none measured** - The tests build and validate a new service provider on each helper call. - The simulated source control reads every file of a checkout for each status check. - Its merge-base search repeats work as history grows. - Each test makes and deletes temporary folders. - The engine rereads whole event logs.  **Not verified** - I can't run the `plans` check, so the `check` step will be the first test of this revision. - Nobody has run the profiling approach yet. The package may not build with warnings as errors, and the one-at-a-time test run or the method names in the profile may not work on your machine. The script says if a part didn't work.  **Left out:** the plan doesn't explain why the first tier took 12 seconds on 29 November. That would mean measuring an old commit, which the task didn't ask for. I asked you no questions. | 65584 | 9d3f684a |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: TraceEvent build and elevated ETW run not tried   No tool of this review can restore `Microsoft.Diagnostics.Tracing.TraceEvent`, build `tests/TestCost/TestCost.csproj` with warnings as errors, or take an ETW profile. The plan lists these under "Open". The `build` check of the task for `SAL-PL-117a` shows whether the package restores and compiles. For the rest, the person runs `.\tests\TestCost\measure.ps1 -Label first -Tree . -Record docs\salon\manual\plugins\evidence.md` in `SAL-PL-117c`, from an elevated PowerShell. Expect three `MEASURED` lines with exit 0 near 495 processor seconds, a class table whose summed durations do not exceed the elapsed time, and a small share of samples with no method name. - follow-up: evidence.md links to SAL-PL-100 at its old path   Under "How the figures of 30 December were taken", `docs/salon/manual/plugins/evidence.md` links "How to measure" to `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md`. That plan is now in `docs/salon/plans/done/`, so the link leads nowhere. This plan did not cause it. The author of `SAL-PL-117d` writes in the same section and could mend it, or the documentation task that the request mentions could. | 268018 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 18, `list_files` 6, `search_files` 21, `plan_note` 1
- plan attempt 2: `read_file` 7, `search_files` 15, `list_files` 1, `plan_note` 1
- review attempt 1: `read_file` 28, `search_files` 42, `list_files` 5
- plan attempt 3: `list_files` 4, `read_file` 3, `search_files` 6, `plan_note` 1
- review attempt 2: `read_file` 15, `search_files` 16, `list_files` 3

## Session compressions

- plan attempt 2: 1
- review attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- unverified: TraceEvent build and elevated ETW run not tried   No tool of this review can restore `Microsoft.Diagnostics.Tracing.TraceEvent`, build `tests/TestCost/TestCost.csproj` with warnings as errors, or take an ETW profile. The plan lists these under "Open". The `build` check of the task for `SAL-PL-117a` shows whether the package restores and compiles. For the rest, the person runs `.\tests\TestCost\measure.ps1 -Label first -Tree . -Record docs\salon\manual\plugins\evidence.md` in `SAL-PL-117c`, from an elevated PowerShell. Expect three `MEASURED` lines with exit 0 near 495 processor seconds, a class table whose summed durations do not exceed the elapsed time, and a small share of samples with no method name. - follow-up: evidence.md links to SAL-PL-100 at its old path   Under "How the figures of 30 December were taken", `docs/salon/manual/plugins/evidence.md` links "How to measure" to `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md`. That plan is now in `docs/salon/plans/done/`, so the link leads nowhere. This plan did not cause it. The author of `SAL-PL-117d` writes in the same section and could mend it, or the documentation task that the request mentions could."

## Files reported changed

- `docs/salon/plans/SAL-PL-117-engine-test-processor-time.md`
