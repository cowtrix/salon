# OpenHands: what salon can learn

Research date: 2026-11-29. Read from shallow clones; nothing in them was built, installed or
run. Claims about salon were checked against `src/` on the same date unless a line says not.

Sources:

- `github.com/OpenHands/OpenHands` (was `All-Hands-AI/OpenHands`) at commit `1e738f70`
  (2026-11-28). It is now only the "Agent Canvas" React frontend. Its `AGENTS.md` table says
  the agent, the events, the conversations and the server live elsewhere.
- `github.com/OpenHands/software-agent-sdk` at commit `68104e78` (2026-11-29). This is the
  current agent ("V1"). Paths below are relative to it unless marked otherwise.
- The legacy agent ("V0", with `AgentController`, `AgentDelegateAction` and micro-agents), read at
  tag `1.0.0` of `OpenHands/OpenHands` (commit `0cb27a4a`, 2025-12-15), sparse checkout of
  `openhands/controller`, `events`, `runtime`, `security`, `core`. Paths marked **V0:**.

Earlier notes in this folder had no primary source on OpenHands
(`role_based_frameworks_and_failure_modes.md`, Gaps). This note covers its code. Product
documentation at docs.openhands.dev was not read, and nothing here measures how well any of
these mechanisms work.

## What it is

It is a single agent loop: an LLM picks tool calls, the tools run, and their observations are
fed back. Around that loop sit an iteration cap, a cost cap, a stuck detector, a context
condenser, an optional security analyzer with a confirmation policy, and sub-agents started
through a tool. There is no workflow, no separate verifier and no gate. "Done" is the agent
calling `finish`, or optionally an LLM judge or critic saying so. Since V0 the project has
been split up and largely rewritten. The SDK holds about 2,300 files.

The contrast with salon is the one in section 1 of the old `design.md`, since cut. OpenHands makes the agent loop
safe and long-lived. Salon makes the workflow around the loop deterministic and leaves the
loop to Claude Code.

## The event log, and a status stored beside it

`openhands-sdk/openhands/sdk/conversation/`:

- Every event is a frozen Pydantic model (`event/base.py` L21-41). Each one is written as its
  own file, `events/event-00042-<uuid>.json`, under a file lock, after a length-marker check
  for other writers (`event_store.py` L315-379, `persistence_const.py`).
- What the LLM sees is a projection of the log. `events_to_messages` (`event/base.py`
  L108-174) is "a read-only projection over the event log", and the condenser's `View` is
  built the same way (below).
- **The status is not derived.** `ConversationState` keeps `execution_status` (IDLE, RUNNING,
  PAUSED, WAITING_FOR_CONFIRMATION, FINISHED, ERROR, STUCK) as a field in `base_state.json`.
  Any public field that changes is saved again at once (`state.py` L776-829). On load the
  snapshot is what counts (`state.py` L694-745: "base_state.json is the single source of
  truth"). The accumulated cost is in the same snapshot.
- The status's transition table forbids only three moves. The comment explains why: "the
  lifecycle is almost fully connected" (`state.py` L84-114).
- **The stored status goes stale, and code has to repair it.** The agent server treats a
  conversation loaded as RUNNING as a crash. It sets ERROR and appends an `AgentErrorEvent`
  for the first action with no observation: "A restart occurred while this tool was in
  progress" (`openhands-agent-server/.../event_service.py` L1580-1626). The server scans for
  RUNNING records at start to do this (`conversation_service.py` L2516-2535). The same block
  works around a second drift between the two stores: "The persisted HEAD can lag this action
  when the process dies after writing the event file but before autosaving leaf_event_id".
- One thing *is* derived from the log. The actions waiting for confirmation are the actions
  with no matching observation, rejection or error (`state.py` L889-929,
  `get_unmatched_actions`). That one derivation drives confirmation, rejection and crash
  recovery.
- An unreadable event file is replaced in memory by a stand-in error event that keeps its id
  and place, "Failing every read over one empty or truncated file would make the whole
  conversation unopenable" (`event_store.py` L252-299).
- The doc `.agents/skills/verify-agent-server/references/feature-map/F06-conversation-events.md`
  calls this "an append-only event log" with "one state update per changed field". That is
  true on the server: field changes are published and appended as `ConversationStateUpdateEvent`
  (`event_service.py` L1302-1317, `local_conversation.py` L527-533). But they are a record of
  the snapshot, and the snapshot is what is read back.
- **V0** pickled the whole `State` to base64 (`controller/state/state.py` L122-170), leaving
  out the history, which "will be restored from the event stream".

**Lesson:** this is evidence for salon's first rule of state (`salon unbuilt/project-state.md`). A
project with many contributors stores the status beside the log, and then needs crash code
for the two ways the snapshot and the log come apart. Salon folds the log
(`TaskState.Fold`, `Salon.Core/TaskState.cs` L88) and has neither problem. OpenHands'
`get_unmatched_actions` shows the derived approach doing real work at small cost.

On a damaged log the two projects differ. Salon ignores a cut-off final line, and treats a
bad line anywhere else as an error (`ReadAll`, `Salon.Engine/EventStore.cs` L21-49). The
page's reader stops at such a line and reports it (`ReadFrom`, L51-108). OpenHands keeps
reading past any number of bad files. Salon writes one file with `Flush(true)` per append
(L138-146), so a bad middle line means something worse than a crash, and stopping is the
right answer. Nothing to change.

## Condensation is an event, and the log keeps everything

`context/condenser/`, `event/condenser.py`, `context/view/`:

- A `Condensation` event names the event ids that are forgotten, and optionally a summary
  and where to put it (`event/condenser.py` L11-96). Nothing is deleted. The next `View` is
  the log with those ids left out and the summary put in (`apply`, L83-96). The full history
  stays on disk, and what the LLM was shown at any step can be rebuilt.
- The default is `LLMSummarizingCondenser` with `max_size=80` events and `keep_first=4`
  (`llm_summarizing_condenser.py` L558-566). It condenses when the view has more than
  `max_size` events, when it passes a token limit, or when asked. It drops about half and
  never touches the first `keep_first` events, which are the system prompt and the first user
  message (L54-90, L282-340).
- Condensing on request is a real path. A `CondensationRequest` event triggers it, and a
  context-window error from the LLM raises that request itself (`agent/agent.py` L1000-1033).
  A HARD request that cannot be met falls back to a "hard context reset" (`base.py`
  L163-202).
- The summary prompt asks for fixed sections: USER_CONTEXT, TASK_TRACKING ("PRESERVE TASK
  IDs"), COMPLETED, PENDING, CODE_STATE, TESTS, CHANGES, VERSION_CONTROL_STATUS
  (`prompts/summarizing_system.j2`).
- The view enforces API properties before any cut. A tool call is never separated from its
  result, and a parallel batch is never split (`view/properties/*.py`, `view.py` L38-52).

**Salon** treats compression as a named event (`manual/architecture.md`, "A compressed session"),
and this part is built. Claude Code's `compact_boundary` is read into `AgentSessionCompressed`
(`Salon.Providers.ClaudeCode/ClaudeStream.cs` L52-55) and logged as `SessionCompressed` with
trigger and size (`Salon.Core/Events.cs` L356-365). The threshold is passed as `--autocompact`
(`ClaudeCommand.cs` L98-101). Three parts of the design are not found in `src/`:

- **"A compressed session is told to re-read [the plan]."** `PromptBuilder` has nothing on
  it. A `-p` step has no way to tell the session anything after it starts, except through
  the result of one of salon's tool calls.
- **A request to compress now.** `CompressionTrigger.Requested` is recognised if it happens
  (`ClaudeStream.cs` L55), but nothing asks for it.
- **What was kept.** Salon logs that a compression happened, not what the summary said.

**Lessons:**

- **Pin the brief.** OpenHands never condenses its first four events. Salon sends the whole
  prompt (role, description, scope, inputs) as the first user message on stdin
  (`ClaudeCodeProvider.cs` L189-200), and no system prompt is set. Whether Claude Code's
  compaction keeps that message verbatim was not checked. If it does not, the step's
  description can be lost to a summary, which is exactly what the old `design.md` said compression
  risks. The part that must survive could be passed with `--append-system-prompt`. That is
  a one-line test to run first.
- **The re-read could come back with a tool result.** The next `build`, `test` or `report`
  result after a `SessionCompressed` event in the same attempt could end with one line
  telling the agent to re-read the plan and the description. It is the only channel salon
  has into a running step. Small, and it carries out a sentence the old `design.md` contained.
- **The fixed summary sections** suit salon's Desk, the one long-lived session, if salon ever
  asks for compression itself.

## Stuck detection: five patterns, a nudge before the stop

`conversation/stuck_detector.py` (539 lines), thresholds in `conversation/types.py`
L240-251, wired in `conversation/impl/local_conversation.py` L899-924:

1. The same action and the same observation, 4 times.
2. The same action ending in the same error, more than 3 times.
3. A monologue: 3 agent messages in a row with no user input.
4. An alternating A-B-A-B pattern of actions and observations, over 6.
5. A loop of context-window errors. This one is a `return False` with a TODO (L476-486).

Details that matter:

- Equality ignores ids, timing and metrics (`_event_eq`, L488-539). **V0** also ignored the
  process id in command output and compared only the first three lines of an edit
  (`controller/stuck.py` L457-481).
- Only events after the last user message count (L82-113). A stuck run that is resumed gets
  a fresh window (`mark_resumed`, L56-64), "otherwise the detector sets STUCK again before
  the agent takes another step".
- **Pattern 2 nudges once before it stops.** When the action-and-error streak reaches its
  threshold, a message is injected: "You've called `X` with the same arguments 3 times in a
  row and gotten the same error each time ... either correct the arguments or try a
  different approach" (L367-406). The stop comes on the next repeat.
- STUCK ends the run. It does not raise (`local_conversation.py` L2659-2661).
- **V0** offered recovery in the CLI: rewind to before the loop, or restart from the last user
  message (`controller/agent_controller.py` L1108-1140).

**Salon** has no detector inside a step. A looping step runs until it gives up or hits the
step timeout. The inputs for one are already there. Every tool call Claude makes is logged
as `AgentOutput` with kind `toolCall` and its input (`Driver.cs` L921-923). Salon's own calls
are `ToolCallStarted` and `ToolCallFinished` with the selection
(`Salon.Core/Events.cs` L128-146), and their results have a `CommandReport`. Salon's agents
have no shell (`ClaudeCommand.cs` L12-15: `Read,Glob,Grep,Edit,Write` and salon's tools), so
the loop OpenHands sees most, a command run again, is limited to `build` and `test`.

**Lesson:** an in-step "same call, same report" rule on salon's own tools. On the third
`test` with the same selection that returns the same failures and no file changed between
calls, the result ends with OpenHands' nudge. On the fourth, the attempt ends as failed with
the reason "repeated test without change". This is different from
`plans/checks_that_fail_unfairly_plan.md` H, which compares the driver's check across
attempts. This one is within one attempt and costs one comparison per call. A detector over
Claude's own Read and Edit calls would be worth less: salon sees only their name and input,
not their results.

## Iteration and cost limits

- `max_iterations` defaults to 500 per run (`state.py` L162-167, L631). `max_budget_per_run`
  is in US dollars across all of the run's LLMs, condenser included, and is unbounded by
  default (L168-172).
- **Both are checked after every agent step**, that is after every LLM call. A hit sets ERROR
  and appends a `ConversationErrorEvent` with code `MaxBudgetReached` or `MaxIterationsReached`
  (`local_conversation.py` L858-873, L2777-2810). A finish on the last iteration is kept as
  FINISHED.
- The run loop is written four times, sync and async, with and without streaming. The
  iteration check appears at L2785, L3094, L3126, L3167, L3265 and L3297.
- **V0** could raise a limit that was hit, but only in interactive mode:
  `IterationControlFlag.increase_limit` does nothing when `headless_mode` is set
  (`controller/state/control_flags.py` L43-56).

**Salon** checks its budget only before a step starts (`Salon.Core/Planner.cs` L54-57,
L90-95). `plans/done/budget_plan.md`, "Known limits", already says a task can end over the limit
by what its last step spent. Salon cannot do better today, because it learns a step's cost
only at the end. The Claude adapter emits `AgentUsage` once, from the final `result` message
(`ClaudeStream.Finish`, L66-72), and the driver logs it as `UsageReported` (`Driver.cs`
L929-930).

**Lessons:**

- **Check the budget during a step, not only between steps.** OpenHands shows that a check
  after every LLM call is cheap. Salon would end the step (cancel the provider) and record
  `BudgetExceeded` as it does now. This needs the adapter to report usage as it goes, from
  each `assistant` message, if `stream-json` carries usage there. That was not checked.
- Salon's `salon budget` is V0's `increase_limit` done properly: a recorded human act in
  either mode, not a flag that only works with a person present.
- Salon's planner is one pure function (`Planner.Next`). OpenHands' four copies of the loop
  are the cost of putting limits inside the loop. This is a reason to keep salon's limits in
  `Salon.Core`.

## Security analyzer and confirmation mode

`openhands-sdk/openhands/sdk/security/`, `agent/agent.py` L1301-1413:

- The default is no analyzer and `NeverConfirm` (`state.py` L182-186).
- A policy is `AlwaysConfirm`, `NeverConfirm` or `ConfirmRisky(threshold=HIGH,
  confirm_unknown=True)` (`confirmation_policy.py`).
- **`LLMSecurityAnalyzer` returns the risk the acting LLM gave its own call**
  (`llm_analyzer.py` L20-29). Every tool schema gets an extra `security_risk` argument
  (`add_security_risk_prediction=True`, `agent.py` L955), and the agent fills it in.
- The other analyzers are deterministic: patterns, and "policy rails" that parse shell
  commands with tree-sitter for fetch-to-exec, raw disk writes and catastrophic deletes
  (`defense_in_depth/policy_rails.py`, 928 lines, over `shell_semantics.py`, 1,506 lines).
  `EnsembleSecurityAnalyzer` takes the worst concrete result, and an analyzer that raises
  counts as HIGH (`ensemble.py` L78-101, `analyzer.py` L127-144).
- **Confirmation is derived from the log.** An action that needs confirmation is recorded and
  not run. The status becomes WAITING_FOR_CONFIRMATION (`agent.py` L1376-1386). The next
  `run()` executes the unmatched actions, which is "implicit confirmation" (`agent.py`
  L859-872). `reject_pending_actions` writes a `UserRejectObservation` for each one
  (`local_conversation.py` L3445-3485). Each verdict is logged as a `SecurityAnalysisEvent`.
- **V0** enforced it differently. The runtime subscribed to the event stream and ran every
  Action it saw. Confirmation was a field on the action that the runtime checked
  (`runtime/base.py` L322-380, L1030-1050).
- **A sub-agent's confirmation is approved when nobody is asked.** `TaskManager` runs a
  waiting sub-agent again "if self._confirmation_handler is None or
  self._confirmation_handler(...)" (`openhands-tools/.../task/manager.py` L465-484; the same
  in `delegate/impl.py` L135). The `TaskTool.create` docstring describes the handler as
  optional, and does not say that leaving it out approves everything (`task/definition.py`
  L240-247).

**Lessons:**

- **Evidence for giving agents no shell** (`salon unbuilt/tools-and-rights.md`, "Shell right"). Once an agent has a shell, deciding what a
  command will do takes about 2,400 lines of shell parsing for three rules. The alternative is
  to trust the agent's own label. Salon gives no shell and interprets `build` and `test`
  itself. That avoids the whole problem, and its cost (`salon unbuilt/tools-and-rights.md`: weaker at fixing a broken
  build) is smaller than this.
- **The self-rated risk is the self-judging problem** in another form. If salon's shell right
  is built, it should not ask the agent how risky its command is.
- **The confirmation shape fits a shell right or a `script` call.** The call is recorded with
  no result, a person approves or rejects, and the rejection is the call's result. The
  pending state is derived from "call with no result". This matches salon's gates. The
  sub-agent default is a warning: an approval path must fail closed when there is nobody to
  ask.

## The sandbox boundary moved from each action to the whole agent

- **V0:** each action went over HTTP to an `action_execution_server` in the container
  (`runtime/action_execution_server.py` L814-833, `POST /execute_action`), with a default
  hard timeout per action (`runtime/base.py` L370-374).
- **V1:** a `RemoteWorkspace` makes the factory return a `RemoteConversation`. The whole agent
  loop runs in an agent server inside the sandbox, and the client sends messages and reads
  events (`conversation/conversation.py` L24-42). A `LocalWorkspace` runs it on the host.
  The frontend README's first option says so: "the agent will have full access to your
  filesystem".
- One server owns a conversation through a lease. It has a 45-second TTL, a generation number,
  and the owner's host, pid and process start time (`agent_server/conversation_lease.py`
  L18-60). The start time is read from `/proc` "so together with the PID it identifies one
  process incarnation".

**Lesson:** salon's shape is V1's. The agent runs whole in a worktree, and only salon's tools
cross a boundary. OpenHands has no local answer either to the no-sandbox gap salon records
(`salon unbuilt/security-gaps.md`). Its answer is to run the whole agent in a container.
The lease's pid-plus-start-time is salon's `ProcessIdentity` again, arrived at separately.
That makes three projects now (with Orchestrator.inc).

## Delegation: from a shared budget to a fresh one

**V0, `AgentDelegateAction`** (`controller/agent_controller.py` L724-840):

- The child got the parent's own `iteration_flag` and `budget_flag` objects and shared
  metrics: "global metrics should be shared between parent and child". A child spent from the
  parent's allowance.
- Parent and child shared one event stream. The child started at the next event id, and a
  stuck child counted as a stuck parent (L1098-1106).
- The child's result went back as `key: value` pairs of its outputs. A TODO says "replace this
  with AI-generated summary (#2395)".

**V1, the `task` tool** (`openhands-tools/openhands/tools/task/manager.py`):

- **A child gets the parent's cap as a fresh cap of its own**, not what the parent has left:
  "definition value, else inherit the parent's" (L275-279). Its cost is added to the parent's
  only when it ends (`_update_parent_metrics`, L502-510). The parent's check after each step
  cannot see a child that is still running. One step of the parent can spend its own budget
  plus a whole budget for every child.
- **Children work in the parent's own directory** (L327-345, `workspace=parent.state.workspace.working_dir`).
  The older `delegate` tool, "deprecated since v1.60.0" (`delegate/definition.py`), ran up to
  5 children at once on threads in that same directory (`delegate/impl.py` L165-181, L371).
- **The tool scope is off by default.** `SubAgentScope.tools` is `False`, so a sub-agent may
  hold tools its parent lacks unless the caller asks otherwise (`sdk/subagent/scope.py`
  L38-76). MCP servers are always the parent's (L79-96).
- No cap on nesting depth was found. A child can delegate further if its definition lists the
  `task` tool.
- A non-FINISHED child comes back as an error with its partial output, never as an empty
  success (`manager.py` L412-463). This part is good.

**Lesson:** this is evidence for `salon unbuilt/boards-and-spawn.md`, "Spawn rights", rule 9: "a grant never widens", budget
from the parent's. OpenHands had shared budgets and then moved to fresh copies of the cap. It
did not record a reason. The result is that a parent's limit no longer bounds the tree under
it. Salon's spawn is not built (only a `Spawned` value in `WorldView.cs` L32 and mock scenes),
so the point to keep is this: when `spawn` is built, the child's budget is carved out of the
parent's remaining allowance when it starts, and the parent's check counts the child's usage
as it arrives. Each child also gets its own worktree, which is what keeps parallel children
apart. OpenHands' children share one folder.

Claude Code's native sub-agents are off in salon: the `Task` tool is not in `--tools`
(`ClaudeCommand.cs` L12-15, L87).

## Micro-agents became skills, and some fire on a path

`openhands-sdk/openhands/sdk/skills/skill.py`, `context/agent_context.py`:

- `.openhands/microagents/` is "deprecated" in favour of `.agents/skills/` (L958, L1081-1092).
  `AGENTS.md`, `.cursorrules` and nested `AGENTS.md` files load as skills scoped to their
  folder (L1120-1150).
- A skill fires on a whole-word keyword in a user message (`match_trigger`, L735-757), or **on
  a file path the agent touches** (`match_path_trigger`, L759-767). A path rule is added to
  that tool's observation as "The following rule applies because a file you touched matches
  ...", once per conversation (`agent_context.py` L570-613, `local_conversation.py` L715-739).

**Lesson for the Catalogue** (`salon unbuilt/catalogue.md`): delivery by
path is a third way, beside expanding a cited address and `resolve`. An entry can name the
paths it is about, and an agent that reaches them is told once. Salon cannot attach text to
Claude's own Read and Edit results. It could add the text to its own tool results, or put
the entries whose paths fall in the step's write scope into the prompt at the start. The
second needs no new channel and is cheap. Low value until the Catalogue has many entries.

## Judges and critics: the agent's own model, reading the agent's own account

- The `/goal` loop asks a judge LLM whether the objective is met, up to 10 rounds
  (`conversation/goal/controller.py`). The judge is told to treat "merely-claimed-but-unverified
  evidence as NOT satisfied" (`goal/prompts.py`). But the evidence it reads is the transcript
  (`goal/judge.py` L46-96). When no judge is given, the server uses the agent's own LLM
  (`event_service.py` L2005-2006). The docstring calls it "The second LLM that grades
  completion".
- A critic scores the finished trajectory and patch and can send the agent round again below
  a threshold, by default 0.6 for at most 3 rounds (`critic/base.py`). `EmptyPatchCritic`
  only checks that the patch is not empty.

**Lesson:** evidence for salon's invariants 2 and 4. A judge on the author's model, reading
the author's transcript, is the self-judging setup that the research behind section 1
of the old `design.md`, since cut, warns against. Salon's driver runs the check itself, and its verifier runs on another model.

## How a headless run reports its result

- **V0:** in headless mode, an agent waiting for user input got a made-up user reply:
  "Please continue on whatever approach you think is suitable ... IMPORTANT: YOU SHOULD NEVER
  ASK FOR HUMAN RESPONSE" (`core/main.py` L215-225, L314-327). `main` ran the controller with
  `asyncio.run(...)` and dropped the final state (L377-386). The process's exit code did not
  depend on how the run ended.
- **V1:** `LocalConversation.run()` does not raise for the iteration cap or for STUCK. "The run
  returns with `state.execution_status` set to `ERROR` or `STUCK`", while
  `RemoteConversation.run()` raises (`local_conversation.py` L2659-2663). The GitHub Actions
  example calls `conversation.run()` and then logs "Task completed successfully" without
  looking at the status (`examples/03_github_workflows/01_basic_action/agent_script.py`
  L158-165).
- `preset/task_outcome.py` adds an "experimental" structured outcome: success,
  partial_success, blocked, failed or unknown, with a summary.

**Lesson:** both versions show salon's choices are right. An agent that cannot proceed calls
`cannot_do` and the task escalates. Nothing answers it with "never ask". `salon task` exits 0,
2 or 3 for done, escalated or over budget (`Salon.Cli/Program.cs` L16-20, L623-628). One gap:
a task **rejected** at a gate exits 0, the same as approved (`_ => Ok`). A script that runs
salon cannot tell them apart without reading the output. A separate code for Rejected costs
one line.

## What salon has that OpenHands does not

- **A workflow, and checks the agent did not run.** OpenHands' only verification is optional:
  a critic or judge, by default on the agent's own model.
- **Write scope.** OpenHands has no per-step write scope and no comparison of changed files to
  an allowed set. Its sub-agents share a folder.
- **A status that is never stored.** OpenHands stores one and writes repair code for it.
- **A budget that bounds a tree of agents.** OpenHands had one in V0 and dropped it.
- **Human decisions as recorded events with reasons** (`decide`, `retry`, `budget`). In
  OpenHands, approval is calling `run()` again.

## A warning from its history

OpenHands rewrote its core once (V0 to V1). In both versions, enforcement lived inside the
agent loop: limits, stuck checks, confirmation, condensation. Each new way of running the loop
needed its own copy: sync, async, streaming, ACP agents, sub-agents. `acp_agent.py` alone is
5,158 lines, for running Claude Code and others behind the same loop. Salon keeps
enforcement in a driver outside the loop and treats the harness as a black box behind one
adapter. That is why it needs little of this.

## Not established

- Whether Claude Code's compaction keeps the first user message (salon's whole prompt)
  verbatim, and whether `stream-json` gives usage per message. Both decide how cheap the first
  two follow-ups are.
- Why OpenHands moved sub-agents from a shared budget to fresh caps. No design record was
  found in the SDK repository. PR history was not read.
- Whether OpenHands' stuck detector or condenser works well. Nothing here is measured, and no
  evaluation results were read.
- The OpenHands CLI (`OpenHands/OpenHands-CLI`) was not cloned. Headless reporting was read
  from V0's `core/main.py`, the SDK's `run()` and one example.

## Suggested follow-ups, in order of value for cost

None of these has been written into salon's plans. Each is offered to the human.

1. **Test whether a step's brief survives compaction.** Run one step past `--autocompact` and
   look at what the session still holds. If the brief is lost, pass the part that must survive
   with `--append-system-prompt`. Cheap, and it decides whether the worry is real.
   `manual/architecture.md`, "A compressed session".
2. **Re-read after compression, through the next tool result.** After a `SessionCompressed`
   event in an attempt, the next `build`, `test` or `report` result ends with one line asking
   the agent to re-read the plan and the description. This carries out a sentence of
   the old `design.md`, since cut. Same section.
3. **"Same call, same report" inside a step.** Nudge on the third identical `test` or `build`
   call with an identical report and no file changed in between. End the attempt on the
   fourth. A companion to `plans/checks_that_fail_unfairly_plan.md` H.
4. **A distinct exit code for Rejected.** One line in `Program.Report`.
5. **Check the budget during a step.** Have the adapter report usage as it arrives, and end
   the step once the budget or the repository's limit is passed. First find out whether
   `stream-json` carries usage on each message.
   `plans/done/budget_plan.md`, "Known limits", second item.
6. **When `spawn` is built:** carve the child's budget out of the parent's remainder at start,
   count child usage as it arrives, give every child its own worktree, and fail closed on any
   approval with no one to ask. `salon unbuilt/boards-and-spawn.md`, "Spawn rights".
7. **Later, for the Catalogue:** let an entry name the paths it is about, and put those whose
   paths fall in a step's write scope into its prompt. `salon unbuilt/catalogue.md`.
8. **If a shell right is built:** record a shell call with no result until a person approves
   it, and never ask the agent to rate its own risk. `salon unbuilt/tools-and-rights.md`.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- Telling a task's step to re-read its brief after a compression: `salon unbuilt/provider-features.md`.
- Charging a child's spending to its parent as it is reported, and a child's own worktree: `salon unbuilt/boards-and-spawn.md`, "Proposals from what others got wrong".
- Usage reported only when a step ends: `plans/done/budget_plan.md`, Open, "A limit inside a step".
- Stuck detection within a step: `plans/checks_that_fail_unfairly_plan.md`, L and open point 19.
- A rejected task exiting 0: `plans/desk_and_dogfooding_plan.md`, Open points, "Small things found in other projects' code".
