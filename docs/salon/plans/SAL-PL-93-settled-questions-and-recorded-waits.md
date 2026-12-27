# The Desk and Specialists: settled questions and recorded waits

An agent takes back a question that an answer has settled, and a Specialist records which task it
waits on. The plan takes over two unbuilt steps, `SAL-PL-86p` and `SAL-PL-86s`, because
`SAL-PL-86` has no letter left for the trial its `SAL-PL-86w` needs.

**Approving this plan lets both steps start.** Neither waits on the other or on any step of
`SAL-PL-86`, so `SAL-PL-86z` does not hold them. You can drop either step, with its gate and trial.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Tools.Mcp/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/manual/server.md, docs/salon/manual/page.md, docs/salon/styles/layout.md, docs/salon/concepts/**

Display title: What agents still wait on

Icon: 🔖

## What is there already

Questions and choices:

- A Desk asks with `choose` alone, which records a choice (a fork). A Specialist has `ask` and
  `choose`.
- `ForkAnswers.Withdraw` (`src/Salon.Engine/ForkAnswers.cs`) takes back a choice of one
  conversation that is neither answered nor withdrawn. A withdrawn one no longer counts as
  waiting. Only `SpecialistRoom` calls it, for the tool `withdraw` (`SpecialistAgent.Withdraw`).
- `Desk.Tools` has `withdraw_proposal` and `withdraw_draft`, and nothing for the Desk's own
  choices. `desk.md` says "You cannot withdraw a fork", as do comments in `Desk.cs` and a sentence
  of `page.md`.
- The Desk's conversation is shared by checkouts. `ProposalAnswers.Withdraw` refuses a proposal
  that another checkout's Desk put. `ForkAnswers.Withdraw` makes no such check, and each choice
  records its checkout.
- The description of `withdraw` in `McpToolServer` says it is for a Specialist.
- `specialist.md` says to take back a question whose answer is no longer needed. Neither
  standing text says to look at other questions when an answer arrives.

Waits of a Specialist:

- The listener `salon:own-tasks` (`SpecialistListening`) gives a turn when a task the
  Specialist started lands, is declined or needs help. A `task-` event of any other task is heard
  by no listener, and `SpecialistEvents` reads such a task's log once and skips it from then on.
- What waits for a Specialist's turns is its `SpecialistInbox`. `OwnerNews.SpecialistTurnsDue`
  looks every few seconds, for each active Specialist that is not paused, and starts a turn.
- Nothing records a wait. The node and the Status tab show the Specialist's tasks and why it
  will take a turn, not what it waits on.
- `NodeTips.Of` (`src/Salon.UI/NodeTips.cs`) already gives a node's tip a "Waits on" row.
- `RetryWaits` and `ProposalWaits` judge a task ended by `TaskState.IsMerged` and
  `TaskState.EndedUnmerged`.

What changed since the two steps were written:

- `SAL-PL-86h` gave `desk.md` and `specialist.md` new rules, none about settled questions.
- `SAL-PL-86r` added the event `definition-changed` and the listener `salon:definition`.
- `SAL-PL-88` gave a Specialist `ask_change`, a request for a change to a running plan. It is
  one more thing a Specialist may wait on.
- The old file lists missed `McpToolServer` for both steps, `ForkAnswers.cs` and the Desk's tool
  list test for the first, and the inbox, listening, picture and world-view files for the second.
  `WaitRule.cs` and `SpecialistListeners.cs` need no change.

## Decided

- The person said of frictions (2026-12-18): "The fix is tracked by a plan step or a task."
- The person, 2026-12-25: the person wants to drop single steps when approving. No step rests on
  another unless it must.
- The person, 2026-12-25: the steps must not stand in two places.
- The request for this plan (`SAL-TK-999`, 2026-12-27): it keeps what the two lines ask, or says
  what it leaves out and why.

## The author's choices

Nothing that the two old lines ask is left out.

- **The Desk's tool keeps the name `withdraw`** and refuses another checkout's choice, as
  `withdraw_proposal` does.
- **Lands means what `task-landed` means.** A wait ends when the task merges; a plan's task
  merges into the plan's branch. It also ends when the task ends without merging.
- **A wait can be taken back**, with the same tool. Without that, a wait that no longer matters
  would show until the task ended.
- **A wait is kept in the `SpecialistInbox`**, so that it ends and its reason is added in one
  write.
- **The node says it in its tip and the name read aloud.** Only a node's name is written under
  its mark.
- **Two human steps.** Checks use a fake model. Only a trial shows that the real Desk withdraws a
  settled choice, and that a running server turns a landing into a Specialist's turn.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-1002} **An answer settles other questions.** The Desk is offered `withdraw`, which takes the id of one of its own choices and takes it back, through `ForkAnswers.Withdraw`. It refuses an id that is not in its conversation, a choice already answered or withdrawn, and a choice that another checkout's Desk put. A withdrawn choice no longer waits on the person, takes no answer, and none of its options' drafts goes live. The tool's description names both the Desk and a Specialist. `desk.md` and `specialist.md` say that when an answer arrives, the agent looks at its other open questions and choices, withdraws those the answer settles, and says which, citing the answer. The sentence that the Desk cannot withdraw a fork goes from `desk.md`, `Desk.cs` and `page.md`. `server.md`, "The Desk", gains what the Desk's `withdraw` does and refuses, beside what the section says of `withdraw_proposal`. The account quotes each sentence added to a standing text. Tests catch: a withdrawn choice of the Desk that still waits or takes an answer; a Desk taking back another checkout's choice.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/ForkAnswers.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Engine.Tests/DeskForkWithdrawTests.cs`, `tests/Salon.Core.Tests/DeskTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-93d` adds its own tool and sentences to `McpToolServer.cs`, `specialist.md`, `server.md` and `page.md`.
  - Same file: `SAL-PL-91m`, `SAL-PL-91n`, `SAL-PL-91p`, `SAL-PL-91q` and `SAL-PL-91r` add feedback's tools, reading and sentences to `Desk.cs`, `DeskRoom.cs`, `McpToolServer.cs`, the standing texts, `DeskTests.cs` and `server.md`.
  - Same file: `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-91g` and `SAL-PL-91h` write other parts of `page.md`. `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-89k`, `SAL-PL-89m`, `SAL-PL-89n`, `SAL-PL-89q` and `SAL-PL-91h` write other parts of `server.md`.
- [x] [[b]] {after a; gate} **Settled questions are taken back.** The person merges the Desk's `withdraw` and the standing texts' rule for the Desk and a Specialist: when an answer arrives, take back what it settles and say which. The account quotes the new sentences word for word. The gate lands whatever the plan's branch holds then.
  - Read: account of SAL-PL-93a
- [ ] [[c]] {after b; human} **Try settling two choices.** Install the landed build and start the server again. Ask the Desk to put two choices to you, one asking which of two colours to use and one asking whether to use blue. Answer the first with a colour. At its next turn the Desk should take back the second, say which it took back and cite your answer, and the second should no longer wait on you. If it leaves the second open, or takes back one your answer did not settle, record that with Fail step.
- [x] [[d]] {by SAL-TK-1003; large} **A Specialist's wait is recorded.** A Specialist gets the tool `wait_on_task`, which takes a task's address and records that it waits on that task, or with `drop` takes the wait back. It refuses any agent but a Specialist, an address that names no task, and a task already merged or ended without merging, saying which. The wait ends when the task merges, or ends without merging: declined, given up or finished with nothing approved. The end gives the Specialist a turn that names the task and says which way it ended, also for a task it did not start. It is heard by a listener `salon:waits` that is always on and that no definition or edit can name. One end gives one reason: where `salon:own-tasks` hears it in the same look, nothing is added. The Specialist's node names the tasks in its tip and in the name read aloud. The Status tab of its right-hand column lists them under "Waits on", each selecting its task. Neither shows a task that has ended, also while the Specialist is paused. `layout.md`, "The page", keeps the sign on a mark, the count on a repository and the group in the list for what waits on the person, so a wait on a task has none of the three. `layout.md`, "The plane", says "A mark's tip gives the whole name": the tip still gives the name whole, and the step adds beside that line that a Specialist's tip also names the tasks it waits on. `specialist.md` says that a Specialist that waits records on what, not only in prose: an open question or choice, a proposal, a change asked of an owner, or a wait on a task. A made-up Specialist that waits lets `look` show both places. The step updates "The plane" and "The right-hand column" of `layout.md`, `server.md` ("Listeners", "What a Specialist hears") and `page.md`. The account quotes the new sentences of `specialist.md` and `layout.md` and the tool's description. Tests catch: a wait on an ended task that still shows or gives no turn; a wait on another's task that gives no turn; its own task's landing told twice; a wait counted as waiting on the person.
  - Files: `src/Salon.Core/SpecialistAgent.cs`, `src/Salon.Core/SpecialistInbox.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/SpecialistPicture.cs`, `src/Salon.Core/WorldView.cs`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistActivations.cs`, `src/Salon.Engine/SpecialistTurns.cs`, `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-93a` changes `withdraw` in `McpToolServer.cs`, other sentences of `specialist.md`, `server.md` and `page.md`, and tests of its own.
  - Same file: `SAL-PL-91q` and `SAL-PL-91r` add feedback's reading and its event to the Specialist's files, `McpToolServer.cs`, `specialist.md` and `server.md`. `SAL-PL-91r` and this step each add to what a Specialist hears, and neither needs the other. `SAL-PL-91m`, `SAL-PL-91n` and `SAL-PL-91p` write other parts of `server.md`.
  - Same file: `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-91g`, `SAL-PL-91h`, `SAL-PL-91k` and `SAL-PL-91w` change other parts of `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**` or `tests/**`. `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-91g` and `SAL-PL-91h` write other parts of `page.md`, and `SAL-PL-79m` and `SAL-PL-91g` other parts of `layout.md`.
  - Same file: `SAL-PL-89k`, `SAL-PL-89m`, `SAL-PL-89n` and `SAL-PL-89q` write other parts of `server.md`. `SAL-PL-89m` and `SAL-PL-89q` also change `src/Salon.Host/**`, for finished tasks and `salon status`.
- [x] [[g]] {after a; by SAL-TK-1012} **A withdrawn choice is no way to act.** In a Desk's turn that an escalation, a gate or a Specialist gave, a choice or a proposal that the Desk puts and withdraws in that same turn no longer counts as a way for the person to act. Where the turn leaves no other, salon warns the Desk as it does where the turn offered nothing. A withdrawal of one put in an earlier turn takes nothing off the count. Withdrawn drafts are counted this way already. Tests catch: a turn whose only choice, or only proposal, was withdrawn in it and that leaves no gap; a withdrawal of an earlier turn's choice that hides an act the turn did offer.
  - Files: `src/Salon.Core/Conversation.cs`, `tests/Salon.Core.Tests/ConversationTests.cs`
  - Same file: `SAL-PL-93d` lists `tests/**` for tests of a Specialist's wait, and does not change what `ConversationTests.cs` says of ways to act.
- [x] [[e]] {after d, g; gate} **Waits on tasks are shown.** The person merges a Specialist's recorded wait: the tool, the turn its end gives, and the node's tip and Status tab that name the task, with no waiting sign or count. The gate also lands SAL-PL-93g, where the gate before it did not. The gate lands whatever the plan's branch holds then.
  - Read: account of SAL-PL-93d
  - Read: account of SAL-PL-93g
  - Read: `docs/salon/styles/layout.md`, "The right-hand column"
- [ ] [[f]] {after e; human} **Try a recorded wait.** Install the landed build and start the server again. While a task that your Specialist did not start is running, tell the Specialist to record a wait on it, by its address. Its node's tip and its Status tab should name the task. Recording the wait should put no waiting sign on the node and add nothing to the repository's count. Then land or decline the task. The Specialist should take one turn that names the task and how it ended, and the wait should be gone from both places. Record any other result with Fail step.
