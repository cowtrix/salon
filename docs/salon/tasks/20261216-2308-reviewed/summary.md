---
task: 20261216-2308-reviewed
address: SAL-TK-494
workflow: reviewed
steps: SAL-PL-44h
stopped: reviewed
started: 2026-12-16T12:08:44Z
ended: 2026-12-16T12:32:55Z
branch: sal/tk-494
base: 355046005c3be25e82b2aad8911aef4e084f46e9
tokens: 385599
by-model: claude-opus-5-5=71726, claude-sonnet-5-5=242147
budget: 0
---

# Task 20261216-2308-reviewed

## Task

> Wanted: Salon collects, for each active Specialist, the committed changes and Salon events its listeners hear, as a durable batch of reasons for a later turn. Read docs/salon/plans/SAL-PL-44-scopes.md ("Decided": "Batch Salon events and committed Git changes"; choice 3 with its event table).
>
> Already built: matching and local listener edits (Salon.Core/SpecialistListening.cs, Salon.Engine/SpecialistListeners.cs), activation and effective grant (Salon.Engine/SpecialistActivations.cs), task attribution to a Specialist (SAL-PL-44f), and "Listeners" in docs/salon/manual/server.md. Feed matching through these.
>
> - Read task outcomes from Salon's records and committed revisions through the source control abstraction (IRepository has PathsChanged). Extend the abstraction, both adapters and their contract tests only where needed. Follow the branch checked out in the main checkout. Uncommitted edits never count.
> - Activating takes an explicit inventory (branch and revision) as the baseline, so nothing before it is an event. Keep a durable cursor and batch per Specialist on this machine.
> - Changes made outside Salon count, including several commits between looks and changes while Salon was not running. A rename out of the watched paths is heard. Looking again at the same state adds nothing.
> - On a branch switch or a lost baseline, ask for a fresh baseline; never treat the whole tree as new.
> - A landing of the Specialist's own task counts once, through the task outcome, even where paths match.
> - Each reason keeps its matching rule and evidence. A later turn (SAL-PL-44q) needs to take all pending reasons at once, leave later arrivals for the next, and mark what was handled; a crash must neither lose nor repeat them. Events stay pending while paused or over a limit.
> - Provide a preview and a manual rescan as engine operations, neither running a model nor spending. A preview consumes nothing, and also works for a committed definition not yet activated, since the matches are to be seen before paid turns are enabled. No turns, dispatch, page or commands here.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with simulated source control, cover each case above: offline changes, multiple commits, a rename out of scope, repeated looks, own-task and path matches for one landing, a branch switch, a missing baseline, uncommitted edits, and a preview before activation. Update docs/salon/manual/server.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Collect committed changes and events.** In Salon.Engine read Salon outcomes and committed revisions through the source control abstraction. Extend both adapters and their contract tests only where needed. Keep a durable per-Specialist cursor and batch of reasons. Start from the activation inventory. Cover changes made while offline, multiple commits between looks, a rename out of scope, repeated observations, own-task and path matches for the same landing, a branch switch and a missing baseline. Exclude uncommitted edits. Provide a preview and manual rescan without running a model. Update manual/server.md.
>
> This is step SAL-PL-44h of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now collects what each active Specialist's listeners hear and keeps it as a durable batch of reasons for a later turn. I've ticked `SAL-PL-44h`.  **What it does** - Activating records the checked-out branch and commit as the baseline, and gives one "activated" reason. - It picks up committed changes commit by commit, including those made while Salon was not running, and renames out of watched paths. - The Specialist's own tasks are reported through their outcomes, so their landings aren't counted again as file changes. - A branch switch or lost baseline asks for a fresh one. - The engine can now preview, rescan, take a new baseline, take a batch and mark it handled. None of these runs a model, and there is no page or command for them yet. - `docs/salon/manual/server.md` describes it. No source control adapter needed changing.  **Checks** The 13 new tests and the related Specialist and architecture tests passed, and the build succeeds. I didn't run the whole suite, and nothing was run against real Git.  **Limits** - **Person's messages:** these aren't collected, because there is no way to send a Specialist a message yet. - **Spending limits:** taking a batch refuses a paused Specialist but doesn't check spending limits. The turn step (`SAL-PL-44q`) has to check them first. - **Merge commits:** if one merge brings in the Specialist's own landing plus another change to the same file, that file isn't reported as a change. - **Earlier activations:** a Specialist activated before this change needs a fresh baseline, and its earlier task events will count as already seen. | 242147 | c91fad8d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Every case the task names is covered and passes   I read the whole diff, `SpecialistActivations.Holding`/`Under`, `SpecialistListening.Match` and the git adapter's `Log` (`--first-parent`) and `PathsChanged` (`--no-renames`). `SpecialistEventsTests` covers the activation baseline, several commits between looks with a fresh `SpecialistEvents` each time (this is also the offline case, since nothing is held in memory), a rename out of the watched paths, repeated rescans, an own task that lands as a merge beside another commit to a watched path (approved and declined), a branch switch then a fresh baseline, a baseline that left the history, a missing inbox, uncommitted edits, a preview before activation that writes no file, a preview that leaves changes for the rescan, taking a batch with crash-like redelivery and later arrivals, and a paused Specialist. The 21 tests of `SpecialistEventsTests` and `SpecialistActivationsTests` pass here. Each reason keeps its `ListenerRule` and its evidence (assignment, paths, task, revision). The cursor and the new reasons are written together under the activations lock, and `Rescan` retries if another look came between. `Take` hands out the same batch until `Handled`, so a crash neither loses nor repeats a reason. No source control adapter changed, which the step allows. - note: The uncommitted-edits test would pass whatever the code did   `Uncommitted_edits_are_not_heard` cannot fail: nothing in `SpecialistEvents` reads the working tree. The task asks for the case by name, so I don't fail the change for it. Under AGENTS.md it holds nothing on its own. - note: Take does not check spending limits; SAL-PL-44q must   `SpecialistEvents.Take` refuses a paused Specialist, or one with no effective grant. It does not check the spending limits. The reasons stay pending either way: a batch that is taken but not handled is given again. So the task's 'stay pending while … over a limit' holds as long as the turn step (`SAL-PL-44q`) checks both limits before it calls `Take` or acts on the batch. `server.md` says so, and the author reported it. - follow-up: The walk runs one git process per commit, more per landing   `Changes` calls `IsAncestor` once per log entry, and again when the page size doubles. Each kept commit then costs `PathsChanged` plus an `IsAncestor` for each own task that landed. A long run of commits made while salon was not running means thousands of git processes in one rescan. That is correct but slow. A source control call that lists first-parent commits with their changed paths would cut it down. - follow-up: Untested: fast-forward own landing and the shared-file merge   The own-task test covers only a landing that is a merge. The branch that skips a fast-forwarded own task's commits on the first-parent chain (`IsAncestor(commit, Head) && !IsAncestor(commit, Base)`) has no test. Neither has the case the author reports and documents: one merge brings in the own landing and another change to the same file, and that file is left out. - note: A person's messages are not collected yet   The intrinsic `message` listener hears nothing yet, because there is no way to send a Specialist a message. The task's scope is committed changes and Salon events, and `server.md` says this, so it is no gap of this step. | 143452 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,028 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 31, `list_files` 2, `build` 3, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Every case the task names is covered and passes   I read the whole diff, `SpecialistActivations.Holding`/`Under`, `SpecialistListening.Match` and the git adapter's `Log` (`--first-parent`) and `PathsChanged` (`--no-renames`). `SpecialistEventsTests` covers the activation baseline, several commits between looks with a fresh `SpecialistEvents` each time (this is also the offline case, since nothing is held in memory), a rename out of the watched paths, repeated rescans, an own task that lands as a merge beside another commit to a watched path (approved and declined), a branch switch then a fresh baseline, a baseline that left the history, a missing inbox, uncommitted edits, a preview before activation that writes no file, a preview that leaves changes for the rescan, taking a batch with crash-like redelivery and later arrivals, and a paused Specialist. The 21 tests of `SpecialistEventsTests` and `SpecialistActivationsTests` pass here. Each reason keeps its `ListenerRule` and its evidence (assignment, paths, task, revision). The cursor and the new reasons are written together under the activations lock, and `Rescan` retries if another look came between. `Take` hands out the same batch until `Handled`, so a crash neither loses nor repeats a reason. No source control adapter changed, which the step allows. - note: The uncommitted-edits test would pass whatever the code did   `Uncommitted_edits_are_not_heard` cannot fail: nothing in `SpecialistEvents` reads the working tree. The task asks for the case by name, so I don't fail the change for it. Under AGENTS.md it holds nothing on its own. - note: Take does not check spending limits; SAL-PL-44q must   `SpecialistEvents.Take` refuses a paused Specialist, or one with no effective grant. It does not check the spending limits. The reasons stay pending either way: a batch that is taken but not handled is given again. So the task's 'stay pending while … over a limit' holds as long as the turn step (`SAL-PL-44q`) checks both limits before it calls `Take` or acts on the batch. `server.md` says so, and the author reported it. - follow-up: The walk runs one git process per commit, more per landing   `Changes` calls `IsAncestor` once per log entry, and again when the page size doubles. Each kept commit then costs `PathsChanged` plus an `IsAncestor` for each own task that landed. A long run of commits made while salon was not running means thousands of git processes in one rescan. That is correct but slow. A source control call that lists first-parent commits with their changed paths would cut it down. - follow-up: Untested: fast-forward own landing and the shared-file merge   The own-task test covers only a landing that is a merge. The branch that skips a fast-forwarded own task's commits on the first-parent chain (`IsAncestor(commit, Head) && !IsAncestor(commit, Base)`) has no test. Neither has the case the author reports and documents: one merge brings in the own landing and another change to the same file, and that file is left out. - note: A person's messages are not collected yet   The intrinsic `message` listener hears nothing yet, because there is no way to send a Specialist a message. The task's scope is committed changes and Salon events, and `server.md` says this, so it is no gap of this step."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
