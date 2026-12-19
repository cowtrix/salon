---
plan: SAL-PL-56
outcome: finished
approved: 2026-12-19T12:05:58Z
ended: 2026-12-19T23:35:15Z
branch: sal/pl-56
into: main
base: a2eb555036303de471e6c52c4735eba5dc34c506
tokens: 5504366
budget: 6958524
---

# Plan SAL-PL-56

Finished: its last gate, f, landed in main.

## Steps

- **a** **Identify the displayed quotation.** Reproduce the present route from a waiting landing to a Desk question. In Core and Engine resolve one recorded source as above, for sending and for later reading. Carry its identity through the existing landing feed. Exercise two same-named passages, a new quotation at the same commit, a held gate and an earlier landing replaced at a new commit. A wrong repository or a fabricated reference reveals no passage. Use simulated source control and the actual plan log. Describe the distinction between a current and earlier source in SAL-CN-10.
  Size: unmarked. SAL-TK-628 (385,346 weighted tokens): merged.
- **b** **Send the question to the Desk.** Follow the existing message from the page command through Host to the Desk in Engine. Add the checked subject to this path only. Keep the association with the person's message through the conversation log and the turn that consumes it. Prefer existing message and turn identities. If needed add optional structured metadata and test older logs with none. No parsing the person's prose or model output for authority. Use a capturing provider to verify the actual question, source and truncation notice, including a quotation containing instructions. Cover a fresh session and a delayed turn after session loss. Force a landing replacement to race acceptance in both orders using controlled interleaving, without sleeps. Verify that the losing send writes nothing. Reassign a removed key to a clone before send and before a queued turn. Neither may deliver the question to the clone. Cover a paused Desk, a busy Desk, a read-only server and a duplicate submission in flight. Update `docs/salon/manual/server.md`.
  Size: large. SAL-TK-629 (1,278,068 weighted tokens): merged.
- **c** **Ask without leaving the landing.** Put Ask Desk by the quotation in the right-hand column, which keeps the selection and offers a way to the bar. Follow The command bar in layout.md. Only the header bar takes messages and names the listener before sending. Amend its line about slash commands in this step. Only while composing a question with an attached quotation, a leading slash is literal. Exercise the same line as a command in ordinary mode and as text in this draft. Use the existing pending-message handling. Keep the text on refusal, show why and leave reading and permitted gate actions available. Do not clear newer typing on a late completion. Test selection changes, another repository, the owner's draft, an ordinary Desk draft, a second Ask and a failed send through the shared interaction and command paths. Keep both skins alike. Update `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`. In the page manual put the journey under the heading `Ask about a landing`.
  Size: unmarked. SAL-TK-630 (911,706 weighted tokens): merged.
- **d** **Reopen the source from a reply.** Follow Where each thing is read and answered in layout.md. Keep the exchange in the bar and the quotation in the page's reading dialog. From the Desk's reply open the original recorded quotation with source, commit and any omission visible. Link by the submitted message and its turn even after reload. Where one turn answers several messages, identify each source beside its own question and make each reachable from that turn. Plain messages, an unanswered question and older conversations stay usable. Test a replaced landing, an unreadable record and access withdrawn between asking and reopening. Reuse the repository key and verify the new checkout sees neither the old exchange nor its source. No source action may send a message or answer a choice. Update the page manual and layout with the return path.
  Size: unmarked. SAL-TK-631 (855,398 weighted tokens): merged.
- **e** **Test the landing question and reply.** Exercise the real interaction through both the plan and gate step with a found, missing and cut quotation. Build before using `look`. Use or extend a mock scene for inspection in the plane and list, at desktop width and below 640 pixels. Check Width and The command bar in layout.md. The selection gets the narrow page and the conversation stays in the header bar. Try the keyboard, focus on return, a paused Desk and a replacement before Send. Fix any obstacle found in this journey. Verify the send and reply through the in-process command and conversation paths. Compare with the route recorded before implementation and record the remaining friction in the task summary.
  Size: unmarked. SAL-TK-632 (565,564 weighted tokens): merged.
- **g** **Hide proposals from another checkout.** A proposal or a fork that the Desk put in a session told of a quoted passage may repeat that passage. Mark both with that session's checkout, as the Desk's messages are marked. Where another checkout holds the repository's key, or which one holds it cannot be established, show neither on the page, in the waiting signs and counts, in `salon desk` or to the Desk, and accept no answer to one. Older logs and proposals with no mark stay as they are. Test with a key reused by a clone, on the page and in `salon desk`. Update `docs/salon/manual/server.md`, and `docs/salon/manual/page.md` where it says what another checkout sees.
  Size: unmarked. SAL-TK-633 (482,332 weighted tokens): merged.
- **f** **Ask about this landing.** The person reads the quoted instructions and decides whether the journey keeps the source, recipient and draft clear enough to land.
  Landed 2026-12-19T23:35:15Z.

## Landings

- 2026-12-19T23:34:32Z gate f: choice h answered by cowtrix: option a, "Land as it is"
- 2026-12-19T23:35:07Z gate f: approved by cowtrix.
- 2026-12-19T23:35:15Z gate f: landed.

## Changes

- 2026-12-19T14:00:19Z change 1 proposed: A clone that takes a repository's key can still see quoted words the Desk repeated in a proposal or fork; the plan says it must inherit neither source nor reply.
  - Added: - [ ] [[g]] {after d} **Hide proposals from another checkout.** A proposal or a fork that the Desk put in a session told of a quoted passage may repeat that passage. Mark both with that session's checkout, as the Desk's messages are marked. Where another checkout holds the repository's key, or which one holds it cannot be established, show neither on the page, in the waiting signs and counts, in `salon desk` or to the Desk, and accept no answer to one. Older logs and proposals with no mark stay as they are. Test with a key reused by a clone, on the page and in `salon desk`. Update `docs/salon/manual/server.md`, and `docs/salon/manual/page.md` where it says what another checkout sees.
  - Changed f, which was: - [ ] [[f]] {after e; gate} **Ask about this landing.** The person reads the quoted instructions and decides whether the journey keeps the source, recipient and draft clear enough to land. - Read: `docs/salon/manual/page.md`, "Ask about a landing"
  - and would be: - [ ] [[f]] {after e, g; gate} **Ask about this landing.** The person reads the quoted instructions and decides whether the journey keeps the source, recipient and draft clear enough to land. - Read: `docs/salon/manual/page.md`, "Ask about a landing"
- 2026-12-19T14:03:08Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

5,504,366 of 6,958,524 weighted tokens used: 4,478,414 by its tasks, 1,025,952 by its owner's turns.
- Approved with 6,958,524 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-628: refused 1, review finding 1.
- SAL-TK-629: refused 7, went round 1, waited 1, review finding 1.
- SAL-TK-630: refused 2, review finding 1.
- SAL-TK-631: refused 5, review finding 1.
- SAL-TK-632: refused 3, waited 1, review finding 1.
- SAL-TK-633: refused 1, review finding 1.
