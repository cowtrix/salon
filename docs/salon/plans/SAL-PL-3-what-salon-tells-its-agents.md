# What salon tells its agents

Salon's standing texts move into templates of its own, a step is told what salon is and
what holds for it, and a step is no longer handed the repository's `CLAUDE.md` unless the
repository names it. A reviewer is given the author's account, and an author run again is
given its own.

It is steps 3 to 7 of `standing_texts_plan.md`, and R1, R2 and R11 of
`desk_and_dogfooding_plan.md`. The request, 2026-12-01: a plan that "gathers the open work
on what salon tells its agents, so that salon can run it as one plan".

Territory: src/**, tests/**
Budget: 2,800,000

The tokens are six task steps at about 400,000 each, 2,400,000, and 400,000 for the
owner's turns. `SAL-PL-2` used 328,971 on its owner for six task steps.

## What changes, and why

- **Desk, owner and mends.** Where the words are kept changes, and no word of them (b).
  The Desk's text then gains one rule (f).
- **Every step's prompt** begins with salon's standing text (c), and says how long the
  step may take, what it may not write and, where the repository says so, that warnings
  are errors (f). Today these are written into briefs one at a time, or not said.
- **No file of the repository reaches a step unless `contextFiles` names it** (d). Today
  `CLAUDE.md` does by default.
- **The reviewer of `reviewed`, `docs` and an assembled workflow reads the author's
  account** (a). Reviewers have failed work for not saying what its author had said.
- **An author run again reads what it said last** and is told its account must stand
  whole (e). A thinner second account is otherwise what the summary and the gate carry.

Salon's tasks run on the installed build, so none of this reaches this plan's own tasks.

## What is there already

- `TextLibrary` and `Texts` (`src/Salon.Core/Texts.cs`): templates under
  `src/Salon.Core/Texts/`, built in as resources, with values written `{{name}}`. `Fill`
  refuses a missing value, an unused one and stray braces, and puts a value in as it is.
  A template's CRLF becomes LF and its last line break is dropped. The templates there
  are `answers`, `asked`, `no-more-questions`, `plan`, `plan-first`, `questions` and
  `review-plan`. `.gitattributes` checks every file out with LF.
- `Desk.Standing` (`src/Salon.Core/Desk.cs`) is the private `Fixed`, one interpolated
  string, and the notes. `Shapes`, `PlanFirst`, `Conditions`, `Assembling` and
  `OfferedRights` build parts of it; `Conditions` already tells the Desk the step's and a
  call's minutes.
- `Owner.Standing` (`src/Salon.Core/Owner.cs`) is one interpolated string; `ToolLine`
  builds its tool lines.
- `PlanScheduler.MendText`, `FixText`, `ReviseText` and `SentBackText`
  (`src/Salon.Engine/PlanScheduler.cs`) are what a mend is told.
- `PromptBuilder.Build` (`src/Salon.Core/PromptBuilder.cs`) begins a prompt with the
  step's role. It gives an author "Where you may write" from `step.WriteScope` alone, says
  nothing of time or warnings, and gives a verifier no line on writing. At the end it adds
  "Result of step" for each of `step.Inputs` that has a result.
- `PromptBuilder.SentBack` shows an author run again the result of the step that sent it
  back (`TaskState.SentBackBy`), which is the step's own where it was retried itself.
  `TaskState.Results` holds each step's last finished result.
- In `src/Salon.Engine/Templates`, the `review` step of `reviewed.json` and of
  `docs.json` has `verifies` and no `inputs`. `Assembly.Build`
  (`src/Salon.Core/Assembly.cs`) leaves a step's inputs as given.
- `Driver.OutsideScope` (`src/Salon.Engine/Driver.cs`) refuses a change outside the
  step's write scope, to a protected path (`Policy.ProtectedPaths`), outside the plan's
  territory, or to the plan's own document.
- `SalonConfig.ContextFiles` defaults to `["CLAUDE.md"]`. `StepTimeoutMinutes` and
  `ToolTimeoutMinutes` default to 30 and 10. No setting says that warnings are errors;
  here `Directory.Build.props` does.
- `ClaudeCommand.Arguments` and `TurnArguments` both pass `--restricted`, which step 1 of
  `standing_texts_plan.md` found stops a step reading any `CLAUDE.md`. Tests in
  `StreamAndCommandTests.cs` and `TurnTests.cs` assert the flag and do not say that this
  is why.

## Decided

- The human, 2026-12-01: "`salon` shouldn't really be ingesting claude.md", and "we would
  prefer to keep this managed within `salon` (similar to how we give the Desk a brief as to
  its role) - though we should perhaps consider using some kind of .md template, as opposed
  to currently how we have long string embedded in code."
- The user, 2026-12-01, left out of this plan: "R3, R4 and R10 (each waits on a decision of
  the user's), R5 to R9 and R12, turning Desk.Shapes, Conditions, Assembling or the step
  roles into templates, and any change to what is said beyond these steps."
- The user, 2026-12-01, asked that this plan settle "how step 3's same-text comparison is
  tested and later removed". The plan's author, the same day: b writes it in test files of
  its own, holding the old methods as copied from the code b began at; f, the first step
  to change those words, deletes the files. They are on the plan's branch and never land.
- The rest here is the plan's author's, 2026-12-01, and the user's to change before
  approval.
  - What depends on the configuration or the call stays in code and is passed to a
    template as a value, as `standing_texts_plan.md` shapes it.
  - R1 is done in the two workflow files and in `Assembly.Build`, by giving a reviewer its
    authors as `inputs`. The `plan` workflow's reviewer, and a workflow file of a
    repository's own, are as they were.
  - R11 takes "warnings are errors" from a new setting of `salon.json`,
    `warningsAreErrors`, false by default: salon cannot tell it from the workflow, and
    does not read a project's build files.
  - R11's "what a step may write" is all that `Driver.OutsideScope` holds it to.
  - `CLAUDE.md` is outside what any step may write, and `design.md` outside what this
    plan's tasks may, so the documentation is the user's step h. The user may have a
    `docs` task do `design.md`.
  - Old step 7 asked for the process tier, an install and then the arrows task. The arrows
    work is merged (SAL-TK-99, SAL-TK-101), so what is left is step j. The landing at g
    runs the process tier too; j runs it again on what is installed.

## The standing text of a step

Step c writes this as `src/Salon.Core/Texts/step.md`, word for word. Approving the plan
approves it.

```markdown
You are the agent of one step of a task in salon, an orchestrator that runs coding tasks. A task takes one piece of
work through the steps of a workflow, such as writing it, checking it and reviewing it. What your own step is to do
is said below.

You work in a worktree of the project, made for your step, on a branch of the task's. Create and change files only
where this prompt says you may; where it names no place, change nothing there. Run no git: salon commits, merges and
discards work itself.

Salon runs the project's checks itself where the workflow has them, and those results are the ones that count.

Your last message is your account of what you did, or your verdict where you are asked for one. It is kept as your
step's result, and people and later steps read it. Say what you did or found, what you left undone and why, and what
you could not verify.
```

## Open

- Salon's own `salon.json` names no context file, so once j is done its steps no longer
  see `CLAUDE.md`'s invariants or test tiers, and `step.md` does not carry them. The user
  may name the file in `contextFiles`. Holds up no step.
- The owner also writes briefs and is not told by f to leave these rules out; R11 names the
  Desk's text only. Holds up no step.
- R3, R4 and R10 of `desk_and_dogfooding_plan.md` wait on the user. Hold up no step here.

## Bounds

- `Salon.Core` does no I/O; reading a resource built into the assembly is not I/O.
  `Salon.Core` and `Salon.Engine` name nothing of Claude Code.
- A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
- a, b and d may run side by side: a writes the two workflow files, `Assembly.cs` and
  tests of its own; b writes `Desk.cs`, `Owner.cs`, `PlanScheduler.cs`, their templates
  and tests of its own; d writes `SalonConfig.cs`, `PromptTests.cs` and a provider test.
- c, e and f change `PromptBuilder.cs` and run in that order. c comes after d, which
  shares `PromptTests.cs`; f also comes after b, whose `desk.md` it changes.

## Steps

- [ ] **a** The `review` step of `reviewed.json` and of `docs.json` names in `inputs` the step it verifies, and `Assembly.Build` gives every Verify step of an assembled workflow each id of its `verifies` among its `inputs`, once, keeping those given; `PromptBuilder` and `plan.json` are unchanged; tests in files of their own build the reviewer's prompt for each of the two built-in workflows and for an assembled one and find the author's last result in it.
- [ ] **b** What `Desk.Standing`, `Owner.Standing` and `PlanScheduler.MendText`, `FixText`, `ReviseText` and `SentBackText` say is in templates this step defines, `desk.md`, `owner.md`, `mend-conflict.md`, `mend-check.md`, `mend-revise.md` and `mend-sent-back.md` in `src/Salon.Core/Texts/`, filled by `Texts.Fill`, with `Shapes`, `PlanFirst`, `Conditions`, `Assembling`, `OfferedRights`, `ToolLine`, `NotesParagraph` and what depends on the call left in code and passed as values; each gives the same text character for character, which tests in new files of their own, `tests/Salon.Core.Tests/SameStandingTextTests.cs` and `tests/Salon.Engine.Tests/SameMendTextTests.cs`, show by holding the old methods as copied before the change and comparing both over: a Desk with and without a configuration, shapes, territories, rights, the plan workflow and notes; an owner with no tools and with every tool; each mend, with a failed check's output under and over `OutputLimit`, a commit short and long, a task with an address and without, and a note holding `{{`; these fill every new template.
- [ ] **c** (after d) This step defines the template `step.md` in `src/Salon.Core/Texts/`, word for word as under "The standing text of a step" with no value to fill, and `PromptBuilder.Build` puts it first in the prompt of every Author and Verify step, then a blank line, then the step's role, the rest unchanged; tests in `PromptTests` show both kinds begin so, and tests that expected a prompt to begin with its role are updated.
- [ ] **d** `SalonConfig.ContextFiles` is empty by default and a repository that names files has them given as before, tested both ways; one first-tier test in a file of its own in the Claude Code provider's tests shows that `ClaudeCommand.Arguments` and `ClaudeCommand.TurnArguments` both pass `--restricted`, and says in a comment that this keeps a step and a conversation from reading any `CLAUDE.md`, so that only `contextFiles` brings one.
- [ ] **e** (after c) `PromptBuilder.Build` gives an Author step on attempt 2 or later that has a result in `TaskState.Results` under its own id that result, fenced, under "## Your account last time", after why it was sent back, and with it the text of a template this step defines, `again.md`, saying that the last message must stand whole, since it takes the place of the one before, and say all that holds of the work and not only what changed; this holds also after answers to its questions or a gate's send-back; where `SentBackBy` is the step itself the result is shown once, by the send-back section, and the text is still given; a first attempt and a Verify step are given neither; tests build a second attempt's prompt and find the first's result in it, once, in each of these cases.
- [ ] **f** (after b, e) `SalonConfig` defines `WarningsAreErrors`, read from `warningsAreErrors` and false by default; given a configuration, `PromptBuilder.Build` says to an author under "Where you may write", beside the write scope, the plan's territory where `TaskState` has one, that the document of the task's plan may not be changed where the task is a plan's, and the paths of `Policy.ProtectedPaths(config)`, to a verifier that it may create or change no file of the project, to every step the minutes of `stepTimeoutMinutes` and that a step stopped at its time keeps nothing it wrote, to a step offered tools the minutes of `toolTimeoutMinutes` for one call, and to an author, only where the setting is true, that the build treats analyzer warnings as errors; `desk.md` adds, in the paragraph on writing a task's description, "Salon's prompt tells each step where it may write, how long it and one call of a tool may take and, where `salon.json` says so, that warnings are errors: do not say these again in a description."; the two test files b added for comparing old text with new are deleted; tests cover each line said and not said, the setting's reading and the Desk's sentence.
- [ ] **g** (after a, f; gate) The templates, the step's standing text, the accounts and the step's rules land.
- [ ] **h** (after g; human) `CLAUDE.md` and `docs/salon/design.md` say that salon's texts are the templates in `src/Salon.Core/Texts/`, that a repository's files reach a step only by `contextFiles`, which is empty by default, and what a step's prompt now carries, with `warningsAreErrors` and the reviewer's inputs; the invariant on I/O says that reading a resource built into the assembly is not I/O; steps 3 to 6 of `standing_texts_plan.md` and R1, R2 and R11 of `desk_and_dogfooding_plan.md` are ticked.
- [ ] **j** (after g; human) The process tier is run and salon installed, and only then `docs/salon/salon.json` is given `"warningsAreErrors": true`; step 7 of `standing_texts_plan.md` is ticked.
