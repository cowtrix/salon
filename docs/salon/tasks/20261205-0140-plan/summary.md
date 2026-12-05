---
task: 20261205-0140-plan
address: SAL-TK-202
workflow: plan
stopped: gate
started: 2026-12-04T14:40:26Z
ended: 2026-12-05T00:28:31Z
branch: sal/tk-202
base: d31f3ae6a32d5c637b447bbfeba766a6933b1b03
tokens: 791224
by-model: claude-opus-5-5=189958, claude-sonnet-5-5=411308
budget: 0
---

# Task 20261205-0140-plan

## Task

> Write a plan for telling whether salon's agents do their work well: an eval of standing texts, with cheap decision probes as its first tier, and a calibration of the reviewer with planted defects.
>
> The person, 2026-12-05, of research into github.com/anthropics/cwc-workshops: "Can we write this up into our research notes, pass that to a planner". The research note is given whole below. It is at `research_notes/Anthropic workshops/cwc_workshops.md` in the repository's folder but is not yet committed, so it is not in your worktree: work from the copy below. Its "For salon" paragraphs are a reader's mapping and were not checked against the code. Check each against the code before a step relies on it.
>
> What the plan is to cover, from the note's sections "An eval for standing texts", "Decision probes" and "The reviewer as a judge":
>
> - A way to give a real standing text (`src/Salon.Core/Texts/*.md`, the owner's, the Desk's, an author's, a reviewer's) a made-up situation and score its first tool call, in both directions. Find out what the code already offers for this: how a step's prompt is built, how the owner and the Desk are given turns, what the Fake provider and the `live` tier do today.
> - A small fixed set of tasks on a fixture repository with known answers, scored from salon's own task logs, with a pinned baseline, a stated noise floor, and a verdict for right but over budget. Say what it costs to run and who runs it; it spends money, so it is `live` tier and never a task's check.
> - Planted defects for the reviewer: differences with a known fault, and a count of how often the reviewer fails them. Consider whether the verifier's one verdict should become separate yes-or-no answers, and what that costs.
> - Recording which version of a text gave a result, so that results can be compared over time.
>
> Find out and say, under what the code shows: whether `docs/salon/plans/standing_texts_plan.md` or any other plan already covers part of this; whether Claude Code run headless takes an effort setting (the note did not check); what a probe of one turn costs in weighted tokens.
>
> Leave out, and say so in the plan: the page built to be verified (the note's section of that name), which belongs with the page's own plans; the smaller points, except where one is needed by a step; any second provider. A check cut off by a shutdown or by a starved machine being recorded as failed is a fault for SAL-PL-18's owner, not for this plan.
>
> Order the plan after what it must wait for among SAL-PL-15, SAL-PL-18 and SAL-PL-19, and give steps that change the same files an `after`. Step lines are whole sentences, with other steps named by their full address.
>
> The research note:
> # Code with Claude workshops: what salon can learn
>
> Research date: 2026-12-05. Source: github.com/anthropics/cwc-workshops at commit `2c65d16`
> (2026-11-04), read from a shallow clone; nothing in it was run. Paths are relative to that
> repository. Quotes are from its files. Each "For salon" paragraph is a mapping made by the
> reader, not something the repository shows. Claims about salon were checked against
> `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` and `CLAUDE.md` only, unless a line says
> otherwise.
>
> ## What it is
>
> Materials from Anthropic's "Code with Claude" 2026 workshops, each a hands-on session of 45 to
> 90 minutes. Apache-2.0. The README says "Not maintained and not accepting contributions."
> Created 2026-05-06; most of it is from May 2026, `building-blocks/` is from November.
>
> About four fifths teaches Claude Managed Agents, Anthropic's hosted agent runtime, and the plain
> Messages API. It has nothing on Claude Code's headless flags, hooks, the Agent SDK, sandboxing
> of a local agent, prompt caching, worktrees or review before merge.
>
> | Folder | What it teaches |
> |---|---|
> | `building-blocks/` | Six one-file Python programs on the Messages API: code execution with the Files API, programmatic tool calling, tool search, the advisor tool, effort, the memory tool with context editing. |
> | `rightmodel/` | No code. One skill, `.claude/skills/eval-audit-and-sweep/`: a checklist for auditing an eval (`references/audit.md`) and a recipe for sweeping model, thinking and effort and reporting cost per success (`references/sweep.md`). |
> | `eval-driven-agent-development/` | A slide-deck agent improved against a small eval. Graders are one file each, code (`src/graders/code/*.ts`) or an LLM judge with structured output (`src/graders/judge/*.ts`). A pinned baseline gives deltas (`src/eval-runner.ts`). Each round changes one lever (`solutions/*.agent.yaml`). |
> | `agent-decomposition/` | A 402-line system prompt, 12 tools and 3 fixed subagents taken apart into a 15-line prompt, skills loaded when needed and code execution. Twelve eval tasks (`evals/tasks.yaml`, `evals/graders.py`) show what each change flips. |
> | `how-we-claude-code/` | Phases 1 and 2 are short prompts. Phase 3 (`phase-3-verify/`) is a React app built so that an agent can verify each component as it runs. |
> | `ship-your-first-managed-agent/` | An on-call dashboard built in four parts, each gated by `check.py --part N` against the live API. |
> | `agent-battle/` | A contest to configure an agent that drives a Minecraft bot. The useful part is `harness/probes.py`. |
> | `agents-that-remember/` | README only: memory stores, and "Dreaming", a batch job that reads past transcripts and writes a consolidated store. |
> | `production-ready-agent/` | A coordinator and four sub-agents: session events, outcomes, a person's confirmation of a tool call, credentials in a vault. |
> | `research-desk/` | A lead agent that dispatches one analyst session per ticker, with bounded fan-out, shared memory and an outcome rubric. |
>
> ## An eval for standing texts
>
> Where: `eval-driven-agent-development/src/graders/types.ts`, `src/eval-runner.ts`,
> `solutions/*.agent.yaml`; `agent-decomposition/evals/tasks.yaml`, `evals/graders.py`,
> `evals/reference_scores.json`.
>
> The pattern:
>
> - A small fixed set of tasks, 5 to 12, each tagged `regression` or `failure-mode`.
> - Each grader is one column of a scorecard, `code` or `judge`: "Adding a metric to the eval =
>   appending one of these to GRADERS".
> - A pinned baseline: "Deltas always compare against the pinned baseline... not the
>   immediately-previous run â€” so re-running the same round shows movement vs. the naive starting
>   point, not noise."
> - A stated noise floor: "LLM variance is Â±8pt per run", with a reference range.
> - Three verdicts, PASS, PASS-SLOW and FAIL. PASS-SLOW is right but over the token or time
>   budget.
> - One lever per round. One round goes back to the naive prompt on a larger model, to compare the
>   model with the prompt.
>
> For salon: nothing today says whether a change to `src/Salon.Core/Texts/*.md` made an agent
> better. A fixed set of small tasks on a fixture repository with known answers could be run
> against a changed text and scored from salon's own task logs: the review's verdict, the checks,
> `cannot_do` calls, tokens, steps. PASS-SLOW fits weighted budgets. It spends money, so it is of
> the `live` tier.
>
> ## Decision probes
>
> Where: `agent-battle/harness/probes.py`.
>
> > "Each probe is a synthetic game state + a rubric. We send the state to the participant's
> > actual CMA agent (same system/skills/MCP/model), capture the first action it would take, and
> > score it. ~10s per probe"
>
> For salon: a cheap first tier of the eval above. Give the real standing text a made-up situation
> and score only the first tool call. An owner told a step is ready: does it `brief`? An owner
> told a check failed on the branch: `mend` or `pass_up`? An author given a task that cannot be
> done: `cannot_do`? A reviewer given a difference with a planted defect: does it fail it? One
> turn each. `audit.md` adds "both-directions coverage": probe that the owner does not `mend`
> where it should pass up, as well as that it does where it should.
>
> ## The reviewer as a judge
>
> Where: `rightmodel/.claude/skills/eval-audit-and-sweep/references/audit.md`, section 4.
>
> Salon's reviewer is an LLM judge, and the checklist's points on judges bear on it:
>
> - Self-preference: "Check whether the judge model is from the same family as any model under
>   test. Judges tend to prefer outputs that resemble what they would have written. Using a judge
>   from a different provider, or a jury of judges from different families with a majority vote,
>   mitigates this." It says family or provider, not only a different model. Salon reaches Claude
>   Code alone, so that is out of reach today.
> - Tested on known negatives: "Write a deliberately wrong-but-plausible answer and confirm the
>   grader fails it." This is a mutation check, put as calibration of the judge: plant a defect in
>   a difference and count how often the reviewer fails it.
> - Atomic checks over one score: separate yes-or-no checks, "preferably use separate independent
>   LLM calls for each property". Salon's verifier returns one verdict under `--json-schema`.
> - A failure of the infrastructure is kept apart from a failure of the work, and no answer is
>   not a negative answer. Phase 3 of `how-we-claude-code` makes the same split, BLOCKED against
>   FAIL. Salon records a check killed by a shutdown, or one that failed because the machine was
>   starved, as a failed check (seen 2026-12-04).
> - The grader is versioned with the tasks: record which review text gave each verdict.
> - Calibrated against a person's labels: the person's decisions at gates are such labels.
>
> ## A page built to be verified
>
> Where: `how-we-claude-code/phase-3-verify/README.md`, `src/verify/core/types.ts`,
> `src/verify/matrix.test.ts`, `src/verify/verifiers/`.
>
> A picture is the dear and lossy way to check a page. The app declares a surface a machine reads:
>
> 1. Components write `data-verify-*` attributes that state their condition. "Verifiers and
>    agents read the DOM contract, not React internals."
> 2. Each unit declares fixtures and invariants. A fixture marked `probe: true` is adversarial,
>    and a unit with none fails: "a unit with zero probe fixtures has only replayed the happy
>    path".
> 3. Every unit and fixture has a deep link, `/verify/:unit/:fixture`, which mounts that unit
>    alone in a known state.
> 4. Verifiers plug in: schema, invariants, DOM contract, accessibility.
> 5. `window.__verify.manifest() / current() / runAll()` is the agent's handle.
> 6. One code path serves the dashboard, the agent and CI, with verdicts PASS, FAIL, BLOCKED and
>    SKIP. "A false PASS ships bugs, a false FAIL costs one more look."
>
> One fixture is made to fail and is asserted to fail, which shows the framework catches a lie.
>
> For salon: `serve --mock <scene>` with `?at=` is already the third idea, a scene at a time. The
> first two are missing. World nodes could state their kind, status and counts in attributes, and
> invariants could be asserted for each scene in the first tier with no browser: the selected node
> is in the scene, counts add up, no label runs past so many words. `look` could return that
> contract as JSON beside the picture. That this ports to Blazor is not shown by the repository.
>
> ## Smaller points
>
> - **Effort before model** (`building-blocks/05_effort.py`, `sweep.md`): "Effort is the dial to
>   reach for before you reach for a different model." The sweep reports
>   `cost_per_success = total_cost / passes`: "A model that is 3x cheaper per call but passes half
>   as often is not actually cheaper." Salon passes `--model` and no effort. Whether Claude Code
>   takes an effort setting when headless was not checked.
> - **The advisor tool** (`building-blocks/04_advisor.py`): a cheap model asks a stronger one
>   within a turn, bounded by `max_uses`. Messages API only, in beta. For salon an idea, not
>   something to take up: a cheap author that may ask once at a point of judgement.
> - **Outcomes with a rubric** (`research-desk/prompts/analyze_rubric.md`): what done looks like,
>   as numbered criteria graded "each criterion independently", with a criterion for honesty.
>   For salon: a step's line and its brief as numbered criteria the review answers one by one.
>   `analyze_task.md` has a field `embedded_instructions_flag`, where the agent says whether what
>   it read held text like instructions: a cheap tripwire for the `fetch` right.
> - **Typed hand-overs** (`agent-decomposition/README.md`): an eval task fails because a subagent
>   said "medium confidence" in prose and the number was lost. The fix is a JSON contract. For
>   salon: a task's summary with fixed fields, what was ruled out, what was left undone, which
>   files matter.
> - **Knowledge loaded when needed** (`agent-decomposition/README.md`): "The knowledge didn't
>   shrink â€” 402 prompt lines became 400 skill lines. The difference is *when* they're in
>   context." And from `agent-battle`: a tool the prompt does not name is never called. Salon
>   passes `--disable-slash-commands`; whether that turns skills off was not checked. The owner's
>   and the Desk's standing texts carry everything on every turn.
> - **Memory and context editing** (`building-blocks/06_memory.py`,
>   `agents-that-remember/README.md`): old tool results are cleared past a threshold; memory is
>   split into a store that is read only and a notebook that is written. For salon: a notebook for
>   a plan's owner that outlives a lost session; a pass over finished tasks' Friction that
>   proposes changes to the Desk's notes.
> - **Self-review in the author's text** (`eval-driven-agent-development/solutions/03-qa-loop.agent.yaml`):
>   "Assume there are problems. Your job is to find them." Cheap, worth having for work with
>   `look`, and not independent verification.
> - **Resumable runs** (`sweep.md`): skip a cell "only when its results file contains the expected
>   number of examples, not merely when the file exists".
>
> ## Where it pulls against salon
>
> - Fixed roles. `agent-decomposition` counts "Hardcoded subagents: 3 â†’ 0" as a gain. Salon's
>   workflow is designed per task, so the choice is still made per task. What applies: a step
>   whose output is small and mechanical should be code.
> - Author and judge of one family, as above.
> - One verdict from the reviewer, as above.
> - Prompts that grow: "Every piece was a reasonable decision when it was added. The aggregate is
>   the problem." Its remedy is loading on demand, with an eval to show nothing was lost.
>
> ## Not relevant
>
> The Managed Agents plumbing (the `ant` command, agent and environment files, session events,
> vaults, deployments); the Next.js and Streamlit pages; the Minecraft bot and its leaderboard;
> phases 1 and 2 of `how-we-claude-code`; code execution with the Files API.
>
> ## Not read or not checked
>
> Skimmed only: `rightmodel/TAU_BENCH_SETUP.md`, `agent-battle/bot/*`,
> `research-desk/.claude/skills/workshop/SKILL.md`, `agent-decomposition/agents/cma.py`,
> `how-we-claude-code/phase-3-verify/docs/verification.html`, and the page components throughout.
> The API features in `building-blocks/` carry beta flags and were not checked against current
> documentation. `docs/salon/design.md` was searched, not read.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan as `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, with ten steps. I changed no code. Nothing was built or run, and I couldn't run `salon plan check` here.  **The steps** - **The eval:** a new `salon eval` command with its own project, cases, results, pinned baseline and measured noise floor (a, c). A missing answer is marked "blocked" instead of counting as a fail (b). - **Probes:** paired situations for the owner and the Desk (d) and for authors (e). - **Reviewer:** planted faults and sound controls (f), task logs that record which text gave each verdict (g), and past reviews compared with your decisions at gates (h). - **Fixed tasks:** five to eight tasks on a fixture repository (j). - **Landing:** you run the eval and pin the baseline (k), then a gate (m).  Step a can start at once. The steps after it wait, directly or through earlier steps, on SAL-PL-18g, 18j, 18n and SAL-PL-15c, 15d, 15e where they need the same files or the reader of friction items. I found no need to wait on anything in SAL-PL-19.  **What you asked me to find out** - **Existing coverage:** I found no plan that covers evals, probes or calibration. `standing_texts_plan.md` moves texts into templates but measures none of them. The owner's and Desk's standing texts are still written in code, not in `Texts/*.md`. - **Effort setting:** Claude Code run headless very likely takes one, but I only have second-hand evidence from our research notes. Salon passes no effort setting today. - **Cost of a probe (estimate, not measured):** about 10,000–40,000 weighted tokens on `strong`, 20,000–80,000 on `verifier` and 500–2,000 on `cheap`. The plan also guesses 1–3 million for a reviewer calibration and 4–10 million for a run of the fixed tasks.  **Waiting on you** (the plan is written on option a of both) - **Choice 71:** run the eval with a new `salon eval` command (a), or as `live`-tier tests (b). - **Choice 72:** keep the reviewer's single verdict and measure it first (a), add named yes-or-no answers in the same call (b), or make a separate call for each property (c). | 244892 | 6ad45195 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I've finished the edits to the plan, including the fix for the refused question entries, and I'm now writing up the result.  I wrote the plan `SAL-PL-20` in `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md` and changed no code. I couldn't run `salon plan check` or any build or test.  **The refused check:** the entries for choices 71 and 72 under "Open" were not written as list items, so salon didn't read them. Both are now list items that say `Written on option a.`  **Other changes in this attempt:** - I added `Salon.slnx` to the territory, because `SAL-PL-20a` adds a project to it. - I moved a remark of mine about the smaller points from "Decided" to "The author's choices". - I added two author's choices: how a spending command honours the `live` tier rule, and why no step waits on `SAL-PL-19`.  **What the plan builds:**  \| Steps \| What they cover \| \|---\|---\| \| `SAL-PL-20a`, `SAL-PL-20b` \| Cases, results and baselines, and telling "no answer" apart from a failure \| \| `SAL-PL-20c` to `SAL-PL-20e` \| One-turn probes of the owner, the Desk and the author, in both directions \| \| `SAL-PL-20f` to `SAL-PL-20h` \| Planted defects for the reviewer, a record of which text gave each verdict, and past reviews compared with your decisions \| \| `SAL-PL-20j` \| A small set of tasks on a fixture repository \| \| `SAL-PL-20k`, `SAL-PL-20m` \| You run the eval, which spends money, then look at the results \|  **Still open:** you haven't answered either question, and the plan is written on option a of both: - **Choice 71, how the eval is run:** a new `salon eval` command. - **Choice 72, the reviewer's verdict:** keep one verdict and measure it with planted defects first.  **What I found:** - I found no other plan that covers the eval. `standing_texts_plan.md` deals with moving texts into templates, not measuring them. - Salon passes no effort setting to Claude Code. Notes in the repository suggest headless Claude Code accepts `--effort`, but nothing was run to confirm it. - The cost of a one-turn probe is an estimate: roughly 10,000 to 40,000 weighted tokens on `strong`. `SAL-PL-20k` records the real figures.  I spot-checked some of the plan's statements about the code in this attempt, but not all of them again.  I also left a note for the plan's owner. | 65772 | f6716dd8 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - SAL-PL-20 makes a choice about documentation that belongs to the person, and it does not say so. The Territory line `src/**, tests/**, Salon.slnx` leaves out `docs/salon/design.md` and `AGENTS.md`, and no step updates either one. Yet the steps change what those files describe. SAL-PL-20c, f, h and j add the commands `salon eval probes\|pin\|review\|reviews\|tasks`, and design.md already describes salon's commands. SAL-PL-20a adds the projects `src/Salon.Eval` and `tests/Salon.Eval.Tests`, and AGENTS.md's 'Where things are' lists every project. SAL-PL-20b and SAL-PL-20g change what a step's end and `StepStarted` record and what the task summary names. The person settled this kind of question on 2026-12-04 in SAL-PL-18, choosing option 1 for '`design.md` and territories': 'A plan that changes described behaviour names the describing documents in its territory, and each such step updates them.' SAL-PL-20 neither follows that choice, nor lists the departure under 'The author's choices', nor puts it to the person as a question. Fix: either add the describing documents to the territory and say in each step which of them it updates, or record the departure and put it to the person. - Not a ground for failing on its own: as written, SAL-PL-20j cannot score `blocked` from a task's log. SAL-PL-20b adds the no-answer flag only to `AgentFinished` in `IAgentProvider.cs`, and it says the engine still counts such a step as failed. No step writes the flag to the task's log, so `StepFinished` in `src/Salon.Core/Events.cs` would not carry it. SAL-PL-20j says it scores 'each of the four results' from the log, and SAL-PL-20h counts reviews from logs too. Neither could tell an agent that gave no answer from a failed step. SAL-PL-20b, or a later step, should say that the flag is recorded on `StepFinished`. Whichever step does that changes `Events.cs`, so it needs an `after` against SAL-PL-20g. | 183210 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I mended both points from the review in `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`. I could not run `salon plan check` or any build or test; salon checks the plan after this step.  ## What changed - **Documents:** the territory now includes `docs/salon/design.md` and `AGENTS.md`. Your SAL-PL-18 choice of 2026-12-04, that each step changing described behaviour updates the describing documents, is quoted under "Decided". - **Which step updates what:**  \| Step \| Document changes \| \|---\|---\| \| SAL-PL-20a \| "Where things are" in `AGENTS.md`; in `design.md`, the "Projects" table and a new "Evals" subsection \| \| SAL-PL-20b \| "Adapter contract" in `design.md` \| \| SAL-PL-20g \| "Task summary" in `design.md` \| \| SAL-PL-20c, f, h, j \| The "Evals" subsection \| \| SAL-PL-20d, e \| None, since they add probe cases and change nothing the documents describe \|  - **No answer in the logs:** SAL-PL-20b now also records on `StepFinished` that the agent gave no answer, with tests, including reading an old log. SAL-PL-20h counts those reviews separately, and SAL-PL-20j scores those runs as `blocked`. SAL-PL-20j also scores a task stopped at the provider's limit as `blocked`. SAL-PL-20b is no longer marked `small`. - **Order:** the steps that change `design.md` now run one after another: a, b, c, f, g, h, j.  ## The cost of that order SAL-PL-20a now waits for SAL-PL-18r, so nothing in this plan starts until most of SAL-PL-18 has landed. If that is too long a wait, a later change to the plan could loosen it, at the risk of conflicts in `design.md` and shared code.  ## Still open You have not answered either choice, so the plan is written on option a of both: - **Choice 71:** the eval is run by a new `salon eval` command. - **Choice 72:** the reviewer keeps its single verdict, and planted defects measure it first.  ## Not verified - The costs of probes and eval runs are estimates; no probe has been run. - That headless Claude Code takes an effort setting rests only on earlier research notes. | 73591 | c300df1c |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - I checked the plan's claims about the current code and found them correct. Owner.Standing, Opening, Events and ReadyText are in Owner.cs, and Desk.Standing uses the one template `plan-first`. PromptBuilder.Build is as described, and the role instructions are strings in StepLibrary.cs. ConversationHost records a 16-character SHA-256 mark, the provider and the model on TurnStarted. StepStarted records only the model. StepFinished has Blocked, Faulted, Asking and TimedOut, and no field for 'no answer'. ClaudeStream turns a missing or malformed verdict, or a missing result, into a fail, and reports usage only in Finish. LiveTests use SALON_LIVE and SALON_LIVE_MODEL, with claude-haiku-5-5 by default. The weights in salon.json are 0.05, 1 and 2. The two review token counts appear in the 20261204-0124-docs summary. Steps 8 and 13 of standing_texts_plan.md say what the plan says they do. - The ordering holds. SAL-PL-20a comes after SAL-PL-18r, which sits at the end of SAL-PL-18's chain of steps that change design.md, Driver.cs, Events.cs and IAgentProvider.cs. That chain also comes after SAL-PL-15c and SAL-PL-15e through SAL-PL-18e and SAL-PL-18g. SAL-PL-19 names none of the files changed here. The steps that change EvalCommand.cs, design.md, Driver.cs or Events.cs (b, c, f, g, h and j) form one chain. SAL-PL-20d and SAL-PL-20e run side by side, but each writes its own folder of cases and its own test files. - Choices 71 and 72 are listed under 'Open' as still unanswered, with the option the plan was written on, and the plan says which steps each choice holds up. 'Decided' holds only the request's words and the person's choice of option 1 on documents in SAL-PL-18, with dates. - A borderline point that I did not fail: SAL-PL-20a has no size mark, so it counts as medium. Yet it creates two new projects and the case format, the four results, the result record, the writer, resuming, the baseline with its refusal, and the noise-floor comparison, and it changes AGENTS.md and design.md. That is close to SAL-PL-20c and SAL-PL-20f, which are marked `large`. The author may want to mark it `large`. - I could not confirm that FakeProvider can script tool calls or that ClaudeCommand passes no `--effort` beyond what the plan says. I did not read either file in full. The claim about effort when Claude Code runs headless is second-hand, and the plan says so itself. | 111026 |  |
| plan | 4 | claude-sonnet-5-5 | passed: Choices 71 and 72 of SAL-TK-202 are now recorded under "Decided" in `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, each with your words of 2026-12-05: "A for both sounds reasonable".  - **Open section:** salon had already moved both entries to "Decided", so "Open" already read "Nothing." and I left it as it was. - **Open-choice wording:** only one sentence still called a choice open. Under "The author's choices", I cut "which is open" after "choice 71 of SAL-TK-202". I found no sentence saying a choice holds steps up. - **Everything else:** the rest of the plan is unchanged. I also replaced the note for the plan's owner so that it records both decisions.  I couldn't run anything, so I haven't run `salon plan check` on this edit; salon runs it next. The earlier limits still apply: the plan's cost figures are estimates because no probe has been run, and the claim that headless Claude Code takes an effort setting is second-hand. | 27053 | eb77d3ed |
| check | 4 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - Nothing to fail. This review covers the whole plan, `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, with most attention on what changed since review 2: choices 71 and 72 have moved from 'Open' to 'Decided', and 'Open' now says 'Nothing'. - Choices 71 and 72 are recorded correctly. Each 'Decided' entry has the form salon uses for an answer taken from the log. Each quotes the label of option a, its 'Leads to' text and the date, and these match the log of question 71 and question 72 (cowtrix, 2026-12-05, option a). Both entries also quote the person: "A for both sounds reasonable". That quote is not in the log given to me, and no file in the worktree holds it, so I could not confirm it. Nothing contradicts it. - The plan's claims about the code hold where I checked them. `ClaudeCommand.cs` passes `--model` (lines 68 and 96) and no `--effort` setting. `FakeProvider.cs` can script tool calls (`FakeToolCall`, `ToolCalls`). `docs/salon/design.md` has the sections the plan names: '### Adapter contract' (line 631), '### Task summary' (line 989), '## 11. Architecture (.NET)' (line 1313) and its '### Projects' (line 1451). Review 2 confirmed the remaining claims about the code, and the plan has not changed them since. - The order still holds. The steps that change `design.md`, `EvalCommand.cs`, `Driver.cs` or `Events.cs` run one after another: a, b, c, f, g, h, j. SAL-PL-20d and SAL-PL-20e each write only their own folder of cases and their own tests. SAL-PL-20a comes after SAL-PL-18r. - One point I did not fail: SAL-PL-20a has no size mark, so it counts as medium. Its text does about as much as SAL-PL-20c, which is marked `large`. SAL-PL-20a adds two projects, the case format, the four results, the result record, the writer, resuming, the baseline and the noise-floor comparison, and it changes `AGENTS.md` and `design.md`. Most of that is pure code that reaches no provider, so medium is defensible. The author may still want to mark it `large`. - The costs of a probe and of a run, and the claim that headless Claude Code takes an effort setting, rest on estimates and on second-hand notes. The plan says so itself, and SAL-PL-20k records the real figures. I could not check them, since nothing can be run in this step. | 85680 |  |

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0
- check attempt 4: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1
- plan attempt 4: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## What the human did

- at gate approve, sent the work back to plan: The person, 2026-12-05, took option a of choice 71 and option a of choice 72: "A for both sounds reasonable". Move both from Open to Decided, with those words and the date, and take out the sentences that say a choice is open or holds steps up. Change nothing else.

## Files reported changed

- `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`
