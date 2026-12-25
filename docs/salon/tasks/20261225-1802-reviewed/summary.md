---
task: 20261225-1802-reviewed
address: SAL-TK-888
workflow: reviewed
steps: SAL-PL-85c
stopped: reviewed
started: 2026-12-25T07:02:21Z
ended: 2026-12-25T07:26:17Z
branch: sal/tk-888
base: d586d2a58be3f680405b128bd9c991d9cd7e1c9c
tokens: 474485
by-model: claude-opus-5-6=140196, claude-sonnet-5-6=194093
budget: 0
---

# Task 20261225-1802-reviewed

## Task

> Start here, each for the reason given:
>
> - `src/Salon.Core/CompressionMeasure.cs`: the shape to follow. It is pure: records in, figures out. `Measure` shows how to join an attempt's starts and how a successful textual read is recognised (`ReadPassage.Of`, "Gave a picture." left out). `BuildOf` settles an attempt's build. It is private; making it internal and using it is better than a copy.
> - `src/Salon.Core/StepSelection.cs`: `StepSelection.Select(task, stepId, attempt, out _)` gives an `AttemptRecord`, whose `Starts` are all starts under one number. An interrupted attempt starts again under its own number, so it is one attempt with two starts.
> - `src/Salon.Core/Events.cs`, `UsageReported`: `FiveMinuteWriteTokens`, `HourWriteTokens` and `SessionTokens` are nullable. Null means the provider did not say. Zero means it said zero. `InputTokens` includes cached and written tokens. `AtLeast` marks a lower bound.
> - `src/Salon.Core/Spending.cs`: `Weighted` is the budgets' count, with no cache reads and output counted as input. Use it for the share of weighted tokens. `Spent` does not hold the cache writes, so the cost needs its own sum, by model, times `SalonConfig.WeightOf`.
> - `src/Salon.Cli/MeasureCommand.cs`: `Options`, `Run`, `RunTurns`. `RunTurns` shows how the weights are read from the main checkout (`ConfigLoader.Weights`). `src/Salon.Cli/Program.cs` holds the usage lines and the paragraphs on `measure`.
> - `docs/salon/plans/SAL-PL-85-persistent-implementers.md`, "The author's choices", the entry on cost.
>
> What the line calls the role `implementer` is no id in the code. `Step.Role` is the instructions' text. The word is the step's `Title`, "Implementer", which `StepLibrary` gives to `implement` and `implement-contained`. Count an author step whose saved title is that, or whose `Library` is one of those two. Older saved workflows may hold neither: there count an author step with the id `implement`. Count every workflow, not only `reviewed`. Print this definition.
>
> Settled, so that the figures mean one thing:
>
> - A first attempt is number 1. A repeat is any higher number, whatever sent it back.
> - Tokens and tool calls are summed over all starts of an attempt. Minutes are summed over its starts, each from its start to its finish, or to its last event where it has none. The pause between starts is not counted.
> - Attempts that never finished are left out of the figures and their number is said, as the compression measure does.
> - The hour runs from the finish of the attempt before to the repeat's first start. Where that finish is not in the log, the repeat is counted as unknown.
> - "Fresh input tokens" as a median is `InputTokens` less cached, the writes included, as `--turns` has it. The cost is another figure: input neither cached nor written at 1, each other kind at its share. Give the total and the median for an attempt.
> - Where either write count is null, those tokens stay in fresh input and the cost is marked as too low. Mark it for `AtLeast` too. A recorded zero is no gap.
> - The size at an attempt's end is the last `SessionTokens` recorded in it. If a `SessionCompressed` follows it, the size is unknown.
> - An unknown size, or an attempt with no recorded usage, is in no median and no share. Print how many attempts stand behind each figure. For the four sizes, the divisor is the repeats whose attempt before has a known size. Print that number plainly: the person waits for it to reach 50.
> - For files read before, take distinct paths, summed over first attempts before dividing. Earlier steps are those of the same task that ran before the attempt started. Leave out first attempts with no earlier agent step, and say how many those were: in the `reviewed` workflow it is all of them.
> - `--since` and `--until` choose attempts by their first start. The attempt before is still found where it lies outside the range.
> - Without `--build`, all builds are counted together and each group's builds are named, attempts with no recorded build or mixed ones included and said. With `--build`, follow the compression measure: each build, then the builds together, and only attempts of one known build.
> - `--attempts` with `--turns` is refused. The four share options are refused without `--attempts`, and where the value is no number or is below zero. Parse with the invariant culture.
>
> For `--turns`, see `TurnMeasure.Turns`. `TurnCompressed` removes the session's size and a later `TurnUsage` with `SessionTokens` above zero sets it again. The size wanted is that later one, within the same turn. In `TurnUsage`, zero means unknown. Print the median for owners and for Desks apart, with the number of turns behind it, and `unknown` where there is none.
>
> A later step groups the same attempts by the arm of a trial. So let the figures be made from any list of measured attempts, each holding its task's id.
>
> Tests: copy the `Log` helper of `tests/Salon.Core.Tests/CompressionMeasureTests.cs`, which writes a log an event at a time. Give its events times (`At`), since minutes and the hour depend on them. For the size after a compression, `tests/Salon.Core.Tests/TurnMeasureTests.cs` has a log helper with `TurnCompressed` and `TurnUsage`. For the options and what is printed, `tests/Salon.Engine.Tests/MeasureCommandTests.cs` has `Attempt`, `Run` and `Section`. Besides the cases the line names, a repeat whose attempt before has no recorded size must not count as below 50,000.
>
> In `commands.md`, the new section stands beside "Measuring turns" and follows its form: the command, what is counted, the definitions, what is refused. Say in "Measuring turns" what `--turns` now adds.
>
> Done when `salon measure --attempts` runs on this repository's own logs, older ones among them, prints what the line lists and writes nothing, and the build and tests pass. If you cannot run it on real logs, say so in your account.
>
> The step's line, as the user approved it: **Measure repeat attempts.** `salon measure --attempts` reports the attempts of steps whose role is `implementer`, first and repeat apart: their number, median fresh input tokens, tool calls and minutes, median session size where recorded, the share of weighted tokens that repeats took, how many repeats began within an hour of the attempt before, and the share of files a first attempt read that an earlier step of its task had read. The report also gives the share of repeat attempts whose attempt before ended with a session at or over each of 50,000, 75,000, 100,000 and 150,000 tokens. The report names the builds that each group's starts record (`StepStarted`), and `--build` selects builds, as for the compression measure. The report gives cost in fresh input tokens, with cache reads, both kinds of cache write and output each counted at its own share, as "The author's choices" sets out, with the options `--cache-read-share` (0.05), `--cache-write-share` (1.25), `--cache-hour-write-share` (2) and `--output-share` (5). A log with no record of writes counts them as fresh input, and the figure is marked as too low. `--turns` also gives the median size of a compressed session of owners and of Desks at the end of that turn. The counting is in a new `src/Salon.Core/AttemptMeasure.cs`, after `CompressionMeasure`. Tests on written logs catch a repeat counted as a first attempt, a restarted attempt counted twice, a missing size counted as nothing and a cache write priced as a fresh token where the log records the write. "Measuring compression" in `commands.md` gains a section for the figures.
>
> This is step SAL-PL-85c of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `salon measure --attempts` is built, and `--turns` now also gives the median size of a compressed session for owners and for the Desk. The build passes, as do the tests I ran by name. I ticked SAL-PL-85c.  **I could not run it on real logs.** My worktree holds only the summaries and outcomes of past tasks, not their event logs, and I have no shell. It has run only on written logs and on tasks made with the fake provider. Run `salon measure --attempts` once in the main checkout, older logs included, before SAL-PL-85e relies on it.  **What changed** - The counting is in the new `src/Salon.Core/AttemptMeasure.cs`, and the figures can be made from any list of measured attempts, so a later step can group them by trial arm. - The command and the usage text are in `MeasureCommand.cs` and `Program.cs`. - `commands.md` has a new section, "Measuring repeat attempts", and "Measuring turns" says what `--turns` adds.  **Files the plan does not list for this step** - `src/Salon.Core/CompressionMeasure.cs`: `BuildOf` is now internal, and its test for a successful text read moved into a shared `TextReads`, so neither is copied. - `tests/Salon.Engine.Tests/MeasureCommandTests.cs`: tests of the new options and what is printed. - `tests/Salon.Core.Tests/TurnMeasureTests.cs`: a test of the compressed session size.  **Choices I made where the task left room** - **Size shares:** a repeat counts if the attempt before has a known size, even when the repeat's own usage was not recorded. The general rule would have left it out of a share, but the person is waiting for this count to reach 50. - **Other figures:** an attempt with no recorded usage is in no median, cost, weighted share or file share. It is still counted in the totals and in the within-an-hour count. - **Tool calls:** these are the calls of salon's tools that the log records. - **Mixed builds:** the output names the builds inside them, such as `mixed builds: b1, b2`.  I did not run the slow process tests, as nothing I changed starts git, salon or a server. | 194093 | 8a818c09 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: --attempts has not run on this repository's own logs   The task's "Done when" asks for a run on real logs, older ones among them. The worktree holds only summary.md and outcome.md of past tasks, no events.jsonl, so neither the author nor I could run it. By reading, older logs are handled: a missing provider, model, build, size or write count is taken as unknown, and an unreadable task is listed. Run `salon measure --attempts` once in the main checkout before SAL-PL-85e relies on the count of 50. - follow-up: Two write-share options and the --turns size lack a test   In MeasureCommandTests only --output-share is shown to change a printed cost. --cache-read-share 0 is given, but the attempts there have no cached tokens. --cache-write-share and --cache-hour-write-share are tested only for refusal, so swapping them in MeasureCommand.Options would pass. No command test reads the section "Size of a compressed session", so owners and the Desk being printed apart is untested; the counting beneath it is tested in TurnMeasureTests. I read both places and they are right as written. - follow-up: Overlong line in "Measuring turns"   In docs/salon/manual/commands.md the line beginning "fresh tokens beside the earlier session's size" was already unwrapped and is now longer, with "gives the size of a compressed session" added. The text around it wraps near 100 characters. | 280392 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,938 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 18, `build` 3, `test` 2, `list_files` 1, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 16, `list_files` 2, `test` 1, 1 refused

## Friction

- waited: 11 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: --attempts has not run on this repository's own logs   The task's "Done when" asks for a run on real logs, older ones among them. The worktree holds only summary.md and outcome.md of past tasks, no events.jsonl, so neither the author nor I could run it. By reading, older logs are handled: a missing provider, model, build, size or write count is taken as unknown, and an unreadable task is listed. Run `salon measure --attempts` once in the main checkout before SAL-PL-85e relies on the count of 50. - follow-up: Two write-share options and the --turns size lack a test   In MeasureCommandTests only --output-share is shown to change a printed cost. --cache-read-share 0 is given, but the attempts there have no cached tokens. --cache-write-share and --cache-hour-write-share are tested only for refusal, so swapping them in MeasureCommand.Options would pass. No command test reads the section "Size of a compressed session", so owners and the Desk being printed apart is untested; the counting beneath it is tested in TurnMeasureTests. I read both places and they are right as written. - follow-up: Overlong line in "Measuring turns"   In docs/salon/manual/commands.md the line beginning "fresh tokens beside the earlier session's size" was already unwrapped and is now longer, with "gives the size of a compressed session" added. The text around it wraps near 100 characters."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/MeasureCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/AttemptMeasure.cs`
- `src/Salon.Core/CompressionMeasure.cs`
- `src/Salon.Core/TurnMeasure.cs`
- `tests/Salon.Core.Tests/AttemptMeasureTests.cs`
- `tests/Salon.Core.Tests/TurnMeasureTests.cs`
- `tests/Salon.Engine.Tests/MeasureCommandTests.cs`
