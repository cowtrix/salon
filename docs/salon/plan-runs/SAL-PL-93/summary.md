---
plan: SAL-PL-93
outcome: landed
approved: 2026-12-27T02:00:24Z
ended: 2026-12-27T05:05:26Z
branch: sal/pl-93
into: main
base: dd3ebbcace3ab82bd19907a1f9b2e6a95bd2cee6
tokens: 2182493
budget: 2449170
---

# Plan SAL-PL-93

Landed: its last gate, e, landed in main. At that landing these waited on the person to be marked done: SAL-PL-93c, SAL-PL-93f.

## Steps

- **a** **An answer settles other questions.** The Desk is offered `withdraw`, which takes the id of one of its own choices and takes it back, through `ForkAnswers.Withdraw`. It refuses an id that is not in its conversation, a choice already answered or withdrawn, and a choice that another checkout's Desk put. A withdrawn choice no longer waits on the person, takes no answer, and none of its options' drafts goes live. The tool's description names both the Desk and a Specialist. `desk.md` and `specialist.md` say that when an answer arrives, the agent looks at its other open questions and choices, withdraws those the answer settles, and says which, citing the answer. The sentence that the Desk cannot withdraw a fork goes from `desk.md`, `Desk.cs` and `page.md`. `server.md`, "The Desk", gains what the Desk's `withdraw` does and refuses, beside what the section says of `withdraw_proposal`. The account quotes each sentence added to a standing text. Tests catch: a withdrawn choice of the Desk that still waits or takes an answer; a Desk taking back another checkout's choice.
  Size: unmarked. SAL-TK-1002 (453,045 weighted tokens): merged.
- **b** **Settled questions are taken back.** The person merges the Desk's `withdraw` and the standing texts' rule for the Desk and a Specialist: when an answer arrives, take back what it settles and say which. The account quotes the new sentences word for word. The gate lands whatever the plan's branch holds then.
  Landed 2026-12-27T03:43:32Z.
- **c** **Try settling two choices.** Install the landed build and start the server again. Ask the Desk to put two choices to you, one asking which of two colours to use and one asking whether to use blue. Answer the first with a colour. At its next turn the Desk should take back the second, say which it took back and cite your answer, and the second should no longer wait on you. If it leaves the second open, or takes back one your answer did not settle, record that with Fail step.
  Not done.
- **d** **A Specialist's wait is recorded.** A Specialist gets the tool `wait_on_task`, which takes a task's address and records that it waits on that task, or with `drop` takes the wait back. It refuses any agent but a Specialist, an address that names no task, and a task already merged or ended without merging, saying which. The wait ends when the task merges, or ends without merging: declined, given up or finished with nothing approved. The end gives the Specialist a turn that names the task and says which way it ended, also for a task it did not start. It is heard by a listener `salon:waits` that is always on and that no definition or edit can name. One end gives one reason: where `salon:own-tasks` hears it in the same look, nothing is added. The Specialist's node names the tasks in its tip and in the name read aloud. The Status tab of its right-hand column lists them under "Waits on", each selecting its task. Neither shows a task that has ended, also while the Specialist is paused. `layout.md`, "The page", keeps the sign on a mark, the count on a repository and the group in the list for what waits on the person, so a wait on a task has none of the three. `layout.md`, "The plane", says "A mark's tip gives the whole name": the tip still gives the name whole, and the step adds beside that line that a Specialist's tip also names the tasks it waits on. `specialist.md` says that a Specialist that waits records on what, not only in prose: an open question or choice, a proposal, a change asked of an owner, or a wait on a task. A made-up Specialist that waits lets `look` show both places. The step updates "The plane" and "The right-hand column" of `layout.md`, `server.md` ("Listeners", "What a Specialist hears") and `page.md`. The account quotes the new sentences of `specialist.md` and `layout.md` and the tool's description. Tests catch: a wait on an ended task that still shows or gives no turn; a wait on another's task that gives no turn; its own task's landing told twice; a wait counted as waiting on the person.
  Size: large. SAL-TK-1003 (1,036,677 weighted tokens): merged.
- **g** **A withdrawn choice is no way to act.** In a Desk's turn that an escalation, a gate or a Specialist gave, a choice or a proposal that the Desk puts and withdraws in that same turn no longer counts as a way for the person to act. Where the turn leaves no other, salon warns the Desk as it does where the turn offered nothing. A withdrawal of one put in an earlier turn takes nothing off the count. Withdrawn drafts are counted this way already. Tests catch: a turn whose only choice, or only proposal, was withdrawn in it and that leaves no gap; a withdrawal of an earlier turn's choice that hides an act the turn did offer.
  Size: unmarked. SAL-TK-1012 (153,881 weighted tokens): merged.
- **e** **Waits on tasks are shown.** The person merges a Specialist's recorded wait: the tool, the turn its end gives, and the node's tip and Status tab that name the task, with no waiting sign or count. The gate also lands SAL-PL-93g, where the gate before it did not. The gate lands whatever the plan's branch holds then.
  Landed 2026-12-27T05:05:26Z.
- **f** **Try a recorded wait.** Install the landed build and start the server again. While a task that your Specialist did not start is running, tell the Specialist to record a wait on it, by its address. Its node's tip and its Status tab should name the task. Recording the wait should put no waiting sign on the node and add nothing to the repository's count. Then land or decline the task. The Specialist should take one turn that names the task and how it ended, and the wait should be gone from both places. Record any other result with Fail step.
  Not done.

## Landings

- 2026-12-27T03:18:58Z gate b: checks at 1eaa4c41df9c. Carried, not run there: 'build' passed at 1eaa4c41df9c (0 paths changed since); 'test' passed at 1eaa4c41df9c (0 paths changed since).
- 2026-12-27T03:43:04Z gate b: approved by cowtrix.
- 2026-12-27T03:43:32Z gate b: landed.
- 2026-12-27T04:27:51Z gate e: checks at dc2db9ae3d03. Carried, not run there: 'build' passed at dc2db9ae3d03 (0 paths changed since); 'test' passed at dc2db9ae3d03 (0 paths changed since).
- 2026-12-27T05:04:12Z gate e: approved by cowtrix.
- 2026-12-27T05:04:51Z gate e: checks at 208cf29e3dee. No check was run there. Carried: 'build' passed at dc2db9ae3d03 (5 paths changed since); 'test' passed at dc2db9ae3d03 (5 paths changed since); 'process' passed at dc2db9ae3d03 (5 paths changed since).
- 2026-12-27T05:05:26Z gate e: landed.

## Carried after taking in

- 2026-12-27T05:04:30Z checks at 208cf29e3dee. No check was run there. Carried: 'build' passed at dc2db9ae3d03 (5 paths changed since); 'test' passed at dc2db9ae3d03 (5 paths changed since).

## Carried after a task's merge

- 2026-12-27T02:18:19Z checks of task 20261227-1303-reviewed's merge at 3eb08bb21486. No check was run there. Carried: 'build' passed at 915d2d471277 in task 20261227-1303-reviewed's check step (2 paths changed since); 'test' passed at 915d2d471277 in task 20261227-1303-reviewed's check step (2 paths changed since).
- 2026-12-27T04:00:22Z checks of task 20261227-1444-reviewed's merge at 7f2deea33dc4. No check was run there. Carried: 'build' passed at 9074f77442d1 in task 20261227-1444-reviewed's check step (2 paths changed since); 'test' passed at 9074f77442d1 in task 20261227-1444-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-27T02:18:55Z change 1 proposed: The Desk can now put a choice and withdraw it in one turn; salon still counts it as something you can act on, so the Desk is not warned that it left you nothing.
  - Added: - [ ] [[g]] {after a} **A withdrawn choice is no way to act.** In a Desk's turn that an escalation, a gate or a Specialist gave, a choice or a proposal that the Desk puts and withdraws in that same turn no longer counts as a way for the person to act. Where the turn leaves no other, salon warns the Desk as it does where the turn offered nothing. A withdrawal of one put in an earlier turn takes nothing off the count. Withdrawn drafts are counted this way already. Tests catch: a turn whose only choice, or only proposal, was withdrawn in it and that leaves no gap; a withdrawal of an earlier turn's choice that hides an act the turn did offer. - Files: `src/Salon.Core/Conversation.cs`, `tests/Salon.Core.Tests/ConversationTests.cs` - Same file: `SAL-PL-93d` lists `tests/**` for tests of a Specialist's wait, and does not change what `ConversationTests.cs` says of ways to act.
  - Changed e, which was: - [ ] [[e]] {after d; gate} **Waits on tasks are shown.** The person merges a Specialist's recorded wait: the tool, the turn its end gives, and the node's tip and Status tab that name the task, with no waiting sign or count. The gate lands whatever the plan's branch holds then. - Read: account of SAL-PL-93d - Read: `docs/salon/styles/layout.md`, "The right-hand column"
  - and would be: - [ ] [[e]] {after d, g; gate} **Waits on tasks are shown.** The person merges a Specialist's recorded wait: the tool, the turn its end gives, and the node's tip and Status tab that name the task, with no waiting sign or count. The gate also lands SAL-PL-93g, where the gate before it did not. The gate lands whatever the plan's branch holds then. - Read: account of SAL-PL-93d - Read: account of SAL-PL-93g - Read: `docs/salon/styles/layout.md`, "The right-hand column"
- 2026-12-27T02:29:30Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

2,182,493 of 2,449,170 weighted tokens used: 1,643,603 by its tasks, 538,890 by its owner's turns.
- Approved with 2,449,170 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-1002: review finding 1.
- SAL-TK-1003: refused 2, waited 1, review finding 1, said 1.
- SAL-TK-1012: refused 2.

Said by agents, in their own words:

- SAL-TK-1003 implement attempt 1:
  > The test tool answered "The run passed" (exit code 1) for a selection that included UI tests, although Salon.UI.Tests had failed to compile: it listed only the projects that ran. It took three further calls and reading the raw log to find the compile error. Reporting a build error as a failed run would have spared it.
