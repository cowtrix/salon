# Code with Claude workshops: what salon can learn

Research date: 2026-12-05. Source: github.com/anthropics/cwc-workshops at commit `2c65d16`
(2026-11-04), read from a shallow clone; nothing in it was run. Paths are relative to that
repository. Quotes are from its files. Each "For salon" paragraph is a mapping made by the
reader, not something the repository shows. Claims about salon were checked against
`src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` and `CLAUDE.md` only, unless a line says
otherwise.

## What it is

Materials from Anthropic's "Code with Claude" 2026 workshops, each a hands-on session of 45 to
90 minutes. Apache-2.0. The README says "Not maintained and not accepting contributions."
Created 2026-05-06; most of it is from May 2026, `building-blocks/` is from November.

About four fifths teaches Claude Managed Agents, Anthropic's hosted agent runtime, and the plain
Messages API. It has nothing on Claude Code's headless flags, hooks, the Agent SDK, sandboxing
of a local agent, prompt caching, worktrees or review before merge.

| Folder | What it teaches |
|---|---|
| `building-blocks/` | Six one-file Python programs on the Messages API: code execution with the Files API, programmatic tool calling, tool search, the advisor tool, effort, the memory tool with context editing. |
| `rightmodel/` | No code. One skill, `.claude/skills/eval-audit-and-sweep/`: a checklist for auditing an eval (`references/audit.md`) and a recipe for sweeping model, thinking and effort and reporting cost per success (`references/sweep.md`). |
| `eval-driven-agent-development/` | A slide-deck agent improved against a small eval. Graders are one file each, code (`src/graders/code/*.ts`) or an LLM judge with structured output (`src/graders/judge/*.ts`). A pinned baseline gives deltas (`src/eval-runner.ts`). Each round changes one lever (`solutions/*.agent.yaml`). |
| `agent-decomposition/` | A 402-line system prompt, 12 tools and 3 fixed subagents taken apart into a 15-line prompt, skills loaded when needed and code execution. Twelve eval tasks (`evals/tasks.yaml`, `evals/graders.py`) show what each change flips. |
| `how-we-claude-code/` | Phases 1 and 2 are short prompts. Phase 3 (`phase-3-verify/`) is a React app built so that an agent can verify each component as it runs. |
| `ship-your-first-managed-agent/` | An on-call dashboard built in four parts, each gated by `check.py --part N` against the live API. |
| `agent-battle/` | A contest to configure an agent that drives a Minecraft bot. The useful part is `harness/probes.py`. |
| `agents-that-remember/` | README only: memory stores, and "Dreaming", a batch job that reads past transcripts and writes a consolidated store. |
| `production-ready-agent/` | A coordinator and four sub-agents: session events, outcomes, a person's confirmation of a tool call, credentials in a vault. |
| `research-desk/` | A lead agent that dispatches one analyst session per ticker, with bounded fan-out, shared memory and an outcome rubric. |

## An eval for standing texts

Where: `eval-driven-agent-development/src/graders/types.ts`, `src/eval-runner.ts`,
`solutions/*.agent.yaml`; `agent-decomposition/evals/tasks.yaml`, `evals/graders.py`,
`evals/reference_scores.json`.

The pattern:

- A small fixed set of tasks, 5 to 12, each tagged `regression` or `failure-mode`.
- Each grader is one column of a scorecard, `code` or `judge`: "Adding a metric to the eval =
  appending one of these to GRADERS".
- A pinned baseline: "Deltas always compare against the pinned baseline... not the
  immediately-previous run — so re-running the same round shows movement vs. the naive starting
  point, not noise."
- A stated noise floor: "LLM variance is ±8pt per run", with a reference range.
- Three verdicts, PASS, PASS-SLOW and FAIL. PASS-SLOW is right but over the token or time
  budget.
- One lever per round. One round goes back to the naive prompt on a larger model, to compare the
  model with the prompt.

For salon: nothing today says whether a change to `src/Salon.Core/Texts/*.md` made an agent
better. A fixed set of small tasks on a fixture repository with known answers could be run
against a changed text and scored from salon's own task logs: the review's verdict, the checks,
`cannot_do` calls, tokens, steps. PASS-SLOW fits weighted budgets. It spends money, so it is of
the `live` tier.

## Decision probes

Where: `agent-battle/harness/probes.py`.

> "Each probe is a synthetic game state + a rubric. We send the state to the participant's
> actual CMA agent (same system/skills/MCP/model), capture the first action it would take, and
> score it. ~10s per probe"

For salon: a cheap first tier of the eval above. Give the real standing text a made-up situation
and score only the first tool call. An owner told a step is ready: does it `brief`? An owner
told a check failed on the branch: `mend` or `pass_up`? An author given a task that cannot be
done: `cannot_do`? A reviewer given a difference with a planted defect: does it fail it? One
turn each. `audit.md` adds "both-directions coverage": probe that the owner does not `mend`
where it should pass up, as well as that it does where it should.

## The reviewer as a judge

Where: `rightmodel/.claude/skills/eval-audit-and-sweep/references/audit.md`, section 4.

Salon's reviewer is an LLM judge, and the checklist's points on judges bear on it:

- Self-preference: "Check whether the judge model is from the same family as any model under
  test. Judges tend to prefer outputs that resemble what they would have written. Using a judge
  from a different provider, or a jury of judges from different families with a majority vote,
  mitigates this." It says family or provider, not only a different model. Salon reaches Claude
  Code alone, so that is out of reach today.
- Tested on known negatives: "Write a deliberately wrong-but-plausible answer and confirm the
  grader fails it." This is a mutation check, put as calibration of the judge: plant a defect in
  a difference and count how often the reviewer fails it.
- Atomic checks over one score: separate yes-or-no checks, "preferably use separate independent
  LLM calls for each property". Salon's verifier returns one verdict under `--json-schema`.
- A failure of the infrastructure is kept apart from a failure of the work, and no answer is
  not a negative answer. Phase 3 of `how-we-claude-code` makes the same split, BLOCKED against
  FAIL. Salon records a check killed by a shutdown, or one that failed because the machine was
  starved, as a failed check (seen 2026-12-04).
- The grader is versioned with the tasks: record which review text gave each verdict.
- Calibrated against a person's labels: the person's decisions at gates are such labels.

## A page built to be verified

Where: `how-we-claude-code/phase-3-verify/README.md`, `src/verify/core/types.ts`,
`src/verify/matrix.test.ts`, `src/verify/verifiers/`.

A picture is the dear and lossy way to check a page. The app declares a surface a machine reads:

1. Components write `data-verify-*` attributes that state their condition. "Verifiers and
   agents read the DOM contract, not React internals."
2. Each unit declares fixtures and invariants. A fixture marked `probe: true` is adversarial,
   and a unit with none fails: "a unit with zero probe fixtures has only replayed the happy
   path".
3. Every unit and fixture has a deep link, `/verify/:unit/:fixture`, which mounts that unit
   alone in a known state.
4. Verifiers plug in: schema, invariants, DOM contract, accessibility.
5. `window.__verify.manifest() / current() / runAll()` is the agent's handle.
6. One code path serves the dashboard, the agent and CI, with verdicts PASS, FAIL, BLOCKED and
   SKIP. "A false PASS ships bugs, a false FAIL costs one more look."

One fixture is made to fail and is asserted to fail, which shows the framework catches a lie.

For salon: `serve --mock <scene>` with `?at=` is already the third idea, a scene at a time. The
first two are missing. World nodes could state their kind, status and counts in attributes, and
invariants could be asserted for each scene in the first tier with no browser: the selected node
is in the scene, counts add up, no label runs past so many words. `look` could return that
contract as JSON beside the picture. That this ports to Blazor is not shown by the repository.

## Smaller points

- **Effort before model** (`building-blocks/05_effort.py`, `sweep.md`): "Effort is the dial to
  reach for before you reach for a different model." The sweep reports
  `cost_per_success = total_cost / passes`: "A model that is 3x cheaper per call but passes half
  as often is not actually cheaper." Salon passes `--model` and no effort. Whether Claude Code
  takes an effort setting when headless was not checked.
- **The advisor tool** (`building-blocks/04_advisor.py`): a cheap model asks a stronger one
  within a turn, bounded by `max_uses`. Messages API only, in beta. For salon an idea, not
  something to take up: a cheap author that may ask once at a point of judgement.
- **Outcomes with a rubric** (`research-desk/prompts/analyze_rubric.md`): what done looks like,
  as numbered criteria graded "each criterion independently", with a criterion for honesty.
  For salon: a step's line and its brief as numbered criteria the review answers one by one.
  `analyze_task.md` has a field `embedded_instructions_flag`, where the agent says whether what
  it read held text like instructions: a cheap tripwire for the `fetch` right.
- **Typed hand-overs** (`agent-decomposition/README.md`): an eval task fails because a subagent
  said "medium confidence" in prose and the number was lost. The fix is a JSON contract. For
  salon: a task's summary with fixed fields, what was ruled out, what was left undone, which
  files matter.
- **Knowledge loaded when needed** (`agent-decomposition/README.md`): "The knowledge didn't
  shrink — 402 prompt lines became 400 skill lines. The difference is *when* they're in
  context." And from `agent-battle`: a tool the prompt does not name is never called. Salon
  passes `--disable-slash-commands`; whether that turns skills off was not checked. The owner's
  and the Desk's standing texts carry everything on every turn.
- **Memory and context editing** (`building-blocks/06_memory.py`,
  `agents-that-remember/README.md`): old tool results are cleared past a threshold; memory is
  split into a store that is read only and a notebook that is written. For salon: a notebook for
  a plan's owner that outlives a lost session; a pass over finished tasks' Friction that
  proposes changes to the Desk's notes.
- **Self-review in the author's text** (`eval-driven-agent-development/solutions/03-qa-loop.agent.yaml`):
  "Assume there are problems. Your job is to find them." Cheap, worth having for work with
  `look`, and not independent verification.
- **Resumable runs** (`sweep.md`): skip a cell "only when its results file contains the expected
  number of examples, not merely when the file exists".

## Where it pulls against salon

- Fixed roles. `agent-decomposition` counts "Hardcoded subagents: 3 → 0" as a gain. Salon's
  workflow is designed per task, so the choice is still made per task. What applies: a step
  whose output is small and mechanical should be code.
- Author and judge of one family, as above.
- One verdict from the reviewer, as above.
- Prompts that grow: "Every piece was a reasonable decision when it was added. The aggregate is
  the problem." Its remedy is loading on demand, with an eval to show nothing was lost.

## Not relevant

The Managed Agents plumbing (the `ant` command, agent and environment files, session events,
vaults, deployments); the Next.js and Streamlit pages; the Minecraft bot and its leaderboard;
phases 1 and 2 of `how-we-claude-code`; code execution with the Files API.

## Not read or not checked

Skimmed only: `rightmodel/TAU_BENCH_SETUP.md`, `agent-battle/bot/*`,
`research-desk/.claude/skills/workshop/SKILL.md`, `agent-decomposition/agents/cma.py`,
`how-we-claude-code/phase-3-verify/docs/verification.html`, and the page components throughout.
The API features in `building-blocks/` carry beta flags and were not checked against current
documentation. `docs/salon/design.md` was searched, not read.
