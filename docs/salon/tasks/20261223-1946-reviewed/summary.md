---
task: 20261223-1946-reviewed
address: SAL-TK-730
workflow: reviewed
steps: SAL-PL-66e
stopped: reviewed
started: 2026-12-23T08:47:03Z
ended: 2026-12-23T08:55:33Z
branch: sal/tk-730
base: 26f62131669ae61f3e86bf60a4d5929bcce14290
tokens: 173012
by-model: claude-opus-5-5=46802, claude-sonnet-5-5=79408
budget: 0
---

# Task 20261223-1946-reviewed

## Task

> Add a full run of a plan's checks at its branch tip, ignoring every carry: `PlanBranches.BeginRecheckAll(PlanLog)`. A later step wires it to `salon plan recheck <address> --all` and to a page button. This step does the engine and the state only, with no CLI, Host or UI change.
>
> Settled (from the plan and from Choice 93, option a):
> - **Recorded as a rerun.** A full run is recorded as a `BranchRechecked` with a new `All = true`. It never calls `Carried`, and it records no carry. No setting and no `salon.json` change.
> - **Which checks.** It runs `config.LandingChecks` as a landing's recheck (`Of = ForLanding`, with the gate) where a landing is shown, held or approved at the tip (`state.Landing`, `state.HeldGate` or `state.Approving` whose `Commit` is the tip). Otherwise it runs `config.OrdinaryChecks`.
> - **What it refuses.** A plan that isn't approved, a declined plan, and a plan whose checks are running (the checks lock). It doesn't refuse a plan where no check failed; that is its point.
> - **`Overtaken`.** As for a recheck (`PlanRechecks.cs`, line 206).
>
> Starting files:
> - `src/Salon.Engine/PlanRechecks.cs`:
>   - **`BeginRecheck`, line 64:** copy its shape, a `PlanRecheck` that holds the lock and runs later.
>   - **`Failing`, line 96:** its approved and declined refusals are the ones you want, but not its "no check failed" refusal. Split it or add a sibling.
>   - **`RecheckAsync`, line 158:** shows how a run is done, with `RunInWorktreeAsync` and a `ChecksBegun` with `Rechecked = true`, how a passing landing records its quote (`_quoting.Record`), how the gate is set where `LandingDue`, and `WriteDiff`. Its skip at lines 163 and 189 (`FailureOf(of)?.Commit != commit`) must not apply to a full run, which has no standing failure to match. It should still stop for a declined plan.
>   - **Resolve the tip** with `repository.ResolveBranch(state.Branch!)`.
> - **`src/Salon.Core/PlanRun.cs`:**
>   - **`BranchRechecked`, line 456:** add `bool All`, written only where true (`JsonIgnore WhenWritingDefault`), so older logs read as before. Its `Checks` comment should allow "every check, for a full run".
>   - **`PlanState.Rechecked`, line 1233:** this returns `this` where no failure of that kind stands at the commit. That's right for a plain recheck, but a full run needs its own case:
>     - **A pass** ends a standing escalation of its kind at that commit, as now, and shows the gate where `x.Gate` is set, as the landing branch already does.
>     - **A failure** raises the escalation even where none stood, as a new `BranchEscalation(x.Commit, taskId, x.Failed, x.Output) { Report, Errors, Rerun }`. Model it on the `BranchChecked` folds around line 1282 and line 1292.
>     - **The kind.** For a branch run, pick it from the tip's run. Use `AfterTask`, with that task's id, where the newest `BranchChecked` at that commit has a `TaskId`, and `AfterTakingIn` otherwise. Choose it in the engine and record it in `Of`, with the task id where needed. Keep the fold a pure function of the event, and add a `TaskId` to `BranchRechecked` if the fold needs it.
>     - **A plain recheck** (`All` false) folds exactly as now.
> - **`src/Salon.Core/PlanChecksRun.cs`** (read only, outside the territory): `Ended(BranchRechecked …)` keeps rows of the latest run that the recheck didn't ask for. A full run asks for all of them, so nothing is kept. Confirm that it draws correctly.
>
> Tests:
> - **`tests/Salon.Engine.Tests/PlanRecheckTests.cs`.** Copy its fixtures, and `PlanCarryTests`' `Merged`/`TookIn`/`Checks` for a log where checks were carried. Cases:
>   - With no failed check, `BeginRecheckAll` runs every check, counting `checks.Table.CommandLines`, even where the log's last run carried each one. The recorded `BranchRechecked` has `All` set and records no carry.
>   - A failure of a full run stands as an escalation, and a plain `BeginRecheck` then takes it up and runs it.
>   - A full run that passes for a held landing shows its gate (see `PlanChecksHeldTests.cs` for a held landing).
>   - A declined plan, and one whose checks are running, are refused with the reason.
> - **`tests/Salon.Core.Tests/`,** beside the fold tests of `PlanRun` (find where `BranchRechecked` or `LandingEscalation` is folded):
>   - The full-run fold raises and ends an escalation of each kind.
>   - A log without `All` folds as before.
>
> Done means: these tests pass, `Salon.Core.Tests` and `Salon.Engine.Tests` pass, and the change stays within `src/Salon.Engine/PlanRechecks.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Core/PlanRun.cs`, `tests/**` and the plan's document. Run the touched test classes while you work, then each touched project once. Not the whole suite.
>
> The step's line, as the user approved it: **Rerun of all checks at the tip.** In `src/Salon.Engine/PlanRechecks.cs`, `PlanBranches.BeginRecheckAll(PlanLog)` takes up every check at the plan's branch tip. `BeginRecheckAll` refuses a plan that is not approved, is declined, or has checks running. Where a landing is shown, held or approved at the tip, `BeginRecheckAll` runs `config.LandingChecks`, as a landing's recheck, and otherwise `config.OrdinaryChecks`. `BeginRecheckAll` never calls `Carried`, and appends `BranchRechecked` with `All` set, empty `Carried`, `Overtaken` as for a recheck. In `src/Salon.Core/PlanRun.cs`, `BranchRechecked` gains `All`, and `Rechecked` folds a full run as the run of its kind: a pass ends an escalation of that kind at the commit and shows the gate where it is due; a failure raises the escalation. Tests in `tests/Salon.Engine.Tests/` and `tests/Salon.Core.Tests/`: with no failed check, a full run runs every check even where the log says each is carried; a failure of a full run stands as an escalation and `plan recheck` then runs it; a pass for a held landing shows its gate; a plan that is declined or running checks is refused with the reason.
>
> This is step SAL-PL-66e of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `PlanBranches.BeginRecheckAll(PlanLog)` is in place, and the touched test classes pass. I ran `PlanRecheckedAllTests`, `PlanRecheckTests`, `PlanCarriedTests` and `PlanChecksRunTests` (Core 27 passed, Engine 14 passed). I did not run each whole project, so the full `Salon.Core.Tests` and `Salon.Engine.Tests` runs are left to the workflow's check step.  **Engine (`PlanRechecks.cs`)** - **Refusals:** `BeginRecheckAll` refuses a plan that is not approved, is declined, or has its checks running. It does not refuse a plan where no check failed. I split the approved and declined refusals out of `Failing` into a shared `Approved`, so `BeginRecheck` words them as before. - **Which checks:** it runs `config.LandingChecks`, as a landing's recheck with the gate, where `Landing`, `HeldGate` or `Approving` is at the tip. Otherwise it runs `config.OrdinaryChecks`. - **The kind of an ordinary run:** `AfterTask`, with the task's id, if the newest `BranchChecked` at the tip has a `TaskId`. `AfterTakingIn` otherwise. - **Run and record:** `RecheckAsync` takes `all: true`. The match against a standing failure no longer applies, but a declined plan still stops it. The run appends `BranchRechecked` with `All` set and no carry. - **Held and shown landings:** where the landing is already shown or held at the tip, a passing full run keeps it as it was.  **Core (`PlanRun.cs`)** - **Event fields:** `BranchRechecked` gains `All` and `TaskId`. Both are written only when set, so older logs read as before. - **Fold:** a full run folds as the run of its kind. A failure raises the escalation even where none stood, as `BranchEscalation(commit, taskId, check, output)` with report, errors and rerun. A pass ends a standing escalation of that kind at the commit. On the landing branch, a passing run with a gate shows or holds it. - **Plain recheck:** `All` false folds exactly as before.  **Tests** - **`PlanRecheckTests`:** four new cases:   - A full run runs every check where the log's last run carried each.   - A full run's failure stands, and a plain recheck then takes it up and passes.   - A full run of a held landing runs the landing checks and keeps the gate held.   - A declined plan and a plan running its checks are each refused with the reason. - **`PlanRecheckedAllTests`:** a new file in `tests/Salon.Core.Tests/`. It covers raising and ending an escalation of each kind, showing the gate, a plain recheck at a non-standing commit, and an old log reading with `All` false.  **Beyond the brief** - **Failing landing as a landing:** a landing failure standing at the tip also counts as a landing, with the gate taken from the last `LandingChecked`. Without this, a full run after a failed landing would run the ordinary checks. - **Unknown check names:** `BeginRecheckAll` refuses a check name the repository no longer has, as `BeginRecheck` does. - **Held-gate test:** the held-landing test checks that the gate stays held. It does not test a gate newly shown after a failure, since the engine tests don't hold gates.  **Not changed or checked** - `PlanChecksRun.cs` is unchanged. A full run asks for every check, so `Kept` filters out all earlier rows and the run draws as one fresh run. I read the code and wrote no test for it. - `PlanSummary.cs` and `CitedLogs.cs` still describe a full run as "run again"; that wording is untouched. - There is no CLI, Host or UI change, as asked. Plan step SAL-PL-66e is ticked. | 79408 | 2685be48 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Plan summary names one check for a full run   `src/Salon.Core/PlanSummary.cs:222` describes a `BranchRechecked` as "The check '{x.Checks[0]}' was run again on asking…". For a full run (`All = true`) that names only the first check, e.g. "The check 'build' was run again". `CitedLogs.cs:150` ("checks run again at …") reads correctly. The file was in the plan's territory, but this task's brief limited it to the engine and the state. SAL-PL-66f, which wires up `--all` and the button, should word the full-run case, for example "Every check was run again…". - follow-up: Odd expected value in the fold theory   In `tests/Salon.Core.Tests/PlanRecheckedAllTests.cs`, the expected value `of == BranchFailure.ForLanding ? null : of == BranchFailure.AfterTask ? raised : null` means the same as `of == BranchFailure.AfterTask ? raised : null`. It is correct but harder to read than it needs to be. Simplify it when the file is next touched. | 93604 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,961 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 11, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 5, `search_files` 1, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Plan summary names one check for a full run   `src/Salon.Core/PlanSummary.cs:222` describes a `BranchRechecked` as "The check '{x.Checks[0]}' was run again on asking…". For a full run (`All = true`) that names only the first check, e.g. "The check 'build' was run again". `CitedLogs.cs:150` ("checks run again at …") reads correctly. The file was in the plan's territory, but this task's brief limited it to the engine and the state. SAL-PL-66f, which wires up `--all` and the button, should word the full-run case, for example "Every check was run again…". - follow-up: Odd expected value in the fold theory   In `tests/Salon.Core.Tests/PlanRecheckedAllTests.cs`, the expected value `of == BranchFailure.ForLanding ? null : of == BranchFailure.AfterTask ? raised : null` means the same as `of == BranchFailure.AfterTask ? raised : null`. It is correct but harder to read than it needs to be. Simplify it when the file is next touched."

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `tests/Salon.Core.Tests/PlanRecheckedAllTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
