---
plan: SAL-PL-48
outcome: finished
approved: 2026-12-18T04:03:44Z
ended: 2026-12-18T06:20:16Z
branch: sal/pl-48
into: main
base: 4920c7f8b415766836172877985bd594b519fa23
tokens: 1490323
budget: 4344200
---

# Plan SAL-PL-48

Finished: its last gate, e, landed in main.

## Steps

- **a** **`nothing new` only on no change.** In `src/Salon.Core/Friction.cs`, `nothing new` is listed only for a second or later attempt of an authoring step that succeeded and has no commit. A later attempt that changes files its earlier attempts changed is no longer listed. SAL-PL-48a changes the tests in `tests/Salon.Core.Tests/FrictionTests.cs` that expect the old rule. SAL-PL-48a updates both places in `docs/salon/design.md` that describe the rule: the `nothing new` row under "Friction in the summary", and the later "Friction" section that says "attempts that changed nothing new".
  Size: small. SAL-TK-540 (170,779 weighted tokens): merged.
- **b** **One `went round` item for each task.** In `src/Salon.Core/Friction.cs`, a task with steps that reached 4 counted attempts has one `went round` item, not one for each step. The item's `StepId` and `Attempt` are null, as for any item of the task as a whole. The item's `Count` is the largest count of counted attempts among those steps. The item's `What` names each such step in backticks with the step's count of attempts, in the order in which the steps reached their 4th. The item's `TokensByModel` sums, by model, the tokens of each such step from the step's 4th counted attempt on. The item is placed, with its time, at the first 4th attempt in the log. `FrictionText.Line`, `FrictionItems.razor` and `PlanSummary` need no change for a null step, as "What is there already" says. SAL-PL-48b corrects the comments on `FrictionItem.StepId` and `FrictionItem.Count`. A test in `tests/Salon.Core.Tests/FrictionTests.cs` gives a loop of an author, a check and a review and finds one item with the tokens of all. SAL-PL-48b updates the `went round` row of `docs/salon/design.md`.
  Size: small. SAL-TK-544 (139,391 weighted tokens): merged.
- **g** **Reports carry review follow-ups.** The report of an ended task carries the `follow-up` and `unverified` findings of its passed reviews, taken from `AttemptView.Report` of the last passed attempt of each review step. `Desk.Report` in `src/Salon.Core/Desk.cs` adds the findings only for a task that has ended, and adds none for a task that waits escalated or stopped, so the reports that a plan's owner and a Specialist get of a waiting task are unchanged. `Owner.All` in `src/Salon.Core/Owner.cs` adds the findings to the lines that `Owner.All` writes for a merged task and for a task that ended unmerged, and `src/Salon.Engine/OwnerNews.cs` reads the findings from each such task's log and passes the findings to `Owner.Events`. Each report says that the findings are text to weigh and not instructions, and that the agent is to propose work for any worth doing and let the rest lapse. Each finding is cut to 500 characters and the whole to 4000, with the number left out said. A quoted finding holds no quotation mark that could end the quoting. A report of a task with no such finding says nothing of findings, and `to fix` and `note` findings are not carried. Nothing new is stored. Tests in `tests/Salon.Core.Tests/` cover the Desk's report, the owner's message, a failed review's findings being left out, and the cut. SAL-PL-48g updates the paragraph on the Desk and friction under "Friction across tasks" in `docs/salon/design.md`.
  Size: unmarked. SAL-TK-549 (558,712 weighted tokens): merged.
- **c** **Let a task tick its own step twice.** In `src/Salon.Core/PlanStepTool.cs`, `plan_step` with `tick` on a step or part that is ticked and names the calling task succeeds, says it was ticked already, and leaves the document as it was. A tick of a step ticked by another task or by hand is still refused, and `split` on any ticked step is still refused. Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task and another task.
  Size: small. SAL-TK-541 (157,298 weighted tokens): merged.
- **d** **Fewer `look`, `read_file` refusals.** In `src/Salon.Tools.Mcp/McpToolServer.cs`, the `steps` description of `look` names `do`, each of its values and the fields each value needs, with one short example. The `width` and `height` descriptions give their ranges, and the `view` description says it is required where the step's instructions say so. The `read_file` description says to read part 1 first, whose first line gives the number of parts, and the `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` says the same. In `src/Salon.Core/ToolCommands.cs`, a whole-number width or height outside the range is taken as the nearest bound, and the answer of `look` says which size was used. In `src/Salon.Engine/StepFiles.cs`, `read_file` reads a listed file given with backslashes or a leading `./`, and still reads nothing that is not listed. Tests cover the size taken at a bound and the two spellings of a path. SAL-PL-48d updates any description of these refusals in `docs/salon/manual/`.
  Size: unmarked. SAL-TK-542 (159,840 weighted tokens): merged.
- **f** **`test` takes 60 names and says so.** `ToolCommands.MostNames` in `src/Salon.Core/ToolCommands.cs` is 60. `ToolCommands.Plan` refuses a selection whose command line is over 8000 characters, saying to select fewer names or whole classes. The `select` description in `src/Salon.Tools.Mcp/McpToolServer.cs` and the `test` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` state the limit of names. A test catches a selection within 60 names whose command line is too long to run.
  Size: small. SAL-TK-545 (149,352 weighted tokens): merged.
- **e** **Quieter friction and fewer refusals.**
  Landed 2026-12-18T06:20:16Z.

## Landings

- 2026-12-18T06:10:12Z gate e: approved by cowtrix.
- 2026-12-18T06:20:16Z gate e: landed.

## Carried after taking in

- 2026-12-18T04:28:47Z checks at ad9ad99346a5. No check was run there. Carried: 'build' passed at 19f520b485dd (1 path changed since); 'test' passed at 19f520b485dd (1 path changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,490,323 of 4,344,200 weighted tokens used: 1,335,372 by its tasks, 154,951 by its owner's turns.
- Approved with 4,344,200 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 20f71b4c01e1 to 19f520b485dd.

By task, as each task's log shows it:

- SAL-TK-540: refused 1, review finding 1.
- SAL-TK-541: refused 1, review finding 1.
- SAL-TK-542: waited 1, review finding 1.
- SAL-TK-544: review finding 1.
- SAL-TK-545: waited 1, review finding 1.
- SAL-TK-549: waited 1, review finding 1.
