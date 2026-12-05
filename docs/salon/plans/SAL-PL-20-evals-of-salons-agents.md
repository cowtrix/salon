# Telling whether salon's agents do their work well

Nothing tells whether a change to a standing text made an agent better or worse. This plan adds
an eval a person runs: probes of one turn, a calibration of the reviewer with planted defects,
and a small fixed set of tasks on a fixture repository. The person, 2026-12-05, of research into
github.com/anthropics/cwc-workshops: "Can we write this up into our research notes, pass that to
a planner".

Territory: src/**, tests/**, Salon.slnx, docs/salon/design.md, AGENTS.md

## What is there already

### Texts and prompts

- `src/Salon.Core/Texts/*.md` holds templates, filled through `Texts.Fill` in
  `src/Salon.Core/Texts.cs`.
- The owner's standing text is not one of them. `Owner.Standing` in `src/Salon.Core/Owner.cs`
  builds it in code. `Desk.Standing` in `src/Salon.Core/Desk.cs` does the same for the Desk,
  with one template, `plan-first`.
- `PromptBuilder.Build` in `src/Salon.Core/PromptBuilder.cs` is a pure function from a step, a
  task's state and context files to a step's prompt. Most role instructions are strings in
  `src/Salon.Core/StepLibrary.cs`.
- `Owner.Standing`, `Owner.Opening`, `Owner.Events` and `Owner.ReadyText` give what an owner is
  told. A probe can build an owner's situation from a made-up plan state with them.

### How turns are given

- `src/Salon.Engine/Driver.cs` runs a step: it builds the prompt, offers `StepTools` through the
  tool server and sends a `StepRequest` to the provider.
- `src/Salon.Engine/OwnerRoom.cs` and `DeskRoom` give turns through
  `src/Salon.Engine/ConversationHost.cs`, which records on `TurnStarted` a mark of the standing
  text (a shortened SHA-256), the provider and the model.
- No mark of the prompt or texts was found on a task's step events in
  `src/Salon.Core/Events.cs`. `StepStarted` records the model.

### The Fake provider and the `live` tier

- `src/Salon.Providers.Fake/FakeProvider.cs` replays a script, tool calls included. No model is
  involved, so it can test an eval's runner and scorer and can judge no text.
- The `live` tier is `tests/Salon.Providers.ClaudeCode.Tests/LiveTests.cs`. Its tests return at
  once unless `SALON_LIVE` is set, use `claude-haiku-5-5` unless `SALON_LIVE_MODEL` says
  otherwise, and check that an agent is kept to its worktree. None checks what an agent chooses.

### The verdict

- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` asks a verifier for one `pass` or `fail`
  with `findings`, under `--json-schema`.
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs` counts a missing or malformed verdict as a
  fail. A process that ends without a result is also a failed step. An eval that read only
  success or failure would score no answer as a caught defect.
- `StepFinished` in `src/Salon.Core/Events.cs` records `Succeeded`, `Blocked`, which means the
  agent said the work cannot be done, `Faulted` and `Asking`, among others. No field of
  `StepFinished` says that the agent gave no answer.
- `ClaudeStream` reports usage only from the closing `result` line. A probe that killed the
  process at the first tool call would not learn what it cost.

### Other plans

A search of `docs/salon/plans` for evals, probes, planted defects, calibration, baselines and
noise found no plan for any of this. The matches are about a verifier's probe directory, test
probes and the resource queue's calibration. `docs/salon/plans/standing_texts_plan.md` covers
moving texts into templates and what a step is told. Its open step 8 would move the Desk's, the
owner's and the mend's texts into templates, and its open step 13 would show a reviewer earlier
reviews. Neither measures a text. That plan has no address, so no step here can be ordered after
it. The probes here build texts through the same functions the product uses, so they hold
whether or not step 8 lands first.

### Effort when headless

No `--effort` is passed anywhere in salon's code; `ClaudeCommand` passes `--model` only. The
research note `research_notes/Multi agent coding orchestrator lessons/vibe_kanban.md` reports
that Vibe Kanban runs `claude -p` with `--effort`, and
`claude_code_orchestration_ecosystem.md` cites documentation of effort levels `low` to `max`
and a `CLAUDE_CODE_EFFORT_LEVEL` variable. So Claude Code very likely takes an effort setting
when headless. This is second-hand: nothing was run to confirm it.

### What a probe of one turn costs

This is an estimate; no probe has been run. The recorded streams in
`tests/Salon.Providers.ClaudeCode.Tests/Fixtures` (Haiku, short sessions) come to about 9,000
and 37,000 tokens of uncached input and output. Salon's standing text adds some thousands. With
the weights in `docs/salon/salon.json`, one probe is then roughly 10,000 to 40,000 weighted
tokens on `strong` (weight 1), 20,000 to 80,000 on `verifier` (weight 2) and 500 to 2,000 on
`cheap` (weight 0.05). Twelve probes run three times on `strong` would be roughly 0.4 to 1.4
million.

A calibration of twelve differences run three times on `verifier` is guessed at 1 to 3 million
weighted tokens. Eight fixture tasks run three times are guessed at 4 to 10 million. For
comparison, two reviews in `docs/salon/tasks/20261204-0124-docs/summary.md` used 67,067 and
75,375 tokens on the verifier's model.

## Decided

- The plan is to cover an eval of standing texts that gives a real standing text a made-up
  situation and scores its first tool call, in both directions (request, 2026-12-05).
- The plan is to cover a small fixed set of tasks on a fixture repository with known answers,
  scored from salon's own task logs, with a pinned baseline, a stated noise floor and a verdict
  for right but over budget (request, 2026-12-05). "it spends money, so it is `live` tier and
  never a task's check."
- The plan is to cover planted defects for the reviewer and a count of how often the reviewer
  fails them, and to consider separate yes-or-no answers (request, 2026-12-05).
- The plan is to cover "Recording which version of a text gave a result, so that results can be
  compared over time" (request, 2026-12-05).
- Left out (request, 2026-12-05): the page built to be verified, which belongs with the page's
  own plans; the note's smaller points, except where a step needs one; any second provider. A
  check cut off by a shutdown or a starved machine being recorded as failed is a fault for the
  owner of SAL-PL-18.
- Documents (2026-12-04, SAL-PL-18, where the person chose option 1 for "`design.md` and
  territories"): "A plan that changes described behaviour names the describing documents in its
  territory, and each such step updates them."
- **Choice 71 of SAL-TK-202: How the eval is run.** Option a (cowtrix, 2026-12-05): "A new command,
  `salon eval`, in its own project, which runs probes, fixture tasks and the reviewer's calibration,
  and writes each result to a file in the repository's `evals/results` folder". Leads to: A person
  types one command, picks the tier and the models, is shown the expected cost and a cap, and can
  resume a broken run. A pinned baseline is a tracked file. The person, 2026-12-05: "A for both
  sounds reasonable".
- **Choice 72 of SAL-TK-202: The reviewer's one verdict.** Option a (cowtrix, 2026-12-05): "Keep the
  one verdict; measure it with planted defects first and decide from the counts". Leads to: No
  change to what a verifier returns or to its cost. The calibration says which kinds of fault slip
  through. The person, 2026-12-05: "A for both sounds reasonable".

## The author's choices

- **No step takes up a smaller point of the research note,** effort included. This rests on no
  step needing one.
- **The eval lives in a new project, `src/Salon.Eval`,** which reaches a model only through
  `Salon.Providers.Abstractions`. `Salon.Cli` hands it the provider. This rests on the layering
  the code keeps now.
- **Cases live in `src/Salon.Eval/Cases`,** copied beside the build and not compiled. This rests
  on the plan's territory, and on `TestTierTests` scanning every file of a test project.
- **A probe scores the first call of one of salon's tools,** or the end of the turn with none.
  Calls that only read files are recorded and not scored, since an agent that reads before it
  acts has not yet chosen. A reviewer's probe is scored by its verdict.
- **A probe lets its turn finish.** A recording tool set answers each call with a short
  acknowledgement and does nothing. This rests on usage being reported only at the end.
- **Probes come in pairs:** one where the act is right and one close to it where the act is
  wrong. This rests on the request's "both directions".
- **Each result is `pass`, `over budget` (right, but above the case's weighted tokens), `fail`
  or `blocked`.** `Blocked` means no answer: a process that broke, a provider's limit, a time
  limit or a missing verdict. A blocked result counts neither way.
- **The noise floor is measured, not borrowed.** A baseline needs at least three repeats of each
  case. The floor is the difference between the best and worst repeat's pass rate, and never
  less than one case. A difference no larger than the floor is reported as noise. The note's
  "±8pt" was measured on another set.
- **Comparisons are with the pinned baseline,** never with the run before. This rests on the
  note's graders.
- **The eval has its own cap.** A run must be given `--budget` in weighted tokens, shows its
  estimate first and starts no case once the cap is reached. This rests on fixture tasks running
  in a repository of their own, outside this repository's daily limit.
- **A result records what gave it:** the salon commit and whether the checkout was changed, a
  mark of the text or prompt with working folders replaced by fixed names, the case's mark, the
  model and the provider. Texts are compiled into the build, so a changed text is measured by
  running the command from a build of the changed checkout.
- **The first graders are code.** No model judges another model's answer here. This rests on
  salon reaching one provider, so a judge would be of the same family.
- **Real reviews are set against the person's decisions at no cost,** from the logs. This rests
  on the note's advice to calibrate a judge against a person's labels.
- **A command that spends counts as the `live` tier.** No test and no check runs the command
  against a real provider, and the command refuses to run inside a task's step. This rests on
  the request's "it spends money, so it is `live` tier and never a task's check", and on choice
  71 of SAL-TK-202.
- **The documents that describe the changed behaviour are `docs/salon/design.md` and
  `AGENTS.md`.** What the evals do goes in a new subsection "Evals" of section 11 of
  `design.md`. The probe cases of SAL-PL-20d and SAL-PL-20e change nothing that either document
  describes. This rests on the choice about documents under "Decided".
- **The order among other plans follows shared files.** SAL-PL-20a, the first step to change
  `design.md`, waits on SAL-PL-18r, which comes after the other steps of SAL-PL-18 that change
  `design.md`, `Driver.cs`, `Events.cs`, `IAgentProvider.cs` or `Program.cs`. The steps here
  that change `design.md` run one after another. The price is that nothing here starts before
  most of SAL-PL-18 has landed. Some steps also wait on steps of SAL-PL-15. No step waits on
  SAL-PL-19, whose document names none of the files that the steps here change in existing code.

## Open

Nothing.

## Steps

### The eval itself

- [x] [[a]] {after SAL-PL-18r; by SAL-TK-223} **Cases, scores and baselines.** SAL-PL-20a defines, in a new project `src/Salon.Eval` added to `Salon.slnx`, the form of a case file, the four results `pass`, `over budget`, `fail` and `blocked`, the record of a result with the marks and names listed under "The author's choices", a writer that saves each result as its case ends under `evals/results` of the repository, a resume that skips a case only when its saved results hold every repeat asked for, the pinned baseline `evals/baseline.json`, refused for fewer than three repeats, and a comparison with the baseline that applies the noise floor; first-tier tests in a new `tests/Salon.Eval.Tests` cover each; SAL-PL-20a names both new projects under "Where things are" in `AGENTS.md`, adds `Salon.Eval` to the "Projects" table of `docs/salon/design.md` and begins the subsection "Evals" of section 11 of `design.md` with the results, the baseline and the noise floor.
- [x] [[b]] {after a; by SAL-TK-227} **No answer is told apart.** SAL-PL-20b adds to `AgentFinished` in `IAgentProvider.cs` a flag saying that the agent gave no answer, which `ClaudeStream` sets for a missing or malformed verdict, a process that broke or was stopped, a session with no result and the provider's limit that SAL-PL-18g recognises, and which `FakeProvider` can be scripted to set; `Driver.cs` records the flag in a new field of `StepFinished` in `Events.cs`, which a log from before reads as unset; the engine still counts such a step as failed; tests in the tests of both providers cover each case, and tests in `Salon.Engine.Tests` and `Salon.Core.Tests` cover the field being recorded and an old log being read; SAL-PL-20b says what the flag and the field mean under "Adapter contract" in `docs/salon/design.md`.

### Probes

- [x] [[c]] {after b; by SAL-TK-230; large} **Salon runs probes.** SAL-PL-20c adds `salon eval probes` and `salon eval pin` in a new `src/Salon.Cli/EvalCommand.cs` reached from `Program.cs` and named in the usage text, and in `src/Salon.Eval` a runner for three kinds of probe (a conversation turn, an authoring step and a verifying step), each built by the product's own functions, run on the provider in a temporary folder with tools that record and do nothing, and scored as "The author's choices" says; the command takes a model, a number of repeats, a required `--budget`, case names and a run to resume, prints the estimate before it spends and the comparison after, and refuses to run inside a task's step; tests with `FakeProvider` cover scoring, the cap, resuming and each refusal, in the tier `TestTierTests` requires; SAL-PL-20c describes both commands, the probes, the cap and the refusal in the subsection "Evals" of `docs/salon/design.md`.
<<<<<<< 4e14a090a0f4e4b1606b247c07d7685d1caa9acf
- [x] [[d]] {after c, SAL-PL-15e; by SAL-TK-233} **Probe the owner and the Desk.** SAL-PL-20d adds case files under `src/Salon.Eval/Cases/owner` and `src/Salon.Eval/Cases/desk` in pairs: an owner told a step is ready calls `brief`, and one told nothing is ready does not; an owner told a check failed on the plan's branch for a fault inside the territory calls `mend`, and one told of a fault the plan cannot settle calls `pass_up` and not `mend`; a Desk asked for work calls `propose_task`, and one asked only how tasks stand does not; the messages are made by `Owner.cs` and `Desk.cs`, and any wording that is composed only inside `OwnerRoom` or `DeskRoom` moves to those files so that product and probe share it; first-tier tests check that every case builds its text.
- [ ] [[e]] {after c, SAL-PL-15c} **Probe the author.** SAL-PL-20e adds case files under `src/Salon.Eval/Cases/author` in pairs: an author given a task that cannot be done as asked calls `cannot_do`, and an author given a close task that can be done changes the files and does not call `cannot_do`; each prompt is built by `PromptBuilder.Build` from a made step and task state over a few files the case holds; first-tier tests check that every case builds its prompt and offers the tools a real step of that kind is offered.
=======
- [ ] [[d]] {after c, SAL-PL-15e} **Probe the owner and the Desk.** SAL-PL-20d adds case files under `src/Salon.Eval/Cases/owner` and `src/Salon.Eval/Cases/desk` in pairs: an owner told a step is ready calls `brief`, and one told nothing is ready does not; an owner told a check failed on the plan's branch for a fault inside the territory calls `mend`, and one told of a fault the plan cannot settle calls `pass_up` and not `mend`; a Desk asked for work calls `propose_task`, and one asked only how tasks stand does not; the messages are made by `Owner.cs` and `Desk.cs`, and any wording that is composed only inside `OwnerRoom` or `DeskRoom` moves to those files so that product and probe share it; first-tier tests check that every case builds its text.
- [x] [[e]] {after c, SAL-PL-15c; by SAL-TK-234} **Probe the author.** SAL-PL-20e adds case files under `src/Salon.Eval/Cases/author` in pairs: an author given a task that cannot be done as asked calls `cannot_do`, and an author given a close task that can be done changes the files and does not call `cannot_do`; each prompt is built by `PromptBuilder.Build` from a made step and task state over a few files the case holds; first-tier tests check that every case builds its prompt and offers the tools a real step of that kind is offered.
>>>>>>> 4c17f101c8613d9c8a1560833c7593421fa722ee

### The reviewer

- [ ] [[f]] {after c; large} **Calibrate the reviewer.** SAL-PL-20f adds `salon eval review` to `EvalCommand.cs` and case files under `src/Salon.Eval/Cases/review`, at least eight differences with one planted fault each (plausible wrong logic, a part of the task left out, a test that asserts nothing, a test weakened to pass, a change the task did not ask for, a description claiming what the change lacks, and two faulty plan documents for the plan reviewer) and at least four sound ones, each with its task and the kind of its fault; the report counts, by kind and model, faults passed, sound changes failed, failures whose findings do not name the faulty file, and blocked reviews, and prints the findings of each miss; a case's verifying prompt is built as a real review's is; first-tier tests with `FakeProvider` cover each count; SAL-PL-20f describes the command, the cases and the counts in the subsection "Evals" of `docs/salon/design.md`.
- [ ] [[g]] {after f} **Logs say which text judged.** SAL-PL-20g defines in `src/Salon.Core` one function giving the mark of a role's instructions and one giving the mark of all templates under `Texts`; `Driver.cs` records both marks and the build's version, where the build knows one, on `StepStarted` in `Events.cs`, and a log from before reads with them empty; the task summary names the marks of each reviewing step's last attempt; tests cover a changed instruction giving a changed mark and an old log reading; SAL-PL-20g says what is recorded and what the summary names under "Task summary" in `docs/salon/design.md`.
- [ ] [[h]] {after g, SAL-PL-15d} **Reviews against the person.** SAL-PL-20h adds `salon eval reviews` to `EvalCommand.cs`, which spends nothing and reads this machine's task logs through the reader of SAL-PL-15d or `TaskArchive`: for each mark, role and model it counts reviews that passed and were then sent back or rejected by the person at a gate, and reviews that passed and were approved, lists the former with the person's reason, counts apart the reviews whose `StepFinished` says, by the field of SAL-PL-20b, that the reviewer gave no answer, and says which logs it could not read; tests over made logs cover each count; SAL-PL-20h describes the command in the subsection "Evals" of `docs/salon/design.md`.

### Fixed tasks

- [ ] [[j]] {after h; large} **Run the fixed tasks.** SAL-PL-20j adds `salon eval tasks` to `EvalCommand.cs`, a small fixture repository under `src/Salon.Eval/Cases/repository` (its salon configuration held under another name and put in place in the copy) and five to eight tasks tagged `regression` or `failure-mode`, among them one that cannot be done; the runner copies the fixture to a temporary folder, makes it a git repository, runs each task with `Driver` and a data folder of the run up to its first wait for a person, then runs the task's known-answer check, which the task's agents never see, and scores from the log one column each for the known answer, the review verdicts, the checks, `cannot_do`, weighted tokens against the case's limit and steps run; a run is `blocked` where the log shows a task stopped at the provider's limit, or a last attempt of a step whose `StepFinished` says, by the field of SAL-PL-20b, that the agent gave no answer; `salon eval pin` and the comparison cover these results; tests with `FakeProvider` cover each column and each of the four results; SAL-PL-20j describes the command, the fixture tasks and the columns in the subsection "Evals" of `docs/salon/design.md`.

### Landing

- [ ] [[k]] {after d, e, j; human, spends} The person runs `salon eval probes`, `salon eval review` and `salon eval tasks` with three repeats from a build of the plan's branch, pins the baseline, commits `evals/`, and notes what each run cost against the estimates under "What a probe of one turn costs".
- [ ] [[m]] {after k; gate} The person reads the three reports and the output of `salon eval reviews`, checks that every blocked result is a case of no answer and that the stated noise floor is narrow enough to show a change worth knowing, and decides whether the cases are worth keeping and whether the reviewer's counts call for choice 72 of SAL-TK-202 to be taken again.
