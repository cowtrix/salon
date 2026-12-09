---
plan: SAL-PL-20
outcome: finished
approved: 2026-12-05T00:28:58Z
ended: 2026-12-09T13:29:53Z
branch: sal/pl-20
into: main
base: 7a55d0946b8ecc058b55ed3b29137455e3e946b7
tokens: 4856614
budget: 8000000
---

# Plan SAL-PL-20

Finished: its last gate, m, landed in main.

## Steps

- **a** **Cases, scores and baselines.** SAL-PL-20a defines, in a new project `src/Salon.Eval` added to `Salon.slnx`, the form of a case file, the four results `pass`, `over budget`, `fail` and `blocked`, the record of a result with the marks and names listed under "The author's choices", a writer that saves each result as its case ends under `evals/results` of the repository, a resume that skips a case only when its saved results hold every repeat asked for, the pinned baseline `evals/baseline.json`, refused for fewer than three repeats, and a comparison with the baseline that applies the noise floor; first-tier tests in a new `tests/Salon.Eval.Tests` cover each; SAL-PL-20a names both new projects under "Where things are" in `AGENTS.md`, adds `Salon.Eval` to the "Projects" table of `docs/salon/design.md` and begins the subsection "Evals" of section 11 of `design.md` with the results, the baseline and the noise floor.
  Size: unmarked. SAL-TK-223 (269,783 weighted tokens): merged.
- **b** **No answer is told apart.** SAL-PL-20b adds to `AgentFinished` in `IAgentProvider.cs` a flag saying that the agent gave no answer, which `ClaudeStream` sets for a missing or malformed verdict, a process that broke or was stopped, a session with no result and the provider's limit that SAL-PL-18g recognises, and which `FakeProvider` can be scripted to set; `Driver.cs` records the flag in a new field of `StepFinished` in `Events.cs`, which a log from before reads as unset; the engine still counts such a step as failed; tests in the tests of both providers cover each case, and tests in `Salon.Engine.Tests` and `Salon.Core.Tests` cover the field being recorded and an old log being read; SAL-PL-20b says what the flag and the field mean under "Adapter contract" in `docs/salon/design.md`.
  Size: unmarked. SAL-TK-227 (237,735 weighted tokens): merged.
- **c** **Salon runs probes.** SAL-PL-20c adds `salon eval probes` and `salon eval pin` in a new `src/Salon.Cli/EvalCommand.cs` reached from `Program.cs` and named in the usage text, and in `src/Salon.Eval` a runner for three kinds of probe (a conversation turn, an authoring step and a verifying step), each built by the product's own functions, run on the provider in a temporary folder with tools that record and do nothing, and scored as "The author's choices" says; the command takes a model, a number of repeats, a required `--budget`, case names and a run to resume, prints the estimate before it spends and the comparison after, and refuses to run inside a task's step; tests with `FakeProvider` cover scoring, the cap, resuming and each refusal, in the tier `TestTierTests` requires; SAL-PL-20c describes both commands, the probes, the cap and the refusal in the subsection "Evals" of `docs/salon/design.md`.
  Size: large. SAL-TK-230 (562,063 weighted tokens): merged.
- **d** **Probe the owner and the Desk.** SAL-PL-20d adds case files under `src/Salon.Eval/Cases/owner` and `src/Salon.Eval/Cases/desk` in pairs: an owner told a step is ready calls `brief`, and one told nothing is ready does not; an owner told a check failed on the plan's branch for a fault inside the territory calls `mend`, and one told of a fault the plan cannot settle calls `pass_up` and not `mend`; a Desk asked for work calls `propose_task`, and one asked only how tasks stand does not; the messages are made by `Owner.cs` and `Desk.cs`, and any wording that is composed only inside `OwnerRoom` or `DeskRoom` moves to those files so that product and probe share it; first-tier tests check that every case builds its text.
  Size: unmarked. SAL-TK-233 (1,164,716 weighted tokens): merged.
- **e** **Probe the author.** SAL-PL-20e adds case files under `src/Salon.Eval/Cases/author` in pairs: an author given a task that cannot be done as asked calls `cannot_do`, and an author given a close task that can be done changes the files and does not call `cannot_do`; each prompt is built by `PromptBuilder.Build` from a made step and task state over a few files the case holds; first-tier tests check that every case builds its prompt and offers the tools a real step of that kind is offered.
  Size: unmarked. SAL-TK-234 (319,751 weighted tokens): merged.
- **f** **Calibrate the reviewer.** SAL-PL-20f adds `salon eval review` to `EvalCommand.cs` and case files under `src/Salon.Eval/Cases/review`, at least eight differences with one planted fault each (plausible wrong logic, a part of the task left out, a test that asserts nothing, a test weakened to pass, a change the task did not ask for, a description claiming what the change lacks, and two faulty plan documents for the plan reviewer) and at least four sound ones, each with its task and the kind of its fault; the report counts, by kind and model, faults passed, sound changes failed, failures whose findings do not name the faulty file, and blocked reviews, and prints the findings of each miss; a case's verifying prompt is built as a real review's is; first-tier tests with `FakeProvider` cover each count; SAL-PL-20f describes the command, the cases and the counts in the subsection "Evals" of `docs/salon/design.md`.
  Size: large. SAL-TK-235 (713,966 weighted tokens): merged.
- **g** **Logs say which text judged.** SAL-PL-20g defines in `src/Salon.Core` one function giving the mark of a role's instructions and one giving the mark of all templates under `Texts`; `Driver.cs` records both marks and the build's version, where the build knows one, on `StepStarted` in `Events.cs`, and a log from before reads with them empty; the task summary names the marks of each reviewing step's last attempt; tests cover a changed instruction giving a changed mark and an old log reading; SAL-PL-20g says what is recorded and what the summary names under "Task summary" in `docs/salon/design.md`.
  Size: unmarked. SAL-TK-238 (209,855 weighted tokens): merged.
- **h** **Reviews against the person.** SAL-PL-20h adds `salon eval reviews` to `EvalCommand.cs`, which spends nothing and reads this machine's task logs through the reader of SAL-PL-15d or `TaskArchive`: for each mark, role and model it counts reviews that passed and were then sent back or rejected by the person at a gate, and reviews that passed and were approved, lists the former with the person's reason, counts apart the reviews whose `StepFinished` says, by the field of SAL-PL-20b, that the reviewer gave no answer, and says which logs it could not read; tests over made logs cover each count; SAL-PL-20h describes the command in the subsection "Evals" of `docs/salon/design.md`.
  Size: unmarked. SAL-TK-239 (449,580 weighted tokens): merged.
- **j** **Run the fixed tasks.** SAL-PL-20j adds `salon eval tasks` to `EvalCommand.cs`, a small fixture repository under `src/Salon.Eval/Cases/repository` (its salon configuration held under another name and put in place in the copy) and five to eight tasks tagged `regression` or `failure-mode`, among them one that cannot be done; the runner copies the fixture to a temporary folder, makes it a git repository, runs each task with `Driver` and a data folder of the run up to its first wait for a person, then runs the task's known-answer check, which the task's agents never see, and scores from the log one column each for the known answer, the review verdicts, the checks, `cannot_do`, weighted tokens against the case's limit and steps run; a run is `blocked` where the log shows a task stopped at the provider's limit, or a last attempt of a step whose `StepFinished` says, by the field of SAL-PL-20b, that the agent gave no answer; `salon eval pin` and the comparison cover these results; tests with `FakeProvider` cover each column and each of the four results; SAL-PL-20j describes the command, the fixture tasks and the columns in the subsection "Evals" of `docs/salon/design.md`.
  Size: large. SAL-TK-240 (409,173 weighted tokens): merged.
- **k** The person runs `salon eval probes` with three repeats from a build of the plan's branch on the `strong` model, pins the baseline, commits `evals/`, and notes what the run cost against the estimates under "What a probe of one turn costs".
  Done, and by no task of the plan.
- **n** Deferred by the person, 2026-12-09: "at that budget the sonnet probes are fine, but let's defer opus and fixture for now." The person runs `salon eval review` on the `verifier` model and `salon eval tasks`, each with three repeats from a build of the plan's branch, pins the baseline, commits `evals/`, and notes what each run cost against the estimates under "What a probe of one turn costs".
  Dropped.
- **m** The person reads the report of `salon eval probes` and the output of `salon eval reviews`, checks that every blocked result is a case of no answer and that the stated noise floor is narrow enough to show a change worth knowing, and decides whether the probe cases are worth keeping. The calibration of the reviewer and the fixture tasks were not run, so the reviewer's counts do not yet bear on choice 72 of SAL-TK-202.
  Landed 2026-12-09T13:29:53Z.

## Mends

- SAL-TK-253: merged.

## Landings

- 2026-12-09T13:29:48Z gate m: approved by cowtrix.
- 2026-12-09T13:29:53Z gate m: landed.

## Carried after taking in

- 2026-12-05T03:53:29Z checks at 276a4afc71c7. No check was run there. Carried: 'build' passed at 50fece0b2598 (3 paths changed since); 'test' passed at 50fece0b2598 (3 paths changed since).

## Changes

- 2026-12-09T12:33:38Z change 1 proposed: Per the person, 2026-12-09: only the probes run now on the strong model; the reviewer calibration and fixture tasks are deferred in a dropped step n, and the gate reads only the probes report and `salon eval reviews`.
  - Changed k, which was: - [ ] [[k]] {after d, e, j; human, spends} The person runs `salon eval probes`, `salon eval review` and `salon eval tasks` with three repeats from a build of the plan's branch, pins the baseline, commits `evals/`, and notes what each run cost against the estimates under "What a probe of one turn costs".
  - and would be: - [ ] [[k]] {after d, e, j; human, spends} The person runs `salon eval probes` with three repeats from a build of the plan's branch on the `strong` model, pins the baseline, commits `evals/`, and notes what the run cost against the estimates under "What a probe of one turn costs".
  - Added: - [ ] [[n]] {after k; human, spends, dropped} Deferred by the person, 2026-12-09: "at that budget the sonnet probes are fine, but let's defer opus and fixture for now." The person runs `salon eval review` on the `verifier` model and `salon eval tasks`, each with three repeats from a build of the plan's branch, pins the baseline, commits `evals/`, and notes what each run cost against the estimates under "What a probe of one turn costs".
  - Changed m, which was: - [ ] [[m]] {after k; gate} The person reads the three reports and the output of `salon eval reviews`, checks that every blocked result is a case of no answer and that the stated noise floor is narrow enough to show a change worth knowing, and decides whether the cases are worth keeping and whether the reviewer's counts call for choice 72 of SAL-TK-202 to be taken again.
  - and would be: - [ ] [[m]] {after k; gate} The person reads the report of `salon eval probes` and the output of `salon eval reviews`, checks that every blocked result is a case of no answer and that the stated noise floor is narrow enough to show a change worth knowing, and decides whether the probe cases are worth keeping. The calibration of the reviewer and the fixture tasks were not run, so the reviewer's counts do not yet bear on choice 72 of SAL-TK-202.
- 2026-12-09T12:36:02Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

4,856,614 of 8,000,000 weighted tokens used: 4,361,844 by its tasks, 494,770 by its owner's turns.
- Approved with 8,000,000 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in AGENTS.md.

By task, as each task's log shows it:

- SAL-TK-223: waited 1, review finding 1.
- SAL-TK-227: review finding 1.
- SAL-TK-230: review finding 1.
- SAL-TK-233: broke off 2, nothing new 3, waited 1, review finding 3.
- SAL-TK-234: waited 1, review finding 1.
- SAL-TK-235: refused 1, nothing new 1, waited 1, review finding 1.
- SAL-TK-238: waited 1, review finding 1.
- SAL-TK-239: nothing new 1, review finding 2.
- SAL-TK-240: review finding 1.
- SAL-TK-253: review finding 1.
