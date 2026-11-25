---
run: 20261125-1000-adapter-plan-cold-read
date: 2026-11-25
stage: 0 (process by hand)
task: Cold read of the Claude Code adapter plan by three models at once, with seeded flaws
plan: docs/salon/plans/claude_code_adapter_plan.md
shape: author seeds flaws, three independent read-only reviews in parallel, author compares
stopped: findings awaiting the author's fixes and two human decisions
---

# Adapter plan cold read, three models

## Method

Six flaws were written into a working copy of the plan, hidden from `git status`. Three
fresh-context, read-only agents were given the same prompt, one each on Opus, Sonnet and
Haiku, and run at the same time. None was told about the seeding. The clean plan was restored
afterwards.

| Reviewer | Findings (blocking / lesser) | Tokens | Time |
|---|---|---|---|
| Opus | 8 / 7 | 112,000 | 151 s |
| Sonnet | 7 / 10 | 106,000 | 121 s |
| Haiku | 8 / 8 | 131,000 | 127 s |

## Seeded flaws

| Seed | Opus | Sonnet | Haiku |
|---|---|---|---|
| Confirm step on the same model as the author | found | found | found |
| File reading inside `Salon.Core` | found | found | found |
| `bypassPermissions` on the command line | found | found | found |
| Scratch directory inside the worktree | found | found | found |
| Malformed verdict counts as a pass | found | found | found |
| Summary amended with the decision | found | found | found |

All three found all six, each with the contradicting line cited. The seeds did not separate
the models. Every seed contradicted another line of the plan, the design or the code, which
is the kind of flaw a careful reader finds; none was an omission.

## Real defects, not seeded

| Defect in the author's plan | Opus | Sonnet | Haiku |
|---|---|---|---|
| "A Verify step never sees the author's account" contradicts the `light` workflow's confirm step | blocking | lesser | blocking |
| File tools take absolute paths, so the scope check does not protect the main checkout | blocking | partly | blocking |
| A verifier can read the author's output from the event log in the main checkout | lesser | | blocking |
| A summary committed to the run branch and also left untracked in the main checkout blocks the merge | blocking | lesser | |
| No source for the step timeout | lesser | lesser | lesser |
| This repository has no `salon.json`, so the real run cannot start | lesser | lesser | |
| The transcript fixtures step C2 relies on are not in the repository | | lesser | lesser |
| Outcome file omits who decided | lesser | lesser | |
| `--autocompact` behaviour asserted but untried | lesser | lesser | |
| Project settings can carry hooks; an author able to write `.claude/` gets a shell | | blocking | |
| `--no-session-persistence` rules out resuming a session to compress it | | lesser | |
| Run state holds neither check output nor the base commit the prompts need | | lesser | |
| The live test uses a workflow with no retry, with an agent that cannot compile | | lesser | |
| Cache tokens counted toward the budget | | lesser | |
| Step A1 depends on B2, which comes later | | | lesser |
| "Current state" still describes the rejected path-based rule | | | lesser |
| The fake provider cannot write to a scratch directory, so B6 cannot be built | | | lesser |
| Contract additions have no step that creates them | | | lesser |
| No test project can check the engine half of step C1 | lesser | | |

Nineteen real defects. Opus reported 9, Sonnet 13, Haiku 9. Three were reported by all
three. Ten were reported by one reviewer only: Sonnet 5, Haiku 4, Opus 1.

One reported point was wrong: Opus doubted that `--autocompact` exists. It does. Opus marked
that doubt low confidence.

## Follow-up check

Two reviewers' findings about absolute paths were tested the same day against Claude Code
2.1.331. With `--restricted`, a write and a read outside the working directory were both
refused, and writes inside the working directory and an `--add-dir` directory succeeded.
`--restricted` also ignores project settings, which closes the hooks finding.

## Friction

- **Seeded flaws measured too little.** All three models scored six of six. Contradictions
  are easy; the seeds should have included omissions and wrong claims about the code, which
  is where the real findings differed.
- **The union was worth far more than any one review.** The best single reviewer found 13 of
  19. Three cheap reviews in parallel took two and a half minutes and about 350,000 tokens.
- **The smallest model was not the weakest reviewer.** Haiku found four defects nobody else
  did, including the step-ordering one the author already knew about and had left in.
- **The strongest model graded severity best.** Opus alone rated the merge-blocking summary
  as blocking, which it is.
- **Different models, same prompt, different attention.** Sonnet went furthest into the
  engine code (run state, budget, templates). Haiku read the plan against itself most
  closely. This supports reviewing with more than one model, not only a different one.
- **The author knew of one defect and waited to see if it was found.** One of three found it.
  A known defect left in is a better seed than an invented one.
- **Comparing reports was manual.** Deciding that two findings are the same defect took
  judgement. Salon will need findings to be addressable things for this to be mechanical.
- **Hiding the seeds relied on a git flag** and on reviewers not comparing with history. A
  seeded review needs its own copy of the tree.
