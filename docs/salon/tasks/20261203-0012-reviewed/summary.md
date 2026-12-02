---
task: 20261203-0012-reviewed
address: SAL-TK-114
workflow: reviewed
steps: SAL-PL-7d
stopped: reviewed
started: 2026-12-02T13:12:23Z
ended: 2026-12-02T14:34:51Z
branch: sal/tk-114
base: 86f554ffe970c17d36d4f34f9a73b019527887e8
tokens: 110591
budget: 0
---

# Task 20261203-0012-reviewed

## Task

> An answer is to be dated where it was given. Today every task event is stamped with `GetUtcNow()` (`src/Salon.Engine/Driver.cs`, about line 815), and `Threads` in `src/Salon.Core/PromptBuilder.cs` (about lines 315-337) writes `reply.At` and `withdrawn.At` as they stand, so an answer given in the morning east of UTC is dated the day before.
>
> Wanted: an answer, a withdrawal and the person's other words carry the date of the machine that recorded them, and the planner's prompt gives that date. "Carry" means the record itself holds it (for instance `At` stamped with the local offset of the driver's `TimeProvider`, as `GetLocalNow()` gives), so that a prompt built later or on a machine in another zone gives the same date. Converting to the reading machine's zone when the prompt is built does not do that. The instant must stay right: whatever orders or subtracts these times (waits, spending periods, feeds) must behave as before. Logs already written with `+00:00` must still read, and need no migration.
>
> "The person's other words": the plan does not list them. Take it to be the other text of the person's that is recorded and reaches the planner's prompt: follow-up replies in a question's thread, and the notes they give when they have a step run again or send work back (`Retried`, `GateSentBack`; the prompt quotes notes about `PromptBuilder.cs` lines 62-66 and 98, today with no date). Look for any other such text, including the plan's revise path and the request a person gave a task themselves, and look at the other places that stamp what a person records (`ConversationHost.cs` about line 231, `PlanLog.cs` about line 92, `PlanLandings.cs` about line 220) to see whether their words reach a planner. Note that a retry note may be written by a plan's owner or someone other than the person: do not present those as the person's words. In your result say what you counted among "other words" and what you left out, and why.
>
> The same `Threads` text also reaches the plan's reviewer, which should show the same date. The templates `answers.md` and `asked.md` already tell the planner and reviewer to quote the date; their wording need not change, and `plan.md`, `questions.md` and `review-plan.md` are being reworded by step a of this plan (merged), so leave them alone.
>
> Tests, with a `TimeProvider` whose local zone has an offset that moves the day (for instance a UTC time late in the evening with a positive offset, and one early in the morning with a negative offset): a reply, a withdrawal and each other kind of word you cover are recorded with that offset, and the planner's prompt gives the local date, not the UTC one. See `tests/Salon.Engine.Tests/QuestionAnswerTests.cs` and the prompt tests in `tests/Salon.Core.Tests`.
>
> The step's line, as the user approved it: An answer is dated where it was given. An answer, a withdrawal and the person's other words carry the date of the machine that recorded them, and the planner's prompt gives that date. Tests with an offset that moves the day.
>
> This is step SAL-PL-7d of the plan in docs/salon/plans/SAL-PL-7-planner-follow-ups.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: claude was stopped after 30 minutes without finishing. | 0 | 891815ce |
| implement | 2 | claude-sonnet-5-5 | passed: An answer, a withdrawal and the person's other task records are now stamped with the driver's local time and offset, and the planner's prompt gives that date. I ticked `SAL-PL-7d`. **I could not verify any of it:** one `build` call and one targeted `test` call (`QuestionAnswerTests`, `QuestionRoundTests`, `InterveningTests`, `QuestionThreadTests`, `HardeningTests`) each timed out after 660 s with no result. Salon's `check` step is the first real verification.  ## What changed - **Stamping:** task events in `Driver.cs` now use `GetLocalNow()`. The record keeps the offset and the instant is unchanged. Old `+00:00` lines are ordinary offsets, so they need no migration. - **Prompt:** dates are formatted from the record's own offset, with no conversion. The planner and the reviewer get the same `Threads` text. - **Notes on a re-run:** the note now carries its date. I also reworded it to "## A note on why this step runs again" / "It was given on {date}:". The old heading said it came from the person who looks after the task, but a plan owner's retry goes through the same command and is recorded under the same user name. The record can't tell the two apart, so the prompt no longer names an author. I updated both `InterveningTests` files to match. - **Tests:** `QuestionAnswerTests` and `QuestionRoundTests` use offsets that move the day in both directions.  ## What counted as the person's "other words" **Counted:** - first and follow-up replies, options taken, and withdrawals; - notes on `Retried` and `GateSentBack`; - the request a person gave a planning task themselves, dated from `TaskStarted`.  **Left out:** - **Plan landing revise (`PlanLog.cs`, `PlanLandings.Revise`):** the note goes to the plan's owner, not a planner. - **`PlanLandings.cs` around line 220 (`LandingMerged`):** it holds none of the person's words. - **`ConversationHost.cs` around line 231:** this is conversation records for the Desk and plan owners. I found no route from them to a planner's prompt. - **Gate rejections and give-up reasons:** they end the task, so no later planner prompt quotes them.  Those other places still stamp UTC. These exclusions come from reading and searching the code, not from running it.  ## Still to check - I checked only by search that other uses of these times are unaffected. The task summary's `Stamp` converts to UTC explicitly. I did not review every screen that displays a task event's time. - If an owner's retry notes should be attributed rather than left unnamed, `Retried` would need to record who wrote the note, passed through the `retry --note` command. I did not do that. | 71549 | 0c7e7e95 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. `Driver.cs:815` now stamps task events with `GetLocalNow()`. The instant does not change: nothing that orders or subtracts these times reads the wall clock (`Spending.cs:90` and `UsagePage.razor` convert explicitly; `Format.Time` and `Format.Day` use `ToLocalTime`; `SummaryWriter.Stamp` and `PlanSummary.Stamp` use `ToUniversalTime`). Old `+00:00` logs read as before. - `PromptBuilder.Date` (`PromptBuilder.cs:360`) formats `At` with the offset it was recorded with, with no conversion. Replies and withdrawals in `Threads` use it, so the planner and the plan's reviewer show the same date. - Other words covered: retry and send-back notes are now `StepNote` (text plus `At`) and are dated in the prompt. Their heading (`PromptBuilder.cs:73`) no longer says they are the person's, because a plan owner's retry also records the user name in `By`. The request of a planning task the person started themselves is dated from `TaskStarted.At`; one the Desk dispatched is not. The other stamping places (`ConversationHost.cs`, `PlanLog.cs`, `PlanLandings.cs`) and the revise path's `LandingRevised` note are left on UTC. Those notes reach the owner and the mend tasks, not a planner, so leaving them out is justified. - Tests: `QuestionAnswerTests` covers UTC 22:30 at +10 and UTC 02:30 at −8, both of which move the day. It checks the recorded offset and the planner's date for the request, two replies, a withdrawal, a retry note and a send-back note. `QuestionRoundTests` checks the planner and the reviewer from an offset record. The selected classes pass: 30 in Core and 78 in Engine. - Minor: the comment at `PromptBuilder.cs:54` is close to narrating why the code is there. It is acceptable. - Not verified: I cannot see the author's result, so I could not check that it lists what was counted among the person's other words and what was left out. | 39042 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,231 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `report` 2
- implement attempt 2: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Core.Tests/QuestionRoundTests.cs`
- `tests/Salon.Engine.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/QuestionAnswerTests.cs`
