---
task: none
date: 2026-12-22
by: hand
---

# The implementer ran the whole test suite

Asked to note it (2026-12-22): an implementer should run targeted tests and leave the whole
suite to the check step, and salon should refuse a call that would run more than some number of
tests at once.

## What happened

In project-nova, NOV-TK-37 (`20261222-2235-reviewed`, step `implement`, attempt 1) said at 22:43:

> Status: it builds. Now I'll run the whole core suite, since the default cap dropped from 30 to 20.

It called `test` with no `select`. The call waited 2 minutes in the machine's queue, then ran for
9 minutes 49 seconds holding all 8 processors it claimed: 1,662 passed, 15 failed, 1 skipped. It
finished, close to 10 minutes. The workflow's check runs the same suite after the step.

The step was told not to. Nova configures `tools.test.selected`, so `PromptBuilder` gave it "Run
the tests you added and those your change may have broken, by name. Do not run the whole suite:
salon runs the workflow's checks after your step." `ToolCommands.Plan` runs the whole command for
any call without names, and the `select` parameter's description in `McpToolServer` offers it:
"Leave out to run the project's whole test command."

It is not one agent's slip. In the December task logs, 148 of salon's 2,414 `test` calls had no
selection, 320 minutes of running in all; in Nova, 2 of 12, 15 minutes.

The run was of some use: it showed the implementer `UpgradeTests` and `SettledCityTests`, which its
change broke and which it then selected by name. Without it the check would have shown them, for
one more pass through the step.

## Friction

- **The rule against running the whole suite is only words.** Proposed, for every step an agent
  runs; a workflow's checks do not go through the tool and are untouched:
  - Where the project configures `tools.test.selected`, refuse `test` without `select`. The refusal
    says to name the tests added and those the change may have broken, and that the check runs the
    rest. A project that cannot select keeps today's behaviour.
  - Limit how many tests a selection may run, by a figure the project sets under `tools.test`.
    A limit on names (60 today) does not do it: a name matches by part, so `select: ["Tests"]` is
    the whole suite. Salon has to count what the selection matches before it runs it, for instance
    with a listing command the project configures (`dotnet test --list-tests`), and the refusal
    gives the count and the limit.
  - Reword the `select` description and the prompt to say the same.
  - Open: the figure; what the count costs, since listing needs a built project; and whether a call
    runs or is refused where the tests cannot be counted.

  Not yet tracked by a task.
