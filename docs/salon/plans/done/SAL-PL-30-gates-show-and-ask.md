# A gate shows what it asks, and work waits on choices

At a plan's gate the person reads, in that one place, what the gate asks them to read, and
decides what it asks by choices. The person, 2026-12-14, of SAL-PL-29n: "Optimally, a gate
which has a 'please read' note presents said information to the user in that one spot, and the
decisions offerred should really be through our choice flow." And, of the plan that answers
it: "Yes please."

No work of a plan is built on a choice the person has not made. A choice is a node of the
plan's graph, as a step is, and code holds the rule. The person, 2026-12-14: "If choices (like
steps) can participate in our dependency tree, then we can statically prove the plan to be
whole."

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/design.md

## What is there already

- **The graph.** `Plans.Read` (`Plans.cs`) reads each checkbox line as a `PlanStep` with a
  letter and `After`, and joins the indented lines beneath into the step's text.
  `PlanDocument.WaitsOn` gives what a step waits on in its own plan; the last gate waits on
  every step that salon runs. `Plans.Check` refuses an unknown or dropped step and a circle.
  `Plans.CheckTogether` does the same across plans, and refuses a wait on a step that no gate
  of its plan lands.
- **The scheduler.** `PlanSchedule.Ready` (`PlanRun.cs`) starts a step whose waits are ticked
  on the plan's branch, and nothing while a gate is reached. `PlanScheduler.cs` writes what a
  step's task is told: the step's text, its address and the plan's document.
- **The gate today.** `PlanCommands.razor` shows a reached gate as its line, the carried
  checks and Approve, Send back and Discard. `salon plan show` (`PlanCheck.cs`) prints the
  line, the path of `landing-<gate>.diff` and the decide commands. Neither quotes anything the
  line names. SAL-PL-29n named a passage of another plan and asked for ticks by hand.
- **The landing.** `PlanBranches` records `LandingChecked`. `PlanLandings` carries out
  approve, send back and discard. Approving writes the gate's tick in a commit on the plan's
  branch and merges it. `PlanView` gives the page its `PlanLandingView`.
- **Choices.** `choose` records a fork in the asking task's log. `ForkOption` and
  `QuestionThread` (`Questions.cs`) take one option, of 2 to 6. `ChooseWidget` and
  `ChooseView.razor` draw it. No choice is part of a plan's graph.
- **Entries in a plan.** `PlanQuestions.cs` reads `Choice N of <task>` and
  `Question N of <task>` entries. `PlanQuestions.Move` places an entry that it moves at the end
  of the entry's new section.
- **Ticks.** `Plans.Tick` ticks a step written `[[x]]`. A plan without an address writes
  `- [ ] R9.` or `- [ ] **A1**`, which it does not read.
- **The owner.** Its tools and what it is told of are listed in `Owner.cs`. A ready step is
  held for one owner turn, for its brief (SAL-CN-12).
- **The plan's texts.** `plan.md` tells a planner what a gate is, and `review-plan.md` lists
  what a plan's reviewer checks. Neither says anything of a decision that work waits on.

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
- **A choice is in the dependency graph.** The person, 2026-12-14, of a reviewer finding a step
  that should come after a gate's choice: "This sounds perilous and against our salon
  philosophy - flexible thought, unbreakable rules. If choices (like steps) can participate in
  our dependency tree, then we can statically prove the plan to be whole." The request of the
  same day:
  - A choice has an address of its own in the plan and is named in `after` as a step is.
  - The scheduler starts nothing that waits on a choice, directly or through another step,
    until the choice is answered. A step is given the answers it waits on, and salon tells it
    of no others.
  - The plan check refuses, by name: an `after` naming a choice that does not exist, a cycle
    through a choice, a choice that nothing waits on and that does not say so in a form of its
    own, and a step whose words name a choice that the step does not wait on. The check judges
    the whole graph, so a plan that passes can finish whichever option is picked.
  - The ticks of `Does:` are one case of the same rule.
  - A choice that the plan is approved with can only be one that the work must come before.
    The check refuses one that waits on nothing: that is a question for the planning task.
  - A choice that the owner adds with `show_at_gate` obeys the same rules. It is added with the
    steps that wait on it, and code checks the changed graph before the gate is shown.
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
  plan puts a planner's open question again.
- **Choice 53 of SAL-TK-360: where the ticks of other plans go.** Option a (the person,
  2026-12-14): in the landing's merge.
- **Choice 54 of SAL-TK-360: approving with a choice unanswered.** Option a in effect (the
  person, 2026-12-14): "we should probably block approval on plans without necessary choices
  made so we don't just automatically pick the recommended option". And the request of the
  same day: "Approve at a gate waits until each of its choices is answered. Ticking none is an
  answer."
- **Choice 55 of SAL-TK-360: answering from the terminal.** Option a (the person,
  2026-12-14): a new command, `salon plan answer`.
- **Choice 185 of SAL-TK-366: where a choice is asked.** Option a (the person, 2026-12-14):
  "Both: a node of its own, or at a gate". A choice written after steps is asked when those
  steps are done and holds only what waits on the choice, while the rest of the plan goes on.
  A choice written at a gate is asked at the gate, and Approve waits for the answer.
- **Choice 186 of SAL-TK-366: steps built for one option only.** Option a (the person,
  2026-12-14): "Not in this plan". Every step of a plan is built whatever is picked. An answer
  changes what a step is told, not which steps run. Where an answer calls for different
  steps, the owner proposes a change, as today.

## What the check proves

Of a plan that passes, code proves three things:

- No step starts before every choice it waits on, directly or through other steps, is answered.
- Every wait can be met whatever is answered: the graph has no circle, every choice can be
  answered, and no wait depends on which answer is given.
- Every choice either holds some work or is written as holding none.

Code does not prove that a dependency nobody declared is absent. It also does not prove that
an answer given in words, taking no option, is one the written steps can carry out.

These rules make an undeclared dependency hard to leave:

- A choice that nothing waits on is refused unless it is written `unawaited`, so a forgotten
  `after` shows.
- A step whose words name a choice that the step does not wait on is refused.
- A step's task is told only the answers it waits on, and is told to stop, not to guess, where
  its work needs another.

Left to the plan's reviewer: a step that would be built differently by another answer and
neither waits on the choice nor names it, and a choice written `unawaited` that some step does
depend on. A step's task can also read the answers already written in the plan's document, and
the owner's brief is words that code does not judge.

## The author's choices

- **The form of a choice.** A choice is a checkbox line with a letter, marked `choice`, with
  its options indented beneath. It takes a letter from the same letters as the steps, so
  `SAL-PL-30m` could name a step or a choice and `after` needs no new form. SAL-PL-30a defines
  the lines.
- **A choice written `at` a gate.** It waits on what the gate waits on, the gate is not passed
  until it is answered, and whatever waits on it also waits on the gate. A step that the gate
  lands therefore cannot wait on it: the graph would have a circle.
- **`unawaited`.** This mark is the "form of its own" that the request asks for. Only a choice
  at a gate may carry it, so that an answer nothing waits on cannot be forgotten.
- **The ticks of other plans.** A choice with `Does:` lines in place of options. A step of the
  plan may not wait on a step that such a choice offers to tick, because the answer "none"
  would hold the waiting step for good.
- **The planner's own questions** stay entries under "Open", held by the task
  20261214-0114-reviewed. They are not nodes. No step of this plan waits on that task, because
  no step uses its code.
- **A recommended option has a reason.** `Questions.Fork` refuses an elevated option without
  one, and a plan's choice is held to the same rules as `choose`.
- **What an answer does.** It is kept in the plan's log, written into the plan's document by
  the next landing, and told to the steps that wait and to the owner. Salon starts no mend for
  an answer.
- **A gate shown again keeps its answers.** An answer may be changed until the gate is decided.
  The answer of a choice that is not at a gate may be changed until a task has begun on a step
  that waits on the choice. A rejected landing's answers are dropped with the work.
- **Plans already written** have no choice in their graph and are left as they are.
- **What quotations are kept from.** They are kept in the plan's log, so that the page and
  `salon plan show` read the same words, and are quoted from the commit whose checks passed.
- **A plan done by hand is left where it is.** Salon does not offer to move a plan without an
  address to `done/`. The option that would tick its last open step says so.
- **Which steps may be ticked.** Steps of a plan without an address, and of a plan that is
  not approved. An approved plan ticks its own steps from its log.
- **This plan's last question** is in the words of SAL-PL-30k and not a choice node, because
  the salon that checks this plan cannot read one.
- **What this answers of R4** of `desk_and_dogfooding_plan.md`. A plan gate now has a use
  when approvals are given unread: it puts the text in front of the person and will not pass
  until its choices are answered. It does not say which work may be merged on its review
  alone, whether the text is read, or what a task's gate is for.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-370; large} **Choices are read and checked.** `Salon.Core` reads a choice as a node of
  a plan: a line marked `choice`, written `{after c; choice}` or `{at k; choice}`, where `k` is
  a gate, with 2 to 6 indented lines `- a) <label> | <what it leads to> | <cost to undo>`.
  `(recommended)` after the letter marks at most one option, which then has a line
  `- Why: <reason>`. A choice of ticks has, in place of options, lines
  ``- Does: <step address>`` or ``- Does: <id>, <id> of `<path>` ``. The mark `unawaited` says
  that nothing waits on a choice. A choice written `at k` waits on what `k` waits on, `k` is
  passed only once the choice is answered, and whatever waits on the choice also waits on `k`.
  The gate a choice is written at does not count as something that waits on the choice.
  `Salon.Core` also reads a gate's indented lines
  ``- Read: `<path>`, <heading in quotes, or the id of a list item>``,
  `- Read: account of <step address>` and ``- Read: added lines holding `<words>` ``, in a new
  `src/Salon.Core/GateLines.cs`. A choice is never run, takes no size, and is named in `after`
  by letter or address, from its own plan or another. `Plans.Check` and `Plans.CheckTogether`
  refuse, naming the line and the choice:
  - an `after` naming a choice that does not exist or is dropped, and a circle through a choice
  - a choice with no `after` and no `at`
  - a choice that nothing waits on and is not marked `unawaited`
  - a choice marked `unawaited` that something waits on, or that is not written `at` a gate
  - a choice that no gate of its plan lands, unless the choice is marked `unawaited`
  - a step whose words give the address of a choice, or `[[x]]` of a choice, that the step
    does not wait on
  - options that the rules of `Questions.cs` refuse
  - a step that waits on a step that a `Does:` line names
  - a `Read:` line beneath a step that is not a gate

  Two further rules are about how a plan stands before approval, and ticks made later would
  break them. So the two rules are held only against a plan that is neither approved nor
  finished (`PlanDocument.Approved` and `Finished`), in `Plans.Check` and in
  `Plans.CheckTogether` alike:
  - a choice whose waits are all ticked already, or are only other such choices
  - a `Does:` step that does not exist, is ticked, or is of an approved plan

  `PlanChanges.cs` also holds the `Does:` rule against a `Does:` line that a change to an
  approved plan adds.

  A plan without these lines reads as it does today. SAL-CN-7, SAL-CN-8 and SAL-CN-10 say what
  a choice is and what is refused, and SAL-CN-1 says that a choice's address is written as a
  plan's step's address is. In `docs/salon/design.md`, section 2, point 8 says how the
  indented lines are read, and section 2, point 12 says that the two rules above are not held
  against an approved plan. Tests feed plan texts and check each refusal, and that a plan
  with a choice of its own and a choice at a gate passes. A further test checks that an
  approved plan is not refused once the waits of an unanswered choice are ticked, or once a
  step that a `Does:` line names is ticked.

- [x] [[b]] {after a; by SAL-TK-371; large} **A gate quotes what it names.** When a landing's checks pass,
  `Salon.Engine` quotes each `Read:` line of the gate from the commit that passed: the named
  section or list item with its indented lines, what the author of the named step said at the
  end of the step's task, or the lines the landing adds that hold the words. Salon records the
  quotations in the plan's log as a new event in `src/Salon.Core/PlanRun.cs`, with a size
  limit, and a quotation that is cut says so. A reference that finds nothing is recorded and
  shown as not found, never left out. `PlanLandingView` (`PlanView.cs`) carries the
  quotations and `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) prints them under the gate.
  SAL-CN-10 says so. Tests on the simulated repository reach a gate and read what
  `salon plan show` prints, including after the branch moves and the gate is shown again.

- [x] [[c]] {after b; by SAL-TK-372} **The page shows what to read.** The landing section of
  `src/Salon.UI/Components/PlanCommands.razor` shows each quotation of `PlanLandingView` under
  a heading that names the quotation's source and says nothing more, with markdown drawn as
  long text is, and a long quotation folded. `src/Salon.Mock/Scenes.cs` gains a scene
  `gate-asks` with a gate that has two quotations, one not found. `docs/salon/manual/page.md`
  says what a gate shows and lists the scene. A test checks that the page shows the quoted
  text at the gate. The step looks at the scene with `look`, light and dark, and at a narrow
  width.

- [x] [[d]] {after b; by SAL-TK-373} **A gate's choices are answered.** The gate that SAL-PL-30b records also
  holds each choice written `at` the gate. An answer is an option's letter, words, or both.
  Answers are new events of the plan's log, taken by a new function of `PlanLandings.cs`, and
  may be changed until the gate is decided. `salon plan answer <choice address> <letter or
  words>` gives an answer, and `salon plan show` prints each choice, its address and its
  answer. Approve is refused while a choice has no answer, and the refusal names the unanswered
  choices. Send back and reject are not refused. On approve, the landing's commit ticks each
  answered choice and writes its answer as a list item under "Decided" headed with the choice's
  address and title, by a new function in `PlanQuestions.cs` that places the item as
  `PlanQuestions.Move` places an entry. A gate shown again keeps the answers already given, and
  a rejected landing's answers are not kept. In `src/Salon.Core/Owner.cs`, what the owner is
  told of an approved landing, and of a landing sent back, quotes the answers. SAL-CN-10,
  SAL-CN-7, SAL-CN-12 and `docs/salon/manual/commands.md` say so. Tests on the simulated
  repository check what approve says with a choice unanswered, what the plan's document holds
  after an approval, that a step waiting on a choice starts only after that approval, and what
  `salon plan show` prints after a gate is shown again.

- [x] [[m]] {after d; by SAL-TK-374} **Work waits on a choice.** A choice written `{after ...; choice}` is
  asked once everything it waits on is done. `PlanSchedule.Ready` (`PlanRun.cs`) starts no step
  that waits on an unanswered choice, directly or through other steps, and goes on with every
  other step. `salon plan answer`, which SAL-PL-30d defines, answers such a choice without a
  gate, and refuses a change once a task has begun on a step that waits on the choice.
  `salon plan show` and `PlanView` list an asked choice as waiting on the person. The next
  landing's commit ticks the choice and writes the answer as SAL-PL-30d does; no commit is made
  on the plan's branch while a gate is shown. `PlanScheduler.cs` tells a step's task the
  question and answer of each choice the step waits on, directly or through other steps, and of
  no other choice, and tells the task to stop and say so where its work needs a choice it was
  not given. The owner is told of each answer. `Plans.ForTask` refuses a task for a step that
  waits on an unanswered choice. SAL-CN-7, SAL-CN-8, SAL-CN-12 and
  `docs/salon/manual/commands.md` say so. The step adds a point at the end of section 2,
  "Plan documents", of `docs/salon/design.md`: a step that waits on a choice starts only once
  the choice is answered, and is told no other choice. Tests on the simulated repository check
  which steps start before and after an answer, and which answers a started step is told.

- [x] [[e]] {after c, m; by SAL-TK-375} **The page offers the choices.** `PlanCommands.razor` draws each
  choice of a gate, and each choice that SAL-PL-30m asks, with the widgets of
  `QuestionWidgets.cs` and `ChooseView.razor`, with no way to withdraw a choice, and sends an
  answer through `IPlanMoves`, carried out by `src/Salon.Host/PlanMoves.cs` with the functions
  of SAL-PL-30d. An answered choice can be changed on the page for as long as
  `salon plan answer` allows: `ChooseView.razor` today offers its buttons only while a choice
  is open. A choice of a task stays as it is. Approve is disabled while a choice of the gate is
  unanswered, under a short label such as "2 choices to answer". A choice that SAL-PL-30m asks
  shows the steps it holds, and appears wherever the page shows that something waits on the
  person. Words follow "Words on the page" under "Decided". The scene `gate-asks` gains a
  choice with a recommended option, one without, and one asked away from the gate.
  `docs/salon/manual/page.md` says so. Tests answer on the page, change an answer, and check
  what the page then shows and offers. The step looks at the scene with `look`.

- [x] [[f]] {after m; by SAL-TK-376} **The gate offers other plans' ticks.** A choice with `Does:` lines takes
  several answers, or none, with an option for every step named, however many there are. Each
  option quotes the named step's line, and says where the named step is the last open step of a
  plan without an address. `salon plan answer` takes several letters, or `none`, and `none` is
  an answer. On approve, `PlanLandings.cs` commits the picked ticks to the other plans'
  documents on the plan's branch, in a commit of their own, merged with the landing. A step
  written `- [ ] R9.` or `- [ ] **A1**` is found by that id; a new function in `Salon.Core`
  ticks the step, and nothing else in the file changes. A step ticked meanwhile, no longer
  found, or of a plan approved meanwhile, is not ticked, is said in the output and does not
  stop the landing. SAL-CN-10, SAL-CN-8 and
  `docs/salon/manual/commands.md` say so. Tests on the simulated repository check the documents
  on the repository's branch after approving with some, all and none picked.

- [x] [[g]] {after e, f; by SAL-TK-377; small} **The page ticks several at once.** The choice that
  SAL-PL-30f defines is drawn by `ChooseView.razor` with a box for each option and one button
  that sends the set, an empty set being an answer. A set already sent can be changed until the
  gate is decided. Words follow "Words on the page" under "Decided". The scene `gate-asks`
  gains such a choice with seven options. `docs/salon/manual/page.md` says so. A test picks two
  boxes and checks the answer the page sends. The step looks at the scene with `look`.

- [x] [[h]] {after g; by SAL-TK-378; large} **The owner adds what the work found.** When a gate's checks
  pass in a plan that has an owner, the owner is told, and is given a tool `show_at_gate` with
  which the owner adds quotations, by the references of SAL-PL-30a, short findings in the
  owner's own words, marked on the page as the owner's, and choices at the gate. With each
  choice the owner names the steps that wait on it, or says that the choice is `unawaited`.
  Salon gives the choice the next free letter, and refuses the call, saying why, where the
  plan's graph with the choice and the new waits added fails a rule that SAL-PL-30a holds
  against an approved plan, or where a named step is ticked or has a task. The two rules that
  SAL-PL-30a keeps to a plan not yet approved do not apply, because everything that a gate
  waits on is ticked by the time the owner adds a choice at the gate. The added choice and waits are kept in the plan's log,
  are shown at the gate with the steps they hold, hold the scheduler at once, and are written
  into the plan's document by the landing's commit. A rejected landing drops them. The tool's
  text says that a choice asks only about what the work found or what the person can judge
  only by seeing the work. The gate is held from being shown for that one owner turn, as a
  ready step is held for its brief: where the turn ends without a call, fails or cannot be
  given, the gate is shown with what the plan's lines name. While the gate is held, the
  repository's branch is not taken into the plan's branch. The step updates section 2, point 13
  of `docs/salon/design.md`, which says a landing that passed has its gate shown. The step
  changes `src/Salon.Core/Owner.cs`, the owner's tools and `PlanScheduler.cs` in
  `src/Salon.Engine`, `src/Salon.Core/Texts/owner.md`, a new `owner-tool-show-at-gate.md`, the
  landing section of `PlanCommands.razor` and the scene `gate-asks`. SAL-CN-12, SAL-CN-10,
  SAL-CN-11 and `docs/salon/manual/page.md` say so. Tests on the simulated repository check a
  refused choice, a step held by an added choice, what the plan's document holds after the
  approval, and what `salon plan show` shows after a turn without a call and after a failed
  turn. A further test moves the repository's branch while the gate is held and checks that the
  gate is shown for the commit that passed. The step looks at the scene with `look`.

- [x] [[j]] {after h; by SAL-TK-382} **The texts plan with choices.** `plan.md`, `owner.md`,
  `owner-tool-propose-change.md`, `review-plan.md` and any other text in
  `src/Salon.Core/Texts/` that tells an agent how a plan is written say: a gate's line never
  sends the person elsewhere to read or to tick; what is to be read is a `Read:` line, a
  decision is a choice line, and steps of other plans done by the plan are a choice of ticks,
  in the forms SAL-PL-30a defines. `plan.md` says that a plan holds a choice only where work
  must come before the answer, that every other question is asked while planning, and that
  every step whose work depends on a choice waits on the choice. The owner's brief gives no
  answer of a choice that the step does not wait on. `review-plan.md` gives a plan's reviewer
  only what code cannot find: a step that would be built differently by another answer and does
  not wait on the choice, a choice marked `unawaited` that a step depends on, and a choice
  whose answer the person could have given while the plan was written. The step updates the
  bullets of section 3 of `docs/salon/design.md` on the `plan` workflow and on SAL-TK-211. The
  changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.

- [x] [[k]] {after g, h, j; gate} **The person looks it over.** The person reads what is named
  here and, having used the gate, says whether a task's final gate should show and ask in the
  same way. The recommended answer is that a later plan does so, because an approval given
  unread is as likely at a task's gate as at a plan's.
  - Read: `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`, "What the check proves"
  - Read: account of SAL-PL-30g
  - Read: account of SAL-PL-30h
