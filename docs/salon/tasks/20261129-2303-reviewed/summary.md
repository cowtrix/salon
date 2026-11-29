---
task: 20261129-2303-reviewed
address: SAL-TK-79
workflow: reviewed
stopped: gate
started: 2026-11-29T12:03:29Z
ended: 2026-11-29T12:11:02Z
branch: sal/tk-79
base: 94471fba1e63ad0c6c907a5dc4c4e316e9761ed1
tokens: 149724
budget: 0
---

# Task 20261129-2303-reviewed

## Task

> Do step R3 of docs/salon/plans/rights_plan.md ("A step carries rights"). Read the plan's Decided section, Proposed shape items 3 and 4, "Cost and fit" and the R3 step first. Read each code location it cites yourself: Workflow.cs (Step, how Territories and GoesTo are serialised only when set), SalonJson.cs (AssembledStepGives, ParseAssembled), SalonConfig.cs (Preflight.Check), Assembly.cs (Build, Hold), Validator.cs. R1 (src/Salon.Core/Rights.cs, the registry) and R2 (the `rights` section of SalonConfig, read, validated and written back) have merged; use them.
>
> Wanted:
> - `Step.Rights`: the rights a step is granted, each with its parameters (for `web-read`, its `hosts`: a list of hosts, or `any`). Written to a workflow file only when set, so older files read as before.
> - `AssembledStepGives` gains a key for it, so the Desk can name rights in an assembled step.
> - `Assembly.Hold` and `Preflight.Check` refuse, with the reason, a right the repository does not offer, hosts that are not a subset of the offered list, and `any` unless the repository offers it. A narrower list is accepted. A proposal never widens.
> - `Assembly.Build` keeps rights only on authors, as it does territories. Decide what happens to rights named on a non-author, and refuse it as `Hold` refuses territories there.
> - Validator rule SAL010: a step that is not a provider step holds no right. Look at how the existing rules are numbered and tested, and update any test that lists the rules.
>
> Done when tests show: an unoffered right named by the Desk is refused with the reason; a host off the offered list is refused; a narrower list is accepted; `any` is refused while not offered; a step with no rights serialises exactly as before; a step with rights round-trips.
>
> Do not add the fetch or search tools, grant events, or the preview. Those are R4 onward. Write only under src/ and tests/, in the first tier. In your closing account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step R3 is implemented. The first-tier tests I ran at the end pass: 59 in `AssemblyTests` and the new `StepRightsTests`. I did not re-run the whole suite after the last fix, which was one test's pinned key list.  **What changed** - **`Step.Rights`** (`Workflow.cs`) is a list of `StepRight { Name, Hosts?, Any }`. It is written only when set, so a step with no rights serialises exactly as before. A step with rights round-trips. - **`AssembledStepGives`** has the key `rights`. `ParseWorkflow` also refuses a null right, name or host. - **`Rights.Refusals(step, config)`** (`Rights.cs`) holds the offered-or-not rules. `Assembly.Hold` and `Preflight.Check` both call it, so they refuse the same things with a reason:   - a right the repository doesn't offer   - a host not in the offered list (case-insensitive)   - `any` while the repository doesn't offer it   - `any` together with hosts   - a `web-read` grant with neither hosts nor `any`   - a right named twice   - hosts given to `search`    A narrower list is accepted. - **Rights on a non-author:** `Build` keeps rights only on authors, as it does territories, but keeps what a non-author named until `Hold` has run. `Hold` then refuses it: "writes nothing, and may not be granted rights". So a verifier's rights are refused, not dropped. - **SAL010** (`Validator.RightOnNonProviderStep`) fires for a Check or HumanGate step that holds a right. No existing test listed the rules, but `AssembledStepGives` appears in a pinned message in `AssemblyTests`, which I updated to include `rights`. - **Tests:** `tests/Salon.Core.Tests/StepRightsTests.cs` covers each "done when" case.  **Where this differs from the plan** - **`Any` is a bool, not a string.** The plan says `hosts` is "a list of hosts, or `any`". I made `Any` a separate bool beside `Hosts`, as `WebReadConfig` has it. That is why "both" and "neither" are refusals. A literal `"any"` in the list would also pass R2's plain-host check and could be mistaken for a host. - **`PreflightCode.RightNotOffered`** is new. In `Setup.Require` it maps to `SetupError.WorkflowInvalid`, a change outside the files the plan lists. Without it, a right refusal would fall through to the `VerifierSharesModel` default. - **`Build` drops an empty `rights: []`** on an author rather than keeping an empty list, so it serialises as before. - **Hosts are accepted as given.** The step's `Hosts` keep the casing the Desk wrote, for example `GitHub.com`. Matching ignores case, but nothing lowercases them.  I did not add the fetch or search tools, grant events or the preview. | 105100 | 3136a3e6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Step.Rights (src/Salon.Core/Workflow.cs) is an IReadOnlyList<StepRight> marked WhenWritingNull. StepRight writes Hosts only when set and Any only when true. A step with no rights therefore serialises as before; the test checks this both after Build and for a hand-built Step. - Plan difference the author should name: `any` is a separate boolean on StepRight, not `hosts: "any"`. This matches R2's WebReadConfig (Hosts plus an Any flag). A grant that gives both, or neither, is refused. - AssembledStepGives (SalonJson.cs) now includes `rights`, and the AssemblyTests message listing the allowed keys was updated to match. ParseWorkflow refuses a null right, a null name or a null host. - Rights.Refusals (Rights.cs) is called by both Assembly.Hold and Preflight.Check, so the two give the same answer. It refuses: a right the repository doesn't offer, with what it does offer; each host off the offered list, matched without regard to case, listing the offered hosts; `any` while the repository doesn't offer it; a right given twice; and `search` given hosts. A narrower list is accepted. It adds PreflightCode.RightNotOffered, which Setup.cs maps to WorkflowInvalid. - Assembly.Build runs Hold on the steps before stripping anything, so rights named on a non-author reach Hold and are refused ('writes nothing, and may not be granted rights'), the same way territories are. The workflow it returns keeps rights only on authors. This follows plan decision (n) that a verifier holds no right. - SAL010 (Validator.RightOnNonProviderStep) flags any step that doesn't run on the provider and holds rights. A test covers a check step and a gate. No existing test lists the rules, so none needed updating. - New StepRightsTests cover every required case: an unoffered right is refused with the reason; a host off the list is refused; a narrower list is accepted by Build, Hold and Preflight; `any` is refused while not offered and accepted once offered; a step with no rights serialises as before; a step with rights round-trips. They run in the first tier and start no process. The change touches only src/ and tests/, and nothing from R4 onward was added. - Minor, not blocking: Preflight.Check alone does not refuse rights on a verifier in a named (non-assembled) workflow, because only Hold refuses non-authors. The task asked for that refusal only in Build and Hold. R4 and R5 should keep in mind that a named workflow could reach the driver with a right on a verifier. | 44624 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `test` 3

## Files reported changed

- `src/Salon.Core/Assembly.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/Validator.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/Setup.cs`
- `tests/Salon.Core.Tests/AssemblyTests.cs`
- `tests/Salon.Core.Tests/StepRightsTests.cs`
