# A gate shows what it asks and offers choices

At a plan's gate the person reads, in that one place, what the gate asks them to read, and
decides what it asks by choices. The person, 2026-12-14, of SAL-PL-29n: "Optimally, a gate
which has a 'please read' note presents said information to the user in that one spot, and the
decisions offerred should really be through our choice flow." And, of the plan that answers
it: "Yes please."

No work of a plan is built on a choice the person has not made. The person, 2026-12-14: "It is
only when a plan's questions are answered that the work should begin." A gate asks only what
could not be asked when the plan was written, and no step that depends on the answer runs
before the gate.

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/design.md

## What is there already

- **The gate today.** `PlanCommands.razor` shows a reached gate as its line, the carried
  checks and Approve, Send back and Discard. `salon plan show` (`PlanCheck.cs`) prints the
  line, the path of `landing-<gate>.diff` and the decide commands. Neither quotes anything the
  line names. SAL-PL-29n named a passage of another plan and asked for ticks by hand; the
  passage was listed in the owner's last message, not at the gate.
- **The landing.** `PlanScheduler` finds the reached gate and `PlanBranches` records
  `LandingChecked`. `PlanLandings` carries out approve, send back and discard. Approving
  writes the gate's tick in a commit on the plan's branch and merges it. `PlanView` gives the
  page its `PlanLandingView` from the plan's log (`PlanRun.cs`).
- **Gate lines.** `Plans.cs` reads indented lines beneath a step as part of the step's text.
- **Choices.** `choose` records a fork in the asking task's log. `ForkOption` and
  `QuestionThread` (`Questions.cs`) take one option, of 2 to 6. `ChooseWidget` and
  `ChooseView.razor` draw it.
- **Entries in a plan.** `PlanQuestions.cs` reads `Choice N of <task>` and
  `Question N of <task>` entries, where `<task>` is a task's address. `PlanQuestions.Move`
  places an entry that it moves at the end of the entry's new section.
- **Ticks.** `Plans.Tick` ticks a step written `[[x]]`. A plan without an address writes
  `- [ ] R9.` or `- [ ] **A1**`, which it does not read. `salon plan finish`
  (`PlanFinishing.cs`) moves only plans with an address.
- **The owner.** Its tools and what it is told of are listed in `Owner.cs`. It is told of a
  landing that was approved and of one sent back. A ready step is held for one owner turn,
  for its brief (SAL-CN-12).
- **The plan's texts.** `plan.md` tells a planner what a gate is, and `review-plan.md` lists
  what a plan's reviewer checks. Neither says anything of a decision asked at a gate.

## Decided

- **What is read is shown at the gate.** The person, 2026-12-14: "a gate which has a 'please
  read' note presents said information to the user in that one spot". The passages and
  findings are quoted there, on the page and in `salon plan show`.
- **Decisions are choices.** The person, 2026-12-14: "the decisions offerred should really be
  through our choice flow". An answer is recorded and folded into the plan's document under
  "Decided".
- **The person ticks nothing by hand.** The request of 2026-12-14: a plan says which steps of
  other plans it does, and the gate offers to tick them "as one choice that can take several
  answers".
- **The texts.** The request of 2026-12-14: the planner and the plan owner are told not to
  write a gate line that sends the person elsewhere to read or to tick.
- **Not this plan.** The request of 2026-12-14: which work may be merged on its review alone,
  and what a task's final gate shows.
- **What a gate still asks.** The request of 2026-12-14: "what the work found, what the person
  can judge only by seeing it, and which steps of other plans to tick. No step that depends on
  such an answer runs before it: it comes after the gate."
- **An answer that means work must change.** The request of 2026-12-14: "the person sends the
  landing back or the owner proposes a change to the steps after it, as today. No new way of
  mending is wanted for this."
- **Words on the page.** The person's rule of 2026-12-14 for every text this plan adds to the
  page: say only what differs this time, and put what is always true in a tip or the manual.
- **Choice 51 of SAL-TK-360: who gathers what a gate shows.** Option a (the person,
  2026-12-14): both. The planner names it in the plan, and the owner adds what the work
  found.
- **Choice 52 of SAL-TK-360: another answer than the plan was written on.** Neither option
  (the person, 2026-12-14): "This is a failure in our planning - we shouldn't be building work
  on ambiguity. It is only when a plan's questions are answered that the work should begin.
  Perhaps we could consider a human choices gate between the planner and reviewer or
  something, so that the planner writes the first draft, sends it off to the gate, the user
  answers and sends it back, second draft and if there are no more open questions it skips
  that gate and goes to the review?" The task 20261214-0114-reviewed, not this plan, holds a
  planning task before its review until the planner's questions are answered. So no gate of a
  plan puts a planner's open choice again, and the request of 2026-12-14 that a gate should do
  so no longer stands.
- **Choice 53 of SAL-TK-360: where the ticks of other plans go.** Option a (the person,
  2026-12-14): in the landing's merge.
- **Choice 54 of SAL-TK-360: approving with a choice unanswered.** Option a in effect (the
  person, 2026-12-14): "we should probably block approval on plans without necessary choices
  made so we don't just automatically pick the recommended option". And the request of the
  same day: "Approve at a gate waits until each of its choices is answered. Ticking none is an
  answer."
- **Choice 55 of SAL-TK-360: answering from the terminal.** Option a (the person,
  2026-12-14): a new command, `salon plan answer`.

## The author's choices

- **What a gate's lines say.** Indented lines beneath a gate step, of four kinds:
  `- Read:`, `- Does:`, `- Choose:`, and beneath a `Choose:` its options and its `- Why:`.
  SAL-PL-30a defines them. They are approved with the plan, and salon quotes them without a
  model turn.
- **A recommended option has a reason.** `Questions.Fork` refuses an elevated option without
  one, and a `Choose:` line is held to the same rules as `choose`.
- **How a step that runs too early is found.** `salon plan check` reads `after`, so it refuses
  a step that waits on a step named by a `Does:` line and does not come after the gate
  (SAL-PL-30a). What a `Choose:` answer changes is said only in the steps' words, which code
  cannot judge, so the plan's reviewer is told to check every step that does not come after
  the gate (SAL-PL-30j). A line beneath each `Choose:` naming the steps that wait was not
  chosen: a planner who misses a dependency would leave the step off that line too.
- **The owner's choices have no such check.** The owner adds them when the gate is reached,
  and no reviewer reads them. The tool's text holds the owner to what the work found (SAL-PL-30h).
- **What an answer does.** It is kept in the plan's log, written under "Decided" by the
  approved landing, and told to the owner with the approval or the send-back, so that the
  owner can brief the steps after the gate or propose a change to them. Salon starts no mend
  for an answer.
- **A gate shown again keeps its answers.** An answered choice is not asked again, and its
  answer may be changed until the gate is decided, on the page as with `salon plan answer`.
  A rejected landing's answers are not kept for the next one, because the work they were about is discarded.
- **Plans already written with a choice open** are left as they are. No gate offers their
  "Open" entries.
- **The other task.** No step waits on the task 20261214-0114-reviewed, because no step uses
  its code.
- **Where it is kept.** In the plan's log, so that the page and `salon plan show` read the
  same words. They are quoted from the commit whose checks passed.
- **A plan done by hand is left where it is.** Salon does not offer to move a plan without an
  address to `done/`. The option that would tick its last open step says so.
- **Which steps may be ticked.** Steps of a plan without an address, and of a plan that is
  not approved. An approved plan ticks its own steps from its log.
- **Task gates.** The same should follow for a task's final gate, in a later plan. The gate
  SAL-PL-30k asks whether to plan it.
- **What this answers of R4** of `desk_and_dogfooding_plan.md`. A plan gate now has a use
  when approvals are given unread: it puts the text in front of the person and will not pass
  until its choices are answered. It does not say which work may be merged on its review
  alone, whether the text is read, or what a task's gate is for.
- **The budget.** Estimates in weighted tokens, from the task costs in
  `docs/salon/plan-runs/SAL-PL-27` and `SAL-PL-29`. Raw tokens could not be derived: the
  task logs could not be read from the planning step. SAL-PL-30a 350,000; SAL-PL-30b
  800,000; SAL-PL-30c 450,000; SAL-PL-30d 650,000; SAL-PL-30e 500,000; SAL-PL-30f 500,000;
  SAL-PL-30g 300,000; SAL-PL-30h 700,000; SAL-PL-30j 200,000; the owner 250,000. About 4.7
  million in all.

## Open

Nothing.

## Steps

- [ ] [[a]] **A gate's lines are read.** `Salon.Core` reads what a gate step asks from the
  indented lines beneath it, in a new `src/Salon.Core/GateLines.cs` used by `Plans.cs`. The
  forms are: ``- Read: `<path>`, <heading in quotes, or the id of a list item>``;
  `- Read: account of <step address>`; ``- Read: added lines holding `<words>` ``;
  ``- Does: <step address>`` or ``- Does: <id>, <id> of `<path>` ``; `- Choose: <question>`
  with 2 to 6 indented lines `- a) <label> | <what it leads to> | <cost to undo>`, where
  `(recommended)` after the letter marks at most one option. A `Choose:` with a marked option
  has one more indented line, `- Why: <reason>`, which is the reason `Questions.Fork` asks of
  an elevated option. Reading a plan refuses, naming the line: one of these beneath a step
  that is not a gate, a form that cannot be read, a `Choose:` that the rules of
  `Questions.cs` refuse (a marked option without a `Why:`, and a `Why:` without a marked
  option, among them), and a `Does:` step that does not exist, that is ticked, or that is of
  an approved plan. The plan check also refuses a step that waits on a step named by a gate's
  `Does:` line, or on the whole plan of the named step, and does not come after the gate: the
  tick the waiting step needs is made only when the person answers at the gate. A plan without
  these lines reads as it does today. SAL-CN-7 and SAL-CN-10 in `docs/salon/concepts/` say
  what the lines are and what the check refuses. The step updates section 2, point 8 of
  `docs/salon/design.md`, which says how a step's indented lines are read, to say that these
  lines beneath a gate carry structure of their own. Tests feed plan texts and check each
  refusal and what is read.

- [ ] [[b]] {after a; large} **A gate quotes what it names.** When a landing's checks pass,
  `Salon.Engine` quotes each `Read:` line of the gate from the commit that passed: the named
  section or list item with its indented lines, what the author of the named step said at the
  end of the step's task, or the lines the landing adds that hold the words. Salon records the
  quotations in the plan's log as a new event in `src/Salon.Core/PlanRun.cs`, with a size
  limit, and a quotation that is cut says so. A reference that finds nothing is recorded and
  shown as not found, never left out. `PlanLandingView` (`PlanView.cs`) carries the
  quotations and `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) prints them under the gate.
  SAL-CN-10 says so. Tests on the simulated repository reach a gate and read what
  `salon plan show` prints, including after the branch moves and the gate is shown again.

- [ ] [[c]] {after b} **The page shows what to read.** The landing section of
  `src/Salon.UI/Components/PlanCommands.razor` shows each quotation of `PlanLandingView` under
  a heading that names the quotation's source and says nothing more, with markdown drawn as
  long text is, and a long quotation folded. `src/Salon.Mock/Scenes.cs` gains a scene
  `gate-asks` with a gate that has two quotations, one not found. `docs/salon/manual/page.md`
  says what a gate shows and lists the scene. A test checks that the page shows the quoted
  text at the gate. The step looks at the scene with `look`, light and dark, and at a narrow
  width.

- [ ] [[d]] {after b} **A gate's choices are answered.** The gate that SAL-PL-30b records also
  holds every `Choose:` line of the gate as a choice, numbered in the order written. An answer
  is an option's letter, words, or both. Answers are new events of the plan's log, taken by a
  new function of `PlanLandings.cs`, and may be changed until the gate is decided.
  `salon plan answer <plan> <number> <letter or words>` gives an answer, and `salon plan show`
  prints each choice, the choice's number and the answer. Approve is refused while a choice
  has no answer, and the refusal names the unanswered numbers. Send back and reject are not
  refused. On approve, each answer is written into the landing's commit as a list item under
  "Decided" headed `**Choice N of <gate address>: <question>**`, by a new function in
  `PlanQuestions.cs` that places the item as `PlanQuestions.Move` places an entry. A gate
  shown again keeps the answers already given, and a rejected landing's answers are not kept.
  In `src/Salon.Core/Owner.cs`, what the owner is told of an approved landing, and of a
  landing sent back, quotes the answers. SAL-CN-10, SAL-CN-7, SAL-CN-12 and
  `docs/salon/manual/commands.md` say so, the manual with `salon plan answer` and when approve
  is refused. Tests on the simulated repository check what approve says with a choice
  unanswered, what the plan's document holds after an approval, and what `salon plan show`
  prints after a gate is shown again.

- [ ] [[e]] {after c, d} **The page offers the choices.** The landing section of
  `PlanCommands.razor` draws each choice of the gate with the widgets of `QuestionWidgets.cs`
  and `ChooseView.razor`, with no way to withdraw a choice, and sends an answer through
  `IPlanMoves`, carried out by `src/Salon.Host/PlanMoves.cs` with the function SAL-PL-30d
  defines. An answered choice of a gate can be changed on the page until the gate is decided:
  `ChooseView.razor` today shows the Choose buttons and "Something else" only while a choice
  is open, so the step shows both for an answered choice of a gate as well, and a choice of a
  task stays as it is. Approve is disabled while a choice is unanswered, under a short label
  such as "2 choices to answer", with what is always true in a tip, as "Words on the page"
  under "Decided" asks. Send back stays as today. The scene `gate-asks` gains a choice with a
  recommended option and a choice without one. `docs/salon/manual/page.md` says so. Tests
  answer on the page, change an answer, and check what the page then shows and offers. The
  step looks at the scene with `look`.

- [ ] [[f]] {after d} **The gate offers other plans' ticks.** A gate with `Does:` lines holds
  one choice that takes several answers, or none, with an option for every step named,
  however many there are. Each option quotes the named step's line, and says where the named
  step is the last open step of a plan without an address. `salon plan answer` takes several
  letters, or `none`. Approve is refused while the choice of ticks is unanswered, and `none`
  is an answer. On approve, `PlanLandings.cs` commits the picked ticks to the other plans'
  documents on the plan's branch, in a commit of their own, merged with the landing. A step
  written `- [ ] R9.` or `- [ ] **A1**` is found by that id; a new function in `Salon.Core`
  ticks the step, and nothing else in the file changes. A step ticked meanwhile, or no longer
  found, is said in the output and does not stop the landing. SAL-CN-10, SAL-CN-8 and
  `docs/salon/manual/commands.md` say so, the manual with the several letters and `none`.
  Tests on the simulated repository check the documents on the repository's branch after
  approving with some, all and none picked.

- [ ] [[g]] {after e, f; small} **The page ticks several at once.** The choice that
  SAL-PL-30f defines is drawn by `ChooseView.razor` with a box for each option and one button
  that sends the set, an empty set being an answer. A set already sent can be changed on the
  page until the gate is decided, as SAL-PL-30e does for a choice of one option. The words the
  step adds to the page follow "Words on the page" under "Decided". The scene `gate-asks`
  gains such a choice with seven options. `docs/salon/manual/page.md` says so. A test picks
  two boxes and checks the answer the page sends. The step looks at the scene with `look`.

- [ ] [[h]] {after g; large} **The owner adds what the work found.** When a gate's checks
  pass in a plan that has an owner, the owner is told, and is given a tool `show_at_gate` with
  which the owner adds quotations, by the references of SAL-PL-30a, short findings in the
  owner's own words, marked on the page as the owner's, and choices, which are answered as
  SAL-PL-30d defines. The tool's text says that a choice asks only about what the work found
  or what the person can judge only by seeing the work, and never asks something that a step
  not after the gate depends on. The gate is held from being shown for that one owner turn, as
  a ready step is held for its brief: where the turn ends without a call, fails or cannot be
  given, the gate is shown with what the plan's lines name. While the gate is held, the
  repository's branch is not taken into the plan's branch, as for a gate shown: the checks
  have passed, and the taking in waits for the approval. The step updates section 2, point 13
  of `docs/salon/design.md`, which says a landing that passed has its gate shown, to say that
  a plan with an owner shows the gate after the owner's turn and that nothing is taken in
  meanwhile. A test moves the repository's branch while the gate is held and checks that the
  gate is then shown for the commit that passed. The tool is refused for a gate already
  decided. The step changes `src/Salon.Core/Owner.cs`, the owner's tools and
  `PlanScheduler.cs` in `src/Salon.Engine`, `src/Salon.Core/Texts/owner.md` and a new
  `owner-tool-show-at-gate.md`. The mark on the page is drawn in the landing section of
  `src/Salon.UI/Components/PlanCommands.razor`, its words following "Words on the page" under
  "Decided", and the scene `gate-asks` in `src/Salon.Mock/Scenes.cs` gains a finding of the
  owner's. SAL-CN-12, SAL-CN-10 and `docs/salon/manual/page.md` say so. Tests on the
  simulated repository check what `salon plan show` shows after a turn with a call, without
  one and failed. The step looks at the scene with `look`.

- [ ] [[j]] {after h; small} **The texts ask for gates that show.** The texts in
  `src/Salon.Core/Texts/` that tell an agent about gates, `plan.md`, `owner.md`,
  `owner-tool-propose-change.md` and any other that says what a gate's line holds, say: a
  gate's line never sends the person elsewhere to read or to tick; what is to be read is a
  `Read:` line, a decision is a `Choose:` line, and steps of other plans done by the plan are
  a `Does:` line, in the forms SAL-PL-30a defines. `plan.md` also says that a `Choose:` asks
  only what could not be asked when the plan was written, and that every step whose work
  depends on the answer comes after the gate. `review-plan.md` tells a plan's reviewer two
  findings: a step that does not come after a gate and would be built differently by another
  answer to a `Choose:` of that gate, and a `Choose:` whose answer the person could have given
  when the plan was written. The step updates section 3 of `docs/salon/design.md`, whose
  bullets on the `plan` workflow and on SAL-TK-211 say what the planner is told and what the
  reviewer holds a plan to and fails it for, to add the planner's new rule and the two
  findings. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No
  new test.

- [ ] [[k]] {after g, h, j; gate} **The person looks it over.** The person reads what is
  quoted here and answers what is asked here.
  - Read: `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`, "The author's choices"
  - Read: account of SAL-PL-30g
  - Read: account of SAL-PL-30h
  - Choose: Having used this gate, should a task's final gate show and ask in the same way?
    - a) (recommended) Plan it | A later plan brings quotations and choices to task gates. | Low: the plan can be turned down.
    - b) Leave task gates | They stay as they are. | None.
    - Why: An approval given unread is as likely at a task's gate as at a plan's.
