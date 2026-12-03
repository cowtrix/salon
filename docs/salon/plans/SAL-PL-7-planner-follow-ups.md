# What the planner still lacks

Four things two real planning tasks showed, and a third run to try them. It carries step
p9 of `done/SAL-PL-5-ideation-and-suggestions.md` and the "still to do" written under it.

SAL-TK-102 wrote SAL-PL-3 and asked nothing. Once the planner was told what is the
person's (SAL-PL-5p10), SAL-TK-103 asked nine questions, then three. The human,
2026-12-02, found it "a bit *too* eager to seek clarification": scope, the template test,
the reviewers, the docs edits and the budget it might have chosen itself, and it took the
elevated option in six of eight. It wrote SAL-PL-4 where SAL-PL-3 was to be replaced,
because a planning task is always given a new address.

Territory: src/**, tests/**
Budget: 3,000,000

## What is there already

- `questions.md` tells a planner to ask only what the request and the code do not tell
  it, and to set `meanwhile` where the plan may be written on the elevated option before
  the person answers. `plan.md` lists what is the person's to decide. Neither weighs a
  question by whether its answer changes the plan or is costly to undo.
- A question blocks unless it is a fork with `meanwhile` (`Questions.Blocks`).
- `TaskState.WaitsOnAnswers` holds only once the step has ended asking (`StepPhase.Asking`).
  While the step runs, a question it has put does not show the task as waiting on the
  person.
- `Driver` mints a new plan address for every task of the `plan` workflow that is not a
  plan's own. No command gives a planning task an existing plan to rewrite.
- `PromptBuilder` dates an answer with `reply.At` as written, and every event is stamped
  with `GetUtcNow()`, so an answer given in the morning here is dated the day before.

## Decided

- 2026-12-02, the human, of SAL-TK-103: "a bit *too* eager to seek clarification".
- 2026-12-02, the human, of the budget: "Regarding budget, I think this is a wider
  conversation and something that we should conceivably calculate from the plan itself."
  It is SAL-PL-8. Until that lands, the planner does not ask about the
  budget and writes the one it reckons under "The author's choices".
- 2026-12-02, the human chose: the planner always asks about a setting, command or file
  the plan adds, behaviour it takes away, and words to approve; how far the work reaches
  and how it is split, checked and documented are its own where the request and the code
  point one way, and asked only where they point more than one way and a wrong choice
  would be costly to undo.

- 2026-12-02, the human chose: a planning task is given a plan to rewrite by
  `--rewrites <address>` of `salon task`, and `rewrites` of `propose_task`; a plan with
  ticked steps may be rewritten, its ticked steps kept as they are.
- 2026-12-02, the human approved the words under "The words of the planner", as shown.

## The words of the planner

`plan.md`, the paragraph under "What is the person's to decide", whole:

> Ask the person what only they can settle: a setting, command or file the plan adds,
> behaviour it takes away, and words they are to approve. How far the work reaches, and
> how it is split, checked and documented, are yours where the request and the code point
> one way: choose, and put each under "The author's choices" with what it rests on. Ask
> about them only where they point more than one way and a wrong choice would be costly to
> undo. Do not ask about the budget: write the one you reckon under "The author's
> choices", with how you reckoned it. A request that says what the plan is to settle asks
> you to settle with the person what is theirs. The approval takes the plan as written: it
> is not where a question is answered.

`questions.md`: after "Read the request and the code first, and ask only what neither
tells you.":

> Ask only where the answer changes the plan and a wrong guess would be costly to undo.

and in place of "Set `meanwhile` where the plan may be written on the elevated option
before the person answers.":

> Where you elevate an option, set `meanwhile`, unless a plan written on it would be
> wasted were the person to choose otherwise.

`review-plan.md`: in the bullet on "Decided", in place of the list after "a choice that
was the person's and was not put to them:":

> a setting, command or file the plan adds, behaviour it takes away, or words they are to
> approve; or how far the work reaches, or how it is split, checked or documented, where
> the request and the code point more than one way and a wrong choice would be costly to
> undo.

## The author's choices

- The budget, reckoned by the sizes of SAL-PL-8 from this repository's
  past `reviewed` tasks (small 228,000, medium 544,000, large 1,540,000): a and d small,
  b medium, c large, 2,540,000, and a sixth more for the owner.

## Steps

- [x] [[a]] {by SAL-TK-111} The planner asks what is worth asking. `plan.md`, `questions.md` and
  `review-plan.md` say what "The words of the planner" gives, word for word, and nothing
  of theirs that it replaces. Tests in `PlanWorkflowTests` find each.
- [x] [[b]] {by SAL-TK-112} A question shows the task as waiting on the person as soon as it is put. A
  task whose running step has a question open that blocks is shown on the page and in
  the Desk's status as waiting on the person, and stops being so when it is answered or
  the step ends. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
- [x] [[c]] {by SAL-TK-113} A planning task may rewrite a plan not yet approved. `salon task plan
  --rewrites SAL-PL-4 <description>`, and `rewrites` of `propose_task`, give the task that
  plan's address and mint none; the planner is told the plan is there to be rewritten in
  place. Refused, with the reason: a workflow other than `plan`, an address that is no
  plan of the repository, an approved plan, and a plan that another unfinished task
  writes, rewrites or builds a step of. The plan's check, run on what the task writes,
  refuses a rewrite that changes, removes or re-letters a ticked step. Tests cover each.
- [x] [[d]] {by SAL-TK-114} An answer is dated where it was given. An answer, a withdrawal and the
  person's other words carry the date of the machine that recorded them, and the
  planner's prompt gives that date. Tests with an offset that moves the day.
- [x] [[e]] {after a, b, c, d; gate} What the plan built lands.
- [ ] [[f]] {after e; human, spends} A real Desk is asked for something not yet planned,
  proposes a `plan` task, the planner asks, the person answers on the page, and the plan
  that reaches the gate passes `salon plan check` and is approved from the page.
