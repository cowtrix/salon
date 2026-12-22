---
task: 20261222-1845-plan
address: SAL-TK-662
workflow: plan
stopped: gate
started: 2026-12-22T07:45:19Z
ended: 2026-12-22T08:05:38Z
branch: sal/tk-662
base: 918e9a6486c13a17669ced3a4f5d3263b40e1ccb
tokens: 543468
by-model: claude-opus-5-5=99209, claude-sonnet-5-5=345050
budget: 0
---

# Task 20261222-1845-plan

## Task

> Write a plan that lets the person decline, or otherwise set aside, a plan that has not been approved.
>
> ## The problem
> Salon can decline only an approved plan. `PlanDeclines.Decline` (`src/Salon.Engine/PlanDeclines.cs`, around line 69) refuses with "only an approved plan is declined". The page reaches it through `src/Salon.Host/PlanMoves.cs` and `HostApp.cs`, and the command line through `src/Salon.Cli/PlanCheck.cs`. No event and no control drops a plan that is still waiting for approval. The only way out today is to delete the plan's file by hand and commit.
>
> A real case sits in the repository now: `docs/salon/plans/SAL-PL-62-order-of-the-two-measurement-plans.md`. A task was given a plan address it did not need and filled it with a plan of one gate that builds nothing. The person wants to decline it and cannot. Use it as the example the plan is judged by, but do not change or delete it.
>
> ## What the plan is to settle
> Read the code first, then settle these with the person:
> - **What declining an unapproved plan does.** It could delete the document, keep it marked declined, move it to an archive, or record an event in the plan's log. Settle what stays for history, and whether the address may ever be reused.
> - **What it touches.** An unapproved plan can have tasks that build its steps (`builds`) or rewrite it (`rewrites`). It can also have other plans that wait on its steps with `after`. Settle what happens to each. Look at how the approved decline handles these: it ends tasks, records `Stranded` steps in other plans, and posts to the board.
> - **Checks.** Settle what the plan check (`salon plan check`, `PlanCheck.cs`) says of a wait on a declined plan, and of a plan whose file is gone.
> - **Controls.** Settle where the person declines one: the plan's page, the command bar, and the command line. Decide whether it is the same "Decline" as for an approved plan, and what the person is asked to confirm. Follow the page's existing patterns for plan actions.
> - **Approved and unapproved together.** Settle whether the two declines become one path or stay two, and what the manual says.
> - **Steps.** Cut the work into tasks that each fit one step, with tests named. Order steps that share a central file.
>
> ## Order with other plans
> SAL-PL-63 (`docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md`) changes how plan tasks start and what they rewrite. SAL-PL-58 is being built on its own branch and changes the page and command bar. Where a step of this plan shares files with either, give it an `after` wait on that plan's landing gate, written with the full address.
>
> ## Done when
> The plan names every file it changes, its territory covers them, each step fits one task, cross-plan order is written as `after` waits, and the plan check passes.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I haven't written the plan yet. It waits on one question, which I put to you as choice 73 of SAL-TK-662: what stays of an unapproved plan once you decline it.  - **Move to `docs/salon/plans/declined/`:** I recommend this one. It is the same pattern as `plans/done/`, so `PlanFiles` already reads it. The address stays taken, approval is refused, and the plan check says "comes after SAL-PL-62, which was declined" for any plan that waits on it. - **Delete the file in a commit:** git history is the only record. A plan that waits on it gets the existing "there is no plan" message. - **Keep it in `plans/` with a `Declined:` line:** every reader of plan documents would have to skip it, so it touches the most code.  I've read the code and the two plans it must order against. Here is what I found and how I mean to shape the plan.  - **How an unapproved plan is held.** It has a document and no log, so `PlanDeclines.Decline` (`src/Salon.Engine/PlanDeclines.cs`) has no state to record a decline in. It refuses it as "not approved". - **One decline.** I plan to keep a single "Decline" across the page's plan toolbar (`src/Salon.UI/Acts.cs`, `Toolbar.razor`), `PlanMoves.DeclineAsync` and `salon plan decline`. It branches on whether the plan is approved. The confirmation would state the document's move and the number of tasks that end. - **Tasks.** Tasks that build or rewrite the plan are ended the same way the approved decline ends them. - **Other plans.** An approved plan waiting on an unapproved one gets its steps recorded as `Stranded`. An unapproved one is refused at its plan check. - **Order with other plans.** Steps that share files with SAL-PL-63 (`Plans.cs`, `PlanTasks.cs`) would wait on `SAL-PL-63f`. Steps on the page and command line (`src/Salon.UI/Components/Toolbar.razor`, `src/Salon.Cli`, `src/Salon.Host`) would wait on `SAL-PL-58f`. Both are gates that exist.  Once you answer, I'll write `SAL-PL-64` and run its check. I changed no files. | 114498 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I wrote plan `SAL-PL-64` in `docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md`. I couldn't run `salon plan check`, because I have no shell. It is unchecked, and the plan check that follows this step will run it. I changed no code, and I did not touch `SAL-PL-62`.  **Decided (choice 73).** On 2026-12-22 the person took option a. Declining an unapproved plan moves its document, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch. The address stays taken, approval is refused, and no task builds or rewrites the plan. The plan check refuses a wait on it with "which was declined". The plan records this answer under "Decided".  **What the plan does (my choices).** - **One Decline.** The page's Decline, `PlanMoves.DeclineAsync` and `salon plan decline` stay one act each. `PlanDeclines.DeclineAndEndAsync` branches on whether the plan is approved. An approved plan is declined as now and keeps its document. - **What the unapproved path does.** It does five things:   - It moves the document in one commit, reusing the commit-and-merge code of `plan finish`, which gets extracted into a shared class.   - It ends the unfinished tasks that write, rewrite or build the plan, with the same reason text as the approved decline.   - It records `Stranded` steps in approved plans that wait on it.   - It posts to the board.   - It makes no log. A second decline ends any task still left, and is refused when none is left. - **Plan check.** A new problem code, `DeclinedPlan`, refuses a step that is not ticked or dropped and waits on a declined plan. A wait on a plan whose file is gone keeps today's "there is no plan" message. - **Controls.** The plan's toolbar and the command line get the control. The command bar gets none, because it holds conversations and has no plan acts. Decline stays last and apart, is offered even where approval is refused, and asks again with the number of tasks that end and a Reason field.  **Steps.** There are seven, `a` to `g`: - `a`: read `plans/declined/` as plans. - `b`: refuse a plan there in approval, tasks, `plan finish`, `plan_note`, pause and the Specialist listings. - `c`: the move and the decline (large). - `d`: host and command line. - `e`: the page's Decline. - `f`: documents (small). - `g`: the gate.  `a` waits on `SAL-PL-63f`, because `Plans.cs` and `PlanTasks.cs` are shared. `d` waits on `SAL-PL-58f`, because the page and command line are shared. Both gates exist, so no wait still has to be added before approval. The "Open" section is empty.  **Left undone or unverified.** - I did not write a way to undo a decline; the person moves the file back and commits, as the answer says. - I asked for a concept address, `SAL-CN-17`, by mistake and wrote no concept. The plan changes `SAL-CN-7`, so `SAL-CN-17` is unused. - Step `c` should also read `TaskState.RewrittenPlans` once `SAL-PL-63` lands, so a task that rewrites several plans including this one is found. The plan note says so. - The documents the plan names, in the manual, README and `SAL-CN-7`, are updated by the steps, not by this task.  I left the plan note for the owner and described the change. | 164119 | 2c761ada |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the two refusals the plan check gave, but I couldn't run `salon plan check` to confirm. I have no shell, so the next check run is the test. `SAL-PL-64` is in `docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md`. I changed no code and did not touch `SAL-PL-62`.  **The two fixes** - **Step d's title.** It was 53 characters and is now "Host and CLI: decline unapproved plans." (39). I also shortened step f's title to 40, which is the limit. - **Choice 73's entry.** It is now a list item under "Decided": "Choice 73 of SAL-TK-662: What stays of an unapproved plan." It records option a, cowtrix, 2026-12-22, with the person's words.  **What the plan does** - **Decision.** Declining an unapproved plan moves its document, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch. - **What follows from it.** The address stays taken, approval is refused, and no task builds or rewrites it. The plan check refuses a step that waits on it with "which was declined", using a new `DeclinedPlan` problem code. - **One Decline.** The page's Decline, `PlanMoves.DeclineAsync` and `salon plan decline` stay one act each. `PlanDeclines.DeclineAndEndAsync` branches on whether the plan is approved. - **The unapproved path.** It moves the document and ends the unfinished tasks that write, rewrite or build the plan. It records `Stranded` steps in approved plans that wait on it and posts to the board. It makes no log. - **Controls.** The plan's toolbar and the command line get the control. The command bar gets none, because it holds conversations and has no plan acts. - **Steps.** There are seven, `a` to `g`, and the last is the gate. Step `a` waits on `SAL-PL-63f` and step `d` waits on `SAL-PL-58f`. Both gates exist, so no wait has to be added before approval.  **Left undone or unverified** - I wrote no undo command. The person moves the file back and commits, as the answer says. - I asked for the concept address `SAL-CN-17` by mistake and wrote no concept. The plan changes `SAL-CN-7`, so `SAL-CN-17` is unused. - Once `SAL-PL-63` lands, step `c` should also read `TaskState.RewrittenPlans`, so a task that rewrites several plans including this one is found. The plan note says so. - The steps, not this task, update the manual, the README and `SAL-CN-7`. | 32981 | 2f351d5e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Step b changes behaviour two documents describe   Step `SAL-PL-64b` makes `plan_note` (`StepTools.cs`) refuse a declined plan, and makes the Specialist listings (`SpecialistPictures.cs`, `SpecialistRoom.cs`) skip `declined/` as they skip `done/`. Two documents describe this behaviour today, and neither is in the `Territory:` line or named by any step. `docs/salon/concepts/SAL-CN-12-plan-owner.md` (about line 19) says: "The note of a finished plan, one whose document is in `plans/done/`, is refused." `docs/salon/manual/server.md` (about line 436) says Specialist plans are looked for "in the committed plans of `docs/salon/plans/` that are not in `done/`." Add both to `Territory:`. Then say in `SAL-PL-64b` that it updates them, or have `SAL-PL-64f` update them and say that `SAL-PL-64b` leaves them to it. `docs/salon/design.md:76` ("Finished plans are in `plans/done/`") lists the plans folders too, and should probably sit beside the README change. - to fix: Step d's wait on SAL-PL-58f is already held   `SAL-PL-64d` reads `{after c, SAL-PL-58f}`. It already comes after `SAL-PL-58f` through another chain. `SAL-PL-64d` comes after `SAL-PL-64c`, which comes after `SAL-PL-64b`, which comes after `SAL-PL-64a`, which comes after `SAL-PL-63f`. That gate comes after `SAL-PL-63a`, and `SAL-PL-63a` is `{after SAL-PL-58f}`. Drop `SAL-PL-58f` from `SAL-PL-64d`'s wait. The author's choices section says "the steps that change `Toolbar.razor`, ... and the CLI wait on `SAL-PL-58f`". Change that sentence too, so it says they reach the wait through `SAL-PL-63f`. | 128396 |  |
| plan | 4 | claude-sonnet-5-5 | passed: I fixed both review findings in `SAL-PL-64`, in `docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md`. I couldn't run `salon plan check` because I have no shell, so the plan is unchecked. I changed no code and did not touch `SAL-PL-62`.  **Fixes this attempt** - **Documents in `Territory:`.** The line now includes `docs/salon/manual/server.md`, `docs/salon/concepts/SAL-CN-12-plan-owner.md` and `docs/salon/design.md`. - **Who updates them.** Step `SAL-PL-64f` updates those three:   - `SAL-CN-12-plan-owner.md`: the `plan_note` refusal covers `done/` and `declined/`.   - `server.md`: Specialists skip both folders.   - `design.md`: names `plans/declined/` beside `plans/done/`. - **Step `SAL-PL-64b`.** It now says it changes no document and leaves these to `SAL-PL-64f`. - **Step `SAL-PL-64d`.** I dropped `SAL-PL-58f` from its wait, so it reads `{after c}`. I also changed "The author's choices" to say the page, host and CLI steps reach that wait through `SAL-PL-63f`.  **What the plan does** - **Decision.** Declining an unapproved plan moves its document, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch. That is option a of Choice 73, which cowtrix took on 2026-12-22. - **What follows.**   - The address stays taken.   - Approval is refused, and no task builds or rewrites the plan.   - The plan check refuses a step that waits on it with "which was declined", using a new `DeclinedPlan` problem code. - **One Decline.** The page's Decline, `PlanMoves.DeclineAsync` and `salon plan decline` stay one act each. `PlanDeclines.DeclineAndEndAsync` branches on whether the plan is approved. - **The unapproved path.**   - It ends the unfinished tasks that write, rewrite or build the plan.   - It records `Stranded` steps in approved plans that wait on it.   - It posts to the board.   - It makes no log. - **Controls.** The plan's toolbar and `salon plan decline` get the control. The command bar gets none, because it holds conversations and has no plan acts. - **Steps.** There are seven, `a` to `g`, and `g` is the gate. Step `a` waits on `SAL-PL-63f`. Both `SAL-PL-63f` and `SAL-PL-58f` exist, so no wait has to be added before approval.  **Left undone or unverified** - I wrote no undo command. The person moves the file back and commits, as the answer says. - I asked for the concept address `SAL-CN-17` by mistake and wrote no concept. The plan changes `SAL-CN-7`, so `SAL-CN-17` is unused. - Once `SAL-PL-63` lands, step `SAL-PL-64c` should also read `TaskState.RewrittenPlans`, so a task that rewrites several plans including this one is found. The plan note says so. - The steps, not this task, update the manual, the README, `design.md`, `SAL-CN-7` and `SAL-CN-12`. | 33452 | f5e2b295 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: pass | 70022 |  |

## Texts that judged

- review attempt 2: role `645E25950B6D92F7`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 18, `search_files` 12, `list_files` 2
- plan attempt 2: `list_files` 3, `read_file` 21, `search_files` 28, `request_address` 1, `plan_note` 1
- plan attempt 3: `read_file` 1, `plan_note` 1
- review attempt 1: `read_file` 7, `search_files` 13, `list_files` 1, 1 refused
- plan attempt 4: `read_file` 1, `plan_note` 1
- review attempt 2: `read_file` 2, `search_files` 2

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."

## Files reported changed

- `docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md`
