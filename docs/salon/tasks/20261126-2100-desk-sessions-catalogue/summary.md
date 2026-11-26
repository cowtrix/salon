---
task: 20261126-2100-desk-sessions-catalogue
date: 2026-11-26 to 2026-11-27
stage: 0, the process by hand, and the first task salon ran on itself
description: Tasks that name themselves and can be acted on when they wait; conversations that last; a Desk that proposes tasks; Markdown in the chat; the Catalogue's allocator
plans: docs/salon/plans/task_names_and_intervening_plan.md, desk_and_dogfooding_plan.md, catalogue_plan.md
shape: one author (Fable) for the code; helpers (Sonnet) for the tests, with mutations, eleven runs; verifiers (Opus), ten rounds
stopped: built and checked; the steps that spend tokens or need a browser are the human's
---

# From a page to something salon can be run through

## Why

The human, across 2026-11-26: agents should "name tasks succinctly, and … choose a
representative icon"; "waiting on you" gave "no actual way to retry, iterate or
intervene"; then "working towards dogfooding more strongly", which "requires the
long-standing Desk agent" and "a `resume` type adapter … so that these long-standing
conversations can persist across sessions"; then, after the first task salon ran on
itself, that a task named "20261126-1946-reviewed" was "a good candidate for the
catalogue".

## What was built

- **Names.** A task's first agent calls `name_task`: a few words and one emoji.
- **Acting on a task that waits.** Escalation and a budget stop no longer end a task. The
  human can send work back from a gate with a note, try again, raise the budget, give up,
  or resume, from the page or a terminal.
- **Conversations that last.** A provider can hold a conversation across processes;
  Claude Code's session is begun and resumed by an id salon mints. Salon's own log is the
  record, and a lost session is begun again from it.
- **The Desk.** One per repository, run as its own process a turn at a time. It reads,
  writes nothing, and can only propose a task; the human approves a preview. It is told
  briefly when a task it dispatched completes or breaks.
- **The chat.** Agents' Markdown is drawn, through Markdig, element by element. "Is
  answering" and a failed turn are shown in the history. Labels are short.
- **The Catalogue's allocator.** Addresses of any kind, `SAL-TK-7`, never the same twice
  in one clone. Tasks are the first kind.

## Checks, as observed

- `dotnet build`: no warnings.
- `dotnet test --filter "Speed!=slow"` at f4adfc0, run by the author: Core 685, MCP 18,
  adapter 96, UI 2527, host 295, engine 666, all passing. Slow tests: not run.
- Two real runs on Claude Code. A throwaway task named itself "Add cherries to fruit
  list" with a cherries emoji as its first act (86,524 tokens). The human then asked the
  installed Desk for a change to salon; it proposed a task, the human approved it, and
  task 20261126-1946-reviewed passed its checks and review in eleven minutes and was
  approved at its gate (353,840 tokens). Its branch is not yet merged.
- Nobody but the human has driven the page by hand.

## What verification found

The helpers' tests found more than the verifiers did, because they ran the code:

- Three of the page's four new moves never ran: the detached launcher did not know the new
  verbs. Sending back from the last gate always failed, since the second summary was the
  same as the first and could not be committed.
- A session that began again forgot everything the agent had said. Reading a conversation
  while something was being said to it threw.
- A Desk's failing turn was tried eight times, which on a real provider spends tokens each
  time. A finished task's report gave the Desk a turn nobody had asked for.
- The hand-written Markdown reader turned "[Salon] …, see [docs](…)" into one link. Its
  replacement could end the server on a run of two thousand open brackets.

The verifiers found what tests were not looking for:

- After a retry, a step was told another step's old failure as the reason.
- Salon's sessions were kept among the person's own, where `claude -c` could continue one.
- A task that started without its record showed a live Approve button.
- An address was given twice after `git clean`: the counters and the task folders were
  lost together and nothing committed said which addresses were used. And the lock was
  under the temporary folder, so processes with different ones gave 77 distinct addresses
  from 200.

## Decisions

The human's, each recorded in its plan with their words: large work is previewed and
approved, small spends are not; whether a Desk is woken is left to a gate's definition and
the chain of escalation; the Desk is told of its tasks when they complete or break; the
Desk is the agent and the registrar's function is the Catalogue; the prefix is SAL;
the allocator serves any kind; addresses have no leading zeroes; a routine is to be
considered.

The author's, open to being overruled: counters live in the repository; a second mark in
the git directory; Markdig as a dependency; doubled underscores are not bold; a message
over thirty thousand characters is plain text.

## Not done

- The human's steps: a real conversation across a restart, each move on a real task, a
  task decided by its address, and the look of all of it in a browser.
- The Desk's second slice: threads and choices, an escalation of its own task giving it a
  turn, gates that name it. Routines. Merging work back. Two clones minting.
- The approved branch `salon/20261126-1946-reviewed` is unmerged.

## Friction

- **Tests written by another model were the best check there was.** Each helper run found
  defects before a verifier saw the code. A verifier then found what nobody had thought
  to test. Neither would have done alone.
- **The author kept shipping the unhappy path unexercised.** Detached verbs, the last
  gate, a failing turn, a lost counter: each was a path the author reasoned about and
  never ran. The fake provider made every one of them cheap to run.
- **One compiler.** With memory tight, the author could not build while a helper or a
  verifier did, and once the human's own task was using it too. Three pieces of code were
  written blind and built hours later. It cost little each time, and it shaped the whole
  day.
- **Quoting broke more patches than logic did.** Inline scripts with quotes in them failed
  five times. Scripts written to a file never did.
- **The plans' status paragraphs are now the hardest thing in them to read.** Three rounds
  of "partial, mended, waiting on another check" in one paragraph is a log, not a status.
- **Dogfooding worked the first time it was tried, and showed its cost.** The Desk wrote a
  better task description than the human's request, and the task passed. Its check step
  ran the whole suite with twenty build processes for most of its eleven minutes, and the
  author had to stop work until it was done.
- **A verifier left files in the repository.** A probe run with an empty temporary folder
  wrote two stray folders into the root. It said so and removed them. "Read-only" is a
  promise an agent can break by accident.
