# Vibe Kanban: what salon can learn

Research date: 2026-11-29. Source: github.com/BloopAI/vibe-kanban at commit `80b5ab49`
(2026-11-28), read from a shallow clone; nothing in it was run. Paths are relative to that
repository. Claims about salon were checked against `src/` on the same date unless a line says
otherwise.

## What it is

A local web app (Rust/axum server, SQLite, React) started with `npx vibe-kanban`, with an
optional cloud layer (Postgres, ElectricSQL) for shared boards. There are two layers. *Issues* sit
on a kanban board that the human plans with. *Workspaces* are where agents run: one branch, and
one worktree per repository under the OS temp folder. A workspace holds *sessions*, which are
conversations with one agent CLI. A session holds *execution processes*: setup script, agent
turn, cleanup script, dev server. It drives ten-odd CLIs (Claude Code, Codex, Gemini, Copilot,
Amp, Cursor, OpenCode, Droid, Qwen, and ACP agents). About 2,200 files.

The README now leads with "Vibe Kanban is sunsetting" (`README.md` L19-22), and the cloud
projects are export-only (`packages/web-core/src/pages/kanban/ProjectSunsetPage.tsx`). The last
commit calls it "local-first, with cloud features self-host only". So read it as a mature design
that has stopped growing, not as one heading somewhere.

The contrast with salon: Vibe Kanban is a chat client for many agents at once. The human is the
workflow. They prompt, read the diff, comment, prompt again, then merge or open a PR. Nothing
sequences steps, checks work, or gates it except the human. Salon gives that sequencing to a
designed workflow and a driver.

## What counts as needing attention

Status is derived per workspace in SQL (`crates/db/src/models/workspace.rs` L518-536):
`is_running` if any setup, cleanup or agent process is running; `is_errored` if the latest such
process failed or was killed. The summary route adds `has_pending_approval` and
`has_unseen_turns` (`crates/server/src/routes/workspaces/workspace_summary.rs` L32-47).

"Unseen" is per agent turn. When a turn finalizes with nothing chained after it, it is marked
unseen (`crates/local-deployment/src/container.rs` L674-690). Opening the workspace marks every
turn seen (`POST /api/workspaces/{id}/seen`, `packages/web-core/src/shared/providers/WorkspaceProvider.tsx`
L170). The sidebar sorts into three groups (`packages/ui/src/components/WorkspacesSidebar.tsx`
L218-232):

- **Raised hand**: a pending approval, or an unseen turn on a workspace that is not running.
- **Running**: running and not raised. "Running workspaces should stay in the 'Running' section
  even if unseen."
- **Idle**: everything else.

The issue board is separate. An issue moves to "In progress" when its first workspace starts,
"In review" when a PR opens, and "Done" when all linked PRs merge. It finds those columns **by
name** (`crates/remote/src/db/issues.rs` L518-541, L638-680), so renaming a column quietly turns
the automation off.

**Lesson:** salon's "waiting on you" is stronger. Every workflow ends at a gate, and an escalation
waits, so finished work is never only "unseen". What salon lacks is the second signal: *what
changed since I last looked*. A task that moved from one step to the next and is still running,
or one merged while the human was away, has no mark on salon's page. A per-browser "last seen"
event count per task would give an unread dot without touching the log. This is lower value
than the lessons below, because salon's gates already carry the urgent cases. Do not take the
by-name status automation. Salon's states come from events, not from labels.

## Review: line comments compiled into the next prompt

Comments are made on diff lines in the Changes panel (`packages/web-core/src/pages/workspaces/CommentWidgetLine.tsx`,
`ReviewCommentRenderer.tsx`). They live only in React state (`shared/hooks/ReviewProvider.tsx`
L16-46). They are cleared when the workspace changes and lost on reload. When the human sends,
`generateReviewMarkdown` (L59-88) turns them into:

```
## Review Comments (3)

**src/foo.rs** (Line 42)
`let x = y.unwrap();`

> handle the None case
```

That block is appended to whatever the human typed and sent as a follow-up turn in the **same
agent session** (`features/workspace-chat/ui/SessionChatBoxContainer.tsx` L298, L555-559). If
the agent is running, the message is queued instead. Open GitHub PR comments can be shown inline
in the same diff (`shared/hooks/useGitHubComments.ts`).

Agent review is a weaker idea. "Start review" resumes the **author's own session** if there is
one (`crates/server/src/routes/sessions/review.rs` L69-71, L102-113), with the prompt "Please
review the code changes… Use `git diff <base>..HEAD`" (`crates/executors/src/executors/mod.rs`
L461-487). The author reviews itself, with its whole conversation in context.

**Lessons:**

- **Located notes on a revise.** Salon's `GateSentBack` and `Retried` carry one `Note` string
  (`Salon.Core/Events.cs` L265-282), and the page has one text box for it
  (`Salon.UI/Components/InterveneCommands.razor` L61). `ChangeView.razor` draws the diff as
  plain lines with nothing to anchor a comment to. Comments on lines that compile into the note
  (path, line, the quoted line, the comment) would give the author located findings. That is the
  same shape the AO note recommends for reviewer output. Unlike Vibe Kanban, keep them in the
  event, a list on `GateSentBack`, not in browser state, so a reload or a second tab loses
  nothing and the log records what was asked.
- **Evidence for independent review.** A product built by a funded team, with review as a
  feature, still lets the author grade its own work by default. Salon's reviewer is a fresh
  session on a different model. The old `design.md` held the AO evidence in its section 1, since cut.

## Rewind: reset the tree and the conversation together

Editing an earlier message and resending (`features/workspace-chat/model/hooks/useMessageEditRetry.ts`
L60) calls `reset_session_to_process` (`crates/services/src/services/container.rs` L637-709):

- Each execution process records `before_head_commit` and `after_head_commit` per repository
  (`start_execution` L1167+, `update_after_head_commits` in `local-deployment/src/container.rs`
  L324-341).
- The worktree is `git reset --hard` to the target's before-commit. `git clean -fd` follows only
  if the human forces it over a dirty tree (`crates/git/src/lib.rs` L892-958). Otherwise a dirty
  tree is left alone and the reset is skipped.
- Later processes are marked `dropped`, not deleted (`crates/db/src/models/execution_process.rs`
  L468-485).
- The agent is resumed with `--resume <id> --resume-session-at <message uuid>`
  (`crates/executors/src/executors/claude.rs` L361-383). The uuid is taken only from a user
  message, or from an assistant message once its `result` has arrived, so a turn cut off
  mid-tool is never a resume point (L826-851).

**Lesson:** salon's `revise --to <step>` is the same idea at step granularity: `RewindTo` moves
the task branch back (`Salon.Engine/Driver.cs` L728-733), and every step starts a fresh session
(`--no-session-persistence`, `ClaudeCommand.cs` L90). Salon needs nothing here. The one detail
worth noting is the rule for safe resume points, for whenever a Desk conversation (which does
keep its session, `ClaudeCommand.cs` L62) gains an "edit and resend".

## Worktrees: disposable because every turn is committed

The worktree is not where work is kept. The branch is:

- After a **successful** agent turn or cleanup script, everything is committed (`git add -A`),
  with the turn's summary as the message (`local-deployment/src/container.rs` L343-386,
  L569-576, L1543-1569; `crates/git/src/lib.rs` L306-324). An optional Claude **Stop hook**
  goes further and refuses to let the agent stop while the tree is dirty: "There are uncommitted
  changes. Please stage and commit them now…" plus the `git status`. `stop_hook_active` limits
  it to one refusal (`crates/executors/src/executors/claude/client.rs` L329-347;
  `services/src/services/config/mod.rs` L23).
- A sweep every 30 minutes force-removes the worktree (`git worktree remove --force`, then
  `remove_dir_all`) of any workspace with nothing running and no activity for **72 hours**, or
  **1 hour** after it is archived (`local-deployment/src/container.rs` L275-322;
  `crates/db/src/models/workspace.rs` L255-308; `crates/worktree-manager/src/worktree_manager.rs`
  L229-265). Opening the workspace again recreates the worktree from the branch
  (`ensure_container_exists`, L1242-1286). Deleting a workspace keeps the branch.
- At startup, folders in the worktree base directory that no workspace claims are removed. A
  custom base directory gets an app-owned subfolder, "so orphan cleanup never touches user's
  existing folders" (`worktree_manager.rs` L511-519).

The gap: a turn that **failed or was killed** is not committed (the commit sits inside `if
success`), and its changes stay dirty in the worktree. The 72-hour sweep force-removes that
worktree anyway, so the uncommitted work is lost. The docs say "Archiving preserves everything…
worktree files all remain intact" (`docs/workspaces/managing-workspaces.mdx`), but the code
deletes an archived workspace's worktree after an hour. The AO note's "never force-delete dirty
work" applies here too.

**Lessons:**

- **Salon's discard of a failed step's worktree** (`Driver.cs` L766, open point 16 of
  `plans/checks_that_fail_unfairly_plan.md`) has the same gap. Vibe Kanban shows the cheap half
  of the fix: commit on success. The missing half is the same in both products: keep the failed
  attempt's diff somewhere before the tree goes.
- **A Stop hook as an in-session nudge.** Salon fails an author step that changed nothing
  *after* it ends (`Driver.cs` L1014-1018). That costs a whole retry round, or an escalation. A
  Stop hook that refuses once ("you changed nothing in your write scope; change files or call
  `cannot_do`") would turn many of those into one more turn in the same session. It would need
  the step's write scope and a diff check in the hook, and salon passes no hooks to `claude`
  today (not found in `Salon.Providers.ClaudeCode`). `stop_hook_active` is the guard against a
  loop.

## Merges, rebases and conflicts

"Merge" in the app is a **squash** into the target branch (`crates/git/src/lib.rs` L575-691):

- It is refused if the target has moved ahead of the task branch ("base branch is N commits
  ahead… moved forward since the task was created", L588-596). The human must rebase first.
- If the target is checked out somewhere, the merge runs there with the CLI: `checkout`, then
  `merge --squash --no-commit`, then `commit` (`git/src/cli.rs` L645-662). It is refused if that
  checkout has staged changes. If the target is checked out nowhere, libgit2 writes the squash
  commit in memory and moves the ref, with no checkout.
- Afterwards the task branch is **reset to the squash commit**, "so follow-up work can continue
  from the merged state", and the workspace is archived unless pinned
  (`crates/server/src/routes/workspaces/git.rs` L179-266).
- Rebase refuses a dirty tree and refuses to abort a rebase already under way ("which might
  destroy user changes mid-rebase", `lib.rs` L1129-1224). On conflict it **leaves the rebase
  stopped in the worktree** and returns the conflicted files. The page then offers an agent
  prompt (`packages/web-core/src/shared/lib/conflicts.ts` L38-60): which operation, which
  branches, up to 12 files, and "ensure the rebase does not hang (set `GIT_EDITOR=true`…)". The
  human can also abort; `abort_conflicts` picks `rebase --quit` when no files conflict
  (`lib.rs` L1333-1372).
- `crates/git/tests/git_ops_safety.rs` (L234-1298) is a named suite of about 30 tests:
  "merge_conflict_does_not_move_base_ref", "merge_does_not_touch_tracked_uncommitted_changes_in_base_worktree",
  "rebase_refuses_to_abort_existing_rebase", "update_ref_does_not_destroy_feature_worktree_dirty_state",
  and others for binary, rename and delete-versus-modify conflicts.

Salon's merge (`Driver.cs` L681-723) is the more careful of the two in one respect: it asks
`merge-tree` first and never begins a merge that would conflict. It differs in two others:

**Lessons:**

- **An untested combination.** When the base has moved but the merge is clean, salon makes a
  merge commit. The task's checks ran on the task branch, not on the result. Vibe Kanban refuses
  that case and forces a rebase (without re-running anything either). Salon could at least say
  it at the gate: "main has 4 commits since this task began; checks did not run on the
  combination". The next step would be to run the `test` check on the `merge-tree` result before
  merging.
- **A held merge could go back to an agent.** Salon's "Not merged: conflicts with main in a.cs,
  b.cs" waits for a human with git skills. Vibe Kanban's way out is to leave the conflict in a
  worktree and hand an agent a fixed prompt. In salon's terms that is a new author step on the
  task branch: merge the base in, resolve the listed files, then the task's own check and review
  as usual. It would be offered beside Merge when the merge is held for conflicts.
- **A named git-safety suite** is a good pattern for salon's merge, tag and rewind code. Not
  checked whether salon's tests already cover each case, such as dirty base, staged base, or a
  rebase under way.

## Driving Claude Code

`ClaudeCode::build_command_builder` (`crates/executors/src/executors/claude.rs` L149-197):
`claude -p --verbose --output-format=stream-json --input-format=stream-json
--include-partial-messages --replay-user-messages`, plus `--model`, `--effort`, `--agent`. The
prompt is **not** passed on the command line. It is sent over stdin through the SDK control
protocol, after an `initialize` that registers hooks by callback id and a `set_permission_mode`
(L626-746; `claude/protocol.rs` L198-220).

- **Permissions through the protocol.** With approvals or plan mode on, it starts in
  `bypassPermissions` with `--permission-prompt-tool=stdio`. A `PreToolUse` hook answers `ask`
  for the tools to be approved, which makes Claude send `can_use_tool` to the app (L163-174,
  L209-259; `client.rs` L349-378). Read-only tools (Glob, Grep, Read, Task, TodoWrite) are
  waved through. With approvals off, `AskUserQuestion` is disallowed outright.
- **An approval waits 10 hours** (`crates/utils/src/approvals.rs` L6), and holds the live
  `claude` process all that time. On timeout it denies with `interrupt: true` (`client.rs`
  L135-137). Pending approvals are held in memory (`services/src/services/approvals.rs`), so a
  server restart loses them along with the process.
- **Stop is an interrupt first.** Cancelling sends a control `interrupt` and keeps reading until
  Claude's `result` (`protocol.rs` L63-69). After 5 seconds the process group is killed: SIGINT,
  SIGTERM, SIGKILL two seconds apart on Unix (`utils/src/process.rs` L5-31;
  `local-deployment/src/container.rs` L1394-1466).
- **Normalisation** turns each CLI's stream into one `NormalizedEntry` model, pushed to the page
  as JSON patches over WebSocket. The Claude normaliser is 3,300 lines. It tracks the main
  model's context-window use, excluding subagents, for a "context gauge" (`claude.rs` L729-763),
  and tells the human to start a new session when it turns red (`docs/workspaces/sessions.mdx`).

**Lessons:**

- Salon's steps are one-shot, with `--no-session-persistence`, `--strict-mcp-config`,
  `--restricted` and a fixed tool list (`ClaudeCommand.cs` L79-108). That is a much smaller
  surface than Vibe Kanban's, and needs none of the approval machinery, because salon decides
  ahead of time what a step may do. Keep it that way.
- **Interrupt before kill.** Salon's `abandon` and timeouts use `Process.Kill(entireProcessTree:
  true)` (`ClaudeCodeProvider.cs` L146, L161). Closing stdin, or a control interrupt where the
  flags allow one, before the kill would let Claude write its last `result`, with usage, so a
  stopped step's tokens are counted. Not checked whether salon counts a killed step's tokens
  today.
- **The context gauge** is cheap to copy for the Desk's conversation, which keeps its session.
  Steps are short-lived and compress themselves (`--autocompact`).

## Process supervision: the server owns the agents

Every agent is a child of the server. `start_execution_inner` gives a spawn 30 seconds
(`local-deployment/src/container.rs` L1358-1368). An exit monitor polls `try_wait` every 250 ms
(L814-849), and after exit kills whatever is left in the process group, "e.g. MCP servers"
(L803-810). Nothing watches for a hung agent: no idle timeout, no first-activity window, no
maximum duration. A stuck turn runs until the human presses stop.

Shutdown on Ctrl+C or SIGTERM kills every running process (`crates/server/src/main.rs` L145-157;
`startup.rs` L193-199). After a crash, startup marks every process still "running" in the
database as **Failed** (`services/src/services/container.rs` L277-335). It does not look for the
OS process, and there is no reattach. Whether the agents themselves die with a crashed server on
Windows depends on whether `command_group`'s job object is created kill-on-close. Not checked.

A follow-up typed while an agent runs is **queued in memory**, one per session, and a new one
replaces the old (`services/src/services/queued_message.rs` L31-45). It runs if the turn
succeeds and is **discarded** if the turn fails or is killed
(`local-deployment/src/container.rs` L628-670).

**Lessons:**

- This is the strongest evidence yet for salon's decision of 2026-11-25 that a task is its own
  process and the server only supervises (`manual/architecture.md`, "Processes"). In Vibe Kanban, restarting the
  app to update it fails every running agent. In salon it touches none. Salon also ties a
  driver's children to it with a kill-on-close job object (`Salon.Cli/ChildProcesses.cs`
  L18-38), which Vibe Kanban may not.
- **A gate should hold no process.** Vibe Kanban's approval keeps `claude` alive for up to 10
  hours and loses it on restart. A salon gate is a place the task waits, decided later by
  `salon decide`. Worth stating in `manual/server.md` as a property, so that the planned `ask` and
  `choose` widgets (`manual/page.md`) are built to end the step and resume, rather than to block a
  live agent.
- **Never drop what the human wrote.** Throwing away a queued message because the turn failed
  is the wrong default. When salon's bar takes messages for a running task, a message that
  cannot be delivered should be kept, with that said on the page.

## MCP: agents can drive the app

`vibe-kanban-mcp --mode global|orchestrator` is a stdio MCP server. It finds the app's port from
an environment variable or a port file, and calls its HTTP API
(`crates/mcp/src/bin/vibe_kanban_mcp.rs` L100-130). It learns which workspace it is in **from its
working directory**: it asks `/api/containers/attempt-context?container_ref=<cwd>`
(`task_server/mod.rs` L105-146).

- **Global mode** (`tools/mod.rs` L50-62) gives any agent that has it configured issues, tags,
  relationships, `create workspace and start its first session`, `run_session_prompt`, and
  **`update_setup_script`, `update_cleanup_script`, `update_dev_server_script`**
  (`tools/repos.rs` L130-210). Those scripts run in every later workspace of that repository.
  Nothing limits how many workspaces an agent may start.
- **Orchestrator mode** (L64-71) is scoped to the workspace found from the cwd. It can create
  sessions in that workspace and prompt them, but not in "the orchestrator session", which is
  "the first-created session… a temporary policy" (`crates/db/src/models/session.rs` L121-123;
  `tools/sessions.rs` L277-284). All those sessions share one worktree, and the docs say so: "Sessions share files but not conversation
  context" (`docs/workspaces/sessions.mdx`).
- The local API trusts any request whose Host is local (`crates/server/src/middleware/origin.rs`
  L127-160), the same single-user stance salon takes in `manual/server.md`.

**Lessons:**

- **An agent that can edit the scripts the app runs** is what salon's invariant rules out:
  agents never write `salon.json`, `workflows/` or `roles/`. Vibe Kanban shows how easily that
  door opens once "agents can manage the board" is a feature. The spawn rights proposed in
  `salon unbuilt/boards-and-spawn.md` (a grant out of a budget) are the right shape. When salon's Desk gains tools that change a
  repository's settings, they should go through a human gate, not straight in.
- **Scope by credential, not by directory.** Finding "who am I" from the cwd works only while
  the cwd is trustworthy. Not checked how salon's MCP endpoint (`Salon.Tools.Mcp`) binds a call
  to its task, beyond noting that the config is passed per step with `--strict-mcp-config`.
- **Parallel sessions in one worktree** is a known way to make agents overwrite each other.
  Salon's swarm proposal (`salon unbuilt/boards-and-spawn.md`, "Swarms", not built) gives each
  agent its own worktree. Keep that.

## Setup, cleanup and archive scripts per repository

A repository may carry `setup_script`, `cleanup_script`, `archive_script`, `dev_server_script`,
`copy_files` and `parallel_setup_script` (`crates/db/src/models/repo.rs` L37-53):

- **Setup** runs before the first agent turn, chained to it by `next_action`, or alongside it
  when every repository's setup is marked parallel (`services/src/services/container.rs`
  L1081-1165). A failed sequential setup stops the agent from starting at all (`should_finalize`
  L208-238).
- **Cleanup** runs after an agent turn, but only if the turn changed something
  (`local-deployment/src/container.rs` L578-604). Its changes are committed as "Cleanup script
  changes" (L379-381). In practice it is a formatter or linter pass.
- **Archive** runs when a workspace is archived (L486-565).
- **`copy_files`** copies named gitignored files (an `.env`, say) from the main checkout into each
  new worktree (L947-991).

**Lesson:** salon has `checks` (`docs/salon/salon.json`) and nothing that prepares a fresh
worktree. That works for salon itself, because `dotnet build` restores. A repository whose build
needs an untracked `.env`, or an `npm ci`, gets a step worktree that cannot build, and the step
fails the check for a reason the agent cannot fix. A `prepare` command in `salon.json`, run by
the driver in each new worktree before the agent and counted as a check failure rather than a
step failure, would cover it. `copy_files` is the cheaper half. A cleanup-style formatter is
better as a check that fixes, so do not take it as such.

## What salon has that Vibe Kanban does not

- **A workflow.** Vibe Kanban has no sequencing, no loop limits, no checks run by the app, and
  no gate other than the human choosing to press Merge. "Start review" is the author grading
  itself.
- **Tasks that outlive the server.** See the supervision section.
- **Spend limits.** Vibe Kanban shows a context gauge and nothing about cost or budget.
- **Merges that are never begun when they would conflict,** and a branch that is never rewritten
  under the human. Vibe Kanban's merge resets the task branch to the squash commit.
- **Agents that cannot change the app's own configuration.**

## A warning from its shape

Vibe Kanban supports ten CLIs through one `NormalizedEntry` model. The Claude normaliser alone is
3,300 lines, and Codex's is 3,000 (`crates/executors/src/executors/codex/normalize_logs.rs`). It
also keeps a Claude-protocol client, an ACP harness, an OpenCode SDK client and a Codex JSON-RPC
client. Most of that exists to show other people's chat transcripts faithfully. Salon's adapter
contract asks a provider for far less, because salon reads steps' results and events, not their
prose. That is a reason to keep `Salon.Providers.Abstractions` narrow when a second provider
arrives.

## Suggested follow-ups, in order of value for cost

None of these has been written into salon's planning documents. Each would be a proposal open
to the human.

1. Line comments on the Change panel, compiled into the revise or retry note and kept as a list
   on `GateSentBack`/`Retried`. Pairs with the AO note's "give the author only the located
   findings". `manual/page.md` and `salon unbuilt/review-feedback.md`.
2. A Stop hook on author steps that refuses once when nothing in the write scope changed,
   pointing the agent to `cannot_do`. Saves a retry round where the after-the-fact failure
   spends one. `plans/done/cannot_do_plan.md`.
3. Say at the gate when the base branch has moved since the task began, and that checks did not
   run on the combination. Later, run `test` on the `merge-tree` result before merging.
   `plans/done/where_work_is_plan.md`.
4. A `prepare` command, and optionally a copy list, in `salon.json`, run by the driver in each
   new step worktree before the agent. Needed by the first repository that is not salon.
5. When a merge is held for conflicts, offer "resolve with an agent": a new author step on the
   task branch, given the conflicted files, then the task's check and review. Same plan as 3.
6. Write down that a gate holds no process, so that `ask` and `choose` end the step and resume.
   `manual/page.md` (chat widgets) and `manual/server.md`.
7. Interrupt or close stdin before killing a step, so its final usage is counted. Check first
   whether a killed step's tokens are lost today. `plans/done/budget_plan.md`.
8. Cite Vibe Kanban's self-review and server-owned agents beside the AO evidence once in the old `design.md`
   sections 1 and 11.
9. An unread mark per task in the page's interaction layer, browser-local, for movement since
   last looked. Low priority, since gates carry what is urgent.

The failed-step diff (AO follow-up 2) gains a second example here: Vibe Kanban force-removes a
worktree after 72 hours, failed turn's changes included.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- Located comments in a send-back: `salon unbuilt/review-feedback.md`.
- A Stop hook that asks once: `plans/checks_that_fail_unfairly_plan.md`, N and open point 21.
- A moved base: the same plan, open point 8.
- A `prepare` command for new worktrees: the same plan, O and open point 22.
- A gate holds no process, and a Desk tool that changes settings goes through a gate: `plans/desk_and_dogfooding_plan.md`, Open points, "Small things found in other projects' code".
