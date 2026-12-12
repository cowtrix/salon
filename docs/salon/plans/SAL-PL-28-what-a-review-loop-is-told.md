# What the steps of a review loop are told

A reviewer is to see what the author says it did, and what was asked for in earlier
rounds. An author who runs again is to see what it said last time. The person said "Yes,
please do" on 2026-12-12 to gathering these needs into one plan.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Eval/**, tests/**, docs/salon/manual/workflows.md, docs/salon/design.md

## What is there already

Read in the code on 2026-12-12. Nothing was built or run.

- `PromptBuilder.Build` (`src/Salon.Core/PromptBuilder.cs`) ends a prompt with the result
  of each step named in the step's `inputs`, under "Result of step". Nothing else puts one
  step's result into another's prompt, but for the send-back below.
- The `review` step of `reviewed.json`, `docs.json` and `plan.json`
  (`src/Salon.Engine/Templates/`) names the author's step in `verifies` and has no
  `inputs`. So does a Verify step of an assembled workflow whose document names none
  (`src/Salon.Core/Assembly.cs`). The `confirm` step of `light.json` has `inputs`, and is
  given the author's account.
- An author sent back is given the result of the step that sent it back, under "Why the
  last attempt was sent back", and any note under "A note on why this step runs again".
  It is not given its own last result, unless it sent itself back.
- `TaskState.Results` (`src/Salon.Core/TaskState.cs`) holds the result of the last
  finished attempt of each step only. The task's log holds every `StepFinished`, and every
  `StepStarted` with the commit the attempt began at.
- A reviewer is given one file, `change.diff`: the change from the start of the task to
  now. `Driver` (`src/Salon.Engine/Driver.cs`) writes the file into the step's scratch
  folder.
- `design.md` lists what a step's prompt carries, under "A step's prompt".
  `docs/salon/manual/workflows.md` says what a reviewer is told of checks, and nothing of
  accounts or earlier reviews. No concept describes a step or a loop.

## Decided

- The needs are gathered into one plan with an address. The person, 2026-12-12: "Yes,
  please do".
- The person, 2026-12-02: "We should also consider that a reviewer might benefit from
  being able to see the previous review iterations message back to the Implementer".
- **Choice 74 of SAL-TK-332: which earlier reviews a reviewer sees.** Option a (cowtrix,
  2026-12-12): "Every earlier review of that step, oldest first". Added: "Answered by Claude
  in the person's absence; the person asked on 2026-12-12 to carry on without them. Every
  earlier review: 500 tokens is cheap against a lost finding."
- **Choice 75 of SAL-TK-332: how an earlier finding is weighed.** Option a (cowtrix,
  2026-12-12): "Yes: judge the work as it is now; an earlier finding is something to check,
  not a verdict". Added: "Answered by Claude in the person's absence. Judge the work as it is
  now; an earlier finding is a thing to check."
- **Choice 76 of SAL-TK-332: how much a later review reads.** Option a (cowtrix,
  2026-12-12): "Findings and changes first, then the whole once before it passes". Added:
  "Answered by Claude in the person's absence. Nothing passes unread: the person's reviews
  are the last line before a gate."
- **Choice 77 of SAL-TK-332: one rule for every Verify step.** Option a (cowtrix,
  2026-12-12): "One rule for every Verify step". Added: "Answered by Claude in the person's
  absence. One rule is simpler to hold and to test; a docs review reads the whole anyway by
  choice 76."

## The author's choices

- **The account goes by `verifies`.** `PromptBuilder` gives every Verify step the result
  of each step it verifies, beside its `inputs`, each once. Step 9 of
  `standing_texts_plan.md` would instead name the author's step in the templates'
  `inputs` and add the same in `Assembly.Build`. One rule in one place also reaches
  `plan.json`, a repository's own workflows, and the stored workflow of a task under way.
  The review cases of `src/Salon.Eval/Cases/review/` that hold no `results` stay valid.
- **No new event.** `TaskState` keeps each finished attempt from the events already in the
  log, so a task begun before the change shows its earlier reviews too.
- **Only an answer is shown.** An attempt that gave no answer, was stopped at its time,
  ended with a blocking question or said the work cannot be done is not a review. An
  author's last account is likewise the last attempt that gave no such ending, save that
  an attempt which ended with a question counts: its work is committed.
- **All earlier reviews count**, those that passed too, for instance before a person sent
  the work back at a gate. Reviews from before a retry or a mended conflict count as well.
- **The words to an author run again** are those of `standing_texts_plan.md`, under "The
  words of a step": "Your last message takes the place of that one. Make it stand whole:
  say all that holds of the work now, not only what changed."
- **Merged changes are said.** The file of changes since the last review can also hold
  what was merged in from the branch the task started from. The reviewer is told so where
  that happened.

## What prompts grow by

Sizes were taken from the Steps tables of `docs/salon/tasks/*/summary.md` on 2026-12-12,
which hold each attempt's result. The tasks' `events.jsonl` could not be read from the
planning step's copy. Tokens are estimated at four characters each.

- Of 501 author attempts, about half have results over 2,000 characters, 15 in 100 over
  3,000 and 3 in 100 over 4,500. A usual account is about 550 raw tokens.
- Of 104 failed reviews, two in three are over 1,500 characters and 7 in 100 over 3,000.
  A usual set of findings is about 500 raw tokens.

A `reviewed` task that is sent back twice runs `implement` three times and `review` three
times. The three reviews each gain the author's account, the second and third attempts of
`implement` each gain their own last one, and the second and third reviews gain one and
two earlier reviews. With the added words, a usual task gains about **4,500 raw tokens**
over the six prompts, and one with long results about 8,000. Showing the last review only
would save about 500. A session reads its prompt again on each call of the model, mostly
from cache, so the input a step reports rises by more than the prompt does. The file of
changes costs what a reviewer reads of it, which is not counted here.

## What is done when this plan lands

Steps 9, 10 and 13 of `standing_texts_plan.md`, and R1, R2 and R10 of
`desk_and_dogfooding_plan.md`, are done. The person ticks them. `open_steps_triage.md`
holds the same needs in its review group.

Not in this plan: R3 (taken up by SAL-PL-15), R4, and step 14 of
`standing_texts_plan.md`.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-334; small} **A reviewer gets the author's account.** In
  `src/Salon.Core/PromptBuilder.cs`, every Verify step is given the result of each step it
  verifies that has one, beside the results of its `inputs`, and no result twice. Tests in
  `tests/Salon.Core.Tests/PromptTests.cs` find the author's last result in the reviewer's
  prompt for the `reviewed`, `docs` and `plan` workflows and for an assembled workflow
  whose Verify step names no `inputs`. `docs/salon/manual/workflows.md` and "A step's
  prompt" in `docs/salon/design.md` say what a reviewer is given.
- [x] [[b]] {after a; by SAL-TK-336} **An author is given its last account.** `TaskState` in
  `src/Salon.Core/TaskState.cs` keeps, for each step, every finished attempt in order,
  with the attempt's result, whether the attempt passed, whether and why the attempt gave
  no answer, and the commit the attempt began at. On attempt 2 or later,
  `src/Salon.Core/PromptBuilder.cs` gives an author the result of its last attempt that
  gave an account, under "Your account last time", with the words quoted under The
  author's choices, written in a template of `src/Salon.Core/Texts/`. Where the author
  sent itself back, the prompt holds the result once only, and still holds the words.
  Tests build the prompt from a `TaskState` for a send-back by a reviewer, a send-back by
  the author itself and a last attempt stopped at its time.
  `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what an author run again
  is given.
- [x] [[c]] {after b; by SAL-TK-338} **A reviewer is shown the earlier reviews.** On a Verify step's
  second or later review, `src/Salon.Core/PromptBuilder.cs` shows every earlier review the
  same step gave in the task, oldest first, each marked as passed or failed, from the
  attempts that `TaskState` keeps. Words in a template of `src/Salon.Core/Texts/` tell the
  reviewer to judge the work as the work is now, to treat an earlier finding as something
  to check and not as a verdict, and not to hold to a finding where the work has moved on.
  An attempt that gave no review is not shown. Tests build the prompt of a reviewer's
  second and third rounds from a `TaskState`. `docs/salon/manual/workflows.md` and
  `docs/salon/design.md` say what a reviewer is shown.
- [x] [[d]] {after c; by SAL-TK-340} **A reviewer is given what changed since.** On a Verify step's
  second or later review, `src/Salon.Engine/Driver.cs` writes beside `change.diff` a
  second file with the change from the commit the last review began at to the commit now
  reviewed, cut at the same limit as `change.diff`. `src/Salon.Core/PromptBuilder.cs`
  names the second file, and says so where nothing changed, or where the file also holds
  what was merged in from the branch the task started from. Words in a template of
  `src/Salon.Core/Texts/` tell the reviewer to check first whether each finding of the
  last review is mended, to report each one that is not mended among its findings, and to
  read the whole change once before the reviewer passes the work. The rule holds for every
  Verify step. Tests find the second file's name and the words in the prompt, and check
  with the simulated source control that the file holds only the change since the last
  review. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what a later
  review is given.
- [x] [[e]] {after d; gate} **Land what a review loop is told.** The plan's branch builds
  and passes its tests. The person reads the new templates of `src/Salon.Core/Texts/` and
  the section of `docs/salon/manual/workflows.md` on what a review loop is told.
