# Unbuilt proposals that close a security gap

Checked against `src/` on 2026-12-18 by reading the code. Nothing here was tried by running it.
No plan owes these.

## A write outside a step's worktree goes unseen

**The gap.** A step's worktree is under the temporary folder. The write-scope check compares what
changed inside the worktree. A write to the main checkout, to `.git/hooks` or to `.git/config` is
compared with nothing.

**Who can still write there.** An agent's own tools cannot: Claude Code is started with
`--tools ""` for a task step, Codex with `--sandbox read-only` and no shell, and salon's
`edit_file` and `delete` are held to the step's copy and scope. The commands salon runs can:
checks, `build`, `test` and the server `look` starts run code the agent wrote, with the person's
full rights (`Shell.StartInfo`).

**Hooks.** Salon's git sets no `core.hooksPath`. It passes `--no-verify` to its commits and merges,
which skips `pre-commit`, `commit-msg` and `pre-merge-commit` only. A planted
`prepare-commit-msg`, `post-commit`, `post-checkout` (run by `git worktree add`), `post-merge` or
`reference-transaction` hook would run at salon's next git command, with the person's rights. A
setting planted in `.git/config`, such as `core.fsmonitor`, can also name a program.
`CommitStaged` commits as the person and runs their hooks by design.

**The gap is still there.**

**Proposed 2026-11-29, the author's, open to the person:**

- Salon runs its own git with hooks off (`-c core.hooksPath=` pointed at an empty folder). The
  commit that is the person's own keeps their hooks.
- The driver takes a fingerprint of the main checkout's status, `.git/hooks` and `.git/config`
  before each step and compares after. A difference is a scope violation.

Codex also has `core.hooksPath` notes in
`research_notes/Multi agent coding orchestrator lessons/openai_codex.md`.

## The commands salon runs are not sandboxed

**Proposed 2026-11-29, open to the person: sandbox the commands salon runs, not the agent.**
Wrapping the agent harness does not work: it needs the network and its own settings folder, and a
sandbox that allows those allows too much. Checks and the `build` and `test` tools go through one
seam, `ICommandRunner`, so the sandbox can sit there. On Windows Codex has two levels:

- **Writes only, no admin.** A restricted token, a capability SID for each folder that may be
  written, allow-write entries on those folders and deny entries on `.git`. It can be built in C#
  with P/Invoke. It does not confine reads, and its network block is only proxy variables.
- **Reads and network too.** A UAC prompt, two local accounts, firewall rules and read entries
  across the profile. Codex's Windows code is about 34,000 lines of Rust.

The first level fits salon's checks. A command the sandbox refused must be told apart from a
failed test, or the author is blamed for it. Codex tells them apart by keywords in the output.
The other options for isolation are WSL2, containers, or accepting the gap for trusted local use.

**Checked:** `Shell.cs` starts `cmd.exe` or `/bin/sh` with the person's token, environment and
network; only the repository variables and `SALON_*` variables are removed. **The gap is still
there.**

## A program on the machine can drive the server

**Decided 2026-11-25** (`plans/done/installed_build_plan.md`): salon assumes a machine with one
user. The server listens on the loopback address and refuses another site's `Origin`. It does not
stop a program on the machine that sends no `Origin` header. Such a program, another user's
included, can read tasks, start them and decide gates with the owner's git and provider
credentials, and can add any repository on the disk or list its folders. A program already running
as the owner could do as much without salon, so nothing is built against it. **A machine shared
between users would need a secret per server start.** If the server is ever told to listen beyond
localhost, so that a phone or another machine can use it, it needs sign-in first: it can start
agents.

**Checked:** `HostApp.RefuseOtherOrigins` lets a request with no `Origin` through, and the app has
no secret and no sign-in. Kestrel listens on loopback only. **The gap is still there** on a shared
machine.

## A secret can be committed with a task's summary

A step's result, such as a reviewer's verdict, and the input of a repeated call under
`## Friction` are quoted in `summary.md`, which is committed. If either holds a secret the agent
saw, it is committed. A secret scan over the summary before the commit would cover this.

**Checked:** no scan exists in `src/`. **The gap is still there.**

## Salon's own enforcement code is not protected

**Proposed** for salon's own repository: changes to the validator in `Salon.Core` and to the
enforcement in `Salon.Engine` are on the protected paths list, so that they always get the fullest
workflow and a gate of the person's. A task that edits them is an agent changing the rules it is
judged by. The part already built: tasks run on an installed build, so a change cannot weaken the
task that makes it, and the person installs the new build.

**Checked:** `Policy.BuiltInProtectedPaths` lists salon's configuration under `docs/salon/` and
`.claude/**`. `docs/salon/salon.json` adds no `protectedPaths`. **The gap is still there.** A
protected path cannot be written by any step, so listing source files there would stop salon's
own tasks from changing them; what is wanted needs a new kind of rule, or a choice to do without.
