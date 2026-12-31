---
task: 20261229-1007-reviewed
address: SAL-TK-1128
workflow: reviewed
steps: SAL-PL-103a
stopped: reviewed
started: 2026-12-28T23:07:34Z
ended: 2026-12-28T23:50:48Z
branch: sal/tk-1128
base: 39eef7018d5e6cc0022f48424958b6d749683472
tokens: 967993
by-model: claude-opus-5-6=257973, claude-sonnet-5-6=452047
budget: 0
---

# Task 20261229-1007-reviewed

## Task

> Your step's line says what is wanted. This is where it meets the code as it stands on the plan's branch. The list is a start, not a limit on where to look.
>
> **The call**
> - `DeskTools.PassUp` in `src/Salon.Engine/DeskRoom.cs` is where the new path goes. Today it splits `about` at a stroke and refuses anything without one. An `about` that `Addresses.ParseStep` (`src/Salon.Core/Addresses.cs`) reads as a step's or part's address takes the new path. The names with a stroke (`<plan>/<what waits>`, `specialist/<task>`) keep working as they do. `Carry` in the same file dispatches with two or four arguments.
> - `CheckDraft` in the same file shows how the Desk refuses an address of another repository, and which exceptions it turns into a refusal.
> - For a gate, `PlanLandings.WaitingNow` (`src/Salon.Engine/PlanLandings.cs`) gives the landing that waits, or why none does. `LandingSubject` in `DeskRoom.cs` already calls it. It can still return a landing the person has approved whose merge is not finished (`PlanState.Approving`), and that no longer waits for approval. In the view, waiting for approval is `PlanLandingView` with `Waits` true and `Approved` false. The landing must also be at the gate that was named. A landing held by a fork or an unanswered choice still waits, so an offer for it is accepted; SAL-PL-103b shows the reason.
> - For a `human` step or part, `PlanStepView.MayMark` in `src/Salon.Core/PlanView.cs` is already `HumanSteps.Refusal(...) is null`, and the texts of `Refusal` can serve as the reason. A part is found under its step's `Parts`, and its own `Human` may be false; `HumanSteps.IsHuman` judges it by the document.
> - `Refusal` needs the document from the plan's branch as `HumanSteps.Ticked` gives it, and an answer for waits on other plans. Two places build these: `AtItsTurn` in `src/Salon.Engine/PlanMarksDone.cs` (what the toolbar's press itself is judged by) and the `PlanView.Of` call in `src/Salon.Host/FolderTaskFeed.cs` (what the page shows). Judge the offer the same way, so that the Desk is not refused what the toolbar allows, or the reverse.
>
> **The record**
> - `PassedUp` is in `src/Salon.Core/Conversation.cs`. Its fold keeps the keys in `Passed`, so with the commit or the last failure in the key, "already offered" is the key being there. `WaysToAct.Offers` in the same file already counts a `PassedUp` that has a suggestion.
> - Put the key's builder and its parser in `src/Salon.Core/Escalations.cs`, beside `FailureKey` and `GapKey`. Its prefix must be one that `Escalations.Wakes` does not match, and other readers of `Passed` keys must not take it for an escalation.
> - Salon makes the suggestion itself, so it does not go through `AgentReports.Suggested`, which would refuse `complete step`. The title is still checked as `Escalations.Noted` does.
>
> **The rule on whether the matter still stands**
> - SAL-PL-103b will ask it from `DeskFeed` with a plan's view, so it is a pure function in `Salon.Core` over the view and the offer, and reads no file.
> - Landed is told by the gate, not by comparing commits: `PlanState.Landed` holds the commit the repository's branch was left at, not the one the gate showed.
> - A landing sent back needs care. `PlanState.Revising` is set by `LandingRevised` and cleared when the next task merges, though the event stays in the log. A revert is `PlanState.Rejected`, which an approved change to the plan clears. `PlanView` carries neither today, so it needs to carry what the rule asks. The offer's own landing is matched by gate and commit, and must still be said to be sent back after those states have cleared.
> - `LandingWithdrawn` can leave the same landing waiting again at the same commit; the offer's matter then stands again.
> - For a step, `PlanStepView.Failures` is oldest first, each with a `Seq`. A failure newer than the one in the key means the step failed since the offer. A key from a step with no failure must say so distinctly.
>
> **The other two rooms**
> - `PassUp` in `src/Salon.Engine/OwnerRoom.cs` finds a matter through `PlanEscalations.Named`, and in `src/Salon.Engine/SpecialistRoom.cs` through `Mine`. A step address given as an offer must be refused in both with nothing recorded, and it may be that they refuse it already. Check whether an escalation that salon itself told the owner of can be named by a step's address (the doc of `PlanEscalationView` in `PlanView.cs` says its `About` may be one). If so, the owner must still be able to pass that up.
>
> **The words**
> - `src/Salon.Core/Texts/desk.md`: the `{{passUp}}` bullet, and the paragraph on a `human` step the person failed, which must not contradict it.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: the descriptions on `PassUp`. Owners and Specialists read the same tool, so say that the step address is the Desk's alone.
> - `docs/salon/manual/server.md`, under "The Desk".
> - `docs/salon/concepts/SAL-CN-3-escalation.md`: the paragraph that begins "`pass_up` takes `about`", and the last paragraph, on the Desk's one power over a plan. An offer adds no power: the person presses, and the Desk still approves no gate and completes no step.
>
> **Tests**
> - `tests/Salon.Engine.Tests/EscalationTests.cs` has `PassUp`, `DeskTurn` and `Answers` to copy, and its refusal tests. `Shown()` in `tests/Salon.Engine.Tests/PlanMovesTests.cs` sets up a plan whose first gate waits.
> - For the rule, `tests/Salon.Core.Tests/PlanViewTests.cs` has `AtLanding` and views with failed and mended steps. Cover each outcome the line names, and a sent-back landing after a later task has merged.
>
> **Not in this step:** the item in the command bar, its button and `page.md` are SAL-PL-103b. If something needs a change outside the places the plan may write, pass it up and do not work round it.
>
> The step's line, as the user approved it: **Desk offers a press with pass_up.** `pass_up` from a Desk takes a step's full address as `about`, such as `SAL-PL-100b`, without having been told of it. A gate is accepted only while its landing waits for the person's approval. A `human` step or part is accepted while `HumanSteps.Refusal` (`src/Salon.Core/PlanRun.cs`) is null for it, which is where the toolbar would let the person complete it, tried or not and with a failure standing or not. The call is refused, with the reason, where nothing waits at the step, where the step is neither a gate nor the person's, where an `act` is given, and where the same matter is already offered. A plan's owner and a Specialist are refused a step address. The call records a `PassedUp` in the Desk's conversation, with a key of a new kind holding the plan, the step, and the landing's commit or the step's last failure. The record carries a suggestion of `approve` or `complete step`, so `WaysToAct.Offers` counts the turn as giving the person a way to act. `AgentReports.Suggestible` gains nothing. One rule in `Salon.Core`, over the plan's view, says whether an offer's matter still stands, and if not what became of it: landed, another landing waits, step done, step failed since the offer, step dropped, plan declined, or else no longer waiting. A landing sent back is said to be sent back where the plan's log records it. `pass_up` and the item of SAL-PL-103b both ask that rule. This step tells the Desk of the new use in `src/Salon.Core/Texts/desk.md`, in the descriptions of `pass_up` in `McpToolServer.cs`, in `docs/salon/manual/server.md` and in `SAL-CN-3`. The Desk's text says to offer Complete step only where the person has tried the step or is being asked to. Tests copy `tests/Salon.Engine.Tests/EscalationTests.cs` (`PassUp`, `DeskTurn`), with the landing set up as in `PlanMovesTests.cs`. They catch an offer accepted for a landing that does not wait or a step whose turn has not come, a second item for the same matter, and a matter said still to stand after the landing was replaced or the step was done, failed or dropped.
>
> This is step SAL-PL-103a of the plan in docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-103a` is built and ticked: a Desk can now call `pass_up` with a step's full address to offer the person **Approve** or **Complete step**. No button or item shows yet; that is `SAL-PL-103b`, so the two should land together.  - **What is accepted:** a gate only while its landing waits for approval, and a step only while the person could complete it from the toolbar. - **What is refused:** everything else, with the reason, including a repeat of the same offer. A newer landing or a newer failure of the step allows a new offer. - **Whether an offer still stands:** one rule in `Salon.Core` answers this and says what became of it, ready for `SAL-PL-103b` to use. A reverted landing reads as "no longer waiting", not "sent back". - **Text and docs:** `desk.md`, the `pass_up` descriptions, the server manual and `SAL-CN-3` describe the new use.  **Files changed outside the plan's list:** - `src/Salon.Core/PlanRun.cs` now keeps every landing sent back, so the rule can still say so after later work has merged. - `src/Salon.Engine/PlanMarksDone.cs` now judges the Desk's offer the same way it judges the toolbar's press. - `src/Salon.Engine/Factories.cs` passes that to the Desk.  **Tests:** the build passes. The last broad test selection passed, as did the earlier Desk and text runs. That is not the whole suite, and it leaves out the process, slow, live and flaky tiers. One existing test failed on the way, because my first wording in `desk.md` contained a word its stand-in model matches on; I reworded it.  **Not verified:** no real Desk has read the new text or made an offer, and the call was not made through the MCP server. | 370405 | 3487f031 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A reverted landing's offer ends up reading "landed"   The task's paragraph on a landing sent back names both `PlanState.Revising` and the revert, `PlanState.Rejected`, and says that the offer's own landing, matched by gate and commit, must still be said to be sent back after those states have cleared. Only `LandingRevised` adds to `LandingsSentBack` (`src/Salon.Core/PlanRun.cs`, the fold). `LandingRejected` adds nothing, so `Escalations.OfferedLanding` (`src/Salon.Core/Escalations.cs`) knows nothing of a revert.      By reading, for an offer of gate h at c1:   1. The person reverts c1: the rule says `NoLongerWaiting`.   2. A change is approved, which clears `Rejected`, and h is shown at c3: the rule says `AnotherLandingWaits`.   3. c3 is merged: `LandedGates` holds h, so the rule says `Landed`, of a landing the person reverted.      SAL-PL-103b will show that as the item's greyed line. Keep the reverted landing by gate and commit as the sent-back one is kept, so that the answer survives the approved change and the later landing. Add rows to `An_offer_of_a_landing_stands_while_that_landing_waits_and_then_says_what_became_of_it` for the revert, and for the revert followed by `ChangeApproved` and a later `LandingMerged` at the same gate. Bring the doc comments on both `LandingsSentBack` properties into line.      In the same method, the comment "a landing sent back may be withdrawn and wait again as it was" describes something that does not happen: `LandingWithdrawn` takes back an approval, not a sending back. Say the case that is meant, or drop the comment. - to fix: No test offers or judges a part of a `human` step   The step's line accepts "a `human` step or part", and the task warns that a part's own `Human` may be false. `OfferedStep` has code for parts only: the search through `Parts`, and `whole.Dropped` for a part of a dropped step. No test reaches either. `b.1` appears only in the key's round trip, and `DeskOfferTests` and the `PlanViewTests` rule test use whole steps only. Add a part under a `{human}` step, itself unmarked: one row in `DeskOfferTests` where it is accepted, and in the rule's test one row where it stands and one where its whole step is dropped. By reading, the code looks right for these. - follow-up: FolderTaskFeed.Same leaves out the two new lists   `Same(PlanView, PlanView)` in `src/Salon.Host/FolderTaskFeed.cs` decides whether a newly read view replaces the kept one, and it compares neither `LandedGates` nor `LandingsSentBack`. I found no ordinary case where only these lists change, since a landing sent back or merged also changes `Landing`, `Doing` or the steps. SAL-PL-103b judges offers from the feed's view, so it is safer to compare both there. - unverified: No real Desk has made an offer through the MCP server   The tests call the Desk's tools directly or through the fake provider. SAL-PL-103d is where the person can see it: on the installed build, ask the Desk to offer Approve at a waiting gate and Complete step on a `human` step they have tried. Expect `pass_up` to answer "Recorded. You offered the user …", and a second call for the same matter to be refused as offered already. | 323792 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-103a` is built and ticked, and the two faults from the review are fixed. A Desk can now call `pass_up` with a step's full address to offer the person **Approve** or **Complete step**. No button or item shows yet; that is `SAL-PL-103b`, so the two should land together.  - **What is accepted:** a gate only while its landing waits for approval. A `human` step or part is accepted only while the person could complete it from the toolbar. - **What is refused:** everything else, with the reason, including a repeat of the same offer. A newer landing or a newer failure of the step allows a new offer. A plan's owner and a Specialist are refused a step address. - **Whether an offer still stands:** one rule in `Salon.Core` answers this and says what became of it, ready for `SAL-PL-103b`. - **Text and docs:** `desk.md`, the `pass_up` descriptions, the server manual and `SAL-CN-3` describe the new use.  **Changed since the review:** - **Reverted landings:** they now read as "sent back", including after an approved change and a later landing at the same gate. Before, they could end up reading "landed". `SAL-CN-3` says so. - **Parts of `human` steps:** they are now tested, both when offered and when judged, including a part whose whole step is dropped. - **Page updates:** the page now notices a change to the landed gates or sent-back landings alone. - **Comment:** I dropped one in the rule that described something that doesn't happen.  **Files changed outside the plan's list:** - `src/Salon.Core/PlanRun.cs` keeps every landing sent back or reverted, so the rule can still say so later. - `src/Salon.Engine/PlanMarksDone.cs` judges the Desk's offer the same way it judges the toolbar's press. - `src/Salon.Engine/Factories.cs` passes that to the Desk. - `src/Salon.Host/FolderTaskFeed.cs` compares the two new lists when deciding whether a plan's view has changed.  **Tests:** the build passes, and the selected test classes around this change all pass. That is not the whole suite, and it leaves out the process, slow, live and flaky tiers.  **Not verified:** no real Desk has read the new text or made an offer, and the call was not made through the MCP server. `SAL-PL-103d` is where you can check: ask the Desk to offer **Approve** at a waiting gate and **Complete step** on a `human` step you have tried. Each should be recorded once, and a repeat refused. | 81642 | 95da0056 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: No real Desk has made an offer through the MCP server   The tests call the Desk's tools directly, or through the fake provider, so neither the new words of `desk.md` nor the call through `McpToolServer.PassUp` has been tried by a real Desk. SAL-PL-103d is where the person can see it. On the installed build, ask the Desk to offer Approve at a gate whose landing waits, and Complete step on a `human` step they have tried. Expect `pass_up` to answer "Recorded. You offered the user …", and a second call for the same landing or the same failure to be refused with "You have offered this at … already". | 192154 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,662 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,663 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 56, `build` 3, `test` 7, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 18, `search_files` 22, `test` 1
- implement attempt 2: `search_files` 12, `read_file` 4, `list_files` 1, `build` 1, `test` 1
- review attempt 2: `read_file` 8, `test` 1, `search_files` 12

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: No real Desk has made an offer through the MCP server   The tests call the Desk's tools directly, or through the fake provider, so neither the new words of `desk.md` nor the call through `McpToolServer.PassUp` has been tried by a real Desk. SAL-PL-103d is where the person can see it. On the installed build, ask the Desk to offer Approve at a gate whose landing waits, and Complete step on a `human` step they have tried. Expect `pass_up` to answer "Recorded. You offered the user …", and a second call for the same landing or the same failure to be refused with "You have offered this at … already"."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/DeskOfferTests.cs`
