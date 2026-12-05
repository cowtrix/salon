---
task: 20261205-0310-reviewed
address: SAL-TK-209
workflow: reviewed
steps: SAL-PL-18g
stopped: reviewed
started: 2026-12-04T16:10:34Z
ended: 2026-12-04T16:39:16Z
branch: sal/tk-209
base: 125303193a4b1bd993e8329946c601130e6bb4b1
tokens: 615276
by-model: claude-opus-5-5=91577, claude-sonnet-5-5=432122
budget: 0
---

# Task 20261205-0310-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> PROVIDER. `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `Outcome` (~91-114) turns a limit ending into an ordinary failure through `Failed`, by a nonzero exit or `is_error`. I found no recording of a limit ending: `tests/Salon.Providers.ClaudeCode.Tests/Fixtures` holds only compaction, edit and verdict. Say in your last message whether your test input is recorded or shaped on the line's message. Which field of the stream carries the text on a real limit ending is not verified. Recognise it narrowly: an agent's own text that mentions a limit, in a result that succeeded, is no limit. A reset such as "resets 5:50am" has no date or zone: read it as the next such local time, take the clock as an input so that `ClaudeStream` stays repeatable, and carry no time where it cannot be read. `AgentFinished` is in `src/Salon.Providers.Abstractions/IAgentProvider.cs` (~148). `FakeProvider.cs` has to script it for steps and for conversation turns (~100-205). Verify steps go through the same `Outcome`: a limit is no failed verdict.
>
> TASK. `Driver.cs`: the provider's events are read ~2167-2199; after that the step is judged (~2217 on) and `StepFinished` appended. A step stopped at the limit must not be recorded as failed, count for a loop, an attempt's time-out or escalation, and `resume` must run it again; see what becomes of what its agent had written, and of a `cannot_do` or questions it had made, and say what you chose. `ResumeAsync` (~358-393) and the loop's budget stops (~966-1000) show how a stop that is resumed works today; `Events.cs`, `TaskState.cs` (~295, ~351), `Planner.cs` (~32-70) and `TaskView.cs` are named in the line. Whatever reads a task's standing needs to treat the new stop deliberately: search the readers of `TaskOutcome.BudgetExceeded` and `LimitUntil` (plan scheduling and escalations, owner and Desk news, `Format.cs` ~85, `InterveneCommands.razor`, `Salon.Cli`). A new `TaskOutcome` value or a new event must leave old logs reading as before.
>
> TURNS. `ConversationHost.cs` `TurnAsync` (~144-218) records `TurnFinished` with `Succeeded = false` for any failure, and `RunTurnAsync` (~133-139) gives a second turn where the session was lost. In `Salon.Core/Conversation.cs` (~332-344) a failed turn raises `FailedUpTo`, after which `Owner.Waits` (`Owner.cs` ~132) and `Escalations.cs` (~90-95) treat what the owner was told as gone up. A turn ended by the limit must leave it pending and still the agent's, for an owner and for the Desk, and none may start before the reset time where one is known. Follow every place that starts a turn (`Salon.Cli/Program.cs` ~680-815, `OwnerRoom.cs`, `DeskRoom.cs`, `OwnerNews.cs`, and whatever in the host launches them), so that nothing spins on a turn that is refused or records a refusal over and over while waiting: `TurnRefused` also raises `FailedUpTo`. Where no reset time is known, say what keeps turns from being started again at once.
>
> LIMITS. Core holds no text of any provider. No change outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> DONE. The page shows the task as waiting for the provider's limit, with the reset time where known, and a scene in `src/Salon.Mock` (`Scenes.cs`, `MockTask.cs`) shows it; check it with `look` if the project serves it. `design.md` says the rule. Tests cover the recognition (with and without a readable reset time), a stopped task that is not escalated, uses no loop count and runs the step again on resume, and a turn that keeps what it was to be told and is not followed by another before the reset. Existing tests pass.
>
> The step's line, as the user approved it: **Stop at the provider's limit.** `ClaudeStream.cs` in `src/Salon.Providers.ClaudeCode` recognises the provider's usage-limit ending, such as "You've hit your 5-hour limit · resets 5:50am". `AgentFinished` in `IAgentProvider.cs` of `src/Salon.Providers.Abstractions` carries the limit, with the reset time where it can be read, and `FakeProvider.cs` can script it. Core holds no text of any provider. A task so stopped is not escalated, uses no loop count, and `salon resume` runs the step again (`Events.cs`, `TaskState.cs`, `Planner.cs` and `TaskView.cs` in `src/Salon.Core`; `Driver.cs` in `src/Salon.Engine`). An owner's or Desk's turn that ends so keeps what the turn was to be told, and no further turn starts before the reset time, where one is known (`Conversation.cs`; `ConversationHost.cs`, `OwnerNews.cs`, `OwnerRoom.cs` and `DeskRoom.cs`). The page shows the task as waiting for the provider's limit (`Format.cs` and `InterveneCommands.razor` in `src/Salon.UI`, and a scene in `src/Salon.Mock` to `look` at). `design.md` says so. Tests use recorded output of the provider, or output shaped on the message above where no recording can be found, and the task says which.
>
> This is step SAL-PL-18g of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step `SAL-PL-18g`: a task that hits the provider's usage limit now waits to be resumed instead of failing. I ticked the step in the plan. The last build passes.  **Test input:** it is **shaped on the message in the step line, not recorded**. I found no recording of a real limit ending.  ## What it does - **Recognition:** the Claude Code adapter reads a limit line from the result text, the errors list or stderr, but only when the session did not succeed. An agent merely mentioning a limit doesn't count. "resets 5:50am" is read as the next such local time, and no time is carried if it can't be read. - **Tasks:** a stopped step isn't recorded as failed, isn't escalated and uses no loop count. This holds for verify steps too. `salon resume` runs it again, and the command line exits with a new code, 5. - **Owner and Desk turns:** the turn keeps what it was to be told, and no turn starts before the reset time. - **No reset time:** turns are held for 15 minutes, or until you say something. Held turns record nothing. - **Page and docs:** the task shows "Waiting for the provider's limit", with the reset time where known, and Resume and Decline buttons. The `provider-limit` mock scene shows it, and `design.md` states the rule.  ## Choices I made - Files the stopped agent had written are discarded, and the same attempt runs again from its base. - A `cannot_do` it had already made still counts, so the task is recorded as blocked. - Questions it had asked stay in the log. - You may resume before the reset time. Nothing resumes a task automatically.  ## Limitation After a hold, plan owners and escalations passed up from plans are started again automatically. Your message to the Desk, or a Desk turn about its own task's escalation or gate, waits until something else asks for a turn. A failed turn behaves the same way today.  ## Testing - All UI tests passed (3409). My last change after that run was to the banner's spacing, which I checked by building and looking at the page. - A Core run had one failure, caused by the new step status having no test log. I added one, and the `TaskViewTests` run then passed. I didn't rerun all of Core afterwards. - In Engine I ran only selected classes, including the new limit tests. Some of those runs came before the last page and mock-scene fixes. - No test covers the hold in `OwnerNews`, `PlanRunner` or `DeskFeed`, and none covers the new page banner and buttons.  ## Not verified - I don't know which stream field carries the text on a real limit ending, or what other wordings the provider uses. - A limit reported by a session that exits successfully would not be recognised. - I made no run against the live provider. | 432122 | 804e9c05 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not a fault: `ClaudeStream.Limit` (src/Salon.Providers.ClaudeCode/ClaudeStream.cs) matches only when the session failed and a whole line is the harness's limit line. It reads the result text, `errors` and stderr, because which field carries the line on a real ending is not known. A reset is read as the next such local time against the `TimeProvider` passed in. A reset it cannot read gives a limit with no time. `ProviderLimitTests` says its input is shaped on the line's message, not recorded, as the brief asked. - Not a fault: in Driver.cs (~2227-2239) a `cannot_do` is still taken at its word before the limit is looked at. Otherwise the step appends `ProviderLimitReached` and returns: no `StepFinished`, no loop count, no escalation. `ResumeAsync` appends `ProviderLimitResumed` and removes the working copies, so the same attempt runs again from its base. Questions stay. design.md records this choice. - Not a fault: `ProviderLimitDrivingTests` is in the process tier, so the check's filter skipped it. I ran it by name with `ProviderLimitTests`, the conversation test and the TaskView test: all 16 passed. - Not a fault: `TurnFinished.AtLimit`/`Until` are written only when set, and the new events are new types, so old logs read as before. A turn ended at the limit does not raise `FailedUpTo`, so `Owner.Waits` and `Escalations.Ended` keep what was told pending. `HeldAtLimit` is checked in `RunTurnAsync` before any refusal is recorded. It is also checked in `OwnerNews.Due`/`Pass` and `DeskFeed.Wake`. `PlanRunner` keys its de-duplication on the limited turn's number, so a turn is asked for again after the reset. Where no reset is known, turns wait `UnknownLimitPause` (15 minutes), or until the person speaks. - Not a fault: `Owner.Events` (src/Salon.Core/Owner.cs:187) does not tell a plan's owner of a task stopped at the provider's limit, and `Owner.Escalated` does not count it. That matches 'not escalated', since resuming is the user's move. The Desk's standing and report text do cover it. - Not a fault: with `look` on scene `provider-limit`, the task page shows 'Waiting for the provider's limit · resets <time>' with Resume and Decline buttons. The other task shows the same banner with no time. The step reads 'Provider limit'. - Not a fault: the plan step g is ticked, and the diff builds every part its line names. | 183154 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,149 tests passed

## Tool calls

- implement attempt 1: `build` 4, `look` 9, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `test` 1, `build` 1, `look` 1

## Session compressions

- implement attempt 1: 2

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Format.cs`
- `tests/Salon.Core.Tests/TaskViewTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/ProviderLimitDrivingTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
