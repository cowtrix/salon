# OpenAI Codex CLI: how it confines an agent, and what salon can take

Research date: 2026-11-29. Source: github.com/openai/codex at commit `8b2a4a40` (2026-11-29),
read from a shallow clone; nothing in it was built or run. Paths are relative to that repository.
On Windows, git reported a failed checkout for part of the tree; every file cited here was present
and read. Claims about salon were checked against `src/` on the same date.

The repository's own docs on sandboxing, `codex exec` and exec policy (`docs/sandbox.md`,
`docs/exec.md`, `docs/execpolicy.md`) are one-line links to developers.openai.com. They were not
fetched. Everything below comes from the code, crate READMEs and code comments, and says which.

## What it is

A Rust agent harness (`codex-rs/`, about 150 crates) with a TUI, a headless `codex exec`, an
app-server protocol that the desktop app and `exec` both use, and an MCP client. Confinement is
its own subsystem: `sandboxing/` picks and prepares a backend, `linux-sandbox/` (bubblewrap and
seccomp), Seatbelt profiles in `sandboxing/src/*.sbpl`, and three Windows backends in
`windows-sandbox-rs/`, `windows-sandbox-service/` and `mxc-sandbox/`. The Windows code alone is
about 34,000 lines of Rust.

## The boundary is the command, not the agent

Codex's own process (the agent loop, its API token, its network) runs with the user's full
rights. Hardening for that process is limited to `process-hardening/` (no core dumps, no ptrace,
strip `LD_PRELOAD`). What is confined is **each command the model asks to run**, and the model's
**file edits**: `apply_patch` writes through a sandboxed helper process
(`exec-server/src/fs_sandbox.rs`, `SandboxManager::for_file_system_helpers()` in
`sandboxing/src/manager.rs` L346-351), so an edit is held to the same writable roots as a shell
command. That is a real difference from Claude Code, whose Read/Edit/Write tools sit outside its
sandbox (see `orchestration_control_plane_and_guardrails.md`).

**Lesson:** the useful question for salon is not how to wrap `claude.exe`. It is which processes
salon starts that run code an agent wrote. Salon gives agents no shell (`ClaudeCommand.cs` L12-18:
`Read,Glob,Grep,Edit,Write`; the shell right in `salon unbuilt/tools-and-rights.md` is not built). But salon's own
checks and its `build` and `test` tools run the project's build and tests in the step's worktree:
code the author just wrote, with the user's rights, the user's environment and open network. All
of it goes through one seam, `ICommandRunner` (`Salon.Engine/CommandRunner.cs` L15-28, "The one
way checks and an agent's tool commands are run"), used by `Driver.Commands` (`Driver.cs` L108)
and `StepTools` (L52, L79-81). That seam is where a Codex-style sandbox would buy the most, for
the least.

## Windows: three backends

`WindowsSandboxLevel` is `Disabled`, `RestrictedToken` or `Elevated`
(`protocol/src/config_types.rs` L309-314), and MXC is a fourth choice selected separately. The
default is `Disabled`.

### Restricted token ("unelevated", the legacy backend)

`windows-sandbox-rs/src/token.rs` L468-523. The child gets
`CreateRestrictedToken(DISABLE_MAX_PRIVILEGE | LUA_TOKEN | WRITE_RESTRICTED)` from the user's own
token. Its restricting SIDs are, in order: random **capability SIDs**, one per writable root, then
the logon SID and Everyone. The token's default DACL is narrowed to the logon SID, so launches that
share a capability SID cannot open each other's processes (comment at L517-519).

- A capability SID is a random `S-1-5-21-…` string, kept per path in `$CODEX_HOME/cap_sid`
  (`cap.rs` L15-33, L37-45, L89-125). An allow-write ACE for it is put on each writable root,
  with inheritance (`acl.rs` L752-816; `spawn_prep.rs` L289-298).
- The ACEs **stay**. A later launch carries only the SIDs of the roots it is allowed now, so an
  ACE left from an earlier root grants nothing (comment in `cap.rs` L25-29).
- `.git`, `.codex` and `.agents` under a writable root get a deny-write ACE for the root's SID
  (`spawn_prep.rs` L300-304; defaults in `protocol/src/permissions.rs` L51-53, L891-893).
- **Reads are not confined.** `WRITE_RESTRICTED` makes Windows consult restricting SIDs only on
  writes. The code says so and refuses anything else: "Restricted read-only access requires the
  elevated Windows sandbox backend", and the same for deny-read paths (`lib.rs` L746-755).
- **Network is not confined, only discouraged.** `env.rs` L126-177 sets `HTTP(S)_PROXY` and
  `ALL_PROXY` to `127.0.0.1:9`, `PIP_NO_INDEX`, `NPM_CONFIG_OFFLINE`, `CARGO_NET_OFFLINE`,
  `GIT_SSH_COMMAND=cmd /c exit 1`, and puts stub `ssh.bat`/`scp.bat` that exit 1 first on `PATH`.
  A program that ignores proxy variables gets out. Managed networking is refused on this
  backend (`manager.rs` L549-556).
- No administrator is needed.

### Elevated: sandbox users

A one-time setup, run through `ShellExecuteExW` with the `runas` verb (a UAC prompt;
`setup.rs` L1034-1045), does the following:

- Creates two local accounts, `CodexSandboxOffline` and `CodexSandboxOnline` (`setup.rs` L52-54),
  with `NetUserAdd`, `USER_PRIV_USER` and a random password (`setup_provisioning/sandbox_users.rs`
  L66-130, L275). The password is kept DPAPI-protected (`identity.rs` L177).
- Blocks non-loopback outbound and inbound traffic for the offline account with a Windows Firewall
  rule keyed on the account (`setup_provisioning/firewall.rs` L183-237, `LocalUserAuthorizedList`),
  plus persistent WFP filters for ICMP and selected ports (`wfp.rs` L84,
  `wfp/filter_specs.rs`).
- Grants read ACLs to `C:\Windows`, `Program Files`, `ProgramData`, the workspace, and every child
  of the user profile **except** `.ssh`, `.gnupg`, `.aws`, `.azure`, `.kube`, `.docker`, `.config`,
  `.npm`, `.pki` and a few more (`setup.rs` L59-78, L555-621). `.claude` is not on that list.

At run time a runner is started as the sandbox user with `CreateProcessWithLogonW`
(`elevated/runner_client.rs` L351, L420). The runner builds the same capability-SID restricted
token from its own token and starts the command in a job object on a private desktop
(`bin/command_runner/win.rs` L284-296, L311; `desktop.rs` L318 `CreateDesktopW`). Reads are now
confined, because a different account cannot read the user's profile unless an ACE says so.
Network blocking is OS-enforced. There is also a Windows service, `windows-sandbox-service/`, for
provisioning in managed installs; I did not read it.

### MXC

`mxc-sandbox/README.md` (a README, not checked against the code beyond `lib.rs`): routes the
command into Microsoft's MXC SDK (`microsoft/mxc`, pinned by git revision in `Cargo.toml` L461), a
"process security environment" that needs no users, no ACL edits and no elevation. It is
default-off behind `features.prefer_mxc`. The README is candid about limits: hard links bypass
path rules, loopback is bidirectional, and real enforcement is tested only by a smoke suite on
supported Windows builds.

### Where it fails closed, and one place it does not

- With the Windows sandbox disabled, `workspace-write` is downgraded to `read-only`
  (`config/src/config_toml.rs` L873-886), the default profile is read-only
  (`core/src/config/permissions.rs` L72-83), and a command never runs without approval
  (`core/src/exec_policy.rs` L880-895: "there is no platform sandbox to enforce the boundary").
- A profile that asks for full-disk writes is refused on Windows (`resolved_permissions.rs`
  L51-55). `Require` with no backend is `SandboxUnavailable` (`manager.rs` L539-541). "Command
  failures never trigger backend fallback" (MXC README).
- But the deny-write ACE on `.git`, `.codex` and `.agents` is applied with `let _ =`
  (`spawn_prep.rs` L303), so a failed deny is ignored and the command runs with those paths
  writable. The allow ACEs are ignored the same way, which only loses access.

**Lessons:**

- **For salon's check commands, the restricted token is within reach.** It needs no admin. In C#
  it is `OpenProcessToken`, `CreateRestrictedToken`, a capability SID per worktree, an
  inheritable allow-write ACE on the worktree and the scratch folder, and `CreateProcessAsUserW`
  with pipes and a job object. .NET's `Process` cannot take a token, so `ToolProcess` would need
  a Windows path of its own. It confines writes only: a test could still read `~/.ssh` and reach
  the network. That stops a test run from writing into the main checkout, `.git` or the user's
  profile, which salon's post-hoc diff cannot see (below).
- **Read and network confinement on Windows cost a separate account.** That means a UAC prompt,
  local users the machine's owner did not ask for, firewall rules, ACL grants across the profile,
  and an uninstall (`uninstall_windows.rs`). That is a product decision, not a follow-up.
- **Do not wrap `claude.exe` itself.** It needs the network to Anthropic and needs to read and
  write `~/.claude` for its login and sessions. Under a restricted token, `~/.claude` would have
  to be a writable root, and a Write there (settings, hooks) would persist past the step. Under a
  sandbox user, the credentials would have to be readable by that user, and so by every command
  run as it. Codex keeps its own token outside the sandbox for the same reason. The guarantee
  salon wants for the agent process still comes from not giving it a shell, and from the read
  tools proposed in `salon unbuilt/tools-and-rights.md`.
- **Write the fail-closed rule down for salon's runner:** if the sandbox cannot be prepared, the
  check is not run. It is not run unsandboxed, and a failed carve-out is a failed launch, unlike
  `spawn_prep.rs` L303.

## Protected metadata inside a writable root

Codex treats `.git` (and its own `.codex`, `.agents`) as read-only inside any writable root unless
a rule names it (`protocol/src/permissions.rs` L891-893; `WritableRoot.protected_metadata_names`
in `protocol.rs` L1316-1326). On Linux this is a read-only bind mount, on macOS a Seatbelt deny,
and on Windows a deny ACE.

**Salon:** a step's worktree is under `%TEMP%\salon\worktrees\<repo>\<task>` (`Driver.cs`
L523-524). Its `.git` is a file pointing into the main repository's `.git`. The scope check reads
`Repo.ChangedPaths(worktree)` (`Driver.cs` L991-1003), so a write outside the worktree, into the
main checkout or `.git/hooks` or `.git/config`, is not among the paths checked. Nothing in `src/` sets
`core.hooksPath` (git processes are built in `Salon.Engine/Git.cs` L52-79 and
`Salon.SourceControl.Git/GitProcess.cs`), so a hook written there would run on salon's next
commit, with the user's rights. Whether Claude Code, as salon starts it (`acceptEdits`, no
prompts, `--add-dir` only the scratch folder), lets Edit or Write reach an absolute path outside
its directories was **not checked**. Salon depends on that rule of Claude Code's today.

**Lesson:** two cheap checks that do not depend on the provider. Run salon's own git with hooks
off (`-c core.hooksPath=` pointing at an empty folder) for the commands it makes on a task's
behalf. After each step, compare the main checkout's status and a hash of `.git/config` and
`.git/hooks` with what they were before the step, and treat a difference as a scope violation.

## Linux and macOS, for comparison

- **Linux:** bubblewrap for the filesystem and namespaces, then seccomp
  (`linux-sandbox/README.md`; `linux-sandbox/src/seccomp.rs` L186-360). With network off,
  `connect` is denied and `socket`/`socketpair` are allowed only for `AF_UNIX`, returning `EPERM`.
  Landlock is kept as a legacy path. A missing `bwrap` falls back to a bundled one.
- **macOS:** Seatbelt, `(deny default)` with a base policy adapted from Chrome's renderer sandbox
  (`sandboxing/src/seatbelt_base_policy.sbpl` L1-12), plus network and read-only platform profiles.
- **Both** confine reads, writes and network for the command and all its children without a
  second account. Windows needs a second account for the same result. That is a fact about
  Windows' security model, and it is why Codex's Windows code is so much larger than the rest.

**Lesson:** salon running on Linux or macOS later could take the strong form cheaply, by wrapping
check commands in `bwrap` or `sandbox-exec`. On Windows, without MXC, the cheap form is writes only.

## Sandbox modes and approval policies

- `SandboxMode`: `read-only` (the default), `workspace-write`, `danger-full-access`
  (`config_types.rs` L116-126). Writable roots are the working directory plus `--add-dir`
  (`utils/cli/src/shared_options.rs` L74-76), each with read-only subpaths.
- `AskForApproval`: `untrusted` (ask unless an exec-policy rule allows), `on-request` (the model
  decides; the default), `granular` (per category, a `false` auto-rejects), `never` (failures go
  back to the model) (`protocol/src/protocol.rs` L1173-1196).
- `ApprovalsReviewer`: `user`, or `auto_review`, "a carefully prompted subagent" that decides
  approvals (`config_types.rs` L187-202).
- **Headless rejects, it does not wait.** `codex exec` warns that it "immediately rejects approval
  requests it receives" (`exec/src/approval_warning.rs` L6-29), and cancels MCP elicitations with
  the reason `NonInteractive` (`exec/src/lib.rs` L2322-2335).
- **Sandbox denial is guessed.** `sandboxing/src/denial.rs` L1-60: a non-zero exit whose output
  contains "operation not permitted", "permission denied", "sandbox" and the like is taken as a
  likely denial, which can lead to an "escalate and retry" prompt. The comment says there is no
  deterministic way to tell.

**Lessons:**

- Salon's design already has no per-action approval, and its headless path already refuses rather
  than waits. Nothing to take, but it confirms the choice. An LLM approving escalations
  (`auto_review`) is the run-time judgement salon's design avoids.
- If salon sandboxes its checks, a check that fails because the sandbox denied it will look like a
  test failure. The author would be sent back to fix a fault that is not in its work. The
  `CommandReport` could carry "ran in a sandbox" and the report reader could flag
  denial-looking failures. It should never re-run the check unsandboxed.

## Exec policy

`execpolicy/README.md` and `execpolicy-rules/src/`: rules are Starlark,
`prefix_rule(pattern=[…], decision=allow|prompt|forbidden, justification=…, match=[…], not_match=[…])`.
The strictest matching decision wins. `match` and `not_match` are example commands checked when
the policy loads, so a rule carries its own tests. `host_executable(name, paths)` pins which
absolute paths a basename rule may resolve to. A shell script is matched only if tree-sitter parses
it into plain word-only commands joined by `&&`, `||`, `;` or `|`. Any substitution, redirection,
parenthesis or control flow makes it unparseable, and it falls back to approval
(`shell-command/src/bash.rs` L12-85). There is a PowerShell parser too
(`command_safety/powershell_tree_sitter.rs`).

**Lessons:**

- Salon's equivalent is the `script` register (`salon unbuilt/tools-and-rights.md`, "Scripts"): named, approved,
  parameterised. The `match`/`not_match` idea fits it well. An approved script, or a check's
  `reads` translation, could declare example calls that salon checks when `salon.json` loads.
- If the shell right is ever built, Codex's rule is the one to copy: **parse to plain words or
  refuse**. Never match a pattern against command text you could not parse. That answers the
  "Bash patterns are fragile" finding in the guardrails note.

## Headless: `codex exec`

`exec/src/cli.rs` L41-110 and `shared_options.rs`: `--json` (JSONL events), `--output-schema`,
`--output-last-message`, `--ephemeral` (no session files), `--ignore-user-config`,
`--ignore-rules`, `--sandbox`, `--add-dir`, `-C`, `--skip-git-repo-check`, `--worktree`, and
`--dangerously-bypass-approvals-and-sandbox`. `exec resume <id>` continues a thread.

Events (`exec/src/exec_events.rs` L11-132): `thread.started` (with the id to resume),
`turn.started`, `turn.completed` with usage (input, cached input, cache-write input, output and
reasoning output tokens), `turn.failed`, `item.started|updated|completed`, and `error`. Item kinds
are agent message, reasoning, command execution (status `in_progress`, `completed`, `failed`,
`declined`), file change (add, delete, update), MCP tool call, collab tool call (spawn, send,
wait, close agent), web search, todo list, and error.

**Lessons:**

- `--ignore-user-config` and `--ignore-rules` are salon's "initial agent state" decision
  (`manual/architecture.md`, "Providers") as flags. A Codex adapter would start clean more simply than salon's
  Claude Code adapter does.
- A file change is its own item with a kind per path, and a command execution can be `declined`.
  Salon's `AgentEvent` would map closely if a second adapter is ever written. Salon's
  `AgentUsage` (`IAgentProvider.cs` L134) has input, output and cached input. It has no cache
  writes and no reasoning tokens, which Codex reports separately and which may be priced
  differently.

## Usage limits

Internally the limit is typed. A 429 with `usage_limit_reached` becomes
`UsageLimitReachedError { plan_type, resets_at, limit_window_minutes, rate_limits, … }`
(`codex-api/src/api_bridge.rs` L229-260). `RateLimitSnapshot` has primary and secondary windows,
each with `used_percent`, `window_minutes` and `resets_at`, plus credits and spend-control
state (`protocol/src/protocol.rs` L2699-2766). They are read from `x-codex-primary-*` headers on
every response. The app-server protocol sends `account/rateLimits/updated` and an error kind
`UsageLimitExceeded` (`app-server-protocol/src/protocol/v2/`). **But `codex exec --json` loses
the type.** `turn.failed` carries only `{ message }`, and the message ends "or try again at 3:15
PM.", formatted in local time (`protocol/src/error.rs` L997-1015). No `exec` source mentions rate
limits.

**Lesson for `plans/done/budget_plan.md`, Open, "The provider's own limit":** keep "limited until T"
a typed kind across the adapter boundary, as proposed there. Do not settle for parsing a
localised sentence, which is what an adapter over `codex exec --json` would have to do. Codex
also shows that a provider can report `used_percent` before the limit. If Claude Code's stream
gives anything like it (still to be found, as the plan says), the driver could stop between steps
instead of failing mid-step.

## MCP

- Per-server `enabled_tools`, `disabled_tools`, `startup_timeout_sec` and `tool_timeout_sec`
  (`config/src/mcp_types.rs` L281-297).
- **MCP servers run outside the sandbox.** `--trust` "Save[s] trust for this project …, including
  MCP commands outside the sandbox" (`exec/src/cli.rs` L59-63).
- A server that advertises `codex/sandbox-state` is sent the active permission profile in each
  tool call's `_meta`, and the path of a Codex binary that can apply it, so it can confine what
  it runs itself. "Absence never authorizes searching PATH or falling back to an unsandboxed
  process" (`codex-mcp/src/sandbox_metadata.rs`; `connection_manager.rs` L1581-1610).
- No `mcp-server` subcommand exists at this commit (`cli/src/main.rs` L147-226). I did not look in
  history.

**Lesson:** this is the same answer as above, reached from the other side. Codex's tool servers
are trusted code, and the policy travels to them so they can confine the commands they run. Salon's
tool server is salon, and its `build` and `test` calls already go through `ICommandRunner`. One
sandboxing runner would cover the driver's checks and the agent's tool calls together.

## What salon has that Codex does not

- **Workflow-level invariants and a driver.** Codex confines what one agent can touch. It has
  nothing about who verifies, which model verifies, loop limits, or a check the author cannot
  edit. Its approval reviewer can be an LLM.
- **A post-hoc scope check on the diff.** I found no step in Codex that compares what changed with
  what was allowed after the fact. It relies on prevention. Salon relies on detection. Each covers
  what the other misses.
- **A local spend limit per period.** Codex reports the backend's limits and has a per-goal
  token budget (`config_toml.rs` L799, not read further). I found nothing like salon's weighted
  limit across tasks.

## The cost, for salon, of each option

| Option | Confines | Needs | Rough cost |
|---|---|---|---|
| Restricted token for check and tool commands | writes only | no admin; P/Invoke, own process start, ACEs on worktree and scratch | days, plus real-Windows tests |
| Sandbox users, as Codex's elevated mode | reads, writes, network | UAC once, two local accounts, firewall rules, profile ACLs, uninstall | weeks, and a product decision |
| `codex sandbox windows -- <cmd>` as a helper | as configured | Codex CLI installed and configured; OpenAI's config stack | small to try, poor to depend on |
| MXC SDK | reads, writes, network | supported Windows build; native SDK from .NET | unknown; young and default-off even in Codex |
| Wrap `claude.exe` itself | — | network and `~/.claude` access inside the sandbox | defeats the purpose; not recommended |

## Suggested follow-ups, in order of value for cost

1. Detect writes outside the worktree. After each step, compare the main checkout's status and
   `.git/config` and `.git/hooks` with their state before it, and treat a change as a scope
   violation. Run salon's own git for a task with hooks off. Small, and it closes a hole that
   depends on Claude Code today.
2. Find out, by a probe step, whether Claude Code as salon starts it can Edit or Write an
   absolute path outside its working directory and `--add-dir`. The answer says how urgent 1 is.
3. Give `ICommandRunner` a Windows implementation that runs checks and tool commands under a
   write-restricted token. Grant write only to the worktree, the scratch folder and the build's
   output and temp folders, and add a deny on `.git`. Refuse to run if it cannot be prepared.
   Mark the report so that a sandbox denial is not read as the author's failure.
4. Scrub the environment for check commands and for `claude`. Both inherit everything today
   (`ClaudeCodeProvider.cs` L55-76 adds `MCP_TOOL_TIMEOUT` and removes nothing; `Git.cs` L67-77
   removes only three `GIT_*` variables and `SALON_*`). Codex's file-system helper starts from
   an allowlist of `PATH`, `TMPDIR`, `TMP` and `TEMP` (`exec-server/src/fs_sandbox.rs` L33), and
   its Windows setup helper from another (`manager.rs` L33-38). I did not check how Codex builds
   the environment of an ordinary sandboxed command.
5. Carry the provider's usage limit as a typed kind with its reset time, not text. This was already
   proposed in `plans/done/budget_plan.md`; Codex's `exec --json` shows what is lost when it is not.
6. Give scripts and check translations example calls that are validated when `salon.json` loads,
   after execpolicy's `match`/`not_match`. Do this when the `script` register is built.
7. Record the Windows isolation choice in `salon unbuilt/security-gaps.md`: writes-only for commands salon
   runs (follow-up 3), read tools for verifiers (already proposed), and sandbox users or MXC only
   if the human decides salon should create local accounts or depend on a young SDK.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- The unseen write outside the worktree, and running salon's git with hooks off: `salon unbuilt/security-gaps.md`.
- Sandboxing the commands salon runs, not the agent, and the two Windows levels: the same section, and open decision 5.
- A usage limit's reset time, kept as data: `plans/done/budget_plan.md`, Open, "The provider's own limit".
