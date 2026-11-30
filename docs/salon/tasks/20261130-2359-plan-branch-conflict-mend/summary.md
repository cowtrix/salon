# Plan execution: a conflict with the repository's branch, and its mend

2026-11-30. By hand, in the session that built the taking in. The human: "Let's continue".

## What was done

Step B6 of `plans/plan_execution_plan.md`, for the one merge of a branch that exists:
taking the repository's branch in before a step is dispatched.

- `BranchConflicted` is a new event of a plan's log. `PlanState.Conflict` stands until the
  plan's branch is recorded as having taken the repository's in, and `PlanSchedule.Ready`
  gives nothing while it does.
- `IRepository.MergeMarked` makes a merge commit of two commits that conflict, the files in
  conflict holding both sides between marks. No branch moves and nothing is checked out.
- A mend is a task of a plan for no step: `salon task <workflow> --mend SAL-PL-1`. Its
  branch is cut at that commit. One that would end approved with a mark left escalates.
- `PlanScheduler` gives one mend for a conflict, and nothing else of the plan while a mend
  runs. When the plan's branch holds what conflicted, by a mend or by hand, it has that
  recorded, and the checks are owed and run as after any taking in.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and
what is known and left.

## Not done

- The owner is to dispatch the mend (E4). Until there is one the server does.
- The conflict reaches nobody: it shows in the plan's log, and in a task once a mend runs.
- The merges of a landing (L2, L6), and a mend for a branch that fails its checks.
- `design.md` says none of this yet. Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,261 passed, none failed. One run before it had a single
  failure in `Salon.UI.Tests.PlaneModuleTests`, which passed alone and in the next full run.
- Process tier: 1,058 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  as before this work. That run was before the verifier's two small mends (a mend whose
  marks cannot be read is refused; one assertion of the server's test). After them the
  first tier and the seven tests of `PlanRunnerTests` were run again and passed; the whole
  process tier was not.
- The verifier was read-only and on another model (Opus; the author was Fable). It passed
  the step at the first reading and found two sentences untrue as written, both mended.

## Friction

- "Salon begins the merge in the worktree" read literally means a merge under way in a
  checkout, which the driver's commits, diffs and scope checks know nothing of. A merge
  commit with the marks in its files gives the author the same files and leaves the driver
  alone. It is the author's choice and the plan says so.
- The step's sentence names an escalation, and nothing yet carries one to anybody. As with
  B4 and B5 the server does what the owner will, and the note says what waits for E.
- A test with git committed everything on the plan's branch, the plan's log with it, since
  the test repository does not ignore `plan-runs`. Switching back took the log away and the
  server found no plan. It cost two runs to see.
- Listing the orders of events before writing the fold, as B5's refusals taught, was worth
  it: the verifier found no order that stalls or starts a step wrongly.
