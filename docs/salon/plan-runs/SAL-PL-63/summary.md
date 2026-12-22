---
plan: SAL-PL-63
outcome: finished
approved: 2026-12-22T08:05:44Z
ended: 2026-12-22T10:49:43Z
branch: sal/pl-63
into: main
base: 76000f4a525494f4d55be5c0fe2621a278e5399a
tokens: 788435
budget: 5550607
---

# Plan SAL-PL-63

Finished: its last gate, f, landed in main.

## Steps

- **a** **Task record holds several plans.** In `src/Salon.Core`: `Plans.cs` defines `Plans.Named`, which splits a comma-separated list of plan addresses, trims and upper-cases each, drops repeats and keeps the order; the caller checks that each is a plan's address. `Events.cs` gives `TaskStarted` a list `RewrittenPlans` of plan and document, null when absent. `TaskState.cs` folds it into `RewrittenPlans`, which for an old log with only `WritesPlan` and `RewrittenDocument` is that one plan. `Desk.cs` makes `TaskProposed.Reshaped` take each plan of the `Rewrites` list through `Plans.Named`. `PromptBuilder.cs` tells the planner of several plans as the author's choice "Prompt for several plans" says, and `ProjectBoard` adds every rewritten plan to the plans a post may be about. Tests in `tests/Salon.Core.Tests/` show that a log written before the change, with `WritesPlan` and `RewrittenDocument` only, folds to one rewritten plan; that a proposal logged with `"SAL-PL-3"` has `Reshaped` of one plan; that `"SAL-PL-60, SAL-PL-61"` gives both once each; and that the prompt of a two-plan rewrite names both documents and the single-plan prompt is unchanged. The fault they catch is a task log or a proposal written before this plan failing to read, or a second plan missing from the planner's prompt.
  Size: unmarked. SAL-TK-665 (114,837 weighted tokens): merged.
- **b** **Plan check on every rewritten plan.** In `src/Salon.Core/Plans.cs`, `RewrittenPlan` gains the plan's address, and `Plans.Report` takes the list of addresses the task writes and a list of `RewrittenPlan`; each plan in the list gets the refusals that one plan gets today, and the questions of the task are held to the first. In `src/Salon.Engine/PlanBranches.cs`, `CheckRuns.RunAsync` takes the lists and reads each rewritten plan's document as the task began. In `src/Salon.Engine/Driver.cs`, `RunCheckAsync` passes `State.RewrittenPlans`, each with its text at `State.BaseCommit`; no other part of `Driver.cs` changes in this step. The existing `Plans.Report` tests in `tests/Salon.Core.Tests/PlanWorkflowTests.cs` are moved to the new signature and keep what they assert. New tests show that a ticked step changed in the second of two rewritten plans is refused and named by that plan's address, that a second plan with no `Territory:` line is refused, that a plan outside the list is not checked, and that with one plan the output is as before. The fault they catch is a rewrite of the second plan passing the check with its ticks changed.
  Size: unmarked. SAL-TK-666 (179,690 weighted tokens): merged.
- **c** **Driver starts a rewrite of several plans.** In `src/Salon.Engine/PlanTasks.cs`, `ForRewriting` takes the list that `Plans.Named` gives and returns each plan's address and document, refusing the whole batch on the first plan that fails with the message the single plan gets, and reading an unfinished task's plans through `TaskState.RewrittenPlans`. In `src/Salon.Engine/Driver.cs`, `StartAsync` treats `options.Rewrites` as the list: `plansAnew` is false for any non-empty list, no `PL` address is minted for it, `WritesPlan` and `RewrittenDocument` of `TaskStarted` and `task.json` are the lead's, and `RewrittenPlans` holds all; `RequestAddress` answers a request for a plan address with the plans the task rewrites. `TaskOptions.Rewrites`'s comment says a list. Tests in `tests/Salon.Engine.Tests/PlanRewritingTests.cs`, using a repository with `TST-PL-3` and `TST-PL-4`: a task that rewrites both takes no address (the catalogue holds no `PL`, `Driver.ReadTaskInfo` and `TaskStarted` name the lead, `RewrittenPlans` has both, and both documents on the task's branch are the rewritten text with their ticked steps as before); a rewrite that changes a tick of the second plan goes back to the planner, as the single-plan test does for the first; and a batch of which one plan is approved, missing, of another prefix or being rewritten by an unfinished task is refused with that plan's message and leaves no task folder, branch or catalogue entry, as `Refused` in that file checks. A later task that rewrites the second plan only is refused while the first task is unfinished. The fault they catch is a task that edits two plans being given a new plan address, or one plan of two being left unchecked or half started.
  Size: large. SAL-TK-668 (115,035 weighted tokens): merged.
- **d** **Desk and CLI take several rewrites.** In `src/Salon.Engine/DeskRoom.cs`, `propose_task` reads `rewrites` as a list, calls `PlanTasks.ForRewriting` on it and records the canonical text, `SAL-PL-60, SAL-PL-61`, in `TaskProposed.Rewrites`; a refusal is the Desk's refusal of that plan. In `src/Salon.Tools.Mcp/McpToolServer.cs` the description of `rewrites` says it takes one plan or several, and what each plan is refused for, and says that the proposal is refused whole. `src/Salon.Core/Texts/desk-plan-rewrite.md` and `desk.md` tell the Desk to name every plan that a `plan` task is to edit in `rewrites`, and not to name those plans in `reshapes` as well. `src/Salon.Cli/Program.cs` help and `src/Salon.Cli/TaskLauncher.cs`'s comment say `--rewrites` takes a comma-separated list. `MachineCommands.cs`, `DeskFeed.cs`, `IWorldFeed.cs`, `ProposalView.razor`, `BoardPosts.cs` and `ForkAnswers.cs` pass the text or `Reshaped` on and are not changed. Tests: in `tests/Salon.Engine.Tests/PlanRewritingTests.cs`, a Desk proposal that rewrites two plans is recorded as one proposal with both, is refused whole where one plan is approved or being rewritten, and gives the board the posts of both plans; in `tests/Salon.Host.Tests/DeskTests.cs`, approving a proposal that rewrites two plans launches the task with `--rewrites` of both and the started task's `RewrittenPlans` has both; in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, the parameters of `propose_task` are as before. The fault they catch is the person approving a two-plan proposal and the Desk or CLI dropping the second plan on the way to the driver.
  Size: unmarked. SAL-TK-669 (156,647 weighted tokens): merged.
- **e** **Concepts: a rewrite takes several.** `docs/salon/concepts/SAL-CN-7-plan.md` gains a short passage that a `plan` task may rewrite one or more plans that are not approved, in place, each keeping its address and its ticked steps, and gets no new address; the first named plan is the one the task's questions are listed in. `docs/salon/concepts/SAL-CN-14-board.md` says "the plans in `rewrites` count too". If the step finds a passage on `--rewrites` in `docs/salon/manual/`, which is outside this plan's territory, it says in its account what that passage should now say. No test.
  Size: small. SAL-TK-672 (50,506 weighted tokens): merged.
- **f** **Rewrites of several plans landed.** `rewrites` takes several plans from the CLI and the Desk, and a task that rewrites them gets no new plan address.
  Landed 2026-12-22T10:49:43Z.

## Landings

- 2026-12-22T10:37:56Z gate f: approved by cowtrix.
- 2026-12-22T10:49:43Z gate f: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

788,435 of 5,550,607 weighted tokens used: 616,715 by its tasks, 171,720 by its owner's turns.
- Approved with 5,550,607 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-665: review finding 1.
- SAL-TK-666: refused 1, waited 1, review finding 1.
- SAL-TK-668: waited 1, review finding 1.
- SAL-TK-669: refused 1, waited 1, review finding 1.
- SAL-TK-672: refused 1.
