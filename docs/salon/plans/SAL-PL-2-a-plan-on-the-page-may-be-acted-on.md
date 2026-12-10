# A plan on the page may be acted on

The second plan salon runs for itself. It follows `SAL-PL-1`, which put an approved plan
on the page read-only. This one gives the plan's owner sight of its branch, puts the
user's moves on the plan's node, lets the owner be talked to there, and shows what has
gone up where it began. It is G2, G3 and E6 of `done/plan_execution_plan.md`, and two things
the first trial showed.

"When salon completes, see if you can move it on to the next tasks" (the human,
2026-12-01).

Territory: src/**, tests/**
Budget: 1,000,000

## Why each part

- **The owner's sight.** In `SAL-PL-1` the owner said "I couldn't read the merged
  `PlanView` from the plan's branch", and briefed two steps to define the same type.
  Its Read, Glob and Grep see the repository's checkout, which is not the plan's
  branch.
- **The moves.** Everything the user decides about a plan is a `salon plan` command
  today (`src/Salon.Cli/PlanCheck.cs`). The page shows the plan and offers nothing.
- **Talking to the owner.** `salon plan owner <address> <text>` does it. The bar on the
  page talks to a Desk or a task's agent, not to an owner.
- **What has gone up.** `salon plan show` says what is with the Desk or waits on the
  user, with what each agent said. The page does not.
- **The chat window.** "We should note two pieces of missing data in our chat window -
  no context size, and no duration during thinking." (the human, 2026-12-01)

## What is there already

- `PlanView` (`src/Salon.Core/PlanView.cs`), `ITaskFeed.Plans`, and `NodeKind.Plan` and
  `NodeKind.PlanStep` in `WorldView.Of` (`src/Salon.Core/WorldView.cs`), from
  `SAL-PL-1`. The pair of a repository and its plan is `RepositoryPlan`, in
  `Salon.Core`: there is one, and nothing defines another.
- The engine behind each command: `PlanLandings` (approve, revise, reject),
  `PlanChanges` (approve, reject), `PlanDeclines`, `PlanBudgets`, in
  `src/Salon.Engine`. `PlanCheck` in `src/Salon.Cli` shows how each is called and
  what it prints.
- `ITaskCommands` (`src/Salon.UI`) is what a page may ask to have done to a task, and
  `Salon.Host` implements it. `IPlanCommands` (`src/Salon.Host/PlanRunner.cs`) is what
  the server does for a plan by itself, and has `OwnerTurnAsync`.
- `OwnerRoom` (`src/Salon.Engine`) runs an owner's turn; `ClaudeCommand.ConversationTools`
  gives a conversation Read, Glob and Grep.
- `WorldSession.Listener` (`src/Salon.UI/WorldSession.cs`) is who a message in the bar
  goes to; `World/ConversationView.razor` draws a conversation; `World/WorldColumn.razor`
  is the right-hand column.
- `PlanEscalations.Current` and `PlanState.Passes` are what `salon plan show` reads for
  what has gone up.

## Bounds

- `Salon.Core` does no I/O, and `Salon.Core` and `Salon.Engine` name nothing of Claude
  Code.
- Nothing outside `Salon.UI/Plane/` knows where anything is drawn. The plane is not
  asked to draw any of this well, only not to fail.
- A page does nothing itself: it asks through an interface in `Salon.UI`, and
  `Salon.Host` does it with the same engine code the command uses, so the page and
  the command cannot differ.
- Labels on the page are short and usual: Approve, Send back, Reject, Decline. What
  needs explaining is behind a disclosure, not in a paragraph.
- A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
- Where two steps here share a type, the line of one says it defines it and the line
  of the other says it uses it. Hold to that in the briefs.

## Steps

- [x] [[a]] An owner's turn sees its plan's branch: before the turn salon makes a read-only checkout of the plan's branch at its tip in a folder of its own outside the repository, the turn's Read, Glob and Grep are given that folder and not the repository's checkout, the folder is removed after the turn, and the owner's standing text says what it sees; a test has a turn read a file that only the plan's branch holds.
- [x] [[b]] {after SAL-PL-1e} This step defines `IPlanMoves` in `Salon.UI`, what a page may ask to have done to a plan: approve, send back with a note or reject the landing that waits, approve or reject the change that waits, add to the budget, and decline, each giving a `CommandOutcome`; `Salon.Host` implements it with the engine code the `salon plan` commands use, the mock and test hosts refuse each, and tests cover each move and each refusal.
- [x] [[c]] {after b} The right-hand column, for a selected plan, offers the moves that apply, using the `IPlanMoves` step b defined and defining no other: Approve, Send back and Reject where a landing waits, with a field for the note or reason; Approve and Reject where a change waits, with its line and its difference shown; Add budget; and Decline behind a confirmation; what the move answered is shown, and a test renders each case.
- [x] [[d]] {after a, c; gate} The owner's sight and the plan's moves land.
- [x] [[e]] {after d} The plan's owner may be talked to from the page: a plan's node may be talked to, `WorldSession.Listener` finds it for the plan and for anything beneath it that has no agent of its own, a message in the bar is said to the owner and the owner is given a turn through `Salon.Host`, the bar's panel shows the owner's conversation, and the note left for the owner is shown read-only on the plan's node; tests cover the listener and a message reaching the owner.
- [x] [[f]] {after e} What has gone up is shown where it began: `PlanView` carries each escalation of the plan that stands, with what it is about, who it is now with (the owner, the Desk or the user) and what each agent said in passing it, read as `salon plan show` reads it; the world puts one about a task on that task's node, one about the branch or the budget on the plan's node, and one about a step on that step's node, a node with one that waits on the user is marked as waiting on the user, and the right-hand column shows the passings; tests cover each place.
- [x] [[g]] {after f} The conversation in the bar's panel shows how large the agent's context was at its last turn, from the tokens that turn read, and how long a turn under way has run, counting while it runs; both for a Desk, an owner and a task's agent, and neither where the conversation has no turn yet; a test renders each.
- [x] [[h]] {after g; gate} The owner on the page, what has gone up, and the chat window's two figures land.
