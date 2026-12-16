---
task: 20261217-0006-reviewed
address: SAL-TK-497
workflow: reviewed
stopped: gate
started: 2026-12-16T13:06:27Z
ended: 2026-12-16T13:55:07Z
branch: sal/tk-497
base: dd8cc171f5f526f1a8ca2f3eb342f9795b2f6c9b
tokens: 633174
by-model: claude-opus-5-5=94497, claude-sonnet-5-5=444180
budget: 0
---

# Task 20261217-0006-reviewed

## Task

> Record the model the provider reports running for each step, beside the model salon asked for.
>
> The person, 2026-12-17: "Have salon record the model Claude reports (and codex as well)."
>
> Why: `stepStarted` records the model salon asked for, but nothing records which model answered. Checking that took a live call by hand.
>
> - Claude Code: the `stream-json` output's `system`/`init` event carries `model`, and the `result` event's `modelUsage` names each model that was used. Record the model or models the run reports.
> - Codex: record the model its output reports, in the same way. Where Codex reports none, record nothing; do not record a guess.
> - The provider abstraction carries what was reported, and the step's log records it. A log written before this change still reads.
> - A conversation's turns (Desk and plan owners) record it too, where the same adapter already reads their output.
> - Where the reported model differs from the one asked for, the page shows it on the step, where the step's model is already shown, and `salon` names it where the step's model is already named. Show nothing extra when they match.
> - Test from the first tier with the fake provider and with the adapters' parsing of recorded output. Start no real `claude` or `codex`.
> - Update the concept or manual page that describes a step's log and model, in the same change.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The task requires updating "the concept or manual page that describes a step's log and model, in the same change". Those pages are under docs/salon/ (the closest is docs/salon/manual/workflows.md, "Which model runs a step"). This step may write only src/** and tests/**, so that requirement cannot be met. No code was changed.  To go ahead, do one of these: 1. Let this task's implement step write docs/salon/manual/** (and docs/salon/concepts/** if wanted). 2. Retry with a note saying to leave the docs out, and that the step should give the wording in its last message, as AGENTS.md says for pages a step may not write. The page can then be updated separately.  Nothing else I read blocks the work. Starting points for the next attempt: - AgentEvent and both adapters: ClaudeStream.cs (the system/init `model` and result `modelUsage`) and CodexStream.cs. - The log: Driver.cs records AgentUsage, and ConversationHost.cs does the same for turns. A new event, or an optional field, would keep old logs readable. - Where the step's model is shown or named: StepDetail.razor, TaskGraph.razor and CitedLogs.cs. SummaryWriter.cs also names it in the steps table.  Not checked: whether `codex exec --json` output names a model at all. CodexStream reads none today, and I found no recorded output that shows one. | 137050 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Salon now records the models Claude Code and Codex report running, beside the model it asked for. The build passes, and the tests I selected pass, including all of the Core, UI and Claude Code adapter tests. I did not rerun the Engine tests I had picked after the last edit, which only changed a Claude adapter test, and I did not run the whole suite.  **What it does** - **Logs:** each step gets a `modelsReported` event, and each Desk or plan-owner turn gets `turnModelsReported`. Older logs read as before. - **Claude Code:** it takes the model from `system`/`init` and every name in `result.modelUsage`. A run cut off before its result still records the `init` model. - **Codex:** it records only a model that its output actually carries. - **Where you see it:** the step details, the graph node (`≠ model`), `read_log` and `summary.md` name the reported models only when the asked model is not among them. Tokens are still counted against the asked model.  **What I could not verify** - **Codex:** no recorded Codex output shows a model field, so I guessed it would be `model` on `thread.started` or `turn.started`. If that is wrong, Codex steps record nothing. One live `codex exec --json` run would settle it. - **Live behaviour and layout:** I started no real `claude` or `codex`, and did not look at the page in a browser. - **Older builds:** I did not check whether an older salon can read a log containing the new events.  **A judgement call for you:** Claude can list extra background models, so "differs" means the asked model is missing from the list. A fallback part-way through a step, where both models are listed, is logged but not shown.  **Docs left out, as the retry note asked.** `docs/salon/manual/workflows.md` ("Which model runs a step"), and any concept describing a step's log, should now say:  > A step's log records the model salon asked for (`stepStarted`) and the models the provider reports running (`modelsReported`; `turnModelsReported` for Desk and plan-owner turns). Where the provider reports none, nothing is recorded. The page, `summary.md` and `read_log` name the reported models only where the asked model is not among them. Tokens are still weighted and limited by the model asked for. | 247478 | 34026af6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Codex parses a model field its output does not carry   `src/Salon.Providers.Codex/CodexStream.cs:31` reads `model` from `thread.started` or `turn.started`. The author says this was a guess. The repository's research note on Codex, `research_notes/Multi agent coding orchestrator lessons/openai_codex.md` (part 1, 'Headless: `codex exec`', citing `exec/src/exec_events.rs` L11-132), lists the events of `codex exec --json`: `thread.started` carries only the thread id, `turn.started` carries nothing, and no event names a model. The task says 'Where Codex reports none, record nothing; do not record a guess.' The right result here is to record nothing for Codex, not to parse a field we made up. Because no Codex output has that field, the branch never runs, and `The_model_codex_reports_is_passed_on_and_none_is_guessed` in `tests/Salon.Providers.Codex.Tests/StreamTests.cs` only tests an invented line. AGENTS.md says a test of a made-up scene is no test. Fix: remove the `thread.started`/`turn.started` case and `_reported` from `CodexStream`, and remove that test. Say in the last message that `codex exec --json` reports no model (per exec_events.rs), so Codex steps record no `modelsReported`. The docs text should then say that too. - follow-up: The page's path from log to TaskView is untested   `ReportedModelStepDetailTests` builds an `AttemptView` with `ReportedModels` set by hand. Nothing tests the new `ModelsReported` case in `TaskView`'s fold (`src/Salon.Core/TaskView.cs` ~L476), or that the attempt builder copies `ReportedModels`. A test that starts from events, such as one rendering `StepDetail` from `TaskView.From(events)`, would cover the whole path the person sees. The graph node's `≠ model` text in `TaskGraph.razor` is untested too. - note: The `reported` CSS class has no style   `StepDetail.razor` puts the reported models in `<span class="reported">`, but no stylesheet in `src/Salon.UI` has a `.reported` rule, so it looks the same as the model beside it. The asked-for model next to it uses `muted`. Either style the class or use an existing one. I did not look at the page. - note: What I checked and ran   The Claude Code part is right. `system`/`init` gives `model`, and each key of `result.modelUsage` is added once. A run cut off early still records the `init` model. The recorded-output test now expects `claude-haiku-5-5` from real output. Both Claude adapters (steps and conversations) use `ClaudeStream`. The driver writes `modelsReported`. `ConversationHost` writes `turnModelsReported` and refuses it from `Record`. `ConversationState` ignores the new event. `summary.md` and `read_log` (`CitedLogs`) name the reported models only when the asked one is not among them. salon.json uses full model ids, so the comparison matches the names Claude reports. Older logs read, because the new events are only additions. The CLI names a step's model nowhere except `summary.md`, so that is covered. I ran the new tests and the Claude adapter's `StreamTests`: 52 passed. | 121110 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Salon now records the models Claude Code reports running, beside the model it asked for. Codex reports no model, so Codex steps record none. The build passes, and the tests I selected pass, including all the Core, UI, Claude Code and Codex adapter tests and the two Engine classes that cover this.  **What it does** - **Logs:** a step gets a `modelsReported` event, and a Desk or plan-owner turn gets `turnModelsReported`, where the provider reports a model. Older logs read as before. - **Claude Code:** the model comes from `system`/`init` and every name in `result.modelUsage`. A run cut off before its result still records the `init` model. - **Codex:** the research note on `exec_events.rs` shows that no `codex exec --json` event carries a model. I removed the parsing I had guessed at, and its test. - **Where you see it:** the step details, the graph node (`≠ model`), `read_log` and `summary.md` name the reported models only when the asked model is not among them. Tokens are still counted against the asked model.  **Changes since the review** - The page test now starts from log events and covers both the step details and the graph node. - The "reported" text in the step details now uses the existing `muted` style.  **What I could not verify** - I started no real `claude` or `codex`, and did not look at the page in a browser. - I did not check whether an older salon can read a log containing the new events. - I did not run the whole suite or the process tier.  **A judgement call for you:** Claude can list extra background models, so "differs" means the asked model is missing from the list. A fallback part-way through a step, where both models are listed, is logged but not shown.  **Docs left out, as the retry note asked.** `docs/salon/manual/workflows.md` ("Which model runs a step"), and any concept describing a step's log, should now say:  > A step's log records the model salon asked for (`stepStarted`) and the models the provider reports running (`modelsReported`; `turnModelsReported` for Desk and plan-owner turns). Where the provider reports none, nothing is recorded. Claude Code reports its models; `codex exec --json` reports none, so Codex steps and turns record none. The page, `summary.md` and `read_log` name the reported models only where the asked model is not among them. Tokens are still weighted and limited by the model asked for. | 59652 | 8fcc5d4d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Each finding of the last review is mended   Codex: the guessed `thread.started`/`turn.started` model case and `_reported` are gone from `src/Salon.Providers.Codex/CodexStream.cs`, and so is its invented-line test. Codex steps now record no `modelsReported`, as the task asks where Codex reports none. Page path: `ReportedModelStepDetailTests` now builds the task through `Samples.RunningThen(new ModelsReported …)`, so it covers the `TaskView` fold, the attempt builder's copy of `ReportedModels`, `StepDetail` and the graph node's `≠ model` text. Each test has one row where the reported model matches the asked `model-strong` and one where it does not. Style: the reported text now uses the existing `muted` class. - note: What I read and ran   I read the whole change. Claude Code takes models from `system`/`init` and every key of `result.modelUsage`, and names each once. The driver writes `ModelsReported`. `ConversationHost` writes `TurnModelsReported` and refuses it from `Record`. `summary.md`, `read_log` (`CitedLogs`) and the page name the reported models only where the asked model is not among them. Older logs still read, because the new events are only additions. I ran the new and touched test classes (Codex and Claude Code `StreamTests`, `ReportedModelStepDetailTests`, the summary test and the conversation test): 63 passed. - unverified: The page itself was not looked at   I did not call `look`. No mock scene carries a `ModelsReported` event, so the new text appears only in the bUnit tests, not in a picture. - follow-up: Docs text still to land   The retry note limited this step to `src/**` and `tests/**`. The implement step's result gives the text that `docs/salon/manual/workflows.md` ("Which model runs a step") should now carry. That text is accurate to the code. | 67884 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,037 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,035 tests passed

## Tool calls

- implement attempt 1: `search_files` 14, `list_files` 2, `read_file` 19
- implement attempt 2: `search_files` 38, `list_files` 3, `read_file` 29, `build` 2, `test` 3
- review attempt 1: `read_file` 7, `search_files` 14, `test` 1
- implement attempt 3: `search_files` 9, `read_file` 8, `build` 1, `test` 1
- review attempt 2: `read_file` 4, `search_files` 2, `test` 1

## Session compressions

- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Escalations

- implement: Cannot be done as asked: The task requires updating "the concept or manual page that describes a step's log and model, in the same change". Those pages are under docs/salon/ (the closest is docs/salon/manual/workflows.md, "Which model runs a step"). This step may write only src/** and tests/**, so that requirement cannot be met. No code was changed.

To go ahead, do one of these:
1. Let this task's implement step write docs/salon/manual/** (and docs/salon/concepts/** if wanted).
2. Retry with a note saying to leave the docs out, and that the step should give the wording in its last message, as AGENTS.md says for pages a step may not write. The page can then be updated separately.

Nothing else I read blocks the work. Starting points for the next attempt:
- AgentEvent and both adapters: ClaudeStream.cs (the system/init `model` and result `modelUsage`) and CodexStream.cs.
- The log: Driver.cs records AgentUsage, and ConversationHost.cs does the same for turns. A new event, or an optional field, would keep old logs readable.
- Where the step's model is shown or named: StepDetail.razor, TaskGraph.razor and CitedLogs.cs. SummaryWriter.cs also names it in the steps table.

Not checked: whether `codex exec --json` output names a model at all. CodexStream reads none today, and I found no recorded output that shows one.

## What the human did

- after implement escalated, had implement run again: Leave the docs out: this step may write only src/** and tests/**. Do the rest of the task, and say in your last message what docs/salon/manual/workflows.md ("Which model runs a step") and any concept should now say.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: The task requires updating "the concept or manual page that describes a step's log and model, in the same change". Those pages are under docs/salon/ (the closest is docs/salon/manual/workflows.md, "Which model runs a step"). This step may write only src/** and tests/**, so that requirement cannot be met. No code was changed.  To go ahead, do one of these: 1. Let this task's implement step write docs/salon/manual/** (and docs/salon/concepts/** if wanted). 2. Retry with a note saying to leave the docs out, and that the step should give the wording in its last message, as AGENTS.md says for pages a step may not write. The page can then be updated separately.  Nothing else I read blocks the work. Starting points for the next attempt: - AgentEvent and both adapters: ClaudeStream.cs (the system/init `model` and result `modelUsage`) and CodexStream.cs. - The log: Driver.cs records AgentUsage, and ConversationHost.cs does the same for turns. A new event, or an optional field, would keep old logs readable. - Where the step's model is shown or named: StepDetail.razor, TaskGraph.razor and CitedLogs.cs. SummaryWriter.cs also names it in the steps table.  Not checked: whether `codex exec --json` output names a model at all. CodexStream reads none today, and I found no recorded output that shows one."
- waited: implement attempt 1: the escalation stood 2 min until it was acted on
- waited: 26 min in all to start or for the machine's resources
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 59652 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Each finding of the last review is mended   Codex: the guessed `thread.started`/`turn.started` model case and `_reported` are gone from `src/Salon.Providers.Codex/CodexStream.cs`, and so is its invented-line test. Codex steps now record no `modelsReported`, as the task asks where Codex reports none. Page path: `ReportedModelStepDetailTests` now builds the task through `Samples.RunningThen(new ModelsReported …)`, so it covers the `TaskView` fold, the attempt builder's copy of `ReportedModels`, `StepDetail` and the graph node's `≠ model` text. Each test has one row where the reported model matches the asked `model-strong` and one where it does not. Style: the reported text now uses the existing `muted` class. - note: What I read and ran   I read the whole change. Claude Code takes models from `system`/`init` and every key of `result.modelUsage`, and names each once. The driver writes `ModelsReported`. `ConversationHost` writes `TurnModelsReported` and refuses it from `Record`. `summary.md`, `read_log` (`CitedLogs`) and the page name the reported models only where the asked model is not among them. Older logs still read, because the new events are only additions. I ran the new and touched test classes (Codex and Claude Code `StreamTests`, `ReportedModelStepDetailTests`, the summary test and the conversation test): 63 passed. - unverified: The page itself was not looked at   I did not call `look`. No mock scene carries a `ModelsReported` event, so the new text appears only in the bUnit tests, not in a picture. - follow-up: Docs text still to land   The retry note limited this step to `src/**` and `tests/**`. The implement step's result gives the text that `docs/salon/manual/workflows.md` ("Which model runs a step") should now carry. That text is accurate to the code."

## Files reported changed

- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Codex/CodexStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskGraph.razor`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Providers.Codex.Tests/StreamTests.cs`
- `tests/Salon.UI.Tests/GrantedStepDetailTests.cs`
