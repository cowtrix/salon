# The Desk follows a gate's quoted claim to the attempt behind it

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.Tools.Mcp/**, src/Salon.Mock/**, src/Salon.Cli/**, src/Salon.Eval/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md, docs/salon/manual/evals.md, docs/salon/styles/layout.md, docs/salon/concepts/SAL-CN-10-gate.md

Second plan of [Deciding with the Desk](../desk-design.md), "Follow a claim to its evidence",
extending SAL-PL-56. At a waiting gate the person reads a quoted account that says "the checks
passed" or "the keyboard was tried", and asks the Desk about it. The Desk follows the claim to the
task, step and attempt, answers briefly with what is established and what is unknown, and the
person opens the evidence and comes back. The design: "Distinguish a passing check from an
untested claim. Follow the answer to the right attempt after a restart. Missing evidence stays
unknown."

## The difficulty

Traced by reading the code at `34069fb1`; nothing was run. The case is the account of SAL-PL-56e,
where the person asks whether the keyboard was tried. Its task, SAL-TK-632, had a first attempt
that said "only partly done", a failed check, a second attempt and a review that left the journey
by Tab alone unverified.

- The Desk is given the passage, its source `account of SAL-PL-56e`, the plan, gate, commit,
  whether the source is current and what was cut (`QuoteSources.Evidence`). It is given no task,
  step or attempt.
- salon knew them when it quoted and did not keep them. `GateQuoting.SaidBy` takes the words of
  the last author step that succeeded and returns the words only. A task is named in the passage
  only where more than one task built the step.
- The Desk can find a task through `list_tasks`, which says which plan steps a task is for. Which
  of several tasks and attempts the account came from, it must guess.
- `task_status` with a step (`Desk.StepStatus`) gives each attempt's closing words, failed,
  skipped and slow checks and a gate decision. It names no check that passed, no recorded use of a
  tool and no author's report finding. `TaskView` holds one attempt for each number, so two starts
  under one number are not told apart.
- Nothing says which revision a check or review saw.
- The Desk's file tools are `Read`, `Glob` and `Grep` over the checkout
  (`ClaudeCommand.ConversationTools`). They can open a task's `events.jsonl`, whole, with
  transcripts and call arguments.
- The reply offers the quotation it was asked about and nothing behind it (`DeskFeed.SourcesOf`,
  `QuoteSourceView`).

## What is there already

- `QuoteReference`, `GateQuote`, `GateQuoted` and `QuoteSources` (Core) name and resolve one
  quotation. `GateSources` and `DeskQuestions` (Engine) check the checkout under the repository
  key, at sending and at reading.
- `StepSelection.Select` (Core) gives every start of one attempt with its events, calls and
  finish. `TaskArchive.Saved` and `TaskArchive.Identity` (Engine) read a task's records and tell a
  replaced log from a grown one. `salon explain` uses the first two. `StepExplanation` leaves out
  results and arguments.
- Events carry `Seq`, which a restart keeps. `StepStarted` carries `BaseCommit`; `StepFinished`
  carries `Commit` and `Result`; `CheckResult`, `CheckSkipped`, `ReportSent`, `ChangeDescribed`,
  `ToolCallStarted` and `ToolCallFinished` carry step and attempt.
- The page opens a recorded quotation in a reading dialog over the bar and returns focus on close.
  A conversation and the proposals made in a session told of a passage are withheld from another
  checkout that takes the key (SAL-PL-56b and SAL-PL-56g).
- Desk eval cases score only which tool is called (`src/Salon.Eval/Cases/README.md`).

## Waiting on the person

Choice 147 (where the reply is read), 148 (how the Desk reads evidence), 149 (the Desk's file
tools) and 154 (how answers are judged) of SAL-TK-634 are open. The steps are written once they
are answered.

## The author's choices

- **Where a quotation leads.** Only an `account of` quotation leads to attempts. salon keeps, with
  each account it quotes, the task, step, attempt and the number of the `StepFinished` it took the
  words from. An older record has none: salon then names an attempt only where exactly one finish
  of the step's tasks holds the recorded words, and says it matched them by their words. A step
  built by several tasks gives one entry for each. A file passage, added lines, a manual or a
  concept has no attempt: salon says so and offers no link.
- **A new field is needed.** The gap is above: the words alone can belong to two attempts. The
  field is optional, so older logs read as before.
- **Which attempt and start.** A reference holds the repository key and checkout, the task, the
  task log's identity, the step and the `Seq` of the `StepStarted`. All are existing identifiers.
- **Which check and review belong to an attempt.** Those of check and review steps started after
  the attempt finished and before the next start of an author step. Each is shown with the commit
  it began from, and marked where that differs from the attempt's commit. A check or review of an
  earlier attempt is never offered for a later one. A task's checks say nothing of the landing's
  commit, and the evidence says so.
- **Four kinds, kept apart.** A check result (salon ran it: name, exit code, its report line, or
  skipped). A reviewer's verdict (another agent's judgement: passed or failed, and its findings).
  An author's claim (closing words, change description, report). A recorded use of a tool (name,
  count, how each ended), which shows a call and not what was tried. What is not recorded, cannot
  be read or disagrees is shown as that, with both sides where they disagree.
- **What is left out.** Transcripts, prompts, call arguments, refusal reasons, a check's raw
  output, provider requests and questions.
- **Bounds.** Evidence comes in numbered parts of at most 12,000 characters, each saying how many
  there are and what the others hold.
- **Links come from salon.** The reply's buttons come from what salon resolved and recorded during
  the turn, never from the model's words. They are what the Desk read, not proof that it used it
  well. They open in the reading dialog, which closes back to the button.
- **Without the Desk.** An account quotation on a landing also opens its evidence directly, with
  no agent turn, so a busy or paused Desk stops no reading or deciding.
