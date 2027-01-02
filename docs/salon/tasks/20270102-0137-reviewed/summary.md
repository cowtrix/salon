---
task: 20270102-0137-reviewed
address: SAL-TK-1313
workflow: reviewed
stopped: gate
started: 2027-01-01T14:37:14Z
ended: 2027-01-01T15:11:29Z
branch: sal/tk-1313
base: 71a5ec16424694b5e49d3cb2d83dcb7f86674121
tokens: 203441
by-model: claude-opus-5-6=54418, claude-sonnet-5-6=94605
budget: 0
---

# Task 20270102-0137-reviewed

## Task

> Refuse a Specialist's proposal whose workflow has a gate that goes to the Desk.
>
> DECIDED
>
> On 2027-01-02 the person was asked: "In a task that a Specialist proposed, what should a gate marked for the Desk (`goesTo`: `desk`) do? Today the card says the Desk reviews there, but the Desk is never told and only you can see the gate." They took "Refuse it": "A Specialist's proposal with such a gate is refused, whether the steps are assembled or the workflow is named, and the refusal says why. Every gate in its tasks comes to you directly. The Desk's turns stay as they are."
>
> WHAT IS THERE (from reading the code; nothing was run)
>
> - `ProposeTask` in `src/Salon.Engine/SpecialistRoom.cs` gets the steps from `DeskRoom.Assemble` (`assembled`) or `DeskRoom.ReadNamed` (`asRead`, which is kept also where the proposal does not keep `named`). Neither looks at who a gate goes to. `Step.GoesToDesk` in `src/Salon.Core/Workflow.cs` says it.
> - `Desk.GateStanding` in `src/Salon.Core/Desk.cs` gives the Desk a turn only for tasks the Desk dispatched, so for a Specialist's task the card (`ProposalView.razor`) and the steps' agents (`StepStanding.cs`) say something untrue.
> - `src/Salon.Core/Texts/specialist-assembling-gate.md` tells a Specialist: "Where `goesTo` is `desk` in a task that you propose, no agent gets a turn at the gate. Leave `goesTo` out."
>
> WHAT IS WANTED
>
> 1. `ProposeTask` refuses a workflow, assembled or named, with a step for which `GoesToDesk` is true. The refusal names the gate and says that in a Specialist's task every gate goes to the person. For assembled steps it says to leave `goesTo` out; for a named workflow, to choose another or to assemble one. Do it before the address is made, so that no proposal is recorded and no address is spent. `goesTo` of `user` is still taken.
> 2. `specialist-assembling-gate.md` says that salon refuses such a proposal.
>
> Leave as it is: the Desk's own proposals and the text the Desk is given, `GateStanding`, the card, proposals that are already recorded, and `start_task`.
>
> TESTS
>
> In `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`: an assembled workflow with an `approve` step in the middle that goes to `desk`, and a workflow file of the repository with such a gate, are each refused, record no proposal and spend no address. The same assembled steps without `goesTo` are taken. The first two are to fail on today's code. Change `The_standing_text_gives_the_workflows_and_territories_and_promises_no_turn_at_a_gate` only if the new words need it.
>
> This workflow cannot write `docs/`. In the account, give the one sentence that `docs/salon/manual/server.md`, "A Specialist proposes a task", needs on this refusal. No follow-up for the person is needed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: salon now refuses a Specialist's proposal if its workflow, assembled or named, has a gate that goes to the Desk.  **What changed** - **The check** (`src/Salon.Engine/SpecialistRoom.cs`): `ProposeTask` refuses before anything is recorded or an address is made. The refusal names the first such gate and says every gate goes to the person. For assembled steps it says to leave `goesTo` out. For a named workflow it says to choose another, or assemble one with `steps`. - **The Specialist's text** (`specialist-assembling-gate.md`): it now says salon refuses such a proposal, in both cases. - **Tests** (`SpecialistProposalTests.cs`): two new tests, one for assembled steps and one for a workflow file. The first also checks that the same steps without `goesTo` are taken.  The Desk's proposals and text, `GateStanding`, the card, recorded proposals and `start_task` are unchanged.  **Verification** - With the check switched off, both new tests failed because salon accepted the proposal. I then restored the check. - `SpecialistProposalTests` passed (33 tests), as did the selected `TextRulesTests`. - I didn't change the existing standing-text test; it still passes. - I didn't run the whole first tier; the `check` step does that. No live Specialist was run.  **For `docs/salon/manual/server.md`, "A Specialist proposes a task"** (this workflow can't write `docs/`):  > A proposal whose workflow, named or assembled, has a gate with `goesTo` of `desk` is refused and records nothing, as in a Specialist's task every gate goes to the person.  That section is also out of date: it still lists `steps` and `loops` as refused, but a Specialist can now assemble a workflow with them. | 94605 | 0c2c4395 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 108836 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,125 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 10, `test` 4
- review attempt 1: `read_file` 5, `search_files` 8, `build` 1, `test` 1

## Friction

- waited: 21 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.Core/Texts/specialist-assembling-gate.md`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`
