# The Desk's drafted notes are sent with one press

The Desk drafts words for another recipient, and the person reads, edits and sends them from the Desk's conversation. The person asked on 2026-12-20: "I could have been presented with a pre-filled out text area of that response."

Territory: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `src/Salon.Tools.Mcp/**`, `tests/**`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`, `docs/salon/concepts/SAL-CN-3-escalation.md`, `docs/salon/desk-design.md`

## What is there already

On 2026-12-20 the Desk advised sending SAL-TK-634 back from its gate and wrote the note. The person then has to do this today:

1. The Desk writes the note as prose in its reply. `src/Salon.Core/Texts/desk.md` asks for the note "in the words that the receiving agent should read". `send_report` in a conversation drops `suggest` (`src/Salon.Engine/ConversationHost.cs`). `pass_up` takes a suggested act only for a matter salon told the Desk of, and carries no text (`src/Salon.Core/Escalations.cs`, `SuggestedAct` in `src/Salon.Core/AgentReports.cs`).
2. The Desk may put a fork with `choose`. An option holds a label, what it leads to and its cost to undo (`ForkOption` in `src/Salon.Core/Questions.cs`). Taking an option records the answer and tells the Desk (`src/Salon.Engine/ForkAnswers.cs`). Nothing happens to the target.
3. The person copies the note from the conversation, selects the task and presses "Send back" (`src/Salon.UI/Components/Toolbar.razor`).
4. The person pastes the note into "Note for the agent", a single-line input, and presses "Send back" again.
5. `TaskLauncher` runs `salon decide <task> revise`, and `Driver.SendBackAsync` records `GateSentBack` in the task's log.

The other acts that take words are these. Retry with a note goes through the same toolbar to `Driver.RetryAsync`. A plan landing's send back goes to `PlanLandings.Revise`. A message goes to the Desk, a plan's owner or a Specialist (`MachineCommands.SendAsync` in `src/Salon.Cli`). A task's agent cannot be messaged.

Two facts shape the design:

- `Driver.SendBackAsync`, `Driver.RetryAsync` and `PlanLandings.Revise` check only that some gate, escalation or landing is waiting. A note drafted against one gate opening would be accepted at the next one.
- The rule that nothing an agent writes goes into an act is stated in `src/Salon.Core/Texts/author-report.md` and twice in `src/Salon.Tools.Mcp/McpToolServer.cs`. The rule stays true for suggested acts. A Desk draft is the new exception.

`src/Salon.UI/QuestionDrafts.cs` keeps unsent text for one page session only. `docs/salon/styles/layout.md` says "The header's bar is the one place a message is written."

## Decided

- The person asked on 2026-12-20 for "two buttons for this text area, one which sends a changed version back to you for consideration (disabled when no change made) and a button to send it on to the relevant target."
- The request of 2026-12-20 bounds the plan: "The Desk only, at first", "Nothing is ever sent without the person's press", and "Send uses the command the toolbar uses, with its refusals."
- The request of 2026-12-20 keeps decline and revert unsuggested.

## The author's choices

- **A tool of its own.** The Desk records a draft with a new tool that names the act, the target and the text. `pass_up` answers only matters salon raised, and `send_report` in a conversation draws no act.
- **A fork option may carry a draft.** Taking the option opens the draft. The person's note on 2026-12-20 belonged to an option, and taking the option did nothing with the note.
- **Bound to its subject.** A draft records the gate opening, escalation or landing commit it was written for. Send hands that to the shared command, which checks it under the target's log lock. The toolbar passes none and behaves as now.
- **One live version.** A new draft for the same target and act replaces the earlier one. Sending a replaced, sent, dismissed or ended draft is refused.
- **Returning a change.** The changed text reaches the Desk as the person's message and names the draft. The item stays open and can still be sent until the Desk's next draft replaces it.
- **Edits are kept.** Unsent edits are held in the browser's storage for the repository and checkout, so selection changes, Desk replies and reloads keep them. A replaced or ended item still shows the edited text for copying.
- **Ending.** The person can dismiss the item. The item ends by itself when its subject moves on, including when the person acts from the toolbar.
- **Another checkout.** Every draft records the checkout it was made in. Another checkout that takes over the repository's key neither sees the draft nor has its Desk told of it.
- **No turn to send.** Send works while the Desk is paused or busy. Return records the message and waits for the Desk's turn as any message does.
- **Keyboard and width.** Enter in the text area makes a new line, and only a button sends. Below 640 pixels the item follows the Width section of `docs/salon/styles/layout.md`.
- **The writing rule.** The step that draws the item amends the layout.md line about the header's bar, because a draft is edited in its item.

## Open

- The limit on a draft's length follows the limit of the command that sends it.

## Steps

The steps, gate and verification are written once choices 149 to 152 of SAL-TK-635 are answered.
