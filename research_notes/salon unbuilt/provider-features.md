# Provider features that are not built

No plan owes these (choice 152 of SAL-TK-548, 2026-12-18). Checked in `src/` on 2026-12-18.

**What exists:** adapters for Claude Code and Codex and a scripted fake; capability flags
(`ProviderCapabilities`); a compression threshold per step and conversation, an event and a count
in the summary; a clean starting state for each agent.

## Capability flags

- **Enforces write scope natively:** no such flag. Salon enforces scope itself.
- **Has a sandbox:** `Sandbox` is declared and no adapter sets it, and nothing reads it.
- **Can inject mid-session** (for board delivery) and **cannot switch off sub-agents:** no flags.

Provider controls (hooks, allowlists, sandboxes) are meant as a second layer only. Claude Code
hooks are fragile, fail open by default and are skipped in some modes.

## Raw model API adapters

A second family of adapter besides harnesses: the vendor's HTTP API, with no tools, enough for
classification, triage and review over supplied text. None exists.

## Compression on demand

The contract has `ISessionCompressor.CompressAsync`, which nothing implements or calls. It was
for long-lived sessions that should compress at a boundary salon chooses, such as between plan
steps.

## After a compression, a task's step is not told

A conversation is given its standing text again after compression. A task's step is not. Proposed,
the author's, open to the person: the first `build`, `test` or `report` result after a compression
ends with a line telling the agent to read its brief and plan again. To try first: whether Claude
Code's compression keeps the step's first message, which holds salon's brief, word for word.
OpenHands never compresses a session's first events
(`research_notes/Multi agent coding orchestrator lessons/openhands.md`).

## Charging usage as a step runs

The Claude Code adapter reports usage once, at a step's end. Bounding spawned children needs it as
the step runs (see `boards-and-spawn.md`).

## Accepted risk

A contract shaped first by one provider may need changes as others arrive.
