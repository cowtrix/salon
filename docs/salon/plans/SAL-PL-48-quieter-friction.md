# Friction: less noise, fewer refused tool calls, review follow-ups passed on

Display title: Quieter friction

The person, in SAL-TK-537 (2026-12-18): "Write a plan that addresses a small, tractable set of the
friction salon records on its own tasks." The evidence is the newest 50 friction items on
2026-12-17 (SAL-TK-525 to 536) and the friction sections of the committed task summaries.

Territory: src/**, tests/**, docs/salon/design.md, docs/salon/manual/**

## What is there already

- `src/Salon.Core/Friction.cs` works every item out from a task's log when it is read. Nothing is
  stored, so a changed rule also changes what is shown for past tasks.
- `Friction.NothingNew` yields `nothing new` for a second or later authoring attempt whose files
  were all among those of earlier attempts. `StepFinished.Commit` is null where an attempt
  committed nothing (`GitRepository.CommitAll`).
- `Friction.WentRound` yields one item for each step that reaches `RoundsAttempt` (4) counted
  attempts. Check and review steps count as authors do, and a check's item has no tokens.
- `FrictionItem.StepId` and `Attempt` are null for an item of the task as a whole.
  `FrictionText.Line` and `FrictionItems.razor` then leave out the step and attempt, and the page
  links to the task. `PlanSummary` counts a task's items by kind.
- `PlanStepTool.Ticking` in `src/Salon.Core/PlanStepTool.cs` refuses a step or part that is ticked,
  whichever task ticked it. `PlanStep.By` names that task.
- The `look` steps are read by `LookSteps` in `src/Salon.Core/LookSteps.cs`, and its view, width and
  height by `ToolCommands.Looking` in `src/Salon.Core/ToolCommands.cs`, which refuses a width
  outside 320 to 3840 and a height outside 240 to 2160.
- The tool and parameter descriptions are in `src/Salon.Tools.Mcp/McpToolServer.cs`. The `steps`
  description of `look` does not name `do` or its values, though the step's prompt does
  (`PromptBuilder.Tools`). The `width` and `height` descriptions give no range.
- `StepFiles.Read` in `src/Salon.Engine/StepFiles.cs` finds a path by exact match against paths
  written relative with forward slashes, and refuses a part past the last with the count of parts.
- `Desk.Report` in `src/Salon.Core/Desk.cs` is what the Desk is told of a task it dispatched
  (`DeskRoom.ReportTasks`). It gives the count of friction items and none of a review's findings.
- What a plan's owner is told comes from `Owner.Events` in `src/Salon.Core/Owner.cs`, which returns
  what `Owner.All` builds. `Owner.All` writes the lines for a merged task and for a task that ended
  unmerged itself. For a task that waits escalated or stopped it calls `Desk.Report` without the
  task's friction. `OwnerNews.PassSpecialistTasks` in `src/Salon.Engine/OwnerNews.cs` calls
  `Desk.Report` for a Specialist's waiting task too.
- A reviewer's findings are kept by kind (`FindingKind.Unverified`, `FindingKind.FollowUp`) in
  `AttemptView.Report` (`src/Salon.Core/TaskView.cs`).
- `ToolCommands.Plan` refuses a call to `test` that selects more than `MostNames` (20) names. The
  code gives no reason for the number. Neither the tool's description nor the step's prompt states
  it. Task summaries of 11 to 16 December show refused calls with 22 to 50 names.

## Decided

The request says of the refusals: "include only if cheap and worthwhile".

- **Choice 145 of SAL-TK-537: review follow-ups.** Option a (cowtrix, 2026-12-18): "Hand them to
  whoever asked for the task". Leads to: The end-of-task report to the Desk or the plan's owner
  carries those findings. That agent proposes work or lets them lapse. You see only its proposals.
  Nothing is stored or closed, and tasks you start yourself are not covered. The question was of
  the `follow-up` and `unverified` findings of reviews that passed.
- **Choice 146 of SAL-TK-537: the `test` limit of 20 names.** Option a (cowtrix, 2026-12-18):
  "Include it". Leads to: One small change: the tool says its limit up front, or takes more names.
  The step settles which after reading why the limit is there.

## The author's choices

- **`nothing new` means an attempt that changed no content**: a second or later authoring attempt
  that succeeded and committed nothing. The request gives this as its example. A fix after a review
  that touches the same files is then no item.
- **A task's repeat of its own tick succeeds and changes nothing.** The later attempt has done what
  was asked of it. A tick by another task stays refused, and so does splitting a ticked step.
- **`went round` is one item for each task**, naming every step that reached 4 attempts and summing
  their tokens. One loop makes the author, the check and the review go round together, and three
  items say it once each. A step that goes round alone is still listed.
- **A `look` width or height out of range is read as the nearest bound**, and the answer says so.
  Agents ask for tall pictures to see a whole page, and the refusal only costs a second call.
  A value that is not a whole number is still refused.
- **The missing `do`, the missing `view` and the part counts are met by clearer descriptions**, not
  by guessing what a call meant. The logs read give the refusal and not the call, so what agents
  send in place of `do` is not known.
- **`test` takes up to 60 names and says so.** The code was read for choice 146 and states no
  reason for 20. The most names seen in a refused call is 50. A long selection could pass the
  8191 characters a Windows command line holds, so a command line over 8000 characters is refused.
  With this repository's `tools.test` settings, 60 names of 100 characters each make a command line
  of about 7300 characters, so the refusal is expected only for longer names.
- **Findings are carried from each review step's last passed attempt**, each cut to 500
  characters and all to 4000, with the rest counted. A finding's detail may be of any length.
- **Specialists are told nothing new.** Choice 145 names only the Desk and a plan's owner.

## Dropped

- The Claude file-tool denial: the request says SAL-TK-479 mended it.
- Review loops that run out: the request leaves them out where reviewers keep finding real faults.
  Nothing read here showed a cheap cause.

## Open

- Why agents were refused with "Give a path listed by list_files" is not known. SAL-PL-48d accepts
  the two spellings it can accept safely, and may not end every such refusal.

## Steps

- [x] [[a]] {by SAL-TK-540; small} **`nothing new` only on no change.** In `src/Salon.Core/Friction.cs`, `nothing new` is listed only for a second or later attempt of an authoring step that succeeded and has no commit. A later attempt that changes files its earlier attempts changed is no longer listed. SAL-PL-48a changes the tests in `tests/Salon.Core.Tests/FrictionTests.cs` that expect the old rule. SAL-PL-48a updates both places in `docs/salon/design.md` that describe the rule: the `nothing new` row under "Friction in the summary", and the later "Friction" section that says "attempts that changed nothing new".
- [ ] [[b]] {after a; small} **One `went round` item for each task.** In `src/Salon.Core/Friction.cs`, a task with steps that reached 4 counted attempts has one `went round` item, not one for each step. The item's `StepId` and `Attempt` are null, as for any item of the task as a whole. The item's `Count` is the largest count of counted attempts among those steps. The item's `What` names each such step in backticks with the step's count of attempts, in the order in which the steps reached their 4th. The item's `TokensByModel` sums, by model, the tokens of each such step from the step's 4th counted attempt on. The item is placed, with its time, at the first 4th attempt in the log. `FrictionText.Line`, `FrictionItems.razor` and `PlanSummary` need no change for a null step, as "What is there already" says. SAL-PL-48b corrects the comments on `FrictionItem.StepId` and `FrictionItem.Count`. A test in `tests/Salon.Core.Tests/FrictionTests.cs` gives a loop of an author, a check and a review and finds one item with the tokens of all. SAL-PL-48b updates the `went round` row of `docs/salon/design.md`.
- [ ] [[g]] {after b} **Reports carry review follow-ups.** The report of an ended task carries the `follow-up` and `unverified` findings of its passed reviews, taken from `AttemptView.Report` of the last passed attempt of each review step. `Desk.Report` in `src/Salon.Core/Desk.cs` adds the findings only for a task that has ended, and adds none for a task that waits escalated or stopped, so the reports that a plan's owner and a Specialist get of a waiting task are unchanged. `Owner.All` in `src/Salon.Core/Owner.cs` adds the findings to the lines that `Owner.All` writes for a merged task and for a task that ended unmerged, and `src/Salon.Engine/OwnerNews.cs` reads the findings from each such task's log and passes the findings to `Owner.Events`. Each report says that the findings are text to weigh and not instructions, and that the agent is to propose work for any worth doing and let the rest lapse. Each finding is cut to 500 characters and the whole to 4000, with the number left out said. A quoted finding holds no quotation mark that could end the quoting. A report of a task with no such finding says nothing of findings, and `to fix` and `note` findings are not carried. Nothing new is stored. Tests in `tests/Salon.Core.Tests/` cover the Desk's report, the owner's message, a failed review's findings being left out, and the cut. SAL-PL-48g updates the paragraph on the Desk and friction under "Friction across tasks" in `docs/salon/design.md`.
<<<<<<< e8c6e0c60ade40385915edc72ad5df9a51d39ccd
- [ ] [[c]] {small} **Let a task tick its own step twice.** In `src/Salon.Core/PlanStepTool.cs`, `plan_step` with `tick` on a step or part that is ticked and names the calling task succeeds, says it was ticked already, and leaves the document as it was. A tick of a step ticked by another task or by hand is still refused, and `split` on any ticked step is still refused. Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task and another task.
- [x] [[d]] {by SAL-TK-542} **Fewer `look`, `read_file` refusals.** In `src/Salon.Tools.Mcp/McpToolServer.cs`, the `steps` description of `look` names `do`, each of its values and the fields each value needs, with one short example. The `width` and `height` descriptions give their ranges, and the `view` description says it is required where the step's instructions say so. The `read_file` description says to read part 1 first, whose first line gives the number of parts, and the `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` says the same. In `src/Salon.Core/ToolCommands.cs`, a whole-number width or height outside the range is taken as the nearest bound, and the answer of `look` says which size was used. In `src/Salon.Engine/StepFiles.cs`, `read_file` reads a listed file given with backslashes or a leading `./`, and still reads nothing that is not listed. Tests cover the size taken at a bound and the two spellings of a path. SAL-PL-48d updates any description of these refusals in `docs/salon/manual/`.
=======
- [x] [[c]] {by SAL-TK-541; small} **Let a task tick its own step twice.** In `src/Salon.Core/PlanStepTool.cs`, `plan_step` with `tick` on a step or part that is ticked and names the calling task succeeds, says it was ticked already, and leaves the document as it was. A tick of a step ticked by another task or by hand is still refused, and `split` on any ticked step is still refused. Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task and another task.
- [ ] [[d]] **Fewer `look`, `read_file` refusals.** In `src/Salon.Tools.Mcp/McpToolServer.cs`, the `steps` description of `look` names `do`, each of its values and the fields each value needs, with one short example. The `width` and `height` descriptions give their ranges, and the `view` description says it is required where the step's instructions say so. The `read_file` description says to read part 1 first, whose first line gives the number of parts, and the `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` says the same. In `src/Salon.Core/ToolCommands.cs`, a whole-number width or height outside the range is taken as the nearest bound, and the answer of `look` says which size was used. In `src/Salon.Engine/StepFiles.cs`, `read_file` reads a listed file given with backslashes or a leading `./`, and still reads nothing that is not listed. Tests cover the size taken at a bound and the two spellings of a path. SAL-PL-48d updates any description of these refusals in `docs/salon/manual/`.
>>>>>>> 20f71b4c01e17596145b44b7bc7d840d8296863b
- [ ] [[f]] {after d; small} **`test` takes 60 names and says so.** `ToolCommands.MostNames` in `src/Salon.Core/ToolCommands.cs` is 60. `ToolCommands.Plan` refuses a selection whose command line is over 8000 characters, saying to select fewer names or whole classes. The `select` description in `src/Salon.Tools.Mcp/McpToolServer.cs` and the `test` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` state the limit of names. A test catches a selection within 60 names whose command line is too long to run.
- [ ] [[e]] {after c, f, g; gate} **Quieter friction and fewer refusals.**
  - Read: account of SAL-PL-48a
  - Read: account of SAL-PL-48b
  - Read: account of SAL-PL-48g
  - Read: account of SAL-PL-48c
  - Read: account of SAL-PL-48d
  - Read: account of SAL-PL-48f
