# Roo Code: what salon can learn

Research date: 2026-11-29. Source: github.com/RooCodeInc/Roo-Code at commit `b867ec91`
(2026-05-15, version 3.53.0), read from a shallow clone; nothing in it was run. Paths are
relative to that repository. **The repository is archived** (GitHub reports `archived: true`,
last push 2026-05-15). Its last changelog entry says the original team has moved to another
product and "a community team has stepped up to carry Roo Code forward"; no successor
repository was identified. Cline was read for comparison at `d92f9393` (2026-11-28), also from
a shallow clone and not run. Kilo Code was not read. Claims about salon were checked against
`src/` on the same date.

## What it is

A VS Code extension, forked from Cline, that runs one agent conversation at a time against
the open workspace. A *mode* is a named persona (role text plus instructions) with a set of
*tool groups*: `read`, `edit`, `command`, `mcp`, `modes`. Built-in modes are Architect, Code,
Ask, Debug and Orchestrator ("Boomerang"). A user can add modes globally or per project in
`.roomodes`. Every tool call either runs at once or waits for the human to click approve,
depending on auto-approval settings. Checkpoints are commits in a shadow git repository.
About 1,200 TypeScript files.

The contrast with salon: Roo is a single interactive agent whose restrictions sit between
the model and its tools, inside the same process, with the human as the usual approver.
Salon runs headless steps and judges what they did afterwards. Roo checks *before the act*;
salon checks *after the step*.

## Modes: tool groups and `fileRegex`, checked before the tool runs

Declared in `packages/types/src/mode.ts`. A group entry is either a name or a pair of name and
options, and the only option is `fileRegex` plus a `description` (L9-37). The regex is
validated as a regex when the mode is parsed (L12-26). The built-in modes (L168-226):

- Architect: `["read", ["edit", { fileRegex: "\\.md$", description: "Markdown files only" }], "mcp"]`
- Code and Debug: `["read", "edit", "command", "mcp"]`
- Ask: `["read", "mcp"]`
- Orchestrator: `groups: []`

`src/shared/tools.ts` L296-325 maps groups to tools. `edit` is `apply_diff`, `write_to_file`,
`generate_image`, plus model-specific `edit`, `search_replace`, `edit_file`, `apply_patch`.
`command` is `execute_command`. Seven tools are `ALWAYS_AVAILABLE_TOOLS` in every mode,
including `switch_mode` and `new_task` (L317-325).

Enforcement has two layers:

1. **The tool is not offered.** `filterNativeToolsForMode`
   (`src/core/prompts/tools/filter-tools-for-mode.ts` L225) leaves out tools the mode lacks.
2. **The call is refused before it runs.** `presentAssistantMessage.ts` L566-627 calls
   `validateToolUse` on every complete tool block, before the `switch` that executes it
   (L651). `isToolAllowedForMode` (`src/core/tools/validateToolUse.ts` L120-239) throws
   `FileRestrictionError` when an edit's path does not match `fileRegex` (L206-214). The error
   goes back to the model as an `is_error` tool result, and the turn goes on. The mode and
   custom modes are re-read from provider state on every call (`presentAssistantMessage.ts`
   L321-322).

The check is on the *arguments*, not on the effect, and that leaves gaps (read, not run):

- **The path is the model's string, not normalised.** `doesFileMatchRegex` runs
  `new RegExp(pattern).test(filePath)` on `toolParams.path` as given (L110-118, L207).
  `WriteToFileTool` then writes to `path.resolve(task.cwd, relPath)` (L61). A mode with
  `fileRegex: "^docs/"` would let `docs/../src/app.ts` through. The built-in `\.md$` is not
  affected, because the suffix is still checked.
- **The check runs only when an edit parameter is truthy** (`EDIT_OPERATION_PARAMS`, L65-76,
  L209). `write_to_file` with `content: ""` skips the regex, and `WriteToFileTool` refuses
  only `undefined` content (L42), so an empty write would empty a file outside the pattern.
- **`apply_patch` checks only `Add`, `Delete` and `Update File` markers** (L79,
  L216-230). The parser also accepts `*** Move to: <path>` (`apply-patch/parser.ts` L13, L23,
  L241), and `ApplyPatchTool` writes the new content there after checking `.rooignore`,
  protection and the workspace, but not `fileRegex` (`ApplyPatchTool.ts` L374-410). In
  Architect mode, a patch that updates `notes.md` and moves it to `src/x.ts` would pass.
  `apply_patch` is offered only to models that list it (for example
  `packages/types/src/providers/openai-codex.ts` L30).
- **The terminal is not covered at all.** `ExecuteCommandTool.ts` consults only `.rooignore`
  (L57) and approval (L67). Any mode holding `command` can write anywhere through the shell.
  No built-in mode has both a `fileRegex` and `command`, so the built-ins are not exposed, but
  a custom mode that combines them is.
- `.rooignore` checks commands too, but only when the first word is one of a fixed list of
  readers (`cat`, `grep`, `sed`, `Get-Content`, ...; `RooIgnoreController.ts` L123-172). It
  does not check `python`, `node` or `cp`.

Cline came to the same place. Its plan mode keeps `run_commands` for investigation, and a
guard was added because "models (especially weaker ones) use it to edit files anyway"
(`sdk/packages/core/src/extensions/tools/command-guard.ts` L1-18). The guard is a list of
file-changing command words and redirections, and the comment says it "will not catch every
possible mutation (e.g. `python -c \"open(..., 'w')\"`)".

**Lessons:**

- **A check before the act is feedback, not a guarantee.** Every gap above is a difference
  between what the arguments say and what the tool does. Salon's check is on what git reports
  as changed in the step's worktree (`Driver.OutsideScope`, `src/Salon.Engine/Driver.cs`
  L501-504, used at L992-1004), so `..`, empty writes, moves and side-door writes all show up
  as changed paths. Salon should keep that check as the authority whatever is added in front.
- **What the check before the act buys is the turn, not the safety.** Roo's refusal comes
  back as a tool error and the agent corrects itself in the same conversation. Salon's
  refusal discards the whole attempt ("If anything else is created or changed, the whole
  attempt is discarded", `src/Salon.Core/PromptBuilder.cs` L59), after the step has spent its
  tokens. Salon already learns of each write as it happens: the Claude adapter turns each
  `Edit`/`Write` into `AgentFileChanged` (`src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
  L159-165), and the driver records it (`Driver.cs` L925-928). Nothing acts on it until the
  next `build` or `test` call (`StepTools.cs` L194-202) or the end of the step. Two cheap
  options, both a second layer in the sense of `manual/architecture.md`, "Where a step may write":
  (a) refuse an out-of-scope `Edit`/`Write` in the provider, so the agent is told at the
  write. `ClaudeCommand.Arguments` passes no write scope to Claude Code today
  (`StepRequest.WriteScope` is set at `Driver.cs` L911 but nothing in
  `src/Salon.Providers.ClaudeCode` reads it). Whether Claude Code's path permission rules
  would hold under `--permission-mode acceptEdits` was not checked.
  (b) failing that, end the step at the first out-of-scope `AgentFileChanged` instead of
  letting it run to the end; the attempt is lost either way, and the rest of its spend is
  saved.
- **Salon's choice of no shell is confirmed by both projects.** Salon's author steps get
  `Read,Glob,Grep,Edit,Write` and no `Bash` (`ClaudeCommand.cs` L12). Roo and Cline each
  found that a path rule on edit tools means nothing once the agent holds a terminal. When
  salon's shell right is built, a step holding it should be treated as having no write
  scope before the act, only the check after it.

## Orchestrator ("Boomerang"): barred by tools, not by prompt, except for one door

The Orchestrator has `groups: []` (`mode.ts` L223): no read, no edit, no command, no MCP. That
is a mechanism, not a prompt rule, and is stronger than Orchestrator.inc's conductor (see the
AO note). Its custom instructions (L224-225) tell it to write each subtask's `message` with
"All necessary context", "A clearly defined scope", an instruction to finish with
`attempt_completion`, a result that "will be the source of truth used to keep track of what
was completed", and "these specific instructions supersede any conflicting general
instructions the subtask's mode might have".

But `switch_mode` and `new_task` are always available (`tools.ts` L317-325), so:

- **The Orchestrator can switch itself into Code mode** and then edit. `SwitchModeTool.ts`
  L31-59 checks only that the mode exists and asks approval, which `alwaysAllowModeSwitch`
  grants without asking (`src/core/auto-approval/index.ts` L156-158). Nothing ties a task to
  the mode it started in.
- **`new_task` may name any mode**, Orchestrator included (`NewTaskTool.ts` L91-97). Nothing
  limits depth or count, and no list says which modes a given mode may start.

**Lesson for spawn rights:** a conductor is barred only if no tool it holds can change its
own rights. Salon's step rights are fixed in `workflow.json`, and the grant in `salon unbuilt/boards-and-spawn.md`, "Spawn rights",
names *what* a step may spawn, how many and how deep, all of which Roo lacks. Rule 9 ("a grant
never widens") is the rule Roo breaks with `switch_mode`. A salon `spawn` tool must not offer
a role kind with more rights than the parent's, and there should be no salon equivalent of
`switch_mode` at all.

## The handoff: a brief down, a self-report up

`delegateParentAndOpenChild` (`src/core/webview/ClineProvider.ts` L2783-2915):

- **One task open at a time.** The parent's pending tool results are flushed to disk, then
  the parent is disposed (L2813-2847). Children run strictly one after another.
- The child gets **only the `message` string** and optional todos (L2876-2880), in the
  requested mode. It does not see the parent's conversation.
- The parent's history entry is set to `status: "delegated"`, `awaitingChildId`, and the
  child is added to `childIds`, *before* the child starts (L2903), to avoid a write race (L2882-2900).

`attempt_completion` in the child (`AttemptCompletionTool.ts` L82-129, L155-178) asks
`finishTask` approval (auto-approved by `alwaysAllowSubtasks`, `auto-approval/index.ts`
L160-162), then `reopenParentFromDelegation` (`ClineProvider.ts` L2918 on):

- Loads the parent's saved messages, finds the `new_task` tool_use, and writes a matching
  tool_result: `Subtask <id> completed.\n\nResult:\n<the child's result text>` (L2967-3032).
  If the result is already there it is overwritten, not added twice (L2985-2997).
- Marks the child `completed` and the parent `active` with `completionResultSummary`, then
  rebuilds the parent and resumes it without asking (L3045-3104).
- A child already marked `completed` does not report again when reopened from history
  (`AttemptCompletionTool.ts` L92-96).

What the parent gets is the child's own account and nothing else: no diff, no list of files,
no check result. The Orchestrator's prompt calls that account "the source of truth".

`attempt_completion` is refused when any tool failed in the same turn
(`AttemptCompletionTool.ts` L42-49), and optionally while todos are open (L51-68).

**Lessons:**

- **The child's report should not be the parent's only evidence.** `salon unbuilt/boards-and-spawn.md`, "Spawn rights", says
  "the parent's result is what the workflow consumes, and verification of the parent's output
  covers the children's work". With Roo's handoff, a parent reading only self-reports
  passes on whatever its children claimed. Salon's spawn result should carry what the driver
  knows: the child's commit, its changed paths, any scope violation and its check results,
  with the child's text marked as its own account.
- **A waiting parent is a durable state with an idempotent return.** Roo needed a status
  machine (`active`, `delegated`, `completed`), an `awaitingChildId`, ordering around a
  write race, and an overwrite-not-append rule for the result. Salon's event log gives most
  of that for free; the spawn plan should still state that a child's completion is recorded
  once and that replaying the log cannot deliver it twice.
- **A brief that overrides the child's role is a hole.** "These instructions supersede any
  conflicting general instructions the subtask's mode might have" lets the parent's text
  override a role. In salon the role prompt is the step library's and the parent supplies
  only the description and paths (`salon unbuilt/boards-and-spawn.md`, "How a spawn happens"). Keep it that way.

## Budget: per conversation, so a tree multiplies it

`AutoApprovalHandler` (`src/core/auto-approval/AutoApprovalHandler.ts`) caps auto-approved
work by `allowedMaxRequests` and `allowedMaxCost`, both unlimited by default (L51, L99). It
counts `api_req_started` messages and summed cost since the last reset (L53-57, L101-103).
Over the limit, the human is asked; a yes resets the count from that point (L59-74,
L107-123). It is checked before each API request (`src/core/task/Task.ts` L4092-4101).

Each `Task` has its own handler (`Task.ts` L482) and counts only its own messages. A child is
a new `Task`, so **each child gets the whole cap again**. Children's costs are summed
recursively only for display (`src/core/webview/aggregateTaskCosts.ts` L21-60, called from
`ClineProvider.getTaskWithAggregatedCosts` L1681-1693). An Orchestrator with a cap of 20
requests can start any number of children of 20 each.

Other limits: three consecutive mistakes ask the human (`DEFAULT_CONSECUTIVE_MISTAKE_LIMIT`,
`packages/types/src/provider-settings.ts` L29; `Task.ts` L2483), and three identical
consecutive tool calls ask the human (`ToolRepetitionDetector.ts` L18-53).

Cline's `spawn_agent` (`sdk/packages/core/src/extensions/tools/team/spawn-agent-tool.ts`
L117-202) runs a child with a configured tool set, `maxIterations`, a 5-minute timeout, and
returns its text with `inputTokens` and `outputTokens` to the parent. The usage is reported,
not charged against anything the parent holds (not read further). The parent writes the
child's system prompt (`input.systemPrompt`, L131-132).

**Lesson:** Roo is the plain case of what `salon unbuilt/boards-and-spawn.md` and `scopes_plan.md` guard
against ("an agent can only allocate a portion of its own budget to the subagent, not conjure
token budget from thin air"). Salon's budget is a task's today, counted from `UsageReported`
events. When `spawn` is built, a child's usage must be charged to the parent's task as it is
reported, not summed afterwards for the page.

## Custom modes and `.roomodes`

`CustomModesManager.ts` reads a global `custom_modes.yaml` and the workspace's `.roomodes`
(L19, L101), validates both with zod (L193), and merges them with project modes first
(L226-242). `getModeBySlug` checks custom modes before built-ins (`src/shared/modes.ts`
L51-59), so a repository's `.roomodes` can redefine `architect` or `orchestrator`. Both
files are watched and reloaded as soon as they change (L261-350).

`.roomodes`, `.roo/**`, `.rooignore`, `.vscode/**` and the rules files are write-protected
(`src/core/protect/RooProtectedController.ts` L15-23): an edit tool must ask, unless
`alwaysAllowWriteProtected` is set (`auto-approval/index.ts` L173-178). That protection
applies to edit tools only. `ExecuteCommandTool` does not consult it.

So a mode holding `command` could rewrite `.roomodes` through the shell, and the reloaded
definition would apply to its next tool call, since the mode is re-read from state on each
call. This was inferred from the code and not tried.

**Lesson:** salon already avoids this. `salon.json` is outside every agent's write scope, and
a started task keeps the write scope in its own `workflow.json`: `Driver.Open` does not
re-read the repository's scopes (`manual/workflows.md`). Worth stating as a rule, not only as a
fact of the code: *a running step's rights are read once, before it starts, from a file it
cannot write*.

## Auto-approval and the command lists

`checkAutoApproval` (`src/core/auto-approval/index.ts` L47-183) sorts each ask into a category
with its own switch: read-only, write, MCP, mode switch, subtasks, execute, follow-up
questions. Reading and writing outside the workspace, and writing protected files, each have
a further switch.

Commands (`src/core/auto-approval/commands.ts`):

- A command line is split into sub-commands (`parseCommand`); each is matched against
  `allowedCommands` and `deniedCommands` by **case-insensitive prefix**, and the longest match
  wins (L95-114, L340-368). `*` allows everything not denied.
- Any denied sub-command denies the line; all must be allowed for the line to run unasked
  (L256-293).
- A line with dangerous shell substitutions (`${var@P}`, indirect expansion, zsh `=(...)`,
  glob qualifiers with `e:`) is always asked, even if allowed (L22-65, L282-284).

**Lesson:** a prefix list is a convenience for an interactive user, not a boundary. Allowing
`git` allows `git -c core.hooksPath=...`; allowing `npm test` allows whatever the package's
scripts run. Salon's `build`, `test` and `script` tools (`manual/workflows.md`, "Files and tools") avoid composing
command lines at all, which is the stronger position. If salon ever offers a shell right with
a list, the list should name whole command lines, not prefixes.

## Checkpoints: a shadow git repository over the live workspace

`src/services/checkpoints/ShadowCheckpointService.ts`:

- The shadow repository lives in the extension's storage (one per task,
  `RepoPerTaskCheckpointService.ts` L6-14) with `core.worktree` set to the workspace
  (L176-180), so it commits the user's files without touching their `.git`. Commit signing
  is off and the identity is fixed.
- It refuses the home folder, Desktop, Documents and Downloads as workspaces (L111-127), and
  is disabled when a nested git repository is found (L134-147).
- A checkpoint is taken before the first edit of each assistant message
  (`presentAssistantMessage.ts` L651-705, `checkpointSaveAndMark` L957-967), before `new_task`,
  and on every message from the human (`Task.ts` L1465-1469). Not before `execute_command`.
- Restore is `git clean -f -d -f` then `git reset --hard <commit>` on the workspace
  (L353-354). In `restore` mode the conversation is also rewound to the checkpoint and the
  cost of the removed messages is reported (`src/core/checkpoints/index.ts` L234-300).

**Lesson:** salon gets the same from worktrees and a commit per successful step, without
writing over the user's checkout, and Roo's restore shows why that matters: `git clean`
removes untracked files the user may have made in the meantime. The one thing to take is the
pairing of files and conversation. Roo rewinds both together, so an agent never continues
from a state its files no longer match. Salon's `revise --to <step>` is the same move. Every
checkpoint, including after a failed attempt, stays reachable for diffing. That supports the
AO note's follow-up to keep a failed step's diff.

## Context condensing

`src/core/context-management/index.ts` condenses when the context reaches a percentage of the
window (global, or per API profile, 5 to 100) or comes within 10% of the window plus the
reserved output (L24, L171-192). It falls back to sliding-window truncation when condensing is
off or fails.

`src/core/condense/index.ts`:

- The summary is a separate request with a fixed system prompt ("This is a summarization-only
  request. DO NOT call any tools", L112-121) and a user-replaceable instruction
  (`src/shared/support-prompt.ts` L54 on) that asks for the user's requests, decisions, file
  names, code, errors and fixes.
- **Non-destructive.** Old messages are kept and tagged with `condenseParent`; the summary is a
  new user message with `isSummary` (L455-476). `getEffectiveApiHistory` filters by tag
  (L539 on), so a rewind past the summary restores the full history.
- After the summary it appends, outside the model's control: the slash-command directives in
  force, as an "Active Workflows" reminder (L400-406); a tree-sitter outline of the files the
  agent read (L411-432); and, on automatic condensing, the environment details (L437-442).

**Lesson:** what must survive compression is put back by code, not left to the summariser.
The old `design.md`, in its section 5, said "a compressed session is told to re-read" the plan; nothing in
`PromptBuilder` does that today, and Claude Code's `--autocompact` summary is the provider's.
Whether salon can inject text after a headless Claude Code compaction was not checked. If it
can, the step's role, write scope, inputs and the instruction to re-read the plan are the
things to re-inject.

## What salon has that Roo does not

- **A check on the effect.** Roo checks arguments before the act and has nothing after, so
  each gap above is a real way out. Salon checks git's changed paths after the act, which
  closes all of them for the tools it gives.
- **Rights an agent cannot change.** Roo's `switch_mode` and live `.roomodes` mean a mode's
  rights can change mid-task. Salon's are fixed in `workflow.json` at start.
- **Spend across a tree.** Roo's caps are per conversation and children start fresh. Salon's
  design charges children to the parent, though `spawn` is not built (nothing in `src/`
  matches "spawn" outside the page and mock scenes).
- **Verification the author did not produce.** Roo's parent reads its child's own account;
  the only check on a subtask is the human's click on `finishTask`, and that can be
  auto-approved.

## Suggested follow-ups, in order of value for cost

None of these has been written into salon's planning documents.

1. Tell the agent at the write, not after the step. First try (a), a provider-side refusal of
   `Edit`/`Write` outside the step's write scope; if Claude Code cannot hold it under salon's
   flags, do (b), ending the step at the first out-of-scope `AgentFileChanged`. The
   post-step check stays the authority. Fits `plans/checks_that_fail_unfairly_plan.md`.
2. When `spawn` is built: the result a parent receives carries the driver's facts (commit,
   changed paths, violations, check results) beside the child's text. `salon unbuilt/boards-and-spawn.md`,
   "How a spawn happens".
3. When `spawn` is built: charge a child's `UsageReported` to the parent's task as it
   arrives, and add a test that a parent cannot start children whose combined budget is more
   than its own. `plans/done/budget_plan.md` and `salon unbuilt/boards-and-spawn.md`.
4. Write into `salon unbuilt/boards-and-spawn.md`, "Spawn rights": no tool lets a step change its own role or rights (no
   `switch_mode`), and a spawned role kind holds no right its parent lacks.
5. Write into `salon unbuilt/tools-and-rights.md`: a step holding the shell right has no write scope before
   the act, only the check after; and any command list names whole command lines.
6. After a compaction, re-inject the step's role, scope and inputs, if Claude Code allows it
   headless; otherwise say in `salon unbuilt/provider-features.md` that the promise to re-read the plan is
   not kept. Check before planning.
7. State as an invariant: a running step's rights are read once, before it starts, from a
   file no agent can write. `manual/workflows.md`, beside the assembled-workflow rules.

The evidence that models use the terminal to get round edit rules is Cline's own comment in
`command-guard.ts` L4-5.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- Refusing or stopping an out-of-scope write when it is made: `plans/checks_that_fail_unfairly_plan.md`, M and open point 20.
- A spawn's budget, its result, rights a step cannot change, and rights read once: `salon unbuilt/boards-and-spawn.md`, "Proposals from what others got wrong".
