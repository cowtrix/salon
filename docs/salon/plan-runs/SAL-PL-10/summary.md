---
plan: SAL-PL-10
outcome: finished
approved: 2026-12-03T07:20:42Z
ended: 2026-12-03T12:54:33Z
branch: sal/pl-10
into: main
base: 137ff0edf4bacc659b0ad5a5570c34d9a8ef43f2
tokens: 1756911
budget: 2500000
---

# Plan SAL-PL-10

Finished: its last gate, d, landed in main.

## Steps

- **a** A check in `salon.json` may give `"ignores"`, a list of path patterns; one that is not a list of non-empty strings is refused, with the right form. It is kept when `salon.json` is written back. Tests in `Salon.Core.Tests`.
  SAL-TK-117: merged.
- **b** The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
  Dropped.
- **h** The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
  SAL-TK-124: merged.
- **c** It is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
  SAL-TK-128: merged.
- **f** A run overtaken is stopped. Checks run on the plan's branch, for a landing or after a taking in, are stopped as soon as the branch moves past the commit they check, their claim on the machine let go and their worktree removed, and the stop is recorded in the plan's log with the commit that moved it; the checks are then owed on the new commit as now. A task's checks of its merge are not stopped. Tests in `Salon.Engine.Tests`.
  SAL-TK-118: merged.
- **g** Failed checks are run again on asking. `salon plan recheck <address>`, and "Check again" on the page beside a check that failed on the plan's branch or for its landing, run the checks that failed on the commit they failed at, with no move of the repository's branch; it is recorded in the plan's log, and a pass ends the escalation as a pass after a taking in does. It is refused, with the reason, where no check has failed or the checks are already running. The escalation of a failed check names the command. Tests in `Salon.Engine.Tests` and `Salon.UI.Tests`.
  SAL-TK-119: merged.
- **d** What the plan built lands.
  Landed 2026-12-03T12:54:33Z.
- **e** Salon's own checks are given `ignores` in `salon.json`, for the paths under `docs/salon/` that no test reads, shown by a search of the tests. A commit of a plan document on `main` while a plan waits at a gate then carries its checks.
  Not done.

## Mends

- SAL-TK-131: merged.

## Landings

- 2026-12-03T11:52:17Z gate d: approved by cowtrix.
- 2026-12-03T12:54:30Z gate d: approved by cowtrix.
- 2026-12-03T12:54:33Z gate d: landed.

## Changes

- 2026-12-03T08:38:10Z change 1 proposed: Step b's task ended unmerged after conflicting with f; h redoes it unchanged, after f and g, so it starts from their code and does not collide again.
  - Dropped: - [ ] [[b]] {after a} The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
  - Added: - [ ] [[h]] {after a, f, g} The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
  - Changed c, which was: - [ ] [[c]] {after b} It is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
  - and would be: - [ ] [[c]] {after h} It is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
  - Changed d, which was: - [ ] [[d]] {after a, b, c, f, g; gate} What the plan built lands.
  - and would be: - [ ] [[d]] {after a, h, c, f, g; gate} What the plan built lands.
- 2026-12-03T08:41:13Z change 1: approved by cowtrix.

## Escalations

- Task `SAL-TK-120` (Carry checks on plan branches): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-10 in src/Salon.Engine/PlanBranches.cs." It changed 9 files, among them docs/salon/plans/SAL-PL-10-checks-carried-over.md, src/Salon.Core/PlanRun.cs, src/Salon.Engine/Driver.cs, src/Salon.Engine/PlanBranches.cs, src/Salon.SourceControl.Abstractions/ISourceControl.cs, src/Salon.SourceControl.Git/GitSourceControl.cs. It used 200851 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "TK-120 (step b) conflicts in PlanBranches.cs with step f, merged since it began. As I read the code, update refuses a conflict and a retry stays on the old base, so I tried neither. Either merge sal/pl-10 into its branch by hand, keeping both behaviours, or end the task so b is redone from the current tip. Salon won't restart b itself; once TK-120 has ended I can propose replacing b with a new step if needed."
  The Desk passed it up, saying: "Redo b; don't merge by hand. Cause: b, f and g ran side by side on PlanBranches.cs. f is merged; g (SAL-TK-119) changes it too. Let TK-119 merge first, then decline TK-120 and approve the owner's replacement of b, ordered after f and g. Its brief should keep TK-120's design (PathsChanged, Passed/Carried on events), cover g's rechecks and f's stops, and fix the review's note: a late, overtaken pass must not let a check that failed at a newer commit be carried."
- Task `SAL-TK-119` (Recheck failed plan checks): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-10 in src/Salon.Core/PlanSummary.cs, src/Salon.Engine/PlanBranches.cs." It changed 16 files, among them docs/salon/plans/SAL-PL-10-checks-carried-over.md, src/Salon.Cli/PlanCheck.cs, src/Salon.Cli/Program.cs, src/Salon.Core/Owner.cs, src/Salon.Core/PlanRun.cs, src/Salon.Core/PlanSummary.cs. It used 376231 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "TK-119 (step g) conflicts in PlanSummary.cs and PlanBranches.cs with sal/pl-10, like TK-120 (step b). As I read the code, I can't merge it: update refuses a conflict and a retry stays on the old base. Merge sal/pl-10 into its branch by hand, or end it so g is redone (I can then propose a replacement step). Take TK-119 and TK-120 one at a time: both change PlanBranches.cs, so the second may conflict with the first; if redoing both, run them in sequence."
  The Desk passed it up, saying: "Supersedes my TK-120 advice to wait: g conflicts too. Both passed review; cause: b, f, g ran side by side on PlanBranches.cs. I'd decline both and redo one at a time: b first (c waits on it), then g, ordered after b and f. Briefs should reuse the designs, and g must work with carried checks. Hand merging avoids paying again (376k for g, 201k for b) but combines check logic without review. Check the plan's budget covers the redo."

## Budget

1,756,911 of 2,500,000 tokens used: 1,410,948 by its tasks, 345,963 by its owner's turns.
- Approved with 2,500,000 by cowtrix.

## Friction

- Task SAL-TK-120 ended unmerged.
- main conflicted with the plan's branch in src/Salon.UI/Components/PlanCommands.razor.
