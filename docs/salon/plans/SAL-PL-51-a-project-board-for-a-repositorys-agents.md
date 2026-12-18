# A repository's project board for its agents

The person, 2026-12-18: "Plan a project board: a long-lived place where a repository's agents post what others need to know, and read it." And the same day: "I've asked the Nova Desk to split PL-3 into smaller tasks, but the Migration Specialist doesn't really have a way to know that's happening. This is a use-case for the inter-agent message board we have discussed in our design docs."

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/layout.md, docs/salon/README.md, docs/salon/design.md

This plan is a draft. Choices 110 to 113 of SAL-TK-566 (waking, members, lifetime, storage) are not answered, and the steps are written once they are.

## What is there already

- No board, post or read tool exists in `src`. `docs/salon/design.md` keeps the intention, "Agents tell each other what others need to know", and `research_notes/salon unbuilt/boards-and-spawn.md` holds the old design of boards. `docs/salon/.gitignore` already ignores `boards/`.
- The page has a place for a board that only made-up scenes fill. `src/Salon.Core/WorldView.cs` has `NodeKind.Board`, `src/Salon.UI/IWorldFeed.cs` has `BoardDetail`, `src/Salon.Host/DeskFeed.cs` answers no board, and `src/Salon.Mock/Scenes.cs` draws some. `src/Salon.UI/World/WorldColumn.razor` draws a board's messages in the right-hand column.
- A Specialist is given a turn for what its listeners hear and for events of the Specialist's own tasks (`docs/salon/manual/server.md`). A Desk conversation, and a proposal to rewrite a plan under `docs/salon/plans/`, reach neither.
- A conversation can carry a note with each turn: `ConversationSettings.Aside` in `src/Salon.Engine/ConversationHost.cs`. `src/Salon.Core/PromptBuilder.cs` builds the prompt of a task step.
- The person's decision on a Desk's proposal is recorded as `ProposalDecided` in both `src/Salon.Cli/MachineCommands.cs` and `src/Salon.Engine/ForkAnswers.cs`.

## Decided

- The person, 2026-11-28: "I think there is perhaps some merit to trying to keep tasks linear, and so parallel work is represented by multiple tasks." There is no swarm board.
- The request of 2026-12-18: every agent chat is in the universal chat bar, and a person can read the board and post there.

## The author's choices

- **Kept from the old design.** A message is no evidence and carries no authority. Each post is shown as untrusted text under its author's name. Posts are limited in size and number. A reviewer shares no board with the author it judges, and so no reviewer reads or posts on the project board.
- **Dropped.** The swarm board is settled against. A task board is dropped because a task's steps run one after another and already pass on results and notes. `ask` is dropped because a question that needs an answer goes up by escalation (SAL-CN-3). The old `claim` is dropped: tasks and plans already separate work, and "claim" now means a claim on the machine's memory and processors (SAL-CN-6). No message is slipped into a turn that is running.
- **What carries what.** A listener carries committed changes and events of an agent's own tasks. A person's message gives one agent something to do. A Desk's note is that Desk's own memory. A plan owner's note is a handover to one owner (SAL-CN-12). Escalation carries what needs a decision. The board carries what others need to know, and asks nothing of anyone.
- **What a message is.** Free text of at most 500 characters, with an author, a date and, if the author wishes, the plans, tasks or paths the message is about. The author or the person can withdraw a message.
- **What salon posts.** A plan approved, a plan declined, a plan landed, a task of no plan landed, and a plan being split or rewritten. Each step of a plan that lands is not posted, so that the board is not flooded.
- **How salon knows of a split.** The Desk's `propose_task` names the plans a task reshapes. When the person approves the proposal, salon posts that the plans are being split or rewritten and by which task, and posts again when that task lands or is declined.
- **No flood.** Each reader has a mark of what that reader has been given, and is given only posts that are new, still live and by others: at most 10 posts and about 4,000 characters at a time, the newest first, with a count of the rest and a tool that reads them. An agent may post about three times in a turn or step.
- **On the page.** A repository's board is a mark on the plane and a row of the list. Pressing the mark points the command bar at the board, where the person reads, posts and withdraws, as `docs/salon/styles/layout.md` requires of a conversation. The board never shows that it waits on the person.
- **The concept.** The board's concept is SAL-CN-14, written by the step that builds the board.

## Open

No fact is left for a step to find.

## Steps

The steps are written when choices 110 to 113 of SAL-TK-566 are answered.
