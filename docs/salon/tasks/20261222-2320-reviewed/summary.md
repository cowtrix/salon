---
task: 20261222-2320-reviewed
address: SAL-TK-681
workflow: reviewed
stopped: escalated
started: 2026-12-22T12:20:22Z
ended: 2026-12-22T12:21:49Z
branch: sal/tk-681
base: 622caaa8603c9ace7c97acb3051de57001ad837c
tokens: 0
by-model: none
budget: 0
---

# Task 20261222-2320-reviewed

## Task

> # An agent's `test` call must name its tests, and may not run more than the project's limit
>
> The person asked on 2026-12-22: an implementer should run targeted tests and leave the whole suite to the check step,
> and salon should block a call that would run more than some number of tests at once. The evidence and the proposal are
> in `docs/salon/tasks/20261222-2310-implementer-runs-whole-suite/summary.md`. Read it first.
>
> ## Settled
>
> 1. **A call without names is refused** where the project configures `tools.test.selected`, for every step an agent runs.
>    The refusal says what to do: name the tests added and those the change may have broken; the workflow's check runs the
>    rest. A project that configures no selection keeps today's behaviour. A workflow's checks, and salon's own reruns of
>    a check, are not touched.
> 2. **A limit on how many tests one call runs**, set by the project under `tools.test` in `salon.json`, with no limit
>    where it is unset. It counts tests, not names: a name matches by part, so `select: ["Tests"]` can be the whole suite.
>    Salon counts what the final selection matches (after `within`, and with `everyTier`) before running it, by a listing
>    command the project configures, and refuses a call over the limit with the count, the limit and what to do.
>    The configuration is validated as the other `tools.test` values are, and a limit without a listing command is refused.
> 3. **The words agree.** The `test` tool's description and its `select` parameter in `McpToolServer.cs`, and the text in
>    `PromptBuilder.cs`, no longer offer the whole suite where it would be refused, and name the limit where one is set.
>
> ## To work out
>
> - How the listing command is written and its output read, so that it suits `dotnet test --list-tests` and is not tied to
>   it. Listing needs a built project: find what it costs and avoid building twice where that is simple. The listing must
>   obey the machine's queue as a run does, if it builds.
> - Where the tests cannot be counted (the build fails, or the output is not understood): the choice is between running
>   the selection and refusing it. Prefer running it and saying in the answer that it was not counted, since a failed
>   build is reported by the run itself. Do otherwise only with a reason in your account.
> - Parameterised tests may list once or once for each case. Say in the manual which is counted.
>
> ## Also
>
> - Update the part of `docs/salon/manual/workflows.md` that describes `test`, `select` and `within`, and any concept that
>   says what a step may run.
> - This repository's `docs/salon/salon.json` is protected. Do not write it: give in your report, as a follow-up, the
>   exact lines for this repository and for project-nova (whose test command is
>   `tools\salon\check.cmd test --filter {selection}`, and whose limit is to be 300). If that script would have to
>   change for listing, say how; it is in the other repository.
> - Tests cover the refusal without names, a project without selection still running everything, a broad name over the
>   limit refused, a selection within it run, an uncountable selection, and that checks still run the whole suite.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|

## Escalations

- implement: Stopped while it ran, by cowtrix.

## What the human did

- declined the task: Started with a write scope that leaves out the manual; replaced by a task that has it.

## Friction

- stopped: implement: escalated: "Stopped while it ran, by cowtrix."
- waited: implement: the escalation stood under a minute until it was acted on
