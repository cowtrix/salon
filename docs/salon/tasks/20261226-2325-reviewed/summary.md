---
task: 20261226-2325-reviewed
address: SAL-TK-954
workflow: reviewed
steps: SAL-PL-90b
stopped: reviewed
started: 2026-12-26T12:25:04Z
ended: 2026-12-26T13:38:13Z
branch: sal/tk-954
base: d50c42c993bd54ea3bedfe70f5a9068bc4354802
tokens: 818138
by-model: claude-opus-5-6=168288, claude-sonnet-5-6=481562
budget: 0
---

# Task 20261226-2325-reviewed

## Task

> Goal: when the person fails a `human` step, the repository's Desk is told at once and gets a turn, on a landed plan too, and the matter goes to the person if that turn ends. SAL-PL-90a built the record of a failure. Leave to later steps: the Fail step act on the page, `YourTurn`, the node's failed state and the "your steps" lines (SAL-PL-90c), and tying a proposed task to the step (SAL-PL-90e). `propose_task` gains no argument here, so the Desk's text must not mention one.
>
> Start here:
> - `src/Salon.Core/PlanRun.cs`: `HumanSteps.Standing` is the one rule for which failures stand. It wants a document that `HumanSteps.Ticked` gave. `StepFailure` has the letter, note, `Seq` and `Said()`; `PlanState.Failures` holds the earlier ones.
> - `src/Salon.Core/Owner.cs`: `Escalations` and `Events` both come from the private `All`. An entry whose `About` is null is only news; one with an `About` becomes an escalation and gets the `pass_up` ending. `AsksNothingKey` lists the keys of news that asks for nothing, and `TurnMeasure` reads it.
> - `src/Salon.Core/Escalations.cs`: `With`, `DeskKey`, `Wakes` (a `plan:` key already wakes the Desk), `DeskText`, `Passing`.
> - `src/Salon.Engine/OwnerNews.cs`: `Pass`, `Live`, `Due`, `Begun`.
> - `src/Salon.Engine/PlanEscalations.cs`: `Current`, `Gone`, `Named`. All three call `Owner.Escalations`.
> - `src/Salon.Engine/PlanMarksDone.cs`: `AtItsTurn` and `OnInto` show how the ticked document is read before and after the last landing. `src/Salon.Cli/PlanCheck.cs`, in `Show`, does the same.
>
> What reading the code showed:
> - `Owner.Escalations` is given the log's state and no document, but whether a failure stands depends on the document: a step may be ticked by hand, on the repository's branch after the landing. The standing failures, or the ticked document, must reach every caller. The callers are `PlanEscalations`, `FolderTaskFeed.ReadEscalations` and `PlanCheck.Show`; through `PlanEscalations` they include `OwnerNews.Pass`, `DeskRoom` (`PassUp`, the check of a draft's `about`, `Untied`), `OwnerRoom` and `MachineCommands.ProblemGone`. Read the document one way for the engine's callers. A caller that is not given it must not silently report that no failure stands: `Gone` would then call the problem settled. `Gone` answers false where it cannot tell.
> - `Pass` skips a plan for which `Live` gives null, which a landed plan is. Only failures are to be passed for such a plan. Its other escalations stay as they are now, and `Live` keeps its meaning for its other callers.
> - In the Desk's part of `Pass`, `state.Passes.Last(... From == Owner)` throws where no owner passed the matter, and the `catch` there does not take that exception. A failure never has an owner's passing, so its text cannot come from `DeskText` as it stands, which says that the owner did not settle it.
> - `With` gives `Owner` where there are no passings. A `failed:` key begins with `Desk`, and is `User` once the Desk has passed it.
> - `PlanView.EscalationsOf` sets one `Open` for all of a plan's escalations, false once the last gate has landed. Only a failure is to be open on a landed plan. It is never open on a declined one. The same method takes `Step` from a `stranded:` key alone.
> - `FolderTaskFeed` keeps what it read. Its shorter path calls `ReadEscalations` with the kept document while the log and the plan's tip have not moved. `ReadEscalations` gets the document as written, not as ticked, so `onInto` must reach it. A tick by hand on the repository's branch is noticed through `Unmet`; see that the escalation ends then too.
> - `WorldView.Place` puts an escalation on one node: the one it is about, or the plan's where that node is not there. The step's line asks for it in the column of the plan and of the step. Showing it on both must not make the command bar hold two items or count the matter twice. A part, such as `c1`, has no node of its own: show its failure on its step.
> - `WorldColumn.razor` (`Escalated`, `Holder`) already draws an escalation's title and holder. `EscalationWidgets.NameOf` names one that has no title, and `Items` puts what waits on the person in the Desk's conversation. An escalation the Desk passed up with no title needs a name that says the step failed.
> - `PlanCheck.Show` prints only escalations that have a passing. Its "These failed." block already lists each failure with its notes, so do not print the notes twice.
>
> Settled:
> - The key's `<seq>` is `StepFailure.Seq`, so failing a step again makes a new key, a new telling and a new Desk turn. Only the latest failure stands; the earlier notes go in its text.
> - The note is the person's words: quote it, on one line, as the other texts here quote.
> - The `about` must be unique among the plan's escalations, hold no `/` (the Desk's `about` is split at the first one) and be usable by `Named`.
> - The owner is told by an `Events` entry with a null `About`, once for each failure, saying that nothing is asked of it. The key counts in `AsksNothingKey`. No tool of the owner's takes a failure.
> - The Desk's text says that it may propose a task that mends the fault, that the mend goes into the repository's branch as a task of no plan, that it cannot pass or fail the step, and what happens when its turn ends. Where the Desk only proposes a task and does not pass the failure up, the failure still goes to the person when the turn ends. SAL-PL-90e changes that later.
> - A paused Desk, a Desk at its usage limit and a turn that fails are treated as for any other escalation in `Pass`.
> - A failure ticks nothing and changes nothing in `PlanSchedule`.
>
> Tests: `FailedStepNewsTests` copies its fixture from `tests/Salon.Engine.Tests/EscalationTests.cs`, which has `News`, `Desk`, `DeskTurn`, `PassUp` and `Passes`. `An_escalation_the_owner_passes_up_goes_to_the_desk_and_from_the_desk_to_the_user_each_with_its_line` is the test nearest in shape, and `The_server_passes_an_escalation_up_and_gives_the_desk_one_turn_on_it` runs the server's round. Take `Fail` and `LandAsync` from `tests/Salon.Engine.Tests/PlanStepFailTests.cs`. Beyond the four faults the line names, cover: a failure ended by a tick made by hand on the repository's branch after the landing; `pass_up` for a landed plan; and another kind of escalation that stays closed on a landed plan. For the page's side, copy `tests/Salon.UI.Tests/EscalationItemsTests.cs` for the item in the Desk's conversation and `tests/Salon.Core.Tests/WorldViewTests.cs` for the nodes.
>
> Documents: change only what a failed step changes, under the headings the line names. In SAL-CN-3 the rule that a plan's escalation begins with its owner gains this one exception.
>
> The step's line, as the user approved it: **The Desk is told of a failed step.** A standing failure of `SAL-PL-90a` is a `PlanEscalation` with the key `failed:<letter>:<seq>`, defined in `src/Salon.Core/Escalations.cs`. The escalation's text gives the step's address and words, the note as a quotation, and the earlier notes. `Escalations.With` gives such a key to the Desk at once. `OwnerNews.Pass` tells the Desk of the failure under `Escalations.DeskKey`, which gives the Desk a turn, for every approved plan that is not declined, whether or not the plan has an owner. The Desk's text for a failure asks for a task that mends the fault. When the Desk's turn ends, the escalation goes to the person, as other escalations do. `pass_up` in `DeskRoom` takes the failure's `about` for a landed plan too. A plan's owner, where there is one, is told once that the step failed and that nothing is asked of the owner, and gets no `pass_up` for the failure. `PlanEscalations`, `FolderTaskFeed`, `PlanView.EscalationsOf` and `EscalationWidgets` show the escalation, open on a landed plan too. The escalation that has come to the person is a pending item in the command bar, in the Desk's conversation, as `docs/salon/styles/layout.md` says under "Where each thing is read and answered". The column of the plan and of the step shows the escalation's title and who has it, as "The right-hand column" of `layout.md` says. `desk.md` and `owner.md` each gain what a failed step is. The step updates SAL-CN-3 ("In a plan") with the failed step as a kind of escalation that begins with the Desk and stands on a landed plan with no owner. The step also updates SAL-CN-7, SAL-CN-12 and `docs/salon/manual/server.md`. Tests with the simulated repository and the fake provider, after `OwnerNewsTests`, catch: a Desk given no turn for a failure on a landed plan; an owner asked to settle a failure; a second failure of a step that gives no new turn; and an escalation still shown after the step is marked done.
>
> This is step SAL-PL-90b of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've built `SAL-PL-90b`: failing a human step now tells the repository's Desk and gives it a turn, on landed plans too. I've ticked the step. The build passes, and so do the tests I selected.  **What it does** - A standing failure is an escalation with the key `failed:<letter>:<seq>`. It starts with the Desk and waits on you once the Desk's turn ends. - The plan's owner is told once and asked for nothing. - The escalation shows in the Desk's conversation in the command bar, in the plan's and step's columns, and in `salon plan show`. It ends when the step is marked done or ticked by hand. - I added the failed step to `desk.md`, `owner.md`, SAL-CN-3, SAL-CN-7, SAL-CN-12 and `server.md`. - New tests are in `FailedStepNewsTests.cs`, with a few more in the node, plan view and command-bar tests.  **Left undone:** nothing in this step. The Fail step button, the node's failed state and linking a proposed task to the step belong to later steps.  **Not verified** - I didn't look at the page in a browser; only tests cover what it shows. - I ran selected tests, not the whole suite. - No test covers a paused Desk or one at its usage limit for a failure. Both use the same code as other escalations. - The new agent texts have only been run against the fake provider.  **Changed files the plan didn't list** - `PlanCheck.cs` reads escalations too, so it needed the ticked plan document. It names a failure without repeating its notes. - `TaskArchive.cs` now lets the engine reach its repository to read that document. - `WorldView.cs` puts the failure on both the plan's and the step's column, counted only once. - `PreparedProbe.cs` and several existing tests changed only because two method signatures did. - `WorldViewTests.cs`, `PlanViewTests.cs` and `EscalationItemsTests.cs` got the new tests. | 481562 | ca2346a2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The page with a failed step was not seen in a browser   No scene of src/Salon.Mock/Scenes.cs holds a failed human step, so neither the author nor I could look at it. Tests cover the data under the page: the nodes in WorldViewTests, the open state in PlanViewTests, the item's name in EscalationItemsTests and the feed in FailedStepNewsTests. To check it, run `salon plan fail` on a human step of a landed plan with the server running. Expect 'Step <letter> failed' under Escalations in both the plan's and the step's column, first 'With the Desk' and then 'Waits on you'. Expect one pending item in the Desk's conversation, which ends once the step is marked done. - unverified: No real Desk has answered the new failure text   Escalations.FailureDeskText and the new paragraph of desk.md ran only against the fake provider. Whether a real Desk proposes a task of no plan and then calls pass_up with `<plan>/failed-<letter>` shows only in a live turn. Fail a step and read the Desk's turn: expect a proposal, and a line passed up to the person. - follow-up: Pass's filter for a landed plan has no test   OwnerNews.Pass keeps only failures where Live gives null (`live is not null \|\| Escalations.FailureKeyed(e.Key)`). The code is right by reading. The test that another kind stays closed on a landed plan is of PlanView.EscalationsOf alone, so removing this filter would fail no test. A row with a landed plan that holds both a standing failure and another escalation, such as a used-up budget, would hold it: only the failure should reach the Desk or be recorded as passed. - follow-up: A failed part, such as c.1, has no test of where it shows   WorldView puts a part's failure on its step through StepOf, and EscalationView's Details link falls back to the plan's node, which now holds the failure too. Both are right by reading. FailedStepNewsTests and the new WorldViewTests case use whole steps only, so nothing holds the key `failed:c.1:<seq>` being drawn on step c. | 336576 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,469 tests passed

## Tool calls

- implement attempt 1: `read_file` 67, `search_files` 50, `list_files` 4, `build` 6, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 22, `build` 2, `search_files` 19, `test` 3

## Session compressions

- implement attempt 1: 2

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 162767, 166329
- waited: 52 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: The page with a failed step was not seen in a browser   No scene of src/Salon.Mock/Scenes.cs holds a failed human step, so neither the author nor I could look at it. Tests cover the data under the page: the nodes in WorldViewTests, the open state in PlanViewTests, the item's name in EscalationItemsTests and the feed in FailedStepNewsTests. To check it, run `salon plan fail` on a human step of a landed plan with the server running. Expect 'Step <letter> failed' under Escalations in both the plan's and the step's column, first 'With the Desk' and then 'Waits on you'. Expect one pending item in the Desk's conversation, which ends once the step is marked done. - unverified: No real Desk has answered the new failure text   Escalations.FailureDeskText and the new paragraph of desk.md ran only against the fake provider. Whether a real Desk proposes a task of no plan and then calls pass_up with `<plan>/failed-<letter>` shows only in a live turn. Fail a step and read the Desk's turn: expect a proposal, and a line passed up to the person. - follow-up: Pass's filter for a landed plan has no test   OwnerNews.Pass keeps only failures where Live gives null (`live is not null || Escalations.FailureKeyed(e.Key)`). The code is right by reading. The test that another kind stays closed on a landed plan is of PlanView.EscalationsOf alone, so removing this filter would fail no test. A row with a landed plan that holds both a standing failure and another escalation, such as a used-up budget, would hold it: only the failure should reach the Desk or be recorded as passed. - follow-up: A failed part, such as c.1, has no test of where it shows   WorldView puts a part's failure on its step through StepOf, and EscalationView's Details link falls back to the plan's node, which now holds the failure too. Both are right by reading. FailedStepNewsTests and the new WorldViewTests case use whole steps only, so nothing holds the key `failed:c.1:<seq>` being drawn on step c."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanEscalations.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/EscalationWidgets.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Core.Tests/ReviewFindingsTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/FailedStepNewsTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanChoiceWaitTests.cs`
- `tests/Salon.Engine.Tests/PlanGateMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
- `tests/Salon.UI.Tests/EscalationItemsTests.cs`
