---
plan: SAL-PL-2
outcome: finished
approved: 2026-11-30T15:45:03Z
ended: 2026-12-01T00:43:06Z
branch: sal/pl-2
into: main
base: 4434cfe00e8b0ed9c29280af82a7a24f5cfa9854
tokens: 2248574
budget: 2500000
---

# Plan SAL-PL-2

Finished: its last gate, h, landed in main.

## Steps

- **a** An owner's turn sees its plan's branch: before the turn salon makes a read-only checkout of the plan's branch at its tip in a folder of its own outside the repository, the turn's Read, Glob and Grep are given that folder and not the repository's checkout, the folder is removed after the turn, and the owner's standing text says what it sees; a test has a turn read a file that only the plan's branch holds.
  SAL-TK-93: merged.
- **b** This step defines `IPlanMoves` in `Salon.UI`, what a page may ask to have done to a plan: approve, send back with a note or reject the landing that waits, approve or reject the change that waits, add to the budget, and decline, each giving a `CommandOutcome`; `Salon.Host` implements it with the engine code the `salon plan` commands use, the mock and test hosts refuse each, and tests cover each move and each refusal.
  SAL-TK-94: merged.
- **c** The right-hand column, for a selected plan, offers the moves that apply, using the `IPlanMoves` step b defined and defining no other: Approve, Send back and Reject where a landing waits, with a field for the note or reason; Approve and Reject where a change waits, with its line and its difference shown; Add budget; and Decline behind a confirmation; what the move answered is shown, and a test renders each case.
  SAL-TK-95: merged.
- **d** The owner's sight and the plan's moves land.
  Landed 2026-11-30T22:58:17Z.
- **e** The plan's owner may be talked to from the page: a plan's node may be talked to, `WorldSession.Listener` finds it for the plan and for anything beneath it that has no agent of its own, a message in the bar is said to the owner and the owner is given a turn through `Salon.Host`, the bar's panel shows the owner's conversation, and the note left for the owner is shown read-only on the plan's node; tests cover the listener and a message reaching the owner.
  SAL-TK-96: merged.
- **f** What has gone up is shown where it began: `PlanView` carries each escalation of the plan that stands, with what it is about, who it is now with (the owner, the Desk or the user) and what each agent said in passing it, read as `salon plan show` reads it; the world puts one about a task on that task's node, one about the branch or the budget on the plan's node, and one about a step on that step's node, a node with one that waits on the user is marked as waiting on the user, and the right-hand column shows the passings; tests cover each place.
  SAL-TK-97: merged.
- **g** The conversation in the bar's panel shows how large the agent's context was at its last turn, from the tokens that turn read, and how long a turn under way has run, counting while it runs; both for a Desk, an owner and a task's agent, and neither where the conversation has no turn yet; a test renders each.
  SAL-TK-98: merged.
- **h** The owner on the page, what has gone up, and the chat window's two figures land.
  Landed 2026-12-01T00:43:06Z.

## Landings

- 2026-11-30T22:58:15Z gate d: approved by cowtrix.
- 2026-11-30T22:58:17Z gate d: landed.
- 2026-12-01T00:43:02Z gate h: approved by cowtrix.
- 2026-12-01T00:43:06Z gate h: landed.

## Escalations

- The plan has used 1370870 tokens of its budget of 1000000: 1108034 by its tasks and 262836 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the user.
  The plan's owner passed it up, saying: "1,369,382 of 1,000,000 used with e, f, g unfinished. Tasks averaged about 370k for a–c (my estimate), so I suggest the user adds about 2,000,000: salon plan budget SAL-PL-2 2000000"
  The Desk passed it up, saying: "I added nothing: my 250,000 limit leaves the budget below the 1,370,870 used. Used includes e's task at 382k, now at check with review to come; f and g remain. I estimate 1.2M–1.6M more is needed. Suggest: salon plan budget SAL-PL-2 1600000 (it adds, making 2,600,000)."
- The plan has used 2121794 tokens of its budget of 2000000: 1793078 by its tasks and 328716 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "Plan has used 2,117,662 of 2,000,000 tokens (my earlier estimate was too low). Left: step g, then your gate h. Suggest raising to about 2,800,000 (my estimate): salon plan budget SAL-PL-2 2800000"

## Budget

2,248,574 of 2,500,000 tokens used: 1,919,603 by its tasks, 328,971 by its owner's turns.
- Approved with 1,000,000 by cowtrix.
- 1,000,000 added by cowtrix.
- 500,000 added by the Desk.

## Friction

- The budget was added to.
- The budget was added to by the Desk.
