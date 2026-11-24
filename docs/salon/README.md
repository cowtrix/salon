# docs/salon

Everything salon knows about this project.

| Path | What | In git |
|---|---|---|
| `design.md` | Salon's own design: decisions, proposals, open points | Yes |
| `plans/` | Active plans, one per feature, `<feature>_plan.md` | Yes |
| `plans/done/` | Plans whose required steps are all verified | Yes |
| `runs/<run-id>/summary.md` | Record of one run | Yes |
| `runs/<run-id>/` (the rest) | Event log, transcripts, diffs | No |
| `boards/` | Agent message boards | No |

## Plans

- Open a plan before anything multi-file, multi-concept or multi-session.
- Sections: Goal, Steps, Stretch. Add Current state, Design, Alternatives considered and
  Decisions when the work needs them.
- Each step is a checkbox that maps to verifiable code state, not an intention.
- A step is ticked only after someone other than its author has verified it against the code.
- When every required step is verified, the plan moves to `plans/done/`. Stretch items never
  block that.
