---
task: 20261225-1954-reviewed
address: SAL-TK-893
workflow: reviewed
steps: SAL-PL-85j
stopped: reviewed
started: 2026-12-25T08:54:33Z
ended: 2026-12-25T09:43:38Z
branch: sal/tk-893
base: 6f6257b5f23c4e39e8c0ae225809fa38b78f76c2
tokens: 999703
by-model: claude-opus-5-6=265077, claude-sonnet-5-6=469549
budget: 0
---

# Task 20261225-1954-reviewed

## Task

> Read first: the plan `docs/salon/plans/SAL-PL-85-persistent-implementers.md`, heading "The author's choices". Its rules on sessions are settled and are what `StepSessions.cs` decides by. The parts this step joins are already merged; none needs building again.
>
> ## Where to start
> - `src/Salon.Providers.Abstractions/IAgentProvider.cs`: `StepSession(SessionId, First)` and `StepRequest.Session` (null for a session not kept; only for a provider with `ProviderCapabilities.Resume`), `AgentSessionLost` (nothing was said to the agent; the run then ends as failed), `ISessionRemover.RemoveSessionAsync`. Claude Code and the fake have both; Codex has no `Resume`.
> - `src/Salon.Core/PromptBuilder.cs`, `BuildContinued`: the continued words. Pass `compressed: false`.
> - `src/Salon.Engine/Driver.cs`: `RunStepAsync` (rewind, `StepStarted`, then the working copy, whose folder now has a random part), `RunOnProviderAsync` (request, event loop, then the judging of the run), `Prompted`, `ProviderFor`, and in `DriveAsync` the `default` branch where a task ends or waits.
> - `src/Salon.Core/TaskState.cs`, `Apply`: the fold that must hold what the decision needs. `src/Salon.Core/Planner.cs`: an interrupted attempt runs again under its own number with `RewindTo` set; a new one has the next number and no `RewindTo`.
> - `src/Salon.Engine/ConversationHost.cs`: the same pattern for conversations (new id, `KeptFor` against the time since last use, a lost session recorded).
> - `src/Salon.Core/SalonJson.cs`, `Parse`: how `compressAt` refuses a bad value. `compressed` and `trial` are later steps' values (SAL-PL-85k, SAL-PL-85m): refuse them for now, never read them as something else.
>
> ## Settled: go on or fresh
> - Only author steps that run on a provider with `Resume`, and only with `kept`. A Verify step, another provider and `fresh` give no session, and `StepStarted` then writes no new field, so old logs and the default read as before. New fields are optional, as the newer ones in `Events.cs` are.
> - Only a session whose last attempt has a `StepFinished` may go on. An attempt that was interrupted, or stopped at the provider's limit (`ProviderLimitReached`, no `StepFinished`), is followed by a fresh one.
> - Kept after an attempt that succeeded, asked a question, or ran out of time with its work committed. One that succeeded or asked without changing a file has lost nothing, so it keeps its session too. Not kept after a scope violation, a failed run, no answer, or "cannot be done". Say this reading in your account.
> - "Sent back" is a `LoopIteration` or `GateSentBack` to the step. A question answered, a time-out or a conflict (`ConflictBegun`) is not. An attempt that went on and was then sent back is followed by a fresh one. A `Retried` naming the step means fresh.
> - `KeptFor` is that of the attempt before, compared with the time since its `StepFinished.At` by the driver's clock. None reported means not expired.
> - Compare the provider by its resolved name (`StepStarted.Provider` is null for the task's default) and the model by the one recorded. Effort is not compared.
>
> ## Settled: the driver
> - With a kept session every attempt of the step uses one folder, derived from task and step. `StepStarted` is appended before the working copy is made, yet must say truly whether the session goes on: find out first whether the folder can be made. `AddWorkingCopy` throws `SourceControlException` where the folder is taken. If it cannot be made, use another folder and a fresh session. The doc comment of `WorktreeRootOf` speaks of one folder for each attempt; put it right.
> - The differing files are `Repo.PathsChanged` from the commit the step's last attempt left (`StepFinished.Commit`, or the head then) to the present head.
> - The continued prompt goes through `Prompted`, like the whole one: for a delegated task `Territory` is null and `authority.Told()` is appended.
> - Lost session: act before any judging of the failed run. Record it with step and attempt, then run once more under the same attempt number, with a new session id, `First: true` and the whole prompt. No `StepFinished` for the lost run, so no loop or attempt is used up. State then names the new session. A second loss does not run again. The tool endpoint must be registered while the second run lasts. The existing `SessionLost` event belongs to conversations and has no step or attempt, so give a step its own event and register it in the `[JsonDerivedType]` list (`EventLogFormatTests.cs` checks that list). Do not mark it `Passable`: the fold reads it.
> - Each session begun has a new id; an id is never begun twice.
> - A session given up for a fresh one is removed through the provider that made it, which may not be the step's present one. A removal that fails must not fail the task.
> - When the task is over (approved, rejected, declined, abandoned), remove its sessions. The `default` branch of `DriveAsync` is also reached by a task that only waits (gate, escalation, budget, pause, limit): those keep theirs. Reaching it again after a crash must finish the removal.
> - After the end the state no longer offers a session: a task reopened for a merge conflict (`MergeReopened`) or retried after being declined begins fresh.
>
> ## Tests
> - Copy the fixture of `tests/Salon.Engine.Tests/SessionSizeTests.cs`: its `Writing` workflow, `SimulatedTestRepo`, `FakeProvider` with a `FakeScript`, `repo.Driver(provider)`, `SendBackAsync`, `repo.Events`. No process is started, so no tier trait is needed.
> - Set `FakeScript.Sessions` to a folder, as `KeptSessionTests.cs` does. Without it the fake holds no session: a lost one never shows and every continued run says "fake run 1". With it a missing file gives `AgentSessionLost`, and beginning an id already held fails.
> - `FakeProvider.Requests` holds every request (`Session`, `Prompt`, `WorkingDirectory`). `FakeAttempt` has `KeptFor`, `TimedOut`, `NoAnswer`, `Limit`, `Succeeded`. `RenewedSessionTests.cs` has a clock to move; `ResumeTests.cs` shows an interrupted driver through `Probe`.
> - `StepSessionsTests.cs` tests the decision and its reasons over events alone, one case for each rule above. `AuthorSessionTests.cs` tests what only the driver shows: same folder, prompt, lost session, removal at the end and none at a gate.
>
> ## Documents
> - `docs/salon/manual/architecture.md`: beside the sections the line names, "A compressed session" ends by saying nothing acts on the recorded sizes and kept time. That is no longer true of the kept time.
> - `docs/salon/manual/workflows.md`: the paragraph to rewrite begins "An author run again".
>
> ## Not in this step
> Compressing a session, the trial and its arms, and taking up an interrupted attempt again in its session (step A2 of `observed_fixes_plan.md`).
>
> Done when the tests named in the line pass with the suite, and a task with no `authorSessions` set runs and logs as before.
>
> The step's line, as the user approved it: **An author goes on in its session.** With `authorSessions` set to `kept` in `salon.json` (`fresh`, the default, is as now), a new `src/Salon.Core/StepSessions.cs` decides for each author attempt whether to go on or begin fresh, and why, by the rules under "The author's choices". `StepStarted` records the session id, whether it went on, and why not. The driver makes the step's working copy at the same path each attempt, gives `PromptBuilder` the continued words and the files that differ between the commit the last attempt left and the new base, and on a lost session records it and runs the attempt once more, fresh, with the whole prompt. The driver removes sessions when the task is over. Tests with the fake provider catch an interrupted, discarded or expired session being continued, a session continued on another model or after a second send-back, and one left after the task ends. A new section "An author that goes on" in `architecture.md` says the rules and the setting. The step also changes, under "What a step is given", the sentence that says every attempt starts a session of its own with no memory of another, and the numbered list of what a prompt holds, so that both say what an author that goes on is not given again. The step rewrites the paragraph of `workflows.md` that begins "An author run again" to say that every such author is told its last message takes the place of the one before, that one which starts fresh is given its own result under "Your account last time", and that one which goes on in its session is not given that result again, as the session holds it.
>
> This is step SAL-PL-85j of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-85j` is built: with `authorSessions` set to `kept`, an author run again now goes on in its session, and with no setting tasks run and log as before.  **What changed** - `StepSessions.cs` decides whether each author attempt goes on or starts fresh, and `StepStarted` records the session id, which of the two, and why. - A kept step uses the same working folder each attempt. An author that goes on gets the shorter prompt and the list of files that differ. - A lost session is recorded as a new `StepSessionLost` event, and the attempt runs once more, fresh, with the whole prompt. - Sessions are removed when given up and when the task is over. A task that is only waiting keeps them. - `authorSessions` accepts only `fresh` or `kept`; `compressed` and `trial` are refused for now. - `architecture.md` has the new section "An author that goes on", and `workflows.md` has the rewritten paragraph.  **How I read the rules** - A session is kept after an attempt that succeeded or asked a question (with or without changed files), or that ran out of time with its work committed. - It is not kept after a scope violation, a failed run, no answer, or "cannot be done". - If the step's usual folder is taken, the attempt uses another folder with a new session, and the next attempt doesn't go on in that one.  **Outside the plan's file list:** I also changed `src/Salon.Core/StepSelection.cs`, so that a lost-session event is shown under its own attempt.  **Checks** - The build and the filtered suite passed. After that run I added two driver tests and moved session removal slightly earlier in `Driver.cs`. I then reran the affected test classes, which passed, but not the whole suite. - Not tried with Claude Code or real git: the tests use the fake provider and simulated source control. So it is unverified that Claude Code finds its session when the folder is re-made at the same path. - "Another model" is tested only on the session rules themselves, not through the driver. | 377913 | 6ef68ebc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: architecture.md says a continued author is given the address   `docs/salon/manual/architecture.md`, under "What a step is given": "An author that goes on is not given again what its session holds: items 1 to 4, how to use its tools, and its own last account. It is given the rest as it now stands". Item 5 of the list is "a new plan's or concept's address, and any note on why the step runs again", so the text says the address is given again. It is not: `PromptBuilder.Opening` writes "The plan's address" and "The new concept's address", and `Prompt` skips `Opening` when `inSession` is true. `ContinuedPromptTests.A_continued_author_is_given_every_section_but_those_its_session_holds` holds the same, and the plan lists the addresses among what is left out. The step's line asks for this passage to say what an author that goes on is not given again. Name the address as left out and the note as given, for example by splitting item 5. The instructions for the report are left out too (`tools is not null && !inSession`), and the passage does not say so. - to fix: No test holds which differing files the driver passes   `Driver.RunOnProviderAsync` passes `Repo.PathsChanged(heldTo, head)`, and `RunStepAsync` takes `heldTo` from `before.Left.Commit`. This is one of the things the step's line asks of the driver, and it can only be seen through the driver. No test in `AuthorSessionTests.cs` looks at the list. With an empty list, or with the files changed since the task's base, every new test would still pass, and a continued author would be told the wrong files to read again. `ContinuedPromptTests` covers only the wording for a list it is handed. Add the check from the first tier. In a plain send-back nothing changed since the last attempt, so the prompt must say "None." and must not list `docs/notes/a.txt`, which the author itself wrote. In a case where the head moved after the attempt (a second author's step in the loop, or a conflict's merge), the prompt must name that file and not the author's own. - follow-up: A reply salon sends back at a gate counts as a send-back   `Driver.SendBackForReplies` appends a `GateSentBack` by itself when a person's reply to a question is not in the plan. `TaskState` marks the session `SentBack` for every `GateSentBack`, so an author that had gone on and then only had its question answered this way begins fresh with `SentBackAgain`. That follows the task's words that a `GateSentBack` to the step is a send-back. It does not fit the plan's "A time-out and an answered question keep the session", nor the new sentence in `architecture.md`, "A question answered, a time-out and a conflict do not send back". The result is a fresh session, which is the safe side, so I do not hold the change for it. The plan's owner should say which is meant. `PersonReviews.cs` already tells these apart by `Questions.SendBackOpening`. - follow-up: architecture.md leaves out one reason to begin fresh   The list in "An author that goes on" says an attempt begins fresh where the step's folder cannot be made again. The attempt after that one also begins fresh, as its session was begun in another folder (`FreshBecause.Elsewhere`). The list does not say so, though the log can record it as the reason. - unverified: Claude Code resuming in the re-made folder   The driver's tests of kept sessions use the fake provider and simulated source control. I did not see a real Claude Code session found again by `--resume` after `<step>-session` was removed and made again by git, nor its cache still being read there. The first task run with `authorSessions` set to `kept` would show both. | 332454 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-85j` is built: with `authorSessions` set to `kept`, an author run again goes on in its session, and with no setting tasks run and log as before. Both points the review asked to have fixed are done.  **What the step does** - `StepSessions.cs` decides whether each author attempt goes on or starts fresh. `StepStarted` records the session id, which of the two, and why. - A kept step uses the same working folder each attempt. An author that goes on gets the shorter prompt and the list of files that differ from what it left. - A lost session is recorded as a new `StepSessionLost` event, and the attempt runs once more, fresh, with the whole prompt. - Sessions are removed when given up and when the task is over. A task that is only waiting keeps them. - `authorSessions` accepts only `fresh` or `kept`; `compressed` and `trial` are refused for now. - `architecture.md` has the new section "An author that goes on", and `workflows.md` has the rewritten paragraph. - The plan's step is ticked.  **Fixed after the review** - **What a continued author isn't given:** `architecture.md` now says it is not given the new plan's or concept's address, or the report instructions. Notes on why the step runs again are still given, so the numbered list has them as a separate item. - **One more reason to start fresh:** the same document now says that the attempt after one made in another folder also starts fresh. - **Which changed files are listed:** tests now check this through the driver. An author's own untouched file is not listed, and a file a second author changed afterwards is.  **One thing differs from what the review expected.** It expected "None." in the list after a plain send-back. After a send-back at a gate, the list actually holds the task's `summary.md`, which salon commits at the gate. That file really does differ, so I left the behaviour as it is and the test does not expect "None.".  **How I read the rules** - A session is kept after an attempt that succeeded or asked a question (with or without changed files), or that ran out of time with its work committed. - It is not kept after a scope violation, a failed run, no answer, or "cannot be done". - If the step's usual folder is taken, the attempt uses another folder with a new session, and the next attempt doesn't go on in that one.  **Outside the plan's file list:** I also changed `src/Salon.Core/StepSelection.cs`, so that a lost-session event is shown under its own attempt.  **Left for the plan's owner** - A question reply that salon sends back at a gate counts as a send-back. An author that had already gone on once then starts fresh, although the plan says an answered question keeps the session. - Salon's `summary.md` could be left out of the changed-files list.  **Checks and what is unverified** - The session, continued-prompt and text-rule tests pass (59 tests). I did not rerun the whole filtered suite; the `check` step does. - Nothing was tried with Claude Code or real git. It is unverified that Claude Code finds its session when the folder is re-made at the same path. - "Another model" is tested only on the session rules themselves, not through the driver. | 91636 | 07886c32 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A reply sent back at a gate still counts as a send-back   `Driver.SendBackForReplies` appends a `GateSentBack` when a person's reply to a question is not yet in the plan, and `TaskState` marks the session `SentBack` for every `GateSentBack`. An author that had already gone on once and then only had its question answered this way begins fresh with `SentBackAgain`. The task's words ("Sent back" is a `LoopIteration` or `GateSentBack`) ask for this, but the plan says an answered question keeps the session, and `architecture.md` says "A question answered ... do not send back". The outcome is a fresh session, the safe side. The plan's owner should say which is meant. - follow-up: summary.md is listed as changed after a gate's send-back   By the author's account, the files that differ after a send-back at a gate include the task's `summary.md`, which salon itself commits at the gate. `Repo.PathsChanged(heldTo, head)` does what the task asked, so this is no fault of the change. It tells a continued author to read again a file it has no use for. Leaving salon's own files under `docs/salon/tasks/` out of the list would spare that. - follow-up: Two session paths in the driver have no test   No test in `AuthorSessionTests.cs` covers a session given up after the step moved to another provider, where `RemoveSessionAsync` must find the provider that made it in `_others`, nor a removal that throws, which must not fail the task. I read both paths in `Driver.RemoveSessionAsync` and they look right. The step's line does not name these tests, so I do not hold the change for them. - unverified: Claude Code resuming in the re-made step folder   The driver's tests of kept sessions use the fake provider and simulated source control. I read `GitSourceControl.AddWorkingCopy` and `RemoveWorkingCopy` and saw nothing that stops `<step>-session` being made again at the same path, but no run showed a real Claude Code session found by `--resume` there, nor its cache still being read. The first task run with `authorSessions` set to `kept` would show both. | 197700 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,014 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,015 tests passed

## Tool calls

- implement attempt 1: `read_file` 43, `search_files` 59, `build` 5, `test` 6, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 22, `search_files` 15, `build` 1, `test` 2
- implement attempt 2: `read_file` 8, `search_files` 22, `list_files` 1, `test` 5, `report` 1, 2 refused
- review attempt 2: `read_file` 16, `search_files` 10, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 17 min in all to start or for the machine's resources
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A reply sent back at a gate still counts as a send-back   `Driver.SendBackForReplies` appends a `GateSentBack` when a person's reply to a question is not yet in the plan, and `TaskState` marks the session `SentBack` for every `GateSentBack`. An author that had already gone on once and then only had its question answered this way begins fresh with `SentBackAgain`. The task's words ("Sent back" is a `LoopIteration` or `GateSentBack`) ask for this, but the plan says an answered question keeps the session, and `architecture.md` says "A question answered ... do not send back". The outcome is a fresh session, the safe side. The plan's owner should say which is meant. - follow-up: summary.md is listed as changed after a gate's send-back   By the author's account, the files that differ after a send-back at a gate include the task's `summary.md`, which salon itself commits at the gate. `Repo.PathsChanged(heldTo, head)` does what the task asked, so this is no fault of the change. It tells a continued author to read again a file it has no use for. Leaving salon's own files under `docs/salon/tasks/` out of the list would spare that. - follow-up: Two session paths in the driver have no test   No test in `AuthorSessionTests.cs` covers a session given up after the step moved to another provider, where `RemoveSessionAsync` must find the provider that made it in `_others`, nor a removal that throws, which must not fail the task. I read both paths in `Driver.RemoveSessionAsync` and they look right. The step's line does not name these tests, so I do not hold the change for them. - unverified: Claude Code resuming in the re-made step folder   The driver's tests of kept sessions use the fake provider and simulated source control. I read `GitSourceControl.AddWorkingCopy` and `RemoveWorkingCopy` and saw nothing that stops `<step>-session` being made again at the same path, but no run showed a real Claude Code session found by `--resume` there, nor its cache still being read. The first task run with `authorSessions` set to `kept` would show both."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Core/StepSessions.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/StepSessionsTests.cs`
- `tests/Salon.Engine.Tests/AuthorSessionTests.cs`
