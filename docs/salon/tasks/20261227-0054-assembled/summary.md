---
task: 20261227-0054-assembled
address: SAL-TK-961
workflow: assembled
stopped: gate
started: 2026-12-26T13:54:53Z
ended: 2026-12-26T15:01:53Z
branch: sal/tk-961
base: d40f457a20b5c1415d7b9db055389d2bdd1b2952
tokens: 1058537
by-model: claude-opus-5-6=293953, claude-sonnet-5-6=470631
budget: 0
---

# Task 20261227-0054-assembled

## Task

> Two safeguards for a change that a plan's owner proposes with `propose_change`.
>
> What was seen, on 26 December 2026 in the log of SAL-PL-89. The owner called `propose_change` by mistake with the line `- [ ] [[g]]` and the reason "placeholder". Salon put it to the person as change 2, whose difference replaced the whole text of step g with nothing. The owner saw the mistake at once and sent the real proposal twice, but salon refused it until the first had been put, and the owner has no tool to take a change back. It had to ask the person in words to decline it.
>
> PART 1. A step with nothing in it is refused by the plan's check.
> The check has no such rule today: `Plans.Check` in `src/Salon.Core/Plans.cs` bounds only the length of a written title (`BadTitle`). Add one rule there, with a `PlanProblemCode` of its own, and no second rule in the tool. It then reaches `propose_change` and the approval of a change through `Plans.Brought` (called by `PlanChanges.Read` in `src/Salon.Engine/PlanChanges.cs`), and `salon plan check` and plan tasks as every rule does.
> - A step or part that is not `dropped` needs words after its label and marks. One with none is refused, and so is one whose text is only a written title (`StepTitles.RunOf`) with nothing after it. A title that is not in bold stays allowed: a step without one is called by its first words.
> - A gate needs a title or a text; a title alone is enough. A choice needs its question, by the same rule as a gate; what its options need is checked already (`CheckOptions` in `PlanChoices.cs`).
> - The message names the step and says what is missing: no title and no text, or no text beneath its title.
> - `dropped` stays the way to drop a step, and a dropped step needs no text.
> - What stood already in an approved plan is not refused, which `Binding` and `Brought` give.
> An empty reason is already refused in `OwnerRoom.Propose`. Do not guess at placeholder words.
> Many test documents write steps with no text. Give a word of text to those that the rule now refuses; do not weaken the rule for them.
>
> PART 2. The owner takes back its own change.
> A new tool for a plan's owner, `withdraw_change`, with one argument, a one-line reason, bounded as `decline_change`'s is. The name is settled: `withdraw` is planned for the questions of Desks and Specialists, which an owner does not put.
> It takes back the owner's newest change that is not decided: the one asked for and not yet put, where there is one, and otherwise the one that waits on the person. The answer says which. Where nothing waits it is refused, and where the last change was decided, it says so.
>
> How a change goes today: the tool records `OwnerAsked` in the owner's conversation. Later `PlanRunner.DoAsync` (`src/Salon.Host/PlanRunner.cs`) takes the open asks from `OwnerNews.Asks()`, puts the change with `OwnerNews.Propose` and `PlanChanges.Propose` (`ChangeProposed` in the plan's log), and then records `OwnerAskSettled`.
>
> - Put already: a new plan event, for example `ChangeWithdrawn { Change, Why }`, appended through `PlanLog.Append` with the check `Waiting` in `PlanChanges.cs`, exactly as `Approve` and `Reject` do. The append runs under the log's lock, so an approval at the same moment is settled one way. After a withdrawal, approving or declining that change is refused with words that say the plan's owner took it back, and why; after an approval, the withdrawal is refused.
> - Not put yet: the ask is settled as not done, and nothing is ever put for it. Decide it under the plan log's lock, as `PlanRequests.Decline` in `src/Salon.Engine/PlanRequests.cs` reads the asks inside its append. The runner may already hold the ask it read: so the put must look again, inside its own append, that the ask is still open. Between the put and `OwnerAskSettled` the ask is open and the change is put too: record on `ChangeProposed` which ask it came from, so that the withdrawal then takes back the put change. The owner is not told afterwards that its change "was not put" for an ask it took back itself. Check that no code takes these two locks in the other order.
> - Fold (`src/Salon.Core/PlanRun.cs`): the change is gone, so the steps and gates it held go on as after `ChangeRejected`. It is not added to `Decided` as a decline by the user, since `Owner.All` would then tell the owner that the user declined it.
> - A Specialist's request that the change answers is open again (`PlanRequest.Change` null). Its Specialist is told, by a new `RequestOutcomeKind`, that the owner took change N back, with the reason quoted, and that the request is open again. The owner can answer it with a new change or `decline_change`. `OwnerNews.GiveUpRequests` and `Silent` would otherwise soon call it unanswered, as the owner was told of it long ago: so the owner is told of the reopened request once more, under a key of its own, unless an open ask already names it, and its silence is counted from that telling. A request opened, answered and reopened twice works too; the keys of outcomes hold the change's number already. A request that an earlier change had closed as replaced stays closed. For a change not yet put, the request never stopped being open, and the usual rule holds.
> - What the person sees: where the change stood on the plan's page, a line that change N was taken back by the plan's owner, and why, until another change is put. The same in `salon plan show`, and a line in the plan's summary (`src/Salon.Core/PlanSummary.cs`, beside `ChangeRejected`). A page that is open must refresh for it: `FolderTaskFeed.cs` compares plan views by hand near `a.Change?.Number`. The person was never shown a change not yet put, so for that one the owner's conversation is enough.
>
> PART 3. A new `propose_change` takes the place of one not yet put, in place of the refusal "Salon has still to put the change you last proposed to the user." in `OwnerRoom.Propose` (`src/Salon.Engine/OwnerRoom.cs`). It uses the way of part 2: the old ask is settled and the new one recorded in one decision. The new one is checked first, so a refused proposal leaves the old one as it was. A new change put while another waits on the person already replaces it, and stays so.
>
> Where to add the tool: `Owner.Tools` and `ToolLine` in `src/Salon.Core/Owner.cs`, a template beside `src/Salon.Core/Texts/owner-tool-decline-change.md`, the paragraph on changes in `Texts/owner.md`, `CallAsync` in `OwnerRoom.cs`, and `src/Salon.Tools.Mcp/McpToolServer.cs` beside `DeclineChange`. Keep the edits of `Owner.cs`, `OwnerNews.cs`, `owner.md` and `PlanRunner.cs` small: plans under way change them too.
>
> Tests. Copy the fixtures of `tests/Salon.Engine.Tests/PlanChangeTests.cs` (`Approved()`, `OwnerTurn`, `Proposes`, and the runner in `The_owner_proposes_a_change_and_is_told_what_the_user_decides`, whose fifth answer changes with part 3), `PlanRequestTests.cs` and `PlanRequestOutcomeTests.cs`. The lists of tools in `OwnerNewsTests.cs` and `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` gain the tool. To show:
> - `- [ ] [[g]]` is refused for a step, a part, a gate and a choice, saying which and what is missing; a title alone is refused for a step and not for a gate; `dropped` still passes; an approved plan with such a step from before takes another change.
> - A put change taken back frees the step and the gate it held; approving it then is refused with the owner's reason; a withdrawal after an approval is refused.
> - A change taken back before it is put is never put, also where the runner had read the ask already; one taken back between the put and the settling is taken back from the plan's log.
> - A request is open again, is not called unanswered before the owner has had a turn on it, can be answered by a new change, and its Specialist is told once.
> - A second proposal before the put leaves only the second, and a refused second leaves the first.
> - The page and `salon plan show` say that it was taken back, and why.
>
> Documents, as present fact: `docs/salon/concepts/SAL-CN-11-plan-change.md` (taking back, and the reopened request), `SAL-CN-12-plan-owner.md` (the tool), `SAL-CN-7-plan.md` beside "The plan's check refuses a longer title" (the rule of part 1), `docs/salon/manual/server.md` under "A Specialist asks for a change" (the new outcome), and `docs/salon/manual/page.md` where a plan change is described.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All three parts are built, the documents are updated, and the build and first-tier tests pass.  - **Empty steps:** the plan's check now refuses a step, part, gate or choice with nothing in it, and names which and what is missing. A title alone is still enough for a gate or a choice, and a dropped step needs no text. No existing first-tier test document needed changing. - **`withdraw_change`:** the owner can take back a change that isn't decided yet, whether salon has put it to you or not. One not yet put is never put. A Specialist's request that the change answered opens again, and the plan page, `salon plan show` and the plan summary say the change was taken back. - **Proposing again:** a new `propose_change` now takes the place of one not yet put. If the new one is refused, the old one stays.  The full first-tier run passed, 11,502 tests. After it I only edited documents, then re-ran a small selection, which also passed.  What I haven't verified: - **Plan page:** I didn't look at the new taken-back line in a browser. No test renders it or checks the new plan summary lines. - **Slower tests:** the slow, process, live and flaky tests didn't run. One of them that writes a step with no text would now fail the check.  One older gap remains: if the server stops between recording a proposed change and marking the request as handled, the next pass puts the same change again. The change now records which request it came from, so a later fix could detect that. | 347651 | 060084f7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No proof that the plan's page shows a taken-back change   The task lists, under what the tests are to show, "The page and `salon plan show` say that it was taken back, and why." Only `salon plan show` is tested (tests/Salon.Engine.Tests/PlanChangeTests.cs:367). Nothing under tests/ renders the new line at src/Salon.UI/Components/PlanCommands.razor:196, and nothing reads `PlanView.TakenBack` (src/Salon.Core/PlanView.cs:431). The author's result says so too, and leaves it undone.      This can be shown in the first tier. `A_waiting_change_shows_its_line_and_difference_and_is_decided_by_its_number` in tests/Salon.UI.Tests/PlanColumnTests.cs:761 is the pattern: draw `Column(true, Running() with { TakenBack = new ChangeWithdrawal(3, "A mistake.") })` and assert that the column names change 3 and gives the reason.      The way from the plan's log to the page also needs one test: that the view made of a state whose last change was taken back carries its number and reason, and that it is null once another change is put. Without it, a break in PlanView.cs:431 leaves the page silent while every test passes. - to fix: The taken-back test does not show that a gate is freed   The task asks for a test that "a put change taken back frees the step and the gate it held". `A_change_its_owner_takes_back_frees_what_it_held_and_is_not_approved_after` (tests/Salon.Engine.Tests/PlanChangeTests.cs:348) proposes only `- [ ] [[c]] Three, and more.`, so it shows step c and no gate.      The same file has the gate case for a declined change, in `A_change_cut_off_after_it_was_written_is_recorded_when_approved_again_…`: a landing is shown, a change to gate b clears `State.Landing`, and after `Reject` and `CheckAsync` the landing stands again. Show the same after `withdraw_change`. By reading, the fold in `TookBack` (src/Salon.Core/PlanRun.cs:1674) does what `ChangeRejected` does here, so I expect the test to pass without a change to the code. - follow-up: `Settled` looks for the open ask outside the log's lock   src/Salon.Engine/OwnerNews.cs:390: `Settled` reads whether the ask is open, and then records `OwnerAskSettled` and says the line in two further acts. A withdrawal that falls between the read and the line still leaves the owner told that its change was put, after it took the change back. The window is a few file reads wide and no state goes wrong, because a second settling of the same ask changes nothing. `ConversationHost.RecordIf`, which takes a condition, the event and the line to say as one act, would close it. | 349244 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The fixes are made and tests pass; I'm writing up the step's result now.  All three parts of the task are built, and the documents are updated. The reviewer's two points and the follow-up are dealt with.  **What the work does** - **Empty steps:** the plan's check refuses a step, part, gate or choice with nothing in it, and says which and what is missing. A title alone is enough for a gate or a choice. A dropped step needs no text. - **`withdraw_change`:** the owner can take back a change that isn't decided yet, whether or not salon has put it to the person.     - One not yet put is never put.     - A Specialist's request that the change answered opens again.     - The plan page, `salon plan show` and the plan summary say the change was taken back. - **Proposing again:** a new `propose_change` takes the place of one not yet put. If the new one is refused, the old one stays.  **What changed in this attempt** - **Plan page:** a test shows the page names the taken-back change and its reason. Another shows the page's data keeps both until another change is put. - **Gates:** a new test shows that taking a change back shows a held gate again. It passed without a code change. - **Settling race:** salon now settles a proposed change and tells the owner in one locked act (`src/Salon.Engine/OwnerNews.cs`). An owner is no longer told of a change it has just taken back.  **Tests** - The affected first-tier tests passed after the last edit. I didn't re-run the whole first tier in this attempt; the `check` step does that. - A separate `build` call waited in the machine's queue and never started. The test runs did compile the code they needed, and `check` runs the full build.  **Not verified** - I didn't look at the taken-back line in a browser. - No test reads the new lines in the plan summary. - The process, slow, live and flaky tests didn't run. A search of the test sources found no step without text that the new rule would refuse.  **One older gap:** if the server stops between recording a proposed change and marking the request as handled, the next pass puts the same change again. The change now records which request it came from, so a later fix can detect that. | 122980 | 757e72d3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The taken-back line was not seen in a browser   No scene of src/Salon.Mock/Scenes.cs holds a plan whose change was taken back, so `look` cannot show the line at src/Salon.UI/Components/PlanCommands.razor:196. The rendered markup is tested in PlanColumnTests. To see it, take back a waiting change on a real plan and open the plan's page. Where the Change section stood, a muted line should read "Change N was taken back by the plan's owner: <reason>", and an already open page should show it without a reload. - follow-up: The plan summary's taken-back lines have no test   src/Salon.Core/PlanSummary.cs gained two branches for `ChangeWithdrawn`, one in the list of events and one beside "Change N was declined.". The test in tests/Salon.Engine.Tests/PlanSummaryTests.cs that writes one event for each branch of the writer (from about line 350) has `ChangeRejected` and not `ChangeWithdrawn`. The code reads correctly, and the task's list of proofs does not name the summary. One more event in that test would cover both branches. - follow-up: A stop between put and settling puts a change twice   Where the server stops after `ChangeProposed` is written and before `OwnerAskSettled`, the next pass of PlanRunner.DoAsync puts the same ask again, as a second change. This was so before the task. `ChangeProposed.Ask` and `PlanState.LastAsk` now record the ask, so the put in PlanChanges.Propose could see under the log's lock that the ask was put already, and leave only the settling to do. | 238662 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,502 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,505 tests passed

## Tool calls

- implement attempt 1: `read_file` 49, `search_files` 40, `build` 1, `test` 4
- review attempt 1: `read_file` 19, `build` 1, `search_files` 21, `test` 2
- implement attempt 2: `search_files` 15, `read_file` 6, `test` 2, `build` 1
- review attempt 2: `read_file` 11, `build` 1, `search_files` 17, `test` 1, 4 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 24 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused 4 times: "This file has 4 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: The taken-back line was not seen in a browser   No scene of src/Salon.Mock/Scenes.cs holds a plan whose change was taken back, so `look` cannot show the line at src/Salon.UI/Components/PlanCommands.razor:196. The rendered markup is tested in PlanColumnTests. To see it, take back a waiting change on a real plan and open the plan's page. Where the Change section stood, a muted line should read "Change N was taken back by the plan's owner: <reason>", and an already open page should show it without a reload. - follow-up: The plan summary's taken-back lines have no test   src/Salon.Core/PlanSummary.cs gained two branches for `ChangeWithdrawn`, one in the list of events and one beside "Change N was declined.". The test in tests/Salon.Engine.Tests/PlanSummaryTests.cs that writes one event for each branch of the writer (from about line 350) has `ChangeRejected` and not `ChangeWithdrawn`. The code reads correctly, and the task's list of proofs does not name the summary. One more event in that test would cover both branches. - follow-up: A stop between put and settling puts a change twice   Where the server stops after `ChangeProposed` is written and before `OwnerAskSettled`, the next pass of PlanRunner.DoAsync puts the same ask again, as a second change. This was so before the task. `ChangeProposed.Ask` and `PlanState.LastAsk` now record the ask, so the put in PlanChanges.Propose could see under the log's lock that the ask was put already, and leave only the settling to do."

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRequests.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner-tool-withdraw-change.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Core.Tests/StepTitlesTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanRequestOutcomeTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
