# Claude Code orchestration ecosystem: setups, mechanisms, and reported lessons

Research date: 2026-11-24. Official-doc claims are from code.claude.com pages as fetched on that date (pages are undated; version numbers quoted are the docs' own). Two caveats on evidence quality:

- The sub-agents and hooks doc pages were too long to read fully (sub-agents: first 100k of 115k characters; hooks: first 100k of 294k). Details from the unread tails are listed under Gaps.
- `claudeissues.com` (a GitHub-issue mirror) could not be fetched. Items marked "(search snippet only)" come from search-result summaries and were not verified against the issue text.

## 1. Notable Claude Code orchestration projects and methods: roles, handoffs, state, and what worked or failed

### Takeaway
The ecosystem splits into persona/SDLC pipelines (BMAD, spec-kit, superpowers), parallel-session managers (claude-squad, Conductor, Gas Town), and vendor primitives (subagents, agent teams, dynamic workflows). The recurring criticisms are review and spec overhead on small tasks, cost, and weak coordination; the features that critics and authors both credit are fresh-context workers, external state in files or git, and mandatory cold-start reviews.

### Cited Findings

**Vendor primitives (Anthropic)**
- Anthropic's docs frame four options by "who holds the plan": subagents (Claude decides turn by turn; results live in Claude's context), skills, agent teams (lead agent decides; shared task list), and workflows (the script decides; results live in script variables; "dozens to hundreds of agents per run"). — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Dynamic workflows: a JavaScript script Claude writes and a runtime executes in the background, using `agent()`, `pipeline()`, `parallel()`, `phase()`, `log()` and an `args` global. Saved scripts live in `.claude/workflows/` or `~/.claude/workflows/` and run as `/<name>`. Available on all paid plans (on Pro, enabled from `/config`), and in `claude -p` and the Agent SDK. — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Dynamic workflows were released on 2026-05-28, according to a practitioner write-up dated 2026-05-29, which summarises the change as "the orchestrator is a piece of code" and "Claude is no longer the orchestrator". — [yage.ai](https://yage.ai/share/claude-code-workflow-determinism-en-20260528.html)
- Agent teams are "experimental and disabled by default" (`CLAUDE_CODE_EXPERIMENTAL_AGENT_TEAMS=1`). Structure: a lead, teammates that are separate Claude Code instances, a shared task list with file-locked claiming, and a JSON mailbox per agent under `~/.claude/teams/{team-name}/inboxes/`. — [Agent teams docs](https://code.claude.com/docs/en/agent-teams)
- Agent-team limitations listed by the docs: no session resumption for in-process teammates, task status can lag ("teammates sometimes fail to mark tasks as completed"), slow shutdown, one team per session, no nested teams, fixed lead, no per-teammate permission mode at spawn. — [Agent teams docs](https://code.claude.com/docs/en/agent-teams)
- The docs say agent teams suit parallel exploration and that "for sequential tasks, same-file edits, or work with many dependencies, a single session or subagents are more effective." — [Agent teams docs](https://code.claude.com/docs/en/agent-teams)
- The docs acknowledge two lead-agent failure modes: "Sometimes the lead starts implementing tasks itself instead of waiting for teammates", and "The lead can stop early too, deciding the team is finished before all tasks are actually complete." — [Agent teams docs](https://code.claude.com/docs/en/agent-teams)
- Agent SDK / headless: `claude -p` is described as "using the Agent SDK via the CLI"; Python and TypeScript packages add tool-approval callbacks and message objects. — [Headless docs](https://code.claude.com/docs/en/headless)

**obra/superpowers (subagent-driven-development skill)**
- Structure: an implementer subagent, then a spec-compliance reviewer, then a code-quality reviewer, dispatched serially. Each agent starts cold and re-reads the plan and files; fixes go back to the implementer and are re-reviewed. — [superpowers issue #1120](https://github.com/obra/superpowers/issues/1120)
- Complaint (opened 2026-04-10, still open at last activity 2026-10-22): a fully specified 5-line file took about 6-7 agent invocations, roughly 10-15x the cost of writing it directly; a plan of 5 such tasks grew to 30+ invocations. — [superpowers issue #1120](https://github.com/obra/superpowers/issues/1120)
- A second user (2026-04-21) reported a 3,210-turn session migrating 9 endpoints: reviews on the first wave caught real defects, while later mechanical waves ran about 3x the actual edit time. — [superpowers issue #1120](https://github.com/obra/superpowers/issues/1120)
- Maintainer response (2026-04-18): cold starts are "very much intentional" and produce better outcomes than reusing reviewers. When he tried effort-level calibration, the model used it as permission to skip steps that needed to be mandatory. He rejects parallel spec and quality review because quality review of off-spec code is worthless, and after about half a week of effort had not found a calibrated review that does not cause agents to shirk. — [superpowers issue #1120](https://github.com/obra/superpowers/issues/1120)

**BMAD-METHOD and GitHub spec-kit (persona / spec-first pipelines)**
- BMAD and spec-kit are characterised as simulating org charts: personas (Analyst, PM, Architect, Developer), sequential handoffs and phase gates. The critic's judgement (2026-01-17): the 19-agent approach "optimizes for explainability, not effectiveness", and "The scaffolding that mimics org charts is solving the wrong problem." — [paddo.dev](https://paddo.dev/blog/gastown-two-kinds-of-multi-agent)
- BMAD's main handoff artifact is the story file. Users report the Architect agent making assumptions that do not match the PM agent's spec, and a GitHub issue (#446) reports no central coordination point between agents. (search snippet only) — [BMAD issue #446](https://github.com/bmad-code-org/BMAD-METHOD/issues/446)
- spec-kit: a Scott Logic review (2025-11-26) timed `/speckit.implement` at 13m15 for 14 files and about 700 lines, and called much of the spec content duplicative. A GitHub issue is titled "SpecKit creates the illusion of work, generating a bunch of text". (search snippet only) — [Scott Logic](https://blog.scottlogic.com/2025/11/26/putting-spec-kit-through-its-paces-radical-idea-or-reinvented-waterfall.html); [spec-kit issue #75](https://github.com/github/spec-kit/issues/75)

**Gas Town (Steve Yegge, January 2026)**
- *Corrected 2026-11-29 from the code, in `gastown_and_beads.md`:* handoffs are not "through git". Beads moved from git-backed storage to Dolt on 2026-02-16. Work is pushed onto agents with `gt sling`, not claimed. The merge gate is an agent working from a prompt.
- Operational roles rather than SDLC personas: Mayor (coordinates and distributes work), Polecats (parallel workers), Witness and Deacon (health monitoring), Refinery (merges). Each worker gets a git worktree and a task from Beads, an external task tracker that serves as memory outside the context window. Handoffs go through git rather than LLM-judged phase gates. — [paddo.dev](https://paddo.dev/blog/gastown-two-kinds-of-multi-agent)
- Reported failures and costs: about $100/hour token burn at peak (DoltHub), auto-merging failing tests into main, an agent deleting code, five force pushes to main to recover state, and a report that it "requires constant steering". Yegge said he was on his third $200/month plan after maxing the weekly limits on two. — [paddo.dev](https://paddo.dev/blog/gastown-two-kinds-of-multi-agent)
- The same author's advice: "Start vanilla" and "Add complexity when you hit real limits, not theoretical ones." — [paddo.dev](https://paddo.dev/blog/gastown-two-kinds-of-multi-agent)

**claude-flow / ruflo**
- Described in guides as deploying 54+ specialised agents in swarms. A third-party audit claims about 290 of 300+ MCP tools are stubs (for example `agent_spawn` writing `{status: "idle"}` to a Map). This is a single unverified third-party claim to which the project has responded. (search snippet only) — [audit gist](https://gist.github.com/roman-rr/ed603b676af019b8740423d2bb8e4bf6); [awesome-claude-code issue #1338](https://github.com/hesreallyhim/awesome-claude-code/issues/1338)

**claude-squad and Conductor (parallel-session managers)**
- claude-squad gives each agent a git worktree and a tmux session, with no agent-to-agent communication and manual merging. Windows requires WSL because of the tmux dependency. (search snippet only) — [claude-squad README](https://raw.githubusercontent.com/smtg-ai/claude-squad/main/README.md); [third-party analysis](https://regis-rcr.github.io/claude-framework-research/frameworks/claude-squad.html)
- Conductor is a Mac app that runs Claude Code, Codex and others in parallel with a branch-per-task workspace and diff review. (search snippet only) — [conductor.build](https://www.conductor.build/workflows/run-parallel-claude-codes)

**"Ralph Wiggum" loops**
- The original technique is a bash `while` loop that starts a new process, and so a fresh context window, each iteration. The official plugin instead keeps one session alive with a Stop hook, which purists including Geoffrey Huntley say misses the point; a concern is automatic compaction in long sessions. One estimate puts a bash loop at roughly $10/hour in API credits. (search snippet only) — [Steve Kinney](https://stevekinney.com/writing/the-ralph-loop); [VentureBeat](https://venturebeat.com/ai/how-ralph-wiggum-went-from-the-simpsons-to-the-biggest-name-in-ai-right-now/)

### Inferences
- The planned design (strict Implementer, Tester, blind Reviewer; file handoffs; ledger) is closest to superpowers' subagent-driven-development plus Gas Town-style external state. The best-documented risk for that shape is review-loop overhead on trivial slices. The superpowers maintainer's experience suggests that letting the LLM decide when to skip review leads to skipped reviews that mattered, so a complexity gate is safer in deterministic code or in the plan than in the orchestrator's judgement.
- Blind, cold-start reviewers are supported by the superpowers maintainer's experience, at a cost of re-reading on every dispatch.
- Persona-heavy pipelines draw the strongest criticism; a small number of operational roles with file and git state draws the least.

### Gaps
- agent-OS: no source found.
- claude-squad, Conductor, BMAD, spec-kit, ruflo and Ralph details above are from search summaries, not from reading the primary pages.
- No source enumerating Huntley's own list of Ralph-loop failures was found.
- No measured, controlled comparison of these frameworks on outcomes was found; all evidence is anecdotal.
- Codex CLI, Gemini CLI and OpenCode orchestration equivalents were not researched.

## 2. Documented behaviours and limits of Claude Code subagents

### Takeaway
Current docs give subagents an isolated context, their own system prompt, the full CLAUDE.md hierarchy and a summary-only return. Several defaults differ from what older write-ups assume: subagents can nest up to three layers, they start in the background by default, and fork mode is on in interactive sessions. Each of these needs explicit configuration for a strict sequential pipeline.

### Cited Findings

**Context and inheritance**
- A non-fork subagent starts "with a fresh, isolated context window. It doesn't see your conversation history, the skills you've already invoked, or the files Claude has already read." Its system prompt is "the agent's own prompt plus environment details that Claude Code appends, not the Claude Code system prompt." — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- It does load the full CLAUDE.md hierarchy (user, project rules, `CLAUDE.local.md`, managed policy, AGENTS.md) and a git status snapshot. `omitClaudeMd: true` (v2.1.271+) skips user/project/local CLAUDE.md but is ignored when the agent runs via `--agent`. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Not inherited: the main conversation's auto memory (use the `memory` field: `user`, `project` or `local`), output style, and the parent's context-window size. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Skills active in the parent are not inherited; only skills listed in the `skills` field are preloaded (up to 32). A Thoughtworks practitioner hit this in practice: "A subagent doesn't inherit skills active in the parent session unless the orchestrator passes them along explicitly." — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents); [martinfowler.com, 2026-07-16](https://martinfowler.com/articles/orchestrator-tax.html)
- Each subagent's requests "count toward the same usage limits". — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)

**Nesting and concurrency**
- "A subagent can spawn subagents of its own, up to three layers below the main conversation." `CLAUDE_CODE_MAX_SUBAGENT_SPAWN_DEPTH=1` turns nesting off; omitting `Agent` from `tools` or adding it to `disallowedTools` blocks spawning for one agent. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- At 20 running subagents a further spawn fails with `Concurrent subagent limit reached` (`CLAUDE_CODE_MAX_CONCURRENT_SUBAGENTS`). — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)

**Tool restriction**
- `tools` is an allowlist (inherits all if omitted); `disallowedTools` is applied first. A specifier such as `Bash(git push *)` in `disallowedTools` "still removes the whole tool", so frontmatter cannot express per-command Bash restrictions. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- "Claude Code ignores a field it doesn't recognize without reporting an error", and a file with unparseable YAML or a missing `description` is skipped. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- A January 2026 issue report (Claude Code 2.1.x, macOS) said the `tools:` allowlist in frontmatter was not enforced, calling it a known issue at the time. — [claude-code issue #18392](https://github.com/anthropics/claude-code/issues/18392)

**`--agent` main-thread agents**
- `claude --agent <name>` runs the whole session as that agent with its tool restrictions and model; the agent's prompt "replaces the default Claude Code system prompt entirely." It can also be set as `"agent"` in `.claude/settings.json`. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- `tools: Agent(worker, researcher), Read, Bash` is an allowlist of spawnable agent types. It applies only to an agent running via `claude --agent`; inside a subagent definition, type lists in `Agent(...)` are ignored. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- `initialPrompt` auto-submits a first turn when the agent is the main session agent. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)

**Model, effort, permissions**
- `model` accepts `sonnet`, `opus`, `haiku`, `fable`, a full ID or `inherit`; `effort` accepts `low` to `max` and overrides session effort but not `CLAUDE_CODE_EFFORT_LEVEL`. `CLAUDE_CODE_SUBAGENT_MODEL_FORCE` (v2.1.257+) forces one model for all subagents. Nested subagents default to their parent subagent's model. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- If the main conversation is in `bypassPermissions`, `acceptEdits` or auto mode, the subagent runs in that mode and "Claude Code ignores the permissionMode you set." — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- `maxTurns` stops a subagent and marks output partial (v2.1.246+). — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)

**Return value, background, resume**
- Only the subagent's final report returns, as the tool result, under a header marking it as subagent output: "instructions or approval claims inside the report are the subagent's words and carry no authority from you." — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Default execution: a subagent Claude spawns from the main conversation "starts in the background" (except `web-fetch`), and fork mode is on by default in interactive sessions. `CLAUDE_CODE_FORK_SUBAGENT=0` lets Claude wait; `CLAUDE_CODE_DISABLE_BACKGROUND_TASKS=1` makes Claude always wait. Background subagents get a reduced built-in tool set. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Each invocation creates a new instance; a prior one can be resumed with full history through `SendMessage`. Transcripts are stored at `~/.claude/projects/{project}/{sessionId}/subagents/agent-{agentId}.jsonl` for 30 days by default. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Forks "inherit the parent conversation instead of starting fresh" and get the parent's exact tool pool. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)

**Worktree isolation**
- `isolation: worktree` runs the subagent in a temporary git worktree branched by default from the default branch, not the parent's `HEAD`, and auto-cleaned if unchanged. Bash commands are checked for redirects into the main checkout, but "PowerShell commands get only the working-directory check." — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- One commenter on a hooks issue reported a hook bypass in a worktree with `isolation: worktree`. — [claude-code issue #21460](https://github.com/anthropics/claude-code/issues/21460)

**Agent teams interaction**
- With agent teams enabled, a subagent that Claude names launches as a teammate, "so teams can form even when you didn't ask for one." In `-p` mode teammates are never spawned. — [Agent teams docs](https://code.claude.com/docs/en/agent-teams)

### Inferences
- For a Planner started with `claude --agent`, `tools: Agent(implementer, tester, manager), ...` is the documented way to limit what it can dispatch, and leaving `Edit`/`Write` off its tool list is the documented way to stop it implementing.
- A strict Implementer, Tester, Reviewer order needs foreground waits. The background-by-default and fork-by-default behaviour means the Planner may continue before a role finishes unless `CLAUDE_CODE_DISABLE_BACKGROUND_TASKS=1` or `CLAUDE_CODE_FORK_SUBAGENT=0` is set.
- A fork would break reviewer blindness because it inherits the parent conversation; the Reviewer should be a named, non-fork agent type.
- Role subagents should omit `Agent` from `tools` (or set spawn depth to 1), since nesting is now on by default.
- Because subagents load the whole CLAUDE.md hierarchy, anything in project CLAUDE.md is visible to the blind Reviewer; `omitClaudeMd` is the lever if that matters.
- Agent teams should stay disabled for this design: it is sequential work, and enabling teams changes how named subagents launch.
- Running the Planner in `acceptEdits`, auto or bypass mode overrides per-role `permissionMode`, so role limits should rest on `tools` and hooks, not on permission modes.
- On Windows, worktree isolation is weaker for PowerShell commands than for Bash commands.

### Gaps
- The last 15k characters of the sub-agents page (auto-compaction details and later sections) were not read.
- Whether the January 2026 report that the `tools:` allowlist was not enforced still holds on current versions was not verified.
- Older write-ups assume subagents cannot spawn subagents; the version in which nesting became the default was not established.

## 3. Reliability of hooks as enforcement

### Takeaway
Hooks do block when they run and exit 2, and current docs and a maintainer both state that settings-file hooks fire for subagent tool calls. The weak points are fail-open defaults, the trust requirement for project agent-frontmatter hooks, path-based matchers that Bash and PowerShell bypass, and Windows shell handling.

### Cited Findings

**Blocking semantics**
- PreToolUse exit 2 "Blocks the tool call", with stderr shown to Claude; it stays blocked even if stdout JSON says `allow`. Exit 0 with JSON `permissionDecision` supports `allow`, `deny`, `ask`, `defer`. Exit 1 is a non-blocking error and the call proceeds. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- Fail-open defaults: a timed-out command hook on PreToolUse "doesn't block the tool call" unless `onFailure: "block"` is set (v2.1.295+), and with `onFailure` unset a missing script lets the call proceed. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- PostToolUse cannot block (the tool already ran). SubagentStart cannot block. Stop and SubagentStop can block with exit 2, and both provide `last_assistant_message`. — [Hooks docs](https://code.claude.com/docs/en/hooks)

**Matchers**
- A matcher made only of letters, digits, `_`, `-`, spaces, `,` and `|` is an exact name or list (`Edit|Write`). Anything else is an unanchored JavaScript regex, so `Edit.*` also matches `NotebookEdit`. A matcher on an event without matcher support is silently ignored. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- The `if` field (permission-rule syntax, one rule only) is "best-effort, use the permission system... to enforce a hard allow or deny"; if Claude Code cannot split a Bash command, the hook runs regardless. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- A `Bash` matcher also runs on Monitor commands from v2.1.314. — [Hooks docs](https://code.claude.com/docs/en/hooks)

**Subagents**
- Docs: "When a subagent calls a tool, tool events such as `PreToolUse` and `PostToolUse` fire the same configured hooks as in the main conversation", with `agent_id` and `agent_type` in the input. `agent_type` is also present for a session started with `--agent`. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- Issue #21460 (opened 2026-01-28, macOS) reported a subagent writing to a path the main agent was blocked from. A maintainer closed it as completed on 2026-05-29 after testing v2.1.22 and current main, stating a `settings.json` PreToolUse hook that exits 2 does fire and block for Task-spawned subagents, and noting `agent_id`/`agent_type` in payloads from v2.1.69. — [claude-code issue #21460](https://github.com/anthropics/claude-code/issues/21460)
- Unresolved in the same thread: a February 2026 report that plugin-level PreToolUse hooks did not fire for subagent calls, which the maintainer's test did not cover. — [claude-code issue #21460](https://github.com/anthropics/claude-code/issues/21460)
- Multiple other reports between roughly March and June 2026 claim hooks not firing for subagent Bash calls, for teammates, and for subagents under `bypassPermissions`; their current status is unknown. (search snippet only) — [issue mirror #43772](https://claudeissues.com/issue/43772-subagents-with-bypasspermissions-ignore-pretooluse-hooks-unauthorized-commands-w); [issue mirror #42385](https://claudeissues.com/issue/42385-pretooluse-hooks-in-settings-json-dont-fire-for-teammates-spawned-via-agent-tool)

**Frontmatter hooks and trust**
- Agent-frontmatter hooks fire both when the agent is spawned as a subagent and when it runs as the main session via `--agent`; a `Stop` hook there becomes `SubagentStop`. They are ignored for plugin subagents. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Project-level agent-frontmatter hooks require the workspace trust dialog to be accepted for the folder containing the agent file; until then "Claude Code skips its frontmatter hooks and logs an error", and "a `-p` session doesn't count as trusted". User-level agents and `--agents` definitions run without this step. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- By contrast, hooks in a project's `.claude/settings.json` do run under `-p` even in a folder never trusted. Under `--bare`, no hooks run at all. — [Headless docs](https://code.claude.com/docs/en/headless)
- Issue #18392 (2026-01-15, macOS, 2.1.x) reported agent-frontmatter hooks not executing for subagents. It was auto-closed as a duplicate of a differently scoped issue with no maintainer comment, so closure does not confirm a fix. — [claude-code issue #18392](https://github.com/anthropics/claude-code/issues/18392)

**Bypass routes**
- A practitioner article characterises hook enforcement as a "denylist operating at the tool-call level": tools without a matcher (its example is `Read`) are unguarded, an agent can reach a blocked outcome through "a sequence of individually benign-looking tool calls", and an agent with write access to `.claude/settings.json` could change its own hooks. Suggested mitigations include file-ownership hooks on Write and Edit, treating `.claude/` like CI config, and OS-level isolation. — [DEV Community](https://dev.to/sahil_kat/why-claude-code-pretooluse-hooks-can-still-be-bypassed-3e8i)
- A commenter on #21460 recommends enforcing at the Bash tool level as well, because all agents ultimately run through the same shell. — [claude-code issue #21460](https://github.com/anthropics/claude-code/issues/21460)

**Windows, PowerShell, Git Bash**
- Hook `shell` defaults to `"bash"`, or to `"powershell"` on Windows when Git Bash is not installed; `"shell": "powershell"` forces PowerShell and is ignored when `args` (exec form) is set. Exec form on Windows needs a real `.exe`; `.cmd`/`.bat` shims need shell form or `node` plus a script path. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- Without Git Bash, a failing PreToolUse command hook blocks the call because "only exit code 0 or 2 counts". In PowerShell a command consisting only of a quoted path prints instead of running, so it needs a leading `&`. — [Hooks docs](https://code.claude.com/docs/en/hooks)
- The sub-agents page recommends that on Windows hook scripts be PowerShell with `shell: powershell` on the hook entry. — [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- Reported Windows bugs: `${CLAUDE_PLUGIN_ROOT}` expanding to a backslash path that Git Bash misreads (Claude Code 2.1.23); "Git Bash was not found" when Git is installed under the session cwd (2.1.224, marked fixed; workaround `CLAUDE_CODE_GIT_BASH_PATH`); a regression in 2.1.47 breaking some Windows hooks; the Microsoft Store `python3` stub making Python hooks silently do nothing under Git Bash. (search snippet only) — [claude-code issue #21878](https://github.com/anthropics/claude-code/issues/21878); [issue mirror #84822](https://claudeissues.com/issue/84822-windows-hooks-with-shell-bash-fail-with-git-bash-was-not-found-when-git-is-insta); [Hashnode](https://hashnode.com/posts/how-to-detect-the-microsoft-store-python3-stub-before-your-claude-code-hooks-fail-silently/6a01bc285412d5c7b2a7c082)

### Inferences
- Write-scope enforcement is most robust in `.claude/settings.json` (not agent frontmatter), with one script that branches on `agent_type`. That placement avoids the frontmatter trust requirement, works under `-p`, and is the configuration a maintainer explicitly confirmed for subagents.
- Every enforcement hook should set `onFailure: "block"`; otherwise a missing interpreter, bad path or timeout silently allows the write.
- An `Edit|Write` matcher does not constrain file writes made through Bash or PowerShell (redirects, `Set-Content`, `git checkout`, interpreters). No source found claims command-string parsing closes this reliably, and the docs call their own Bash `if` filter best-effort. Options are removing shell tools from roles that do not need them, a command allowlist for roles that do (for example the Tester), and a post-hoc `git diff --name-only` check against the role's allowed paths before each slice commit.
- `.claude/` and the hook scripts need to be outside every role's write scope.
- On this Windows machine, the lowest-risk hook form is exec-form `node` (or another real `.exe`) with `args`, or `shell: powershell` with `-NoProfile`; bash-script hooks depend on Git Bash discovery and path translation, both of which have bug reports.
- Plugin-packaged hooks have an unresolved subagent report, so project settings are the safer home.

### Gaps
- Two-thirds of the hooks reference page was not read, including the full PreToolUse `hookSpecificOutput` schema and the per-event sections for SubagentStart, SubagentStop and Stop.
- Whether matchers are case-sensitive was not stated in the portion read.
- No source specifically documenting Bash-based writes bypassing an `Edit|Write` matcher was retrieved; the point above is inferred from the matcher being per-tool.
- Current status of the mid-2026 "hooks not firing in subagents" reports, and of the Windows hook bugs, is unverified. A local smoke test on the installed version is the only reliable check.
- No report on PowerShell-tool-specific hook matching (a `PowerShell` matcher) was found.

## 4. LLM as orchestrator versus a deterministic script or state machine

### Takeaway
Practitioners and Anthropic's own product direction converge on putting sequencing in code and keeping LLMs for judgement. The reported LLM-orchestrator failures are skipped or reinterpreted steps, doing the work itself, and context bloat from pulling subagent detail back. Nobody found has published a measured comparison.

### Cited Findings
- Anthropic's docs: with subagents, skills and agent teams "Claude is the orchestrator: it decides turn by turn what to spawn or assign next, and every result goes into a context window. A workflow script holds the loop, the branching, and the intermediate results itself, so Claude's context holds only the final answer." — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Workflow runtime constraints relevant to a gated pipeline: "No mid-run user input" ("For sign-off between stages, run each stage as its own workflow"); the script has no direct filesystem or shell access and cannot `import()`; `Date.now()`, `Math.random()` and no-argument `new Date()` throw so a relaunch replays the same calls; default 16 concurrent agents, 1,000 agents per run. — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Workflow resume: completed agents return saved results on relaunch, but a failed agent reruns along with every agent started after it; a stalled agent restarts from the same prompt without its transcript while "Files the stalled attempt already changed stay changed". Resume works within the same session; a fresh session starts over. — [Workflows docs](https://code.claude.com/docs/en/workflows)
- `agent()` accepts a JSON `schema`, so a stage returns validated structured output (retried up to five times). — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Headless building blocks for an external script: `claude -p` returns exit code 0 on success and non-zero on failure; `--output-format json` includes `result`, `session_id` and `total_cost_usd`; `--json-schema` yields `structured_output` (absent if the run ends without valid output); `--resume <session_id>` continues a specific session; `--max-budget-usd` caps spend; `--permission-prompts none` (v2.1.259+) denies anything that would prompt. From v2.1.302, `-p` runs start in Manual mode unless a mode is set. — [Headless docs](https://code.claude.com/docs/en/headless)
- Headless caveats: `--bare` skips hooks, skills, subagent discovery, MCP and CLAUDE.md, does not use subscription login (needs `ANTHROPIC_API_KEY`), and "will become the default for `-p` in a future release". A `-p` run can exit 0 before a subagent's long command that moved to the background has finished. — [Headless docs](https://code.claude.com/docs/en/headless)
- Will Larson (2025-12-31): an LLM-driven workflow "sometimes decided to add `:merged:` to pull requests that weren't merged". His team added a script coordinator in which the LLM is called only when the script asks, and treats code-driven workflows as a "progressive enhancement" applied when the LLM version proves unreliable or slow. — [lethain.com](https://lethain.com/agents-coordinators/)
- Another write-up reports that before moving mechanical steps to Python "The agent would skip steps, hallucinate API parameters, or lose track of which phase it was in", and cautions that an orchestrator script adds "more code to maintain, more failure modes". (search snippet only; source page not identified among the results) — [search result: Tag1](https://www.tag1.com/blog/how-to-deal-with-ai-agents/)
- A GitHub issue describes an orchestrator whose prompt said "You are the ORCHESTRATOR. You delegate, you never implement" starting the explore phase itself instead of spawning the reviewer agent; another says Claude Code defaults to direct Edit/Write even when repeatedly told to delegate. An April 2026 issue reports the opposite regression, never delegating to custom subagents. (search snippet only) — [issue mirror #56192](https://claudeissues.com/issue/56192-cc-as-orchestrator-is-structurally-unreliable-harness-instructions-are-reset-eve); [issue mirror #47598](https://claudeissues.com/issue/47598-model-claude-code-stopped-delegating-to-custom-subagents-and-loading-skills-regr)
- Orchestrator context growth (Thoughtworks, 2026-07-16): a status check on running agents pulled a raw transcript, "tens of thousands of tokens of JSONL", into the main thread, and "every turn after that carried it forward". The author's rules: two to four agents per wave, no status polling, no repository-wide git operations inside concurrent agents (one agent ran `git stash`/`git stash pop` while siblings were writing). — [martinfowler.com](https://martinfowler.com/articles/orchestrator-tax.html)
- A practitioner's fully delegating five-phase pipeline (Plan, Approve, Execute, Review, Report) with reviewers re-run "until clean" had "no backpressure anywhere in that loop", because the model cannot see cumulative spend. Fixes were a 2-round review cap, flat orchestration, at most 5 agents in flight, and a PreToolUse hook on the dispatch tool that rewrites models and denies after 25 dispatches. — [DEV Community postmortem](https://dev.to/akashy/my-agent-orchestrator-burned-1-2m-opus-tokens-per-task-heres-the-postmortem-2k7g)
- Anthropic's research-system post (2025-06-13): subagents should "store their work in external systems, then pass lightweight references back to the coordinator"; each delegation needs "an objective, an output format, guidance on the tools and sources to use, and clear task boundaries"; and coding is a weaker fit for multi-agent because it has "fewer truly parallelizable tasks than research". — [Anthropic engineering](https://www.anthropic.com/engineering/multi-agent-research-system)
- Caveat from one analysis: a script fixes control flow but not the quality of the judgements made inside each agent. (search snippet only) — [yage.ai](https://yage.ai/share/claude-code-workflow-determinism-en-20260528.html)

### Inferences
- The pipeline in question (fixed role order, per-slice commit, file handoffs) is mostly mechanical sequencing, which is the part every source says to move into code. The parts that need judgement are planning with the user and deciding what to do after a failed test or review.
- A hybrid matches the evidence: an LLM Planner for the conversation and plan.md, then a deterministic driver for the slice loop. Three driver options exist, each with a constraint:
  - A saved dynamic workflow: native resume and structured stage outputs, but no mid-run user input, no filesystem access from the script (the ledger and commits must be done by agents), and resume only within the session.
  - An external PowerShell or Node script calling `claude -p --agent <role>` per stage: full control over order, git commits, retry caps and budget. Project agent-frontmatter hooks will not run under `-p`, so enforcement must sit in settings files, and `--bare` must be avoided because it disables hooks.
  - The LLM Planner dispatching subagents: simplest, but exposed to the skipped-step and do-it-myself failures. These can be narrowed by removing Edit/Write from the Planner, restricting `Agent(...)` types, and using Stop/SubagentStop hooks that check the run folder for the expected handoff files before allowing a stop.
- Whichever driver is used, review loops need a hard round cap enforced outside the model.
- Handoff files plus a "return only a path and a verdict" contract address the context-growth failure directly; the Planner should not read subagent transcripts.

### Gaps
- No controlled measurement of skipped-step rates for LLM versus scripted orchestration was found.
- Whether a workflow `agent()` call can target a named custom subagent type, and its full option list, was not confirmed from the docs page read (the `/workflow-authoring` skill reference was not consulted).
- The source of the "skip steps, hallucinate API parameters" quote was not confirmed by fetching the page.
- Subscription billing and limits for `claude -p` without `--bare` were not confirmed beyond the statement that bare mode does not use the subscription login.

## 5. Token cost, latency, rate limits, and model-per-role choices

### Takeaway
Multi-agent pipelines cost several times a single session, with most of the avoidable cost coming from cold prompt caches, inherited top-tier models and unbounded review loops. The common settled pattern is a strong model for planning and review and a mid-tier model for implementation, with the model set explicitly on every role.

### Cited Findings
- Anthropic (2025-06-13): "agents typically use about 4× more tokens than chat interactions" and "multi-agent systems use about 15× more tokens than chats"; multi-agent needs tasks "where the value of the task is high enough to pay for the increased performance". Their research system used Opus 4 as lead with Sonnet 4 subagents. — [Anthropic engineering](https://www.anthropic.com/engineering/multi-agent-research-system)
- Claude Code docs: "Agent teams use approximately 7x more tokens than standard sessions when teammates run in plan mode". Guidance is Sonnet for teammates, and `model: haiku` for simple subagent tasks. — [Costs docs](https://code.claude.com/docs/en/costs)
- Baseline: about $13 per developer per active day on average and $150-250 per month across enterprise deployments, under $30 per active day for 90% of users. — [Costs docs](https://code.claude.com/docs/en/costs)
- "The subagent's own requests still draw on your usage"; `/usage` attributes recent usage to subagents as a percentage. — [Costs docs](https://code.claude.com/docs/en/costs)
- Cache behaviour: subagent, workflow-agent and in-process teammate requests fall outside the main conversation's cache TTL bucket, so their cache holds five minutes by default even on a subscription. `subagentPromptCacheTtl: 1h` (or per-agent `experimental.cacheTtl`, v2.1.248+) extends it at a higher cache-write rate. — [Workflows docs](https://code.claude.com/docs/en/workflows); [Sub-agents docs](https://code.claude.com/docs/en/sub-agents)
- In a workflow fan-out, matching agents are held up to 5 seconds so they read the first agent's cached prefix rather than each paying an uncached first request. — [Workflows docs](https://code.claude.com/docs/en/workflows)
- Practitioner postmortem (posted 4 August, year not shown): 1-2M Opus tokens per task, including tasks whose diff was a few lines. The author attributes it to three stacked multipliers: subagents inheriting Opus (about 1.7x versus Sonnet), cold cache writes on every fresh subagent (about 12x, his estimate), and fan-out plus unbounded review loops (about 5x and 1-3x). No measured post-fix figure is given. He states that cutting input tokens 5x through curated briefs "saves more than the entire Opus→Sonnet swap". — [DEV Community postmortem](https://dev.to/akashy/my-agent-orchestrator-burned-1-2m-opus-tokens-per-task-heres-the-postmortem-2k7g)
- Latency data points: four parallel subagents finished in roughly 12, 5.5 and 7 minutes (fourth still running), about 12 minutes wall-clock versus an estimated 25 serial. A serial implement-and-double-review loop ran about 3x the edit time on mechanical tasks. — [martinfowler.com](https://martinfowler.com/articles/orchestrator-tax.html); [superpowers issue #1120](https://github.com/obra/superpowers/issues/1120)
- Anthropic notes a synchronous lead is blocked "while waiting for a single subagent to finish". — [Anthropic engineering](https://www.anthropic.com/engineering/multi-agent-research-system)
- Rate and usage limits: workflow runs pause at a claude.ai usage limit and continue after reset only in interactive terminal sessions with `autoContinueAtUsageLimit` on (v2.1.271+); in `claude -p`, the Agent SDK and background sessions the affected agent fails instead. A run that waits twice fails on the third limit hit. — [Workflows docs](https://code.claude.com/docs/en/workflows)
- An April 2026 issue from a Max 20x user reports session and weekly limits draining disproportionately fast with an Opus orchestrator and Haiku subagents; closed 2026-05-29 with cause unknown to this research. (search snippet only) — [claude-code issue #52502](https://github.com/anthropics/claude-code/issues/52502)
- Model-per-role patterns practitioners report: the strongest model for planning and review, Sonnet for implementation, refactors and tests, Haiku for file search and reads. One postmortem instead enforces Sonnet as a floor with an explicit model on every dispatch. (first sentence is search snippet only) — [Medium](https://medium.com/@roanmonteiro/claude-code-subagent-model-routing-stop-paying-for-opus-on-haiku-work-ee76dc32cb88); [DEV Community postmortem](https://dev.to/akashy/my-agent-orchestrator-burned-1-2m-opus-tokens-per-task-heres-the-postmortem-2k7g)
- With `--output-format json`, each `claude -p` run reports `total_cost_usd` and a per-model breakdown (client-side estimates), which an external driver can log per stage. — [Headless docs](https://code.claude.com/docs/en/headless)

### Inferences
- A three-role sequential pipeline pays three cold starts per slice. If a slice takes longer than five minutes per role, sibling caches expire between stages, so cost per slice is dominated by how much each role has to re-read. Tight briefs with exact file paths and a compact ledger are the main cost lever, ahead of model choice.
- Model and effort should be set explicitly in each role's frontmatter; relying on inheritance is the most commonly reported cost mistake.
- A sequential pipeline is less exposed to burst rate limits than fan-out designs, but long unattended runs on a subscription can hit session limits; only the interactive path has automatic wait-and-continue, which favours an interactive Planner or workflow over a `-p` driver for long jobs on a subscription.
- Trivial slices should bypass the full three-role cycle by rule, given the 10-15x overhead reported for small tasks.

### Gaps
- No measured token or dollar figures for a comparable Implementer, Tester, Reviewer pipeline on current models were found; the multipliers above are either from 2025 research systems or one author's estimates.
- The claim that Haiku draws from a separate, larger rate-limit pool than Sonnet or Opus appears only in vendor blogs and was not confirmed against Anthropic's rate-limit documentation.
- No source gave model-per-role recommendations specific to the current model generation (Opus 5.5, Sonnet 5.5, Haiku 5.5, Fable) beyond the docs' generic Sonnet/Haiku guidance.
- The list prices quoted in the postmortem (Opus 4.8, Sonnet 4.6, Haiku 4.5) were not checked against Anthropic's pricing page.
