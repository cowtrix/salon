---
plan: SAL-PL-47
outcome: finished
approved: 2026-12-17T06:37:49Z
ended: 2026-12-17T13:39:06Z
branch: sal/pl-47
into: main
base: 9c0b8e4e68b650ae80ad796e5515ef392bd69bc9
tokens: 6855052
budget: 7636568
---

# Plan SAL-PL-47

Finished: its last gate, j, landed in main.

## Steps

- **a** **A Specialist asks and chooses.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp give a Specialist `ask` and `choose`, recorded in its conversation as the Desk's forks are, with the sources it cites. An answer is told to it at its next turn and gives it a turn. Its standing text says to put a question or a choice this way and never as prose, and to read the code first: what is built is settled there, and only what the project should do goes to the person. Test a question and a fork asked, answered and told, an answer given during a turn, and a fork withdrawn. Update manual/server.md.
  Size: large. SAL-TK-526 (667,341 weighted tokens): merged.
- **b** **The bar carries a Specialist's questions.** In Salon.Host, Salon.UI and Salon.Mock show a Specialist's open questions and forks in the chat bar's conversation with it, answered in place as the Desk's forks are. The column says one waits and points to the bar, and holds no question. Add a scene of a Specialist with a question and a fork. Update manual/page.md.
  Size: large. SAL-TK-529 (732,585 weighted tokens): merged.
- **c** **A Specialist proposes a plan.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp let a Specialist propose a task of the `plan` workflow, recorded and shown in the bar as the Desk's proposals are, which the person approves, changes or declines. The plan's brief carries `Specialist: <name>`. Refuse any other workflow. Its standing text says that work spanning several tasks goes into a plan it proposes, not a chain of its own tasks, and no longer asks the person to have the Desk commission a plan. Test a proposal approved, declined and refused for another workflow, and that the plan's line reaches the Specialist. Update manual/server.md.
  Size: unmarked. SAL-TK-530 (694,016 weighted tokens): merged.
- **d** **A Specialist raises a gap to the Desk.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp let `pass_up` take a matter the Specialist raises itself, with no task, which reaches the Desk's conversation as passed by that Specialist and gives the Desk a turn. Update the standing text's "Gaps". Test a gap raised, its arrival at the Desk, and a gap raised while the Desk's turn runs. Update SAL-CN-3 and manual/server.md.
  Size: unmarked. SAL-TK-531 (638,857 weighted tokens): merged.
- **e** **Workflows and sources are told.** In Salon.Core and Salon.Engine tell a Specialist's session what each granted workflow is, built in or a file, and where it writes within the grant; and, at each turn, the commit of the checked-out branch and each source's last change. Its standing text says to survey a source's claims before dispatching work on it, and to size a task so that one gate can judge it. Test a built-in and a file workflow, and sources changed between turns. Update manual/server.md.
  Size: unmarked. SAL-TK-532 (1,301,629 weighted tokens): merged.
- **f** **Specialists ask in place.** The person reads a Specialist's question and fork in the bar, answers them, approves or declines a proposed plan, and sees a raised gap at the Desk.
  Landed 2026-12-17T10:22:04Z.
- **g** **A draft checks its definition.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp give the `specialist` workflow's author and reviewer a tool that runs the check landing applies to the draft in the working copy, and says what it refuses. Test a draft that passes and one refused, as landing would refuse it. Update manual/workflows.md.
  Size: small. SAL-TK-533 (676,148 weighted tokens): merged.
- **h** **A failed turn is retried from the page.** In Salon.Host, Salon.UI, Salon.Mock and Salon.Cli offer Retry on a Specialist whose last turn failed, through the server's Specialist moves, and show the failure's reason in a line. `salon specialist show` gives that line, and says how the Specialist stands when nothing failed. Keep the recorded problem whole for whoever reads the log. Add a scene of a failed turn. Update manual/page.md and manual/server.md.
  Size: unmarked. SAL-TK-534 (1,669,179 weighted tokens): merged.
- **i** **The example is a jurisdiction.** In manual/server.md, make the example definition and the Migration trial's setup a jurisdiction, such as all of `docs/plan/**`, with the record's place named in `progress`, and the first job given as the message at activation.
  Size: small. SAL-TK-535 (397,712 weighted tokens): merged.
- **j** **Specialists can be run from the page.** The person retries a failed turn from the page, reads the example, and sees a draft's check catch what landing would refuse.
  Landed 2026-12-17T13:39:06Z.

## Landings

- 2026-12-17T10:21:54Z gate f: approved by cowtrix.
- 2026-12-17T10:22:04Z gate f: landed.
- 2026-12-17T13:39:00Z gate j: approved by cowtrix.
- 2026-12-17T13:39:06Z gate j: landed.

## Escalations

- The plan has used 6221571 weighted tokens of its budget of 6109255: 6147415 by its tasks and 74156 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "Budget of 6109255 is used up (6220539). SAL-TK-534 (step h) is retrying after review loop limit; steps h, i and gate j cannot finish until the budget is raised."

## Budget

6,855,052 of 7,636,568 weighted tokens used: 6,777,467 by its tasks, 77,585 by its owner's turns.
- Approved with 6,109,255 weighted tokens by cowtrix.
- 1,527,313 weighted tokens added by the Desk.

## Friction

- The budget was added to by the Desk.

By task, as each task's log shows it:

- SAL-TK-526: review finding 1.
- SAL-TK-529: refused 1, review finding 1.
- SAL-TK-530: refused 1, review finding 1.
- SAL-TK-531: nothing new 1, review finding 1.
- SAL-TK-532: refused 1, went round 3, nothing new 4, waited 1, stopped 1, review finding 1.
- SAL-TK-533: refused 1, nothing new 2, review finding 1.
- SAL-TK-534: refused 5, went round 3, nothing new 1, waited 1, stopped 1, review finding 1.
- SAL-TK-535: review finding 1.
