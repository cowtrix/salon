---
plan: SAL-PL-66
outcome: finished
approved: 2026-12-22T12:32:07Z
ended: 2026-12-23T09:50:49Z
branch: sal/pl-66
into: main
base: 9120dfd354bf575beba61ba4cff252593a74b9e5
tokens: 2359339
budget: 6610016
---

# Plan SAL-PL-66

Finished: its last gate, h, landed in main.

## Steps

- **a** **Record the task as a carry's source.** In `src/Salon.Core/PlanRun.cs`, `CarriedCheck` gains an optional `Task` (null by default), and `Said()` names the task where it is set. `PlanState` gains `TaskCarried`, filled from a `BranchChecked` that has a task's id and a carry, and `CarriedAt` answers `BranchFailure.AfterTask` from it. In `src/Salon.Core/Events.cs`, the comment of `CheckResult.Commit` says it is the commit checked, set for every result, and the comment of `BranchChecked.Carried` no longer says none of a task's merge. `src/Salon.Core/PlanSummary.cs` (line 199) has `TookIn` match every `BranchChecked` with a carry and no test of `TaskId`; the step narrows `TookIn` to a `BranchChecked` whose `TaskId` is empty, and adds a section for checks carried after a task's merge, taken from a `BranchChecked` with a task's id. `CitedLogs.cs` shows `Task` where it prints a carry. Tests in `tests/Salon.Core.Tests/` beside `PlanCarriedTests.cs`: a log from before (no `Task`) reads as before; `CarriedAt(AfterTask, commit)` gives the carry of a task's merge and none for another commit; the summary says that no check ran where all were carried and names the source task; a task's carry is listed under the task's section and never under "Carried after taking in".
  Size: unmarked. SAL-TK-710 (94,209 weighted tokens): merged.
- **b** **Carry rule reads task results.** In `src/Salon.Engine/PlanCarry.cs`, `PlanBranches.Carried` takes, besides the log, a list of the task's own results as runs (commit, passed, failed) with the task's id, and puts them with the log's runs before it picks the newest commit behind the target. A carry from such a run sets `CarriedCheck.Task`. For a landing, `RunOf` also reads the branch's `BranchChecked` and `BranchRechecked` runs, but only for names in `config.OrdinaryChecks`. `PlanBranches.cs` changes where `RunAsync` calls `Carried`. The rule's sources are one method that `Driver.CheckPlanBranchAsync`, changed in `SAL-PL-66c`, calls with the task's results. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs`, on the simulated repository: a task result at the head carries to a merge whose only change is the plan's document; the same result does not carry where the branch moved in a `src/` path; it carries where the branch moved only in ignored paths; a result at an older commit does not carry past a failed result at a newer one; a check with no `ignores` runs; a landing carries a check from the branch's passed run at the same commit; a `landing: true` check is not carried from a branch run; a change to `docs/salon/salon.json` between the source and the landing makes the check run; a failed branch run is not a source.
  Size: large. SAL-TK-725 (251,167 weighted tokens): merged.
- **c** **Task merge carries instead of rerunning.** In `src/Salon.Engine/Driver.cs`, `RunChecks` sets `CheckResult.Commit` to the head for every result, and `CheckPlanBranchAsync` builds the task's results from its own log (a pass with `ExitCode` 0 and no `Rerun`, a failure with another exit code, at a commit; `CheckSkipped` and a result of a rerun give none), asks the rule that `SAL-PL-66b` defines which checks of the workflow are carried, and runs only the rest. Where every check is carried, it makes no worktree and runs nothing, and appends `BranchChecked` with `Passed` empty and `Carried` set. A run, a pause or an abort is handled as now. `src/Salon.Engine/PlanRechecks.cs` changes `Unpassed` so that a task's merge's carried checks are removed from a recheck. Tests in `tests/Salon.Engine.Tests/`, beside the tests of a task's merge into a plan's branch, with the check commands counted: a task whose check step passed and whose branch did not move merges and runs no check command, and its `BranchChecked` carries every check; where the branch moved in `src/`, the checks run; where a loop back to an author changed a source file after the check passed, the checks run; a check that passed unchanged on a rerun runs on the merge; a check skipped by the step runs on the merge unless the branch's earlier run carries it; `PlanBranchUnchecked` is false after a carried merge; the `plans` check, which has no `ignores`, runs.
  Size: unmarked. SAL-TK-726 (265,693 weighted tokens): merged. SAL-TK-727 (268,819 weighted tokens): merged.
- **c.1** In `src/Salon.Engine/Driver.cs`, `RunChecks` sets `CheckResult.Commit` to the head for every result, and `CheckPlanBranchAsync` builds the task's results from its own log, asks the rule of SAL-PL-66b which checks are carried, and runs only the rest; where every check is carried it makes no worktree, runs nothing, and appends `BranchChecked` with `Passed` empty and `Carried` set. `PlanRechecks.Unpassed` removes a task's merge's carried checks from a recheck. Tests: a merge that only ticks the plan runs no check command and carries every check; the `plans` check, which has no `ignores`, runs; a check skipped by the step runs; a recheck after a merge that carried one check runs only the failed one.
  Done, and by no task of the plan.
- **c.2** Driver-level tests in `tests/Salon.Engine.Tests/`, with the check commands counted: where the branch moved in `src/` the checks run; where a loop back to an author changed a source file after the check passed the checks run; a check that passed unchanged on a rerun runs on the merge; a check skipped by the step is carried by the branch's earlier run; `PlanBranchUnchecked` is false after a carried merge, shown through what reads it.
  SAL-TK-727: merged.
- **d** **Show a carried task check.** `src/Salon.Cli/PlanCheck.cs` has `salon plan show` write the carry of a task's merge as it writes the others, naming the task as the source, and say that no check ran where every check was carried. `PlanChecksSection.razor` draws the carried row with the source task's id in the place that says where it passed; no new label is added. The step keeps the rule of `docs/salon/styles/layout.md`, "A plan's checks and a gate's checks are drawn as a task's checks are": the carried row stays a row of the checks list, as a task's carried row is, and adds no panel of its own. `src/Salon.Mock/Scenes.cs` gives the `plans` or `landing-checks` scene a task's carried check. Updates `docs/salon/manual/commands.md` (the sentence on how `salon plan show` says a check carried) and `docs/salon/manual/page.md` (the Checks section's carried row). Tests in `tests/Salon.Cli.Tests/` and `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`: a carried row from a task names the task and the commit; a merge that ran nothing is not shown as a run. The reviewer looks at the scene with `look`.
  Size: unmarked. SAL-TK-715 (117,699 weighted tokens): merged.
- **e** **Rerun of all checks at the tip.** In `src/Salon.Engine/PlanRechecks.cs`, `PlanBranches.BeginRecheckAll(PlanLog)` takes up every check at the plan's branch tip. `BeginRecheckAll` refuses a plan that is not approved, is declined, or has checks running. Where a landing is shown, held or approved at the tip, `BeginRecheckAll` runs `config.LandingChecks`, as a landing's recheck, and otherwise `config.OrdinaryChecks`. `BeginRecheckAll` never calls `Carried`, and appends `BranchRechecked` with `All` set, empty `Carried`, `Overtaken` as for a recheck. In `src/Salon.Core/PlanRun.cs`, `BranchRechecked` gains `All`, and `Rechecked` folds a full run as the run of its kind: a pass ends an escalation of that kind at the commit and shows the gate where it is due; a failure raises the escalation. Tests in `tests/Salon.Engine.Tests/` and `tests/Salon.Core.Tests/`: with no failed check, a full run runs every check even where the log says each is carried; a failure of a full run stands as an escalation and `plan recheck` then runs it; a pass for a held landing shows its gate; a plan that is declined or running checks is refused with the reason.
  Size: large. SAL-TK-730 (173,012 weighted tokens): merged.
- **f** **`recheck --all` and "Check all again".** `src/Salon.Cli/Program.cs` takes `["plan", "recheck", var plan, "--all"]` and `PlanCheck.RecheckAsync` takes a flag that calls `BeginRecheckAll`, and says which checks run and where; the plain command is unchanged and still refuses where none failed. `src/Salon.Host/PlanMoves.cs` and `src/Salon.UI/IPlanMoves.cs` gain `RecheckAllAsync`. `src/Salon.UI/Acts.cs` defines `ActKind.CheckAllAgain`, labelled "Check all again", with a tip of a few words, offered in the toolbar on an approved plan that is not declined and has no checks running, beside "Check again" where checks failed; `Toolbar.razor` sends it. This keeps the rule of `docs/salon/styles/layout.md`, "Every act on a task and on its gate, merge, agents and attempts is in one toolbar, under the title", and its line that a plan has the same toolbar. Updates `docs/salon/manual/commands.md` and `docs/salon/manual/page.md`. Tests in `tests/Salon.Cli.Tests/`, `tests/Salon.Host.Tests/` and `tests/Salon.UI.Tests/`: `--all` on a plan with no failed check runs every check; the plain command still refuses there; the button shows on a plan with none failed and not on a declined plan or one whose checks are running.
  Size: unmarked. SAL-TK-731 (325,627 weighted tokens): merged.
- **g** **Say the rule in concepts and manual.** `docs/salon/manual/workflows.md` gets a new subsection `### A check's ignores` after "Naming a reader" and before "Where there is no report"; it says that a pass of a task's check step and a branch's run both stand for a later commit by the rule, that a check with no `ignores` always runs, and that `plan recheck --all` runs every check. `docs/salon/concepts/SAL-CN-10-gate.md` (the paragraph that says a gate "is withdrawn when a task is merged into the plan's branch, and the checks are then run again") says that a task's merge carries a check by the rule and may run none, and that a landing carries from the branch's runs. `docs/salon/concepts/SAL-CN-3-escalation.md` (the sentence that a mend's merge "has every check run again after one from a taking in, and has the landing's run again") says that such a merge carries by the same rule. `docs/salon/plans/done/SAL-PL-10-checks-carried-over.md` gets a line after its choice "A task's checks of its merge into the plan's branch are not carried" that says SAL-PL-66 carries them where the task's own check step passed at an ancestor and every changed path is ignored. No code changes.
  Size: small. SAL-TK-732 (229,095 weighted tokens): merged.
- **h** **Checks stand for later commits.** A task's merge into a plan's branch and a landing run no check that already passed at an ancestor with only ignored paths changed, and the user can run every check again.
  Landed 2026-12-23T09:50:49Z.

## Landings

- 2026-12-23T09:46:51Z gate h: approved by cowtrix.
- 2026-12-23T09:48:50Z gate h: checks at 68df533effd1. No check was run there. Carried: 'build' passed at 61484b99f259 (8 paths changed since); 'test' passed at 61484b99f259 (8 paths changed since).
- 2026-12-23T09:50:49Z gate h: landed.

## Carried after taking in

- 2026-12-23T09:25:00Z checks at 61484b99f259. No check was run there. Carried: 'build' passed at def589b94518 (8 paths changed since); 'test' passed at def589b94518 (8 paths changed since).
- 2026-12-23T09:47:27Z checks at 68df533effd1. No check was run there. Carried: 'build' passed at 6afc851acf80 (9 paths changed since); 'test' passed at 6afc851acf80 (9 paths changed since).

## Changes

- 2026-12-23T05:32:54Z change 1 proposed: SAL-PL-66b used nothing of SAL-PL-60 and no step of either plan changes a file the other changes; the wait only held SAL-PL-59j and SAL-PL-61g, which have both landed, so b now waits on a alone.
  - Changed b, which was: - [ ] [[b]] {after a, SAL-PL-60g; large} **Carry rule reads task results.** In `src/Salon.Engine/PlanCarry.cs`, `PlanBranches.Carried` takes, besides the log, a list of the task's own results as runs (commit, passed, failed) with the task's id, and puts them with the log's runs before it picks the newest commit behind the target. A carry from such a run sets `CarriedCheck.Task`. For a landing, `RunOf` also reads the branch's `BranchChecked` and `BranchRechecked` runs, but only for names in `config.OrdinaryChecks`. `PlanBranches.cs` changes where `RunAsync` calls `Carried`. The rule's sources are one method that `Driver.CheckPlanBranchAsync`, changed in `SAL-PL-66c`, calls with the task's results. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs`, on the simulated repository: a task result at the head carries to a merge whose only change is the plan's document; the same result does not carry where the branch moved in a `src/` path; it carries where the branch moved only in ignored paths; a result at an older commit does not carry past a failed result at a newer one; a check with no `ignores` runs; a landing carries a check from the branch's passed run at the same commit; a `landing: true` check is not carried from a branch run; a change to `docs/salon/salon.json` between the source and the landing makes the check run; a failed branch run is not a source.
  - and would be: - [ ] [[b]] {after a; large} **Carry rule reads task results.** In `src/Salon.Engine/PlanCarry.cs`, `PlanBranches.Carried` takes, besides the log, a list of the task's own results as runs (commit, passed, failed) with the task's id, and puts them with the log's runs before it picks the newest commit behind the target. A carry from such a run sets `CarriedCheck.Task`. For a landing, `RunOf` also reads the branch's `BranchChecked` and `BranchRechecked` runs, but only for names in `config.OrdinaryChecks`. `PlanBranches.cs` changes where `RunAsync` calls `Carried`. The rule's sources are one method that `Driver.CheckPlanBranchAsync`, changed in `SAL-PL-66c`, calls with the task's results. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs`, on the simulated repository: a task result at the head carries to a merge whose only change is the plan's document; the same result does not carry where the branch moved in a `src/` path; it carries where the branch moved only in ignored paths; a result at an older commit does not carry past a failed result at a newer one; a check with no `ignores` runs; a landing carries a check from the branch's passed run at the same commit; a `landing: true` check is not carried from a branch run; a change to `docs/salon/salon.json` between the source and the landing makes the check run; a failed branch run is not a source.
- 2026-12-23T07:47:45Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

2,359,339 of 6,610,016 weighted tokens used: 1,725,321 by its tasks, 634,018 by its owner's turns.
- Approved with 6,610,016 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-710: refused 1, review finding 1.
- SAL-TK-715: refused 1, review finding 1.
- SAL-TK-725: review finding 1.
- SAL-TK-726: refused 3, review finding 1.
- SAL-TK-727: refused 1.
- SAL-TK-730: refused 1, review finding 1.
- SAL-TK-731: refused 2, review finding 1.
- SAL-TK-732: refused 1.
