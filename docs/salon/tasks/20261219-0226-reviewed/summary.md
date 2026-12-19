---
task: 20261219-0226-reviewed
address: SAL-TK-585
workflow: reviewed
stopped: gate
started: 2026-12-18T15:26:04Z
ended: 2026-12-18T16:02:04Z
branch: sal/tk-585
base: 6bbdb29a9d4fe9d8f8d88ce9054713d81c72e394
tokens: 384997
by-model: claude-opus-5-5=56351, claude-sonnet-5-5=272295
budget: 0
---

# Task 20261219-0226-reviewed

## Task

> A waiting plan says what it waits on, including an owner at the provider's limit, where the person looks
>
> The person (2026-12-19): "We are past the usage limit time - did PL-50 and PL-51 recover? They seem hung with no way to resume." Neither was stopped; each was waiting. The account is docs/salon/tasks/20261219-0230-plans-wait-unexplained/summary.md.
>
> What is wrong:
> 1. When a plan's owner's turn fails at the provider's usage limit (the owner's conversation records `turnFinished` with `atLimit: true` and the provider's words, such as "You've hit your 5-hour limit · resets 2am (Australia/Sydney)"), the plan's line (`PlanDoing`, src/Salon.Core/PlanDoing.cs, with `PlanHeldBy` filled in src/Salon.Engine/PlanActivityReading.cs) says "Waiting for the owner's brief". It should say the owner waits for the usage limit, and when it resets where the provider said so. The same holds for any turn the plan waits on: a landing's gate held for the owner, a change to propose.
> 2. On the page, a plan that waits on nothing the person must do shows no move, and its reason is not in sight where the person looks (the plan in the list and on the plane, and the plan selected). The person took a wait for a hang. Make the state word of each wait visible on the plan where it is listed and when it is selected, with its cause and, where known, when it should go on, on request (a tip). Follow docs/salon/styles/layout.md and the label rules in AGENTS.md: a short state word, no sentence on the view.
> 3. Check that the owner's turn is given again once the limit resets (`LimitResets`, `OwnerDue.Limited`), without another event, and say in your last message how soon after the reset it is given. On 2026-12-19 it came at 02:03 for a reset at 02:00; if nothing but a coincidental event gave it, fix that.
>
> Look at the result with `look` on a scene of src/Salon.Mock/Scenes.cs that has a plan waiting for its owner at the limit and one waiting for a free place, adding them to an existing scene if none has them, at phone and desk widths.
>
> Tests on the first tier: a plan whose owner's last turn failed at the limit says so and not that it waits for a brief; once a turn succeeds it says what it said before.
>
> Concepts and manual: SAL-CN-12 (plan owner) and manual/page.md may need a line. You cannot write docs/salon/concepts/** or docs/salon/manual/**; give the words each should now say in your last message under "Concepts".

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A waiting plan now says what it waits on. When its owner is held at the usage limit it says "Usage limit", with the reset time where the provider gave one, instead of waiting for a brief. The build passes and the first-tier tests pass.  **On the page** - Waits show a short state word as a badge in the list and on the Desk's "Active plans". It also appears on the plan's mark on the plane, and the selected plan's column shows it too. - The cause and reset time are on tips. I didn't see the tips in a picture, because the hover in `look` found nothing by that name. - Where a failure also waits on the owner (a failed check, a conflict, a sent-back landing), the failure stays in view and the limit is added to it. - I added a fourth plan to the `quiet-plans` scene, with its owner waiting at the limit. - On a 390 px screen the longer plane labels can run off the edge until you pan.  **After the reset:** the owner's turn is asked for within about 5 seconds, with no other event needed, plus the time to start the process and check out the plan's branch. A new test shows it is due at the reset. I couldn't explain the 02:03 on 2026-12-19, because the logs and the task's account weren't readable to me.  ## Concepts - **SAL-CN-12 (plan owner):** "While the provider's usage limit holds the owner's turn, the plan says it waits for the usage limit, with the reset time where the provider gave one. The turn is given again when the limit resets, without any other event." - **manual/page.md:** "A plan that waits on nothing you must do carries a short word for the wait (such as Usage limit, No free place or Owner's brief) where it is listed and when it is selected. Its tip gives the cause and, where known, when it goes on." | 272295 | 2bf09798 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Why the turn came at 02:03 on 2026-12-19   The cited summary (docs/salon/tasks/20261219-0230-plans-wait-unexplained/summary.md) is not in this worktree, and read_log refuses SAL-PL-50/51. So neither the author nor I could see what gave the turn at 02:03. From the code, PlanRunner polls every 5 s (PlanRunner.Interval). OwnerNews.Due gives the owner once HeldAtLimit is false. The _asked key takes in Limited.Seq, so a turn ended at the limit is asked again without any other event. The new EscalationTests case shows it is due at the reset and not a second before. One possible cause of 02:03: the reset was not parsed, and the 15-minute UnknownLimitPause from a limited turn at about 01:48 ran out then. This cannot be checked without the conversation's log. - follow-up: Conversation's plan address is parsed twice   src/Salon.Engine/PlanActivityReading.cs:23-25 parses state.Plan with GetValueOrDefault() and then parses it again as the null guard. One pattern match (`Addresses.Parse(state.Plan!) is { } plan`) would read more plainly. It does not change behaviour. | 112702 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,631 tests passed

## Tool calls

- implement attempt 1: `read_file` 57, `search_files` 44, `list_files` 1, `build` 3, `test` 3, `look` 4, 5 refused
- review attempt 1: `read_file` 10, `list_files` 1, `search_files` 7, `build` 1, `look` 5, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 14 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_log` refused 2 times: "The task's description does not cite SAL-PL-50, so its log is not given."
- broke off: implement attempt 1: `look` could not be carried out: "Another salon is changing the resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json. Try again."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-PL-50, so its log is not given."
- review finding: review attempt 1: passed with findings: "- unverified: Why the turn came at 02:03 on 2026-12-19   The cited summary (docs/salon/tasks/20261219-0230-plans-wait-unexplained/summary.md) is not in this worktree, and read_log refuses SAL-PL-50/51. So neither the author nor I could see what gave the turn at 02:03. From the code, PlanRunner polls every 5 s (PlanRunner.Interval). OwnerNews.Due gives the owner once HeldAtLimit is false. The _asked key takes in Limited.Seq, so a turn ended at the limit is asked again without any other event. The new EscalationTests case shows it is due at the reset and not a second before. One possible cause of 02:03: the reset was not parsed, and the 15-minute UnknownLimitPause from a limited turn at about 01:48 ran out then. This cannot be checked without the conversation's log. - follow-up: Conversation's plan address is parsed twice   src/Salon.Engine/PlanActivityReading.cs:23-25 parses state.Plan with GetValueOrDefault() and then parses it again as the null guard. One pattern match (`Addresses.Parse(state.Plan!) is { } plan`) would read more plainly. It does not change behaviour."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/NodeTips.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`
