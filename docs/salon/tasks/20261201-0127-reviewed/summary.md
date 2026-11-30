---
task: 20261201-0127-reviewed
address: SAL-TK-91
workflow: reviewed
stopped: reviewed
started: 2026-11-30T14:27:46Z
ended: 2026-11-30T14:40:34Z
branch: sal/tk-91
base: 039986f0b005ead1006bf6fe00c7979fae908e58
tokens: 217279
budget: 0
---

# Task 20261201-0127-reviewed

## Task

> Mend the branch of plan SAL-PL-1, sal/pl-1. The user was shown what it holds at gate e and sent it back with the note below. Your worktree is that branch as it stands. Change what the note asks, and nothing more.
>
> The user's note:
>
> Three things before this lands. 1: a step that comes after another plan's step always shows as waiting, because the feed gives PlanView.Of nothing for what is met outside the plan; show it as salon plan show would. 2: a plan the feed cannot read is dropped from the page with only a debug log; log it as a warning. 3: Outline.razor uses the classes 'ended' and 'letter' but no stylesheet defines them; style them, and rename the helper Plans_Read while there.
>
> From the plan's owner:
>
> The user sent the landing at gate e back with three changes. Make them in src/** and tests/**, keep the build and all tests passing, and add or adjust tests for 1 and 2.
>
> 1. A step that comes after another plan's step (or another plan, or a task: an `After` that is not a step of its own plan) always shows as waiting, because the machine's feed (src/Salon.Host, the `ITaskFeed.Plans` reader) gives `PlanView.Of` nothing about what is met outside the plan. Work out what is met outside the plan the way `salon plan show` / the plan runner does (look at src/Salon.Cli/PlanCheck.cs and how the engine decides an outside `After` is met: the other plan's step ticked in its document on its branch or landed, a task merged, etc.) and give `PlanView.Of` that, so the page says the same as the CLI and no more. Salon.Core stays pure: the reading is in Host/Engine, the result is passed in as data (extend `PlanView.Of` with an optional parameter of the met outside addresses, if it has none). Test: a step after another plan's met step shows ready, and after an unmet one shows waiting.
>
> 2. A plan the feed cannot read (branch missing, document unreadable, log unreadable) is dropped from the page with only a debug log. Log it as a warning, naming the plan address and the reason, using the logger already in the feed. Still skip it, never throw.
>
> 3. `src/Salon.UI/World/Outline.razor` uses CSS classes `ended` and `letter` that no stylesheet defines. Add styles for them in the stylesheet the list's other classes live in (find where Outline's classes are styled; nothing outside Salon.UI/Plane/ may know where anything is drawn): ended plans visibly muted, letters in a distinct, e.g. bold monospace, form. Also rename the helper `Plans_Read` to a conventional name (e.g. `ReadPlans`) at its definition and every use, including tests.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All three changes are in. The build is clean and the first-tier tests pass. I did not run the process tier.  **1. Steps after something outside the plan.** The scheduler's outside-met check now lives in a shared `OutsideMet.Holds` (`src/Salon.Engine/OutsideMet.cs`), and `PlanScheduler` calls it instead of its own copy. `FolderTaskFeed` passes it to `PlanView.Of` through the existing `met` predicate, checking the plan's branch tip and the repository's branch tip as the scheduler does. A plan with an unmet outside `After` is read again at each look. Without that, the cached view would never change when the other plan lands. - **Test:** `PlanViewTests` now covers a step after another plan's met step showing ready and one after an unmet step showing waiting. This test covers `PlanView.Of`'s handling of the predicate. Nothing exercises `OutsideMet` or the feed wiring itself, which would need a real repository.  **2. Plans the feed can't read.** A plan whose document is missing from its branch, or whose reading throws, is now logged as a warning with the plan address, path and reason. It is still skipped and nothing is thrown. - **Test:** I did not add one. It would need a repository with a broken plan log, and I didn't build that. - **Plans left silent:** a plan with no log, or one that isn't approved, is still dropped without a log line, since that is the normal case.  **3. Styles and rename.** `.outline .row.ended` is now muted (reduced opacity, italic title) and `.letter` is bold monospace, both in `salon.css` beside the other outline rules. `Plans_Read` is now `ReadPlan`. It had no uses in the tests. | 68955 | 5845006b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - No test was added for change 2, though the owner asked for tests for both 1 and 2. The diff touches only tests/Salon.Core.Tests/PlanViewTests.cs. Nothing checks that a plan the feed cannot read (branch missing, document not on the branch, log unreadable) is logged as a warning naming the plan and the reason, and is skipped without throwing (src/Salon.Host/FolderTaskFeed.cs:364 and :386). - Change 1 is not tested where it was made. The new PlanViewTests case (A_step_waits_after_an_unmet_step_of_another_plan_and_is_ready_after_a_met_one) passes a hand-written lambda to PlanView.Of, whose `met` parameter already existed; an earlier test passes `_ => true`. Nothing tests that the feed now passes OutsideMet to PlanView.Of, which was the bug the user reported. Neither the feed's `Met`/`from` wiring (FolderTaskFeed.cs:369-380) nor the newly extracted OutsideMet.Holds has a test showing a step after another plan's met step reads Ready on the page and after an unmet one reads Waiting. - The feed rereads a plan with an unmet outside dependency every 500 ms. FolderTaskFeed.cs:356 skips the cache whenever `before.Unmet` is set. Unlike the scheduler, which only rereads on an unmet *plan* dependency, `unmet` here is set for any outside `After` not yet held, including tasks (line 376). Such a plan is therefore read again on every FolderTaskFeed.Interval (500 ms): git ReadFileAt, other plans' logs and IsAncestor calls each time, and `changed = true` (line 382) each time, so the snapshot is rebuilt and the page re-renders twice a second for as long as a step waits. That is the normal state of a plan waiting on another. The scheduler does this once per 5 s look. A plan's result should be reread only when something could have changed, or `changed` set only when the view differs. - The warnings repeat every 500 ms. A plan that cannot be read is removed from `_read`, so nothing is cached and every refresh tries it again. The new LogWarning calls (FolderTaskFeed.cs:364 and :386) therefore fire every 500 ms for as long as the plan stays broken. Moving from Debug to Warning turns this into a constant flood in the server's log. The warning should be logged once per plan and reason, or once for each change of the plan's stamp or tip, while still skipping the plan. | 44997 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the two feed problems the review found and added the missing tests. The build is clean with no warnings, and all 22 `FolderTaskFeedTests` pass. I did not run the rest of the suite.  **Feed fixes** (`src/Salon.Host/FolderTaskFeed.cs`) - **Rereading:** a plan with something unmet outside it is now reread at most every 5 seconds. Before, it was reread on every 500 ms refresh. - **Re-rendering:** a reread only counts as a change if the plan's view actually differs, so the page no longer re-renders twice a second for a plan that is just waiting on another. - **Warnings:** each unreadable-plan warning is logged once per plan and reason, where the reason includes the plan's stamp and tip. It is logged again if the reason changes, and the plan is still skipped without throwing.  **New tests** (`tests/Salon.Host.Tests/FeedTests.cs`) - A step after another plan's met step reads Ready through the real feed, and a step after an unmet one reads Waiting. This covers the feed wiring that the earlier lambda-based test did not. - A plan whose branch has been deleted produces exactly one "left off the page" warning naming `TST-PL-1` across three refreshes, and `feed.Plans` stays empty.  `Plans_Read` was already renamed in the earlier attempt, so I left it alone.  I did not test the 5-second reread interval directly. | 49493 | 89dc28d0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - 1 (outside steps): the outside-`After` check that was inside `PlanScheduler.Holds` now lives in `src/Salon.Engine/OutsideMet.cs`, and the scheduler uses it. The feed (`FolderTaskFeed.cs:371-382`) passes `PlanView.Of` a `Met` check built on it. Like the scheduler (`PlanScheduler.cs:166,250`), that check looks at both the plan's branch tip and the repository's branch. So the page and the scheduler/`salon plan show` now decide with the same code. `Salon.Core` stays pure: it only receives a `Func<After,bool>`, a parameter it already had. Plans with something unmet outside them are read again after 5 seconds, because the other plan's log can change while nothing of this plan moves. Tests: `PlanViewTests.A_step_waits_after_an_unmet_step_of_another_plan_and_is_ready_after_a_met_one` and `FolderTaskFeedTests.A_step_after_a_step_of_another_plan_reads_ready_when_that_step_is_met_and_waiting_when_not` cover a step after a met step and after an unmet one. - 2 (warning): a missing document, and any exception (for example a missing branch, which throws from `ResolveBranch`), are now logged with `LogWarning`, naming the plan and the reason. Each plan and reason is warned of once. The plan is still skipped and nothing is thrown. `A_plan_that_cannot_be_read_is_warned_of_once_and_left_off` tests it. - 3 (styles and rename): `salon.css` adds `.outline .row.ended` (dimmed, italic) and `.outline .row .letter` (bold monospace). These match how `Outline.razor` uses the two classes (lines 47 and 80) and sit next to the outline's other rules. `Plans_Read` is renamed to `ReadPlan` and nothing else in the code uses the old name. - The tests for the changed areas pass: Core 14, Engine 38, Host 22. The salon build and full test checks exited with 0. Nothing outside the note's scope was changed, apart from moving the outside check into a shared helper, which the fix needs. | 53834 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- implement attempt 2: `build` 1, `test` 1
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Engine/OutsideMet.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
