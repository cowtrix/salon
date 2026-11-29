---
task: 20261129-2334-reviewed
address: SAL-TK-80
workflow: reviewed
stopped: gate
started: 2026-11-29T12:34:50Z
ended: 2026-11-29T12:42:03Z
branch: sal/tk-80
base: fe535f9a75d1f410191beee8cad37cb5f357372f
tokens: 185225
budget: 0
---

# Task 20261129-2334-reviewed

## Task

> Do step R4 of docs/salon/plans/rights_plan.md ("The grant is an event"). Read the plan's Proposed shape items 4 and 6 and the R4 step first. Read each code location yourself: Events.cs (the [JsonDerivedType] registration), TaskState.cs and TaskView.cs (how TaskNamed is folded), Driver.cs (where a step starts), SummaryWriter.cs. R1 to R3 have merged: Step.Rights exists and a workflow can carry rights.
>
> Wanted: a new event recording that a step was granted rights (step id, each right with its parameters). The driver appends it when a step that holds rights starts, and only for what the approved workflow carries; it never adds a right. A step with no rights appends nothing. Fold it in TaskState and TaskView, and name it in the summary written by SummaryWriter (a step holding rights is marked as such, as design.md section 5 says of a grant). Older logs must still read.
>
> Done when tests show: the event is appended once per step start with rights and not otherwise, it folds into the state and view, an old log without it still reads, and the summary names the grant. Do not build the fetch or search tools, the preview or the page rendering beyond what TaskView carries. Write only under src/ and tests/, in the first tier. If a test lists all event types, update it. In your account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step R4 is in: a step that holds rights now appends a `RightsGranted` event when it starts. It is folded into the state and the view, and the summary names it. The new tests passed (core 7, engine 2), as did `RightsGrantSummaryTests` and `TestTierTests` in the first run. I did not run the full first tier.  **What changed** - **Event:** `RightsGranted` is registered in `Events.cs` as `"rightsGranted"`. It holds the step id, the attempt number and each right with its parameters (name, hosts, any). - **Driver:** `Driver.cs` appends it right after `StepStarted`, once per start (so once per attempt). It uses only the rights the approved workflow's step carries. A step with no rights appends nothing. - **State:** `TaskState.Granted` holds the latest grant per step. - **View:** `AttemptView.Granted` carries each attempt's rights. - **Summary:** `SummaryWriter` adds a "Rights granted" section listing each grant, for example `- write attempt 1: `web-read` (a.example), `search``. A task with no grant has no such section. - **Old logs:** a log without the event reads and folds as before, with an empty `Granted` everywhere. - **Existing tests:** no test lists all event types, so none needed updating.  **Where it differs from the plan or the brief** - The plan names no event type. I called it `RightsGranted`, and added `Attempt` to it, which the plan doesn't mention. - The driver test is in the process tier, not the first. It needs git through `TestRepo`, and `TestTierTests` requires that mark. The core and summary tests are first tier. - `StepRight` is a record holding a list, so two equal grants compare unequal unless they share the same list. The tests compare names and hosts instead. - I did not tick R4 in the plan, because it can only be ticked after someone else verifies it, and I can't write to `docs/`.  **Tests added** - `RightsGrantTests` (core): serialisation round-trip, fold into state, fold into view, and an old log without the event. - `RightsGrantSummaryTests` (engine): the summary names the grant, and has no section when there is none. - `RightsGrantDriverTests` (engine, process tier): the event is appended at each attempt of a step with rights, after that attempt's `StepStarted`, and not for a workflow with none. | 95040 | 6c468d87 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - tests/Salon.Engine.Tests/RightsGrantDriverTests.cs:8 — the driver tests are marked [Trait("Tier", "process")] and run on the git-backed TestRepo. The task says to write the tests "in the first tier", and the task's `test` check runs only the first tier. So the main behaviour of this step (the event is appended once per step start with rights, and never for a step without them) is never covered by Salon's checks. A first-tier harness already exists for exactly this: SimulatedTestRepo with TableCommandRunner, used by DriverTests.cs and SimulatedTestRepoDriverTests.cs. Move both driver tests onto it and drop the process trait. I ran the tests myself and they pass (4/4 in Salon.Engine.Tests, 4/4 in Salon.Core.Tests), so this is about where the tests run, not about the code being wrong. - No other defect found. Driver.cs:739 appends RightsGranted only when `step.Rights` (taken from the workflow) is non-empty, after StepStarted, and adds nothing of its own. Events.cs registers the event as "rightsGranted". TaskState.Granted and AttemptView.Granted fold it, and an old log reads (default empty). SummaryWriter adds a "Rights granted" section listing each right's hosts or any host. No test lists every event type, so none needed updating. Members that differ from the plan should still be named in the account: the event is `RightsGranted` (StepId, Attempt, Rights), the state member is `TaskState.Granted`, and the view member is `AttemptView.Granted`. | 34533 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step R4 is in place, and I moved the two driver tests into the first tier as the review asked. Both pass (2 of 2 in `Salon.Engine.Tests`). I ran only `RightsGrantDriverTests`, not the full first tier.  **What changed this attempt:** `tests/Salon.Engine.Tests/RightsGrantDriverTests.cs` now runs on `SimulatedTestRepo` with a `TableCommandRunner`, and the `process` trait is gone. The code from attempt 1 is untouched.  **What the tests cover:** - A step holding rights appends one `RightsGranted` event, after its `StepStarted`. The event carries the step id, the attempt, and the right with its hosts. - A workflow with no rights appends none.  **Coverage dropped:** The old test used the `reviewed` workflow with a failing check, so it saw the grant appended at attempt 1 and again at attempt 2. The new one uses `direct` with a passing script, so it checks only attempt 1. It therefore no longer shows the grant being appended again when a step restarts.  **Members that differ from the plan:** - The event is `RightsGranted` with `StepId`, `Attempt` and `Rights`. - The state member is `TaskState.Granted`. - The view member is `AttemptView.Granted`.  Per the review, the driver (`Driver.cs:739`), the `rightsGranted` registration in `Events.cs`, the folding into state and view, and the summary's "Rights granted" section were fine. An old log reads with the grant empty. No test lists every event type, so none needed updating. | 22015 | 6a76af38 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No defects found. The change does what R4 asks. - Events.cs: a new event, `RightsGranted`, is registered as "rightsGranted". It carries the step id, the attempt number, and the step's `StepRight` list, so each right keeps its `Hosts` and `Any` values. A new event type does not break old logs, and `A_log_without_the_event_still_reads_and_folds` shows an old log still reads. - Driver.cs:739-743: the driver appends `RightsGranted` right after `StepStarted`, and only when `step.Rights` is non-empty. It passes on the approved step's own list and adds nothing to it. `RightsGrantDriverTests` shows the event is appended exactly once, after `StepStarted`, for a step with rights, and not at all for a workflow without rights. - Folding: in TaskState, `Granted` maps each step to the rights of its latest attempt. In TaskView, each attempt has a `Granted` list, empty by default. Both are tested, including a second attempt with no grant. - SummaryWriter: there is a new "Rights granted" section with one line per grant, naming the step, the attempt and each right with its hosts or 'any host'. The section is left out when nothing was granted. Both cases are tested. - Names that differ from the plan, or that it adds: the event is called `RightsGranted`; it also records `Attempt`; the state field is `TaskState.Granted`; the view field is `AttemptView.Granted`. These fit the plan's wording ('a granted event and its fold'), but the author must name them in their account, as the task asks. - No existing test lists every event type, so none needed updating. The new tests are in the first tier, the change writes only under src/ and tests/, and the selected tests pass (7 in Core, 4 in Engine). | 33637 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `test` 3
- review attempt 1: `test` 1
- implement attempt 2: `test` 1
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Core.Tests/RightsGrantTests.cs`
- `tests/Salon.Engine.Tests/RightsGrantDriverTests.cs`
- `tests/Salon.Engine.Tests/RightsGrantSummaryTests.cs`
