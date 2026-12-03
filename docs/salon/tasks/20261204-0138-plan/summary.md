---
task: 20261204-0138-plan
address: SAL-TK-148
workflow: plan
stopped: gate
started: 2026-12-03T14:38:08Z
ended: 2026-12-03T14:48:13Z
branch: sal/tk-148
base: 2ba4c85ada4ea8d464afee41519c0d84fb4aa656
tokens: 404790
budget: 0
---

# Task 20261204-0138-plan

## Task

> Write a plan by which a check that fails says why, and a fault in the process tier is found before a plan's landing.
>
> The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these are worth doing". Then: "Let's start item 2 planner".
>
> What is so now. A task's `test` check runs the first tier alone. The `process` check runs only for a landing (`"landing"` in `docs/salon/salon.json`), so a test of the process tier that a task broke is found at the plan's gate, after every task has merged. It failed there in four of the six plans that have landed: see Friction in `docs/salon/plan-runs/SAL-PL-1/summary.md`, `SAL-PL-6`, `SAL-PL-7` and `SAL-PL-8`. Two tasks started to mend such failures could change nothing, and their summaries say what they lacked; read both:
>
> - SAL-TK-115 (`docs/salon/tasks/20261203-0237-reviewed/summary.md`): a `process` check stopped at its 60-minute limit. The mend found no cause, could not run the whole tier, and asked for a run with `--blame-hang` that would name the hanging test.
> - SAL-TK-116 (`docs/salon/tasks/20261203-1152-reviewed/summary.md`): a `build` check failed once with what was likely a crash of the compiler. The mend was given the end of the output and not its start, which names the exception; the build passed unchanged.
>
> What the plan is to settle, as choices put to the person where two answers are plausible:
>
> - what salon keeps of a failed check's output, and what the owner and a mend are told of it: the start as well as the end, the failing tests by name where a report reader gives them;
> - a check that runs out of time: whether salon runs it so that the hanging test is named, and what a limit is measured from;
> - a failure of the machine and not of the code (a compiler crash, memory short, a test that fails and then passes unchanged): how salon tells it, whether such a check is run once more before anyone is told, and how that is kept from hiding a real fault;
> - finding a process-tier fault before the landing: whether a task's check, or the check of its merge on the plan's branch, runs the process tests its changed files bear on, and how those are chosen; what that costs in time against what the landings have cost.
>
> `docs/salon/plans/open_steps_triage.md`, "To take up", groups 3 ("Measuring from task to task": `desk_and_dogfooding_plan.md` R5, R6, R7) and 6 ("Faster tests": `test_tiers_plan.md` A4, D1 to D5) are near this and have no address. Say in the plan which of those steps it takes up, and leave the rest named as not taken. `command_reports_plan.md` and SAL-PL-10 (`ignores`, checks carried, `salon plan recheck`) are built: build on them. `checks_that_fail_unfairly_plan.md` has proposals with no steps; read it.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan to `docs/salon/plans/SAL-PL-17-failed-checks-say-why.md` and left the owner's note. I changed no code.  **What the plan does**  \| Steps \| What they cover \| \|---\|---\| \| a, b \| A failed check keeps the start and end of its output. The owner, the mend and a sent-back author are told the failing tests or why the run broke off. \| \| c, k \| A hanging test is named, using `--blame-hang`. Step k is your edit to `salon.json`. \| \| d, e, f \| A machine fault is run once more, and escalated if it fails again. Tests that fail and then pass unchanged are listed. \| \| g, h, m \| The process tests that the changed files bear on run after each merge into a plan's branch. Step m is your `salon.json` edit after install. \| \| j \| The gate: documentation and one end-to-end test. \|  **Choices waiting for you.** The steps assume the first option of each.  \| Choice \| Question \| Assumed answer \| \|---\|---\|---\| \| 64 \| Run a faulty check again before telling anyone? \| Once, with both runs recorded and shown \| \| 65 \| How to find process-tier faults early? \| Selected tests after each merge \| \| 66 \| How to name a hanging test? \| Add `--blame-hang` to the process check \| \| 67 \| What is the time limit measured from? \| It stays fixed, and a time-out also says how long recent runs took \|  **Running process tests earlier is worth less than the request suggests.** By the records, none of the four landing failures was clearly a task breaking a test that its changed files point to. They were timing failures under load, tests stuck in the machine's queue, and a likely compiler crash. Steps a to d matter most. If the aim is fewer failures at landing, the faster-test steps (A4 and D1 to D5 of `test_tiers_plan.md`) deserve a plan of their own soon.  **Near steps.** The plan takes up only R6 of `desk_and_dogfooding_plan.md`. It does not take R5, R7, A4, D1 to D5 or `command_reports_plan.md` A1. From `checks_that_fail_unfairly_plan.md` it builds only a narrow part of proposal A.  **Not verified** - I ran no build or test; this step has no shell. - That a timed-out check can be reported as "passed" comes from reading the code, not from seeing it happen. - The output `--blame-hang` prints, and the `--blame-hang-dump-type none` flag, have not been tried against a real run. Step c needs real sample output. - I did not confirm that SAL-PL-6's time-out had the same queue cause as SAL-PL-7's. - The compiler crash in SAL-TK-116 may still not be recognised as a fault: it printed ordinary error codes, and the start of its output was lost. | 217231 | 5f6a419f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Steps g and m: `{selection}` is never defined. g's selection yields test files, but m puts `{selection}` inside a `dotnet test --filter` expression, and neither g nor h says what text replaces it (e.g. class names joined as `FullyQualifiedName~X\|...`). A reviewer could not tell from the code whether g was done as meant. - Decided: the 2026-11-29 entry carries the author's gloss "Steps g and h change what follows from this only on a plan's branch: a task's own check stays the first tier". That is not the person's words; move it to "The author's choices" or "Open". - Step h is left unmarked (the middle size) but its text is as large as d, which is marked `large`. It adds a new kind of plan-branch run after each merge, with its own record of files chosen and left out; the run is stopped when overtaken, mended, rerun by d and rechecked on the same selection. Also, "is stopped when overtaken as other branch runs are" misreads the run it follows: `Driver.CheckPlanBranchAsync` (src/Salon.Engine/Driver.cs:1274) is not stopped when overtaken; it runs to the end and records `Overtaken`. Only `PlanBranches.RunAsync` runs watch for a move. - "What counts as a fault" (The author's choices; steps d and e) settles a choice that `checks_that_fail_unfairly_plan.md:138-140` records as open with the person: how a fault is told from a failure, "a run again that passes, or patterns the repository names". The plan picks crash patterns built into salon without putting it; question 64 covers only the rerun. Whether the patterns are built in or named by each repository should be under "Open". | 54631 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I fixed the review's findings in `docs/salon/plans/SAL-PL-17-failed-checks-say-why.md` and updated the owner's note. I changed no code. I couldn't run anything here, including `salon plan check`.  **Review findings** - **`{selection}`:** it's now defined. It is the names of the classes in the chosen files that declare a test, written with `tools.test.each` and joined by `tools.test.join`. The check's command supplies the quotes. Step g builds that text and refuses badly formed settings, and step m gives an example. "What is there already" now describes how a `test` call builds its selection. - **2026-11-29 entry:** my comment on it is no longer under "Decided". It's now one of "The author's choices". - **Step h:** it's now marked `large`. I also corrected how the run after a task's merge behaves: it isn't stopped when a later merge lands, but finishes and records `Overtaken`. "What is there already" says so. - **Crash patterns:** I put this to you as choice 124 and listed it under "Open". The steps assume patterns built into salon.  While there, I also made step d say what happens when failed tests can't be rerun by name: they aren't rerun.  **Still waiting on you** None of these is answered yet, and the plan is written on option a of each. Approving the plan doesn't answer them.  \| Choice \| Question \| The plan assumes \| \|---\|---\|---\| \| 64 \| Rerun a likely machine fault before telling anyone? \| One rerun, recorded and shown \| \| 65 \| How to find process-tier faults before a landing \| Selected tests after each merge \| \| 66 \| How to name a hanging test \| Add `--blame-hang` to the `process` check \| \| 67 \| What a check's time limit is measured from \| Fixed limit, with recent run times reported \| \| 124 \| How a crash is told from a real failure \| Crash patterns built into salon \|  On choice 65, the landing records show no process-tier failure that was clearly a task breaking a test its changed files point to. The main value of this plan is in saying why a check failed, naming hangs and handling faults. Steps g, h and m could be dropped without harming the other steps' work, though the closing gate, step j, would need rewording. | 74312 | 1550785d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Minor wording, not enough to fail: 'What is there already', Selecting tests, says of `ToolCommands.Plan` that 'at most 20 are taken'. The code takes no fewer: it refuses a call that gives more than `MostNames` (20) names (`src/Salon.Core/ToolCommands.cs:247-250`). Step g's 'with no limit of 20 names' still reads correctly, but 'refused past 20' would say it exactly. - Checked against the code, and true: the time-limit line and -1 exit (`PlanBranches.cs:71-73`); the 4,000-character tails in `RunInWorktreeAsync` (`PlanBranches.cs:340`) and `Driver.CheckPlanBranchAsync` (`Driver.cs:1300`); the after-merge run that does not watch the branch, runs to the end and records `Overtaken` (`Driver.cs:1281-1322`); `FixText` 3,000 (`PlanScheduler.cs:354`); `OwnerNews.Printed` 1,500 (`OwnerNews.cs:152-162`); `PromptBuilder.SentBack` giving the report or else the end (`PromptBuilder.cs:288-299`); `DotnetTestReader` has no rule for salon's time-limit line, so a stopped run can read as Passed; `StepTools.ReportOf` guards against this (`StepTools.cs:512-521`); `DotnetBuildReader` reports a crash only where there are no coded errors (`DotnetBuildReader.cs:116`); `command-runs.json` keeps the last `RunsWeighed` runs; the `salon.json` checks, `landing` and `tools.test`; the name rule in `IsName`; `PlanCarry.cs` and `PlanRechecks.cs` exist; the quotes in Decided match `test_tiers_plan.md:54-57` and `checks_that_fail_unfairly_plan.md:136-140`. - Decided and Open are right: Decided holds only the person's words with dates (2026-12-04, 2026-12-02, 2026-11-29). Choices 64, 65, 66, 67 and 124 have no answer yet. Each is under Open, saying which steps it holds up and how they change with each answer. The author's own choices are kept apart, under 'The author's choices'. - No choice that was the person's is kept from them. The settings and commands the plan adds (`selects`/`afterMerge`, the `--blame-hang` flags, the `process-changed` check) and the flaky-test list are each covered by a question put to the person (65, 66, 64). The two `salon.json` edits are steps marked `{human}` (k, m). Taking up R6 and leaving R5, R7, A4 and D1 to D5 is what the request asked the plan to say. - Order and size: each step names what it comes after where it needs to (b, c, d and g after a; e after d; f after d and e; h after b, d and g; j after b, c, e, f and h; m after j). k can be done at once and says so. The sizes fit the text: c is a small change to a reader, d and h are large (the fault judgement with its rerun rules, and a new run after each merge that recheck and `salon merge` also reach), and the rest are medium. | 58616 |  |

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Files reported changed

- `docs/salon/plans/SAL-PL-17-failed-checks-say-why.md`
