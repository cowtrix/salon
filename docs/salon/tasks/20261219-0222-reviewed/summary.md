---
task: 20261219-0222-reviewed
address: SAL-TK-582
workflow: reviewed
stopped: gate
started: 2026-12-18T15:22:12Z
ended: 2026-12-18T15:59:01Z
branch: sal/tk-582
base: bc136e36996e6ef6fb5b40cd7b02df8500db9bc5
tokens: 429769
by-model: claude-opus-5-5=83412, claude-sonnet-5-5=262945
budget: 0
---

# Task 20261219-0222-reviewed

## Task

> A plan's branch takes in the repository's branch at most once every half hour before a step
>
> The person (2026-12-19): "We should perhaps implement a minimum time between a plan pulling in main (say, half an hour) to prevent merge choking".
>
> What happened: SAL-PL-50 and SAL-PL-51 each had their next step briefed at 02:03. Between 02:08 and 02:15 main moved five times (three tasks merged, each with its own summary, outcome and merge commits, then a plan was committed). SAL-CN-9 "Taking in": before the server starts a step, the plan's branch takes in the repository's branch if it has moved, runs every check a task runs on the result, and starts no step until they are recorded. So each move set both plans' build and test (about 4 minutes) going again, and neither step started for a quarter of an hour after its brief, on a machine where every task's checks share one resource queue.
>
> What is wanted:
> - Before starting a step, a plan's branch takes in the repository's branch only where its last taking in was at least the interval ago. Otherwise the step starts on the plan's branch as it is. The default interval is 30 minutes; `salon.json` may set another, in minutes (choose a name that reads like its neighbours there, and validate it). 0 keeps today's behaviour.
> - The time of the last taking in comes from the plan's log, so it holds across the server restarting.
> - A landing at a gate still takes in the repository's branch first, whatever the interval: what reaches the repository's branch is always checked against it. So do a mend and anything else that takes in for correctness rather than to start a step; list what you found and what you did with each in your last message.
> - An escalation about the branch (its checks failed after a taking in) still ends as SAL-CN-9 says; say in your last message whether the interval delays that and whether it should.
> - `salon plan show` and the page's line of what the plan is doing (`PlanDoing`) say when main was last taken in, where a step started without taking it in, in a few words.
>
> Tests on the first tier on the simulated repository: with the repository's branch moved and the last taking in recent, a ready step starts without a taking in; once the interval has passed, it takes in first; a landing takes in whatever the interval.
>
> Concepts and manual: SAL-CN-9 "Taking in" and the manual's description of `salon.json` must say this. You cannot write docs/salon/concepts/** or docs/salon/manual/**; give the words each should now say in your last message under "Concepts".

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Writing up the step's final report now. The full test suite and the build both pass.  A plan's branch now takes in main before a step only if its last taking in was at least the interval ago. The setting is `takeInIntervalMinutes` in `salon.json`, from 0 to 10080, with a default of 30; 0 keeps today's behaviour. The time comes from the plan's log, so it holds across a restart. The full test suite and the build pass, including new tests for your three cases.  **What takes main in, and whether the interval applies**  \| Case \| Interval applies? \| \|---\|---\| \| Before a ready step \| Yes \| \| A step that comes after work only main holds \| No, it takes in at once \| \| A gate reached while behind main (landing checks) \| No \| \| An approved landing after main has moved again \| No \| \| A recorded conflict while behind (the mend) \| No, so the conflict is found again and the mend starts \| \| A conflict already merged by hand into the plan's branch \| No change; it only records the resolution \| \| A branch whose checks failed after a taking in \| No \|  The landing merge itself and the merges on a task's own branch are unchanged. The conflict calculations in `PlanHolds` and `CheckReruns` move no branch.  **Branch escalations:** the interval does not delay ending one, and I don't think it should, because no step can start on a failing branch and taking in is how it gets repaired. The catch is that a failing branch is still rechecked on every move of main, so merge choking is not prevented there.  **Other behaviour to know about** - A plan with no earlier taking in takes main in straight away. - If the plan's branch is checked out and the taking in is deferred, the step starts anyway, as it would if the branch were not behind. - `salon plan show` and the page say "main not taken in · last taken in HH:mm" only while a task started that way is under way. A step you start by hand on a branch that is behind records it too.  **Not verified:** I did not look at the new line in a real terminal or the "Last taken in" entry on the page. The process, slow and live test tiers were not run.  ## Concepts  **SAL-CN-9, "Taking in"**: replace the opening, "Before the server starts a step, the plan's branch takes in the repository's branch if that has moved:", with:  > Before the server starts a step, the plan's branch takes in the repository's branch if that has moved and the last taking in was at least `takeInIntervalMinutes` ago (30 where `salon.json` does not say; 0 takes it in before every step). Sooner than that, the step starts on the plan's branch as it is, and `salon plan show` and the page say when the repository's branch was last taken in. The interval never holds back a landing, a mend, a branch whose checks failed after a taking in, or a step that comes after something only the repository's branch holds. A taking in is:  The rest of that paragraph stays, starting from "a merge with nothing checked out".  **Manual, `docs/salon/manual/architecture.md`**: add after the sentence about `checkTimeoutMinutes`:  > A plan's branch takes in the repository's branch before a step at most once every `takeInIntervalMinutes` in `salon.json`: 30 where it is not given, from 0 to 10080, and 0 before every step. A landing takes it in whatever the interval. | 213576 | deea4d67 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Line keeps an old time after a later taking in   `PlanActivity.Of` in src/Salon.Core/PlanDoing.cs shows "{into} not taken in" with `TookIn = task.TookInAt` for the last task under way that has a TookInAt. That time is fixed when the task starts. But the plan's branch can take main in again while that task runs. For example, steps a and b can run side by side: a starts as it is at 02:05 (last taking in 02:00), then at 02:31 b is ready, the interval has passed, and `PlanScheduler.Read` takes main in (`PlanBranches.TakeIn` does not wait for tasks under way). From then until a merges, `salon plan show` and the page say "main not taken in · last taken in 02:00", although the log has a taking in at 02:31. The same happens when b itself started after the taking in, because b has no TookInAt and the search falls back to a. Fix: show the line only while no taking in has come since, for example where `state.TookInAt` is still the task's `TookInAt`, and take the time from `state.TookInAt`. Add a first-tier row in PlanActivityTests for a BranchTookIn after the TaskDispatched. - unverified: Page's 'Last taken in' fact not seen   No mock scene shows a task started without taking main in, so I could not look at the new fact in PlanDoingLine. PlanDoingLine's own comment says it is for 'a plan that runs no task'. It now also appears while a task is under way, with the Waiting sign, so that comment should be updated to match. | 91206 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A plan's branch now takes in main before a step only if its last taking in was at least the interval ago. The setting is `takeInIntervalMinutes` in `salon.json`, from 0 to 10080, with a default of 30; 0 keeps the old behaviour. The time comes from the plan's log, so it holds across a restart. There are tests for your three cases.  **Review findings** - **Old time after a later taking in (fixed):** `salon plan show` and the page now say "main not taken in · last taken in HH:mm" only while a task started that way is under way and main has not been taken in since. I added a test for this in `PlanActivityTests`. - **Page's "Last taken in" entry (now seen):** I looked at it using a temporary mock scene, which I then reverted. It displays correctly. - **Comments:** I updated the comments on `PlanDoingLine` and `PlanDoing` to say they also cover this case while a task is under way.  The build passes, and so do the test classes I selected for the changed behaviour. I did not run the whole suite, or the process, slow and live tiers.  **What takes main in, and whether the interval applies**  \| Case \| Interval applies? \| \|---\|---\| \| Before a ready step \| Yes \| \| A step that comes after work only main holds \| No, it takes in at once \| \| A gate reached while behind main (landing checks) \| No \| \| An approved landing after main has moved again \| No \| \| A recorded conflict while behind (the mend) \| No, so the conflict is found again and the mend starts \| \| A conflict already merged by hand into the plan's branch \| No change; it only records the resolution \| \| A branch whose checks failed after a taking in \| No \|  The landing merge itself and the merges on a task's own branch are unchanged. The conflict calculations in `PlanHolds` and `CheckReruns` move no branch.  **Branch escalations:** the interval does not delay ending one, and I don't think it should. No step can start on a failing branch, and taking in is how it gets repaired. The catch is that a failing branch is still rechecked on every move of main, so merge choking is not prevented there.  **Other behaviour to know about** - A plan with no earlier taking in takes main in straight away. - If the plan's branch is checked out and the taking in is deferred, the step starts anyway, as it would if the branch were not behind. - A step you start by hand on a branch that is behind also records when main was last taken in.  **Not verified:** I did not see the new line from `salon plan show` in a real terminal.  ## Concepts  **SAL-CN-9, "Taking in"**: replace the opening, "Before the server starts a step, the plan's branch takes in the repository's branch if that has moved:", with:  > Before the server starts a step, the plan's branch takes in the repository's branch if that has moved and the last taking in was at least `takeInIntervalMinutes` ago (30 where `salon.json` does not say; 0 takes it in before every step). Sooner than that, the step starts on the plan's branch as it is, and `salon plan show` and the page say when the repository's branch was last taken in. The interval never holds back a landing, a mend, a branch whose checks failed after a taking in, or a step that comes after something only the repository's branch holds. A taking in is:  The rest of that paragraph stays, starting from "a merge with nothing checked out".  **Manual, `docs/salon/manual/architecture.md`**: add after the sentence about `checkTimeoutMinutes`:  > A plan's branch takes in the repository's branch before a step at most once every `takeInIntervalMinutes` in `salon.json`: 30 where it is not given, from 0 to 10080, and 0 before every step. A landing takes it in whatever the interval. | 49369 | 9476d7f6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Line wears the Waiting sign while a task runs   PlanActivity.Of in src/Salon.Core/PlanDoing.cs gives "{into} not taken in" as PlanDoingKind.Waiting, so the page shows the waiting sign for a plan whose task is under way. The words are right. A quieter kind, or no sign while a task runs, would fit better. This is a matter of taste, so I have not asked for it to be fixed. - unverified: New line not seen on the page or in plan show   No mock scene has a task that started without taking main in. Implement says it looked using a temporary scene and then reverted it, but I could not see it myself. I checked the line's text only through PlanActivityTests. | 75618 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,639 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,639 tests passed

## Tool calls

- implement attempt 1: `search_files` 27, `read_file` 30, `build` 2, `test` 5
- review attempt 1: `read_file` 5, `search_files` 4, `test` 1, 2 refused
- implement attempt 2: `search_files` 4, `read_file` 7, `build` 2, `look` 1, `test` 2
- review attempt 2: `read_file` 3, `search_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Line wears the Waiting sign while a task runs   PlanActivity.Of in src/Salon.Core/PlanDoing.cs gives "{into} not taken in" as PlanDoingKind.Waiting, so the page shows the waiting sign for a plan whose task is under way. The words are right. A quieter kind, or no sign while a task runs, would fit better. This is a matter of taste, so I have not asked for it to be fixed. - unverified: New line not seen on the page or in plan show   No mock scene has a task that started without taking main in. Implement says it looked using a temporary scene and then reverted it, but I could not see it myself. I checked the line's text only through PlanActivityTests."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `tests/Salon.Core.Tests/CheckTimeoutConfigTests.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`
