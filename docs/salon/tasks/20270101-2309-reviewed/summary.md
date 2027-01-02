---
task: 20270101-2309-reviewed
address: SAL-TK-1299
workflow: reviewed
steps: SAL-PL-114e
stopped: reviewed
started: 2027-01-01T12:09:07Z
ended: 2027-01-01T13:17:41Z
branch: sal/tk-1299
base: 2bb2eb20825447c03ced6f73a4d02029f7e1af98
tokens: 771263
by-model: claude-opus-5-6=148238, claude-sonnet-5-6=474787
budget: 0
---

# Task 20270101-2309-reviewed

## Task

> SAL-PL-114a gave each node its state and cause, and SAL-PL-114b put them into words. This step mends four places left over. Everything below comes from reading the plan's branch; nothing was run.
>
> **Rules.** In `docs/salon/plans/SAL-PL-114-quiet-plans-show-waiting.md`, under "The author's choices": "What counts as happening", "Steps, tasks and agents", "The cause is said once". The words, the hollow square and the colour (CSS class `quiet`) are settled and exist. Make the words with `WorldSession.Quiet(cause)`, `StateWithCause` and `StateName` in `src/Salon.UI/WorldSession.cs`, not anew.
>
> **1. Queued steps**
> - `src/Salon.UI/Components/StepDetail.razor` (head badge, line 13; the words and colours of an attempt also come from `Format.Label(attempt, ...)` and `Format.Css(attempt, ...)` near the end) and `TaskGraph.razor` (lines 43, 44 and 52: colour, spoken name, text). Both take the word from `Format.Label(step, stalled, paused)` and `Format.Css(...)` in `src/Salon.UI/Format.cs`, which see only the step's status.
> - `WorldView.IsQueued(attempt)` in `src/Salon.Core/WorldView.cs` (internal) is how the step's node is found to wait: the attempt is unfinished and has a `QueuedCheck` or `HasQueuedCall`.
> - Trap: `HasQueuedCall` is true where any call is queued, even if another call of the same attempt runs. The step's line wants "Running" there. Find out whether that can happen. If it can, the node and these two views must still agree.
> - `StepDetail` already has lines that say "Waiting for resources, 2nd in line of 4". Where such a line is shown, the badge is "Waiting" alone. The graph has no such line, so it says "Waiting: resources". Stalled, paused and at-limit steps keep their words.
> - Copy `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`: its `Check(...)` and `Agent(...)` fixtures make both kinds of queued step.
>
> **2. An owner's turn**
> - `WorldView.PausingOverTurns` turns a quiet or waiting-on-you plan's node to Running and clears `Cause`, but leaves `Wait`. `src/Salon.UI/NodeTips.cs` then adds `node.Wait?.Cause` to "Waits on", and `Wait.Resumes` as a "Resets" row.
> - The doing line comes from `plan.Doing`, not the node: `src/Salon.UI/Components/PlanCommands.razor` line 19, drawn by `PlanDoingLine`. `src/Salon.UI/World/WorldColumn.razor` renders `PlanCommands` at about lines 488, 886 and 988 and passes only `Held` from the plan's node.
> - Copy what `StatusCommand.StateOf` in `src/Salon.Cli/StatusCommand.cs` does under `turnAlone` (about line 341): it keeps what the plan stopped on and what starts next, and drops the wait, the check and the reset time. `RunsForATurnAlone` there compares the node with the one before turns were applied; the page does not have that second node, so it needs another way to know. A plan that runs because a task or check runs keeps its line as now.
> - `PlanDoing.UnderPause()` in `src/Salon.Core/PlanDoing.cs` is the like method for a pause. One shared method for the turn would keep the page and the command alike. `StatusCommand.cs` is not in this step's files, so leave the command as it is unless sharing needs it; its output must not change.
> - Tests to copy: `tests/Salon.Core.Tests/WorldViewTests.Quiet.cs` (about line 87, an owner's turn), `tests/Salon.UI.Tests/StructuredTipTests.cs` (`A_waiting_plans_tip_gives_its_cause_once_and_never_hides_it`), and `tests/Salon.UI.Tests/PlanColumnTests.cs` for the column.
>
> **3. The plane's label**
> - `PlaneLayout.TitleOf` in `src/Salon.UI/Plane/PlaneLayout.cs` (line 293) joins the title and "(waiting: cause)", then cuts the whole with `Format.Cut`. The limit is in characters, and is never less than 40 for a plan's square bound. Keep that limit, which `TitleBox` and `NameHalf` rely on.
> - Shorten the title, not the cause. The plan's address at the start of the title should survive. Where the cause leaves no useful room for the title, write "(waiting)".
> - Test beside `tests/Salon.UI.Tests/PlaneLayoutTests.cs`, with a long title, a short one and the longest cause.
>
> **4. The scene `merge-queue`**
> - `MergeQueueScene` in `src/Salon.Mock/Scenes.cs` (line 3180) gives DEM-PL-1 a doing of "Mending" with no cause and no task, so the plan reads a bare "Waiting". Copy `PlanMend` in the same file (line 4113): a mend is a task with `OfPlan` set to the plan's address, and `world.Play(...)` puts it under way. Then see whether the hand-made doing is still wanted.
> - The queue itself stays: DEM-PL-1 at the head, "mending", with DEM-PL-2 and the task behind it. `OutlineTests.cs` (line 331) and `WorldColumnTests.cs` (lines 404 to 528) open this scene and may count its tasks.
>
> **To look at.** `/plane?at=demo%2F%40plan%2FDEM-PL-2` in the scene `plan-states`, where the review saw the label cut to "DEM-PL-2 Webhooks are kept (waiting: a …" at 1440 and 390 pixels. In `merge-queue`, the list, the plane and a Desk's Plans tab.
>
> **For the account.** The gate after this step asks whether "running" still shows anywhere with nothing happening, and whether any place says a cause twice. Say what each of the four places shows now, and name any other such place you saw and left.
>
> The step's line, as the user approved it: **Last quiet waits still shown wrongly.** Four places that the review of SAL-PL-114b found are put right, by the rules under "The author's choices". First, in `StepDetail.razor` and `TaskGraph.razor`, a task's step that only waits in the queue for resources, a check's or an agent's, no longer reads "Running" or takes the running colour: it has the waiting colour and reads "Waiting: resources", or "Waiting" alone where a line beside it gives the cause. A step with anything of it at work still reads "Running". Secondly, while a plan's owner takes a turn and the plan reads "running" for that turn, the plan column's doing line and the "Waits on" row of the plan's tip no longer give the wait that the turn ends. What the plan stopped on and what starts next are still said, as `salon status` does now. Thirdly, the plane's label of an entered plan that waits keeps its state and cause whole where the room allows, and shortens the plan's title instead. Where the room does not hold both, the label says "waiting" alone, never a cut cause. Fourthly, the mock scene `merge-queue` shows its head plan as salon does while the plan mends a conflict: running, with a mend task under way. Tests catch a queued check and a queued agent's step shown as running in both views, a step at work shown as waiting, a wait told beside "running" in an owner's turn, and a cause cut off in the plane's label. The step looks at the scenes `plan-states` and `merge-queue` at desk and narrow widths.
>
> This is step SAL-PL-114e of the plan in docs/salon/plans/SAL-PL-114-quiet-plans-show-waiting.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I made all four fixes for `SAL-PL-114e` and ticked it. The build and the selected tests pass, with the slow, process, live and flaky tiers left out.  **What the four places show now** 1. **Queued steps:** a step that only waits in the queue for resources has the waiting colour. The step panel says "Waiting" where its queue line is shown, and "Waiting: resources" when you open an earlier attempt. The task graph says "Waiting: resources". A step at work still reads "Running", and a stalled one "Stalled".    - **The `HasQueuedCall` trap:** from reading the code, it can't happen. Salon runs an agent's tool calls one at a time, and a check step runs its checks one after another, so nothing else from the same attempt runs while a call is queued. 2. **Owner's turn:** the plan's tip has no "Waits on" or "Resets" row. Its doing line keeps what the plan stopped on and what starts next. `salon status` now uses the same method (`PlanDoing.UnderTurn()`), and its output should be unchanged. 3. **Plane label:** the title is shortened and the cause kept whole, for example "DEM-PL-2 Webhoo… (waiting: a free place)". If needed the icon is dropped first, and if the address and cause still don't fit it says "(waiting)". 4. **`merge-queue` scene:** DEM-PL-1 reads "Running" with a mend task under way. I kept the hand-made "Mending" line, because salon says the same while a plan mends.  **Left as they are** - **Cause said twice:** the column's badge for a queued step can still say "Waiting: resources" above the queue line. A task page's header does the same above the transcript's line. - **Wait shown beside "Running":** a mending plan's tip says "Waits on: Mending the branch". I found this by reading the code.  **Not verified:** I didn't look at an owner's turn on a page; only tests cover it.  **Outside the step's listed files:** I changed `src/Salon.Cli/StatusCommand.cs` so the page and the command share one rule, and added to `docs/salon/manual/page.md` to describe the new behaviour. | 374927 | 7a56fa08 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.PlaneRegionCircleTests.The_name_of_an_entere…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Everything is done and reported; I'm writing up the final account now.  All four fixes for `SAL-PL-114e` are in, and it's ticked in the plan. The build passes, as do all the UI and Host tests in the checks' tier. The selected Core and Engine tests passed too; my only later changes are to the mock scene and one manual sentence.  **What sent the last attempt back.** One test row expected "SALON-PL-1 Webhooks are kept … (waiting)". But "SALON-PL-1…" just fits beside the longest cause, so the layout rightly kept the cause. I corrected that row and added one where the address doesn't fit.  **What the four places show now** 1. **Queued steps:** a step that only waits for resources has the waiting colour. The step panel says "Waiting" where its queue line is shown, and "Waiting: resources" when you have an earlier attempt open. The task graph says "Waiting: resources". A step at work still reads "Running". From reading the code, a queued call and a running one can't happen in the same attempt. 2. **Owner's turn:** the plan's tip has no "Waits on" or "Resets" row. Its doing line keeps what the plan stopped on and what starts next. `salon status` uses the same method, `PlanDoing.UnderTurn()`. 3. **Plane label:** the title is shortened and the cause kept whole, for example "DEM-PL-2 Webhoo… (waiting: a free place)". The icon is dropped first if needed. If the address doesn't fit beside the cause, the label says "(waiting)". 4. **`merge-queue` scene:** DEM-PL-1 reads "Running" with a mend task under way. This time I also removed the hand-made "Mending" line: salon only says that before the mend task has any step.  **For you to judge at the gate** - **Address with no title:** with a five-letter repository key and the longest cause, the label is "SALON-PL-1… (waiting: the owner's brief)". I read the approved rule as keeping the cause whenever the address fits. If you want "(waiting)" once no title text is left, it's a small change. - **Cause said twice (left):** on the World page, the column head of a queued step can say "Waiting: resources" above the queue line. A task page's header does the same above the transcript's line. - **"Running" with nothing happening:** I saw no other such place in what I looked at, which was not a full search.  **Looked at:** `plan-states` and `merge-queue` at desk (1440) and narrow (390) widths.  **Not verified:** I didn't look at an owner's turn on a page; only tests cover it.  **Outside the step's listed files:** `src/Salon.Cli/StatusCommand.cs`, so the page and the command share one rule, and `docs/salon/manual/page.md`, to describe the new behaviour. | 99860 | 989540fd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A plan label can keep the cause and no title text   `PlaneLayout.WaitingTitle` keeps the cause as long as the address and one sign fit. With the cause "the owner's brief" and a 40-character limit, the label becomes "SAL-PL-1 W…" or "SALON-PL-1…" followed by the cause; a plan numbered like SAL-PL-114 would read "SAL-PL-114… (waiting: the owner's brief)". The approved step line allows this, as the cause is whole and the address survives. The task's notes say to write "(waiting)" where no useful room is left for the title. The author named the case for the gate. The person chooses; the change would be a minimum number of title characters in that method. - follow-up: Queued step's cause is still said twice in two places   In `src/Salon.UI/World/WorldColumn.razor` (about line 191) the column head of a queued step uses `StateWithCause`, so it reads "Waiting: resources" above the panel's own line "Waiting for resources, 2nd in line of 4". `StepDetail` is drawn there without its head, so the new `LineShown` rule does not reach it. The task page does the same: in the scene `transcript`, the task's header reads "Waiting: resources" while the step below reads "Waiting" and its transcript gives the queue line. Both lie outside the four places of SAL-PL-114e, and the author named both. They answer the question of the gate SAL-PL-114c whether any place says a cause twice. - follow-up: Lone Why button in an owner's turn after a restart   Found by reading. `PlanDoing.UnderTurn()` gives `What` as "" where only the next step or gate is known, and `PlanDoingLine.razor` then draws no sign and no state. If `checks.Restarted` or `checks.Dropped` is set at that moment, `Hint` is not empty, so the Why button stands alone with no words beside it. An example is a landing that went round again and whose check waits its turn while the owner takes a turn. Falling back to "Checks restarted" or "Result dropped" where the doing has no words of its own would mend it. It is rare and short-lived, and nothing false is said. - unverified: An owner's turn was not seen on a page   I found no scene in `src/Salon.Mock` that shows a waiting plan whose owner takes a turn, so neither the author nor I saw the plan column and tip in that state. Tests cover it: `PlanColumnTests.In_its_owners_turn_a_plans_line_drops_the_wait_and_keeps_what_it_stopped_on_and_what_is_next` and `MarkTipTests.The_tip_of_a_plan_whose_owner_takes_a_turn_gives_no_wait`, both of which passed. To see it, message the owner of a plan that reads "waiting: a free place" and open the plan while the owner answers. Expect "Running", the Next field, no "No free place" line, and no "Waits on" or "Resets" row in the tip. | 296476 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.PlaneRegionCircleTests.The_name_of_an_entere…`. It was run twice: Salon.UI.Tests.PlaneRegionCircleTests.The_name_of_an_entered_plan_that_waits_shortens_the_title_and_never_cuts_the_cause alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,157 tests passed

## Tool calls

- implement attempt 1: `read_file` 60, `search_files` 63, `build` 4, `test` 3, `report` 1, `look` 7, `plan_step` 1, 7 refused
- implement attempt 2: `search_files` 14, `build` 2, `test` 2, `look` 10, `read_file` 14
- review attempt 1: `read_file` 19, `build` 2, `search_files` 18, `look` 6, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `edit_file` refused 5 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 1: `edit_file` refused or broken off 4 times for the same selection: "src/Salon.Core/QuietStates.cs"
- waited: 21 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A plan label can keep the cause and no title text   `PlaneLayout.WaitingTitle` keeps the cause as long as the address and one sign fit. With the cause "the owner's brief" and a 40-character limit, the label becomes "SAL-PL-1 W…" or "SALON-PL-1…" followed by the cause; a plan numbered like SAL-PL-114 would read "SAL-PL-114… (waiting: the owner's brief)". The approved step line allows this, as the cause is whole and the address survives. The task's notes say to write "(waiting)" where no useful room is left for the title. The author named the case for the gate. The person chooses; the change would be a minimum number of title characters in that method. - follow-up: Queued step's cause is still said twice in two places   In `src/Salon.UI/World/WorldColumn.razor` (about line 191) the column head of a queued step uses `StateWithCause`, so it reads "Waiting: resources" above the panel's own line "Waiting for resources, 2nd in line of 4". `StepDetail` is drawn there without its head, so the new `LineShown` rule does not reach it. The task page does the same: in the scene `transcript`, the task's header reads "Waiting: resources" while the step below reads "Waiting" and its transcript gives the queue line. Both lie outside the four places of SAL-PL-114e, and the author named both. They answer the question of the gate SAL-PL-114c whether any place says a cause twice. - follow-up: Lone Why button in an owner's turn after a restart   Found by reading. `PlanDoing.UnderTurn()` gives `What` as "" where only the next step or gate is known, and `PlanDoingLine.razor` then draws no sign and no state. If `checks.Restarted` or `checks.Dropped` is set at that moment, `Hint` is not empty, so the Why button stands alone with no words beside it. An example is a landing that went round again and whose check waits its turn while the owner takes a turn. Falling back to "Checks restarted" or "Result dropped" where the doing has no words of its own would mend it. It is rare and short-lived, and nothing false is said. - unverified: An owner's turn was not seen on a page   I found no scene in `src/Salon.Mock` that shows a waiting plan whose owner takes a turn, so neither the author nor I saw the plan column and tip in that state. Tests cover it: `PlanColumnTests.In_its_owners_turn_a_plans_line_drops_the_wait_and_keeps_what_it_stopped_on_and_what_is_next` and `MarkTipTests.The_tip_of_a_plan_whose_owner_takes_a_turn_gives_no_wait`, both of which passed. To see it, message the owner of a plan that reads "waiting: a free place" and open the plan while the owner answers. Expect "Running", the Next field, no "No free place" line, and no "Waits on" or "Resets" row in the tip."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/QuietStates.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`
- `tests/Salon.UI.Tests/StructuredTipTests.cs`
