---
task: 20261226-1910-reviewed
address: SAL-TK-938
workflow: reviewed
steps: SAL-PL-88e
stopped: reviewed
started: 2026-12-26T08:11:01Z
ended: 2026-12-26T09:27:01Z
branch: sal/tk-938
base: 22e84f387385f6cd82ad439ec6ee1399da7592b2
tokens: 1063462
by-model: claude-opus-5-6=313372, claude-sonnet-5-6=436718
budget: 0
---

# Task 20261226-1910-reviewed

## Task

> Why: today a Specialist that wants a running plan changed can only propose a new plan, and that new plan cannot run beside the old one. The request must reach the plan's owner, who already has the means to change the plan.
>
> ## Where to start
>
> - `src/Salon.Engine/SpecialistRoom.cs`, `SpecialistTools.CallAsync`: where `ask_change` is served. `ProposePlan` there mints an address and records `TaskProposed`; `ask_change` does neither.
> - `src/Salon.Engine/BranchReading.cs`, `BranchOf`: how a tool turns a plan's address into its state, with a refusal for an unknown plan and for one not approved.
> - `src/Salon.Core/PlanRun.cs`: the `JsonDerivedType` list, `ChangeProposed`, `PlanState.Change` and the fold. New events are registered and folded here.
> - `src/Salon.Core/Conversation.cs`: `OwnerAsked`, the record `OwnerAsk`, and the fold that builds the second from the first. The request numbers must be carried through all three.
> - `src/Salon.Engine/OwnerRoom.cs`, `OwnerTools.CallAsync` and `Propose`: `propose_change` matches exactly four values now. `Document` reads the plan from its branch, which `Owner.Ended` needs.
> - `src/Salon.Engine/OwnerNews.cs`: `Due` tells each key once. `Begun` records every key of `Owner.Events` as told, without saying it, when a conversation begins. `Propose` puts the change; `src/Salon.Host/PlanRunner.cs`, `DoAsync`, calls it and then `Settled`.
> - `src/Salon.Core/Owner.cs`: `Tools`, `All` (the events), `ToolLine` (the template of each tool) and `Ended`.
> - `src/Salon.Core/SpecialistAgent.cs`: `Tools`, and the values that `Standing` fills in.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ProposeChange`, and `ShowAtGate` for how a list argument is read.
>
> ## Settled
>
> - A request is open until a change that answers it is put to the user, or the owner declines it. What the Specialist is told of the outcome, and what becomes of a request whose change is replaced or whose owner stays silent, is the next step, SAL-PL-88f. Keep in the log what that step needs: the number, the Specialist, the change that answers it, the reason of a decline.
> - `ask_change` and `decline_change` check and record inside one `PlanLog.Append`, so that two calls at once cannot both pass. Its `decide` gets the state under the lock, and null records nothing. Names of Specialists that differ only in case are one.
> - `PlanChanges.cs` is not changed. `OwnerNews.Propose` records which change answers the requests once the change is put. Where salon stops between the two, the ask is unsettled and is put again, so the second put must leave the requests answered by the later change.
> - The plan can move between the owner's call and the put, so `OwnerNews.Propose` looks at the requests again and does not record an answer for one that is no longer open or carried by the waiting change.
> - A call of `propose_change` without `request` works as today, also with four values.
> - A request made before the owner's conversation began is said to the owner by `Due`, once.
> - The Specialist's words keep their line breaks inside the quotation, and cannot be read as salon's own.
>
> ## Texts
>
> - `src/Salon.Core/Texts/specialist.md` says "You cannot approve work, answer for the person or send a message to another agent". Make that agree with `ask_change`. The sentences on when to use which tool belong under "Shared plans".
> - `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", says that what happened before the owner was first told anything is not said to it. A request is the exception.
> - `docs/salon/concepts/SAL-CN-11-plan-change.md`, "Rules", begins with who proposes a change.
> - `docs/salon/manual/server.md`: "A Specialist's conversation" lists the only tools salon gives a Specialist, and "A Specialist proposes a plan" says when it proposes one.
>
> ## Tests
>
> Put them in `tests/Salon.Engine.Tests/PlanRequestTests.cs`.
>
> - For the owner's side, copy `Approved`, `News`, `Room` and `SaidBySalon` of `OwnerNewsTests.cs`, and `OwnerTurn` and `Proposes` of `PlanChangeTests.cs`.
> - For the Specialist's side, copy the constructor, `Room` and `Propose` of `SpecialistProposalTests.cs`: it activates a Specialist and calls one of its tools without a model's turn.
> - `OwnerNewsTests.cs`, `The_owner_has_no_tool_that_decides_a_review_or_a_gate`, holds the exact list of `Owner.Tools`, which gains `decline_change`. The same test calls every other served tool as the owner and expects "There is no tool called", which must hold for `ask_change`.
> - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` has a list `EveryTool`. It names `propose_change` but not `propose_plan`, so see what it is compared with before you change it.
>
> The step's line, as the user approved it: **A Specialist's change reaches the owner.** A Specialist gets a tool `ask_change(plan, words)`, which puts a change to an approved plan to that plan's owner. New files `src/Salon.Core/PlanRequests.cs` and `src/Salon.Engine/PlanRequests.cs` define the tool's name, its limits and the texts said of a request. A new event in `src/Salon.Core/PlanRun.cs` records the request in the plan's log with a number, the Specialist's name and the words, and `PlanState` holds it. No planning task is made and no plan address is taken. It is refused for a plan that is not approved (the person can send its document back), for a plan that has ended (use `propose_plan` for new work), for words that are empty or longer than `Owner.BriefLimit`, and while the same Specialist has an unanswered request on that plan. `OwnerNews.Due` tells the owner of each open request once, which gives it a turn. The words are set in as a quotation that names the Specialist and says they are a request and not the user's instruction. `OwnerNews.Begun` must not record an unsaid request as told. The owner answers in one of two ways. It calls `propose_change` with a new argument `request`, the numbers of the requests that the change answers: `OwnerAsked` carries the numbers, and when `OwnerNews.Propose` puts the change, the plan's log records which change answers each request. Or it calls a new tool `decline_change(request, why)`, which records the reason. `propose_change` refuses a number that is neither an open request of this plan nor one that the change waiting for the user answers. `decline_change` refuses a number that is not an open request of this plan, or that a proposal salon has still to put names. A proposal that salon refuses leaves the request open, and the owner is told why, as now. `specialist.md` says: to change a plan that is approved and running, use `ask_change`; use `propose_plan` for new work. `owner.md` and a new `owner-tool-decline-change.md` say what a request is and that the owner answers each one; `owner.md` says to name the Specialist in the `why` of the change. `McpToolServer` defines the two tools and the new argument. The user approves the change exactly as SAL-CN-11 says now. SAL-CN-11 says a Specialist may ask the owner for a change, and SAL-CN-12 what the owner does with a request. `server.md` and `page.md` say the same where they describe changes. Tests copy `SpecialistRoomTests` and `OwnerNewsTests`. They catch: a Specialist's request that makes a planning task or takes a plan address; an owner given no turn for a request; a request lost because the owner's conversation had not begun; a change that reaches the user without the request's number recorded; and a declined request with no reason kept.
>
> This is step SAL-PL-88e of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist can now ask a plan's owner for a change with `ask_change(plan, words)`, and `SAL-PL-88e` is ticked. The build passes, and so do the tests I selected for the areas I changed, including the server tool-list test. I didn't run the whole suite; the check step does that.  **What works now** - The plan's log keeps each request with a number, the Specialist's name and the words. No planning task is made and no plan address is taken. - The owner is told each open request once, even one made before its conversation began. The words are quoted and marked as not the user's instruction. - The owner answers with `propose_change` and the new `request` argument, or with the new `decline_change(request, why)`. - The log records which change answers a request, or why it was declined. - The agent texts, the two concept documents and the manual say the same.  New tests are in `tests/Salon.Engine.Tests/PlanRequestTests.cs`.  **Left for the next step, `SAL-PL-88f`** - A request stays marked as answered if its change is later declined, or replaced by one that doesn't name it. - The Specialist isn't told the outcome. - An owner that ends its turn without answering isn't told again.  **Not verified:** no real model has read the new texts, so I haven't seen whether a Specialist picks `ask_change` over `propose_plan`, or whether an owner answers every request.  **Changed outside the plan's file list** - `owner-tool-propose-change.md` now describes the `request` argument. - `OwnerNewsTests.cs` needed `decline_change` in its exact list of owner tools. - `ServerTests.cs` now includes both new tools, so it checks that the server offers them. | 326370 | 64a8ca6a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: ask_change takes requests on some ended plans   The step says ask_change is refused for a plan that has ended. In src/Salon.Engine/PlanRequests.cs, Ask looks for the document in done/ or declined/ only inside `if (state is not { Approved: true })`. A plan that was approved and has landed stays approved in its log, so for it Ask relies on Owner.Ended with the document read from the plan's branch.      Two cases get through:   1. The plan's branch was deleted after the landing. Document() catches the SourceControlException and gives null, Owner.Ended takes a null document as a plan that goes on, and the request is recorded. src/Salon.Host/FolderTaskFeed.cs:638 treats a finished plan with its branch deleted as a normal state.   2. The plan was moved to done/ after a change dropped every remaining gate, so its last gate never landed.      In case 1 the Specialist is told the owner will be asked, but the owner can be given no turn without the branch, so the request stays open for good.      Remedy: refuse where PlanFiles.PathsOf(root, plan) has a finished or declined document, whether or not the plan is approved, and keep the Owner.Ended check under the log's lock. Add tests to PlanRequestTests.cs for an approved plan whose document is in done/ and whose branch is gone, and for an approved plan whose last gate has landed. The only ended plan tested now, TST-PL-3, was never approved.      Found by reading; I did not reproduce it by a run. - to fix: request is not read as the other list arguments are   src/Salon.Tools.Mcp/McpToolServer.cs:648 binds `int[]? request`. The task points to ShowAtGate for how a list argument is read, and every other list argument of the server is taken as JsonElement? and read with ListArguments. That takes one value on its own or a list written as text, and otherwise names the argument and the form wanted. With int[], I expect a call with `request: 3` or `request: "[3]"` to fail at binding, and the owner to get only the general answer of NameUnreadArguments (line 99), which names the tool but not the argument. I read this and did not run such a call.      Remedy: take JsonElement? and read it through ListArguments, which refuses numbers today and so needs to take them for this argument. Add a test for one number, a list, and a list written as text. - to fix: Fold arms in PlanRun.cs are wrongly indented   In src/Salon.Core/PlanRun.cs, about lines 1565-1568, the new arms for RequestsAnswered and RequestDeclined are indented 8 spaces where the switch uses 12. The existing PlanBudgetRaised arm beside them was shifted to 8 as well. Put all three back to 12. - follow-up: A log or git failure in ask_change is not explained   AskChange in src/Salon.Engine/SpecialistRoom.cs does not catch what the plan's log or the repository can throw, such as the IOException of PlanLog.Append when the lock is not had in 30 seconds. BranchReading.Call turns the same exceptions into a refusal with a reason. By the server's code (McpToolServer.cs:99-117) an exception that reaches it becomes "could not read its arguments, or failed on them", which would send the Specialist to look for a fault in its arguments. - follow-up: The plan's Same file line is now untrue   The change edits owner-tool-propose-change.md, though the plan's "Same file" line under SAL-PL-88e says this step does not touch it, because of SAL-PL-86g. The new sentences are needed for the request argument, and the author said they were added. The line should be corrected, and whoever does SAL-PL-86g should expect the file to have changed. - follow-up: Some request rules have no test   I found no test for these, though the code reads right for each: a Specialist whose name differs only in case is refused a second open request; a refused propose_change leaves its request open; a replacement change may name a request that the waiting change answers; and PlanRequests.Answered leaves out a request closed between the call and the put. - unverified: No real model has read the new texts   Whether a Specialist picks ask_change over propose_plan for an approved plan, and whether an owner answers each request with propose_change or decline_change, is not known. No check or tool of this step could show it. | 381970 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A Specialist can now ask a plan's owner for a change with `ask_change(plan, words)`, and `SAL-PL-88e` is ticked. The build passes, and so do the tests I selected for the changed areas, including the server tests that the checks leave out. I didn't run the whole suite; the check step does that.  **What works** - The plan's log keeps each request with a number, the Specialist's name and the words. No planning task is made and no plan address is taken. - The owner is told of each open request once, even one made before its conversation began. The words are quoted and marked as not the user's instruction. - The owner answers with `propose_change` and its new `request` argument, or with the new `decline_change(request, why)`. - The log records which change answers a request, or why it was declined. - The agent texts, the two concept documents and the manual say the same.  **Fixed after the review** - **Ended plans:** `ask_change` now refuses a plan whose document is finished or declined, even if it was approved and its branch is gone. New tests cover that case and a plan whose last gate has landed. - **`request` argument:** it now takes one number, a list, or a list written as text, and a wrong form is refused by name. - **Indentation:** the three lines in `PlanRun.cs` are back in line. - **Failures:** a log or git failure in `ask_change` is now refused with its reason, not reported as unreadable arguments.  **Left for the next step, `SAL-PL-88f`** - A request stays marked as answered if its change is later declined, or replaced by one that doesn't name it. - The Specialist isn't told the outcome. - An owner that ends its turn without answering isn't told again.  **Not verified or not tested** - No real model has read the new texts, so I haven't seen whether a Specialist picks `ask_change` over `propose_plan`, or whether an owner answers every request. - Two rules have no test: a replacement change naming an already-answered request, and a request closed between the owner's call and the put.  **Changed outside the plan's file list** - `owner-tool-propose-change.md` describes the `request` argument. The plan's "Same file" note says this step leaves that file alone because of `SAL-PL-86g`, which is already ticked. - `ListArguments.cs` now also reads lists of numbers, with a test in `ListArgumentsTests.cs`. - `OwnerNewsTests.cs` needed `decline_change` in its list of owner tools. - `ServerTests.cs` lists both new tools. It also has one new test that starts the server, because only that shows a single number binding to `request`. | 110348 | d5453c84 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A failed record after the put is told as no put   In src/Salon.Engine/OwnerNews.cs, Propose first puts the change and then calls PlanRequests.Answered. If that second append throws (for example the IOException of PlanLog.Append when the lock is not had in time), the catch returns (false, message). PlanRunner.DoAsync then settles the ask, so the owner is told 'Your change to the plan was not put to the user' though the change waits for the user, and the request stays open with no answer recorded. The brief covers salon stopping between the two, where the ask is unsettled and put again; it does not cover this case. It is rare, and a new proposal by the owner that names the request would replace the change and record the answer. SAL-PL-88f, which deals with silent owners and replaced changes, is a fitting place to leave the ask unsettled or to say what really happened. Found by reading, not reproduced. - follow-up: Two request rules still have no test   No test covers these, though the code reads right for both: PlanRequests.MayAnswer accepting a number that the change waiting for the user already answers (an owner's second propose_change that names request 1 while change 1 waits), and PlanRequests.Answered leaving out a request that was closed between the owner's call and the put. The second-put test in PlanRequestTests.cs calls OwnerNews.Propose directly, so it does not pass through MayAnswer. The author named both gaps. SAL-PL-88f changes what becomes of a replaced change and should add them. - follow-up: The plan's Same file line is still untrue   Under SAL-PL-88e the plan's document says this step does not touch owner-tool-propose-change.md. The change adds two sentences there on the request argument, which the tool needs. The author says SAL-PL-86g, the reason for that line, is already ticked. The line should be corrected in the plan's document. - follow-up: server.md still says the Specialist changes the plan   In docs/salon/manual/server.md, 'A Specialist proposes a plan' still says that when tasks stop moving the objective forward the Specialist 'stops dispatching and changes the plan', and goes straight on to propose_plan. The new section after it says a running plan is changed with ask_change, so the manual is right as a whole, but a reader of the first section alone could take propose_plan as the way. A link there to 'A Specialist asks for a change' would settle it. - unverified: No real model has read the new texts   Whether a Specialist picks ask_change over propose_plan for an approved plan, and whether an owner answers each request, is not known; no tool or check of this task runs a model. To see it, ask an active Specialist in a real repository to change a running plan. Expect a changeAsked line in that plan's log and no new proposal in the chat, then an owner's turn that ends in propose_change with the request's number or in decline_change with a reason. | 244774 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,383 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,388 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 35, `list_files` 1, `build` 9, `plan_step` 1, `test` 5, 7 refused
- review attempt 1: `read_file` 19, `search_files` 20, `test` 2, 4 refused
- implement attempt 2: `read_file` 10, `search_files` 17, `list_files` 1, `build` 1, `test` 1, 1 refused
- review attempt 2: `read_file` 18, `build` 1, `search_files` 9, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 43 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 4 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `read_file` refused once: "More than one match. The first two start on lines 352 and 376. Give a longer anchor or read by line."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A failed record after the put is told as no put   In src/Salon.Engine/OwnerNews.cs, Propose first puts the change and then calls PlanRequests.Answered. If that second append throws (for example the IOException of PlanLog.Append when the lock is not had in time), the catch returns (false, message). PlanRunner.DoAsync then settles the ask, so the owner is told 'Your change to the plan was not put to the user' though the change waits for the user, and the request stays open with no answer recorded. The brief covers salon stopping between the two, where the ask is unsettled and put again; it does not cover this case. It is rare, and a new proposal by the owner that names the request would replace the change and record the answer. SAL-PL-88f, which deals with silent owners and replaced changes, is a fitting place to leave the ask unsettled or to say what really happened. Found by reading, not reproduced. - follow-up: Two request rules still have no test   No test covers these, though the code reads right for both: PlanRequests.MayAnswer accepting a number that the change waiting for the user already answers (an owner's second propose_change that names request 1 while change 1 waits), and PlanRequests.Answered leaving out a request that was closed between the owner's call and the put. The second-put test in PlanRequestTests.cs calls OwnerNews.Propose directly, so it does not pass through MayAnswer. The author named both gaps. SAL-PL-88f changes what becomes of a replaced change and should add them. - follow-up: The plan's Same file line is still untrue   Under SAL-PL-88e the plan's document says this step does not touch owner-tool-propose-change.md. The change adds two sentences there on the request argument, which the tool needs. The author says SAL-PL-86g, the reason for that line, is already ticked. The line should be corrected in the plan's document. - follow-up: server.md still says the Specialist changes the plan   In docs/salon/manual/server.md, 'A Specialist proposes a plan' still says that when tasks stop moving the objective forward the Specialist 'stops dispatching and changes the plan', and goes straight on to propose_plan. The new section after it says a running plan is changed with ask_change, so the manual is right as a whole, but a reader of the first section alone could take propose_plan as the way. A link there to 'A Specialist asks for a change' would settle it. - unverified: No real model has read the new texts   Whether a Specialist picks ask_change over propose_plan for an approved plan, and whether an owner answers each request, is not known; no tool or check of this task runs a model. To see it, ask an active Specialist in a real repository to change a running plan. Expect a changeAsked line in that plan's log and no new proposal in the chat, then an owner's turn that ends in propose_change with the request's number or in decline_change with a reason."

Said by agents, in their own words:

- implement attempt 1:
  > The first build waited over 30 minutes in the machine's queue for memory and processors, one 5-minute blocked call after another, so compile errors that took a minute to fix showed only at the end. A compile-only call with a smaller claim, or a higher place for short builds, would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRequests.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/owner-tool-decline-change.md`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanRequests.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/ListArguments.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanRequestTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ListArgumentsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
