# Deciding with the Desk

Proposal for the next block of work. The [server](manual/server.md#the-desk) and
[page](manual/page.md) manuals describe what works today.

## The result we want

Someone returning to a busy repository can find the decision that needs them,
read enough to make it, ask the Desk about the part they doubt and act without
losing their place. If the Desk is busy or paused, the person can still read
the evidence and decide without waiting for advice.

Start with one decision all the way through. A plan's gate is a good first case.
The landing has a particular commit, checks, things to read and sometimes a
choice. A wrong answer about any of them can change what the person approves.

## One return to a gate

Suppose a change to the page has come back after the person asked for keyboard
access. The landing is ready again.

1. The person selects the waiting gate from the Desk. The page shows what would
   land, which choice still needs an answer and what waits on this gate.
2. They open the quoted account of the change. It says the check passed. They
   ask the Desk whether anyone tried the keyboard after the last revision.
   The question carries a reference to this landing and account. They need not
   paste a task id, find a log or explain what they were reading.
3. The Desk finds a passing build and a review of the previous revision. It
   links to both and says keyboard use on this revision remains unverified.
   The person can open the review at the relevant attempt and come back.
4. The person decides to send the landing back. They can use the question as
   the start of their reason, edit it and submit it through the existing action.
   Nothing in the conversation has answered a choice or changed the gate.

If the owner has meanwhile replaced the landing, keep the exchange attached to
the old one. Show what changed and offer the current landing. Never carry the
send-back action across to it.

This example is also a test of restraint. When the quoted account already answers
the question, reading it and deciding should take no agent turn.

## Build on what works

| Today | What to establish next |
|---|---|
| The Desk reads tasks, their changes and friction. It can read a pending plan change through `plan_changes` (SAL-CN-11). | Can it find the exact evidence the person is looking at and say when a proposal has been replaced? |
| [SAL-PL-54](plan-runs/SAL-PL-54/summary.md) explains a step, including repeated starts and gaps in the record. | Can the Desk answer about a particular attempt using the same evidence as the command? |
| A gate records its `Read:` quotations from the commit that passed. The page already opens them on the plan and step (SAL-CN-10). | When a person still has to search, was the passage never requested, missing, hard to find or difficult to ask about? |
| The command bar holds conversations and choices. The column holds evidence and actions. The Desk already lists what waits on the person. | Can a person move between these places with the subject, recipient and unfinished question intact? |

Start each plan by reproducing a difficulty in the current build. For instance,
SAL-TK-618 added the Desk's access to proposed changes and SAL-TK-627 addressed
broken output in `salon status`. Use those cases to check the journey. Do not
schedule the same fixes again.

## What the Desk can know

Give the Desk a way to follow the same references as the person. Start with the
gate, the quoted account and the task attempt behind it. Add another source when
a real question cannot be answered without it.

| Question | Read first | Where the answer stops |
|---|---|---|
| What am I approving? | The shown landing, its checked commit, accounts, choices and held steps | A later checkout may differ. Name a missing quotation. |
| What changed since I sent it back? | The previous shown landing, the decision and the current landing | If the earlier revision cannot be read, identify that gap. |
| Did the reviewer check this? | The relevant verdict, attempt, check result and recorded use of tools | A passing build cannot establish that someone tried the keyboard. |
| Why could the agent do that? | The saved scope, grants and calls from the step explanation | Separate today's rules from the historical offer, which may be unknown. |
| What does this change add? | The numbered proposal, approved steps, territory and budget difference | A superseded proposal describes an earlier decision. |

Start with a short answer and a way to open the supporting passage. Keep the
record's words distinct from the Desk's judgement. If the evidence conflicts,
show both sources. A cut-off result says there is more and lets the Desk ask for
the relevant part. Do not put whole histories into every turn.

The reference should identify the repository, the subject and the version the
person saw. For a gate use the plan, gate and recorded showing with its commit.
For a proposed change use its number. For a task use its step, attempt and the
start in the log where necessary. An address alone cannot distinguish two starts
under the same number. Use existing identifiers first. A new durable record
needs a demonstrated gap and a way to read older work.

## Asking and acting in place

Follow [where things appear](styles/layout.md). Keep ordinary typing addressed
to the current speaker. A deliberate **Ask Desk** action on the evidence opens
the repository's Desk in the bar with the subject visible before sending. Leave
the selection in place. Preserve an existing draft for its own recipient. A
change of selection must never silently retarget an unsent question.

A draft the Desk makes of a send back, a retry or a message is a pending item in the
Desk's conversation, with its text edited in place and sent from there with one press.
Unsent edits are kept in the browser, for the repository, checkout and draft, and are
dropped when it is sent or dismissed. A later draft replaces an earlier one with the Desk's
new text, and the earlier item keeps its edits only to copy. An item ends, with no buttons,
once its subject moves on, however it moved.

The Desk advises. A plan choice still belongs in the owner's conversation, a
task question in its agent's, and an escalation with whoever passed it up
(SAL-CN-3). Link to the outstanding item. Keep one place to answer it. The
person can return to the passage they were reading, including by keyboard and
on a narrow page. Both skins should behave alike.

At a gate, distinguish a missing `Read:` line from a named passage salon could
not quote. In the first case try improving the plan that requested the review.
In the second, show which source failed. Never fill either gap silently with
text from the current checkout. A choice that blocks approval stays visible
even when its conversation is closed.

Before an action, salon checks the live subject and the person's authority
through the existing command. A second tab may have answered, withdrawn or
replaced the item. In that case show the new state and require a fresh decision.
Respect the rules for retaining earlier answers in SAL-CN-10. A Desk reply,
opening a link or selecting a suggested reason never submits an answer.

## What deserves attention

Start with the Desk's existing list. Count each outstanding decision once,
even if it is visible on the plan, gate and task. Show who can move it, what
it holds up and the next available act. A gate with two unanswered choices is
one landing with two obligations. Neither choice should disappear into a count.

Separate work waiting on the person from work an owner can advance, work held
by a pause or limit, and work proceeding normally. A pause can itself require
attention when only the person can lift it. Derive these facts from current
state. The Desk may explain why it would look at one item first. Its judgement
must never hide another decision or make an unreadable repository look quiet.

## Boundaries for implementation

- **Core** derives the decision, its references and available actions from
  supplied state. Reuse existing explanations and gate rules. Keep I/O out.
- **Engine** reads the relevant records and enforces repository and agent
  access. Share readers with the page and commands. Return a bounded passage
  and its source, or the reason it cannot be read. Treat quoted material as
  evidence. It gives no instructions or authority.
- **Host and UI** carry the selected reference to the bar and open evidence
  through the shared interaction layer. A skin draws the result. The server
  checks the reference again when it is used. A link grants no access.
- **Agents** keep their existing responsibilities. Preserve author and reviewer
  separation. No general transcript access, secrets or raw provider requests.
  A board post (SAL-CN-14) can point to evidence but cannot stand in for it.
  Respect pauses, limits and budgets. Never wake a paid agent just to populate
  the page. If advice is unavailable, leave the evidence and permitted actions
  usable and show the reason.

## Suggested plans

These are proposed cuts for planning, not approved work. Each should leave a
journey the person can try. Start with the first two and use what happens at
real gates to decide the order of the rest.

| Plan | Scope and dependency | What the person can verify |
|---|---|---|
| 1. Ask about a landing | One gate, its quotation and the Desk. Reuse the existing bar and recorded landing. | From either skin ask about a quotation without copying an address. Open the source from the answer. Move the branch and verify the answer still names the original commit. |
| 2. Follow a claim to its evidence | Extend the first journey through an account to the task, review and check. Reuse SAL-PL-54. | Distinguish a passing check from an untested claim. Follow the answer to the right attempt after a restart. Missing evidence stays unknown. |
| 3. Decide and return | Use the first two plans at a revised landing and a numbered plan change. | Compare revisions, find the blocking choice, answer in the right conversation and return. Replacing the item in another tab prevents a stale act. |
| 4. Find what needs me | Apply the same references to the Desk's existing attention list after the decision journey works. | In a busy repository find every pending decision once, distinguish pauses and failures, and watch resolved items leave the list. |

For the first plan, use a gate that already has a quotation. Compare today's
route with the proposed one on the same case. Record whether the person had to
copy an identifier, restate the subject, hunt for the source or recover a lost
draft. Repeat with a missing quotation, a paused Desk and a replaced landing.
Use deterministic tests for selection, access and stale actions. Judge the
quality of an answer separately with small [eval cases](manual/evals.md).

Keep each behaviour's manual and verification with the step that changes it.
Put observations, cost and remaining friction in the task or plan summary.
Stop expanding the design when the person can reliably reach a decision. A
new agent, an automatic ranking system and [plugin adoption](manual/plugins/design.md)
are all outside this block.
