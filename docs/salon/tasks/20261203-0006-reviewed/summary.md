---
task: 20261203-0006-reviewed
address: SAL-TK-113
workflow: reviewed
steps: SAL-PL-7c
stopped: reviewed
started: 2026-12-02T13:06:11Z
ended: 2026-12-02T14:34:22Z
branch: sal/tk-113
base: d9f1ff643f232b264f6132c2bcf5e46041a99421
tokens: 375831
budget: 0
---

# Task 20261203-0006-reviewed

## Task

> Let a planning task rewrite a plan that is not yet approved, in place, under that plan's address. Today `Driver.StartAsync` (`src/Salon.Engine/Driver.cs`, about lines 243-250) mints a new plan address (`writes`) for every task of the `plan` workflow that is not a plan's own task, and no command gives a planning task an existing plan.
>
> Wanted: `salon task plan --rewrites SAL-PL-4 <description>` (in the form the CLI already takes descriptions), and a `rewrites` parameter of the Desk's `propose_task`. The task's `WritesPlan` (in `TaskInfo` and `TaskStarted`) is that address, and no plan address is minted. The planner is told the plan is there to be rewritten in place: `PromptBuilder.cs` about line 55 now says "The plan this task writes is ... and its document is `<folder>/<address>-<a few words>.md`"; for a rewrite name the existing document, and say it is to be rewritten where it is, not written as a new one (two documents of one address fail the plan check), and that its ticked steps are to be kept as they are, with their letters. The task's log must carry that it is a rewrite, so that a resumed task and the check know it.
>
> Refused, each with the reason said, both from the CLI start and from `propose_task`:
> - a workflow other than `plan` (an assembled workflow in `propose_task` included);
> - an address that is no plan of the repository (also text that is not a plan address);
> - an approved plan (`PlanLog(...).State().Approved`);
> - a plan that another unfinished task writes, rewrites or builds a step of. Look at `PlanTasks.ForBuilding` and `PlanTasks.Building` (`src/Salon.Engine/PlanTasks.cs`, about lines 98-166): they show how a plan's document is found as committed, how approval is read, and how unfinished tasks are walked through `TaskArchive`. For writing and rewriting, look at an unfinished task's `WritesPlan`; for building, its `PlanSteps` where it is of no approved plan.
> A refused start must leave nothing behind (no task folder, branch or minted address). A plan with ticked steps may be rewritten (the person decided this).
>
> The check: the plan's check run on what the task writes refuses a rewrite that changes, removes or re-letters a ticked step. That is `CheckRuns.RunAsync` (`src/Salon.Engine/PlanBranches.cs`, about line 29) calling `Plans.Report(PlanFiles.Read(folder), writes)` (`src/Salon.Core/Plans.cs`, about line 575), given `writes` from `Driver.cs` about line 1433. It has no earlier text to compare with today: compare with the plan's document as it was at the task's base commit. Ticked parts count as ticked steps. `src/Salon.Core/TaskPlanChanges.cs` has a comparison of steps (`Same`) and parsing of before and after that may serve. Unticked steps may be changed freely. Make sure the other things that run on what the task writes do not refuse a legitimate rewrite: a planning task builds no step, and `TaskPlanChanges.Refusals` refuses a document changed by a task with no steps where it applies, so check whether it is reached for a planning task.
>
> Carry `rewrites` the whole way the way `builds` goes: CLI parsing in `src/Salon.Cli/Program.cs` (about lines 500-556, including the usage text, and keep `rewrites` out of `providerOptions`), `TaskOptions`, `TaskLauncher.cs` (about line 142), the MCP tool in `src/Salon.Tools.Mcp/McpToolServer.cs` (about line 308; its arguments reach `DeskRoom.cs` about lines 430-439 positionally, with optional trailing ones, so do not let `rewrites` be read as `steps` or `builds`), `DeskRoom.Propose`, `TaskProposed` in `Desk.cs`, and the approval of a proposal in `MachineCommands.cs` about line 200, so that an approved proposal starts a rewrite. Where a proposal shows `Builds` to the person (`DeskFeed.cs`, `IWorldFeed.cs`, `ProposalView.razor`), a rewrite should be just as visible. Tell the Desk about the parameter where `propose_task` is described to it, if that description lists parameters.
>
> Not asked for: do not change `plan.md`, `questions.md` or `review-plan.md` in `src/Salon.Core/Texts` (step a of this plan rewords them), and do not add refusals beyond those listed. If you see another way a rewrite can collide with other work, report it in your result.
>
> Tests (in `tests/`, beside the existing planning, building-of-steps and Desk proposal tests) cover each: a start with `--rewrites` takes the address and mints none; the proposal path does the same once approved; the planner's prompt says it; each of the four refusals, with its reason; and the check refusing a ticked step changed, removed and re-lettered, while accepting a rewrite that keeps ticked steps and changes others.
>
> The step's line, as the user approved it: A planning task may rewrite a plan not yet approved. `salon task plan --rewrites SAL-PL-4 <description>`, and `rewrites` of `propose_task`, give the task that plan's address and mint none; the planner is told the plan is there to be rewritten in place. Refused, with the reason: a workflow other than `plan`, an address that is no plan of the repository, an approved plan, and a plan that another unfinished task writes, rewrites or builds a step of. The plan's check, run on what the task writes, refuses a rewrite that changes, removes or re-letters a ticked step. Tests cover each.
>
> This is step SAL-PL-7c of the plan in docs/salon/plans/SAL-PL-7-planner-follow-ups.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step c of SAL-PL-7 is built and ticked: a `plan` task can now rewrite an unapproved plan in place, under the plan's own address.  ## What changed - **Starting a rewrite:** `salon task plan --rewrites SAL-PL-4 …` and a `rewrites` parameter on the Desk's `propose_task` both work, and an approved proposal starts the rewrite. No new plan address is minted. The address may be typed in either case. - **Task log:** `TaskStarted` and the task state now carry `RewrittenDocument`, the path of the plan's existing document. The planner's prompt names that document, says to rewrite it where it is, and says to keep ticked steps and parts with their letters. - **Refusals:** all four you listed are refused with a reason, before anything is created. The logic is in `PlanTasks.ForRewriting`. - **Plan check:** it compares the result with the document at the task's base commit, and refuses a ticked step or part that is changed, removed, unticked or re-lettered. It also fails if that earlier document can't be read. The check that guards documents of tasks with no steps is not reached for a planning task, and a full rewrite run records no scope violation. - **Proposals:** the page shows a "Rewrites" fact. I added one sentence about `rewrites` to the Desk's instructions in `Desk.cs`, only where the `plan` workflow exists. I left `plan.md`, `questions.md` and `review-plan.md` alone.  ## Tests I added tests for the start, prompt, refusals, check, Desk proposal, approval through the real CLI, the MCP arguments and the page. I also updated two existing tests for the extra argument.  - The build passed. - The selected Core, UI, MCP, planning, building and Desk proposal tests pass, after I fixed a lower-case address being refused. - One larger selected run hit the 10-minute limit. Its Host tests finished (61 passed), but its Engine part did not, so I have no result for the plan-task and CLI test classes I included there. I reran the Desk proposal tests on their own and all 45 passed. - I did not run the whole suite, and no test reads the new CLI usage text.  ## Other ways a rewrite can collide (not refused, as they weren't asked for) - An open Desk proposal that rewrites or builds the same plan doesn't block a second proposal; only the later start is refused. - A `--builds` start or proposal is not refused for a plan that an unfinished task is writing or rewriting. - A plan can be approved while a task is rewriting it. - A writer or rewriter that has finished but whose branch isn't merged is not counted. - Two starts for the same plan at the same moment are not locked against each other. - `--rewrites` can be combined with `--steps`, `--builds` or `--mend`. With `--builds` on the same plan, the check on building tasks would be likely to refuse the rewrite. - An unticked step that a ticked step comes after can't be removed or re-lettered, because the ticked step must stay unchanged and would then point at nothing. - A rewrite may tick steps that weren't ticked before. - `salon start` doesn't take `--rewrites`. | 308077 | 9e9bc8f6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change does what SAL-PL-7c asks, so ticking the whole step in the plan is justified. - `--rewrites` is carried through every layer the task named: CLI flags, usage text, kept out of `providerOptions` (`Program.cs`), `TaskOptions.Rewrites`, the `TaskLauncher` arguments, the MCP `propose_task` parameter, `DeskRoom.Propose`, `TaskProposed.Rewrites`, the approval in `MachineCommands.cs:200`, and the page (`DeskFeed`, `ProposalWidget`, a 'Rewrites' line in `ProposalView`). The Desk is told about the parameter in `Desk.PlanFirst`. - The MCP tool fills any earlier optional argument it leaves out with an empty string. So `rewrites` always lands in position 8 and cannot be read as `steps` or `builds`. `ServerTests` checks this, and so does the new 8-argument pattern in `DeskRoom.cs:433`. - `Driver.StartAsync` calls `PlanTasks.ForRewriting` before the task folder is created and before any address is minted. When rewriting, it mints no plan address and writes `WritesPlan` plus a new `RewrittenDocument` into `TaskStarted`, `TaskState` and `TaskInfo`. Because the log records the rewrite, a resumed task and the plan check both know it. - `ForRewriting` refuses all four cases, each with its reason: another workflow (including an assembled one, which runs as `assembled`), text that is not a plan address or has another prefix or has no committed document, an approved plan, and a plan that an unfinished task writes, rewrites or builds a step of (building counts only for tasks of no approved plan). The refactor that pulled `IsApproved`, `Committed` and `Unfinished` out of `ForBuilding` keeps its behaviour. - The check: `Plans.Report` takes a `RewrittenPlan` whose earlier text is read at the task's base commit (`Driver.cs:1439`). `TaskPlanChanges.Unkept` refuses any ticked step or part that is changed (unticking included), removed or re-lettered. Unticked steps may change freely. The tests show that `PlanDocumentChange` / `TaskPlanChanges.Refusals` are not reached for a planning task: the rewrite test asserts there is no `ScopeViolation` and that the task reaches its gate. - Tests cover each case the task listed: a start with `--rewrites` takes the address and mints none, the planner's prompt says so, the approved-proposal path, the four refusals with nothing left behind (no task folder, branch or catalogue change), the same refusals through `propose_task`, and the check refusing a changed, removed or re-lettered ticked step or part while accepting a rewrite that keeps them. I ran the new and touched test classes and all passed: `PlanRewritingTests`, `PlanWorkflowTests`, `DeskProposalTests`, the new Host approval test, `ProposalViewTests` and `ServerTests`. - Not tested: the CLI parsing of `--rewrites` in `Program.cs` has no test of its own. Neither does `--builds`, and the tests go through `TaskOptions`. - Other ways a rewrite can collide with other work, which the task said to report rather than refuse: (1) `PlanTasks.ForBuilding` does not refuse building a step of a plan that an unfinished task is rewriting. (2) `propose_task` checks a proposed rewrite against running tasks but not against open proposals: another open proposal rewriting or building the same plan is not refused there, though it is when the second one is approved and started. (3) `--rewrites` given together with `--steps`, `--builds` or `--mend` is not refused. | 67754 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,235 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskPlanChanges.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
