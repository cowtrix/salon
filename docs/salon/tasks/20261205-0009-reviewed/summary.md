---
task: 20261205-0009-reviewed
address: SAL-TK-197
workflow: reviewed
steps: SAL-PL-15d.2
stopped: reviewed
started: 2026-12-04T13:09:24Z
ended: 2026-12-04T13:16:35Z
branch: sal/tk-197
base: ce5f8726fc8566bc5692f3bdec7d7aa81a25eeed
tokens: 111273
by-model: claude-opus-5-5=18170, claude-sonnet-5-5=74933
budget: 0
---

# Task 20261205-0009-reviewed

## Task

> Build part d.2 of step SAL-PL-15d of `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`: `PlanSummary` quotes under its `## Friction` what the agents of the plan's tasks said. Read the plan first, above all "The author's choices". The rest of step d, and step c (the tool `report_friction`), are built.
>
> What is there: `src/Salon.Core/PlanSummary.cs` already takes each task's friction items by task id and writes counts by kind for each task under `## Friction`; `src/Salon.Engine/PlanSummaries.cs` (`EachFriction`) supplies them. What an agent said is an item of kind `FrictionKind.Said` in `src/Salon.Core/Friction.cs`, with its step and attempt, and the agent's text whole in `Quote`. `src/Salon.Engine/FrictionText.cs` puts an item in a line, and the task summary (`SummaryWriter.cs`) shows how said items are quoted there; `PlanSummary` is in Core and cannot call Engine, so share rather than copy where that is sensible.
>
> Wanted:
> - Under `## Friction`, quote each `said` item of the plan's tasks, saying which task, step and attempt it is from.
> - An agent's words stand as quotations, apart from what salon counted, so they never read as salon's account (design section 8). The text may hold several lines, quotation marks or Markdown: none of it may break out of the quotation or pass for a line of the summary.
> - `PlanSummary.Write` stays pure: the same input gives the same text, in a fixed order.
> - A task with no `said` item adds nothing here. Counts, "unknown" for a log that cannot be read, and when "None the plan's log has." is said stay as they are.
>
> Tests cover the quoting in the plan summary: several tasks and reports, a text with line breaks and quotation marks, and a plan whose tasks said nothing. Build and tests pass. Tick d.2 with `plan_step`.
>
> The part's line: `PlanSummary` quotes under its `## Friction` what the agents of the plan's tasks said.
>
> This is part SAL-PL-15d.2 of step SAL-PL-15d of the plan in docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md. The step's line, as the user approved it: **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks and quotes what their agents said, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built part d.2: a plan's summary now quotes, under `## Friction`, what the agents of its tasks reported. The build passes, as do the tests I selected by name (plan summary, friction, plan carried, gate moves and architecture tests). I did not run the whole suite; salon's checks do that next.  - **What the summary shows:** after the plan's own lines and the counts for each task, a "Said by agents, in their own words:" block lists each report. Each entry names the task, step and attempt, for example `- TST-TK-1 review attempt 1:`. Tasks come in the plan log's order, and reports in each task's log order. - **Keeping words quoted:** every line of a report, blank ones included, starts with `  > `, whichever kind of line break the agent used. Headings, list lines, code fences and quotation marks stay inside the quotation. - **Shared code:** `Friction.SaidEntry` and `Friction.SaidOpening` in `src/Salon.Core/Friction.cs` are now used by both the task summary and `PlanSummary`. The task summary's output is unchanged. - **Unchanged:** counts, "unknown" for unreadable logs, and when "None the plan's log has." appears. A task with no reports adds nothing to the new block. - **Tests and docs:** three new tests in `PlanSummaryTests` cover several tasks and reports, awkward text, and a plan whose tasks said nothing. I updated "Friction across tasks" in section 8 of `docs/salon/design.md`. - **Plan:** I ticked d.2, which completes step d.  As in the task summary, raw HTML in a report is not escaped. It stays on quoted lines, but I did not check how a Markdown viewer renders something like an unclosed `<!--`.  No packages or project references were added. | 74933 | 182ad28d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. `PlanSummary.Write` (src/Salon.Core/PlanSummary.cs:113-124) now quotes each `said` item after the counts under `## Friction`. Each quote is headed with its task, step and attempt, for example `- TST-TK-1 implement attempt 1:`. Tasks come in the plan state's order and items in log order, so the output stays pure and fixed. A task with no `said` item adds nothing. The counts, the "unknown" line and "None the plan's log has." are unchanged; a `said` item always makes `ofTasks` true, so the quotes never appear without the counts. - The quoting is shared, not copied: `Friction.SaidEntry` and `Friction.SaidOpening` in src/Salon.Core/Friction.cs are now used by both `PlanSummary` and `SummaryWriter`. The task summary's output is unchanged by this. Every line of a quote, blank lines included, is prefixed `  >`. `ReplaceLineEndings` splits on CR, LF, CRLF and the Unicode line and paragraph separators, so no line can leave the quotation. A test checks this with a heading, a list line, a code fence, a lone CR and a U+2028 separator. - The three tests ask for are there in tests/Salon.Engine.Tests/PlanSummaryTests.cs: several tasks and reports, a text with line breaks and quotation marks, and a plan whose tasks said nothing. I ran PlanSummaryTests and they pass (16 in the selection). Salon's own checks also passed: build, and 7,018 tests. - The plan's document is right: d.2 is ticked with `by SAL-TK-197`, and d is ticked because d.1 and d.2 are now both built. Design section 8 of docs/salon/design.md was updated to match the code. | 36340 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,018 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
