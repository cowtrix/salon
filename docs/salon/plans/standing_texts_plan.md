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
- `ClaudeCommand` starts Claude Code in the step's worktree with `--restricted`, and so a
  step reads no `CLAUDE.md` of its own, the repository's or the user's (step 1). Every
  `CLAUDE.md` a step sees today is the one salon puts in its prompt.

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
- **A step has a standing text**, `step.md`, before its role: the goal, its place, its
  workflow and how it works (step 5, "The words of a step"). What `PromptBuilder` now
  says of the write scope, the tools and the verdict stays where it is.
- **`contextFiles` defaults to none.** A repository may still name files, and they are
  given as now. Salon names no file and expects none at any place: what a project tells
  the agents working on it is the project's own. This repository, as one such project,
  names its `AGENTS.md` (step 3).
- **Claude Code is started so that it reads no `CLAUDE.md` of the worktree.** Step 1
  found that `--restricted`, which salon already passes, does this. No flag is added; a
  test keeps it.

## Steps

- [x] **1** Find out, with a real Claude Code started as a step is, whether it loads the
      worktree's `CLAUDE.md`, and which flag or setting stops that alone. Recorded here,
      with the command and what it showed.

      Done 2026-12-01 on Claude Code 2.1.333, Haiku, signed in with no API key in the
      environment. A step's flags as `ClaudeCommand.cs:95-102` gives them:
      `claude -p --output-format json --model haiku --restricted --permission-mode
      acceptEdits --permission-prompts none --tools Read,Glob,Grep,Edit,Write --add-dir
      <scratch> --strict-mcp-config --disable-slash-commands --no-session-persistence
      "<question>"`. The question asked, without tools, whether the instructions held a
      heading of the repository's `CLAUDE.md` ("Invariants of the codebase") and one of the
      user's own (`~/.claude/CLAUDE.md`, "Proactive context compaction"). In the temp
      folder it asked instead for a codeword that folder's `CLAUDE.md` gave.

      | Started in | Flags | Repository's | User's |
      |---|---|---|---|
      | salon's checkout | the step's | NO | NO |
      | salon's checkout | the step's less `--restricted` | YES | YES |
      | a new repository in a temp folder | the step's | NO | NO |
      | a new repository in a temp folder | the step's less `--restricted` | NO | YES |

      So a step reads neither, and `--restricted` alone stops both. Its help says it
      "ignores user, project and local settings files" and does not name `CLAUDE.md`;
      that it covers `CLAUDE.md` is what the runs show. The temp folder's own `CLAUDE.md`
      was not read even without the flag, most likely because Claude Code had not been
      told to trust that folder, though no run tested that; it is why the question was
      asked again in salon's checkout. The runs wrote `json` where a step writes
      `stream-json`, which bears on the output only. One run each, the model's own
      answer the measure. The
      Desk's and owner's command (`ClaudeCommand.cs:67-74`) passes `--restricted` too, and
      was not run here. `--bare` also skips `CLAUDE.md`, but signs in only by API key, and
      `--safe-mode` turns off MCP servers, which salon's tools are.
- [x] **2** `Texts`: templates as resources of `Salon.Core`, `Fill` and its refusals.
      Tests.

      Done 2026-12-01: `Texts.cs` (`TextLibrary`, `Texts`, `TextException`), tested over
      templates built into the test assembly. A file's last line break is not part of its
      text, so a template matches a string in code exactly. Salon's own library is empty
      until step 3, and the test over each of its templates passes on none till then.

Steps 3 to 11 were set out again on 2026-12-02, built by hand in this order: priming
first, tried on a task that has nothing to do with priming, then the rest. They take in
R1, R2 and R11 of `desk_and_dogfooding_plan.md`. A planning task wrote them twice first:
SAL-PL-3 (SAL-TK-102), which asked nothing, and SAL-TK-103, whose round 2 draft (commit
`118fd10`, tag `salon/declined/sal/tk-103`) is where the words below come from. The human,
2026-12-02: "it is possible that this plan is best executed here, in this conversation, as
the thing we are seeking to iterate on is effectively the step agent briefing. Maybe it's
a little bit too tight of a dogfooding loop - let's set up our system of priming agents
first, and test it against a task unrelated to agent priming."

Decided, by the human's answers to SAL-TK-103, 2026-12-02:

- Reach: these steps and R1, R2 and R11; the old step 7's arrows task dropped, being
  merged (SAL-TK-99, SAL-TK-101).
- Salon, the product: in place of `CLAUDE.md`, a step is given nothing of the repository
  by default, only the files its `contextFiles` names.
- This repository: it names a short file of rules for agents. Then: "it is better for us
  to have things like coding standards defined in an `agents.md`." And: "be careful with
  our wording here, and clear in the distinction between" the file "in `salon`
  (dogfooding) and" one "in another project built with `salon` - repo level priming
  information for that project." So this repository's `AGENTS.md`, at its root, holds the
  conventions, build and test commands, tiers and invariants of salon's code;
  `CLAUDE.md` brings it in and keeps how salon is run and worked on by hand. Salon's own
  texts name no such file.
- Moving texts into templates is shown to change no word by temporary tests comparing old
  and new, deleted after.
- A step's standing text: "Let's just make sure that steps are only informed they are in a
  worktree if that statement is true. They should also receive a description of the
  workflow they are in, and their place in the hierarchy. Finally, they should receive a
  short summary of the goal we give the desk - a little big-picture goal."
- Warnings as errors are left to the repository's context file, with no setting: "Note
  that while salon is driven by .Net, it is *not* a .Net exclusive project. A coding agent
  should be writing in the convention of the project (which claude.md should keep doing -
  that is where we talk about how to build salon, not just how salon builds things)."
- R1 is for the reviewers of `reviewed`, `docs` and assembled workflows.
- `design.md` is brought in line after; `CLAUDE.md` is the human's.

- [x] **3** (this repository) `AGENTS.md` at the root: the conventions, build and test
      commands, test tiers, invariants and that warnings are errors of salon's code, moved
      out of `CLAUDE.md`, which brings it in with `@AGENTS.md` and keeps the rest.
      `docs/salon/salon.json` names it in `contextFiles`, which the build in use reads
      already. Steps 4 to 10 change salon, the product.

      Added 2026-12-02, from the research notes, the human: "Yes, add them to the plan and
      carry on". Each invariant names the test that holds it, or says no test does
      (`ai_village.md`: "Any invariant held only in a role prompt should be assumed to fail
      eventually"); a line says to add no package or project reference without saying why
      (Cursor's agents pulled in libraries until the forbidden ones were listed); and
      `AgentsFileTests`, first tier, finds every path, project, test and type the file
      names, the mechanical check against staleness of OpenAI's "Harness engineering". The
      file stays a short map, as OpenAI found a large one "crowded out the task".
- [x] **4** `contextFiles` defaults to none, and a repository that names files has them
      as before, tested both ways. A first-tier test in a file of its own in the Claude
      Code provider's tests shows that `ClaudeCommand.Arguments` and `TurnArguments` both
      pass `--restricted`, saying why.
- [x] **5** `step.md`, first in the prompt of every Author and Verify step, then the role:
      the goal, the step's place, its workflow and how it works. `PromptBuilder.Build` is
      given the task's workflow and whether the step's folder is a copy made for it; the
      place is read from `TaskState` (a plan's steps, a mend, proposed by the Desk, or
      started by the user); the workflow's steps and loops are listed with the step's own
      marked, a plan task's without its last gate, each check with its command; the
      `build` and `test` tools say the command each runs, and `test` tells an author to
      run only what it added or may have broken. Words as under "The words of a step",
      settled with the human before they are written. Tests of each place, the list and
      the worktree line present and absent.
- [x] **6** The step's rules (R11): an author is told, beside its write scope, the plan's
      territory and that the plan's document may not be changed where it is a plan's task,
      and the protected paths; a verifier that it changes no file; every step its minutes,
      and one offered tools the minutes of one call. Only rules salon holds the step to are
      said, and the prompt says that salon holds it to them: a change outside them is
      discarded, a step past its time is stopped. The Desk is told not to repeat these in a
      description. Tests of each line said and not said.
- [x] **7** (human) The process tier is run and salon installed, and a task that has
      nothing to do with priming is run on it. Its prompt and what the agent did with it
      are read here, and the words changed where they fell short.
      Run 2026-12-02 as SAL-TK-104, F2c of the ideation plan, approved and merged. The
      author ran tests by name, kept to `AGENTS.md`, and checked a claim of the Desk's
      against the code. The `test` line named only the unselected command, so the author
      thought a selection kept the tier filter, and one name, a project's, ran all of Core
      for six minutes. The line now names the command a selection runs. The Desk's
      description settled design choices of its own: step 8.
- [ ] **8** The Desk's standing text, the owner's and the mends' are templates, `desk.md`,
      `owner.md` and one for each mend, with what depends on the configuration or the call
      left in code and passed as values. Each gives the same text, character for
      character: temporary tests hold the old methods and compare, and are deleted in the
      next commit. Taken up by SAL-PL-25.
- [ ] **9** R1: the `review` step of `reviewed.json` and `docs.json` names the step it
      verifies in `inputs`, and `Assembly.Build` gives every Verify step of an assembled
      workflow the ids it verifies among its inputs. Tests find the author's last result
      in the reviewer's prompt for each.
- [ ] **10** R2: an author on attempt 2 or later is given its own last result under "Your
      account last time", and told that its last message takes that one's place and must
      stand whole; shown once where it sent itself back. Tests of each case.
- [ ] **11** `CLAUDE.md` and `design.md` say where salon's texts are, that a repository's
      files reach a step only by `contextFiles`, which salon leaves empty and names no
      place for, and what a step's prompt carries. The
      invariant on I/O says that reading a resource built into the assembly is not I/O.
      R1, R2 and R11 of `desk_and_dogfooding_plan.md` are ticked. Taken up by SAL-PL-25,
      but for the ticks of the last sentence.
- [x] **12** An author stopped at its time keeps what it wrote. The human, 2026-12-02, on
      step 6's "a step stopped at its time keeps nothing it wrote": "This seems wasteful,
      no? What if we were 95% the way there?" Of 166 tasks, one author was stopped so
      (20261129-0201-reviewed: 12 files changed in 30 minutes, escalated, then declined).
      Settled with the human, 2026-12-02 ("Your recommendations here sound good"): what the
      stopped attempt wrote within its scope is committed to the task's branch as that
      attempt's, `StepFinished.TimedOut` set; the driver runs the author once more by
      itself, told "Your last attempt was stopped at its time. What it wrote is in your
      working copy: go on from it."; stopped twice in a row, the task escalates, the work
      still kept, and a retry goes on from it too; a retry stopped again escalates at once. No
      retry begins again from before it. An author stopped before it wrote anything fails
      as any attempt does, and is not run again by itself. A
      verifier stopped so keeps nothing and is not run again by itself. The time rule of
      step 6 says so, and so does the Desk's line on a step's time. Tests in
      `StoppedAtItsTimeTests` (the driver), `StepRulesTests` and the provider's timeout
      test.
- [ ] **13** A reviewer sent round a loop again is shown what the earlier reviews of the
      work said, as the author was told it. The human, 2026-12-02: "We should also consider
      that a reviewer might benefit from being able to see the previous review iterations
      message back to the Implementer". Built with step 9, which gives a reviewer the
      author's account: together the reviewer sees what it asked for and what the author
      says it did. To settle then: every earlier review or the last only, and whether it is
      told not to hold to them where the work has moved on.
- [ ] **14** A plan's step is named by its address, `SAL-PL-5f1a`, wherever an agent
      writes for another: the Desk in a description, the owner in a brief or a mend, an
      author or reviewer in its account, a planner where it names another plan's step. Not
      "step f1a of SAL-PL-5", which a search for the address does not find. The human,
      2026-12-02, of a description that named a step so: "this works semantically, but if
      agents write notes in this way, future agents may struggle to search for a specific
      step shortcode." Salon's own lines already name the address. `step.md` says it, and
      the Desk's and owner's texts with step 8, each with a test. Taken up by SAL-PL-25.

## The words of a step

Proposed by SAL-TK-103's planner, with the human's answer to question 52 worked in, then
changed with the human, 2026-12-02: no commits, branches or merges in place of "Run no
git"; the project's own files "where any are given"; and the goal on the quality of the
work, not its cost: "We should probably focus on quality of code over brevity of
execution." Then: what a task cannot settle "should just say that it escalates for a
decision"; the plan's owner named only where there is one; an author told to use its build
and test tools, which "## Running things" says already; the worktree named only where it is
one; each check and the `build` and `test` tools named with the command they run: "do we
give agents visibility as to what those commands actually do? ... otherwise the agent
must infer a relationship to a build pipeline or test framework - fine perhaps if there is
only one in the project, but that is not a guaranteed fact." And: the implementer should
"not run the full test suite - it should run tests it has added and any it suspects are
broken from its changes, but otherwise assume that the test run is happening after its
turn has ended." Written so in step 5, 2026-12-02.

`step.md`:

```markdown
You are the agent of one step of a task in salon, an orchestrator that runs coding tasks.

## The goal

Salon works toward the good of this project: the work the user means to have done, done well. Work done well is correct, is clear to the next person who reads it, and fits the code around it. Your step is one part of that. Where what you are asked is not good for the project, say so in your last message.

## Your place

The user decides what is done. The repository has a Desk, a long-standing agent the user talks to, which proposes tasks. A task takes one piece of work through the steps of a workflow. You are step `{{step}}` of task `{{task}}`. {{place}} What the task cannot settle, it escalates for a decision.

## The workflow

This task runs the workflow `{{workflow}}`. Its steps, in order:
{{steps}}

## How you work

{{worktree}}Change the project's files only where this prompt says you may. Make no commits, branches or merges: salon does those itself.

Write as the project writes: follow the conventions of its code, and of the project's own files where any are given.

Your last message is kept as your step's result, and people and later steps may read it. Say what you did or found, what you left undone and why, and what you could not verify.
```

`{{place}}`, one of:

- A plan's step: "The task does step `<address>` of plan `<plan>`, which the user
  approved. An approved plan has an owner, an agent that looks after the plan's tasks.
  Once this task's review passes, salon merges it into the plan's branch, and the user
  sees it at a gate of the plan."
- A mend: the same, beginning "The task mends the branch of plan `<plan>`, which the user
  approved."
- From the Desk: "The Desk proposed this task and the user approved it."
- Otherwise: "The user started this task."

The plan's owner is named only to a plan's task or a mend.

What the step may run, and that salon's own checks are the ones that count, is said
already under "## Running things", which `PromptBuilder` writes for every step.

`{{steps}}`, a line for each step with "(you)" on the step's own, then each loop:

```markdown
- `implement`: an author, which changes files (you)
- `check`: salon runs the checks `build` (`dotnet build`) and `test` (`dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"`)
- `review`: a reviewer of `implement`
- `approve`: the user decides
If `check` fails, the task goes back to `implement`, at most 2 times.
```

Each check is named with the command `salon.json` gives it, so that a step knows what
`build` and `test` mean in this project and need not guess at its build or test tools.
The same holds under "## Running things": `build` and `test` say the command each runs.

Under "## Running things", where `test` can be narrowed: "Run the tests you added and those
your change may have broken, by name. Do not run the whole suite: salon runs the
workflow's checks after your step." Where it cannot: "It runs every test, so call it only
where you need to know before you finish: salon runs the workflow's checks after your
step." The line that ends the section, "Use them to find out whether the work is right
before you finish", stays.

`{{worktree}}`, only where salon made the step's folder as a copy, which `Driver` says
when it builds the prompt; otherwise nothing: "You work in a worktree: a copy of the
project made for your step from the task's branch.", and a space after it.

To an author run again (step 10): "Your last message takes the place of that one. Make it
stand whole: say all that holds of the work now, not only what changed."

The step's rules (step 6), each one salon holds the step to:

- An author in a plan's task: "Of those, only paths within the plan's territory may be
  changed: <paths>." and "You may not change the plan's own document,
  `docs/salon/plans/<plan>-*.md`."
- An author with a write scope: "These may never be changed: <protected paths>." Then, as
  before: "If anything else is created or changed, the whole attempt is discarded."
- A verifier, under "## Where you may write": "You may create or change no file of the
  project. If any is created or changed, the whole attempt is discarded."
- Every step, under "## Time": "This step has N minutes. Salon stops it then, and a step
  stopped at its time keeps nothing it wrote." With tools: "One call of a tool may take M
  minutes."
- The Desk, in its paragraph on a task's description: "Salon's prompt tells each step
  where it may write and how long it and one call of a tool may take: do not say these
  again in a description."

## Known and left

- A repository that relied on `CLAUDE.md` reaching its steps loses that until it names
  the file in `contextFiles`. On this machine only salon's own repository is listed.
- The roles in `StepLibrary` stay one line each in code.
- The Desk is started in the repository's folder, not a worktree, with `--restricted`;
  by step 1 it reads no `CLAUDE.md` of itself, though its command was not run.
- The user's own `~/.claude/CLAUDE.md` does not reach salon's agents either. Whatever of
  it they should follow is for salon's texts to say.
