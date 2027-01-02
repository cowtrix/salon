---
task: 20270102-1224-reviewed
address: SAL-TK-1319
workflow: reviewed
steps: SAL-PL-114f
stopped: reviewed
started: 2027-01-02T01:24:49Z
ended: 2027-01-02T02:37:01Z
branch: sal/tk-1319
base: 07106283758857dad4de5cbc9b2bca01d647f0b1
tokens: 536503
by-model: claude-opus-5-6=147372, claude-sonnet-5-6=241759
budget: 0
---

# Task 20270102-1224-reviewed

## Task

> Two small faults in how the page says that something waits. All below comes from reading the plan's branch; nothing was run. Line numbers are approximate.
>
> **Rules.** In `docs/salon/plans/SAL-PL-114-quiet-plans-show-waiting.md`, under "The author's choices": "The cause is said once". The words, the colour (CSS class `quiet`) and which node is quiet are settled. Make the words with what exists: `Format.QueuedWords(causeShown)` and `Format.Label(step, stalled, held, causeShown)` in `src/Salon.UI/Format.cs`; `StateName`, `StateWithCause` and `Quiet(cause)` in `src/Salon.UI/WorldSession.cs`.
>
> ## 1. The badge above a queued step's panel
>
> Where things are:
> - `src/Salon.UI/Components/StepDetail.razor`: `LineShown` (about line 329) already makes the panel's own badge say "Waiting" alone. The line itself is `WaitText`, drawn beside a queued check, and in the transcript on a queued call (`CallLine`, `CallState`).
> - `src/Salon.UI/World/WorldColumn.razor`: about line 191 is the head badge of a task's step. An attempt's node (`NodeKind.Attempt`) does not take that branch: its badge is `HeadState(node)`, about line 195, above the same panel. It is a head of a queued step too. The panel is the `TaskDetail` with `Head="false"`, about line 550.
> - `src/Salon.UI/Components/TaskDetail.razor`: line 18 is the task page's header badge, `Format.Label(task, Node)`. `src/Salon.UI/World/TaskSubject.razor` draws that page.
> - A task's own node in the column has its badge at about line 186 and its `TaskDetail` at about line 542. The step's line does not name this head, but its first sentence, "the badge above the panel", describes it. Treat it the same way.
>
> What makes it harder than it looks:
> - The badge is drawn by a parent, and whether the line is shown is known further down. It depends on `TaskDetail`'s open tab (`_tab`), its selected step (`_selectedStep`, `_readingStep`) and `Unread` (the log not yet read, so no panel is drawn), and on `StepDetail`'s chosen attempt.
> - `StepDetail.Pick` writes the chosen attempt to `ViewMemory` and redraws only `StepDetail`. The parent's badge must change when the person picks another attempt, step or tab, and change back, so the parent has to be told. Avoid a loop of renders.
> - `LineShown` looks only at the attempt. A search in the transcript can hide the queued call's line, and then the cause must stay in the badge. Check also that the window of the newest `TranscriptWindow` entries cannot hide it. One answer to "is the line shown" should serve the panel's badge and the badges above it.
> - The task's badge may say "waiting" alone only where its cause is `WaitCause.Resources`. "waiting: a turn to merge", "waiting: a place to start" and the rest keep their cause, whatever the panel shows.
> - `WorldSession.BesideState` compares `WaitingFor` with `StateWithCause`. Keep it from adding a second badge "waiting: resources" once the first says "waiting".
> - Stalled, paused, at-limit and running steps keep their words. Lists, tips, spoken names, the plane and the workflow graph have no such line and keep the cause.
>
> Tests: copy the fixtures `Check(...)`, `Agent(...)` and `Queued()` of `tests/Salon.UI.Tests/QueuedStepDetailTests.cs`, whose two tests on the panel's badge show what to assert. For the task page, `tests/Salon.UI.Tests/PauseBodyTests.cs` renders `TaskDetail` with a node of the world. For the column, use the setup in `tests/Salon.UI.Tests/WorldColumnTests.cs`. Cover a queued check and a queued agent's call, and, by pressing in the rendered page rather than by a parameter alone, another attempt, another step and another tab chosen, then the way back.
>
> ## 2. The plan column's doing line in an owner's turn
>
> - `src/Salon.UI/Components/PlanCommands.razor`, lines 19 and 236, passes `plan.Doing?.UnderTurn()` with `checks.Restarted` and `checks.Dropped` to `PlanDoingLine`.
> - `PlanDoing.UnderTurn()` in `src/Salon.Core/PlanDoing.cs` (about line 99) gives `What` as "" where only the next step or gate, or the time the branch was up to date, is known.
> - `src/Salon.UI/Components/PlanDoingLine.razor` then draws no state (line 12), but `Hint` still holds the restart or the drop, so the "Why" button stands alone. The `else` branch (line 20) already has the two words for when `Doing` is null. Use the same words, the same precedence (a restart before a drop) and no sign for this case.
> - With neither a restart nor a drop, the line stays as it is: only what is next, with no words and no button. What is next is still drawn below the words.
>
> The mend belongs in `PlanDoingLine.razor`. `UnderTurn()` also feeds `salon status`, whose output must not change.
>
> Tests: in `tests/Salon.UI.Tests/PlanColumnTests.cs`, join `In_its_owners_turn_a_plans_line_drops_the_wait_and_keeps_what_it_stopped_on_and_what_is_next` (how a turn is put on a plan) with `With_nothing_under_way_a_restart_and_a_dropped_result_are_told_apart` (the `PlanChecksView` with a restart or a drop). Both must still pass.
>
> ## Look
>
> Look at the mock scene `transcript`, where the review saw the task page's header and the step below both give the cause, at desk and narrow widths. Say in the account which heads now read "waiting" alone and when each keeps "waiting: resources": the person judges the landing from that account.
>
> The step's line, as the user approved it: **Queued step says its cause once.** Two places that the review of SAL-PL-114e found are put right. First, where a step's panel is open and its own line says that the step waits in the queue for resources, as "Waiting for resources, 2nd in line of 4", the badge above the panel says "waiting" alone. This holds for the head of a queued step in the right-hand column (`WorldColumn.razor`) and for the header of the task page (`TaskDetail.razor`). Where that line is not shown, as with another step or another attempt chosen, the badge keeps "waiting: resources". Secondly, in the plan column's doing line (`PlanDoingLine.razor`), while the plan's owner takes a turn and nothing but what is next is known, a restarted check or a dropped result is said in words, "Checks restarted" or "Result dropped", and the "Why" button never stands without words beside it. Tests catch the cause said twice in both places, the cause missing where the line is not shown, and a "Why" button with no words beside it.
>
> This is step SAL-PL-114f of the plan in docs/salon/plans/SAL-PL-114-quiet-plans-show-waiting.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both faults are fixed and `SAL-PL-114f` is ticked. A queued step's cause is now said once, and the "Why" button in the plan column has words beside it.  **Which heads now read "Waiting" alone** - The task page's header. - The right-hand column's head for a task. - The column's head for a queued check or agent step. - The column's head for a queued attempt.  They do so only while a step panel below them shows the "Waiting for resources" line.  **When each keeps "Waiting: resources"** - Another tab is open, such as Brief. - Another step or an earlier attempt is chosen. - A transcript search hides the queued call. - The queued call falls outside the newest 500 transcript entries the page draws. This is unlikely, but possible. - The step's log has not been read yet, so there is no panel.  The badge changes back when the line comes back. Lists, tips, spoken names, the plane and the workflow graph always keep the cause. Tasks waiting for something else, such as a turn to merge, keep their cause everywhere.  **Plan column:** in an owner's turn, with only what is next known, the line now says "Checks restarted" or "Result dropped" beside "Why". With neither, there are no words and no button.  **Checks run** - The build passed. - The related test classes passed (305 in the UI tests, 17 in the host tests). I did not run the whole suite or the process-tier tests. - I looked at the `transcript` mock scene at desk and narrow widths. I did not look at the plan column fix on the page; only its tests cover it.  **Files outside the plan's list** - `src/Salon.UI/QueueLines.cs` is new. It lets the step panel tell the badges above it whether its line is shown. - `docs/salon/manual/page.md` now says that the column's head and the task page's header drop the cause too.  **Noticed, not changed:** at desk width the queued call's line is cut off in the column and needs sideways scrolling. I listed it as a follow-up. | 241759 | 1302dce4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A plan step's crumb still repeats the cause   `src/Salon.UI/World/WorldColumn.razor:69`: where the selected task is the only task of a plan's step, the crumb above the head draws that step's own badge with `WorldSession.StateWithCause(above)`. `QuietStates.OfStep` gives the plan step the cause `Resources` when its task waits in the queue. So the crumb reads "waiting: resources" while the head beneath it now reads "Waiting" and the panel's line gives the cause. I found this by reading; no scene I opened shows it. SAL-PL-114f names only the heads, so this is outside the task, but SAL-PL-114c asks whether any place says a cause twice. - follow-up: The queued call's line is cut in the column   Scene `transcript`, step `implement` selected at 1440 px: the last transcript entry reads "Waiting for resources, 2nd in line of 3, 2…". The tool's name `test` is squeezed to "t" and the time waited needs sideways scrolling. The cause and the place in the line can be read, so the badge may still say "Waiting" alone. The change did not touch this layout; it matters more now that this line is the only place in the column that gives the cause. - unverified: The plan column's line was not seen on the page   Neither the author nor I looked at the doing line in an owner's turn with a restarted check or a dropped result. It was read in `PlanDoingLine.razor` and is held by `In_its_owners_turn_the_why_button_never_stands_without_words`, which passes for a restart, a drop, both and neither. To see it, open a plan whose owner takes a turn after its checks were restarted: expect "Checks restarted" beside "Why", no sign, and what is next beneath. | 294744 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D590579F04DECAA1`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,201 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 18, `build` 3, `test` 3, `report` 2, `delete` 1, `look` 8, `plan_step` 1
- review attempt 1: `read_file` 20, `build` 3, `search_files` 11, `look` 6, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 46 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A plan step's crumb still repeats the cause   `src/Salon.UI/World/WorldColumn.razor:69`: where the selected task is the only task of a plan's step, the crumb above the head draws that step's own badge with `WorldSession.StateWithCause(above)`. `QuietStates.OfStep` gives the plan step the cause `Resources` when its task waits in the queue. So the crumb reads "waiting: resources" while the head beneath it now reads "Waiting" and the panel's line gives the cause. I found this by reading; no scene I opened shows it. SAL-PL-114f names only the heads, so this is outside the task, but SAL-PL-114c asks whether any place says a cause twice. - follow-up: The queued call's line is cut in the column   Scene `transcript`, step `implement` selected at 1440 px: the last transcript entry reads "Waiting for resources, 2nd in line of 3, 2…". The tool's name `test` is squeezed to "t" and the time waited needs sideways scrolling. The cause and the place in the line can be read, so the badge may still say "Waiting" alone. The change did not touch this layout; it matters more now that this line is the only place in the column that gives the cause. - unverified: The plan column's line was not seen on the page   Neither the author nor I looked at the doing line in an owner's turn with a restarted check or a dropped result. It was read in `PlanDoingLine.razor` and is held by `In_its_owners_turn_the_why_button_never_stands_without_words`, which passes for a restart, a drop, both and neither. To see it, open a plan whose owner takes a turn after its checks were restarted: expect "Checks restarted" beside "Why", no sign, and what is next beneath."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/QueueLines.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/QueuedCauseOnceTests.cs`
