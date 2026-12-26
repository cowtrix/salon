---
task: 20261227-0446-reviewed
address: SAL-TK-982
workflow: reviewed
steps: SAL-PL-90f
stopped: reviewed
started: 2026-12-26T17:46:54Z
ended: 2026-12-26T18:17:07Z
branch: sal/tk-982
base: 3669882a5fab13778d0b596f23857ab7792b0964
tokens: 505270
by-model: claude-opus-5-6=129991, claude-sonnet-5-6=245288
budget: 0
---

# Task 20261227-0446-reviewed

## Task

> Goal: once a task that mends a failed `human` step is merged, the step comes back to the person to try again, says what mended it, and can be passed or failed anew. SAL-PL-90a to 90c built the failure, the Desk's news and the page; SAL-PL-90e records `stepMended`. Leave Drop step to SAL-PL-90g.
>
> Start here:
> - `src/Salon.Core/PlanRun.cs`: `StepMended` (`Step`, `Failure`, `Task`, `Commit`), `PlanState.StepMends`, and `HumanSteps.Standing`, the one rule for which failure stands. A mend belongs to one failure, by `Failure` = the failure's `Seq`.
> - `src/Salon.Core/PlanView.cs`: `PlanStepView` (`YourTurn`, `MayMark`, `Standing`, `Failures`, `Same`), `LeftFailed`, and `Of`, whose `standing` feeds `YourTurn`, `StateOf` and `StateOfSplit`.
> - `src/Salon.Core/WorldView.cs`: the step node's `State`, `Live` and `WaitsOnHuman`, and `LeftLine`. `src/Salon.Core/WaitRule.cs` reads `YourTurn`.
> - `src/Salon.Core/Owner.cs`: `Events`, the private `Failures`, and `AsksNothingKey`.
> - `src/Salon.Engine/OwnerNews.cs`: `Due` tells the owner, each key once. `Begun` passes no document on purpose, so that a failure is still told to an owner that begins later. `Pass` calls `RecordMends`.
> - `src/Salon.Cli/PlanCheck.cs`, `Show`: `failing`, `left`, "These failed." and "Failed before."
> - `src/Salon.UI/Components/PlanCommands.razor`: the `step-failures` section and the two `plan-left` lists.
> - `src/Salon.Mock/Scenes.cs`, scene `plan-waits-on-you`, and `LeftToYou` in `src/Salon.Mock/MockWorld.cs`, which sets `YourTurn` from `Standing is null`.
>
> Settled:
> - "Standing" and "drawn as failed" are two things. A mended failure still stands in the sense of `HumanSteps.Standing`: leave that rule as it is. A step is drawn as failed where its standing failure has no mend. `YourTurn`, `PlanStepState.Failed` (a split step and its parts too), `LeftFailed`, the "failed steps" line and the "Failed" lists all follow the second.
> - Define once in `src/Salon.Core` whether a failure is mended, and by what. `Owner.Failures` and `propose_task` in `src/Salon.Engine/DeskRoom.cs` (near line 1283) each test `StepMends` inline today; have them use it.
> - Fail step on a mended step records a new failure with a new `Seq`, which no earlier mend covers. So the step is failed again, with nothing left that says it is mended, and the Desk gets a new turn. `Escalations.FailureText` already quotes the earlier notes; the test is to show that this holds after a mend.
> - Merged is not installed. Say which task mended the step and the commit that holds the mend, and do not say or suggest that the build the person runs has it.
> - `StepMended.Task` is a task id. Show the task's address where the reader already has it at hand, else the id. Do not add a read of task logs to each page refresh for it.
> - The owner's news of a mend has a key made from the failure's number, asks for nothing (so `AsksNothingKey` includes it) and gives no `pass_up`. Its text names the step, the note, the task and the commit, since the mend may be recorded before the owner was told of the failure. Tell it only while the mended failure is the standing one. Treat it as failures are treated in `Begun`. A landed plan has no owner and tells no one.
>
> What reading the code showed (nothing was run):
> - `WorldSession.StateName` (`src/Salon.UI/WorldSession.cs`) says "failed" by `PlanStepState.Failed`, ahead of "waiting on you". With the state no longer `Failed`, a mended step should read "waiting on you" with no change there. Check it.
> - `Toolbar.razor` offers Complete step and Fail step by `MayMark`, which a failure or a mend does not change.
> - In `PlanCheck.Show`, a mended step's failures would fall under "Failed before." once the step leaves `failing`. A mended step should appear once, as mended, with all its notes, the task, the commit and `salon plan done`. That holds on a plan that still runs too, where "these wait on you" is not printed today. On a landed plan it is among the steps that wait on the person.
> - In the column, `one.Standing` chooses the heading "Failed". A mended step needs its own heading, and shows the mend and the standing note unfolded below the toolbar, with the earlier notes folded beneath as now. It is drawn without moves too.
>
> Tests:
> - New `tests/Salon.Engine.Tests/StepRetryTests.cs`. Copy the fixture of `StepMendTests` in the same folder; its `A_merged_mend_is_recorded_once_on_a_plan_with_no_owner_and_ends_the_escalation` shows how a mend is proposed, merged and recorded. Cover: a mended step waits on the person, in the view and in `salon plan show`; failed again it no longer reads as mended, and the Desk is told anew with the earlier note; marked done it passes; on a plan with an owner, the owner is told of the mend once over several looks. `FailedStepNewsTests` has the owner's side: `A_failed_step_is_told_to_the_owner_once_and_asks_nothing_of_it`.
> - For the view and the node, follow `A_failed_step_of_a_landed_plan_is_not_the_persons_turn_is_named_apart_and_may_still_be_marked_done` and `A_failed_part_fails_its_step_unless_another_part_is_the_persons_turn` in `tests/Salon.Core.Tests/PlanViewTests.cs`: a mended step is among "your steps" and not "failed steps", and a mended part makes its step the person's turn.
> - For the column, follow `Tried` and the tests after it in `tests/Salon.UI.Tests/PlanColumnTests.cs`.
>
> Page: add a mended step to the scene `plan-waits-on-you`, beside the failed one, with an earlier note so that the fold shows. Look at it at 390 pixels and at full width: the plan's column, the mended step's column, and the sign, count and group of what waits on the person.
>
> Documents: SAL-CN-7 ("Human steps and landing"; its paragraphs on `stepMended` and on how the page draws a failed step now say less than is true), SAL-CN-8 (the line on `salon plan fail`), and `docs/salon/manual/page.md` ("A step of yours can fail" and the item after it).
>
> Done when a mended step is the person's to try everywhere it is shown, says what mended it, keeps every note readable, and a new failure starts the round again.
>
> The step's line, as the user approved it: **A mended step is yours again.** A step whose standing failure has the `stepMended` event of `SAL-PL-90e` is `YourTurn` again, so `WaitRule` counts it as waiting on the person. `salon plan show` and the page say that the step is mended, with the task and the commit, and keep every earlier note readable. In the column the step's view says so below the toolbar, where the standing note of `SAL-PL-90c` stands, never folded ("The right-hand column" of `docs/salon/styles/layout.md`). The mended step shows the sign, count and group of what waits on the person ("The page" of `layout.md`). Complete step passes the step. Fail step records a new failure, which gives the Desk a new turn. A plan's owner, where there is one, is told of the mend once. A mended step is no longer drawn as failed, and a landed plan names the mended step among "your steps" again. The step updates SAL-CN-7, SAL-CN-8 and `page.md`. Tests catch: a mended step not counted as waiting on the person; a step failed again that still reads as mended; and the Desk not told of the earlier notes.
>
> This is step SAL-PL-90f of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-90f` is built and ticked: once a mend is merged, the failed step is the person's to try again. The last build passes, and so did the tests I selected, including the four new ones in `StepRetryTests`. I edited one code comment after the last test run and only rebuilt.  **What happens now** - The step counts as waiting on you and is no longer drawn as failed. A landed plan lists it among your steps. - `salon plan show` and the page say it is mended, with the task and commit, and keep every note. Nothing says your build already has the fix. - Complete step passes it. Fail step records a new failure, and the Desk is told again, with the earlier notes. - A plan's owner is told of the mend once and asked for nothing.  I updated SAL-CN-7, SAL-CN-8 and `page.md` as asked. I also updated one paragraph each in `commands.md` and `server.md`, because the old text no longer told the whole story.  **Changed files the plan does not list** - `WorldColumn.razor` gives the page the mending task's address. - `salon.css` styles the new "Mended, try again" heading. - `MockWorld.cs` makes the mock scene treat a mended step as yours. - `commands.md` and `server.md` are the two manual paragraphs above. - `PlanViewTests.cs` and `PlanColumnTests.cs` hold the view and column tests.  `WorldView.cs` is in the list but needed no change. `OwnerNews.cs` only had a comment updated.  **Not verified or left undone** - I have not tried this on a real server with a real merged mend. The process, slow and live test tiers were not run. - `salon plan show` names the mending task by its id, not its address. - Drop step is left to `SAL-PL-90g`. - I left alone the two small gaps from `SAL-TK-976` noted in board post 233. | 245288 | fd6f9455 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Show drops a mended step that was split after it failed   By reading, not run. In src/Salon.Cli/PlanCheck.cs `Show`, on a landed plan `left` comes from `HumanSteps.Unticked`, which leaves out a step that has parts, while `HumanSteps.Standing` does not. If a human step failed as a whole, was later rewritten into parts, and its failure was then mended, its letter is in `mended` but not in `left`, `failing` or `past`, so neither its notes nor the mend is printed. The page still shows them. I did not find how an approved human step would come to be split after it failed, so this may not be reachable. Leaving out of `past` only the letters that were printed in `left` or `failing` would close it. - follow-up: owner.md does not say that a mend is told   src/Salon.Core/Texts/owner.md, line 51, tells the owner it hears once of a failed step and that nothing is asked of it. It now hears once of the mend too. The news itself says that nothing is asked, so the owner is not misled; one sentence there would make the standing text whole. The task did not ask for it. - unverified: No real server has shown a merged mend   The tests use the simulated repository and the page was seen only on the made-up scene. To check it: in a repository with a running `salon` server, fail a human step, approve the Desk's proposal that mends it and merge its task. Expect the step to wait on you, its column to say "Mended, try again" with the task's address and the commit, and `salon plan show` to list it once with every note. Then use Fail step again: expect it drawn as failed, with no mend shown and a new Desk turn that quotes the earlier note. | 259982 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,558 tests passed

## Tool calls

- implement attempt 1: `search_files` 20, `read_file` 40, `build` 4, `test` 5, `report` 2, `look` 7, `plan_step` 1
- review attempt 1: `read_file` 20, `build` 1, `search_files` 14, `look` 2, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Show drops a mended step that was split after it failed   By reading, not run. In src/Salon.Cli/PlanCheck.cs `Show`, on a landed plan `left` comes from `HumanSteps.Unticked`, which leaves out a step that has parts, while `HumanSteps.Standing` does not. If a human step failed as a whole, was later rewritten into parts, and its failure was then mended, its letter is in `mended` but not in `left`, `failing` or `past`, so neither its notes nor the mend is printed. The page still shows them. I did not find how an approved human step would come to be split after it failed, so this may not be reachable. Leaving out of `past` only the letters that were printed in `left` or `failing` would close it. - follow-up: owner.md does not say that a mend is told   src/Salon.Core/Texts/owner.md, line 51, tells the owner it hears once of a failed step and that nothing is asked of it. It now hears once of the mend too. The news itself says that nothing is asked, so the owner is not misled; one sentence there would make the standing text whole. The task did not ask for it. - unverified: No real server has shown a merged mend   The tests use the simulated repository and the page was seen only on the made-up scene. To check it: in a repository with a running `salon` server, fail a human step, approve the Desk's proposal that mends it and merge its task. Expect the step to wait on you, its column to say "Mended, try again" with the task's address and the commit, and `salon plan show` to list it once with every note. Then use Fail step again: expect it drawn as failed, with no mend shown and a new Desk turn that quotes the earlier note."

Said by agents, in their own words:

- implement attempt 1:
  > `look` on a mock scene pictured the first path of a call before the world had filled: the "waiting on you" count read 3 there and 5 on the second path, which looked like a bug in my change. Cost about four extra looks to rule out. A look that waits for the mock world to settle would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/StepRetryTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
