# A gate shows what it asks and offers choices

At a plan's gate the person reads, in that one place, what the gate asks them to read, and
decides what it asks by choices. The person, 2026-12-14, of SAL-PL-29n: "Optimally, a gate
which has a 'please read' note presents said information to the user in that one spot, and the
decisions offerred should really be through our choice flow." And, of the plan that answers
it: "Yes please."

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
  `ChooseView.razor` draw it. Once the task has ended its questions are closed.
- **Entries in a plan.** `PlanQuestions.cs` reads `Choice N of <task>` and
  `Question N of <task>` entries. `PlanQuestions.Move` moves an entry from "Open" to
  "Decided" only where the first reply takes the option the plan was written on and adds no
  words, and to "The author's choices" where such a choice is withdrawn. For another option,
  a reply with words or an open question, `Move` returns the text unchanged.
  `AnsweredOpen.cs` refuses a plan that lists an answered entry as open.
- **Ticks.** `Plans.Tick` ticks a step written `[[x]]`. A plan without an address writes
  `- [ ] R9.` or `- [ ] **A1**`, which it does not read. `salon plan finish`
  (`PlanFinishing.cs`) moves only plans with an address.
- **The owner.** Its tools are listed in `Owner.cs`. A ready step is held for one owner turn,
  for its brief (SAL-CN-12).

## Decided

- **What is read is shown at the gate.** The person, 2026-12-14: "a gate which has a 'please
  read' note presents said information to the user in that one spot". The passages and
  findings are quoted there, on the page and in `salon plan show`.
- **Decisions are choices.** The person, 2026-12-14: "the decisions offerred should really be
  through our choice flow". An answer is recorded as answers are now and folded into the
  plan's document under "Decided".
- **Open choices come back.** The request of 2026-12-14: a choice the plan was written on "is
  put to the person again at the latest by the first gate whose landing holds work that rests
  on it".
- **The person ticks nothing by hand.** The request of 2026-12-14: a plan says which steps of
  other plans it does, and the gate offers to tick them "as one choice that can take several
  answers".
- **The texts.** The request of 2026-12-14: the planner and the plan owner are told not to
  write a gate line that sends the person elsewhere to read or to tick.
- **Not this plan.** The request of 2026-12-14: which work may be merged on its review alone,
  and what a task's final gate shows.

## The author's choices

- **What a gate's lines say.** Indented lines beneath a gate step, of four kinds:
  `- Read:`, `- Does:`, `- Choose:`, and beneath a `Choose:` its options and its `- Why:`.
  SAL-PL-30a defines them. They are approved with the plan, and salon quotes them without a
  model turn.
- **A recommended option has a reason.** `Questions.Fork` refuses an elevated option without
  one, and a `Choose:` line is held to the same rules as `choose`.
- **Which gate puts the open choices.** The first gate the plan reaches puts every entry
  still under "Open" that is written on an option. This is never later than asked, and salon
  need not work out which work rests on which choice.
- **Open questions that are not choices.** The gate shows each with a box for words. The
  answer is recorded and does not hold the landing: the person has Send back for that.
- **Only a choice the plan was written on holds a landing.** The answer to a `Choose:` line
  or to the owner's choice is recorded and folded under "Decided". The landing goes on.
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
  until its questions are answered. It does not say which work may be merged on its review
  alone, whether the text is read, or what a task's gate is for.
- **The budget.** Estimates in weighted tokens, from the task costs in
  `docs/salon/plan-runs/SAL-PL-27` and `SAL-PL-29`. Raw tokens could not be derived: the
  task logs could not be read from the planning step. SAL-PL-30a 350,000; SAL-PL-30b
  800,000; SAL-PL-30c 450,000; SAL-PL-30d 900,000; SAL-PL-30e 700,000; SAL-PL-30f 500,000;
  SAL-PL-30g 300,000; SAL-PL-30h 700,000; SAL-PL-30j 200,000; the owner 250,000. About 5.15
  million in all.

## Open

- **Choice 51 of SAL-TK-360: who gathers what a gate shows.** Written on option a. a) both:
  the plan's line names it and the owner adds what the work found. b) the planner only. c)
  the owner only. SAL-PL-30h waits on this.
- **Choice 52 of SAL-TK-360: another answer than the plan was written on.** Written on
  option a. a) the landing is held until a mend is made. b) it lands and a mend follows.
  SAL-PL-30d waits on this.
- **Choice 53 of SAL-TK-360: where the ticks of other plans go.** Written on option a. a) in
  the landing's own merge. b) in a commit after it. SAL-PL-30f waits on this.
- **Choice 54 of SAL-TK-360: approving with a choice unanswered.** Written on option a. a)
  approve waits for every choice. b) approve goes through. SAL-PL-30d and SAL-PL-30e wait on
  this.
- **Choice 55 of SAL-TK-360: answering from the terminal.** Written on option a. a) a new
  command, `salon plan answer`. b) the page only. SAL-PL-30d waits on this.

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
  an approved plan. A plan without these lines reads as it does today. SAL-CN-7 and SAL-CN-10
  in `docs/salon/concepts/` say what the lines are. The step updates section 2, point 8 of
  `docs/salon/design.md`, which says how a step's indented lines are read, to say that these
  lines beneath a gate carry structure of their own. Tests feed plan texts and check each
  refusal and what is read.

- [ ] [[b]] {after a; large} **A gate quotes what it names.** When a landing's checks pass,
  `Salon.Engine` quotes each `Read:` line of the gate from the commit that passed: the named
  section or list item with its indented lines, what the author of the named step said at the
  end of its task, or the lines the landing adds that hold the words. Salon records the
  quotations in the plan's log as a new event in `src/Salon.Core/PlanRun.cs`, with a size
  limit that says when it cuts. A reference that finds nothing is recorded and shown as not
  found, never left out. `PlanLandingView` (`PlanView.cs`) carries the quotations and
  `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) prints them under the gate. SAL-CN-10
  says so. Tests on the simulated repository reach a gate and read what `salon plan show`
  prints, including after the branch moves and the gate is shown again.

- [ ] [[c]] {after b} **The page shows what to read.** The landing section of
  `src/Salon.UI/Components/PlanCommands.razor` shows each quotation of `PlanLandingView` under
  a heading that names its source, with markdown drawn as long text is, and a long one folded.
  `src/Salon.Mock/Scenes.cs` gains a scene `gate-asks` with a gate that has two quotations,
  one not found. `docs/salon/manual/page.md` says what a gate shows and lists the scene. A
  test checks that the page shows the quoted text at the gate. The step looks at the scene
  with `look`, light and dark, and at a narrow width.

- [ ] [[d]] {after b; large} **A gate's choices are answered.** The gate that SAL-PL-30b
  records also holds choices: every `Choose:` line, and, at the first gate the plan reaches,
  every entry under "Open" of the plan's document that is written on an option, with the
  options read from the asking task's log as `AnsweredOpen.cs` reads it. Open questions that
  are not choices are held too and take words. Answers are new events of the plan's log,
  taken by a new function of `PlanLandings.cs`, and may be changed until the gate is decided.
  `salon plan answer <plan> <number> <letter or words>` gives one and `salon plan show`
  prints each choice, its number and its answer. Approve is refused while a choice has no
  answer. Approve is also refused where an open choice is answered otherwise than the plan was
  written; Send back then carries those answers to the owner in its note, and salon first
  commits them to the plan's document on the plan's branch. On approve the other answers go
  into the landing's commit. Either way each answered entry is moved to "Decided", whatever
  the answer: the step builds in `PlanQuestions.cs` the moves that `PlanQuestions.Move` does
  not make today, for another option, a reply with words and an open question. A `Choose:`
  answer is written under "Decided" as a new entry, `Choice N of <gate address>`. An answered
  choice is not asked again. SAL-CN-10, SAL-CN-7 and `docs/salon/manual/commands.md` say so,
  the manual with `salon plan answer` and when approve is refused. Tests on the simulated
  repository check what each kind of answer does to the document, the branch and what approve
  says.

- [ ] [[e]] {after c, d; large} **The page offers the choices.** The landing section of
  `PlanCommands.razor` draws each choice and open question of the gate with the widgets of
  `QuestionWidgets.cs` and `ChooseView.razor`, and sends an answer through `IPlanMoves`,
  carried out by `src/Salon.Host/PlanMoves.cs` with the function SAL-PL-30d defines. Approve
  is disabled, saying why in a few words, while a choice is unanswered or an open choice is
  answered otherwise than written; Send back then needs no note. The scene `gate-asks` gains
  a choice of each kind. `docs/salon/manual/page.md` says so. Tests answer on the page and
  check what the page then shows and offers. The step looks at the scene with `look`.

- [ ] [[f]] {after d} **The gate offers other plans' ticks.** A gate with `Does:` lines holds
  one choice that takes several answers, or none, with an option for every step named,
  however many there are. The option quotes the step's line, and says where it is the last
  open step of a plan without an address. `salon plan answer` takes several letters, or
  `none`. On approve, `PlanLandings.cs` commits the picked ticks to the other plans'
  documents on the plan's branch, in a commit of their own, merged with the landing. A step
  written `- [ ] R9.` or `- [ ] **A1**` is found by that id; a new function in `Salon.Core`
  ticks it, and nothing else in the file changes. A step ticked meanwhile, or no longer
  found, is said in the output and does not stop the landing. SAL-CN-10, SAL-CN-8 and
  `docs/salon/manual/commands.md` say so, the manual with the several letters and `none`.
  Tests on the simulated repository check the documents on the repository's branch after
  approving with some, all and none picked.

- [ ] [[g]] {after e, f; small} **The page ticks several at once.** The choice that
  SAL-PL-30f defines is drawn by `ChooseView.razor` with a box for each option and one button
  that sends the set, an empty set being an answer. The scene `gate-asks` gains such a choice
  with seven options. `docs/salon/manual/page.md` says so. A test picks two boxes and checks
  the answer the page sends. The step looks at the scene with `look`.

- [ ] [[h]] {after g; large} **The owner adds what the work found.** When a gate's checks
  pass in a plan that has an owner, the owner is told, and is given a tool `show_at_gate` with
  which it adds quotations, by the references of SAL-PL-30a, short findings in its own words,
  marked on the page as the owner's, and choices, which are answered as SAL-PL-30d defines.
  The gate is held from being shown for that one owner turn, as a ready step is held for its
  brief: where the turn ends without a call, fails or cannot be given, the gate is shown with
  what the plan's lines name. While the gate is held, the repository's branch is not taken into
  the plan's branch, as for a gate shown: the checks have passed, and the taking in waits for
  the approval. The step updates section 2, point 13 of `docs/salon/design.md`, which says a
  landing that passed has its gate shown, to say that a plan with an owner shows the gate after
  the owner's turn and that nothing is taken in meanwhile. A test moves the repository's branch
  while the gate is held and checks that the gate is then shown for the commit that passed.
  The tool is refused for a gate already decided. Changes
  `src/Salon.Core/Owner.cs`, the owner's tools and `PlanScheduler.cs` in `src/Salon.Engine`,
  `src/Salon.Core/Texts/owner.md` and a new `owner-tool-show-at-gate.md`. The mark on the
  page is drawn in the landing section of `src/Salon.UI/Components/PlanCommands.razor`, and
  the scene `gate-asks` in `src/Salon.Mock/Scenes.cs` gains a finding of the owner's.
  SAL-CN-12, SAL-CN-10 and `docs/salon/manual/page.md` say so. Tests on the simulated
  repository check what `salon plan show` shows after a turn with a call, without one and
  failed. The step looks at the scene with `look`.

- [ ] [[j]] {after h; small} **The texts ask for gates that show.** The texts in
  `src/Salon.Core/Texts/` that tell an agent about gates, `plan.md`, `owner.md`,
  `owner-tool-propose-change.md` and any other that says what a gate's line holds, say: a
  gate's line never sends the person elsewhere to read or to tick; what is to be read is a
  `Read:` line, a decision is a `Choose:` line, and steps of other plans done by this one are
  a `Does:` line, in the forms SAL-PL-30a defines. The changed texts pass `TextRulesTests` and
  `docs/salon/styles/language.md`. No new test.

- [ ] [[k]] {after g, h, j; gate} **The person looks it over.** The person reads what is
  quoted here and answers what is asked here.
  - Read: `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`, "The author's choices"
  - Read: account of SAL-PL-30g
  - Read: account of SAL-PL-30h
  - Choose: Should a task's final gate show and ask in the same way, in a plan of its own?
    - a) (recommended) Plan it | A later plan brings quotations and choices to task gates. | Low: the plan can be turned down.
    - b) Leave task gates | They stay as they are. | None.
    - Why: An approval given unread is as likely at a task's gate as at a plan's.
