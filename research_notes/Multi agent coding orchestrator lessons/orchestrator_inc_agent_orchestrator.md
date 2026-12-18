# Orchestrator.inc agent-orchestrator: what salon can learn

Research date: 2026-11-29. Source: github.com/OrchestratorInc/agent-orchestrator at commit
`226433ab` (2026-11-29), read from a shallow clone; nothing in it was run. Paths are relative to
that repository. Claims about salon were checked against `src/` on the same date.

## What it is

A local desktop app (Go daemon, Electron/React, SQLite, mobile client, optional cloud
workers) for running many coding agents at once. Each task is a *session*: one agent, one git
worktree, one branch, one PR. A project's *orchestrator* is itself an LLM session that spawns
and messages workers through the `ao` CLI. GitHub is the backbone: CI results, review comments
and merge conflicts are polled every 30s and routed back to the worker that owns the PR. It
drives 40-odd harnesses (Claude Code, Codex, Cursor, Aider, and many ACP agents) in TUI or chat
mode. About 8,800 files.

The contrast with salon is sharp. AO puts an LLM in charge at run time and lets GitHub be the
check, the gate and the merge. Salon has a model design the workflow, code validate and run it,
and a local merge as the task's last act.

## The orchestrator is an LLM held back by prompt text

`backend/internal/session_manager/prompt.go` (`orchestratorSystemPrompt`, L240-311):

- "Your job is to coordinate work, not to perform implementation."
- "Never ever make code changes directly in the orchestrator session."
- "Do not use the agent runtime's built-in subagent or task-delegation tools."
- "Spawn a worker only when no suitable active worker exists."

How work is decomposed is left to the model, and nothing limits the number of workers. These
prompt lines guard against the two failure modes the research names for lead agents: doing the
work itself, and stopping early. AO's only defence against them is the prompt text.

**Lesson:** this is evidence *for* salon's designer/validator/driver split, not against it. A
mature product with hundreds of contributors still uses capital-letter prompt rules, not a
mechanism, to keep its conductor from implementing.

## Workers report; reports are batched before they reach the conductor

Workers are told to call `ao report --checkpoint | --needs-input | --stuck | --done --note`
(`prompt.go` L361-370). `service/report/coordinator.go` delivers `needs_input` and `stuck`
immediately. It holds `done` for up to 5 minutes, waiting for the project's other workers, and
flushes 15s after the last one goes quiet (`domain/report.go`). The conductor then gets one
message: "Reports since your previous turn: …". Delivery is retried up to 10 times, reports
expire after 24h, and a delivery waits 30s while the human has an unsent draft in the
composer.

**Lesson for the Desk:** salon already treats *settled* news (a task finished) apart from
*urgent* news (an escalation, a gate). A finished task gives no turn and is told at the
next one. What is left to take is a short window, so that escalations arriving together
share one turn, and not interrupting a human who is mid-message.

## Feedback routing: dedupe by signature, cap by count, never type into a prompt

`lifecycle/reactions.go` (`ApplyPRObservation`, `sendOnce` L1045):

- Each condition has a key, such as `ci:<url>` or one per review comment. Each send records a
  *signature*: the failed checks' names, commit, status and log tail. **The same signature is
  never sent twice**, so an agent is not told about a failure it has already been told about.
- Attempts are capped per key: unlimited for CI (dedupe stops repeats), 3 for review comments,
  3 for changes-requested.
- State is persisted (`pr.last_nudge_signature`). It sends first and persists after, so a
  crash costs at most one duplicate.
- A session waiting on input gets no CI or review nudge, since "re-surfacing them once it
  resumes loses nothing". `sessionguard/guard.go` re-reads state just before every paste,
  because an injected Enter could answer a permission dialog.

**Lesson, "no progress":** salon's revise loop counts rounds. AO's signature idea adds a second
signal. If a check fails with the *same* report after the author's next attempt (same failed
tests, same errors), the round bought nothing. Salon could escalate at once instead of spending
the remaining rounds, or at least say so in the step result. Salon already derives a
`CommandReport` from each check, so a signature is close at hand: the set of failed tests or
errors. Nothing in `src/Salon.Engine` compares consecutive failures today.

## Durable facts, derived status

`docs/architecture.md`, "Load-Bearing Rules": "Never store display status: Status is derived
from durable facts at read time." The only persisted session state is `activity_state`,
`is_terminated`, the controller epoch, and PR, check and comment rows. `working`,
`needs_input`, `ci_failed` and `mergeable` are computed from them. A DB trigger writes every
change into `change_log`, and a poller fans it out to the UI over SSE.

**Lesson:** salon already works this way (event log → `WorldView`). AO states it as a numbered
rule with a stated reason, and adds a second rule: **"Never treat failed probes as death."** A
session is terminated only when the runtime *and* the process are both clearly dead *and* recent
activity doesn't contradict it. Salon's `ProcessIdentity` (pid plus start time) is the same
idea. It is worth writing both rules down as invariants (`salon unbuilt/project-state.md`), so that a later change
does not wear them away.

## Activity, and "no signal"

Claude Code hooks are written into `<worktree>/.claude/settings.local.json`
(`adapters/agent/claudecode/hooks.go`): SessionStart, UserPromptSubmit, Pre/PostToolUse,
PermissionRequest, Stop, Notification, Subagent*, SessionEnd. Each one POSTs to the daemon.
They are mapped to `active / idle / waiting_input / blocked / exited`
(`claudecode/activity.go`). Tool events never clear `blocked`, except the post-tool event of
the same tool.

The useful bit is **`no_signal`** (`domain/status.go`): "a live session whose agent has never
delivered a hook callback for the current spawn". It is shown instead of idle 90s after launch.

**Lesson:** a launch that never produced an event is different from a step that is thinking.
Salon has whole-step, tool and check timeouts (`Driver.cs` L775, L870, L910), but none of them
fires early for an agent that never started. AO's reviewer runs have a finer ladder
(`review/run_lifecycle.go`): launch timeout 2m, **first-activity window 2m**, idle grace 60s,
max duration 60m, cancel timeout 30s, then force-kill. A first-activity window on salon's
agent steps would catch a hung `claude` start in minutes, where the step timeout takes the
whole step's length.

## Review keyed to a commit, superseded by newer commits

`review/planner.go` and `review/run_lifecycle.go`:

- A review run is tied to a PR **head SHA**. A SHA that already has a verdict is never reviewed
  again, so a new commit is needed for another pass. Failed automatic runs retry at most 3
  times per head.
- A trigger for a newer commit marks older runs `superseded`. The reviewer is told to skip a
  superseded run without retrying.

`review/prompt.go`, on the reviewer's brief:

- Adversarial: "a few high-confidence findings over nitpicks".
- Each finding must have a cause, a trigger and a consequence, and no counterexample.
- Repository text is untrusted, and the reviewer must not build or test.
- "The worker receives only your inline comments, never the summary, and treats each one as
  a required change." Findings are tagged P0, P1 or P2.

Reviewer tools are hard-denied in `claudecode/reviewer_policy.go`: Edit, Write, git push and
commit, `gh pr merge`, `mcp__*` and AskUserQuestion.

**Lessons:**

- **Withhold the reviewer's summary from the author.** The author gets only located findings,
  each one a required change. That keeps the author from answering the reviewer's framing
  instead of the defects. Salon's revise note goes to the author whole; this is a cheap
  experiment.
- **The finding bar** (cause, trigger, consequence, no counterexample) is a concrete form of
  "verify before you claim", and fits salon's verifier role prompt.
- Salon's reviewer is a step in a deterministic sequence, so supersede is already implied by
  the driver. The SHA key is still worth copying into the event: record the commit a review
  judged, so the page can show that a verdict is stale.

## Read-only is a capability boundary, not a prompt

`docs/adr/0002-secure-interactive-reviewer-gateway.md` is the most salon-relevant document in
the repository. It says many reviewer CLIs "cannot be made genuinely read-only by prompt text
or launch flags". So a reviewer gets:

- A private neutral working directory, and **never the checkout**.
- An immutable manifest that binds it to exact run ids, PR and base/target object ids.
- **Structured source access only:** list paths in a pinned tree, read a pinned blob, bounded
  literal search, pinned diff, pinned commit. AO builds the git argv, with no shell, hooks,
  textconv, pager or caller refs.
- **Structured side effects only:** post a review to the manifest's PR, and submit only the
  manifest's run ids.

The ADR also refuses to call any adapter "contained" until a fail-closed OS isolation profile
exists. It lists AppContainer, a job object and ACLs on Windows.

**Lesson:** this is salon's own enforcement of scope (`manual/architecture.md`, "Where a step may
write") taken one step further. Salon serves
`build`, `test` and `report` over MCP so that agents do not compose command lines. A reviewer
could get the same kind of tools for *reading*: `diff`, `read` at the step's base or head,
`search`. It would then need no working checkout at all, and its read scope would be enforced
by what the tools return, not by which folder it was started in. That also closes the
no-sandbox gap noted in `salon unbuilt/security-gaps.md` for read-only roles, because a reviewer with only
those tools has nothing that can read outside them.

## Worktrees: never force-delete dirty work

Rule 3: "Never force-delete dirty worktrees." `adapters/workspace/gitworktree/commands.go`
omits `--force` on purpose, so a dirty tree makes removal fail. A killed session keeps its
worktree. `ForceDestroy` runs only after `StashUncommitted` has captured the work.

**Salon:** `Driver.cs` L765 discards a step's worktree in a `finally` block on every outcome
except a driver crash. That includes a failed, timed-out or scope-violating step. Unless that
step's diff is kept elsewhere (not checked), its work is lost when it might have been the
evidence of what went wrong. A cheap fix: before discarding a worktree whose step did not
succeed, record its diff as an event, or commit it to a `salon/discarded/...` ref.

## What salon has that AO does not

- **Spend limits.** AO has none: no per-session token budget and no worker cap.
  `service/usage/` only reports tokens and cost. Its one cost control is waiting out a
  provider's own rate limit: auto-resume after the reset, re-checked every 5 minutes
  (`service/chat/usage_limit.go`). Salon's weighted limit is a real difference. **Salon does
  not, however, appear to handle a provider usage-limit reset** (nothing in `src/` matches
  rate or usage limit). A task that hits Claude's plan limit mid-step probably escalates or
  fails. Waiting for the reset, as AO does, would fit beside salon's own budget stop.
- **Deterministic sequencing and gates.** In AO, the human gate is GitHub approval plus a merge
  button guarded by the reviewed SHA (`adapters/scm/github/merge_action.go`). Nothing stops the
  conductor from skipping review.
- **Agents never merge.** This holds in both, but in AO it is a prompt rule ("Do not merge
  unless explicitly asked"), and in salon it is the driver's job.

## A warning from its size

AO's architecture doc carries paragraph-long edge-case rules: background-task inventories per
harness, ACP host reconnect bracketing, branch renames after a generated slug. They come from
supporting dozens of harnesses in interactive TUI and chat, with handoff between them. Salon's
choice of one headless provider behind an adapter, and branches named from addresses, avoids
whole classes of that. The branch-rename section alone (`architecture.md`, "Session spawn
flow") is a good argument for never renaming a branch an agent might already have pushed.

## Suggested follow-ups, in order of value for cost

Each was written into salon's planning documents on 2026-11-29, as a proposal open to the human:

1. Same-failure detection in the revise loop: escalate, or say so, when a check's report
   repeats. `plans/checks_that_fail_unfairly_plan.md`, H and open point 15.
2. Keep a failed step's diff before discarding its worktree. Same plan, I and open point 16.
3. A first-activity window on agent steps. Same plan, J and open point 17.
4. Wait out a provider usage-limit reset instead of failing. `plans/done/budget_plan.md`, Open.
5. Give the author only the located findings; try withholding the summary. `salon unbuilt/review-feedback.md`.
6. Batch the Desk's news. Salon already gives no turn for a finished task. What is left is
   gathering escalations that arrive close together, and not interrupting the user mid-message.
   `plans/desk_and_dogfooding_plan.md`, Open points.
7. Longer term: structured read tools for verifiers, replacing a checkout. `salon unbuilt/security-gaps.md`.
8. Write "never store derived status" and "a failed probe is not death" down as
   invariants. `salon unbuilt/project-state.md`, "Two rules of state, proposed to be written down".

The conductor-prompt evidence was in section 1 of the old `design.md`, since cut.
