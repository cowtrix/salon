---
plan: SAL-PL-45
outcome: finished
approved: 2026-12-16T11:10:03Z
ended: 2026-12-17T05:27:11Z
branch: sal/pl-45
into: main
base: 92730db959d0c2c430a3a6dbd2abcd637781d811
tokens: 1472684
budget: 2262427
---

# Plan SAL-PL-45

Finished: its last gate, e, landed in main.

## Steps

- **a** **A gate being checked is under way.** In Salon.Core/PlanView.cs, a gate whose landing's checks run, or wait their turn, is Running until the landing is shown or its checks fail. Test a gate from reached, through checking, to shown, to approved, and one whose landing's checks fail. Update SAL-CN-10.
  Size: small. SAL-TK-514 (125,949 weighted tokens): merged.
- **b** **What each of a plan's checks did.** In Salon.Core, give the page and `salon plan show` one structured view of a plan's latest run of checks: why it runs, the gate, the commit, and each check in order as passed, failed, carried, running, waiting its turn or still to run, with its time, and its output, report and rerun where it has them. Where the log lacks a check's exit code or time, record it in Salon.Engine when the check ends; older logs read without it. Test a landing's run part way, one that failed, one with a carried check, a rerun, and a log written before this step.
  Size: unmarked. SAL-TK-515 (292,405 weighted tokens): merged.
- **c** **The gate draws its checks.** In Components/ and wwwroot/salon.css, draw the view of SAL-PL-45b as a Checks section on a plan and on its gate, made from the parts of StepDetail's Checks section. Show the check that runs with how long it has run, the ones left, and a failed one opened. Keep `PlanDoingLine` as the one line above. Add a scene of a landing part way through its checks, and one whose landing failed a check. Update the page manual's scenes.
  Size: unmarked. SAL-TK-517 (259,317 weighted tokens): merged.
- **d** **`salon plan show` lists the checks.** In Salon.Cli/PlanCheck.cs, list the checks of the plan's latest run, one a line, with their state and time, and say where to read a failed one's output. Update commands.md.
  Size: small. SAL-TK-518 (147,474 weighted tokens): merged.
- **f** **A refused landing says why.** In Salon.Engine/PlanLandings.cs and Salon.Core, record in the plan's log a merge of an approved landing that is refused: what refused it, in a line, and the files of the folder's changes that stand in its way. The plan's state shows it as a stop for the person, saying what clears it, on the page and in `salon plan show`. Salon tries the merge again when the folder no longer holds those changes, and the stop clears once the merge is made. Test, on the simulated repository, a landing refused by an uncommitted change, then made once the change is gone. Update SAL-CN-10.
  Size: unmarked. SAL-TK-521 (605,102 weighted tokens): merged.
- **e** **Gate checks shown.** The person watches a landing being checked on the page and with `salon plan show`, and says whether it reads as well as a task's checks, and reads a landing refused by an uncommitted change.
  Landed 2026-12-17T05:27:11Z.

## Landings

- 2026-12-17T05:27:05Z gate e: approved by cowtrix.
- 2026-12-17T05:27:11Z gate e: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

1,472,684 of 2,262,427 weighted tokens used: 1,430,247 by its tasks, 42,437 by its owner's turns.
- Approved with 2,262,427 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from d2ba92ffb34f to 839b8b427952.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 839b8b427952 to 1502f6e32778.

By task, as each task's log shows it:

- SAL-TK-514: review finding 1.
- SAL-TK-515: review finding 1.
- SAL-TK-517: waited 1, review finding 1.
- SAL-TK-518: review finding 1.
- SAL-TK-521: review finding 1.
