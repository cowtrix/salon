---
task: 20261205-0700-reviewed
address: SAL-TK-218
workflow: reviewed
steps: SAL-PL-18w
stopped: reviewed
started: 2026-12-04T20:00:38Z
ended: 2026-12-04T20:19:37Z
branch: sal/tk-218
base: 3cfc0628722973822d536ff54f9e1dcbb2a6a671
tokens: 262017
by-model: claude-opus-5-5=42679, claude-sonnet-5-5=176659
budget: 0
---

# Task 20261205-0700-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## The report
> - `src/Salon.Core/Desk.cs`: `Report` (~563-611) says files (~587-593) and tokens (~594-597). `Status` (~638-711) says tokens at ~647 and files at ~707-708. `Files` (~844-850) takes every attempt with `Succeeded ?? !Interrupted`. `Report` is used by `Owner.cs` ~189 and `Salon.Engine/DeskRoom.cs` ~173.
> - `Driver.RunOnProviderAsync` (`src/Salon.Engine/Driver.cs` ~2343-2379): a passed or asking author attempt commits; an author attempt stopped at its time also commits ("stopped at its time") and is then finished as not succeeded, with `Commit` and `Files`. A scope violation, a refusal ("cannot do") and a provider limit return before any commit. `StepFinished.Files` is empty where there is no commit.
> - `TaskView.cs`: `AttemptView.Commit` (~88); the builder fills `Files` from `FileChanged` (~404) and replaces them with `StepFinished.Files` where recorded (~443-447). So an unfinished or interrupted attempt can hold file names that were never committed. Older logs may lack `Files` on `StepFinished`.
> - "Changes the task keeps" means committed and still on the task's branch. I did not check whether any later event moves the branch back and drops an earlier commit (retry, send back, loop, conflict, bring up to date: `TaskView.cs` ~460-533 and the driver). Check that, and do not count what was dropped.
> - Today `Status` says "Files changed so far". An attempt under way has committed nothing; decide how its files read so that they are not counted as kept, and say what you chose.
> - Name the step, attempt and commit for each earlier attempt that did not pass and left committed work, in both `Report` and `Status`. `Report` goes into messages of limited length and `Status` is cut at `StatusLimit`, so keep it short and see that several such attempts cannot swell it without bound.
>
> ## The tokens
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `Finish` (~79-100) emits `AgentUsage` only where `_result` has a `usage`. `Assistant` (~219-232) already reads `message.usage`, but only for `_sessionTokens`, and skips subagent calls for that. The same model call can arrive on several assistant lines (one per content block); I believe they share `message.id`, but confirm it against the recorded stream fixtures in the tests and count each call once. Whether the output count on an assistant line is final is not established, which is one reason such a total is a lower bound. Decide whether subagent calls are counted and say so. Where there is a `result` with usage, report that alone, never both.
> - A session with no `result` still reaches `Finish` after a timeout (`ClaudeCodeProvider.cs` ~137-160). A cancelled or killed driver never gets there, so an interrupted attempt may have nothing.
> - The mark that a figure is a lower bound has to travel: `AgentUsage` (`src/Salon.Providers.Abstractions/IAgentProvider.cs` ~135), `UsageReported` (`Events.cs` ~270, appended at `Driver.cs` ~2223), then `TaskView`. Old logs must still read. These tokens also count toward budgets (`TaskState.Counting` ~387, `Spending.cs` ~70); that follows from reporting them.
> - The report must say "at least N" where only a lower bound is known, and that the use is unknown, not 0, where nothing is known. That includes a total where some attempts are known and an agent attempt has nothing. Check steps and gates run no model and must not make a total unknown. `TaskView.WeightedTokens` is null without weights; keep that case sensible. `Status` says the same as `Report`.
>
> ## Design and tests
> - `docs/salon/design.md`: say what an escalation covers.
> - Tests, as the line asks: a stopped attempt followed by a short failed one reports the first one's files, commit and tokens (`tests/Salon.Core.Tests/DeskTests.cs`, or `DeskEscalationTests.cs` in `Salon.Engine.Tests` for the whole run); a stream cut off before its `result` gives usage, with a repeated message counted once (with the existing Claude Code stream tests). Cover also files never committed being left out, and unknown use reading as unknown.
>
> In your last message, say what you chose where this leaves it open, and whether anything outside your territory should change.
>
> DONE: build and tests pass and what the line says holds. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Report on the whole task.** Read in the code on 2026-12-04, nothing run: `Desk.Report` in `src/Salon.Core/Desk.cs`, which tells an owner and the Desk of an escalation, takes its files from `Desk.Files`, which leaves out every failed or interrupted attempt, also one stopped at its time whose work `Driver` committed. Its tokens are the task's total of `UsageReported`, but `ClaudeStream.Finish` in `src/Salon.Providers.ClaudeCode` gives usage only from the session's `result` line, which a session stopped at its time does not reach. So SAL-TK-179's escalation said "It changed no files. It used 0 tokens" after an attempt of 60 minutes whose changes were kept in a commit, followed by one of seven seconds that met the usage limit; that this is why the total was 0 is inferred from the code. Wanted: what an escalation says of files changed and tokens used covers the whole task. Its files are those of every attempt whose changes the task keeps, and it names the step, attempt and commit where an earlier attempt that did not pass left its work. `Status` says the same. Files that were never committed are not counted as kept. Tokens cover every attempt: a session that ends without a `result` reports what its own messages gave, each model call counted once, and where that can only be a lower bound, or nothing is known, the report says so rather than 0. Files: `Desk.cs` and `TaskView.cs` in `src/Salon.Core`, `ClaudeStream.cs`, and `Driver.cs` as needed. `design.md` says what an escalation covers. Tests: a stopped attempt followed by a short failed one reports the first one's files, commit and tokens; a stream cut off before its `result` gives usage.
>
> This is step SAL-PL-18w of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An escalation's report and `task_status` now cover files and tokens for the whole task. I ticked SAL-PL-18w.  ## What changed - **Files:** every attempt that committed now counts, however it ended. A passed attempt in an old log that doesn't record its commit counts as before. - **Commits from attempts that did not pass:** both views give the step, attempt and 12-character commit. This includes the latest attempt and ones that ended asking. `Report` names the latest 3 and `Status` the latest 10, then "and N earlier". In `Status` the line sits near the top, so the length cut doesn't drop it. - **Tokens:** a Claude Code session with no `result` now reports the sum of its assistant messages' usage, counted once per `message.id` and marked as a lower bound (`AtLeast`). Old logs read as before. - **Wording:** totals read "at least N" if any agent attempt is partial or reported nothing. If that leaves nothing known, they say the use is unknown. Check steps and gates don't affect this. Without weights, no figure is given, as before. - **Design:** `design.md` now says what an escalation covers.  ## Choices - **Attempt under way:** its files appear in `Status` on a separate line, "Written by the attempt under way, not committed and so not yet kept". They are not in "Files changed so far". - **Dropped commits:** I found nothing that removes a recorded commit. Rewinding an interrupted attempt only removes a commit that never got a `StepFinished`. Bringing a task up to date and resolving a conflict keep the earlier history. I found no branch reset for retry, send back or loop. - **Subagent calls:** they are counted, because they are tokens used. - **Calls without a `message.id`:** they are left out, since a repeat couldn't be detected. - **Why it is only a lower bound:** in the recorded `verdict.jsonl` fixture, the input figures add up exactly to the `result`'s. The two calls' output counts add to 21, while the `result` says 480.  ## Verification - The first full run of the selected classes, including the Desk engine tests, had three failures. One was a wrong filter in my new stream test. The other two were older tests affected by the new behaviour. - After fixing them, `StreamTests`, `TaskBudgetTests`, `DeskStatusTests` and `DeskReportTests` all pass. I did not rerun the other classes, since only tests changed after that run. - I updated expectations in `DeskRoomTests` and `TaskBudgetTests`: fake agents that report no tokens now give "unknown" or "at least". In the path-quoting test in `DeskTests`, the failed attempts now explicitly have no commit. - I did not add a whole-run test in `DeskEscalationTests`; the stopped-then-failed case is covered in `DeskTests`. - Nothing was checked against a live Claude Code session.  ## Left outside this step - The page, task summaries and the Desk's own turn usage still show these figures without "at least". A conversation turn cut off before its `result` now records usage too, and `TurnUsage` carries no lower-bound mark. That could be a follow-up. - A cancelled or killed driver still records nothing for its attempt, so that use reads as unknown. - I don't think anything outside the territory needs to change. | 176659 | 98ece35c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against SAL-PL-18w. `Desk.Files` (src/Salon.Core/Desk.cs) now counts every attempt with a commit, plus passed attempts from older logs, so the work of an attempt stopped at its time is counted and uncommitted files are not. `LeftByFailed` names the step, attempt and short commit, with at most 3 in `Report` and 10 in `Status` plus an 'and N earlier' count. `Status` lists the running attempt's files separately as 'not committed and so not yet kept'. - The plan asked whether a dropped commit could still be counted. I checked: every move of the task branch in Driver.cs goes forward (`AdvanceBranch` with an expected head, merges, bring up to date). The only rewind, `RunStep.RewindTo`, is never set (Planner.cs:122 always passes null). So a recorded commit stays on the task's branch, and counting by `Commit` is right. - Tokens: `ClaudeStream` adds up the model calls by `message.id`, taking the highest figure seen for each field, and reports that with `AtLeast` only where no result with usage came. Subagent calls are counted. A call with no id is left out. The flag is passed on through `AgentUsage`, `UsageReported.AtLeast` (left out of the JSON when false, so old logs read) and `AttemptView.HasUsage`/`UsageAtLeast`. `Desk.Used` gives the figure, 'at least N' where any agent's attempt is a lower bound or reported nothing, and 'unknown' where nothing is known. Check steps and gates are skipped because it looks only at steps that run on a provider. Without weights it says nothing, as before. - Tests cover each case the line asks for: a stopped attempt then a short failed one, files never committed, unknown use, lower-bound totals, the cap on named attempts, a recorded stream cut off before its result with a repeated message counted once, and subagent calls. The selected classes pass (DeskReportTests, DeskStatusTests, StreamTests, TaskBudgetTests, DeskReportingTests). design.md says what an escalation covers. Step w is ticked, and that is justified. - Minor, not a reason to fail: an attempt that ended asking a question gets `Succeeded = null` (TaskView.cs:447) and commits its work, so `LeftByFailed` (Desk.cs) lists it under 'attempts that did not pass'. That is true in the letter, but a task whose author asked a question will always carry that line. Leaving out attempts with `Asked` set would make the line mean failures only. - Minor, not a reason to fail: if the driver dies after `Advance` but before `StepFinished` is written (Driver.cs ~2349-2379), the commit is on the branch but the log does not record it, so its files are not counted. This window is narrow and was not covered before either. - Two existing test expectations now read 'at least' or 'unknown', in TaskBudgetTests and DeskRoomTests. The cause is that the Fake provider reports no usage for some agent steps. This follows from the new rule and is not a regression. No package or project references were added, and nothing outside the territory needed changing. | 85358 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,228 tests passed

## Tool calls

- implement attempt 1: `test` 3, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/TaskBudgetTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
