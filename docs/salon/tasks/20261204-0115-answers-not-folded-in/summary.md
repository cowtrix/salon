# A planner's answered choices were folded into its plan by hand, three times

The human, 2026-12-04: "note that this is not the first time this intervention has been
needed. We should review how we fold in feedback to ensure that the status of that choice
has been properly recorded."

## What happened

A planner that offers choices with `proceedsMeanwhile` writes the plan on the option it
elevates and lists each choice under "Open". The person answers at the gate with
`salon answer <task> <question> --option <letter>`. The reply is recorded in the task's log
and nothing else: the document still says the choice is open, and the gate stays shown.

- **SAL-PL-11 (SAL-TK-127).** Seven choices, each answered with the
  elevated option. I sent the gate back with the note "Move them from Open to Decided, dated
  2026-12-03, and change nothing else." The planner's fourth attempt, its check and its review
  did that.
- **SAL-PL-12 (SAL-TK-130).** Six choices, the same. Sent back with the same
  note, and a fourth attempt again.
- **SAL-PL-13 (SAL-TK-139).** Five choices, the same. The gate was approved a minute after the
  replies, so the plan reached `main` with all five still under "Open". I moved them by hand
  in the commit that carries this write-up.

## What it cost

The two fourth attempts came to about 94,000 and 112,000 tokens, uncached input and output,
unweighted, for an edit that changes no decision. Each also cost a send-back, a wait, and a
second reading of the gate. The third time it cost a plan approved with its record wrong.

## Why

- Nothing joins a reply to the plan's document. The reply is in the log; "Open" is prose the
  planner wrote, and no code knows which entry a reply answers.
- A reply does not withdraw the gate, so a document that no longer says what was decided can
  be approved, as SAL-PL-13 was.
- Folding in was left to whoever noticed, which was me, twice, and nobody the third time.
  That is the same fault as asking an agent to leave a prefix out: a rule held by attention
  rather than by code.

## What would make it hold

1. **Salon folds a reply in itself.** The planner writes each open choice in a fixed form
   keyed by its question's number. When a reply takes the option the plan was written on,
   salon moves that entry to "Decided" with the option, the person and the date, in a commit
   on the task's branch, with no agent. Only a reply that takes another option, or adds
   text, sends the task back to the planner, with the reply as the note.
2. **A gate is not shown while a reply is not in the document.** A reply at the gate
   withdraws it until the document records the reply, as a merged task withdraws a plan's
   gate.
3. **The plan's check says so.** `salon plan check`, and so `salon plan approve`, refuses a
   plan with an entry under "Open" whose question has been answered, naming the question.
