# What the author is given of a review

Proposed 2026-11-29, open to the person, from Orchestrator.inc's reviewer and from vibe-kanban
(notes under `research_notes/Multi agent coding orchestrator lessons/`). No plan owes these.
Checked in `src/` on 2026-12-18.

- **Findings, not the verdict's framing.** An author sent back with a whole review can end up
  answering the reviewer's summary. **Partly built:** a review's result is now made from the
  findings of its report. A review that sent no report, or a failed one that reported
  nothing, is still given as its free text. Whether loops get shorter has not been measured.
- **A finding states a cause, a trigger and a consequence, and the reviewer looked for a
  counterexample and found none.** For the verifier's role text. A finding today has a kind, title
  and detail; the form asks for no cause or trigger.
- **A verdict names the commit it judged.** The driver already orders review after work, so a
  stale verdict cannot pass a gate. Recording the commit in the event would let the page show
  which work a verdict was about. No such field was found in `Events.cs`.
- **The person's send-back can be located.** Comments on lines of the diff become one block of the
  next prompt: path, line, quoted line, comment. Keep them in `GateSentBack` and `Retried`, so a
  reload does not lose them. Not built: a send-back takes one note.
