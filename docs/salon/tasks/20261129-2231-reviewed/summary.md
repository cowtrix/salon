---
task: 20261129-2231-reviewed
address: SAL-TK-76
workflow: reviewed
stopped: gate
started: 2026-11-29T11:31:36Z
ended: 2026-11-29T11:37:44Z
branch: sal/tk-76
base: c93447b2b59481ae0a0e8f12c4992b9ec11f300c
tokens: 650255
budget: 0
---

# Task 20261129-2231-reviewed

## Task

> Do step R1 of docs/salon/plans/rights_plan.md ("The registry"). Read the plan's "What the code shows", "Proposed shape" item 1 and the R1 step first. Read each code location it cites yourself before relying on it. Line numbers may have moved.
>
> Wanted: a registry of rights in Salon.Core (new file Rights.cs, no I/O). It holds the four existing abilities: `write` (territories), `checks` (build, test, report), `name` (the naming tool) and `give-up` (cannot_do). Each has a name and what it lets a step do. Reading and writing the step's own worktree stay the baseline and are not rights. Make the StepTools constructor (StepTools.cs) and the caller in Driver.RunOnProviderAsync (around Driver.cs:873-884) read the registry, so the rules for which tools a step is offered live in one place.
>
> Behaviour must not change. Done when a test shows the set of tool names offered is identical to before for every built-in workflow and every step kind. That covers: an author that writes only under docs/ gets no checks, a verifier of only such authors gets none, naming is offered only on the first provider step of the first attempt of an unnamed task, and cannot_do is offered only to authors. Include a case for an assembled workflow.
>
> Do not add `fetch`, `search`, a `rights` section in salon.json, or a Step.Rights field. Those are later steps (R2 onward). Write only under src/ and tests/. Put tests in the first tier (no marks for process, slow or live). In your closing account, name any member you could not find or that differs from what the plan says.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: R1 is done. The registry is in `src/Salon.Core/Rights.cs`, and `StepTools` and `Driver` now read it. The build has 0 warnings and 0 errors. I ran `RightsTests`, `ToolsTests` and `TestTierTests`, and all 39 pass.  **What changed** - **Registry:** `Right(Name, Lets)` and `Rights` hold the four rights: `write`, `checks`, `name` and `give-up`. They are in `Rights.All`, each with a name and what it lets a step do. The rules for which tools a step is offered live here:   - `Rights.ChecksOffered` wraps the existing `ToolCommands.OfferedTo`.   - `Rights.NamingOffered` holds the rule that was inline in the driver.   - `Rights.Held` and `Rights.ToolsOf` work out the offered tool names. `write` holds no tool of salon's. - **`StepTools.cs`:** the constructor sets `Names` with `Rights.ToolsOf`. I kept its `naming` and `commands` parameters so the four existing test call sites compile unchanged. - **`Driver.cs`:** `Driver.RunOnProviderAsync` takes `naming` from `Rights.NamingOffered` and `commands` from `Rights.ChecksOffered`. - **Tests:** `tests/Salon.Engine.Tests/RightsTests.cs` is first tier. It copies the old rule into the test and compares it with the registry for every step of every built-in workflow (`direct`, `light`, `reviewed`, `docs`) and one assembled workflow. It does this for attempts 1 and 2, with the task named and unnamed. Separate cases check:   - docs-only authors and their verifiers get no checks;   - naming is offered only on the first provider step of the first attempt of an unnamed task;   - `cannot_do` goes only to authors;   - the registry holds the four rights.  I did not run the whole first tier, only those three test classes.  **Members that differ from the plan** - Every member the plan cites exists. The plan's line numbers had moved only slightly: the `StepTools` constructor, `Driver.cs:873-884` and `ToolCommands.OfferedTo` were all found. - The plan lists three places where these rules are computed, including `Assembly.ScopeOf`. I found no `ScopeOf` in `Assembly.cs`, and I did not touch the assembly code. `ToolCommands.OfferedTo` and `Available` still exist, and the registry calls them. The `write` right is only a name and description for now, not wired into scope computation. - `StepTools.CallAsync` still checks `_naming` and `_commands` directly when it refuses a call. The plan did not ask for that to change in R1. | 526882 (455317 cached) | 9ab56dcb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does what R1 asks without changing behaviour. `src/Salon.Core/Rights.cs` holds the four rights (`write`, `checks`, `name`, `give-up`), each with a name and a `Lets` description, and does no I/O. `StepTools` now takes its tool names from `Rights.ToolsOf`, and `Driver.RunOnProviderAsync` uses `Rights.NamingOffered` and `Rights.ChecksOffered`. For every input, `ToolsOf` gives the same names in the same order as the old expression (checks first, then `name_task`, then `cannot_do`). - `tests/Salon.Engine.Tests/RightsTests.cs` compares the new result with a copy of the old rule for every step of every built-in workflow and of an assembled one. It covers attempts 1 and 2, named and unnamed tasks, and has separate cases for docs-only authors and their verifiers, naming, `cannot_do`, and the registry's contents. The tests carry no tier mark, so they run in the first tier. The build and test checks both passed. - Minor: the checks rule still lives in `ToolCommands.OfferedTo`, which `Rights.ChecksOffered` just calls. Also, `StepTools.Refused` (StepTools.cs:456) still checks for an author step on its own instead of going through the registry. Neither changes behaviour and both are acceptable for R1, but the rule is not yet fully in one place. - Minor: the `write` right is added to the held list but offers no tool and nothing reads it yet. This matches the task, since territories enforcement stays where it is until a later step. | 123373 (96906 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1

## Files reported changed

- `src/Salon.Core/Rights.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
