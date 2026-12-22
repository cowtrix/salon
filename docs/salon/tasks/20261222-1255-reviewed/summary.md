---
task: 20261222-1255-reviewed
address: SAL-TK-652
workflow: reviewed
steps: SAL-PL-58b
stopped: reviewed
started: 2026-12-22T01:55:08Z
ended: 2026-12-22T02:10:14Z
branch: sal/tk-652
base: 18d5bda65bb0cf9aaa17efbef51b88cf9439f291
tokens: 301785
by-model: claude-opus-5-5=84820, claude-sonnet-5-5=132145
budget: 0
---

# Task 20261222-1255-reviewed

## Task

> Let an option of the Desk's `choose` fork carry a draft. The draft opens only when the person takes that option. This step does not build sending, dismissing or any page drawing; later steps do those.
>
> What SAL-PL-58a built, so read it first:
> - `src/Salon.Core/Desk.cs`: `DraftMade` (around line 127), `Draft` (with `Replaced` and `Current`) and `DraftActs`, which holds the act names `send_back`, `retry_with_note`, `send_back_landing` and the message act, plus `TextLimit` and the subject words.
> - `src/Salon.Engine/DeskRoom.cs`: `DraftAct` (around line 1058) holds every refusal (act not allowed, decline or revert, empty text, text over the limit, no target, another repository, a target that does not offer the act now) and finds the subject (`GateSubject` and its siblings). It is dispatched near line 625.
> - `src/Salon.Core/Conversation.cs`: the fold of `DraftMade` into `Drafts`, the replacement of an earlier draft for the same target and act, and `ToldTo` withholding a foreign checkout's drafts.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `DraftAct` (around line 521) and the `choose` declaration.
> - The fork: `ForkOption` in `src/Salon.Core/Questions.cs:6` and `Questions.Fork`; the Desk's `Choose` in `DeskRoom.cs` (dispatch around line 615); `ForkAnswers.Record` in `src/Salon.Engine/ForkAnswers.cs:104`; `MachineCommands.AnswerForkAsync` in `src/Salon.Cli/MachineCommands.cs:480`, reached from line 326.
> - The Specialist's `choose` (`src/Salon.Core/SpecialistAgent.cs` and its handler in the engine), and a planning task's `choose` (`Questions.Fork`, `Rights.cs`, `PlanChoices.cs`).
>
> What is wanted:
> - An option of the Desk's `choose` may carry an optional draft: an act, a target and a text. Check it with exactly the same refusals as `draft_act`. Refactor `DraftAct`'s checks into one shared routine so that the two paths cannot drift apart. Take the draft's subject when the fork is put, and record it with the fork in the Desk's conversation log. A refused draft refuses the whole `choose` call, with the reason given.
> - An option that carries a draft is refused when it comes from a Specialist's `choose` or a planning task's `choose`, with a plain reason.
> - The draft is not live while the fork is open. It becomes a live draft (a `DraftMade`, or equivalent in the fold, with a minted draft id as `draft_act` mints one, and the fork's checkout) only when the person takes that option through `ForkAnswers.Record`. It then replaces any live draft for the same target and act, as `draft_act` does.
> - Answering in words alone, or taking another option, opens no draft.
> - The draft keeps the subject taken when the fork was put. Do not refresh it when the option is taken. Step SAL-PL-58c will refuse a send whose subject has moved on.
> - A Desk's fork is answered on the page only, through `MachineCommands.AnswerFork` and `ForkAnswers.Record`. Confirm that `salon answer` and `salon plan answer` do not reach a Desk's fork, so that no terminal command opens a draft. Change the fork's answer in `src/Salon.Cli` only as far as opening the draft needs.
> - Update the `choose` tool's description for the Desk so that it names the optional draft on an option. Do not offer it in the descriptions a Specialist or a planning task reads. An older log, where no fork carries a draft, must fold exactly as before.
>
> Tests (first tier, simulated repository and real logs, like SAL-PL-58a's `DeskDraftToolTests` and `ConversationFoldTests`). They must catch:
> - a draft that is live before its option is taken;
> - a draft opened by an answer in words, or by taking another option;
> - a Specialist's or a planning task's option accepted with a draft;
> - a taken option whose draft leaves the earlier live draft for the same target and act unreplaced;
> - an option draft that `draft_act` would refuse but `choose` accepts.
>
> Docs:
> - In `docs/salon/manual/server.md`, add to the section `A draft from the Desk` that an option of the Desk's fork may carry a draft, which opens when the person takes the option.
> - In `docs/salon/manual/commands.md`, correct the opening paragraph (line 5). It now says that `salon answer` and `salon plan answer` are the terminal's way, after naming a Desk's fork. Say instead that neither command answers a Desk's fork, which is answered on the page only, and that an option of a Desk's fork may open a draft.
>
> Done when: the build and all tests pass, and the five cases above are each caught by a test.
>
> The step's line, as the user approved it: **Drafts on fork options.** An option of the Desk's `choose` may carry a draft, with the same fields and refusals as `draft_act`, which SAL-PL-58a defines. An option of a Specialist's or a planning task's `choose` that carries a draft is refused. The draft takes its subject when the fork is put, becomes live only when the person takes the option, and then replaces a live draft for the same target and act. A fork answered in words alone, or with another option, opens no draft. A Desk's fork is answered on the page only, through `MachineCommands.AnswerFork` and `ForkAnswers.Record`, so no terminal command opens a draft. Tests catch a draft that is live before its option is taken, a draft opened by an answer in words or by another option, a Specialist's or a planning task's option accepted with a draft, and a taken option whose draft leaves the earlier draft for the same target and act live. The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Tools.Mcp` and the fork's answer in `src/Salon.Cli`. The step updates `A draft from the Desk` in `docs/salon/manual/server.md`, and the opening paragraph of `docs/salon/manual/commands.md`. That paragraph now says that `salon answer` and `salon plan answer` are the terminal's way, after naming a Desk's fork among other things. The step corrects the paragraph to say that neither command answers a Desk's fork, and that an option of a Desk's fork may open a draft.
>
> This is step SAL-PL-58b of the plan in docs/salon/plans/SAL-PL-58-send-a-desk-draft-with-one-press.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An option of the Desk's `choose` can now carry a draft, and the draft opens only when the person takes that option. The build and the selected tests pass: `DeskForkDraftTests` and `DeskDraftToolTests` in the Engine tests, and the Core tests for conversation folding and text rules. I did not run the whole suite; salon's check does that.  - **Option draft**: `ForkOption` has an optional `Draft` (act, target, text), written only when set, so older logs fold as before. - **Shared checks**: I moved all of `draft_act`'s refusals into one `CheckDraft` routine in `DeskRoom.cs`. Both `draft_act` and `choose` call it. A refused option draft refuses the whole `choose` call, with the option letter and the reason. - **Put time**: the Desk's `choose` takes the subject and checkout, and mints the draft id, when the fork is put. The option does not refresh them. I also made `MintProposalAddress` count these ids so none repeats. - **Specialist and planning forks**: `Questions.Fork` takes `mayDraft`, which defaults to false, so a Specialist's or planning task's option with a draft is refused. Only the Desk passes true. - **Taking the option**: the fold in `Conversation.cs` opens the draft when `ForkAnswered` takes that option. It replaces a live draft for the same target and act. Words alone or another option opens none. I did this in the fold, so the answer and the draft are one event. `ForkAnswers.Record` and `src/Salon.Cli` are unchanged. - **Terminal commands**: `salon answer` takes a task id and a question number, and `salon plan answer` takes a plan choice. Neither reaches a Desk's fork, which `MachineCommands.AnswerFork` answers through `ForkAnswers.Record`. - **Docs**: `desk.md` names the optional draft for the Desk, and `server.md` and `commands.md` are updated as asked. The plan step SAL-PL-58b is ticked.  **Tests**: `tests/Salon.Engine.Tests/DeskForkDraftTests.cs` catches all five cases. For the Specialist and planning case, it tests `Questions.Fork` directly. Neither `SpecialistRoom` nor `StepTools` is tested, but both call `Questions.Fork` without `mayDraft`.  **Left alone**: the `choose` attribute in `McpToolServer.cs` is one text shared by the Desk, Specialists and planning tasks. I did not touch it, so the draft is named only in the Desk's own text.  I added no package or project references. | 100669 | 11f4f12d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Specialist and planning refusal not tested through them   The task asks for a test that catches "a Specialist's or a planning task's option accepted with a draft". `A_fork_a_specialist_or_a_planning_task_puts_refuses_an_option_with_a_draft` in `tests/Salon.Engine.Tests/DeskForkDraftTests.cs` calls `Questions.Fork` directly. It shows only that the parameter `mayDraft` defaults to false. The refusal depends on each caller leaving that parameter out: `StepTools.cs:1358` and `SpecialistRoom.cs:441`. If either caller passed `mayDraft: true`, this test would still pass. That is the regression the case names, and the author's result says neither path is tested. Test each path where an agent meets it. For the planning task, add a row to `QuestionToolTests.A_call_that_is_not_well_formed_is_refused_and_records_no_question`: `Questions.Choose` with an option that carries a `draft`, expecting the refusal's words. For the Specialist, call its `choose` with such an option, as the existing Specialist room tests call its tools, and assert it is refused and no fork is recorded. Then the direct `Questions.Fork` test can go. - follow-up: Draft named in desk.md, not in the choose tool's text   The `choose` description in `McpToolServer.cs:362-366` is one text that the Desk, Specialists and planning tasks all read. So the author named the option's `draft` only in `src/Salon.Core/Texts/desk.md`. That keeps it out of what a Specialist or a planning task reads, as the task asks, and I accept it for this step. If the Desk should also see the draft in the tool's own description, the server needs a way to give the Desk a different description. - follow-up: Only the fork's catalogue notice is reported   In `DeskRoom.Choose` (around line 1066), each option's draft id comes from another `MintProposalAddress()` call, but only the first call's `uncommitted` notice reaches the result. It is probably the same catalogue notice each time, but that is not checked. | 98270 |  |
| implement | 2 | claude-sonnet-5-5 | passed: An option of the Desk's `choose` can carry a draft, and the draft opens only when the person takes that option. This attempt fixed the review's one "to fix" finding: the Specialist and planning refusals are now tested through their own `choose`. The selected tests pass (`DeskForkDraftTests`, `QuestionToolTests`, `SpecialistAskTests`: 30 passed). I did not run the whole suite; salon's check does that. The ticked plan step SAL-PL-58b stands from the first attempt.  **What the step does** - **Option draft:** `ForkOption` has an optional `Draft` (act, target, text). It is written only when set, so older logs fold as before. - **Shared checks:** all of `draft_act`'s refusals now sit in one `CheckDraft` routine in `DeskRoom.cs`. Both `draft_act` and the Desk's `choose` call it. A refused option draft refuses the whole `choose` call, naming the option letter and the reason. - **Put time:** the Desk's `choose` takes the subject and checkout, and mints the draft id, when the fork is put. Taking the option does not refresh them. `MintProposalAddress` counts these ids so none repeats. - **Taking the option:** the fold in `Conversation.cs` opens the draft when `ForkAnswered` takes that option. It replaces a live draft for the same target and act. Words alone, or another option, open none. `ForkAnswers.Record` and `src/Salon.Cli` are unchanged. - **Specialist and planning forks:** `Questions.Fork` takes `mayDraft`, which defaults to false, so their options with a draft are refused ("Option … carries a draft. Only the Desk's fork may…"). Only the Desk passes true. - **Terminal commands:** `salon answer` takes a task id and a question number, and `salon plan answer` takes a plan choice. Neither reaches a Desk's fork, which `MachineCommands.AnswerFork` answers through `ForkAnswers.Record`. - **Docs:** `desk.md` names the optional draft for the Desk. `server.md` and `commands.md` are updated as asked.  **Tests this attempt** - A new row in `QuestionToolTests.A_call_that_is_not_well_formed_is_refused_and_records_no_question` sends a planning task's `choose` an option with a draft. It expects the refusal and no `QuestionPut`. - A new `SpecialistAskTests.A_fork_whose_option_carries_a_draft_is_refused_and_put_to_no_one` calls the Specialist's `choose` the way the other room tests do. It asserts the refusal and that no fork is recorded. - I removed the direct `Questions.Fork` test. - `DeskForkDraftTests` still holds the other four cases:   - a draft that is live before its option is taken;   - a draft opened by an answer in words or by another option;   - an earlier draft for the same target and act left unreplaced;   - an option draft that `draft_act` refuses but `choose` accepts.  **Left undone** - The `choose` description in `McpToolServer.cs` is one text for the Desk, Specialists and planning tasks. Naming the draft there would show it to all three, so it is named only in the Desk's `desk.md`. Showing it in the tool's own text for the Desk alone needs a per-agent description. - In `DeskRoom.Choose` each option's draft id comes from its own `MintProposalAddress()` call, but only the first call's uncommitted-catalogue notice reaches the result. I did not check that the notices are always the same.  I added no package or project references. | 31476 | 6b0cb0a1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Draft named in desk.md, not in the choose tool's text   The `choose` description in `McpToolServer.cs` is a single text read by the Desk, Specialists and planning tasks. So the option's `draft` is named only in `src/Salon.Core/Texts/desk.md`. This keeps it out of what a Specialist or planning task reads, as the task asks. If the Desk should also see the draft in the tool's own description, the server needs a way to give the Desk a different description. - follow-up: Only the fork's catalogue notice is reported   In `DeskRoom.Choose` (around `src/Salon.Engine/DeskRoom.cs:1065-1073`), each option draft's id comes from its own `MintProposalAddress()` call. Only the fork's own call returns the `uncommitted` notice that reaches the result. It is probably the same catalogue notice each time, but nothing checks that. | 71370 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,552 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,553 tests passed

## Tool calls

- implement attempt 1: `search_files` 15, `read_file` 18, `build` 1, `test` 1, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 4, `search_files` 5, `test` 1, 2 refused
- implement attempt 2: `read_file` 3, `search_files` 3, `test` 1, 2 refused
- review attempt 2: `read_file` 3, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: Draft named in desk.md, not in the choose tool's text   The `choose` description in `McpToolServer.cs` is a single text read by the Desk, Specialists and planning tasks. So the option's `draft` is named only in `src/Salon.Core/Texts/desk.md`. This keeps it out of what a Specialist or planning task reads, as the task asks. If the Desk should also see the draft in the tool's own description, the server needs a way to give the Desk a different description. - follow-up: Only the fork's catalogue notice is reported   In `DeskRoom.Choose` (around `src/Salon.Engine/DeskRoom.cs:1065-1073`), each option draft's id comes from its own `MintProposalAddress()` call. Only the fork's own call returns the `uncommitted` notice that reaches the result. It is probably the same catalogue notice each time, but nothing checks that."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Questions.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `tests/Salon.Engine.Tests/DeskForkDraftTests.cs`
- `tests/Salon.Engine.Tests/QuestionToolTests.cs`
- `tests/Salon.Engine.Tests/SpecialistAskTests.cs`
