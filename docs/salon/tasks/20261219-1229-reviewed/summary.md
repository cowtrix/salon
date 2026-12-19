---
task: 20261219-1229-reviewed
address: SAL-TK-609
workflow: reviewed
stopped: gate
started: 2026-12-19T01:29:48Z
ended: 2026-12-19T02:23:43Z
branch: sal/tk-609
base: 34842d7df757b1ee1a3967355418017890214830
tokens: 944867
by-model: claude-opus-5-5=260814, claude-sonnet-5-5=423239
budget: 0
---

# Task 20261219-1229-reviewed

## Task

> `salon status`: one command says where a repository's work stands
>
> What happened (2026-12-19): asked how the night's tasks were merging into main, the person's helper had to run `salon plan show` for each plan, `git log` main, and read each task's `docs/salon/tasks/<folder>/events.jsonl` by hand to learn its id, plan step and last event. `salon status` does not exist; the CLI printed its usage. Friction recorded in docs/salon/tasks/20261219-1230-merging-into-main/summary.md.
>
> What is wanted:
> - `salon status` in a repository prints, briefly, one line for each plan not finished and each task not ended: its address, what it is (title or plan step), and its state in the words the page uses (running a step, at its gate, at the provider's limit with the reset time, held merge, stalled, escalated, waiting for a free place, budget used up).
> - What waits on the person comes first, so it can be read from a phone: gates, plan changes, escalations, held merges, budget stops.
> - A line for each task that ended since a recent point (say the last 12 hours, or a `--since`) with where it merged, or that it was given up or declined.
> - It reads through the same code the page reads (PlanActivityReading, PlanDoing and the task views), so the words agree; it does not parse events again its own way.
> - `salon status <address>` for one task gives that task's line and its last few events; for a plan, the same as now from `plan show` is enough, so point there rather than duplicating.
> - Tests from the first tier, on the simulated repository.
>
> Concepts and manual: the command goes in docs/salon/manual/commands.md; give the words in your last message under "Concepts". Do not write docs/salon/concepts/** or docs/salon/manual/**.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon status` now works and builds. I ran six test classes, including the four new tests, and they all passed (61 tests, process and slow tiers excluded). I didn't run the whole suite.  **What it does** - `salon status` lists, in order, what waits on you, what is under way, and what ended in the last 12 hours. - `salon status --since 2d` (or a date) changes how far back "ended" goes. - `salon status <address>` gives a task's line and its last five events. For a plan, it points you to `salon plan show`. - It uses the same reader as the page, so tasks and plans are judged the same way. Like the page, it leaves tasks you have archived out of the open lists.  To support this, I let the command line use the internal formatting code in `Salon.UI`, so task states use the page's words. The plan phrases such as "Gate b waits on you" are built in the command from the same facts the page uses.  **Not verified** - I haven't run it against a real repository. - The only plan state with a test is "to be approved". Gate, refused landing, change, choice, your step, budget used up, running and free place have none. - "Ended since" goes by a task's last event. An old task that gets a new event would show up again.  **Left undone:** the manual entry, which this step may not write.  ## Concepts For `docs/salon/manual/commands.md`:  > `salon status [--since <length of time or date>]` says where the repository's work stands, one line for each plan not finished and each task not ended: its address, what it is, and its state in the page's words. What waits on you comes first (gates, plan changes, escalations, held merges, budget stops), then what is under way, then what ended in the last 12 hours, with where it merged or that it was declined. `--since` takes a length such as `30m`, `12h` or `2d`, or a date or time. > > `salon status <address>` gives one task's line and its last five events. For a plan, use `salon plan show <address>`. | 279848 | fcb8129f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A plan over budget is said to wait on the person too soon   `StatusCommand.StateOf(PlanView, …)` (src/Salon.Cli/StatusCommand.cs:187-191) adds "Budget used up" to `waits` whenever `plan.Spent.Out` is true. That disagrees with the page in two ways.      1. SAL-CN-3 sends a used-up plan budget to the owner, then the Desk (which may add to it once with `add_plan_budget`), then the user. `WaitRule.Plan` does not count `Spent.Out`; the page marks the plan as waiting only through an escalation with `WaitsOnYou`. `salon status` lists the plan under "Waiting on you" while the owner or the Desk still has it.   2. `PlanActivity.Of` says a used-up budget holds only what would start: a landing and owed checks go on. Because `waits` is then not empty, `plan.Doing` is never read. A plan over budget whose last task runs, or whose landing is being checked, reads "Budget used up" under "Waiting on you" instead of "Running b" or "Checking the landing at b · …".      Let the escalation that has come to the user (`Escalations.Budget`, `WaitsOnYou`) decide that the plan waits. Otherwise let `plan.Doing` speak: it already says "Budget used up" where the budget holds the next step. - to fix: Plan states other than unapproved have no test   The plan half of `StatusCommandTests` covers only a plan to be approved. `StateOf(PlanView, …)` has its own branches and order for a gate shown, a landing refused, a change, a choice, a human step, a used-up budget, an escalation passed to the user, `Doing`, and "Running …". The task names gates, plan changes, escalations and budget stops as what must come first, and an approved plan under way is the case that prompted it. None of that is tested, and the budget fault in the other finding sits in this untested part.      Add first-tier rows on the simulated repository for an approved plan, with a `PlanApproved` log and the plan's branch as `PlanActivityReadingTests` sets up. At least: a gate shown and a change proposed are under "Waiting on you"; a plan running or waiting for a free place is under "Under way"; a used-up budget is under "Under way" while the owner or Desk has it, and under "Waiting on you" once passed to the user. - to fix: A task at the repository's limit lacks its reset time   `Format.Label` gives "At limit" for `TaskOutcome.BudgetExceeded` with `BudgetStop.Until` set, but the `detail` switch in `StateOf(TaskView)` (src/Salon.Cli/StatusCommand.cs:247-257) has no `BudgetExceeded` arm. The line reads only "At limit", although `BudgetStop.Until` holds when the period ends. The provider's limit does get its time. Add the arm, such as `TaskOutcome.BudgetExceeded when task.BudgetStop?.Until is { } until => $"resets {Format.Day(until)}"`. - unverified: Not run against a real repository   This step has no tool to start `salon status`. The output on a real checkout, from a linked worktree, and its speed with many task folders were judged from the code only. `StatusCommandTests` passes on the simulated repository. - follow-up: "Ended since" goes by the last event, not the ending   `Overview` filters on `LastEventAt >= since`. A task that ended long ago and gets a later event, such as a late `BranchTagged`, is listed again as recently ended. The author said so. `TaskView` carries no time of ending; one would make `--since` exact. | 257756 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `salon status` is in place, and all three review findings are fixed. The build passed, and `StatusCommandTests` and four source-rule test classes passed (65 tests). I didn't run the whole suite.  **What it does** - `salon status` lists what waits on you, then what is under way, then what ended in the last 12 hours. - `salon status --since 2d` (or a date) changes how far back "ended" goes. - `salon status <address>` gives a task's line and its last five events. For a plan, it points you to `salon plan show`. - It reads tasks and plans through the same code as the page. Task states use the page's words, and plan phrases such as "Gate b waits on you" are built from the same facts. Like the page, it leaves archived tasks out of the open lists. - `salon.UI` lets the command line use its internal formatting code, so the words agree.  **Review findings** - **Plan over budget:** it now waits on you only once the budget escalation has reached you, shown as "Escalated · Budget used up". While the owner or the Desk has it, the plan stays under "Under way" and says what it is doing. - **Task at the repository's limit:** its line now shows the reset time. - **Plan tests:** new rows cover a gate shown, a proposed change, a running step, no free place, and a used-up budget with the owner, the Desk and you.  **Not covered** - I haven't run the command against a real repository. - No test covers these plan states: refused landing, choice, your step. - "Ended since" goes by a task's last event, so an old task that gets a new event would be listed again. Recording when a task ended would fix that. - I didn't write the manual entry, because this step may not.  ## Concepts For `docs/salon/manual/commands.md`:  > `salon status [--since <length of time or date>]` says where the repository's work stands, one line for each plan not finished and each task not ended: its address, what it is, and its state in the page's words. What waits on you comes first (gates, plan changes, escalations, held merges, budget stops), then what is under way, then what ended in the last 12 hours, with where it merged or that it was declined. A plan over its budget waits on you once that has been passed to you. `--since` takes a length such as `30m`, `12h` or `2d`, or a date or time. > > `salon status <address>` gives one task's line and its last five events. For a plan, use `salon plan show <address>`. | 105293 | 87db6015 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - to fix: From a linked worktree, a task's events are lost or stale   `StatusCommand.One` (src/Salon.Cli/StatusCommand.cs) prints the task's line from `ReadHere`, which reads the main checkout (`PlanLandings.Open(folder, …).MainRootFolder`), but reads the events with `new TaskArchive(folder, sourceControl).Events(…)`. `TaskArchive.Root` is the opened checkout's `RootFolder`, not `MainRootFolder`, so in a linked worktree the events come from that worktree's own docs/salon/tasks/.      A task whose folder is not in the worktree has no log there. `EventStore.ReadFrom` answers a missing file with no events and no problem, so `salon status <address>` prints the line, no events, and exits 0. Where the worktree holds an older committed copy of the log, it prints old events beneath a current line.      Read the events from the same root as the line: for example, have `ReadHere` return the root and open the archive on that. Add a first-tier test that asks for a task from a linked working copy of the simulated repository and expects its last event. This was found by reading the code; it was not reproduced. - unverified: Not run against a real checkout   This step has no tool to start `salon status`. Its output on a real repository and its speed with many task folders are judged from the code and from `StatusCommandTests`, which pass (11 tests) on the simulated repository. - follow-up: "Ended since" goes by the last event, not the ending   `Overview` filters on `LastEventAt >= since`, so a task that ended long ago and gets a later event is listed again as recently ended. `TaskView` carries no time of ending; one would make `--since` exact. - follow-up: Three plan waits have no test   A refused landing, a choice asked of the person and a human step whose turn has come each have a line in `StateOf(PlanView, …)` and no row in `An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them`. The author says so. By reading, their conditions and words agree with `WaitRule` and `PlanActivity`. | 183990 |  |
| implement | 3 | claude-sonnet-5-5 | passed: `salon status` is in place and the last review's bug is fixed. The build passed in an earlier attempt, and this time `StatusCommandTests` and the source-rule test classes built and passed after the fix (44 tests). I didn't run the whole suite.  **What it does** - `salon status` lists what waits on you, then what is under way, then what ended in the last 12 hours. - `salon status --since 2d` (or a date) changes how far back "ended" goes. - `salon status <address>` gives a task's line and its last five events. For a plan, it points you to `salon plan show`. - It reads tasks and plans through the same code as the page. Task states use the page's words, and plan phrases such as "Gate b waits on you" are built from the same facts. Like the page, it leaves archived tasks out of the open lists. - `Salon.UI` lets the command line use its internal formatting code, so the words agree. - A plan over its budget waits on you only once the budget escalation has reached you. Until then it stays under "Under way".  **Fixed this attempt** Asked from a linked worktree, `salon status <address>` took the task's line from the main checkout but its events from the worktree, so they were missing or out of date. Both now come from the main checkout. A new test reproduced the missing events before the fix and passes after it.  **Not covered** - I haven't run the command against a real repository. - No test covers three plan states: a refused landing, a choice asked of you, and your own step being next. - "Ended since" goes by a task's last event, so an old task that gets a new event would be listed again. Recording when a task ended would fix that. - I didn't write the manual entry, because this step may not.  ## Concepts For `docs/salon/manual/commands.md`:  > `salon status [--since <length of time or date>]` says where the repository's work stands, one line for each plan not finished and each task not ended: its address, what it is, and its state in the page's words. What waits on you comes first (gates, plan changes, escalations, held merges, budget stops), then what is under way, then what ended in the last 12 hours, with where it merged or that it was declined. A plan over its budget waits on you once that has been passed to you. `--since` takes a length such as `30m`, `12h` or `2d`, or a date or time. > > `salon status <address>` gives one task's line and its last five events. For a plan, use `salon plan show <address>`. | 38098 | 9a6b02a3 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - unverified: Not run against a real checkout   This step has no tool to start `salon status`. Its output on a real repository and its speed with many task folders are judged from the code and from `StatusCommandTests` (12 passed on the simulated repository). - follow-up: "Ended since" goes by the last event, not the ending   `Overview` in src/Salon.Cli/StatusCommand.cs filters on `LastEventAt >= since`, so a task that ended long ago and gets a later event is listed again as recently ended. `TaskView` carries no time of ending; one would make `--since` exact. - follow-up: Three plan waits have no test   A refused landing, a choice asked of the person and a human step whose turn has come each have a line in `StateOf(PlanView, …)` and no row in `An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them`. The author says so. | 79882 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,729 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,736 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 8,737 tests passed

## Tool calls

- implement attempt 1: `list_files` 1, `search_files` 40, `read_file` 39, `build` 3, `test` 3, 3 refused
- review attempt 1: `read_file` 15, `search_files` 14, `test` 1, 2 refused
- implement attempt 2: `read_file` 12, `search_files` 17, `build` 1, `test` 3, 3 refused
- review attempt 2: `read_file` 5, `test` 1, `search_files` 17, 2 refused
- implement attempt 3: `search_files` 7, `read_file` 4, `test` 2
- review attempt 3: `read_file` 2, `test` 1, `search_files` 3

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 28 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `send_report` refused once: "The title of finding 3 is 61 characters long, and the most is 60. Put the rest in its detail."
- refused: implement attempt 2: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 3: passed with findings: "- unverified: Not run against a real checkout   This step has no tool to start `salon status`. Its output on a real repository and its speed with many task folders are judged from the code and from `StatusCommandTests` (12 passed on the simulated repository). - follow-up: "Ended since" goes by the last event, not the ending   `Overview` in src/Salon.Cli/StatusCommand.cs filters on `LastEventAt >= since`, so a task that ended long ago and gets a later event is listed again as recently ended. `TaskView` carries no time of ending; one would make `--since` exact. - follow-up: Three plan waits have no test   A refused landing, a choice asked of the person and a human step whose turn has come each have a line in `StateOf(PlanView, …)` and no row in `An_approved_plan_waits_on_the_person_only_where_something_has_come_to_them`. The author says so."

## Files reported changed

- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.UI/Salon.UI.csproj`
- `tests/Salon.Engine.Tests/StatusCommandTests.cs`
