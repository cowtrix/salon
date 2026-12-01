# Standing texts: what salon tells its agents, in templates of its own

Salon writes what each of its agents is told, in Markdown templates, and stops handing a
step the repository's `CLAUDE.md`.

## Why

The human, 2026-12-01: "`salon` shouldn't really be ingesting claude.md", and then: "we
would prefer to keep this managed within `salon` (similar to how we give the Desk a brief
as to its role) - though we should perhaps consider using some kind of .md template, as
opposed to currently how we have long string embedded in code." On the plan: "Yes, write
the plan, before the arrows task".

## What the code shows

- `SalonConfig.ContextFiles` defaults to `["CLAUDE.md"]`. `Driver.RunOnProviderAsync`
  reads each file at the task branch's head, and `PromptBuilder.Build` puts it whole
  under "Project context" in every step's prompt. Salon's `salon.json` sets nothing, so
  every step on this repository is given some 450 lines written for work done by hand.
- A step has no standing text. Its prompt begins with the one line of its role
  (`StepLibrary`: "Implement the task."), then the context files, the task and sections
  built a sentence at a time in `PromptBuilder`.
- The Desk's standing text is `Desk.Fixed` (`Desk.cs:175`), about 100 lines in one
  interpolated string, with parts built by `Shapes`, `Conditions`, `Assembling` and
  `OfferedRights`. The owner's is `Owner.Standing` (`Owner.cs:247`). What a mend is told
  is `PlanScheduler.MendText`, `FixText`, `ReviseText` and `SentBackText`.
- `ClaudeCommand` starts Claude Code in the step's worktree and passes nothing about its
  settings or memory files. Whether Claude Code then loads the worktree's `CLAUDE.md` of
  itself is not known.

## Shape (the author's, open to the human)

- **Templates are `.md` files in `Salon.Core`**, under `src/Salon.Core/Texts/`, built
  into the assembly as resources: `desk.md`, `owner.md`, `step.md` and the mends'. A value
  is written `{{name}}`.
- **One class fills them**, `Texts.Fill(name, values)`. It refuses a placeholder given no
  value and a value with no placeholder, so a template and its caller cannot drift apart.
  A test fills every template with every caller's names.
- **What depends on the configuration stays in code** and is passed as a value: the
  workflows' shapes, the assembling section, the rights offered, the tool lines. Each may
  become a template of its own later; not in this plan.
- **Reading a resource built into the assembly is not I/O** in the sense of the invariant:
  no file, process, network or clock. The invariant's wording says so.
- **A step has a standing text**, `step.md`, before its role: what salon is, that the step
  works in a worktree of its own on a branch of the task's, that it writes only where it
  is told, that it runs no git, that salon's checks are the ones that count, and that its
  last message is its account of what it did. What `PromptBuilder` now says of the write
  scope, the tools and the verdict stays where it is.
- **`contextFiles` defaults to none.** A repository may still name files, and they are
  given as now. Salon's own `salon.json` names none.
- **Claude Code is started so that it reads no `CLAUDE.md` of the worktree**, if step 1
  finds it does, by whatever flag or setting does that and nothing more. The user's own
  settings, and the sign-in, stay as they are.

## Steps

- [ ] **1** Find out, with a real Claude Code started as a step is, whether it loads the
      worktree's `CLAUDE.md`, and which flag or setting stops that alone. Recorded here,
      with the command and what it showed.
- [ ] **2** `Texts`: templates as resources of `Salon.Core`, `Fill` and its refusals.
      Tests.
- [ ] **3** The Desk's standing text, the owner's and the mends' are templates. What each
      gives is the same, character for character, as before: a test compares them with
      the text as it was, kept in the test for this step and removed in the next commit.
- [ ] **4** A step's standing text, `step.md`, put first in every step's prompt. Tests of
      `PromptBuilder`.
- [ ] **5** `contextFiles` defaults to none; Claude Code is started as step 1 found. Tests,
      and a process-tier test that a step's agent is not given the worktree's
      `CLAUDE.md` where step 1 found it was.
- [ ] **6** `CLAUDE.md` and `design.md` say where salon's texts are and that a
      repository's files reach a step only by `contextFiles`. The invariant on I/O says
      what a resource is.
- [ ] **7** (human) Run the process tier and install; the arrows task is then given to
      the Desk on the new build.

## Known and left

- A repository that relied on `CLAUDE.md` reaching its steps loses that until it names
  the file in `contextFiles`. On this machine only salon's own repository is listed.
- The roles in `StepLibrary` stay one line each in code.
- The Desk is started in the repository's folder, not a worktree; whether it too reads
  `CLAUDE.md` of itself is part of step 1, and stopping it is in step 5.
