---
task: 20261217-0004-reviewed
address: SAL-TK-496
workflow: reviewed
steps: SAL-PL-44k
stopped: reviewed
started: 2026-12-16T13:04:18Z
ended: 2026-12-16T13:46:15Z
branch: sal/tk-496
base: 5e31cbfa7cb4d23ce6972c3424527bbf012f4d9d
tokens: 495126
by-model: claude-opus-5-5=65770, claude-sonnet-5-5=363586
budget: 0
---

# Task 20261217-0004-reviewed

## Task

> Wanted: Salon gives concept (`CN`) addresses to the tasks whose workflow may write a new concept. Read docs/salon/concepts/SAL-CN-1-address.md (today nothing in salon asks for a CN address, see "Addresses of concepts") and, in docs/salon/plans/SAL-PL-44-scopes.md, "Decided": "One allocator per clone, through the main checkout" and "The workflow determines which addresses may be requested", and the new-concept paragraph under choice 2.
>
> - Every request goes through Catalogue.Mint (Salon.Engine/Catalogue.cs) on the main checkout's catalogue, whichever branch is checked out there, also from tasks in linked worktrees. Task, proposal and plan allocation stay as they are (Driver.cs, PlanAddressing.cs, DeskRoom.cs).
> - Which kinds a task may request follows from its validated workflow, with no further permission layer: a docs task may get CN for a new concept, a planning task PL for a new plan. Check the workflow, and the territory it writes in, before allocating: a PL request through docs is refused and spends no number.
> - SAL-PL-44n will dispatch for a Specialist and ask for a CN as it starts a docs task, so a start must be able to carry the request. Record each issued address on the task, give it to the writer, and keep it across retries, resumes and restarts instead of minting again, also after an interruption between minting and recording where that can be recovered.
> - A change to an existing concept uses its address and requests nothing. An address grants no write access, and no agent edits the catalogue.
> - An address is issued even when committing catalogue.json fails (Catalogue.LeftUncommitted): handle that.
>
> Done when tests under the matching tests/Salon.*.Tests projects, with simulated source control and providers, show concurrent requests from linked branches getting different numbers, recovery and retries keeping one address, an existing concept edit requesting none, and a PL request through docs refused before allocation. Update docs/salon/concepts/SAL-CN-1-address.md and docs/salon/manual/workflows.md. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Allocate workflow addresses.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp bind requests to validated workflow capabilities. Use Catalogue.Mint in the main checkout for new concepts, retain existing task and plan allocation, record each issued address on the task and supply the address to the writer. Test concurrent requests from linked branches, recovery and retries, an existing concept edit and a refused PL request through docs before allocation. Update SAL-CN-1 and manual/workflows.md.
>
> This is step SAL-PL-44k of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-44k` is built and ticked: salon now gives a `CN` address to tasks whose workflow may write a new concept. The last build passed, and the last selected test run had 82 passes and no failures. I didn't run the whole suite.  **What it does** - A start can carry the request (`TaskOptions.NewAddress`), or a writing step can ask with the new `request_address` tool. - The number comes from `Catalogue.Mint` on the main checkout. It's recorded on the task, given to the writer, and reused on retries and resumes. - A disallowed request, such as `PL` through docs, is refused before any number is spent. - Changing an existing concept spends no number. - `SAL-CN-1` and the workflows manual describe this.  I also added `request_address` to the expected tool lists in three existing test files.  **Limits** - A task gets only one new-concept address, even if it writes two new concepts. - If a start is cut off after numbering but before recording, it gets the same number only when the caller supplied the task id. Otherwise that number is left unused. - There's no command-line option to request an address at start. `SAL-PL-44n` may need one.  **Not verified:** concurrent requests from linked branches were tested only on the simulated repository, and no live provider has called `request_address` through the MCP server. | 363586 | df3834c1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Change meets the task; selected tests pass   I read the whole diff. `AddressRequests.Refusal` decides from the workflow after it is narrowed to the territory. At start it runs in `Driver.StartAsync` after the task-exists check and before any directory, lock or mint. A step's request is checked against that step in `RequestAddress`. `MintConcept` mints from `_repo.MainRootFolder`, and task and plan allocation is unchanged. The address is recorded on `TaskStarted.Concept` or `ConceptAddressed`, is in an author's prompt, and is reused while `State.Concept` is set. Recovery uses a claim in the catalogue's mark. `LeftUncommitted` is recorded on the task and shown in `TaskResult`. The tool is registered in `Rights`, `StepTools` and `McpToolServer`, and no tool list is hard-coded elsewhere. I ran ConceptAddressTests, CatalogueTests, DocsWorkflowTests, RightsTests and TextRulesTests: 95 passed, none failed. The new tests are not tautologies: without the claim, the cut-off test would get CN-2; without reuse, the retry test would record two ConceptAddressed; and the refusal rows check that no catalogue file and no task folder are made. SAL-CN-1 and manual/workflows.md match the code. The plan tick matches the step. - unverified: Linked-worktree minting is not tested   Each concurrency test task runs on its own branch and worktree, but every driver is opened at the main checkout. So `MainRootFolder == RootFolder`, and the test would also pass if `MintConcept` used `RootFolder`. No test opens a driver from a linked checkout. The code reads `MainRootFolder`, which is right by reading. - unverified: A cut-off step request has no test   This means a step's `request_address` cut off between `Mint` and appending `ConceptAddressed`, for example with the `DriverPoint.DuringToolCall` probe. It uses the same `taskId/CN` claim that the start-time test covers, so it should give the same number. No test drives that path or a resume. - follow-up: Claims in the mark are never removed   `Catalogue.Mint` adds a `taskId/CN` claim to the mark for every request and never removes one. Task ids are unique per clone because their folders are kept, so this is safe. The mark grows by one entry per concept-writing task, and a reused id would get the old number back, ignoring `inUse`. Consider removing a claim once its task is recorded, or letting it expire. - follow-up: One CN per task; no CLI flag to request at start   As the author said: a task gets one new-concept address, and only `TaskOptions.NewAddress` carries a start-time request. SAL-PL-44n will need to pass it through dispatch and maybe the CLI. - note: Addresses.Concept has no summary unlike its neighbours   In `src/Salon.Core/Addresses.cs`, the new `Concept` constant sits under `Plan`'s summary with no `/// <summary>` of its own, while `Plan` and `Proposal` each have one. This is a small nit. | 131540 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,038 tests passed

## Tool calls

- implement attempt 1: `read_file` 52, `search_files` 39, `list_files` 3, `build` 1, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 6, `search_files` 11, `test` 1

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 4 part(s)."
- waited: 26 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Change meets the task; selected tests pass   I read the whole diff. `AddressRequests.Refusal` decides from the workflow after it is narrowed to the territory. At start it runs in `Driver.StartAsync` after the task-exists check and before any directory, lock or mint. A step's request is checked against that step in `RequestAddress`. `MintConcept` mints from `_repo.MainRootFolder`, and task and plan allocation is unchanged. The address is recorded on `TaskStarted.Concept` or `ConceptAddressed`, is in an author's prompt, and is reused while `State.Concept` is set. Recovery uses a claim in the catalogue's mark. `LeftUncommitted` is recorded on the task and shown in `TaskResult`. The tool is registered in `Rights`, `StepTools` and `McpToolServer`, and no tool list is hard-coded elsewhere. I ran ConceptAddressTests, CatalogueTests, DocsWorkflowTests, RightsTests and TextRulesTests: 95 passed, none failed. The new tests are not tautologies: without the claim, the cut-off test would get CN-2; without reuse, the retry test would record two ConceptAddressed; and the refusal rows check that no catalogue file and no task folder are made. SAL-CN-1 and manual/workflows.md match the code. The plan tick matches the step. - unverified: Linked-worktree minting is not tested   Each concurrency test task runs on its own branch and worktree, but every driver is opened at the main checkout. So `MainRootFolder == RootFolder`, and the test would also pass if `MintConcept` used `RootFolder`. No test opens a driver from a linked checkout. The code reads `MainRootFolder`, which is right by reading. - unverified: A cut-off step request has no test   This means a step's `request_address` cut off between `Mint` and appending `ConceptAddressed`, for example with the `DriverPoint.DuringToolCall` probe. It uses the same `taskId/CN` claim that the start-time test covers, so it should give the same number. No test drives that path or a resume. - follow-up: Claims in the mark are never removed   `Catalogue.Mint` adds a `taskId/CN` claim to the mark for every request and never removes one. Task ids are unique per clone because their folders are kept, so this is safe. The mark grows by one entry per concept-writing task, and a reused id would get the old number back, ignoring `inUse`. Consider removing a claim once its task is recorded, or letting it expire. - follow-up: One CN per task; no CLI flag to request at start   As the author said: a task gets one new-concept address, and only `TaskOptions.NewAddress` carries a start-time request. SAL-PL-44n will need to pass it through dispatch and maybe the CLI. - note: Addresses.Concept has no summary unlike its neighbours   In `src/Salon.Core/Addresses.cs`, the new `Concept` constant sits under `Plan`'s summary with no `/// <summary>` of its own, while `Plan` and `Proposal` each have one. This is a small nit."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AddressRequests.cs`
- `src/Salon.Core/Addresses.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/ConceptAddressTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RightsTests.cs`
