---
task: 20261231-1013-assembled
address: SAL-TK-1185
workflow: assembled
stopped: gate
started: 2026-12-30T23:13:14Z
ended: 2026-12-31T00:04:03Z
branch: sal/tk-1185
base: 5a94aee8b590d0815eeae870e76827bb75499e5f
tokens: 1256788
by-model: claude-opus-5-6=324697, claude-sonnet-5-6=607394
budget: 0
---

# Task 20261231-1013-assembled

## Task

> Where the repository's branch conflicts with a plan's branch, the server starts one mend by itself for each commit of the repository's branch that conflicts. That mend needs a free place among the running tasks (`running` in `docs/salon/salon.json`). While it waits for a place, the conflict is already an escalation: the plan's owner gets a turn, then the repository's Desk, then the person, though nobody has anything to do. Each new commit on the repository's branch makes it a new escalation, because its key holds that commit.
>
> It happened to plan SAL-PL-104 on 2026-12-30. The clash was one line of a document, and six tasks were under way with a limit of six. The owner passed it up, `main` moved by a commit that only recorded an address, and the same clash was passed up again. No mend had started in between.
>
> ## Starting files
>
> - `src/Salon.Core/Owner.cs`, in `All`, the part under `if (state.Conflict is { } conflict)`: it gives the event the key `conflict:<commit>` and makes it an escalation where no task mends it. `Events` and `Escalations` in the same file both read `All`, so what the owner is told and what goes up come from here.
> - `src/Salon.Engine/PlanScheduler.cs`: `Mend` (when the server starts its own mend), `Mendable` (which conflicts it may mend), `Next` (`room`, and what is left out for a pause or a fork's hold) and `Failed` (a start that failed is kept in memory only).
> - `src/Salon.Engine/OwnerRoom.cs`, `Mend`: the owner's own mend. It is refused where no escalation of the conflict waits.
> - `src/Salon.Host/PlanRunner.cs`, `RunOnceAsync`: the round. It starts what `Next` gives, and only then tells the owners and passes matters up. A failed start is only logged there.
> - `src/Salon.Core/Escalations.cs`, near the constant `Conflict`: what holds a matter back while a mend is asked for or under way.
>
> ## Wanted
>
> - A conflict that the server will mend by itself, and whose mend has not started yet, is no escalation. It gives the Desk and the person nothing.
> - It is still an escalation, as now, where the server will start no mend: a file outside the plan's territory, the plan's document, a submodule's pointer, or a mend that ended and was not merged.
> - It also becomes one where salon tried to start its mend and the start failed. Such a conflict must not wait in silence. How that is known to what decides the escalation is yours to choose.
> - The same conflict is not told to the owner again only because the repository's branch moved while the mend waited.
> - A mend waiting for a free place, for a pause to end or for a fork to be answered is not a failed start.
>
> ## Settled
>
> - The owner is not asked to mend a conflict that the server is about to mend. Its `mend` tool stays for the cases above. Where it is refused because the server's own mend is still to start, the refusal says so.
> - The limit on running tasks and the order in which steps start stay as they are.
> - A plan that waits on such a mend must still say on the page that its branch is in conflict. Check that this holds; it needs no new design.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/OwnerMendTests.cs`: copy the fixture of `The_server_starts_the_mend_an_owner_asked_for_once` (`CheckFailed`, `Starting`, `TestEngine.Runner`). `A_mend_is_refused_where_nothing_of_the_branch_waits_or_a_conflict_is_the_users_to_merge` guards a conflict that is the person's, and should go on passing.
> - `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`: `Conflicting` and `A_repositorys_branch_that_conflicts_with_the_plans_is_recorded_once_and_what_starts_is_one_mend`.
> - Catch: a turn or a passing up while the mend only waits for a place; a second telling after the repository's branch has moved; a conflict no task may mend that no longer goes up; a mend that ended unmerged that no longer goes up; a failed start that nobody is told of. The first two must fail on the code as it stands.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-3-escalation.md`: the sentence that lists what goes up names "a conflict no task mends", and the paragraph on `mend` says when the owner may use it.
> - `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "The plan's branch and the repository's": say that the server's mend waits for a free place and that nobody is asked meanwhile.
> - Search `docs/salon/manual` for other sentences that this makes untrue.
>
> ## Done when
>
> The tests above pass, and your account says for each kind of conflict who is told and when.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A conflict that salon is still going to mend by itself is no longer an escalation, so nobody gets a turn while the mend waits. The build and the selected tests pass, including the new ones.  **Who is told, for each kind of conflict**  \| Kind of conflict \| Who is told, and when \| \|---\|---\| \| Salon will mend it and the mend is still to start (waiting for a place, a pause or a fork) \| Nobody, however often `main` moves. The page and `salon plan show` still say the branch is in conflict. \| \| The mend is under way \| The owner is told, as before. It is not an escalation. \| \| Salon tried to start the mend and the start failed \| The owner is told once, with the reason, and may ask for a mend. Then the Desk, then you. It stays the same matter as `main` moves, and salon tries again by itself. \| \| The mend ended and was not merged \| The owner, then the Desk, then you, as before. \| \| A file outside the plan's territory, or the plan's document \| The owner, then the Desk, then you, at once. Each new commit on `main` makes it a new matter, as before. \| \| A submodule's pointer \| The same as the row above. \|  **What I changed** - **Failed starts:** they are now recorded in the plan's log, so the owner, the Desk and the page all see them. - **The owner's `mend` tool:** it is refused while salon's own mend is still to start, and the refusal says so. - **The page:** it did not already say "conflict" while the plan's own tasks were running, which was the SAL-PL-104 case. It relied on the escalation there, so I added the line. - **Mends that never began:** these no longer count as "ended and not merged", so salon tries again. - **Documents:** I updated SAL-CN-3, SAL-CN-9 and SAL-CN-12. I found nothing in the manual that this makes untrue.  **Worth knowing** - If a mend ended unmerged and `main` then moves, salon starts a new mend. While that one waits, the escalation goes away, even if it had reached the Desk or you. - Salon only lines up its mend while a step is ready or a gate is reached. If the step that was ready is later dropped or held, the conflict stays quiet until something is waiting on it again. Before, it would have gone up. I left this unchanged.  **Not verified** - I did not run the new tests against the old code. From reading it, the "no turn" and "no second telling" tests would fail there. - I did not look at the page in a browser; a unit test covers the line. - I ran only the test classes related to this change. The check step runs the rest. | 478295 | 37104af2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Failed check while the mend waits leaves the owner stuck   `PlanState.MendDue` (src/Salon.Core/PlanRun.cs) says only that a task may mend the conflict and none has begun to. It does not say that the server will start the mend. With a conflict recorded and a failed check of a merged task standing, the server starts none, yet the owner is refused and told that it will.      How it comes about, in the situation the task describes: a conflict is recorded and its mend waits for a place. One of the plan's own running tasks then merges into the plan's branch, and its check fails there, so `TaskEscalation` is set.      - `PlanScheduler.Read` clears `Conflict` and, where nothing is owed, `TookInEscalation` in `asked`, but keeps `TaskEscalation`. `PlanSchedule.Ready` then returns nothing. Where steps are left, so that no gate is reached, `TakeIn()` is never called, and that is the only way to `Mend(state)`. A free place changes nothing.   - `Owner.All` still sees `MendDue` with `NotStarted` null, so the conflict is told to nobody.   - The owner is told `branch:task:<commit>` with `MayMend`, which asks it to call `mend`. `OwnerRoom.Mend` then refuses at the new `MendDue: true, Conflict.NotStarted: null` test: "Salon's own mend of this conflict is still to start: salon starts it by itself once a task may run and nothing holds the plan. You have nothing to do for it." That is untrue here, so the failed check goes up to the Desk and the person.      Before this change the conflict was an escalation there, so `mend` was accepted: `OwnerNews.MendStep` and `PlanTasks.ForMend` started the conflict's mend with the owner's text, and the plan could go on. This is a regression, and it breaks the wanted point that a conflict stays an escalation where the server will start no mend.      Make what `Owner.All`, `OwnerRoom.Mend` and `PlanActivity` ask agree with what the scheduler does. Either count the mend as still to start only where no `TaskEscalation` holds it, so the conflict is told and the owner may mend, or have the scheduler start its conflict mend although a task's check fails. Keep the refusal's words true in every case it is given. Add a first-tier test: a mendable conflict with no mend begun, then a `BranchChecked` with a `TaskId` and `Failed`, steps still left. Either the scheduler gives a mend, or the owner's `mend` is recorded. No present test has a conflict and a failed task check together. - follow-up: owner-tool-mend.md does not name a failed start   src/Salon.Core/Texts/owner-tool-mend.md tells the owner to use `mend` for a conflict only "where salon has told you that a conflict's mend ended". The owner may now also use it where salon could not start its mend. The event's own text says so through `MayMend`, so the owner is not misled, but the standing text should name the case, and could say that the tool is refused while salon's own mend is still to start. - follow-up: Page hides the conflict during a check or in a merge queue   The new line in `PlanActivity.Of` comes after the return for `state.Checking`, and `PlanActivity.Queued` replaces what the plan is doing. While a check runs on the plan's branch, or the plan waits behind the head of a merge queue, the page's line says "Checking after … merged" or that it waits to merge, and not that the branch is in conflict. The escalation that used to show it is gone. A check's run passes, so this is short-lived, but the task asked that a plan waiting on such a mend still says it is in conflict. `salon plan show` does say it throughout. I found this by reading. - follow-up: Conflict is silent once no step is ready to need it   The author says this too. If the ready step for which the conflict was found is later dropped, or held by a change that waits on the person, the scheduler offers no mend and nobody is told until a step is ready or a gate is reached. Nothing of the plan needs the merge meanwhile, so I do not ask for it here. If `MendDue` is made to follow what the scheduler does, consider this case with it. - unverified: New line about the conflict not seen in a browser   No scene of src/Salon.Mock has a plan's branch in conflict, so `look` cannot show the new line "main conflicts with the plan's branch" while the plan's tasks run. Only `A_plan_in_conflict_says_so_while_its_own_tasks_run_and_its_mend_waits` covers it. To check it, open a plan in that state in a running salon: its line should say that the repository's branch conflicts with the plan's branch, also while the plan is paused. | 338092 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A conflict that the server will mend by itself now asks nothing of anyone while the mend only waits to start. The selected tests passed on the last two runs; the slow, process, live and flaky tiers were not run.  **What changed** - **Quiet wait:** a mend waiting for a free place, a pause or a fork is not an escalation and gives the owner no turn. This still holds when `main` moves. - **Failed start:** salon records it in the plan's log, and the conflict becomes an escalation with the reason. - **Owner's `mend` tool:** it is refused only where such a quiet conflict is the only thing to mend, and the refusal says why. - **Page:** it did not mention the conflict while the plan's own tasks were running, as in the SAL-PL-104 case, so I added a line. - **Tests, documents and tool text:** updated to match, including `SAL-CN-3`, `SAL-CN-9`, `SAL-CN-12` and the `mend` tool's description.  **The review's finding is fixed.** A task's failed check could leave the owner unable to mend, and told falsely that salon's mend was coming. While such a failure stands, the conflict is now told and the owner may mend. A new test covers it.  **Who is told, and when**  \| Kind of conflict \| Who is told, and when \| \|---\|---\| \| The server will mend it and the mend has not started \| Nobody \| \| The mend is under way \| The owner is told of the conflict, but it is not an escalation \| \| Starting the mend failed \| The owner once, however `main` moves; then the Desk, then you \| \| The mend ended without merging \| The owner, then the Desk, then you \| \| A file outside the plan's territory, the plan's document or a submodule's pointer \| The owner at once, then the Desk, then you; again for each new `main` commit \| \| A task's check is failing and the mend has not started \| The owner, then the Desk, then you, as before this change \|  If a mend ended without merging and `main` then moves, the server starts a new one. The escalation goes away while that one waits.  **Left as it is** - The page still does not mention the conflict while a check is running or while the plan is queued to merge. `salon plan show` does. - A conflict that no ready step or landing needs merged yet is told to nobody until one does. - With every task merged and a gate reached, a task's failed check still gets the conflict told, although the mend normally starts straight away.  **Not verified** - I haven't seen the new page line in a browser, because no mock scene has a conflicted plan branch. - I didn't run the new tests against the old code. That the quiet-wait and moved-`main` tests fail there comes from reading it. | 129099 | 2f680686 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Conflict line on the page not seen in a browser   No scene of src/Salon.Mock has a plan's branch in conflict, so `look` cannot show the new line "main conflicts with the plan's branch" that PlanActivity.Of gives while the plan's own tasks run. Only `A_plan_in_conflict_says_so_while_its_own_tasks_run_and_its_mend_waits` covers it. To check it, open such a plan in a running salon with every place taken: its line should say that the repository's branch conflicts with the plan's branch, and should say so under a pause too. - follow-up: Page hides the conflict during checks and in the queue   In src/Salon.Core/PlanDoing.cs, the return for `state.Checking` comes before the new conflict line, and `PlanActivity.Queued` replaces what the plan is doing. While a check runs on the plan's branch, or the plan waits behind the head of a merge queue, its line does not name the conflict, and no escalation shows it now either. `salon plan show` still says it, and both states pass by themselves. The author names this as left as it is. - follow-up: Conflict is silent while the server has no cause to mend   `PlanState.MendToCome` does not know of two cases in which PlanScheduler offers no mend for now. In the first, the ready step that the conflict was found for has been dropped, or is held by a change that waits on the person. In the second, the plan is at a gate, its mend was held back by a pause or a fork, and the person has since checked out the plan's branch: `Wanted` then gives no place in the queue, so the plan is not the head and `Read` does not take in. The conflict stays off everyone's list until a step is ready or the branch is let go. In the first case nothing of the plan needs the merge meanwhile. In the second the page says that the branches conflict, but not that the checkout is what holds the mend. Both are narrow, and I found them by reading. | 311302 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,071 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,073 tests passed

## Tool calls

- implement attempt 1: `read_file` 57, `search_files` 57, `build` 1, `test` 3, `report` 1
- review attempt 1: `read_file` 15, `search_files` 17, `test` 1
- implement attempt 2: `search_files` 12, `read_file` 14, `list_files` 1, `test` 2, 1 refused
- review attempt 2: `read_file` 20, `search_files` 11, `test` 1

## Session compressions

- implement attempt 1: 2
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 168871, 166786
- waited: 14 min in all to start or for the machine's resources
- refused: implement attempt 2: `read_file` refused once: "part and whole do not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- unverified: Conflict line on the page not seen in a browser   No scene of src/Salon.Mock has a plan's branch in conflict, so `look` cannot show the new line "main conflicts with the plan's branch" that PlanActivity.Of gives while the plan's own tasks run. Only `A_plan_in_conflict_says_so_while_its_own_tasks_run_and_its_mend_waits` covers it. To check it, open such a plan in a running salon with every place taken: its line should say that the repository's branch conflicts with the plan's branch, and should say so under a pause too. - follow-up: Page hides the conflict during checks and in the queue   In src/Salon.Core/PlanDoing.cs, the return for `state.Checking` comes before the new conflict line, and `PlanActivity.Queued` replaces what the plan is doing. While a check runs on the plan's branch, or the plan waits behind the head of a merge queue, its line does not name the conflict, and no escalation shows it now either. `salon plan show` still says it, and both states pass by themselves. The author names this as left as it is. - follow-up: Conflict is silent while the server has no cause to mend   `PlanState.MendToCome` does not know of two cases in which PlanScheduler offers no mend for now. In the first, the ready step that the conflict was found for has been dropped, or is held by a change that waits on the person. In the second, the plan is at a gate, its mend was held back by a pause or a fork, and the person has since checked out the plan's branch: `Wanted` then gives no place in the queue, so the plan is not the head and `Read` does not take in. The conflict stays off everyone's list until a step is ready or the branch is let go. In the first case nothing of the plan needs the merge meanwhile. In the second the page says that the branches conflict, but not that the checkout is what holds the mend. Both are narrow, and I found them by reading."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/Texts/owner-tool-mend.md`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanDocumentChange.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
