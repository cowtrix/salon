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
  tool and no author's report finding. `TaskView` keeps two starts under one number apart, and
  `task_status` prints both, but labels both with the same attempt number and gives no
  `StepStarted` number, so a start cannot be named or referred to.
- Nothing says which revision a check or review saw.
- The Desk's file tools are `Read`, `Glob` and `Grep` over the checkout
  (`ClaudeCommand.ConversationTools`). They can open a task's `events.jsonl`, whole, with
  transcripts and call arguments.
- The reply offers the quotation it was asked about and nothing behind it (`DeskFeed.SourcesOf`,
  `QuoteSourceView`).
- After Send the bar shows the plan's owner again. Pressing "Desk" in the panel selects the Desk,
  so the landing leaves the screen, and at 390 pixels the panel shuts too. SAL-PL-56e saw this in
  the page (its task's "Remaining friction" and review).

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
- Desk eval cases judge which tool is called and, by `expect.says` with `expect.call`, what the
  call was given (`Expectation` and `ProbeRunner.Judge`, `src/Salon.Eval/Cases/README.md`).
  Nothing judges the words of the reply.

## Decided

- **The Desk advises.** The request (2026-12-20): "The Desk advises. Nothing here answers a choice
  or decides a gate. Reading the evidence and deciding still work when the Desk is busy or paused."
- **Choice 147 of SAL-TK-634: Where the reply is read.** Option a (cowtrix, 2026-12-20): "Mend it in
  this plan". Leads to: "One more step: after Send you read the reply, and open its evidence, with
  the plan or gate still selected. On a narrow page the panel stays open and closing it shows the
  landing again."
- **Choice 148 of SAL-TK-634: How the Desk reads evidence.** Option a (cowtrix, 2026-12-20): "A new
  tool, step_evidence". Leads to: "The Desk gets one attempt of one step, with check results,
  reviewer verdict, author's claims and tool names kept apart, in numbered parts. task_status is
  unchanged."
- **Choice 149 of SAL-TK-634: The Desk's file tools.** Option a (cowtrix, 2026-12-20): "Leave the
  file tools as they are". Leads to: "The new evidence salon hands the Desk carries no transcript,
  arguments or raw output, and the Desk is told to use it. It could still open a log itself. The
  plan says so."
- **Choice 154 of SAL-TK-634: How answers are judged.** Option a (cowtrix, 2026-12-20): "Cases check
  the reply's words". Leads to: "Desk cases gain expectations for words the reply must hold and
  must not hold, such as "unverified" for an untried keyboard. You run them; each run spends
  tokens."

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
- **The log the Desk can still open.** The limits above bind what salon hands the Desk. The Desk's
  file tools can still open a task's log with transcripts and call arguments (Choice 149).
- **How the reply stays beside the landing.** Today the bar's listener follows the selection, so
  after Send the panel shows the plan's owner, and the "Desk" crumb of the panel
  (`CommandBar.razor`) selects the Desk. The panel is instead held on the Desk while the selection
  stays. An ordinary draft belongs to its own listener and is never in a box addressed to the Desk.
- **Eval cases are run after landing.** Cases spend tokens, so the person runs them, on the merged
  build.

## Steps

- [ ] [[a]] **Keep where an account came from.** `GateQuoting` in `src/Salon.Engine` records with
  each `account of` quotation the task, task log's identity, step, attempt and `StepFinished`
  number of every account quoted, as an optional field of the quotation in `GateQuoted`
  (`src/Salon.Core`). Core defines the resolver that the later steps use: a recorded origin, or for
  an older record the one finish of the step's tasks whose recorded words match, marked as matched
  by words; a cut passage is matched by its start. The resolver gives no attempt where two finishes
  match or none does, for another kind of quotation, or where the recorded log was replaced or
  cannot be read, and says which. A question about a quotation tells the Desk the origins, or why
  there are none (`QuoteSources.Evidence` and its template). Tests: two attempts with the same
  words, a step built by two tasks, an older log with no field, a replaced task log, and a later
  attempt made after the quotation. Update `docs/salon/concepts/SAL-CN-10-gate.md` and "A question
  about a quoted passage" in `docs/salon/manual/server.md`, which says what the Desk is given.
- [ ] [[b]] {after a; large} **The step_evidence tool.** The Desk gets `step_evidence`, taking a
  task, a step and optionally an attempt and a part, in `src/Salon.Core/Desk.cs`, `DeskRoom`,
  `McpToolServer`, the Desk's standing text and `ProbeTools.Reading`. Core holds the evidence
  reader, built on `StepSelection` as `salon explain` is, and `src/Salon.Cli` output does not
  change. The answer names every start under the attempt by its `StepStarted` number, and keeps
  apart check results (passes, failures and skips), reviewers' verdicts and findings, author's
  claims and recorded tool use, as under "The author's choices". The answer holds nothing that
  "The author's choices" leaves out. Each part holds at most 12,000 characters and says how many
  parts there are and what the others hold. An unknown task, step, attempt or part is refused, and
  so is a task of another repository. A record that is missing, unreadable or in conflict is said
  to be so. The Desk's text tells the Desk to use `step_evidence` for such a question, and that a
  passing check or a recorded call does not show what was tried. Tests: a passing check beside a
  claim that nothing checked; an interrupted attempt with two starts; a review of an earlier
  attempt never offered for a later one; a check begun from another commit marked; a secret put in
  a call's arguments and a check's output absent from every part; and an answer longer than one
  part. Update `docs/salon/manual/server.md`, and add `step_evidence` to the list of tools that are
  not scored under "Commands" in `docs/salon/manual/evals.md`.
- [ ] [[c]] {after b; large} **Open the evidence from the reply.** salon records in the Desk's
  conversation log which starts `step_evidence` gave during a turn, as references of repository
  key, checkout, task, log identity, step and `StepStarted` number. The reply shows a button for
  each, made from the record and never from the reply's words. The button opens the evidence in the
  page's reading dialog, drawn from the reader of `SAL-PL-57b`, and closing returns focus to the
  button. The dialog, which `SAL-PL-57d` uses, says when the log was replaced or cannot be read,
  and shows no other attempt in place of the one named. A session that was given evidence is marked
  with its checkout, as a session told of a quoted passage is, so another checkout holding the key
  sees neither the replies, proposals, forks nor evidence. The step changes `src/Salon.Core`,
  `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI`. Tests: the links after a restart and
  after a further attempt, a key reused by a clone, and a reply whose words name a task it never
  read. Where the buttons stand follows "Where each thing is read and answered" in
  `docs/salon/styles/layout.md`; the step updates that rule, `docs/salon/manual/server.md` and, under
  a new heading `Follow a claim to its evidence`, `docs/salon/manual/page.md`.
- [ ] [[d]] {after c; small} **Evidence beside an account quotation.** An `account of` quotation of a
  waiting landing gets an "Evidence" button in the right-hand column, on the plan and on the gate's
  step (`GateQuoteList`, `src/Salon.Host`). The button opens the dialog of `SAL-PL-57c` on the
  origins the resolver of `SAL-PL-57a` gives, one for each task, with no agent turn and no change
  of selection. A quotation of another kind has no button. Where no attempt can be told, the dialog
  says why. Tests: a paused Desk, a read-only server and a step built by two tasks. Keep "What the
  person reads or starts stays on the page" in `docs/salon/styles/layout.md`. Update that file and
  `docs/salon/manual/page.md`.
- [ ] [[e]] {after d} **Keep the landing beside the reply.** After a question about a
  quotation is sent, the selection stays and the command bar's panel is open on the repository's
  Desk, names the Desk as listener, and shows the question, the reply and the evidence buttons of
  `SAL-PL-57c`. The panel offers a way back to the selection's own listener, and a change of
  selection turns the bar back too. A line typed while the bar is held on the Desk goes to the
  Desk. An ordinary draft written before is not in that box, and is there again when the bar turns
  back. At 640 pixels and below, the panel stays open after Send and closing the panel shows the
  landing. A send that is refused behaves as today. The step changes `src/Salon.UI` and
  `src/Salon.Mock`. Tests through the shared interaction: the selection and both drafts after Send,
  the way back, and a line sent while held. Follow "The command bar" and "Width" in
  `docs/salon/styles/layout.md`, and change "The command bar" there to say when the bar is held on
  the Desk. Update `docs/salon/manual/page.md`, "Ask about a landing".
- [ ] [[f]] {after b} **Eval cases that check the reply's words.** A Desk eval case can say words
  that the reply must hold and words that the reply must not hold, and can give a question about a
  quotation as salon words one, in `src/Salon.Eval`. The probe judges those words on the Desk's
  reply as well as the calls. The words for the reply are expectations of their own, with names
  apart from `expect.says`, which stays about what a call was given. Add small cases: a passing check with an untried keyboard, where the
  reply says unverified; a claim the records bear out; missing evidence; and a review of an earlier
  attempt only. First-tier tests in `tests/Salon.Eval.Tests` catch a case that passes although a
  required word is absent or a refused word is there; the tests spend nothing. Update
  `docs/salon/manual/evals.md` and `src/Salon.Eval/Cases/README.md`.
- [ ] [[g]] {after e, f} **Walk from a claim to its evidence.** Extend a mock scene in
  `src/Salon.Mock` with an account that claims the checks passed and the keyboard was tried, and
  with evidence that bears out only the first. Walk asking, reading the reply, opening the evidence
  and returning, in the plane and the list, at desktop width and below 640 pixels, and by keyboard.
  Mend what gets in the way. A test in `tests/Salon.Host.Tests` runs the real path with the actual
  plan and task logs and a capturing provider: ask, call `step_evidence`, restart, and open the
  same start from the reply. The task's final message holds what was seen, what was not, and how
  many times the person had to copy an id, restate the subject or hunt for a source.
- [ ] [[h]] {after g; gate} **Follow a claim to its evidence.** The person judges whether the journey
  tells a passing check from an untested claim and keeps the landing in reach.
  - Read: `docs/salon/manual/page.md`, "Follow a claim to its evidence"
  - Read: `docs/salon/manual/page.md`, "Ask about a landing"
  - Read: account of SAL-PL-57g
  - Read: account of SAL-PL-57f
- [ ] [[j]] {after h; human} **Run the new Desk eval cases.** Run the cases of `SAL-PL-57f` as
  `docs/salon/manual/evals.md` says, and read the replies of any that fail. Each run spends tokens.

## Verification

First-tier tests cover references, access, restarts and replaced logs, with the simulated
repository and real task and plan logs. No new process test or live provider is in a step. A mock
scene shows the page and cannot show what the Desk was given, so `SAL-PL-57g` tests the real path
too. The quality of the Desk's answer is judged only by the eval cases, apart from the tests; word
matching can fail a good answer and pass a poor one.
