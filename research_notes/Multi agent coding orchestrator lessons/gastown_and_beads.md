# Gas Town and Beads: what salon can learn

Research date: 2026-11-29. Sources, read from clones and never built or run:

- Gas Town, `github.com/steveyegge/gastown`, which now redirects to `gastownhall/gastown`.
  Commit `94cc8228` (2026-11-12), full history from `4c782bc5` (2025-12-15), 7,783 commits.
- Beads, `github.com/steveyegge/beads`, which now redirects to `gastownhall/beads`. Commit
  `3b9e9716` (2026-11-28), full history from `70451512` (2025-10-11), 11,676 commits.

Paths are relative to each repository. GitHub issues, the DoltHub posts and Yegge's articles
were not read; the failure history comes from commit messages, the CHANGELOG and the code.
Claims about salon were checked against `src/` on the same date, and say so where they were not.

## What they are

**Gas Town** (`gt`, Go, about 4,000 files) runs many Claude Code sessions in tmux on one
machine. A *town* holds *rigs* (one per repository). Each rig has a Witness, a Refinery and a
pool of Polecats. The town has a Mayor, a Deacon, Boot and Dogs. A Go daemon ticks every three
minutes and keeps them all alive. Work items, mail, agent identities and patrol state are all
*beads* in a Dolt SQL server, one database per rig.

**Beads** (`bd`) is the issue tracker behind it, and it is also used on its own. An issue has
typed dependency edges, and `bd ready` lists the unblocked ones. It also has atomic claims
with leases, hash IDs, messages, gates, molecules (workflow templates made into issues) and
"memories" that `bd prime` puts into a session's prompt.

The contrast with salon is the reverse of the one in the AO note. Gas Town has a stated
principle that **Go code carries no judgement**. Its git history shows that judgement moving
back into code wherever money or safety was at stake.

## Roles: prompt, code, or both

`CONTRIBUTING.md` L100-140, "Zero Framework Cognition (ZFC)": "**Go provides transport. Agents
provide cognition.**" It goes on: "No hardcoded thresholds in Go. Don't write `if age >
5*time.Minute` to decide if an agent is stuck." Each role is therefore a Claude session
started with a role template (`internal/templates/roles/*.md.tmpl`) and a *patrol formula*
(`internal/formula/formulas/mol-*-patrol.formula.toml`). The formula is a TOML checklist of
steps that the agent reads and works through. Go supplies commands the agent calls.

| Role | What it is in the code |
|---|---|
| Mayor | LLM. `mayor.md.tmpl` L38-84: "File it, sling it", plus "Fix directly — rarely", "Push to main when done" (L84). The daemon restarts it if it dies. |
| Deacon | LLM patrol (`mol-deacon-patrol`, 1,282 lines). Kill authority was taken away in 0.2.3 (2026-01-09, CHANGELOG L1393). |
| Boot | LLM, started fresh by the daemon to triage the Deacon (`boot.md.tmpl`). It is gated by Go cooldown and idle checks (`daemon.go` L1320-1355). |
| Dogs | Mostly code. The daemon runs `*_dog.go` and `plugins/*/run.sh`. `stuck-agent-dog` is a 429-line shell script. |
| Witness | LLM patrol (`mol-witness-patrol`) over a large Go library: `internal/witness/handlers.go` (3,577 lines) classifies zombies and handles POLECAT_DONE and MERGED. |
| Refinery | **LLM.** It runs `git merge` and `git push` itself, following `mol-refinery-patrol` (see the merge queue section). |
| Polecat | LLM worker in a worktree. Its lifecycle commands (`gt done`) are Go. |
| Daemon | Go. `daemon.go` `heartbeat()` L853-1018: 14 numbered steps that keep Dolt, the Deacon, Boot, the Witnesses, the Refineries and the Mayor alive, then dispatch queued work. |

Role prompts are long, and much of their text works on the agent's motivation:
"Gas Town is a steam engine. You are the gearbox" and "No thinking. No 'should I?' questions"
(`refinery.md.tmpl` L7-20, L157), and "The Capability Ledger … CV" (L24-31).

**Lesson:** at the scale of 7,800 commits, Gas Town is the strongest evidence so far for
salon's split. The things that went wrong (see "What changed after the failures") were
almost all decisions left to an agent or to an LLM-first rule. They were fixed by moving the
decision into code (merge-slot serialisation, post-merge ancestry proof, usage-limit regexes,
Boot cooldowns, the safety-stop label, the main-branch test patrol) or by taking a power away
from an agent (the Deacon can no longer kill). The ZFC text in `CONTRIBUTING.md` was not
changed to match.

## How work is handed out: pushed, not claimed

- **Sling.** `gt sling <bead> <rig>` (`internal/cmd/sling.go`, 1,427 lines) picks or allocates
  a polecat. It makes a worktree on a new branch, starts Claude in tmux, writes
  `status=hooked, assignee=<agent>` on the bead (L927), and sets `hook_bead` on the agent's
  own bead (L1059). A per-assignee lock serialises concurrent slings (L1016, L1312). If the
  session fails to start, the hook and worktree are rolled back (L1104).
- **The propulsion principle** (`docs/concepts/propulsion-principle.md`): "If you find
  something on your hook, YOU RUN IT." This answers a failure seen in practice: an agent
  restarts with work on its hook, announces itself and waits, and "Gas Town stops". The cure
  is in the prompt.
- **Capacity.** `docs/design/scheduler.md` L30-36: `scheduler.max_polecats` defaults to `-1`,
  which means dispatch at once with **no cap**. Setting N > 0 turns on deferred dispatch: the
  daemon dispatches from `bd ready` at heartbeat step 14. The doc says it exists because
  "slinging N beads spawns N polecats simultaneously, exhausting API rate limits". Load
  gating (`internal/daemon/pressure.go` L50) is also off by default.
- **Beads' own claim** is a proper compare-and-set: `internal/storage/issueops/claim.go`
  L96-175 runs `UPDATE … SET assignee=?, status='in_progress' WHERE id=? AND row_lock=? AND
  status IN (claimable)`, retried on Dolt's optimistic-commit conflict
  (`internal/storage/dolt/issues.go` L359-385, "Dolt has no real row locking"), and verified
  by reading the row back. Since 2026-07-03 (`e97839a2`) a claim carries a **lease**,
  `DefaultLeaseTTL = 5 * time.Minute` (`issueops/lease.go` L21-28). The worker must call
  `bd heartbeat`, and `bd reclaim` returns expired claims to the ready list. **Gas Town does
  not use any of this.** Nothing in `internal/` calls `--claim`, `reclaim` or a bead heartbeat.
  It hooks work with plain `bd update` and runs its own three heartbeat stores
  (`docs/concepts/heartbeats.md`).

**Lesson:** salon dispatches by a decision of the driver or a human-approved Desk proposal,
which is the push model at its safest. What carries over is the default. Gas Town's default
was unlimited, and it learned the cost. Plan F of `plans/SAL-PL-5-ideation-and-suggestions.md`
starts every ready task in a batch at once. Salon should set a cap on running tasks in
`salon.json` before that lands. (`SalonConfig.cs` has no such setting; other places were
not checked.)

## The merge queue, and what stops a failing test reaching main

The ecosystem note, drawing on paddo.dev, says handoffs go "through git rather than
LLM-judged phase gates". The code says otherwise. **The gate is LLM-judged.**

**The Go merge engine is not wired in.** `internal/refinery/engineer.go` holds a careful
merge: `doMerge` L504-768 checks for conflicts, runs gates, merges `--no-ff`, runs
post-squash gates and resets on failure, takes a merge slot before pushing to main, checks
mergeability again before the push, and verifies the push. `batch.go` adds Bors-style
batch-then-bisect (`7097b85b`, 2026-02-28, with 23 tests). The CHANGELOG lists it under 0.9.0
"Added", and `docs/design/architecture.md` calls it "a core capability". But apart from tests,
nothing calls `ProcessMRInfo`, `ProcessBatch` or `doMerge`. The CLI uses only `ClaimMR`,
`ReleaseMR` and the `List*` queries (`internal/cmd/refinery.go`). The merge loop was taken
out on 2025-12-30 (`910c6fc0`): "The Refinery agent is prompt-driven and uses beads/mail for
coordination, not a Go-based polling queue."

**What actually merges** is the Refinery agent following `mol-refinery-patrol.formula.toml`:

- `run-tests` (L423-466) puts the configured commands into the prompt for the agent to run.
  The first line tells the agent to skip the whole step when the templated `run_tests` is
  false. It is an instruction to the agent, not a check in code.
- `quality-review` (L469-539) is an LLM review of the diff that is "measurement-only … do NOT
  block the merge" (L476, L535).
- `handle-failures` (L540-607): "Diagnose: Is this a branch regression or pre-existing on the
  target branch?" If the agent judges a failure pre-existing, it files a bug bead and
  "**Proceed with the merge**" (L592). The role template backs this up: "You are the decision
  maker. All merge/conflict decisions are made by you, not Go code" (`refinery.md.tmpl` L86).
- `merge-push` (L609-632): the agent runs `git merge --no-ff …` then `git push origin
  <merge-target>`. Code checks only afterwards: `gt mq post-merge` checks that the target
  contains the submitted head before the MR is closed and the branch deleted (L805-841).

That is how a failing test reaches main. Whether a red test is "pre-existing" is decided by
the agent that wants the queue to move. The history fits: 46 commit messages mention
"pre-existing" failures, peaking at 16 in February 2026, with titles like `f8e99c7c` "resolve
4 pre-existing test failures on main" and `0efe86b4` "repair 5 pre-existing test failures
blocking all PRs".

There are more routes to main, none of them gated:

- **Direct merge strategy.** A convoy created with `--merge=direct` makes `gt done` push the
  polecat's branch straight to the default branch, with no MR and no tests
  (`internal/cmd/done.go` L1208-1232). It was added in 0.7.0.
- **Crew and Mayor push to main** by design (`docs/overview.md` "Crew vs Polecats";
  `mayor.md.tmpl` L84). `.githooks/pre-push` L63-66 allows pushes to the default branch.
- **Polecats pushing to main** was fixed on 2026-01-17 (`5badb540`, written by the "mayor"
  agent) with prompt text only: "Polecats do NOT: Push directly to main (`git push origin main`
  - WRONG)" (`polecat.md.tmpl` L43). No hook or guard refuses it.
- **Step enforcement looks empty by default.** `gt mq submit` refuses to submit while the
  molecule's earlier steps are still open (`mq_submit.go` L201-209, L361-391). It lists those
  steps as child beads, and `validateMoleculePrereqs` returns nil when there are none (L389).
  Formulas default to `pour = false`, "inline/root-only" (`internal/formula/types.go` L34), so
  no child step beads exist. This is inferred from the code, not observed.
- `gt mq integration land` does run tests in code (`mq_integration.go` L689-705), but the
  agent may pass `--skip-tests` and `--force`.

**The fallback is detection.** Since 2026-03-20 (`865a8c9d`), a daemon patrol checks out
`origin/main` every 30 minutes into a detached worktree, runs the rig's gates, and escalates
any failure (`internal/daemon/main_branch_test_runner.go` L17-27, L139-182). It is on by
default (`lifecycle_defaults.go` L56-60). Its own comment names the gap: "sequential merge
conflicts that individually pass but break together."

**Lessons:**

- **Salon's invariant 4 (the driver runs the checks) and its human final gate are the
  difference.** Nothing in Gas Town stops an agent from judging a failure "not ours".
  Salon's "checks that fail unfairly" plan should keep that judgement with the human, as it
  does now, and not give it to an agent role.
- **Salon has the same "individually pass, break together" gap.** `Driver.MergeBack`
  (`src/Salon.Engine/Driver.cs` L682-725) checks that the branch has not moved, that nothing
  is under way, and that the merge has no conflicts, and then merges. The checks ran in step
  worktrees cut from the task branch (L738 records `BaseCommit = head`). If another task has
  merged since, nothing re-runs them on the merged result. This gets more likely once plan F
  starts tasks side by side. Gas Town's unused design shows the cheap fix: record the target
  commit the checks ran against (its `pre_verified_base`, `engineer.go` L226-228, L1329-1346).
  If the target has moved by merge time, run the checks on the merge result in a scratch
  worktree before moving the branch, and hold the merge with a reason if they fail.
- **A periodic check of main** is the backstop for everything that bypasses salon: hand
  merges, `salon merge` after a manual merge, pushes from elsewhere. It is cheap and needs
  no agent.

## Health monitoring: stuck, dead and idle

Gas Town has three layers, each added after the one before it went wrong:

1. **The daemon** (Go) checks every three minutes whether each role's tmux session exists and
   restarts it if not. For polecats (`daemon.go` L2637-2745), a dead session with an open
   `hook_bead` counts as a crash only after several guards: the agent is not `done` or
   `nuked`, its hook bead is not closed, it has not been `spawning` for under 5 minutes, and a
   second look (to rule out a race) still finds it dead. Even then the daemon does not
   restart it. It notifies the Witness. `recordSessionDeath` watches for mass death within
   a 30-second window (L148).
2. **The Witness library** classifies zombies with typed reasons (`witness/handlers.go`
   L1530-1560): stuck-in-done, agent-dead-in-session, bead-closed-still-running,
   done-intent-dead, idle-dirty-sandbox, session-dead-active, agent-self-reported-stuck,
   **never-heartbeated** ("agent likely stuck at startup (e.g., auth 401 …) … no auto-action
   (auth errors don't self-heal)"), and submitted-still-running. The policy is "**Restart-first.**
   … Nuking only happens via explicit `gt polecat nuke`" (L1606-1610). `AutoNukeIfClean`
   is now a stub that always skips (L1380-1385). Before cleanup, `verifyCommitOnMain` checks
   every remote for the work (L1387-1402).
3. **The Deacon and Boot** (LLM) decide what is "stuck" for the Deacon itself. Boot is told:
   "The daemon is dumb transport (ZFC principle). It can't decide: Is the Deacon stuck or just
   thinking?"

What went wrong at each layer is in the history:

- **812 refinery sessions in 4 days** (`5a565256`, 2026-01-16). The liveness check looked for
  `node` in the pane command, and Claude reports its version number (`2.1.7`) there. So
  healthy sessions were killed and restarted on every heartbeat. The same commit found that
  `daemon.json` patrol settings "was completely ignored".
- **"Serial killer bug"** (`f3d47a96`, 2026-03-05). The daemon killed Witnesses and
  Refineries after 30 minutes without tmux output, but "idle agents waiting for work
  legitimately produce no output." The plugin that replaced it states the rule: "The daemon
  should NEVER kill workers. It detects and logs" (`plugins/stuck-agent-dog/plugin.md`).
- **Usage limits mistaken for crashes** (CHANGELOG 1.2.0, gh#3398). Restarts used up the
  crash-loop budget. `internal/daemon/usage_limit.go` L15-23 now matches Claude's rate-limit
  messages in the pane or stderr. A match waits a fixed 60s, does not count as a fault, and
  `quota_dog` rotates to another Claude account.
- **Heartbeat-write divergence** (`docs/concepts/heartbeats.md`): three stores with different
  readers, and "never declare an agent stuck from a single store."

**Lessons:**

- AO's "a failed probe is not death" again, now with a body count. Salon's `ProcessIdentity`
  (pid plus start time) avoids the `node`/version trap by not reading what is on screen.
  The rule should still be written down (AO follow-up 8).
- **Idle is not stuck.** Salon's steps are bounded processes, not resident sessions, so the
  serial-killer case mostly does not arise. It would for a long-running Desk. Whatever watches
  the Desk should judge it by whether it holds a turn, not by its output.
- **Never-heartbeated** is AO's `no_signal` found again independently, including "auth
  errors don't self-heal": it is flagged, not retried. This supports AO follow-up 3 (a
  first-activity window), with a refinement: a start that fails on authentication should
  escalate at once, not loop.
- **A usage limit is not a failure.** Gas Town's regexes are a ready list of the Claude
  messages to match. Salon still has nothing for this (no match for rate or usage limit in
  `src/`), as the AO note found. Wait for the reset, and count it against neither the loop
  limit nor the step.

## How state persists: Beads

**Data model** (`internal/types/types.go`). An Issue (L20-222) has id, title, description,
design, acceptance criteria, notes, status, priority 0-4, type, assignee, owner, created and
closed timestamps with a reason and the closing session, a lease, `defer_until`, `due_at`,
`external_ref`, JSON metadata, labels, dependencies and comments. It also has fields for
messages (`sender`, `ephemeral`), gates (`await_type` gh:run | gh:pr | timer | human | mail,
`timeout`, `waiters`), molecules, events (`event_kind`, `actor`, `target`, `payload`) and
compaction. One table holds tasks, mail, agent identities, gates and events.

**Dependencies** (L1473-1503): 19 well-known edge types, of which only four affect readiness
(`AffectsReadyWork` L1559: `blocks`, `parent-child`, `conditional-blocks` (B runs only if A
fails), `waits-for` (a fan-out gate on dynamic children)). The rest describe the knowledge
graph: `related`, `discovered-from`, `duplicates`, `supersedes`, `replies-to`, `tracks`,
`until`, `caused-by`, `validates`, `delegated-from`, and others. `bd ready` is open issues
with no open blocking edge. Deferring a parent hides its children (README).

**IDs.** Hash IDs: `idgen/hash.go` L55-58 hashes title, description, creator, nanosecond time
and a nonce with SHA-256 into base36, 3 to 8 characters, as in `bd-a1b2`. Length grows with
the database, tolerating up to a 25% birthday-collision probability by default
(`docs/core-concepts/adaptive-ids.md`). Collisions are detected only against the local
database. Children are hierarchical (`bd-a3f8.1.1`). Gas Town adds a prefix per rig
(`hq-`, `gt-`, `bd-`) and a `routes.jsonl` prefix-to-database table
(`docs/design/architecture.md`). Prefix-collision checks only arrived in 1.0.0.

**Storage.** Beads was originally git-backed: SQLite plus a JSONL export committed to the
repository. Version 0.51.0 (2026-02-16, CHANGELOG L12485-12497) removed SQLite, the JSONL sync
layer, the 3-way merge engine and the tombstones. **Dolt is now the only store**, a separate
version-controlled SQL database synced by `bd dolt push/pull`, not by the repository's git.
Merging between clones was hard. Dependency primary keys were random UUIDs per clone, so
`bd dolt pull` "failed unrecoverably", until they were made deterministic from `(issue_id,
target)` (CHANGELOG L11521). Gas Town runs one Dolt server per town and a 15-minute JSONL
git backup that scrubs test artifacts (`lifecycle_defaults.go` L41-45).

**Decay.** Gas Town's reaper auto-closes open and in-progress issues of priority above 1 that
have gone stale for **7 days**. It spares epics, convoys, a few protected labels and anything
with open dependencies (`internal/daemon/wisp_reaper.go` L29-30; `internal/reaper/reaper.go`
L728-752). The 0.9.0 CHANGELOG says 30 days; the code says 7. Closed ephemeral beads
("wisps") are deleted after 7 days, and Dolt history is flattened daily. Beads' own
compaction summarises old closed issues with Claude Haiku (`internal/compact/haiku.go`).
Formula steps stopped being materialised as rows because they produced "~6,000 ephemeral
rows/day" (CHANGELOG 0.9.0).

**Memories.** `bd remember` stores key/value notes that `bd prime` puts into every session's
prompt (`memoryops/doc.go`). Nothing in `memoryops` screens or limits them (searched; the
injection path in `bd prime` was not read).

**Lessons for the Catalogue (`salon unbuilt/catalogue.md`):**

- **Beads chose hash IDs to avoid the allocator salon has.** That buys conflict-free minting
  on any clone and branch. It costs readability, a collision risk tolerated at 25%, and IDs
  that are no harder for a model to invent than sequential ones. Salon's one allocator,
  marked in the git directory (`src/Salon.Engine/Catalogue.cs` L41-66, L112-150), is the
  better choice on one machine. For the open two-clone point in `salon unbuilt/catalogue.md`, Beads suggests
  a hybrid: keep `SAL-TK-n` sequential within a clone, and give a second clone a minted
  block or a per-clone sub-prefix, rather than switching to hashes.
- **Readiness worked out by code, from a few typed edges.** Plan D's "readiness is worked out
  by code" matches `bd ready`. Beads' list suggests salon needs only two blocking kinds
  (`after`, and parent/child for a plan's steps) plus non-blocking provenance edges
  (`discovered-from`, `supersedes`, `duplicates`). The Catalogue's `merge` and `withdraw`
  already cover the last two. `conditional-blocks` (run only if the other failed) is a
  shape plan F does not have, and probably should not.
- **Make edge identity deterministic** from the start, if the register ever syncs between
  clones. Beads paid for random keys with merges that could not be recovered.
- **Decay needs exemptions, or it eats standing knowledge.** Gas Town closes stale work after
  7 days, and then had to add `gt:standing-orders` and `gt:keep` labels, plus an exemption
  for convoys (`48e27345`). Salon's project board proposal ("expire unless renewed") should
  name its exemptions at the start.
- **The register-as-prompt-injection risk in `salon unbuilt/catalogue.md` is real in Beads.** `bd remember`
  notes reach every later session with no clerk. Gas Town also had to write "Do NOT write to
  `~/.claude/*/memory/`" into the Mayor's prompt (`mayor.md.tmpl` L270). Salon's
  screened, labelled expansion is the right shape.

**Lessons for boards (`salon unbuilt/boards-and-spawn.md`, "Boards").** Gas Town's mail is beads of type `message`, threaded with
`replies-to`. Routine protocol mail became a cost and was turned into nudges or ephemeral
wisps "to avoid permanent Dolt commits" (`7a578c2b`; CHANGELOG 0.9.0 L624). The Witness's
routine reports to the Mayor were stopped to save tokens (0.2.x). Salon's rules already say
"every message is paid for again by each reader". Gas Town adds a second rule: **messages the
driver acts on should not be stored as free text.** Its protocol words (`POLECAT_DONE`,
`MERGE_READY`, `MERGED`, `FIX_NEEDED`) are parsed from mail subjects by the Witness's Go
handlers. Salon's typed board kinds (claim, interface notice, driver facts) avoid that.

## Cost controls

There is **no token or money budget anywhere in Gas Town.** `grep -i budget` over `internal/`
finds only timing budgets, and nothing matches max_cost, cost_limit or token_budget. What it
has:

- **Cost tiers** (`internal/config/cost_tier.go` L9-57): standard (Opus everywhere except Boot
  and Dogs on Haiku), economy, budget, and Groq routes for patrol roles.
- **Patrol thrift**, added after the fact. Idle patrols run at lower effort, the maximum
  backoff went from 5 to 15 minutes, "reducing cost by ~66% for dormant rigs" (0.13.0), and
  "Idle patrol CPU burn … in handoff restart loops" was fixed (0.12.x). Boot spawning now
  passes three Go gates: a cooldown, an idle guard ("Deacon is healthy and no active work in
  flight") and idle suppression "to avoid burning API calls" (`daemon.go` L1320-1355).
- **Stopping.** `ESTOP`, a sentinel file at the town root, freezes every agent except the
  Mayor (`internal/estop/estop.go`), and the daemon does not restart them while it is there.
  A rate-limit watchdog plugin triggers it on 429 errors (1.0.0).
- **Account rotation** (`quota_dog`, `internal/quota/`) swaps Claude accounts when one hits
  its limit. This keeps spending going rather than stopping it.

The reported ~$100/hour and Yegge's third $200 plan fit this design. Resident LLM patrols run
around the clock in every rig, so cost scales with rigs times roles times heartbeats, whatever
the amount of work. On top of that there was a liveness bug that started 812 sessions.

**Lesson:** salon's weighted limit per period, and steps that are processes rather than
resident sessions, put it ahead here. The point to keep in mind is that **a resident agent's
cost does not depend on its work.** The Desk is salon's only resident agent. Its turns are
given on events (a human message, an escalation, a gate that goes to the Desk), never on a
timer. Keep it that way: no "check in every N minutes" for the Desk.

## What changed after the publicly reported failures

| Reported failure | What changed | Kind |
|---|---|---|
| Failing tests merged into main | Refinery formula gained a "VERIFICATION GATE" (`handle-failures`) that still lets the agent merge a failure it calls pre-existing. A post-merge ancestry proof (`gt mq post-merge`). Main tested every 30 min since 2026-03-20. A Go gated merge and batch-bisect, written and never wired in. | Mostly prompt; detection in code |
| Polecats pushing to main | `5badb540` (2026-01-17): a "Polecats do NOT" list in the prompt. The pre-push hook still allows the default branch. `--merge=direct` makes it a feature. | Prompt |
| Force pushes to main | `cfac706e` (2026-02-26): `gt tap guard dangerous-command`, a PreToolUse hook. It matches only `Bash(git push --force*)` and `Bash(git push -f*)` (`internal/hooks/config.go` L1043-1062), checks `git` then `push` tokens (`tap_guard_dangerous.go` L229-254), and fails open if the input cannot be read (L68-71). `git push origin +main`, or `git push origin main --force` (the matcher is a prefix), would not reach it. Not tested. | Code, weak |
| Agents deleting or losing code | Kill authority taken from the Deacon (0.2.3, 2026-01-09). Restart-first zombie policy and auto-nuke disabled. `checkpoint_dog` auto-commits polecat WIP every 10 min (`4fb08402`). `gt done` commits uncommitted work as a safety net (`fd6327c1`). Branch pushed before completion is signalled (`760a2d82`). Then the safety net itself committed deletions of tracked files and had to be fixed (`9536d098`, 2026-04-19). | Code |
| ~$100/hour | Cost tiers, patrol backoff and effort, Boot gates, liveness fix (`5a565256`), usage-limit detection, account rotation, e-stop. No budget. | Code, and model choice |

**Lesson:** Gas Town fixed "agents destroy work" with code and fixed "agents merge red or push
to main" mostly with prompts. The second kind kept happening (the run of "pre-existing failures
on main" commits through June 2026). Salon's choice of what to enforce already falls on the
right side of that line. The one Gas Town fix salon lacks is cheap: **the safety net's own
commit must never delete anything** (`9536d098`). If salon adopts AO follow-up 2 (keep a failed
step's diff on a ref), it should record additions and changes, and list deletions without
committing them.

## Corrections to the ecosystem note

`claude_code_orchestration_ecosystem.md` section 1, "Gas Town":

- "Handoffs go through git rather than LLM-judged phase gates." The **merge gate is LLM-judged**
  (Refinery's `handle-failures`). Handoffs go through beads in a Dolt database, mail beads and
  tmux nudges, not through git. Beads left git-backed storage on 2026-02-16.
- "Witness and Deacon (health monitoring)." Most mechanical recovery is the Go daemon and the
  Witness's Go library. Boot (an LLM started on daemon ticks) triages the Deacon, and Dogs
  are mostly scripts.
- "Each worker gets … a task from Beads." The work is **pushed** onto a hook by `gt sling`,
  not claimed. Beads' atomic claim and leases exist, but Gas Town does not use them.
- The roles are not only "operational roles rather than SDLC personas". Each is a long
  prompt plus a patrol formula, and the prompts are written to motivate as much as to
  instruct.

## What salon has that Gas Town does not

- **Checks run by code, and a human final gate.** In Gas Town an agent runs the tests and
  decides whether a failure counts.
- **A spending limit.** Gas Town has none.
- **Validated workflows.** Gas Town's formulas are checklists an agent reads. Their one
  enforcement (open steps block `gt mq submit`) appears to find no steps under the default
  `pour = false`.
- **Readable sequential addresses with one allocator**, against hash IDs with a tolerated
  collision probability.
- **No resident patrols.** Salon's idle cost is close to nothing.
- **A Desk that proposes, against a Mayor that slings.** `gt sling` starts work with no
  preview. "Mayor approval for scope expansion" (1.0.0) is a line in the polecat's formula
  (`mol-polecat-work.formula.toml` L228).

## Suggested follow-ups, in order of value for cost

1. **Check the merged result when the target has moved.** Record the target commit the
   checks ran against. At merge time, if `into` is no longer that commit, run the
   repository's checks on the merge result in a scratch worktree before moving the branch,
   and hold the merge ("Checks fail on the merged result") if they fail. `Driver.MergeBack`;
   this gets more urgent with plan F's parallel tasks.
2. **Cap running tasks** in `salon.json` (for example `"running": 3`), so that the Desk's
   batches in plan E and plan F queue, not stampede.
3. **Treat a provider usage limit as a wait, not a failure.** Use Gas Town's message
   patterns (`usage_limit.go` L15-23) in the Claude Code adapter. Same item as AO follow-up 4.
4. **Escalate a start that never produces a first event**, and do not retry an
   authentication failure. Refines AO follow-up 3.
5. **A periodic test of the main branch**, driver-run, with no agent: a detached worktree at
   the repository's branch, the configured checks, and the result shown on the page. It
   catches hand merges and pushes from outside salon.
6. **Settle the Catalogue's two-clone rule** before a second clone mints: a per-clone block or
   sub-prefix, not hash IDs. `salon unbuilt/catalogue.md`, open point.
7. **Name the project board's decay exemptions** when expiry is built. `salon unbuilt/boards-and-spawn.md`, "Project
   board stays small".
8. **Keep the Desk event-driven.** Write into `manual/server.md`, "The Desk", that the Desk is never given a turn
   on a timer, with Gas Town's resident-patrol costs as the reason.

The case that judgement moved from prompt to code (ZFC against its own history) belongs in
section 1 of the old `design.md`, since cut, beside the AO evidence.

## Not established

- The publicly reported incidents (DoltHub's ~$100/hour, the five force pushes, the deleted
  code) could not be matched to particular commits or issues. GitHub issues and the original
  posts were not read. The table pairs each failure with the changes that address its kind.
- Whether anything outside the repository (a plugin, a user's setup) calls the Go merge
  engine. Inside the repository only tests do.
- That the dangerous-command guard misses `+main` and suffix `--force`, and that step
  enforcement finds no steps by default, were read from the code, not tried.
- Whether GitHub branch protection guards Gas Town's own main. `ci.yml` runs on pushes to
  `main` and on pull requests, which detects a failure but cannot prevent it.

## Where these went

On 2026-11-29 these were written into salon's planning documents, each as a proposal open to the human:

- The merge given to an agent, as evidence for the driver merging: section 1 of the old `design.md`, since cut.
- Checks never run on the merge result: `plans/checks_that_fail_unfairly_plan.md`, open point 8.
- A cap on running tasks that is on unless set otherwise: `plans/SAL-PL-5-ideation-and-suggestions.md`, open point 6.
- Usage-limit patterns: `plans/done/budget_plan.md`, Open, "The provider's own limit".
- Hash IDs and the allocator: `salon unbuilt/catalogue.md` and `concepts/SAL-CN-1-address.md`.
- Expiry that names its exceptions: `salon unbuilt/boards-and-spawn.md`, "Boards".
