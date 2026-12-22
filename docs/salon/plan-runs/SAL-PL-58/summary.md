---
plan: SAL-PL-58
outcome: finished
approved: 2026-12-22T01:23:54Z
ended: 2026-12-22T08:33:02Z
branch: sal/pl-58
into: main
base: 815c45510e10e891da1b71f1285057c6b1a67a45
tokens: 3408585
budget: 7002874
---

# Plan SAL-PL-58

Finished: its last gate, f, landed in main.

## Steps

- **a** **Record the Desk's drafts.** `src/Salon.Core` defines a draft: an id that salon mints as for a fork, the act, the target, the subject, the text and the checkout. The Desk's conversation log records each draft. `src/Salon.Tools.Mcp` and the Desk's tools in `src/Salon.Engine` offer `draft_act` to the Desk alone. The acts are send back at a task gate, retry with a note, send back a plan's landing, and a message to a plan's owner or a Specialist. `draft_act` refuses any other act, including decline and revert; a target of another repository; a target that does not offer the act now; an empty text; and a text over 2,000 characters. A new draft for the same target and act replaces the earlier draft. Another checkout that holds the repository's key, or a key whose holder cannot be established, is told of no draft, as `ToldTo` withholds a proposal. The rule that nothing an agent writes goes into a suggested act stays true. `src/Salon.Core/Texts/desk.md`, which now asks for a retry note "in the words that the receiving agent should read", tells the Desk to draft the retry note, and also to draft send-back notes and messages, which that sentence does not cover, and says that the person sends each draft. `pass-up-suggest.md`, `author-report.md` and the two descriptions of `suggest` in `McpToolServer.cs` are read against the new exception, and each that a Desk reads says that a draft is the exception. Tests catch a draft accepted for a target that cannot take it, and another checkout's Desk told of a draft. An older log reads as before. This step updates `docs/salon/manual/server.md` under a heading `A draft from the Desk`, and `docs/salon/concepts/SAL-CN-3-escalation.md`.
  Size: large. SAL-TK-651 (477,854 weighted tokens): merged.
- **b** **Drafts on fork options.** An option of the Desk's `choose` may carry a draft, with the same fields and refusals as `draft_act`, which SAL-PL-58a defines. An option of a Specialist's or a planning task's `choose` that carries a draft is refused. The draft takes its subject when the fork is put, becomes live only when the person takes the option, and then replaces a live draft for the same target and act. A fork answered in words alone, or with another option, opens no draft. A Desk's fork is answered on the page only, through `MachineCommands.AnswerFork` and `ForkAnswers.Record`, so no terminal command opens a draft. Tests catch a draft that is live before its option is taken, a draft opened by an answer in words or by another option, a Specialist's or a planning task's option accepted with a draft, and a taken option whose draft leaves the earlier draft for the same target and act live. The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Tools.Mcp` and the fork's answer in `src/Salon.Cli`. The step updates `A draft from the Desk` in `docs/salon/manual/server.md`, and the opening paragraph of `docs/salon/manual/commands.md`. That paragraph now says that `salon answer` and `salon plan answer` are the terminal's way, after naming a Desk's fork among other things. The step corrects the paragraph to say that neither command answers a Desk's fork, and that an option of a Desk's fork may open a draft.
  Size: unmarked. SAL-TK-652 (301,785 weighted tokens): merged.
- **c** **Send a draft to its target.** One command sends a draft with the text as it stands. The send command first claims the draft in an append to the Desk's log, and the append refuses a draft that is replaced, dismissed, sent or claimed. The send command releases the claim where the act is refused. A claim records the process that made the claim. Where that process has ended with no outcome recorded, the next send settles the claim: a draft whose id the target's log holds is recorded as sent, and otherwise the claim is released and the send goes ahead. The send command then uses the path the toolbar or the bar uses: `TaskLauncher.InterveneAsync` for send back and retry, `PlanLandings.Revise` for a landing, and the path of `MachineCommands.SendAsync` for a message. Send back, retry and the landing's send back take the draft's subject and refuse where the gate, escalation or landing is no longer that one. The toolbar passes no subject. The target's log records the draft's id and whether the sent text differs from the Desk's, as salon compares the two. A target's log that already holds the draft's id refuses a second send. The recipient is given the words and nothing that names a draft or the Desk. A send needs no turn of the Desk. A second command dismisses a draft. A third returns a changed text to the Desk as the person's message that names the draft, is refused where the text is unchanged or the draft has ended, and leaves the draft open. Tests run each of the four kinds of act through to the target's log with a text of several lines. Tests catch a note for one gate accepted at the next, the same for an escalation and for a landing, a double send from two tabs, a send of a replaced draft, a refused send that loses the draft, a draft that can be neither sent nor seen as sent after the server stopped during a send, the Desk's part told to the recipient, and a send from another checkout. The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Cli`, `src/Salon.Host`, `src/Salon.Mock` and the command interface in `src/Salon.UI`. The step updates `A draft from the Desk` in `docs/salon/manual/server.md`, and `docs/salon/manual/commands.md`, which names `--keep-pause` as an option that salon passes to the launched command, to name the subject and draft options of send back and retry.
  Size: large. SAL-TK-655 (752,741 weighted tokens): merged.
- **d** **Draft item in the command bar.** The Desk's conversation shows each draft as a pending item of the shape "The command bar" in layout.md gives: a header with the act and target, an editable text area, "Return to Desk", a send button that reads "Send back", "Retry with a note" or "Send", "Dismiss" and a state line. "Return to Desk" is disabled while the text equals the Desk's. A sent draft folds to one line. A replaced or ended draft has no buttons and keeps any edited text readable for copying. A draft ends on the page when its subject moves on, however the subject moved. A refusal is shown on the item and the text stays. A fork option that carries a draft says so, and taking the option opens the item with focus in the text area. Unsent edits are held in the browser's storage for the repository and checkout, and are removed when the draft is sent or dismissed. Enter makes a new line and sends nothing, and each button is reached by keyboard. Another checkout sees no draft and no stored edit. The step changes `src/Salon.UI`, `src/Salon.Host/DeskFeed.cs` and `src/Salon.Mock`. layout.md says that the header's bar is the one place a message is written, and that an answer in words is a reply in the item's thread. This step amends both lines in `docs/salon/styles/layout.md` to except a draft's text, which is edited in its item. layout.md also says under "The toolbar" that every act on a task and on its gate is in one toolbar, and under "Where each thing is read and answered" that the toolbar's acts stay on the page. A draft's send button does such an act from the command bar. This step amends both of those rules to state a Desk's draft as an exception, as "The right-hand column" already has an escalation's suggested act as a button in the bar, and adds drafts under "Where each thing is read and answered". The step also updates "Asking and acting in place" in `docs/salon/desk-design.md`. In `docs/salon/manual/page.md`, the step adds a heading `Send a Desk's draft`, amends the bullet "The bar", which says that the bar's box is the only place a message is written, and amends the bullet "One toolbar holds every act" to except a Desk's draft. Tests of the shared interaction catch an edit lost on a selection change, a Desk reply or a reload, "Return to Desk" enabled on an unchanged text, and a send of an ended draft.
  Size: large. SAL-TK-656 (597,632 weighted tokens): merged.
- **e** **Walk the draft journey in both skins.** Add a mock scene `desk-drafts` in `src/Salon.Mock/Scenes.cs` with an open draft of each kind of act, a replaced draft, an ended draft and a fork option that carries a draft. Build, then use `look` in the plane and the list, at desktop width and below 640 pixels. Type, return a change, send, dismiss, change the selection, reload and use the keyboard alone. Check Width and The command bar in `docs/salon/styles/layout.md`. Fix each obstacle found in `src/Salon.UI`. Name the scene in `docs/salon/manual/page.md`. In the task's summary, count the presses and copies against today's route under "What is there already" in this plan, and say what was not checked.
  Size: unmarked. SAL-TK-658 (898,781 weighted tokens): merged.
- **f** **Desk drafts sent with one press.** The person looks at the draft item and judges whether what is sent, to what and as whose words is clear enough to land.
  Landed 2026-12-22T08:33:02Z.

## Mends

- SAL-TK-657: merged.

## Landings

- 2026-12-22T08:29:47Z gate f: approved by cowtrix.
- 2026-12-22T08:32:02Z gate f: checks at 759da03f1b5d. No check was run there. Carried: 'build' passed at a051966b8bc4 (3 paths changed since); 'test' passed at a051966b8bc4 (3 paths changed since).
- 2026-12-22T08:33:02Z gate f: landed.

## Carried after taking in

- 2026-12-22T08:31:07Z checks at 759da03f1b5d. No check was run there. Carried: 'build' passed at a051966b8bc4 (3 paths changed since); 'test' passed at a051966b8bc4 (3 paths changed since).

## Escalations

- Task `SAL-TK-658` (Walk Desk draft journey): escalated. It stopped at step `review`, which gave as its reason: "Loop limit of 2 used up" Its last attempt said: "- to fix: Fork option still not taken by keyboard alone The retry note of 2026-12-22 asked for this first. Three reviews in a row have now asked for it, and it is still not mended. since-last-review.diff is empty: this attempt again changed no code and added no test. The author's result says the …" `task_status` gives more of it. It changed docs/salon/manual/page.md, docs/salon/plans/SAL-PL-58-send-a-desk-draft-with-one-press.md, src/Salon.Mock/MockWorld.cs, src/Salon.Mock/Scenes.cs, src/Salon.UI/World/Widgets/DraftView.razor, tests/Salon.UI.Tests/DraftItemTests.cs. It used 739958 weighted tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "I retried with a note asking first for the fork option that carries a draft to be taken by keyboard alone, in both skins and widths. The attempt changed no code and added no test (its diff since the last review is empty), and the review asked for the same thing a third time. Everything else in the step looks done. The author may be unable to drive keyboard focus through `look`. If so, the gap should be stated plainly and judged at gate SAL-PL-58f, not looped on."
  The Desk passed it up, saying: "The cause is outside the plan. The author reports that `look` allows 20 steps per call, doesn't show where focus is, and refuses selectors that match several elements. The fork's Choose button is more than 20 Tab stops in, so attempts 3 to 6 couldn't reach it and changed nothing; I haven't checked those limits myself. Another retry won't help. I'd approve and walk Tab to Choose yourself at gate 58f, which is one short walk. That gate should also judge whether Choose sitting behind five drafts is itself a fault. 58e's tick claims more than was walked, because plan_step can't untick it."

## Budget

3,408,585 of 7,002,874 weighted tokens used: 3,090,909 by its tasks, 317,676 by its owner's turns.
- Approved with 7,002,874 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Core/Desk.cs, src/Salon.Engine/DeskRoom.cs, tests/Salon.Core.Tests/DeskTests.cs.

By task, as each task's log shows it:

- SAL-TK-651: refused 6, review finding 1.
- SAL-TK-652: refused 4, review finding 1.
- SAL-TK-655: refused 4, went round 1, waited 2, stopped 1, review finding 1.
- SAL-TK-656: refused 7, review finding 1.
- SAL-TK-657: none.
- SAL-TK-658: refused 8, went round 1, nothing new 5, waited 3, stopped 2, review finding 1.
