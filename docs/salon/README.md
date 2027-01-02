# docs/salon

Everything salon knows about this project. `CLAUDE.md` and `AGENTS.md` point here; read what
the work touches, not all of it.

| Path | Read it for | In git |
|---|---|---|
| `concepts/` | salon's terms, one a file, `SAL-CN-<n>-<term>.md`: what each means and how salon treats it. Listed below | Yes |
| `manual/` | what is not a term: commands, workflows, the server, the page, installing. Listed below | Yes |
| `design.md` | a short map of what salon is for and intends. Before designing anything | Yes |
| [`delegation-design.md`](delegation-design.md) | what developers find difficult about delegating work, why they keep their CLI and how to test whether Salon helps | Yes |
| [`project-evals-design.md`](project-evals-design.md) | proposed comparison of Salon and a single coding agent on three briefs for a blackjack game | Yes |
| [`onboarding-design.md`](onboarding-design.md) | proposed first visit, bootstrap workflow, trial and adoption | Yes |
| [`distributed-contribution-design.md`](distributed-contribution-design.md) | proposed work reservations through Git and verification of untrusted contributions | Yes |
| [`ci-design.md`](ci-design.md) | proposed unattended workflows, CI verification, gates across runners and coordination | Yes |
| `roadmap.md` | the outcomes salon is working towards, in tracks, and which plan is to finish each. Before proposing or writing a plan; it gives a command that prints it in brief | Yes |
| `styles/` | [layout](styles/layout.md), [visual style](styles/visual.md), [tables, forms and inspectors](styles/widgets.md), [language](styles/language.md) and [audits](styles/audit.md) | Yes |
| `plans/` | active plans: `SAL-PL-<n>-<name>.md` with an address, `<feature>_plan.md` without | Yes |
| `plans/done/` | plans whose required steps are all verified | Yes |
| `plans/declined/` | plans declined before approval | Yes |
| `tasks/<task>/summary.md` | the record of one task, with `outcome.md`; the rest of its folder is not committed | Those two only |
| `plan-runs/<address>/summary.md` | the record of one approved plan; its log is not committed | Summary only |
| `salon.json` | this repository's configuration: models, checks, scopes, tools, `contextFiles` | Yes |
| `catalogue.json` | the next number of each kind of address; only salon writes it | Yes |

## Concepts

A concept is cited by its address, so a pointer to it holds wherever its text moves.
`catalogue.json` holds the next number.

| Address | Term | Read it for |
|---|---|---|
| SAL-CN-1 | Address | shortcodes, parts beneath a thing, who gives addresses |
| SAL-CN-2 | Task | its name, its merge, its branch and tags, declining and archiving |
| SAL-CN-3 | Escalation | what a waiting task needs; a step that fails, `cannot_do`; what goes up from a plan, and the owner's and Desk's tools for it |
| SAL-CN-4 | Limit | spending in each period, weights, `salon allow` |
| SAL-CN-5 | Running | how many tasks run at once |
| SAL-CN-6 | Claim | memory and processors, the machine's queue, `budget.json` |
| SAL-CN-7 | Plan | the plan's document, marks, territory, approval, declining, its summary |
| SAL-CN-8 | Plan step | tasks of a plan, `--builds`, when the server starts a step, `plan_step` |
| SAL-CN-9 | Plan's branch | taking in the repository's branch, conflicts, mends |
| SAL-CN-10 | Gate | landings, and approving, sending back or reverting them |
| SAL-CN-11 | Plan change | `propose_change`, and approving one |
| SAL-CN-12 | Plan owner | its note, its turns, `brief` |
| SAL-CN-13 | Plan budget | what a plan may spend, and what stops at it |
| SAL-CN-14 | Board | a repository's posts for its agents and the person, their expiry and archiving |
| SAL-CN-15 | Pause | pausing, resuming and aborting a repository, agent, plan or task |
| SAL-CN-16 | Reference | naming one record of a log as it stood, how it resolves and the links made with it |
| SAL-CN-19 | Feedback | what the person gives on salon: its kinds, states and rules |
| SAL-CN-20 | Merge queue | the order in which approved tasks of no plan merge into a branch |
| SAL-CN-21 | Follow-up | work left to the person by something ended: ready, not yet due or failed |

## The manual

| File | Read it for |
|---|---|
| [`manual/getting-started.md`](manual/getting-started.md) | configuring a repository and running a first task with Claude Code or Codex |
| `manual/commands.md` | `salon decide`, `retry`, `decline` and the rest; `salon plan` and its commands |
| `manual/workflows.md` | the built-in workflows, `docs` and `plan`, and `look` |
| `manual/server.md` | `salon serve`, `salon repos`, the data folder, the Desk and its notes, rights |
| `manual/page.md` | the page's paths, its three layers, the plane, the bar, archiving, `serve --mock` and its scenes |
| `manual/installing.md` | `salon install`, versions, the launcher, API keys |
| `manual/architecture.md` | the projects, processes and providers, where a step may write, the task's records, friction |
| [`manual/plugins/design.md`](manual/plugins/design.md) | proposed plugin boundaries and how to check them in salon's own code |
| [`manual/plugins/evidence.md`](manual/plugins/evidence.md) | what enforces salon's boundaries, what verification costs and the decision on the compiler check |
| `manual/providers.md` | what an adapter does: its registration, the duties of a step and of a conversation, adding one, a provider without conversations |
| `manual/evals.md` | `salon eval`: cases, calibration, results, the baseline |
| `manual/compression-baseline.md` | what `salon measure` gave before the compression note, which later measurements are compared with |
| `manual/turn-cost-baseline.md` | what `salon measure --turns` gave before a new session after a long break, which later measurements are compared with |
| `manual/session-trial.md` | the trial of fresh, kept and compressed author sessions: its arms, how they are measured and what it showed |
| [`manual/worker-memory-baseline.md`](manual/worker-memory-baseline.md) | RAM per task process, what the heap held and how much two experiments saved |
| [`manual/status-lines.md`](manual/status-lines.md) | each line that salon words itself for a conversation, as the code writes the line and as the line will read; removed when `SAL-PL-120h` builds |
| [`manual/server-memory.md`](manual/server-memory.md) | how to measure the running server's memory, and places for three readings by type and by capability |

The concepts and the manual say what is built, and change with the code; `design.md` maps what
salon intends.

## Frictions

A friction goes in the Friction section of the summary of the work it arose in; for work done by
hand, in `tasks/<yyyymmdd-hhmm>-<slug>/summary.md`. Its fix is tracked by a plan step or a task.

## Plans

- Open a plan before anything multi-file, multi-concept or multi-session.
- Sections: Goal, Steps, Stretch. Add Current state, Design, Alternatives considered and
  Decisions when the work needs them.
- Each step is a checkbox that maps to verifiable code state, not an intention.
- A step is ticked only after someone other than its author has verified it against the code.
- When every required step is verified, the plan moves to `plans/done/`. Stretch items never
  block that.
- A plan declined before approval moves to `plans/declined/`, and its address stays taken.
