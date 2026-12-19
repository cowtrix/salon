---
task: none
date: 2026-12-19
by hand: the person and Claude Code, looking at how the night's tasks reached main
---

# How the night's tasks reached main

The person: "How are the tasks going in terms of merging into main?" (2026-12-19)

SAL-PL-53 landed at gate f at 11:01, SAL-TK-585 and SAL-TK-604 merged into main at 11:05, and
SAL-PL-50 landed at gate f at 11:28. SAL-TK-582 was approved at 11:05, seconds after SAL-TK-585
merged, and its merge into main was held twice: "Conflicts with main in src/Salon.Cli/PlanCheck.cs,
src/Salon.Core/PlanDoing.cs, src/Salon.Engine/PlanActivityReading.cs." Its log ends there.

Earlier, SAL-TK-601, 602 and 603 stopped at the provider's limit at about 05:30 and were still
stopped at 10:30, after a reset at 7am.

## Friction

**No command gives a quick summary of a repository's work.** To answer where things stood took
`salon plan show` for each plan, `git log` of main, and reading each task's `events.jsonl` by
hand to find its id, plan step and last event. `salon status` does not exist. A command that lists
each running plan and task with its state, and what waits on the person, would have answered it.
Tracked by: SAL-TK-609 (`20261219-1229-reviewed`).

**A task's merge into main that conflicts is held, and nothing moves it on.** A plan's task
resolves a conflict with its plan's branch or escalates (SAL-CN-8, SAL-CN-9), but a task that merges
straight into main and conflicts records `mergeHeld` and stops. No command or move on the page
tries again or resolves it, and two tasks approved together that touch the same files will meet it.
Tracked by: SAL-TK-610 (`20261219-1229-reviewed-2`).

**A task stopped at the provider's limit was never resumed after the reset.** The reset's zone,
"Australia/Sydney", could not be found with invariant globalisation, so no reset time was recorded
and nothing resumed the tasks; they were resumed by hand.
Tracked by: SAL-TK-604 (`20261219-1030-reviewed`), merged into main at 11:05.
