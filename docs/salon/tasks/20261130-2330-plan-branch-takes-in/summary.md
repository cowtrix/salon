# Plan execution: the plan's branch takes the repository's branch in

2026-11-30. By hand, in the session that built the server's starting of steps. The human:
"Let's continue with b5".

## What was done

Step B5 of `plans/plan_execution_plan.md`, for the one of its three moments that exists.

- `BranchTookIn` is a new event of a plan's log. `PlanState.Owed` is the commit whose
  checks are not yet recorded, and `PlanSchedule.Ready` gives nothing while it is set.
- `PlanBranches` (`Salon.Engine`) merges the repository's branch into the plan's branch
  under the plan's lock, with nothing checked out, and runs every check of `salon.json`
  on the result in a working copy of its own.
- `PlanScheduler` has the branch taken in when a step would start and the repository's
  branch has moved, and gives no step of that plan until the checks are recorded.
- `PlanRunner` runs the owed checks apart from the starting, one run for a plan at a
  time, with the machine's resource queue.
- `Driver`'s running of one check moved to `CheckRuns`, so the server runs a check the
  same way a task does.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and
what is known and left.

## Not done

- The two moments of a landing: L2 and L6 call the same merge and checks.
- A merge that conflicts is only not made: B6.
- `design.md` says none of this yet. Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,247 passed, none failed, on the final code.
- Process tier, on the final code: 1,054 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  which expects a list of tools without `fetch` and is from an earlier merged task.
- Verifiers were read-only and on another model (Opus; the author was Fable). Four
  refused the step and the fifth passed it.

## Friction

- The step names three moments and two of them belong to steps not yet built. It was
  built for one and the step's note says so, as B4's did for the owner's brief.
- A step after a task waited for that task's merge in the plan's branch, and the plan's
  branch took the repository's branch in only when a step was ready: neither could go
  first. An existing test showed it as soon as it ran.
- The first verifier refused the step. A plan approved on a branch since deleted would
  have stopped for good, where before this step it went on: the new code resolved that
  branch inside a catch that says nothing. A failing check of a taking in could be thrown
  away as overtaken by a task's passing checks, which may be fewer. A failed taking in
  could never be mended, since nothing is taken in while an escalation stands. None of
  these had a test, and each was a question of what happens next that I had not asked.
- Three more refusals followed, all about one thing: a task's checks and the checks of
  a taking in were folded into one escalation, and each mend to the rule for one order
  of the two records broke another order. The fourth verifier's remark that the fold
  could not get it right from one field was the mend: two fields, each with its own
  rule. I should have listed the orders myself after the second refusal and not
  patched the case in front of me.
- Each round cost a run of the process tier, which was out of date before it ended.
- The simulated repository has no ignore rules, so "nothing in the checkout changed" is
  tested as the same status before and after, not as an empty one.
