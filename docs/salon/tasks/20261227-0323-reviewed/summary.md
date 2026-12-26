---
task: 20261227-0323-reviewed
address: SAL-TK-976
workflow: reviewed
steps: SAL-PL-90e
stopped: reviewed
started: 2026-12-26T16:23:26Z
ended: 2026-12-26T17:43:36Z
branch: sal/tk-976
base: f55ee6eb048ad03fa45a47efe8a96b3cbf16d6c3
tokens: 1219437
by-model: claude-opus-5-6=295729, claude-sonnet-5-6=627979
budget: 0
---

# Task 20261227-0323-reviewed

## Task

> A person can already mark a human step of a plan failed, with a note. The failure goes to the repository's Desk as an escalation, and to the person when the Desk's turn ends. What is missing is the tie between the failure and the task the Desk proposes to mend it. This step makes that tie.
>
> Not part of this step:
> - SAL-PL-90f gives the step back to the person: its turn, its drawn state, "your steps", and telling the plan's owner of the mend.
> - SAL-PL-90g adds dropping a failed step.
> So a mended step may still be drawn as failed when you are done.
>
> ## Where to start
> This list is a start and no limit.
> - `src/Salon.Core/Desk.cs`: `TaskProposed` has the optional fields `Builds`, `Rewrites` and `Reshapes`, whose shape `Mends` can copy. `Proposal` further down has `Open`, `Waiting`, `Held`, `Dropped`, `Claimed` and `Decided.TaskId`.
> - `src/Salon.Engine/DeskRoom.cs`: `Propose` checks `builds`, `rewrites` and `reshapes`. The address is minted near its end, so refuse a bad `mends` before that. The calls are matched by argument position in the `Desk.ProposeTask when select is [...]` arms, and `CheckWrites` is where a proposal's writes are checked. `PassUp` in the same file is how a Desk passes a failure up.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ProposeTask` passes its optional arguments on by position. A new one goes last.
> - `src/Salon.Engine/ProposalWaits.cs`: `StateOf` already says of a proposal and its task whether the work is not done, merged, ended unmerged (declined, withdrawn, dropped, task ended) or unknown. `DeskRoom` holds one; `OwnerNews` does not.
> - `src/Salon.Engine/OwnerNews.cs`: `Pass()` tells the Desk of escalations and passes them to the person. It also runs for a landed plan with a failure, which `Due()` does not.
> - `src/Salon.Core/Owner.cs`: `Escalations` and its private `Failures` list the failures that stand. `src/Salon.Engine/PlanEscalations.cs` goes through it.
> - `src/Salon.Core/PlanRun.cs`: `StepFailed`, `StepFailure`, `HumanSteps.Standing`, `PlanState.Failures`, and the `JsonDerivedType` list above `PlanEvent`, where a new event must be registered or the log cannot be read.
> - `src/Salon.Core/Escalations.cs`: `FailureKey`, `FailedLetter`, `With` and `FailureDeskText`.
> - `src/Salon.Core/Events.cs`: `Merged` of a task has `Into` and `Commit`.
> - What the person reads of escalations: `ReadEscalations` in `src/Salon.Host/FolderTaskFeed.cs` for the page, and `Show` in `src/Salon.Engine/PlanCheck.cs` for `salon plan show`.
> - The proposal as shown: `src/Salon.Cli/ProposalText.cs` (the "Builds" line), `Widget` in `src/Salon.Host/DeskFeed.cs`, `ProposalWidget` in `src/Salon.UI/IWorldFeed.cs`, and `src/Salon.UI/World/Widgets/ProposalView.razor` (`<dt>Builds</dt>`).
> - `src/Salon.Core/Texts/desk.md`: the paragraph that begins "A step of a plan that only the person can do may fail".
>
> ## What is settled
> - **One failure, not only one step.** The proposal is tied to the failure that stood when it was made (`StepFailure.Seq`), as well as to the step. If the person fails the step again later, the earlier mend neither holds back nor mends the new failure.
> - **`mends` takes a step's full address**, and a part's as well (`SAL-PL-5c.1`). The plan may have landed, and may have no owner.
> - **One rule for "open".** The refusal of a second mend, the holding back of the failure and the recording of the merge should read the same standing of the proposal and its task. An approved proposal that waits on other work, is held, or is just being started is still open. For the overlap, `reshapes` counts only proposals that are open or waiting; for `mends`, one whose task is still running or waits at a gate counts too.
> - **Never hold a failure for good.** Where the standing of the proposal or task cannot be read, or the record is gone, do not leave the failure hidden without end.
> - **Where the hold goes in `OwnerNews.Pass`.** In the part for the Desk there are two ways to the person: the Desk called `pass_up`, or its turn ended. The hold must come before both. The check on `told.Asks` just there is the pattern. Once the mend is declined or ends unmerged, the same two ways pass the failure on, and a line the Desk gave is kept.
> - **The person may have the failure already.** The Desk can propose the mend in a later turn, after the failure was passed up. The page and `salon plan show` must then not show the person both the open proposal and the failure as waiting on them. If the mend then comes to nothing, the failure is with the person again.
> - **Mended means no escalation, but still a failure.** Leave a mended failure out in one place, where escalations are listed, so that the page, `salon plan show`, `pass_up` and the news agree. Do not leave it out of `HumanSteps.Standing`: other views read that, and SAL-PL-90f decides what they show.
> - **Recording the mend.** Do it on the server's pass, for landed plans and plans with no owner too, so not in `Due()`. Check for an existing record inside the `PlanLog.Append` callback, so that two passes or two processes write one. The commit is the one the task's `Merged` event gives. A task merged into some other branch than the one the plan lands into mends nothing, and its failure goes to the person.
> - **The Desk's texts.** `FailureDeskText` and `desk.md` both say the failure goes to the user when the turn ends, with or without a line. That is no longer true with an open mend, so both must say what happens now, and to give `mends` with the step's address.
>
> ## Tests
> Put them in `tests/Salon.Engine.Tests/StepMendTests.cs`. Copy the fixture of `FailedStepNewsTests.cs` beside it: it has a simulated repository, a landed plan (`LandAsync`), `Fail`, a Desk's turn with scripted tool calls, `Show`, and a page feed. `DeskRoomTests.cs` shows how refusals of `propose_task` are tested.
>
> Besides the tests the step names, cover:
> - a second failure of the step while the first one's mend is open
> - a mend proposed after the failure had already gone to the person, on the page and in `salon plan show`, and then declined
> - a landed plan with a failed step and also another escalation, such as a used-up budget: only the failure reaches the Desk. The filter for this is already in `OwnerNews.Pass` (`Escalations.FailureKeyed` on the escalations of a plan that is not live) and has no test today.
>
> ## Done when
> A Desk can propose a mend for a failed step. From then on the person sees one thing at a time: the proposal, then its task, and the failure only if that comes to nothing. After the merge the plan's log holds one `stepMended`, and the failure is on no list of escalations.
>
> The step's line, as the user approved it: **A mend is tied to its failed step.** The Desk's `propose_task` takes `mends`, the address of a step with a standing failure. `TaskProposed` in `src/Salon.Core/Desk.cs` defines the field. `mends` is refused for a step with no standing failure, together with `builds`, `rewrites` or `reshapes`, for a workflow that writes nothing, and while another proposal or task that mends the step is open. The proposal shows the person the step that the task mends, at a terminal and on the page. On the page the proposal is a pending item in the command bar, in the Desk's conversation, and the item's body names the step (`src/Salon.UI/World/Widgets/ProposalView.razor`), as `docs/salon/styles/layout.md` says under "Where each thing is read and answered" and "The command bar". While such a proposal is open, or the proposal's task is neither merged nor ended, the failure of `SAL-PL-90b` is not passed to the person as an escalation. A declined proposal or an ended task puts the escalation with the person. The server records a new `stepMended` event, with the step, the failure, the task and the commit, once the task is merged into the branch the plan lands into. A failure with a `stepMended` event is no longer an escalation. The Desk's text for a failure says to give `mends`. The step updates SAL-CN-3 ("In a plan") with when a failure's escalation is held back and when it ends. The step also updates SAL-CN-7, `server.md` and `page.md`. Tests after `DeskRoomTests` catch: a mend accepted for a step that has not failed; a person shown both the proposal and the escalation; a failure lost when the proposal is declined; a task merged and no mend recorded, on a plan with no owner; and a mend recorded twice.
>
> This is step SAL-PL-90e of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The tie between a failed step and the task that mends it is built, and `SAL-PL-90e` is ticked. The build and the related tests passed, including the seven new ones in `StepMendTests.cs`. I didn't run the full test suite; the `check` step does that.  **What it does** - `propose_task` takes `mends`, the address of a step with a standing failure, and refuses it in the cases the step lists. - While the proposal or its task is open, you aren't asked about the failure. This also applies if the failure had already reached you, both on the page and in `salon plan show`. If the proposal is declined or the task ends unmerged, the failure comes back to you. - Once the task is merged into the branch the plan lands into, the server records one `stepMended` and the escalation ends. A mended step may still be drawn as failed until `SAL-PL-90f`. - The proposal preview and the page name the mended step, and SAL-CN-3, SAL-CN-7, `server.md`, `page.md` and `desk.md` are updated.  **Files changed outside the plan's list** - `src/Salon.Core/Owner.cs`: the one place mended failures are left out. - `src/Salon.Engine/ProposalWaits.cs`: the one rule for whether a mend is still open. - `src/Salon.Engine/Factories.cs`: the news pass now needs that rule. - `src/Salon.Cli/PlanCheck.cs`: `salon plan show` hides a held failure. The task's notes put this file under `Salon.Engine`, but it lives in `Salon.Cli`. - `docs/salon/manual/commands.md`: the terminal preview now shows the mended step.  `PlanEscalations.cs` was on the list but needed no change.  **Behaviour to know about** - A step can have only one mend open at a time, even if it has been failed again since. The earlier mend doesn't hold back the newer failure.  **Not verified** - I didn't look at the new "Mends" row on the page. - No test covers the refusal for a workflow that writes nothing, a part's address such as `c.1`, `mends` passed through the MCP tool, or a merge into a different branch. - The page and `salon plan show` can only hide a held failure if the repository is on the machine's repository list. | 415472 | 5c43de6c |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-90e` is built and ticked. The failed check was one old test whose "too many arguments" case became a valid call once `mends` was added; it now passes one argument more. The related test classes, including the nine tests in `StepMendTests.cs`, pass. I didn't rerun the whole suite; the `check` step does that.  **What it does** - `propose_task` takes `mends`, the address of a step or part with a standing failure, and refuses it in the cases the step lists. - While the proposal or its task is open, you aren't asked about the failure. This also applies if it had already reached you, both on the page and in `salon plan show`. - If the proposal is declined or the task ends unmerged, the failure comes back to you. The same happens if the task merges into a branch other than the one the plan lands into. - Once the task is merged into the plan's branch, the server records one `stepMended` and the escalation ends. A mended step may still be drawn as failed until `SAL-PL-90f`. - The terminal preview and the page name the mended step, and SAL-CN-3, SAL-CN-7, `server.md`, `page.md`, `commands.md` and `desk.md` are updated.  **Files changed outside the plan's list** - `src/Salon.Core/Owner.cs`: the one place mended failures are left out. - `src/Salon.Engine/ProposalWaits.cs`: the one rule for whether a mend is still open. - `src/Salon.Engine/Factories.cs`: the news pass now needs that rule. - `src/Salon.Cli/PlanCheck.cs`: `salon plan show` hides a held failure. The task's notes put this file under `Salon.Engine`, but it lives in `Salon.Cli`. - `docs/salon/manual/commands.md`: the terminal preview now shows the mended step. - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: the old test fixed above. - `tests/Salon.Engine.Tests/SimulatedTestRepo.Scenarios.cs`: a way for a test to check out another branch.  `PlanEscalations.cs` was on the list but needed no change.  **Behaviour to know about** - A step can have only one mend open at a time, even if it has been failed again since. The earlier mend doesn't hold back the newer failure. - The page and `salon plan show` can only hide a held failure if the repository is on the machine's repository list.  **Not verified** - I didn't look at the new "Mends" row on the page, as no made-up scene has a proposal that mends a step. - No test passes `mends` through the MCP tool; I checked its position by reading the code. | 114245 | 05d17c83 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: ServerTests fails: `mends` is not in its parameter list   `Salon.Tools.Mcp.Tests.ServerTests.The_desks_tools_are_listed_with_their_parameters` (tests/Salon.Tools.Mcp.Tests/ServerTests.cs:353) names every parameter of `propose_task` and fails now that `mends` is one: expected `"loops", "name"`, actual `"loops", "mends", "name"`. I ran the class with `everyTier`: 33 passed, 1 failed. It is in the `process` tier, so the task's `test` check does not run it. Add `"mends"` to the list. In the same file, `A_proposal_passes_on_a_workflows_name_or_the_steps_and_loops_as_one_document` checks the place of each optional argument, and has no row for `mends`. Add one: a call with `("workflow", "direct"), ("mends", "SAL-PL-5c")` and the expected text with `mends` in the last place, after the empty `rights`. DeskRoom matches by position, so nothing else catches a wrong place between the tool and the room. Run it with `test`, `select` `ServerTests`, `everyTier` true. - to fix: `MendedFailure` took the doc comment of `TaskProposed`   src/Salon.Core/Desk.cs:6-16. The new record was put between the summary of `TaskProposed` ("The Desk put a task to the human as a preview...") and `TaskProposed` itself. `MendedFailure` now has two `<summary>` blocks, the first of which describes something else, and `TaskProposed` has none. Move `MendedFailure` with its own summary above the summary of `TaskProposed`, or below that record. - to fix: `CheckOut` repeats `CheckOutBranch` in the test repository   tests/Salon.Engine.Tests/SimulatedTestRepo.Scenarios.cs:15 adds `CheckOut(string branch) => _source.CheckOutBranch(Root, branch)`. The method just beneath it, `CheckOutBranch(string branch)`, is the same call and was there already. Remove `CheckOut` and call `repo.CheckOutBranch("elsewhere")` in `StepMendTests.A_mend_merged_into_another_branch_than_the_plans_leaves_the_failure_to_the_person`. - unverified: The Mends row was not seen on the page   No scene of src/Salon.Mock has a proposal that mends a step, so `look` cannot show the new row of src/Salon.UI/World/Widgets/ProposalView.razor. By reading, it has the same markup as the Builds row beside it, and src/Salon.Host/DeskFeed.cs fills it from `Asked.Mends.Step`. To see it: on a real server, mark a human step failed, let the Desk propose a mend, and open the proposal in the Desk's command bar. Its body should have a line `Mends` with the step's address, and the failure should not be listed as an item beside it. - follow-up: `pass_up` still answers that a held failure goes to the user   src/Salon.Engine/DeskRoom.cs, `PassUp` for a matter of a plan, answers "Recorded. It goes to the user with your line." also where an open mend holds the failure back. The Desk may then tell the person that the failure is on its way to them. The Desk's prompt texts say it rightly, and the task asked for those only. The answer could say that the line is kept and is shown only if the mend comes to nothing. | 313360 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-90e` is built and ticked, and the review's findings are fixed. The build passes, and so do the test classes I ran, including the process-tier `ServerTests`. I didn't run the whole suite; the `check` step runs the first tier.  **What it does** - `propose_task` takes `mends`, the address of a step or part with a standing failure, and refuses it in the cases the step lists. - While the proposal or its task is open, the person isn't asked about the failure. This also applies if it had already reached them, both on the page and in `salon plan show`. - If the proposal is declined or the task ends unmerged, the failure goes back to the person. The same happens if the task merges into a branch other than the one the plan lands into. - Once the task is merged into the plan's branch, the server records one `stepMended` and the escalation ends. A mended step may still be drawn as failed until `SAL-PL-90f`. - The terminal preview and the page name the mended step. SAL-CN-3, SAL-CN-7, `server.md`, `page.md`, `commands.md` and `desk.md` are updated.  **Fixed after review** - `ServerTests` now lists `mends` and checks that the tool passes it in the last position. - `TaskProposed` has its doc comment back. - The duplicate `CheckOut` test helper is gone. - `pass_up` no longer says a held failure goes to the user. It now says they read the line only if the mend comes to nothing. No test covers that wording.  **The "Mends" row on the page** I temporarily gave the made-up proposals a `mends` value and looked at a held one, which showed "Mends SAL-PL-5c.1" with the other facts. I then removed the temporary change. By reading the code, an open proposal shows the same row above "Details", but I didn't see that one on screen.  **Files changed outside the plan's list** - `src/Salon.Core/Owner.cs`: the one place mended failures are left out. - `src/Salon.Engine/ProposalWaits.cs`: the one rule for whether a mend is still open. - `src/Salon.Engine/Factories.cs`: the news pass now needs that rule. - `src/Salon.Cli/PlanCheck.cs`: `salon plan show` hides a held failure. The task's notes put this file under `Salon.Engine`, but it is in `Salon.Cli`. - `docs/salon/manual/commands.md`: the terminal preview now shows the mended step. - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: an old "too many arguments" case became valid once `mends` was added, so it now passes one more. - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`: the review fix above.  `PlanEscalations.cs` was on the list but needed no change.  **Behaviour to know about** - A step can have only one mend open at a time, even if it has been failed again since. The earlier mend doesn't hold back the newer failure. - The page and `salon plan show` can only hide a held failure if the repository is on the machine's repository list. | 98262 | 422d1588 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Mends row not seen on an open proposal   No scene of src/Salon.Mock has a proposal with `mends`, so I could not see the row with `look`. The author saw it on a held proposal, with a temporary change since removed. By reading src/Salon.UI/World/Widgets/ProposalView.razor, an open proposal draws the row in the same `facts` list, above Details. To see it: on a real server mark a human step failed, let the Desk propose a mend, and open the proposal in the Desk's command bar. Expect a line `Mends` with the step's address, and no item for the failure beside it. - follow-up: No test shows the mended step to the person   No test would fail if the `Mends:` line of src/Salon.Cli/ProposalText.cs or the last argument of `Widget` in src/Salon.Host/DeskFeed.cs were lost. tests/Salon.Host.Tests/ProposalCommandTests.cs (lines 91 and 157) already checks `Builds: TST-PL-1a` and `Reshapes: TST-PL-2` in the terminal's preview and answer, and could take a proposal that mends a step in the same way. - follow-up: A recorded mend still takes the plan's lock each pass   src/Salon.Engine/OwnerNews.cs, `Pass` and `RecordMends`: `Mends` goes on returning a merged mend after its `stepMended` is written, so each later pass calls `PlanLog.Append` again for that plan, which takes the log's lock and folds the log, only to write nothing. Nothing is recorded twice. Passing over mends whose failure is already in `state.StepMends` before the call would spare it; the check inside the callback must stay. | 278098 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not…`. It was run twice: Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not_in_order_is_refused_and_nothing_is_appended_but_the_call alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,550 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,550 tests passed

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 70, `build` 2, `test` 5, `plan_step` 1, 1 refused
- implement attempt 2: `read_file` 10, `search_files` 17, `list_files` 1, `test` 2
- review attempt 1: `read_file` 19, `search_files` 19, `build` 1, `test` 2
- implement attempt 3: `search_files` 17, `read_file` 13, `build` 4, `test` 2, `look` 4
- review attempt 2: `read_file` 16, `search_files` 16, `build` 1, `test` 1, `look` 1

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 34 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 173820, 168397
- review finding: review attempt 2: passed with findings: "- unverified: Mends row not seen on an open proposal   No scene of src/Salon.Mock has a proposal with `mends`, so I could not see the row with `look`. The author saw it on a held proposal, with a temporary change since removed. By reading src/Salon.UI/World/Widgets/ProposalView.razor, an open proposal draws the row in the same `facts` list, above Details. To see it: on a real server mark a human step failed, let the Desk propose a mend, and open the proposal in the Desk's command bar. Expect a line `Mends` with the step's address, and no item for the failure beside it. - follow-up: No test shows the mended step to the person   No test would fail if the `Mends:` line of src/Salon.Cli/ProposalText.cs or the last argument of `Widget` in src/Salon.Host/DeskFeed.cs were lost. tests/Salon.Host.Tests/ProposalCommandTests.cs (lines 91 and 157) already checks `Builds: TST-PL-1a` and `Reshapes: TST-PL-2` in the terminal's preview and answer, and could take a proposal that mends a step in the same way. - follow-up: A recorded mend still takes the plan's lock each pass   src/Salon.Engine/OwnerNews.cs, `Pass` and `RecordMends`: `Mends` goes on returning a merged mend after its `stepMended` is written, so each later pass calls `PlanLog.Append` again for that plan, which takes the log's lock and folds the log, only to write nothing. Nothing is recorded twice. Passing over mends whose failure is already in `state.StepMends` before the call would spare it; the check inside the callback must stay."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/ProposalText.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.Scenarios.cs`
- `tests/Salon.Engine.Tests/StepMendTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
