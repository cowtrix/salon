# SWE-agent and mini-swe-agent: what salon can learn

Research date: 2026-11-29. Sources:

- github.com/SWE-agent/SWE-agent at commit `3ea751c0` (2026-07-16).
- github.com/SWE-agent/mini-swe-agent at commit `04d809ce` (2026-09-03).
- The SWE-agent paper, Yang et al., arXiv 2405.15793 (NeurIPS 2024), read through a summarising
  fetch of its HTML. Figures marked **[paper]** come from it. They are as extracted and were not
  checked against the PDF.

Both repositories were read from shallow clones. Nothing in them was built or run. SWE-agent's
`tests/test_data/trajectories/` would not check out on Windows (the paths are too long) and was not
read. Paths are relative to each repository. Claims about salon were checked against `src/` on the
same date, and anything not checked is marked.

## What they are

**SWE-agent** (Princeton and Stanford, 2024) gave the term *agent-computer interface* (ACI) its
standing. Its idea is that a model needs tools built for a model, just as a person needs a UI. It
runs one agent in a Docker sandbox (through `swe-rex`) on a GitHub issue until the agent submits a
patch. Everything is set in YAML: tool "bundles" (`tools/*/config.yaml` and `bin/`), message
templates, history processors, parsers, and an optional `RetryAgent` that makes several attempts
and picks one.

**mini-swe-agent** comes from the same team, a year later. It has an agent class of about 100
lines (`src/minisweagent/agents/default.py`), one tool (`bash`), a linear message history, and a
fresh `subprocess` for every action. SWE-agent's own docs now say: "We recommend mini-swe-agent
instead of SWE-agent … It matches the performance of SWE-agent, while being much simpler"
(`docs/index.md` L16-20). mini also runs the official "SWE-bench bash-only" leaderboard, which
compares models on this one minimal scaffold.

Salon is the reverse of mini in what it gives agents. It offers no shell, and serves its own tools
over MCP. The question for salon is whether the evidence argues against that.

## The ACI as it was built, and what the paper measured

Here is SWE-agent 0.7's interface (`config/sweagent_0_7/07.yaml`, bundles at L91-97):

- **A windowed file viewer.** `open`, `goto`, `scroll_up` and `scroll_down` show `WINDOW: 100`
  lines with `OVERLAP: 2` (L89-90). Each view carries a status line and the count of lines above
  and below: `[File: … (N lines total)]`, `(k more lines above)`
  (`tools/windowed/lib/windowed_file.py` L150-175).
- **Search that lists files and nothing more.** `search_dir` prints each matching file with its
  match count, and above 100 files it refuses: "More than N files matched … Please narrow your
  search" (`tools/search/bin/search_dir` L18-36). It does not truncate.
- **An editor by line range with a lint gate**, `edit <start>:<end>` (below).
- **An explicit word for no output:** "Your command ran successfully and did not produce any
  output" (`next_step_no_output_template`).
- **History cut to the last five observations.** Older ones become "Old environment output: (n
  lines omitted)" (`sweagent/agent/history_processors.py` L85-177).

**[paper]** Table 3 (SWE-bench Lite, GPT-4 Turbo, full SWE-agent at 18.0% resolved):

| Ablation | % resolved |
|---|---|
| Edit with linting (default) | 18.0 |
| Edit without linting | 15.0 |
| No edit command | 10.3 |
| Search lists files (default) | 18.0 |
| Iterative search, match by match | 12.0 |
| No search tool | 15.7 |
| Viewer at 100 lines (default) | 18.0 |
| Viewer at 30 lines | 14.3 |
| Viewer showing the whole file | 12.7 |
| History cut to the last 5 observations (default) | 18.0 |
| Full history | 15.0 |
| No demonstration | 16.3 |

**[paper]** Shell-only with the same model: 11.0% on Lite, against SWE-agent's 18.0%. The paper
calls this a 64% relative gain. Its four ACI principles are: actions simple and easy to understand;
actions compact and efficient; feedback "informative but concise"; and "guardrails mitigate error
propagation and hasten recovery".

`docs/background/aci.md` L11-14 gives the authors' reading. For search, "Showing the model more
context about each match proved to be too confusing for the model." For the viewer, 100 lines
"works best".

Two results matter most here. **More output was worse at both ends**: the whole file did worse
than 100 lines, and full history did worse than five observations. And **a summary the agent
narrows from beat both detail and nothing**: a list of files did better than match-by-match
results and better than no search at all.

**Lesson:** this is direct support for salon's command reports. A `build` or `test` call returns a
`CommandReport`: failed tests, or errors by file. `report` then gives one test's message, trace and
output, or the tail of the log (`StepTools.Report`, `src/Salon.Engine/StepTools.cs` L334-405).
That is SWE-agent's "list the files, then let the agent open one" applied to test output. Salon
reached the design from its own logs (SAL-TK-4, `command_reports_plan.md`). SWE-agent measured
it, though on 2024 models.

## The lint gate, then and now

`tools/windowed_edit_linting/bin/edit` L94-119:

1. It runs flake8 on the file before the edit and again after. The selection is narrow: undefined
   names, indentation and syntax only (`F821,F822,F831,E111,E112,E113,E999,E902`;
   `tools/windowed/lib/flake8_utils.py` L141).
2. **It reports only errors the edit introduced.** Errors from before are shifted by the number of
   lines the edit added, then subtracted from the result. Errors above the edited window are
   dropped as "clearly aren't caused by the edit" (`flake8_utils.py` L59-89, L112-128).
3. If anything new remains, **the edit is undone**. The agent is shown the errors, the window as
   the edit would have left it, the window as it is, and this: "Your changes have NOT been applied
   … DO NOT re-run the same failed edit command" (L27-43).

**[paper]** In 51.7% of trajectories (185 of 294) at least one edit failed. Any one edit attempt
had a 90.5% chance of eventually succeeding, which fell to 57.2% after a single failed edit.
"Cascading failed edits" made up 23.4% of failures. Taking the linter away cost 3 points.

**What happened next matters as much.** SWE-agent 1.x's default configuration (`config/default.yaml`)
no longer uses this editor. It uses `tools/edit_anthropic`, a copy of Anthropic's `str_replace_editor`
(view, create, str_replace, insert, undo_edit). That editor's linter is **off unless
`USE_LINTER=true`**, and no shipped config turns it on (grep of `config/`). When it is on, it
**applies the edit and warns** instead of refusing it: "Your edits have been applied, but the linter
has found syntax errors … In rare cases, the linter errors might not actually be errors or caused
by your edit. Please use your own judgement" (`tools/edit_anthropic/bin/str_replace_editor`
L33-55, L536-575). mini-swe-agent has no linter at all. The rejecting editor survives only in the
0.7 configs and the `human` configs.

The 2024 failures came largely from a line-range editor. A wrong line number or wrong indentation
broke the file, and each failure made the next one more likely. An exact-string replace removes
most of that class of failure. Claude Code's own Edit is that kind of tool, and it is the tool
salon's authors use (the adapter's `--tools` list; `agent_tools_plan.md`, A1).

**Lesson, on the question asked:** salon should **not** build an edit-time gate. The evidence for
one was measured on a line-range editor and a 2024 model. Its own authors dropped the reject
behaviour once the editor changed and the models improved. A C# or Razor syntax error is one
`build` call away, and salon's author already has that call. The part of the lint gate worth taking
is step 2: **report only what the change introduced.** That is exactly what salon's open
"checks that fail unfairly" proposals need:

- B (try failed tests on the base commit) is the same subtraction done with a test run.
- H (same-failure signature) needs the same idea for build errors. Salon could subtract the
  base's errors and warnings from a build report, keyed by file, code and message, with lines
  shifted, the way `_update_previous_errors` does.

Feedback should come when the agent can still act on it. In salon that point is the agent's own
`build` call, and then the end of the attempt (next section). It is not the moment of each edit.

## Feedback at the moment of submitting

`tools/review_on_submit_m/bin/submit` L33-46 shows a second form of feedback, and SWE-agent 1.x
uses it by default (`config/default.yaml`). The first `submit` does not submit. It prints a
checklist and the whole diff: run the reproduction again, delete it, revert any test files you
changed, "Here is a list of all of your changes". Only a second `submit` (or `submit -f`) ends the
run. It costs one turn and no extra tool, and it catches leftover scripts and edited tests, which a
benchmark then fails.

**Lesson:** salon's authors end by just stopping. Today, files a tool call left behind are told to
the agent in the call's result. A file outside scope is found only after the session has ended,
when the attempt fails. A salon `done` tool, or the adapter refusing the first end of an author
session (not checked whether Claude Code allows this headless), could show the agent its diff, the
paths outside its scope and the files left behind, while it can still fix them. It is the same
check, made a turn earlier and inside the session that has the context.

## Output shape: say what was cut, and how to get the rest

Each project's truncation message tells the agent how to get the rest:

- SWE-agent's observation cap is `max_observation_length: 100_000` characters. The message: "…
  {elided_chars} characters were elided. Please try a different command that produces less output
  or use head/tail/grep/redirect the output to a file" (`sweagent/agent/agents.py` L69-81).
- `str_replace_editor` cuts a view at 16,000 characters: "retry this tool after you have searched
  inside the file with `grep -n`" (L27-28). Above that, a Python file is shown as a *filemap*, with
  function bodies elided (L493-505).
- A timed-out command is told the likely cause: "A common source of this error is if the command
  is interactive" (`agents.py` L112-117).
- mini caps output at 10,000 characters, keeps the first 5,000 and the last 5,000, and puts the
  count elided and advice between them (`src/minisweagent/config/benchmarks/swebench.yaml`
  L131-158). The result is in tags: `<returncode>`, `<output>`, `<exception>`.

Here is what salon does (`src/Salon.Engine/ToolProcess.cs` L18-19, L125; `StepTools.Describe`
L410-435):

- A call's output is cut at 20,000 characters to its first 2,000 and its last 18,000. The gap
  says `[N characters removed]`.
- Where a reader made a report, the agent gets the report and a pointer to `report`. That is good.
- Where there is no report, the agent gets the cut log, with nothing about how to see what was
  cut.
- A timed-out call is told "was stopped after N seconds, the longest a tool call may run", with
  no hint at `select`.

**Lesson:** two small wording changes.

- When output was cut and there is no report, add "Ask `report` with log for the tail" or "run
  fewer tests with `select`".
- On a timeout, add "a whole run takes longer than a call may; give `select` to run fewer tests".

Both answer a limit with the way round it, as every SWE-agent message does.

## A malformed action is answered, not counted against the work

`DefaultAgent.forward_with_handling` (`agents.py` L1062-1218) splits errors three ways:

- **Requery.** A `FormatError` (no tool call, two calls, an unknown tool, a missing or extra
  argument; `sweagent/tools/parsing.py` L371-455), a blocked command (`tools.py` L29-70, `vim`,
  `python` alone and the like), or a bash syntax error caught by `bash -n` *before* anything runs
  (`agents.py` L102-110). Each error says exactly what was wrong and what is allowed.
- **Up to `max_requeries: 3`** in a row (L158). After that the run exits as `exit_format`, and the
  work so far is still submitted.
- **The mistake is left out of the history.** `get_model_requery_history` (L789-821) sends the bad
  output and the error as a *temporary* tail. If the model corrects itself, neither stays in the
  conversation, though both are kept in the trajectory.

mini does the same more simply: `max_consecutive_format_errors: 3`, reset by any clean step
(`default.py` L32-33, L96-114). It also tells a truncated reply (`finish_reason == "length"`) apart
from a real format mistake, and says so (`swebench.yaml` L159-162).

**Salon:** a malformed call to a salon tool is refused with a message saying what would be accepted
(`StepTools.Refuse`, L476-484, and the refusals in `Report`). That matches SWE-agent. One case does
not match. **A verifier whose verdict is missing or malformed fails the review**:
`ClaudeStream.Verdict` returns "The verdict was missing or malformed, which counts as a fail"
(`src/Salon.Providers.ClaudeCode/ClaudeStream.cs` L113-121). In SWE-agent's terms that is a format
error, and it is being charged to the author's work. It sends the author back for a defect that is
the reviewer's, and it uses up a loop round.

**Lesson:** a malformed verdict is a *fault* in the sense of `checks_that_fail_unfairly_plan.md` A.
It is not a fail. Salon should ask the same verifier for its verdict again, at most twice. A
resumed session would be cheapest, since the adapter already resumes sessions for conversations
(`ClaudeCommand.TurnArguments` L62). Until then, salon should run the verify step again without
counting it against the loop. How often this happens was not measured. `--json-schema` probably
makes it rare.

## Limits, and what happens when one is hit

SWE-agent (`sweagent/agent/models.py` L73-78, L627-670; `tools/tools.py` L135-150):

- **Per task:** `per_instance_cost_limit` ($3 by default) and `per_instance_call_limit`. **Across
  a batch:** `total_cost_limit`.
- The cost is checked **after every model call**. A run can therefore overshoot by one call, and
  `RetryAgent` allows for that with a factor of 1.1 (`agents.py` L333-340).
- **If cost cannot be worked out while a limit is set, the run fails**
  (`ModelConfigurationError`, L744-753). The limit fails closed.
- **Command time:** `execution_timeout` (30s by default; 300 in the benchmark configs),
  `total_execution_timeout` (1800s), and **`max_consecutive_execution_timeouts: 3`**, which exits
  the run (`agents.py` L966-989).
- **On any limit or fatal error the work is "autosubmitted"**: `git add -A && git diff --cached` is
  taken as the patch (`attempt_autosubmission_after_error`, L823-868). If the sandbox has died, the
  diff saved with the last step is used. **[paper]** The budget was $4 per instance. 93.0% of
  resolved instances were submitted before the budget ran out, against 69.0% of all instances. So
  work cut off by the budget seldom passes, but sometimes does.

mini checks `step_limit`, `cost_limit` and `wall_time_limit_seconds` *before* each model call
(`default.py` L130-147). It submits nothing on a limit (`"submission": ""`). Its interactive agent
asks the person for new limits and goes on (`agents/interactive.py` L80-94). That is salon's
`salon budget`.

**Salon:** the budget is checked between steps (`Planner.Next`, `OverBudget`;
`src/Salon.Core/Planner.cs` L54-56, L80-81). The machine limit is checked before each step that
runs on a provider (`Driver.LoopAsync`, L639-641). Nothing in `Salon.Engine` or the Claude Code
adapter bounds tokens *within* a step (grep for budget and usage). Within a step, the only limit is
time. So a step can overshoot by a whole step, where SWE-agent overshoots by one call.

**Lessons:**

- **Consecutive timeouts.** Three in a row ends SWE-agent's run. SAL-TK-8 spent about 15 minutes on
  three runs it could not see (`checks_that_fail_unfairly_plan.md`, "What the logs show"). The open
  C and D proposals deal with the cause. A rule such as "after two calls of a tool that timed out in
  a row, refuse a third without `select`, and say why" would cap the cost whatever the cause.
- **Keep the work when a limit is hit.** SWE-agent's autosubmit is the benchmark's version of the
  open proposal I (keep a failed step's diff on a `salon/kept/...` ref). For salon the diff should
  be kept as evidence and never merged, since autosubmitted work mostly fails. SWE-agent supports I
  and its priority.
- **A per-step token limit** would bound the overshoot. Salon could cut a step whose
  `UsageReported` sum passes what is left of the budget, and treat it like a timeout. This is lower
  value while budgets are large compared with a step.

## Trajectories and replay

- **What is recorded.** Each step keeps `action`, `observation`, `response`, `thought`,
  `execution_time`, `state` (the open file, the working directory, optionally the diff), and
  **`query`, the whole message list the model was sent for that step**
  (`add_step_to_trajectory`, `agents.py` L1220-1233; `forward` L1025 deep-copies the history). The
  `.traj` file is written whole after every step (L1265-1289), with `replay_config`, the full
  configuration needed to run it again (L762-777). A `RetryAgent` file nests every attempt under
  `attempts` and records which one was chosen (L358-383).
- **Replay** (`sweagent/run/run_replay.py` L96-171): the assistant actions are pulled from the
  trajectory into a file, and a `ReplayModel` (`models.py` L464+) plays them back against a fresh
  environment. It is used for demonstrations and for testing tools and environments. That is
  salon's fake provider with a script.
- **mini**: "there's no difference between the trajectory and the messages that you pass on to the
  LM" (README L44-46). The file is `messages` plus `info`, saved in a `finally` after every step
  (`default.py` L120-121, L159-190).

**Salon:** the event log is the record, and a report is "derived from the output each time and
never recorded" (design section 5). `ToolCallFinished` stores the command's cut output
(`StepTools.cs` L252). The text the agent was actually *given* (`Describe(...)`, L261: report, head
line, files left behind) is not stored. The `report` tool's text is stored (L403). So what an agent
saw from a `build` or `test` call can be rebuilt only with the same version of the reader and of
`Describe`. The checks plan already noted that "What the agent was told is not in the log".

**Lesson:** derive the report for display, but store the exact text returned to the agent in
`ToolCallFinished`, or beside it. SWE-agent's `query` field holds the whole prompt for every step.
That is heavier than salon needs, but it starts from the same rule: the record says what the model
saw, not what it could be rebuilt as. This costs a field. It matters as soon as a reader changes,
and readers are meant to change.

## The retry loop: independent attempts and a chooser

`RetryAgent` (`agents.py` L257-440, `sweagent/agent/reviewer.py`) does **not** revise:

- **Each attempt starts again.** `_next_attempt` calls `env.hard_reset()` and a new agent (L321-326).
  Attempts may cycle through *different* agent configurations (L305). The benchmark config cycles
  three: with filemap, plain, and with the cumulative diff shown each step
  (`config/benchmarks/250212_sweagent_heavy_sbl.yaml` L9-134).
- **There is one shared budget.** Each attempt's limit is cut to what remains (L303-319). The loop
  stops at the cost limit, at `max_attempts`, or when less than `min_budget_for_new_attempt` is left
  (`reviewer.py` L524-546, L617-645).
- **`ChooserRetryLoop`** gives a chooser model every attempt's patch, plus the edited files with 30
  lines of context. Only attempts that ended with `submitted` are included when at least two did.
  The chooser is told to "Disregard all testing code in the patch" and to end with an index. If its
  answer cannot be read, the first index is used (`reviewer.py` L329-372). In the benchmark config
  the chooser is **o1 on high effort, and the authors are Claude 3.7 Sonnet**, so the chooser is a
  different vendor (`250212_….yaml` L135-188). There is an optional preselector for long lists.
- **`ScoreRetryLoop`** has a reviewer score each attempt **`n_sample: 5` times**. It averages the
  scores, optionally subtracts `reduce_by_std` times their spread, and docks an attempt that did
  not submit by `failure_score_penalty`. The loop stops at `accept_score`. A tie goes to the attempt
  that made the fewest model calls (`reviewer.py` L157-175, L416-452, L647-660). The reviewer is
  given the trajectory through `TrajectoryFormatter` and can be shown only the last n outputs
  (L455-496).
- **Per step**, `action_sampler.py` can sample several candidate actions and have a model compare
  them two at a time (`BinaryTrajectoryComparison`, L96-153), or show the agent its "colleagues'"
  ideas (`AskColleagues`, L40-60). mini's `RouletteModel` picks a model at random for each call
  (`src/minisweagent/models/extra/roulette.py`). The mini docs link a blog post saying that random
  switching between GPT-5 and Sonnet 4 "boosts performance" (`docs/index.md` L217). Not read.

How this compares with salon: salon's loop is **sequential repair**. A failed check or review sends
the same step back with the findings. SWE-agent's is **parallel sampling and selection**. No
attempt sees another attempt's failure, and the judge sees only the results. Neither project
measures one against the other.

**Lessons:**

- **A "best of N" step kind** fits salon's workflow-as-data: N author attempts from the same base,
  each in its own worktree. Each attempt goes through the driver's Check, and those that fail the
  checks are dropped. A chooser on a different model picks one of the rest, and only that one goes
  to review. The validator can hold it to the invariants: the chooser is a non-author, and the
  checks still run on every attempt. It costs N times as much, so it is for tasks the Desk judges
  hard or that have escalated once. The open proposal I (kept refs) gives the losing attempts a
  place to live.
- **Sampling the verdict.** Five samples, the mean, and a penalty for spread is a cheap way to
  steady a pass/fail review. It costs five reviews. Salon's verdict is binary, so "fail if any of k
  samples fails, where k is 2 or 3" is the closer form. This should be tried only once salon's own
  log shows reviews flipping between runs.
- **Tell the judge to ignore the tests in a patch**, since the tests were judged separately. That
  fits salon's rule that an author never writes the checks that judge it (invariant 3).
- **On a tie, choose the attempt that used fewer calls.** It is a small, sensible default.

## Why mini dropped tools, and what it measured

The repository's own reasons (README L39-50; `docs/faq.md` L29-48, L102-120):

1. Models improved: "as LMs have become more capable, a lot of this is not needed at all".
2. **Portability**: nothing has to be installed in the sandbox ("all it needs is bash"), and any
   model works. That matters for running benchmarks at scale.
3. **No stateful shell.** Each action is a fresh `subprocess.run`, because with a persistent shell
   "It's not obvious when a command has terminated … all of them were flaky", and a bad command or
   an interrupt can break the session. This is the strongest engineering reason they give, and it
   is about *how* commands run, not about tools against shell.
4. **A linear history** makes debugging and fine-tuning easy, and the scaffold "puts the language
   model … in the middle of our attention". mini is also a research baseline for RL and
   fine-tuning, where tools specific to one scaffold would overfit.

**What was measured:** neither repository has an ablation that compares mini with SWE-agent's tools
on the same model. The claims are ">74% on SWE-bench Verified" (Gemini 3 Pro, `docs/index.md` L216),
"matches the performance of SWE-agent" (SWE-agent `docs/index.md` L18), and the bash-only
leaderboard, which compares models on one scaffold, not scaffolds on one model. A web search on
2026-11-29 found no published head-to-head on the same model. `role_based_frameworks_and_failure_modes.md`
already quotes mini-SWE-agent with GPT-5 at 65.0% and with GPT-5.2 high at 71.8% on Verified, from
the Agyn paper. Those figures are not repeated here.

Two more details. mini v2 now uses the native tool-calling interface by default, with one `bash`
tool (`docs/advanced/v2_migration.md` L11, L84-93), while its README still says it "doesn't even
need to use the tool-calling interface". So the point that lasted is *one general tool*, not *no
tool interface*. And mini's safety comes entirely from the container it runs in. It sets no command
blocklist (SWE-agent sets one), and its prompt says "If a tool isn't available, you can also install
it" (`swebench.yaml` L68-73).

## What the evidence says about structured tools against a bare shell

- **In 2024, on GPT-4 Turbo, tools built for the model won clearly**: 18.0% against 11.0% for a
  shell alone [paper]. The gain came from guardrails and from output shaped to be short.
- **By 2025-26 the same team says a bare shell matches it on frontier models**, and has stopped
  developing the tools. The claim is believable, but this research found no controlled measurement
  behind it.
- **What lasted is output shaping, not tool count.** Every output limit in mini is a prompt-level
  rule: a head-and-tail cut and advice on what to do. mini's whole prompt is advice on using the
  shell in a way that keeps output small. SWE-agent's 1.x default kept tools that shape output
  (`str_replace_editor` with snippets, filemap) and dropped the rejecting lint gate.

**For salon**, the case for `build`, `test` and `report` over MCP never rested on the agent's
ability. It rests on control:

- the agent composes no command line;
- the worktree is checked before and after each call;
- each call is an event;
- one set of tools works for every provider;
- with no OS sandbox, a shell is the user's full rights (design section 5, "Enforcement belongs
  to salon").

mini can drop tools because a container is its enforcement. Salon has no container, so the tools
are its enforcement. Nothing in either project weakens that case. On how output should be shaped,
the evidence supports salon's current choices: a summary to drill into, a stated count of what was
cut, and an explicit message where there was nothing. What salon still lacks is the next move
written into each limit message.

## What salon has that SWE-agent and mini do not

- **Independent verification that is enforced.** SWE-agent's reviewer and chooser are options for
  a benchmark. Nothing requires one. Its self-review at submit is a prompt to the same agent.
- **Write scope.** SWE-agent asks the agent in the prompt not to touch tests ("DON'T have to modify
  the testing logic") and asks again at submit. Salon rejects a step that touched files outside its
  scope. mini only asks.
- **Checks the agent cannot reach.** SWE-bench grades with hidden tests after the run, which is
  salon's invariant 4 made by the benchmark. Outside a benchmark, neither project runs checks the
  agent cannot alter.
- **Human gates, a merge, and a weighted, per-period spend limit.** Both projects stop at a patch
  file and a per-instance dollar cap.

## Suggested follow-ups, in order of value for cost

1. **Count a malformed verdict as a fault.** Ask again or rerun the verify step, without counting
   it against the loop (`ClaudeStream.Verdict`). This belongs with A in
   `plans/checks_that_fail_unfairly_plan.md`.
2. **Store the text returned to the agent** in `ToolCallFinished`, beside the raw output, so the
   log says what the agent saw even after a reader changes. `plans/command_reports_plan.md`.
3. **Add the next move to each limit message**: a cut log points at `report` and `select`, and a
   timeout points at `select`. These are two strings in `StepTools.Describe`.
4. **Cap consecutive timed-out calls.** After two in a row, refuse a third whole run and say why.
   This belongs with C and D in the checks plan.
5. **Subtract the base's errors from a build report**, as the lint gate subtracts flake8's earlier
   errors, and use it in H's signature and B's "not the task's". Checks plan, B and H.
6. **Confirm the priority of I** (keep a failed or cut-off step's diff). SWE-agent's autosubmit is
   the same idea, and the paper's 93% against 69% says such work is evidence, not a result.
7. **Show the author its diff before it ends.** This is the review-on-submit pattern: the diff,
   paths outside scope, and files left behind, while the session can still act. First check what
   Claude Code allows headless. `plans/done/agent_tools_plan.md`, Stretch.
8. **Longer term: a "best of N with a chooser" step kind** for hard or once-escalated tasks, with
   the chooser on a different model and tests left out of what it sees. Section 1 of the old `design.md`, since cut,
   "Workflow as data".
9. **Do not build an edit-time lint gate.** Its own authors made it opt-in and advisory once the
   editor became exact-string replace. Note this in `salon unbuilt/tools-and-rights.md`, "Tools salon gives
   agents", so it is not proposed again without new evidence.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- A malformed verdict as a fault, asked again: `plans/checks_that_fail_unfairly_plan.md`, K.
- Errors the change introduced, against the base: the same plan, B.
- Keeping the text the agent was given, and limit messages that name the next move: `plans/desk_and_dogfooding_plan.md`, Open points, "Small things found in other projects' code".
- No edit-time lint gate: `salon unbuilt/tools-and-rights.md`.
