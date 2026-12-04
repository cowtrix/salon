# Answered choices are recorded in the plan by code

A person's reply to a planner's question is recorded in the task's log and nowhere else. This
plan has salon write into the plan's document each reply it can record by itself, send the task
back to the planner for each reply it cannot, and refuse to approve a gate or a plan whose
document is behind the log.

The human, 2026-12-04: "note that this is not the first time this intervention has been needed.
We should review how we fold in feedback to ensure that the status of that choice has been
properly recorded." Then: "Yes, start the fold-in fix through the planner". Of an earlier fault
of the same kind, 2026-12-04: "relying on inference, instead of hard code".

What happened with SAL-PL-11, SAL-PL-12 and SAL-PL-13 is in
`docs/salon/tasks/20261204-0115-answers-not-folded-in/summary.md`.

Territory: src/**, tests/**

## What is there already

- `Questions` (`Salon.Core/Questions.cs`) holds the rules. `QuestionPut` is `QuestionAsked` or
  `ChoicesOffered`, and its number is the event's. `ChoicesOffered` has `Options`, `Elevated`
  and `ProceedsMeanwhile`. `Questions.Blocks` is false only for a choice with
  `ProceedsMeanwhile`. `Questions.Fork` refuses `meanwhile` with no elevated option.
- `TaskState.Questions` and `TaskState.Answers` keep what was put, and the `QuestionReplied`
  and `QuestionWithdrawn` events. `TaskState.Threads` joins them. `ReplyRefusal` lets a first
  reply take an option, in words or not, and a later reply follow up in words. A question of a
  finished task takes no reply.
- `Driver.AnswerAsync` appends the reply or withdrawal and touches no file. It drives the task
  on only where the task waited on answers and now waits on none. It holds the task, so a reply
  is refused while a process drives the task.
- An author's attempt that ends with a blocking question open commits what it wrote on the
  task's branch, and finishes as `Asking`.
- `StepTools.Put` records a question, and answers the call "Put to the person as choice <n>."
  or "… question <n>.", with no word on how the document is to list it.
- `PromptBuilder` gives a later attempt of the asking step `answers.md` with the threads, and
  gives each Verify step `asked.md` with them. `answers.md` tells the planner to write each
  answer under "Decided". `plan.md` says "Open" is what is still undecided, each with what it
  holds up. `review-plan.md` has the reviewer check that each answer is under "Decided". No
  text gives an entry a form.
- `Driver.DecideAsync` approves an open gate with no look at the task's questions.
  `Driver.SendBackAsync` appends `GateSentBack` with a note, to the last authoring step before
  the gate.
- `Plans.Read` reads steps, `Territory:` and `Budget:`. Nothing in `Plans` reads "Decided" or
  "Open". `Plans.Report` is the `plans` check, which `CheckRuns` (`PlanBranches.cs`) runs with
  the plan the task writes.
- `PlanCheck.Run` (`salon plan check`) reads plan documents and plan logs, and no task's
  questions. `PlanApprovals.Approve` (`PlanLog.cs`) refuses by `PlanRuns.Refusals` and
  uncommitted changes. `salon plan approve` and the page's `PlanMoves` both reach
  `PlanApprovals.AsWritten`. `salon plan approve` does not run `salon plan check`.
- A task's log is `events.jsonl` in its folder. `docs/salon/.gitignore` leaves it out of git,
  so only the machine that ran the task has it. `TaskArchive` reads it, and `TaskIdOf` finds a
  task by its address.
- `DecideCommands.razor`, used by `TaskDetail.razor` and `World/WorldColumn.razor`, shows
  Approve, Send back and Reject… for a task's gate.

## Decided

- 2026-12-04, the person: "note that this is not the first time this intervention has been
  needed. We should review how we fold in feedback to ensure that the status of that choice has
  been properly recorded."
- 2026-12-04, the person: "Yes, start the fold-in fix through the planner".
- 2026-12-04, the person, of an earlier fault of the same kind: "relying on inference, instead
  of hard code".
- 2026-12-04, the request: "a plan by which a person's answer to a planner's choice is recorded
  in the plan's document by code, so that no plan is approved whose document still lists an
  answered choice as open." The request says the plan "should prefer that salon writes the
  record itself, from the reply and the choice as logged, over asking the planner to do it."
- 2026-12-04, the request: "Name for each step the files it changes, and order steps that change
  the same files, across plans too: SAL-PL-9, SAL-PL-11 and SAL-PL-12 are approved and running,
  and SAL-PL-13 is written and not yet approved. SAL-PL-11e changes `plan.md` and
  `review-plan.md`."
- 2026-12-04, the request: "The territory is `src/**, tests/**`."

## The author's choices

The steps are written on option a of choices 61, 62 and 63, listed under "Open".

- **Entries are keyed by the task and the number**, since numbers are a task's own and a
  rewritten plan may still hold an entry of an earlier task. The rest of the form is choice 63.
- **Salon writes the record itself in two cases**: the first reply takes the option the plan was
  written on and has no words, or a choice the plan was written on is withdrawn. Every other
  reply is the planner's to fold in, since code cannot tell what words change. This rests on the
  write-up's first idea and on the request's preference for code.
- **A withdrawn choice goes under "The author's choices"**, since the planner elevated the
  option and `answers.md` has a withdrawn question decided by the author.
- **What is in the plan is told from the log alone.** A reply or withdrawal is in the plan once
  salon has recorded that it wrote it, or once an attempt of the author that began after it has
  succeeded. The `plans` check holds that such an attempt wrote it down. The page therefore needs
  no document to say why a gate cannot be approved.
- **The `plans` check holds the planner to the form**: for the writing task, each answered
  question has an entry under "Decided" and none under "Open", and each unanswered choice the
  plan was written on has an entry under "Open". A task that asked before this lands is told the
  form by the refusal.
- **A choice nobody answered stays approvable**, at the gate and as a plan, as now. The request
  is about answered ones.
- **`salon plan check` and `salon plan approve` read the log of the task an "Open" entry names.**
  Where the log is not on the machine, nothing is refused: the gate has already held the
  document to the log where the task ran. A plan written in the old prose is not refused.
- **The page's Approve of a plan shows nothing new beforehand.** A refusal is shown when it is
  pressed, as the approval's other refusals reach the page through the same call.
- **The steps wait on SAL-PL-13**, which changes `Driver.cs`, `StepTools.cs`, `Events.cs` and
  the commit contract, as the request asks for steps that share files. SAL-PL-14 therefore
  cannot finish unless SAL-PL-13 is approved or these `after` marks are changed.
- **`docs/salon/design.md` is brought in line after the plan is carried out.**

## Open

- **Choice 61 of SAL-TK-141: when a reply before the gate is recorded.** Written on option a.
  As soon as it is made, rather than only at the gate. Holds up SAL-PL-14c.
- **Choice 62 of SAL-TK-141: when a reply salon cannot record sends the task back.** Written on
  option a. Once no choice the plan was written on is left unanswered, rather than at the first
  such reply or only by hand. Holds up SAL-PL-14c.
- **Choice 63 of SAL-TK-141: the words and the form.** Written on option a. The words under "The
  words". Holds up SAL-PL-14a, SAL-PL-14c, SAL-PL-14d and SAL-PL-14e.

## The words

These stand on choice 63. `N` is the question's number and `n` the task's.

An entry under "Open", for a choice the plan was written on:

> - **Choice N of SAL-TK-n: <title>.** Written on option a. <what it holds up>

A question, or a choice that blocks, is headed "Question N of …" or "Choice N of …" and has no
"Written on".

What salon writes under "Decided":

> - **Choice N of SAL-TK-n: <title>.** Option a (<person>, <date>): "<the option's label>". Leads
>   to: <what it leads to>

What salon writes under "The author's choices" for a withdrawal:

> - **Choice N of SAL-TK-n: <title>.** Option a, as written; withdrawn by <person>, <date>.

An "Open" that salon leaves empty reads "Nothing."

The commit, of a new kind `record`:

> salon: [SAL-TK-n SAL-PL-m record] choice N, option a

The refusal to approve a task's gate:

> Not approved: question N has a reply that is not in the plan. To send the work back now: salon
> decide <task> revise --reason "..."

On the page, in place of the gate's Approve: "Answers not in the plan".

In `plan.md`, after the bullet on "Open":

> A question or choice you put to the person has an entry headed
> `**Choice N of <task>: <title>.**` or `**Question N of <task>: <title>.**`: under "Open" while
> unanswered, saying `Written on option a.` where you wrote the plan on it, and under "Decided"
> once answered. Salon moves an entry itself where the person takes that option and adds nothing.

In `answers.md`, in place of the two sentences that begin "Write each answer" and "Where the
person took":

> Leave what salon has already put under "Decided". Write each other answer there under its
> heading, quoting the person's words and giving the date, and take its entry out of "Open".
> Where the person took an option, record the option and any words they added.

## Steps

- [x] [[a]] {by SAL-TK-143} **Questions have a form in a plan.** A new file in `Salon.Core`,
  `PlanQuestions.cs`, reads the entries headed as under "The words" in the "Decided", "The
  author's choices" and "Open" sections of a plan's document, each entry running over the
  indented lines beneath its first and none read inside a fenced block. SAL-PL-14a defines
  there a function that, given a document, a task's address and a `QuestionThread`, gives the
  document with the thread's entry moved from "Open": to "Decided" for a first reply that takes
  the elevated option of a `ChoicesOffered` with `ProceedsMeanwhile` and has no words, and to
  "The author's choices" for such a choice withdrawn. The moved entry is written as under "The
  words", with the title kept, the label and what it leads to from the log, and the person and
  date from the event. An "Open" left with no entry and no other text reads "Nothing.". The
  document is given back unchanged for any other reply, and where "Open" has no entry for the
  thread that says the elevated option's letter. SAL-PL-14a also defines there the refusals of a
  document against a task's threads: an answered question with an entry under "Open"; an
  answered question with no entry under "Decided"; a withdrawn choice the plan was written on
  with an entry under "Open"; and an unanswered, unwithdrawn choice the plan was written on with
  no entry under "Open" saying the elevated option. Each refusal names the question and gives
  the line to write. Changes only new files in `src/Salon.Core/` and `tests/Salon.Core.Tests/`. Tests cover
  each move, each case left unchanged, each refusal, line endings kept, and an entry inside a
  fenced block.
- [x] [[b]] {after a, SAL-PL-9b, SAL-PL-11f, SAL-PL-12d, SAL-PL-13b; by SAL-TK-189} **The checks refuse stale plans.** They refuse a plan behind its log. The `plans` check of a task that writes a plan is given the task's threads, and `Plans.Report` fails with each refusal that SAL-PL-14a defines. `salon plan check` and `PlanApprovals.Approve` refuse a plan that has an entry under "Open" whose named task's log holds a reply to the named question, naming the plan, the question and the task. `salon plan approve` and the page's approval thereby refuse the same, with nothing changed. Where the named task or its log is not on the machine, nothing is refused for the entry. A new file in `Salon.Engine` reads the logs through `TaskArchive`. Changes that new file, `src/Salon.Core/Plans.cs`, `src/Salon.Engine/PlanBranches.cs`, `Driver.cs`, `PlanLog.cs` and `src/Salon.Cli/PlanCheck.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` cover the check of a planning task that leaves an answered question under "Open", `salon plan check` and `salon plan approve` refusing such a plan, an approval that goes through with an unanswered choice under "Open", and one that goes through where the log is gone. Tests that run a planning task with questions write documents in the form.
<<<<<<< 61d9eb0202a6ee8b28bf61a48b12503741414f72
- [x] [[c]] {after b, SAL-PL-13c; by SAL-TK-191; large} **Salon records replies.** It holds the gate too. For a task that writes a plan, `Driver` writes each reply or withdrawal that SAL-PL-14a can move into the plan's document on the task's branch, commits it with a message of a new kind `record` added to the `CommitKind` that SAL-PL-13a defines, and appends a new event naming the question and the commit, which `TaskState` takes as the branch's head. `Driver` does so within `AnswerAsync`, whatever state the task stands in, where the document is committed on the branch, and again before a gate opens and before one is approved, for anything an earlier try left. `Salon.Core` says from the log which replies and withdrawals are not in the plan: those with no such event and no attempt of the author that began after them and succeeded. `DecideAsync` refuses to approve a gate while any is not in the plan, with the words under "The words", and records no decision; rejecting and sending back stay allowed. While the task stands at its gate, or is about to open it, with a reply not in the plan and no choice the plan was written on left unanswered and unwithdrawn, `Driver` appends `GateSentBack` to the authoring step, by the person who replied, with a note that lists each such question and reply, and drives the task on; no gate is opened first. A reply that salon cannot commit, because the branch was moved or the repository fails, stays recorded in the log, and the gate's approval is refused with the reason. A task that writes no plan behaves as now. Changes `src/Salon.Core/Events.cs`, `TaskState.cs`, `Questions.cs`, `Planner.cs` where the gate needs it, the commit message files of `src/Salon.SourceControl.Abstractions/`, `src/Salon.Engine/Driver.cs` and `src/Salon.Cli/TaskLauncher.cs` where a reply that now drives the task needs it. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` cover a bare reply at the gate that is committed and then approved; replies made while the task waits on another answer, and while it is escalated; a withdrawal; another option, and the written option with words, each sent back once the last choice is answered and not before; a follow-up in words at a gate; an approval refused; a commit that fails; a resumed task; and a reply to a task that writes no plan.
- [ ] [[d]] {after b, SAL-PL-9c, SAL-PL-11e, SAL-PL-13c; small} **The planner is told.** It is told the form. The answer `StepTools.Put` gives to `ask` and `choose` names the question's number and the task's address and gives the heading of the entry, with "Written on option <letter>." for a choice put with `meanwhile`. `plan.md` and `answers.md` hold the words under "The words". `asked.md` and `review-plan.md` say that an answered question may have been put under "Decided" by salon from the log, and `review-plan.md` has such an entry held to the log and not failed for quoting no words of the person's. Changes `src/Salon.Engine/StepTools.cs` and `src/Salon.Core/Texts/plan.md`, `answers.md`, `asked.md` and `review-plan.md`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` hold the words and the tool's answer for a question, a blocking choice and a choice put with `meanwhile`.
=======
- [ ] [[c]] {after b, SAL-PL-13c; large} **Salon records replies.** It holds the gate too. For a task that writes a plan, `Driver` writes each reply or withdrawal that SAL-PL-14a can move into the plan's document on the task's branch, commits it with a message of a new kind `record` added to the `CommitKind` that SAL-PL-13a defines, and appends a new event naming the question and the commit, which `TaskState` takes as the branch's head. `Driver` does so within `AnswerAsync`, whatever state the task stands in, where the document is committed on the branch, and again before a gate opens and before one is approved, for anything an earlier try left. `Salon.Core` says from the log which replies and withdrawals are not in the plan: those with no such event and no attempt of the author that began after them and succeeded. `DecideAsync` refuses to approve a gate while any is not in the plan, with the words under "The words", and records no decision; rejecting and sending back stay allowed. While the task stands at its gate, or is about to open it, with a reply not in the plan and no choice the plan was written on left unanswered and unwithdrawn, `Driver` appends `GateSentBack` to the authoring step, by the person who replied, with a note that lists each such question and reply, and drives the task on; no gate is opened first. A reply that salon cannot commit, because the branch was moved or the repository fails, stays recorded in the log, and the gate's approval is refused with the reason. A task that writes no plan behaves as now. Changes `src/Salon.Core/Events.cs`, `TaskState.cs`, `Questions.cs`, `Planner.cs` where the gate needs it, the commit message files of `src/Salon.SourceControl.Abstractions/`, `src/Salon.Engine/Driver.cs` and `src/Salon.Cli/TaskLauncher.cs` where a reply that now drives the task needs it. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` cover a bare reply at the gate that is committed and then approved; replies made while the task waits on another answer, and while it is escalated; a withdrawal; another option, and the written option with words, each sent back once the last choice is answered and not before; a follow-up in words at a gate; an approval refused; a commit that fails; a resumed task; and a reply to a task that writes no plan.
- [x] [[d]] {after b, SAL-PL-9c, SAL-PL-11e, SAL-PL-13c; by SAL-TK-192; small} **The planner is told.** It is told the form. The answer `StepTools.Put` gives to `ask` and `choose` names the question's number and the task's address and gives the heading of the entry, with "Written on option <letter>." for a choice put with `meanwhile`. `plan.md` and `answers.md` hold the words under "The words". `asked.md` and `review-plan.md` say that an answered question may have been put under "Decided" by salon from the log, and `review-plan.md` has such an entry held to the log and not failed for quoting no words of the person's. Changes `src/Salon.Engine/StepTools.cs` and `src/Salon.Core/Texts/plan.md`, `answers.md`, `asked.md` and `review-plan.md`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests` hold the words and the tool's answer for a question, a blocking choice and a choice put with `meanwhile`.
>>>>>>> 7f347cd42aede465b8ffd3660ad49338116689a4
- [ ] [[e]] {after c, SAL-PL-9d, SAL-PL-12e; small} **The page says why a gate waits.**
  `TaskView` carries which questions of a task that writes a plan have a reply not in the plan,
  using what SAL-PL-14c defines. `DecideCommands` then shows "Answers not in the plan" in place
  of Approve, with the question numbers as a tip, and keeps Send back and Reject…. A scene of
  `serve --mock` shows such a gate. Changes `src/Salon.Core/TaskView.cs`,
  `src/Salon.UI/Components/DecideCommands.razor`, `TaskDetail.razor` and
  `src/Salon.UI/World/WorldColumn.razor` as far as passing the questions needs, and
  `src/Salon.Mock/`. Tests in `Salon.UI.Tests` cover the gate with and without such a reply.
- [ ] [[f]] {after a, b, c, d, e; gate} **Landing.** Replies to a planner's questions reach the
  plan's document by code, and the person looks at it.
