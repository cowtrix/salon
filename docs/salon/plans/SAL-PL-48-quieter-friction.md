# Friction records: less noise, and fewer refused `plan_step`, `look` and `read_file` calls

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

## Decided

Nothing beyond the request. It says of the refusals: "include only if cheap and worthwhile".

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

## Dropped

- The Claude file-tool denial: the request says SAL-TK-479 mended it.
- Review loops that run out: the request leaves them out where reviewers keep finding real faults.
  Nothing read here showed a cheap cause.

## Open

- Why agents were refused with "Give a path listed by list_files" is not known. SAL-PL-48d accepts
  the two spellings it can accept safely, and may not end every such refusal.

## Steps

- [ ] [[a]] {small} **`nothing new` only where nothing changed.** In `src/Salon.Core/Friction.cs`, `nothing new` is listed only for a second or later attempt of an authoring step that succeeded and has no commit. A later attempt that changes files its earlier attempts changed is no longer listed. SAL-PL-48a changes the tests in `tests/Salon.Core.Tests/FrictionTests.cs` that expect the old rule. SAL-PL-48a updates both places in `docs/salon/design.md` that describe the rule: the `nothing new` row under "Friction in the summary", and the later "Friction" section that says "attempts that changed nothing new".
- [ ] [[b]] {after a; small} **One `went round` item for each task.** In `src/Salon.Core/Friction.cs`, a task with steps that reached 4 counted attempts has one `went round` item, not one for each step. The item names each such step with its count of attempts, carries the tokens of each from its 4th counted attempt on, by model, and is placed at the first 4th attempt in the log. SAL-PL-48b first finds what reads an item's step, attempt or count, such as `FrictionText` and the Friction page, and keeps those true. A test in `tests/Salon.Core.Tests/FrictionTests.cs` gives a loop of an author, a check and a review and finds one item with the tokens of all. SAL-PL-48b updates the `went round` row of `docs/salon/design.md`.
- [ ] [[c]] {small} **Let a task tick its own step twice.** In `src/Salon.Core/PlanStepTool.cs`, `plan_step` with `tick` on a step or part that is ticked and names the calling task succeeds, says it was ticked already, and leaves the document as it was. A tick of a step ticked by another task or by hand is still refused, and `split` on any ticked step is still refused. Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task and another task. SAL-PL-48c updates `docs/salon/design.md` if `docs/salon/design.md` says a ticked step is refused.
- [ ] [[d]] **Fewer refused `look` and `read_file` calls.** In `src/Salon.Tools.Mcp/McpToolServer.cs`, the `steps` description of `look` names `do`, each of its values and the fields each value needs, with one short example. The `width` and `height` descriptions give their ranges, and the `view` description says it is required where the step's instructions say so. The `read_file` description says to read part 1 first, whose first line gives the number of parts, and the `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` says the same. In `src/Salon.Core/ToolCommands.cs`, a whole-number width or height outside the range is taken as the nearest bound, and the answer of `look` says which size was used. In `src/Salon.Engine/StepFiles.cs`, `read_file` reads a listed file given with backslashes or a leading `./`, and still reads nothing that is not listed. Tests cover the size taken at a bound and the two spellings of a path. SAL-PL-48d updates any description of these refusals in `docs/salon/design.md` or `docs/salon/manual/`.
- [ ] [[e]] {after b, c, d; gate} **Quieter friction and fewer refusals.**
  Read: account of SAL-PL-48a
  Read: account of SAL-PL-48b
  Read: account of SAL-PL-48c
  Read: account of SAL-PL-48d
