# Mends from the first plan salon ran

Faults the trial of `SAL-PL-1` showed, mended in the repository's branch while the plan
waits at its gate. By hand.

## What was asked

"Yes, run the process tier on the plan's branch, and then fix up what we can in our
own." (the human, 2026-12-01)

## What was done

- The process tier was run on `sal/pl-1` at `039986f`, in a worktree of its own: 1,011
  passed, none failed. Step b's two tests, which no check of the plan had run, are
  among them.
- A check that failed on the branch before a mend was merged no longer goes up for an
  hour after that merge, in which the checks run again end it or fail anew.
- `salon plan show` names each task of the plan under way.
- The owner is told the last 1,500 characters a failing check printed.
- `salon.json` names `process` as a landing check: `"landing": ["build", "test",
  "process"]`.
- `plan_execution_plan.md` has a section on the trial.

## Checks

- `dotnet build`: clean.
- First tier: 5,436 passed, none failed.
- Process tier, at `97b643b`: 1,059 passed, 1 failed, which passed three times of
  three when run again alone. It is `ToolProcessTests.A_command_gives_its_exit_code_and_both_streams`:
  a command's error output was not read within the two seconds salon gives after the
  command exits. This change does not touch that code.
- Verifier (a different model, read-only): see below.

## What the verifier found

Refused twice, the second time for one sentence.

- First reading: the mend of the pass-up held an escalation only while the mend's own
  task ran its checks, so a landing's checks, which the server runs after, still let
  it go up; and a hold while the server owed checks could keep one from ever reaching
  the user. Both true. The mend was written again as one rule with an hour's bound.
  The rest it verified.
- Second reading: the code holds in all three cases. One sentence of `CLAUDE.md` said
  the escalation does not go up in that hour, where the owner's own `pass_up` still
  sends it. Reworded since and not read a third time. Two small gaps it named are in
  the plan's Known and left.

## Friction

- With the machine loaded by the process tier itself, two seconds was not long enough
  to read the end of a command's output. A check's result is not affected, only how
  much of what it printed is kept.
- The trial found in 23 minutes what nine slices of simulated tests had not: an
  escalation passed up between a mend's merge and its checks.
- The Desk raised before approval that step b's test would be process tier and so not
  run. It was right, and the author had not seen it.
- A gate's checks were only as good as `salon.json` made them, and the edit that named
  the process tier had been allowed and not made.
