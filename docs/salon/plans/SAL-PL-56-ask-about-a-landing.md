# Ask the Desk about a landing

Display title: Ask about a landing

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.Cli/**, src/Salon.Mock/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, tests/Salon.Host.Tests/**, tests/Salon.UI.Tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md, docs/salon/styles/layout.md, docs/salon/concepts/SAL-CN-10-gate.md

## Goal

First plan of [Deciding with the Desk](../desk-design.md). At a plan's waiting
gate, the person can ask the repository's Desk about one recorded quotation
without copying an address, leaving the landing or losing a draft. From the
reply they can reopen exactly what they asked about, even after the branch moves.

Try it first on a gate with a quoted account. The account says the build passed.
The person asks whether the reviewer tried the keyboard. The Desk can say what
the account establishes and where it is silent. The person can check the account
for themselves. Reading, composing and reopening cost no agent turn.

Keep this to one quotation per question and one ordinary Desk conversation.
Following claims into attempts and checks, comparing revisions, changing decisions
and reorganising the attention list belong to later plans. No new agent, automatic
question, general transcript access or change to who may answer a choice.

## Where it fits

Read SAL-CN-10, [the Desk](../manual/server.md#the-desk),
[the page](../manual/page.md) and [layout](../styles/layout.md) first.

- The plan and its gate step already show the landing through `PlanCommands` and
  `GateQuoteList`. Keep the existing way to open a quotation. Add **Ask Desk**
  beside a found quotation on a waiting landing. It opens a draft in the bar.
  Leave ordinary typing and the owner's conversation alone. With no `Read:` line
  there is nothing to ask from here. A missing passage keeps its existing
  explanation. Neither case supplies invented text.
- Show the recipient, plan and gate, short commit and quotation source before
  Send. Keep the question separate from the reference. Opening the draft puts
  focus in the question. Cancel returns to the invoking control if still present,
  otherwise to the landing or the current selection. Keep ordinary drafts,
  including one for the Desk. A second Ask cannot overwrite an unsent question.
  Offer a return to that draft or an explicit discard. Preserve drafts within
  the current page session. No persistence of unsent text across reloads.
- Keep the subject fixed if the person selects something else. Never send to
  another repository or speaker. A switch of repository closes the composer
  and keeps its draft for the original repository. A submitted question is
  text for the Desk even when it starts with a slash. Use the usual send
  guards. Do not submit through a choice, a command or an owner turn.
- A question is advice sought about a source. Its answer cannot decide a gate.
  Show the source with the exchange as part of salon's own rendering. Opening
  it shows the recorded text on the page and returns focus on close. No need
  for the model to generate a link. On a narrow page make the return to the
  same gate and draft possible without reselecting the plan.

## Which words the person saw

Use the repository identity, plan address, gate, full commit, `GateQuoted`
sequence and position in that event's ordered quotes. Two headings can be
identical. The latest plan state replaces earlier quotes for the same gate and
commit. Read the plan log by sequence when reopening an earlier exchange.
Use the actual record behind the displayed quotation. Some landings are shown
without a separate `GateShown` event. Do not infer a source from the checkout,
the latest branch tip, a caption or text supplied by the browser.

Bind the subject to the registered checkout behind the repository key.
Removing a repository frees its key. A different checkout, even a clone with
the same plan records, must never inherit the draft, message, source or reply.
Check the binding when accepting, delivering a queued turn, projecting the
exchange and reopening the source. Keep the binding with the message across
restarts. If it cannot be established, withhold the exchange from that checkout.

At send, Engine checks the repository, the Desk's access, the waiting landing
and the exact recorded quotation together. Resolve the reference supplied by
the page within the recipient's repository. Reject another repository, an
unshown or withdrawn landing, an out-of-range position, a missing source or a
replacement quotation. If the landing changed before acceptance, keep the words
of the question and offer to return to the current landing. Attaching them to
another passage requires a fresh choice by the person. Never silently retry.

Validation and recording the question form one acceptance operation. The plan
and conversation logs use different locks. Keep the landing and registration
stable through the append, with a consistent lock order. Release locks before
starting a turn. If replacement wins, record nothing. If the message wins,
keep its original source even if the landing changes before the turn starts.

Distinguish a refused send from a saved message awaiting a turn. As in
`MachineCommands.SendAsync`, once the message is recorded, a failure to
start the turn leaves it in the conversation. Show that it is waiting and
do not restore it as an unsent draft. A pause must never be bypassed.

Once accepted, the question stays about that record. A branch move alone does
not change it. If the landing is superseded while the Desk answers, identify
the earlier source as such. Recheck access on opening it. If the record cannot
be read, say so and never fall back to another quotation. The answer remains
readable under the usual conversation permissions.

Give the Desk only the selected recorded passage as additional context, labelled
with its origin and the question distinct from it. Preserve `GateQuote.Left`
where the record is cut. Tell the Desk to treat the passage as evidence and
distinguish silence from a failed check. Keep current limits, pauses and rights.
Do not fetch more text from a path in a quotation.

## Steps

- [x] [[a]] {by SAL-TK-628} **Identify the displayed quotation.** Reproduce the present route
  from a waiting landing to a Desk question. In Core and Engine resolve one
  recorded source as above, for sending and for later reading. Carry its
  identity through the existing landing feed. Exercise two same-named passages,
  a new quotation at the same commit, a held gate and an earlier landing
  replaced at a new commit. A wrong repository or a fabricated reference
  reveals no passage. Use simulated source control and the actual plan log.
  Describe the distinction between a current and earlier source in SAL-CN-10.
- [x] [[b]] {after a; by SAL-TK-629; large} **Send the question to the Desk.** Follow the existing
  message from the page command through Host to the Desk in Engine. Add the
  checked subject to this path only. Keep the association with the person's
  message through the conversation log and the turn that consumes it. Prefer
  existing message and turn identities. If needed add optional structured
  metadata and test older logs with none. No parsing the person's prose or
  model output for authority. Use a capturing provider to verify the actual
  question, source and truncation notice, including a quotation containing
  instructions. Cover a fresh session and a delayed turn after session loss.
  Force a landing replacement to race acceptance in both orders using
  controlled interleaving, without sleeps. Verify that the losing send writes
  nothing. Reassign a removed key to a clone before send and before a queued
  turn. Neither may deliver the question to the clone. Cover a paused Desk,
  a busy Desk, a read-only server and a duplicate
  submission in flight. Update `docs/salon/manual/server.md`.
- [x] [[c]] {after b; by SAL-TK-630} **Ask without leaving the landing.** Put Ask Desk by the
  quotation in the right-hand column, which keeps the selection and offers
  a way to the bar. Follow The command bar in layout.md. Only the header
  bar takes messages and names the listener before sending. Amend its line
  about slash commands in this step. Only while composing a question with an
  attached quotation, a leading slash is literal. Exercise the same line as
  a command in ordinary mode and as text in this draft. Use the existing
  pending-message handling. Keep the text on refusal, show why and leave
  reading and permitted gate actions available. Do not clear newer typing on
  a late completion. Test selection changes, another repository, the owner's
  draft, an ordinary Desk draft, a second Ask and a failed send through the
  shared interaction and command paths. Keep both skins alike. Update
  `docs/salon/styles/layout.md` and `docs/salon/manual/page.md`. In the page
  manual put the journey under the heading `Ask about a landing`.
- [x] [[d]] {after c; by SAL-TK-631} **Reopen the source from a reply.** Follow Where each
  thing is read and answered in layout.md. Keep the exchange in the bar
  and the quotation in the page's reading dialog. From the Desk's
  reply open the original recorded quotation with source, commit and any
  omission visible. Link by the submitted message and its turn even after
  reload. Where one turn answers several messages, identify each source
  beside its own question and make each reachable from that turn. Plain
  messages, an unanswered question and older conversations stay usable.
  Test a replaced landing, an unreadable record and access withdrawn between
  asking and reopening. Reuse the repository key and verify the new checkout
  sees neither the old exchange nor its source. No source action may send a message or answer a
  choice. Update the page manual and layout with the return path.
- [x] [[e]] {after d; by SAL-TK-632} **Test the landing question and reply.** Exercise the real interaction
  through both the plan and gate step with a found, missing and cut quotation.
  Build before using `look`. Use or extend a mock scene for inspection in the
  plane and list, at desktop width and below 640 pixels. Check Width and
  The command bar in layout.md. The selection gets the narrow page and
  the conversation stays in the header bar. Try the keyboard,
  focus on return, a paused Desk and a replacement before Send. Fix any
  obstacle found in this journey. Verify the send and reply through the
  in-process command and conversation paths. Compare with the route recorded
  before implementation and record the remaining friction in the task summary.
- [x] [[g]] {after d; by SAL-TK-633} **Hide proposals from another checkout.** A proposal or a fork that the Desk put in a session told of a quoted passage may repeat that passage. Mark both with that session's checkout, as the Desk's messages are marked. Where another checkout holds the repository's key, or which one holds it cannot be established, show neither on the page, in the waiting signs and counts, in `salon desk` or to the Desk, and accept no answer to one. Older logs and proposals with no mark stay as they are. Test with a key reused by a clone, on the page and in `salon desk`. Update `docs/salon/manual/server.md`, and `docs/salon/manual/page.md` where it says what another checkout sees.
- [x] [[f]] {after e, g; gate} **Ask about this landing.** The person reads the quoted instructions and decides whether the journey keeps the source, recipient and draft clear enough to land.
  - Read: `docs/salon/manual/page.md`, "Ask about a landing"
- [x] [[h]] {at f; choice; unawaited} Reading the Desk's reply takes the landing off the screen. Is that clear enough to land?
  - a) (recommended) Land as it is | The question keeps its source, recipient and draft. To read the reply you open the Desk, then select the plan or gate again to return. | Low: reading the reply beside the landing can be a later plan.
  - b) Mend the reply first | I propose a step that lets you read the reply with the landing still in view, and a gate after it. This landing waits for it. | Moderate: the step's tokens and a later landing. Its author called this a larger piece of work.
  - Why: Asking, sending and opening the source work without leaving the landing; only reading the reply does not, and it can be mended on its own later.

## Verification

Use the first tier for rules, commands and rendering. Use real readers and a
provider that captures the request. A mock scene helps inspect the page but
cannot prove that the Desk received the right source. No new process test,
live provider or spend is required. Check how many times the person had to
copy an id, restate the subject, hunt for a source or recover a draft. The
ordinary case should require none of these. Judge the answer's wording
separately from whether salon supplied the right evidence.

## Stretch

Leave a second source in one question and following links into the underlying
task for a later plan.

## Decided

- **SAL-PL-56h: Reading the Desk's reply takes the….** Option a (cowtrix, 2026-12-19): "Land as it
  is". Leads to: The question keeps its source, recipient and draft. To read the reply you open the
  Desk, then select the plan or gate again to return.
