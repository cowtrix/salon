---
task: 20261226-1532-reviewed
address: SAL-TK-929
workflow: reviewed
steps: SAL-PL-88c
stopped: reviewed
started: 2026-12-26T04:32:37Z
ended: 2026-12-26T05:06:29Z
branch: sal/tk-929
base: aee6e8cca94b5638587653419f5d1f226784afeb
tokens: 232615
by-model: claude-opus-5-6=62455, claude-sonnet-5-6=107705
budget: 0
---

# Task 20261226-1532-reviewed

## Task

> Why: when the user approves a change that adds a step to a running plan, the new step is written on the plan's own branch. The branch the plan lands into gets it only when a gate lands. A Desk proposal that waits on such a step is refused today.
>
> Start here:
> - `src/Salon.Engine/ProposalWaits.cs`, `OfPlan`: it reads one text, `OutsideMet.TextAt(repo, tip, ...)`, where `tip` is the commit of the branch the plan lands into. It uses that text for `document.Find(letter)`, for `GateCarrying` and for the human-step test. This is the read to change.
> - `src/Salon.Engine/CurrentPlans.cs`, the loop in `Read`: the rule to follow for when the plan's branch is the source (approved, `Branch` and `Document` in the log, not `PlanSideBySide.Ended(state)`), and for a document that is not on the branch. Do not change this file: step SAL-PL-88b does. Read the one plan the address names, not every plan, because the server asks `Due` and `Held` again and again.
> - `src/Salon.Engine/OutsideMet.cs`, `Holds`: it judges against the commit it is given. Keep giving it the landing branch's `tip`.
> - `src/Salon.Engine/DeskRoom.cs`, the call of `room._waits.StateOf(address)`: it refuses a proposal whose wait is `Unknown`, with "The proposal cannot wait on ...". It needs no change.
>
> Settled:
> - A plan that is not approved, has ended or was declined is read as today, with the same answers.
> - For an approved, unended plan, a branch that is gone or a document that is not on it gives `AwaitedStanding.Unknown` with the reason. Do not fall back to the landing branch's copy.
> - A step that is only on the plan's branch gives `NotDone`, also where it is ticked there.
>
> Tests, in the new `tests/Salon.Engine.Tests/ProposalWaitChangedPlanTests.cs`:
> - Copy `WithPlan`, `Land` and `Waits` of `ProposalWaitTests.cs`. `WithPlan(approved: true, into: "integration")` lets the two branches differ: commit the changed document, then `repo.MoveBranch(Plan.Branch, repo.Head())`, and `integration` stays behind.
> - Make the proposal through the Desk room's tool, as the theory in `DeskRoomTests.cs` with "cannot wait on TST-TK-9" does. `NoteDesk` in `DeskNoteToolTests.cs` is a small Desk over the simulated repository.
> - Cover: the proposal is accepted; the wait is not met before the gate lands and is met after the landing is in `integration`; a plan's branch that cannot be read gives unknown with the reason.
> - The existing `ProposalWaitTests` must pass unchanged.
>
> `docs/salon/manual/server.md`: the passage on a proposal's `after` begins "Where a proposal is approved, the Desk's log records its `PR` address". It says when a waiting proposal starts, and not where a step is looked up. If nothing else on the page says it, leave the page unchanged.
>
> The step's line, as the user approved it: **A wait reads the plan's current document.** A Desk's proposal may wait on a step that an approved change added to a running plan. `ProposalWaits.OfPlan` in `src/Salon.Engine/ProposalWaits.cs` finds the step, and the gate that carries it, in the document as the plan's branch has it, for a plan that is approved and has not ended, read as `CurrentPlans` reads it. Whether the wait is met is still judged on the branch the plan lands into (`OutsideMet.Holds`), so a step on the plan's branch alone is not met. Where the plan's branch cannot be read, the answer is unknown with the reason. A test with the simulated repository proposes through the Desk room's tool a wait on a step that exists only on the plan's branch. It catches the refusal "has no step", and a wait taken as met before the gate lands. `docs/salon/manual/server.md` says where the step of a wait is looked up, if it says so today.
>
> This is step SAL-PL-88c of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Desk's proposal can now wait on a step that an approved change added to a running plan. The build passes, and so do the 49 first-tier tests I selected, including the new ones and `ProposalWaitTests`, which I didn't change.  **The change** is in `ProposalWaits.OfPlan` (`src/Salon.Engine/ProposalWaits.cs`): - For a plan that is approved and has not ended, the step and its gate are now read from the document on the plan's branch, as `CurrentPlans` reads it. - If that branch is gone, or the document isn't on it, the answer is unknown with the reason. It doesn't fall back to the landing branch's copy. - Whether the wait is met is still judged on the branch the plan lands into. - Plans that are unapproved, ended or declined are read as before.  **Tests** are in the new `tests/Salon.Engine.Tests/ProposalWaitChangedPlanTests.cs`: - A proposal made through the Desk room's tool waits on a step that only the plan's branch has. It stays waiting even once that step is ticked there, and is due after the gate lands. - A missing branch and a missing document each give unknown.  I didn't run the new tests against the old code. By reading it, the first one would be refused there with "has no step".  **Files listed for the step but unchanged:** - `OutsideMet.cs` needed no change. - `docs/salon/manual/server.md` doesn't say where a wait's step is looked up, so I left it alone.  I ticked `SAL-PL-88c` in the plan. | 107705 | dbedd2c8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 124910 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,281 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 19, `build` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 6, `search_files` 8, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 19 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."

## Files reported changed

- `src/Salon.Engine/ProposalWaits.cs`
- `tests/Salon.Engine.Tests/ProposalWaitChangedPlanTests.cs`
