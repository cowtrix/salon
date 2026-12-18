# How long a CLAUDE.md should be, and what it should hold

Research date: 2026-12-08. Read that day: Anthropic's Claude Code pages "Memory"
(`code.claude.com/docs/en/memory`) and "Best practices" (`.../best-practices`); Gloaguen et al.,
"Evaluating AGENTS.md: Are Repository-Level Context Files Helpful for Coding Agents?"
(arXiv 2602.11988, v3 of 2026-09-29); HumanLayer, "Writing a good CLAUDE.md" (2025-11-25).
Search results only, not read through: a study of 2,303 context files (arXiv 2511.12884) and a
two-agent ablation (arXiv 2607.27250). The first 40,000 characters of each page were read
word for word and the rest from a summary; where a point rests on the summary it says so.

The human, 2026-12-08: "compress Claude.md into a map, not an encyclopedia. First, research
the best effective length and structure for claude.md, and then try to make it fit. Then,
apply the same logic to our Agents.md (which can effectively reference the same docs map)".

## The short of it

- **Length.** Anthropic: "target under 200 lines per CLAUDE.md file. Longer files consume more
  context and reduce adherence." HumanLayer: under 300, "shorter is even better"; their own is
  under 60. Salon's was 537 lines and 39,500 characters, with `AGENTS.md` imported into it.
- **Content.** Anthropic: "facts Claude should hold in every session: build commands,
  conventions, project layout, 'always do X' rules", and "only write down what Claude can't
  find by reading the repo", including "anything you've had to correct twice already".
  Procedures, and rules for one area only, belong in skills or path-scoped rules.
- **Measured effect.** Gloaguen et al. found that context files move task success little
  (developer-written: about +2.4%, not significant) and raise cost by about 20%. Agents follow
  what the files say: the cost is more exploration and testing. Repository overviews "are not
  helpful". The files are "useful for specifying non-standard coding practices". Their advice:
  include only what is "not already present in the README (e.g., specific conventions or
  non-functional requirements)". Per the summary, length itself had no strong effect.
- **Imports are not progressive.** An `@file` import "is expanded and loaded into context
  alongside the CLAUDE.md that references it". Salon's `@AGENTS.md` costs its full length in
  every session. A plain path in backticks costs a line, and the file is read when needed.
- **Emphasis does not fix a rule that is ignored.** Anthropic: "adding IMPORTANT probably won't
  fix it"; a rule ignored despite emphasis "belongs in a hook".

## What the sources say

### Anthropic

- Under 200 lines a file. A file over the limit is warned about at start and in `/status`
  (from the summary).
- Belongs: build and test commands, conventions, layout, "always do X" rules; where the code
  misleads; decisions not written elsewhere.
- Does not belong: what the code shows. Multi-step procedures go in skills, which load when
  relevant. Rules for one part of the tree go in `.claude/rules/` with a `paths:` list, which
  loads when Claude reads or writes a matching file.
- A `CLAUDE.md` in a subfolder loads when Claude first touches a file there. An import loads
  with its importer, four hops deep at most. HTML comments are stripped before injection.
- Prune: review the files from time to time for what is outdated or contradicts itself.

### Gloaguen et al.

- 138 tasks from 12 Python repositories that carry their own context files, and SWE-bench
  Lite. Claude Code with Sonnet 4.5, Codex with GPT-5.2 and GPT-5.1 mini, Qwen Code.
- Generated files cut success slightly; developer files raised it slightly; neither change is
  significant. Developer files beat generated ones by about 7% (p=0.038).
- Cost rose by about 20% (generated) and 23% (developer). With Sonnet 4.5 a task cost $1.15 with
  no file and $1.30 with the developer's file.
- Tools a file named were used far more (from the summary). A file that repeats the docs adds
  cost and no success.

### HumanLayer

- Claims "frontier thinking LLMs can follow ~150–200 instructions with reasonable consistency",
  with Claude Code's own system prompt spending about 50. The post says this is not rigorously
  measured; treat it as a rough figure.
- Progressive disclosure: task-specific files in a folder, each listed in `CLAUDE.md` with a
  line saying when to read it. "Prefer pointers to copies."
- Leave out style rules a linter or the build can hold, and long lists of commands.

## Against salon

### What salon's CLAUDE.md held

| Part | Lines | Every session? |
|---|---|---|
| What salon is, where things are | 24 | yes |
| `@AGENTS.md` (imported whole) | 109 | yes: the code's rules |
| Build and test by hand | 10 | yes |
| "A task that waits": commands, tasks, plans, workflows, `look` | 365 | no: a manual of salon's behaviour |
| The server | 28 | in part |
| The page | 45 | when working on the page |
| Installing | 31 | in part: three rules matter every time |
| Process | 19 | yes |

Two thirds of the file was a manual of how salon behaves, written as one long section. It is
accurate and much of it is cited from plans ("`CLAUDE.md`, 'The page'"). It is also the
content Gloaguen et al. found does nothing: it describes the system rather than saying how to
work in it, and it is read in sessions that never touch plans.

### Salon's agents never read CLAUDE.md

Claude Code is started so that a step reads no `CLAUDE.md` of its worktree
(`plans/standing_texts_plan.md`, step 1). A step gets what `salon.json` names in
`contextFiles`, which is `AGENTS.md`, put in its prompt. So `CLAUDE.md` is only for a person's
session by hand, and `AGENTS.md` is read in every step salon runs on this repository. Each
line of `AGENTS.md` therefore costs more often than any line of `CLAUDE.md`.

### No workflow writes CLAUDE.md

`plans/open_steps_triage.md` leaves steps open because
"no workflow writes `CLAUDE.md`" (C2; D1 and part of 11 for the same cause). A manual in files of its own under `docs/salon/` can be named
in a plan's territory, and could be added to the `docs` workflow's scope. That fixes the
triage's problem as a side effect.

## What was done

- The manual moved out of `CLAUDE.md`, word for word. Its terms became concepts (the `CN`
  kind of `concepts/SAL-CN-1-address.md`), SAL-CN-2 to SAL-CN-13 in `docs/salon/concepts/`, each a
  definition written for it and then the paragraphs moved whole: task, escalation, limit,
  running, claim, plan, plan step, plan's branch, gate, plan change, plan owner, plan budget.
  What is not a term stayed in `docs/salon/manual/`: `commands.md`, `workflows.md`,
  `server.md`, `page.md`, `installing.md`. The human, 2026-12-08: "Arguably, this concept of
  the 'manual' should be the `CN` entity which already exists?" A concept is cited by
  address, so a plan's pointer holds when its text moves, and the `docs` and `plan`
  workflows already write `docs/salon/concepts/**`. The addresses were written by hand, with
  `"CN": 14` added to `catalogue.json`; the allocator reads any kind it finds there.
  A concept's file carries its term after the address, `SAL-CN-10-gate.md`, as a plan's does,
  so a person can tell the files apart; nothing in the code reads the name. Open plans that
  cited a section of `CLAUDE.md` for a step not yet done now cite the concept or the manual.
- `CLAUDE.md` became a map: what salon is, where things are, the manual's files with a line
  each on when to read them, building by hand, the install rules that bite, and the process.
- `docs/salon/README.md` became the map of `docs/salon/`, which both `CLAUDE.md` and
  `AGENTS.md` point to.
- `AGENTS.md` was already under 200 lines and almost all of it is the kind that helps: commands,
  invariants, conventions not shown by the code. It gained a pointer to the map and the manual (109 lines to 116), and kept the
  rest.

## Left open

- The `@AGENTS.md` import still loads `AGENTS.md` whole into a session by hand. That is wanted
  while working on the code, which is most sessions; a backtick path would save 109 lines in a
  session that only runs salon.
- The built-in `docs` workflow (`src/Salon.Engine/Templates/docs.json`) does not write
  `docs/salon/manual/**`. `salon.json` now does: its `docs` scope holds the manual, with
  `concepts` and `manual` as narrower scopes inside it that a step may name beside `code`, and
  the checks ignore the manual.
- Path-scoped rules (`.claude/rules/` with `paths:`) would load the page's manual only when a
  file under `src/Salon.UI/` is touched. Not used: salon's agents read no `.claude/` files, so it
  would help only sessions by hand.
