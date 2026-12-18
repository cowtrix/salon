# The project's salon folder

Open points and proposals about `docs/salon/` that are not built. Checked in `src/` on
2026-12-18. No plan owes them. The secret scan is in `security-gaps.md`.

- **Summary volume.** Small tasks are frequent, so one folder and file each may be more history
  than wanted. Proposed: keep them all until it proves noisy; else one line each in a monthly file.
- **Docs generators and searches** may pick up the folder. Most search tools skip ignored files; a
  docs generator may need an exclude rule.
- **Paths are overridable.** A project with its own convention points `salon.json` at it (for
  example `"plans": "docs/plan"`), so that adopting salon moves no files. `SalonConfig` has no such
  setting.
- **An explicit prune command** removes old tasks. Nothing is deleted automatically, and no such
  command exists.
- **Triage floors** in `salon.json` (protected paths, size limits): see `triage.md`.

## Parts of the record that are not built

- **Front matter in the task summary,** for machines to read when triage is tuned: task id,
  times, description, plan and step, tier and why, workflow, how the task stopped, cost and
  salon version. `SummaryWriter` writes no front matter block.
- **`stretch_goals.md`, harvested from plans.** No code in `src/` writes or reads it.

## Two rules of state, proposed to be written down

Proposed 2026-11-29, open to the person. Salon already keeps both, so only the writing down is
open:

- A status is never stored when it can be derived from the log.
- A failed probe is not proof of death: a process is taken for gone only when it clearly is, and
  its pid has not been reused.
