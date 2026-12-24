# A check that what was taken in cannot touch is not run again

A plan's branch that takes in the repository's branch runs its checks again, and so does an
approved landing before it merges. Where what came in changed only paths a check does not
read, running it again tells nothing: a commit of plan documents on `main` held SAL-PL-7's
approved landing for another run of the process tier.

The human, 2026-12-03: "your commits only changed the plan docs, but has now triggered
another long process test run when that behaviour won't have changed." Asked whether the
paths are named once for the repository or for each check: "The second sounds reasonable
here". Of SAL-PL-6's landing checks, which ran on to the end after the branch had moved
twice beneath them: asked whether such a run is stopped, "Yes, add both". Of the empty
commit on `main` that had SAL-PL-6's checks run again after a crash of the machine: "this
is a bit of a hacky gap, that we needed to make an empty commit to retrigger".

Territory: src/**, tests/**
Budget: 2,500,000

## What is there already

- `PlanBranches.CheckAsync` runs `config.OrdinaryChecks` on the commit a taking in left
  (`PlanState.Owed`) and records `BranchChecked`. `PlanBranches.CheckLandingAsync` runs
  `config.LandingChecks` where `PlanState.LandingDue` and records `LandingChecked`; a pass
  shows the gate, or lands an approved one. Both run every check, to the first that fails.
- A check in `salon.json` takes `run`, `reads`, `claims` and `landing` (`SalonJson.cs`),
  and anything else is refused.
- `Globs` (`Salon.Core`) matches paths against patterns.

## Decided

- 2026-12-03, the human: the paths are named for each check, as `"ignores"`. The owner
  does not decide whether checks run again; the rule does.

## The author's choices

- A check is carried from the last commit on the plan's branch where it passed, of the same
  kind (a landing's from a landing's, a branch's from a branch's), where that commit is an
  ancestor of the one to check and every path changed between them matches its `ignores`.
  A check given no `ignores` always runs. A check that failed is never carried.
- Carrying is recorded: the event says, for each check carried, the commit it passed at,
  and the changed paths are counted. `salon plan show` and the plan's summary say which
  checks were carried and from where, so a landing that ran nothing is not taken for one
  that ran.
- A task's checks of its merge into the plan's branch are not carried: its merge is what
  changed. SAL-PL-66 carries them where the task's own check step passed at an ancestor
  and every changed path is ignored.
- Which paths salon's own checks ignore is set in `salon.json` by hand, being protected
  from agents, once it is shown that no test reads them.
- Running failed checks again on the same commit is the user's move only. The owner and
  the Desk are not given it: where a check fails for nothing in the code, they say so and
  pass it up.

## Steps

- [x] [[a]] {by SAL-TK-117} A check in `salon.json` may give `"ignores"`, a list of path patterns; one
  that is not a list of non-empty strings is refused, with the right form. It is kept when
  `salon.json` is written back. Tests in `Salon.Core.Tests`.
- [ ] [[b]] {after a; dropped} The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
- [x] [[h]] {after a, f, g; by SAL-TK-124} The plan's branch and its landing carry a check. Before running checks on a commit, `PlanBranches` finds for each the last commit of the same kind it passed at, and the paths changed since; a check whose `ignores` match every one is not run and is recorded as carried from that commit. Where every check is carried nothing is run and no worktree is made; the gate is shown, or an approved landing lands, as after a pass. Tests in `Salon.Engine.Tests` with the simulated repository: a change only to ignored paths carries, one other path runs, a check without `ignores` runs, a failed check is not carried, and a base that is not an ancestor runs.
- [x] [[c]] {after h; by SAL-TK-128} It is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
- [x] [[f]] {by SAL-TK-118} A run overtaken is stopped. Checks run on the plan's branch, for a landing or
  after a taking in, are stopped as soon as the branch moves past the commit they check,
  their claim on the machine let go and their worktree removed, and the stop is recorded
  in the plan's log with the commit that moved it; the checks are then owed on the new
  commit as now. A task's checks of its merge are not stopped. Tests in
  `Salon.Engine.Tests`.
- [x] [[g]] {by SAL-TK-119} Failed checks are run again on asking. `salon plan recheck <address>`, and
  "Check again" on the page beside a check that failed on the plan's branch or for its
  landing, run the checks that failed on the commit they failed at, with no move of the
  repository's branch; it is recorded in the plan's log, and a pass ends the escalation
  as a pass after a taking in does. It is refused, with the reason, where no check has
  failed or the checks are already running. The escalation of a failed check names the
  command. Tests in `Salon.Engine.Tests` and `Salon.UI.Tests`.
- [x] [[d]] {after a, h, c, f, g; gate} What the plan built lands.
- [x] [[e]] {after d; human} Salon's own checks are given `ignores` in `salon.json`, for
  the paths under `docs/salon/` that no test reads, shown by a search of the tests. A
  commit of a plan document on `main` while a plan waits at a gate then carries its
  checks.
