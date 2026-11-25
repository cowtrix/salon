---
run: 20261125-1400-claude-code-adapter
date: 2026-11-25
stage: 0 (process by hand)
task: Implement the Claude Code adapter plan, steps A1 to D3
plan: docs/salon/plans/claude_code_adapter_plan.md
shape: one author, a fresh-context read-only verifier on a different model per group of steps, fixes, re-verification
stopped: 23 of 24 steps verified; D4 waits for the human
---

# Claude Code adapter

## What was built

- **Records.** The summary records the process only and is committed to the run branch at the
  final gate. `salon decide` writes `outcome.md`: committed on approval, left in the run
  folder on rejection.
- **Light workflow.** `implement` on the cheap model, checks, `confirm` on the strong model
  with the author's account and the diff, then the gate. No loops.
- **Prompts.** `PromptBuilder` in `Salon.Core` builds every prompt: role, context files, task,
  write scope, why the last attempt was sent back, where the diff is, check results, the
  results of listed inputs. Text salon did not write is fenced.
- **Initial agent state.** `contextFiles` in `salon.json` (default `CLAUDE.md`) are read as
  committed on the run branch and placed in the prompt.
- **Scratch directory.** One per provider step, beside the worktree. A verifier's holds
  `change.diff`, written by git.
- **Provider contract.** Step kind, scratch directory, timeout, compression size, a
  compression event, and a compressor interface that nothing calls yet.
- **The adapter.** `Salon.Providers.ClaudeCode`: command line, stream parser, process runner
  with timeout and tree kill. A stub `claude` for tests. Three fixtures from real sessions.
- **CLI.** `--task`, `--task-file`, `--provider claude-code`, `--claude-path`,
  `decide --reason`.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 warnings, 0 errors |
| `dotnet test` | Core 119 of 119, adapter 52 of 52, engine 136 of 136 |
| Live tests (`SALON_LIVE=1`) | 3 of 3: confinement for an Author and a Verify step; a real `reviewed` run from a failing check to the gate |

## Verification rounds

Every verifier was a fresh-context Opus agent that could read, build, test and reproduce in
scratch repositories, and could not edit the repository.

| Round | Steps | Verdict | Defects found |
|---|---|---|---|
| 1 | A3 to A6 | A6 verified, three partial | 9 |
| 2 | A3 to A5 | verified | 0 |
| 3 | A1, A2, B1 to B7 | B5 partial, rest verified | 5 |
| 4 | B2, B4, B5, B7 | B5 partial, rest verified | 2 |
| 5 | B5 | partial | 3 |
| 6 | B5, C1 to C3, C5 stub half, C6, C7, D1, D2 | C2 partial, rest verified | 7 |
| 7 | C2, C4, C5 live half, D3 | C5 partial, rest verified | 3 |
| 8 | C5 live half | verified | 0; one gap noted (Grep and Glob outside the worktree), since added to the live test |

Defects worth remembering:

- **An escalated run got an outcome saying "accepted".** The outcome was written for any
  finished run that had any gate decision. Found only because the verifier built a workflow
  with a gate before the last step; every built-in workflow has one gate.
- **A decision on a moved branch left the run stuck.** The decision was recorded before the
  branch was checked.
- **The diff file was decoded and re-encoded.** Non-UTF-8 bytes were corrupted. Git now writes
  the file.
- **Removing a worktree could delete files outside it.** `git worktree remove --force`
  follows a directory junction on Windows. This was in the engine before this plan. The
  driver now deletes the folder itself, never following links, and asks git only to prune.
- **Inserted text could imitate prompt sections.** A context file containing `## Task` looked
  like the real task. Outside text is now fenced.
- **A retry prompt showed a stale check failure** from an older attempt.
- **A null token count threw** and failed a step that had succeeded.

## Live findings

- Under `--restricted`, reads and writes by absolute path outside the worktree and scratch
  directory are refused for both step kinds, and `CLAUDE.md` is not loaded by the harness.
- The compaction marker is a `system` line with subtype `compact_boundary`. `--autocompact`
  refuses values under 100,000; at 100,000 a session compressed at about 70,000 tokens.
- Live spend for all probes and tests in this run was under one US dollar.

## Not done

- **D4.** The human writes `docs/salon/salon.json` for this repository and picks a small real
  task for the first real run.
- An install that provides only `claude.cmd` is not supported.
- `AgentFileChanged` lists a write when the tool is called, so a refused write is listed.
- A context file has no size limit.
- A process that exits but leaves a descendant holding its output is reported as timed out.

## Friction

- **The verifier earned its place every round.** Eight rounds found 29 defects in code whose
  tests all passed. The most serious ones came from the verifier building a case the author
  had not imagined: a second gate, a junction, a Latin-1 file.
- **Step B5 took four rounds.** Each fix was correct and each round found the next problem
  one layer down (read-only directory, then junction, then read-only junction, then git's
  own removal). A verifier asked to judge "is the directory gone" kept widening to "is
  deletion safe", which was the better question. The step's text should have asked it.
- **Verification is the slow part.** Each round is three to five minutes and the author
  cannot safely edit the code meanwhile, because the verifier builds the same tree. Salon
  itself will not have this problem: its verifier gets its own worktree.
- **"Different model" was not met in spirit.** The author was Fable and every verifier was
  Opus, by the letter a different model. The cold read earlier today showed Sonnet and Haiku
  find different things than Opus. One round on a second model would have been cheap.
- **The plan's Design text drifted from the code three times** and was corrected after the
  fact each time. The verifier's "departures from the plan" section caught these; without
  that section in the brief they would have stayed.
- **Tests that could pass falsely.** The first live confinement test checked outcomes only.
  It passed, and proved little, until the verifier asked what would happen if the model
  simply declined to try.
- **Shell quoting cost time.** Inline scripts in a bash heredoc lost backslashes four times.
  Writing the script to a file first always worked.
- **The human was not needed for nine hours of work, and then is needed for one file.** D4
  is blocked on a configuration only the human may write. That is the rule working as
  designed, and the wait could have been avoided by asking for it at the start.
