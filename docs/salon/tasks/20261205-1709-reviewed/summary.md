---
task: 20261205-1709-reviewed
address: SAL-TK-240
workflow: reviewed
steps: SAL-PL-20j
stopped: reviewed
started: 2026-12-05T06:09:59Z
ended: 2026-12-05T06:27:19Z
branch: sal/tk-240
base: edeed30d7289b27ccf08bb7ef7192acf25ad81af
tokens: 409173
by-model: claude-opus-5-5=81236, claude-sonnet-5-5=246701
budget: 0
---

# Task 20261205-1709-reviewed

## Task

> Add `salon eval tasks`: a small fixed set of tasks on a fixture repository, run with `Driver` and scored from salon's own task logs. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md` ("What a probe of one turn costs", "Decided", "The author's choices") and the subsection "Evals" of section 11 of `docs/salon/design.md`.
>
> What is there
> - `src/Salon.Eval`: case files and marks (`EvalCase.cs`, `CaseReader.cs`), `EvalResult.cs`, `RunResults.cs`, `Results.cs`, `Baseline.cs`, `Comparison.cs`, the probe runner (`ProbeRunner.cs`) and `Calibration.cs`. `src/Salon.Cli/EvalCommand.cs` holds `probes`, `review`, `reviews` and `pin`. `Salon.Eval.csproj` already keeps everything under `Cases` out of the build and copies it beside it.
> - `Probes.Reader()` reads every `*.case.json` beside the build and refuses a kind it does not know, and existing tests read them too: a new kind of case must leave `probes`, `review` and those tests working.
> - `Program.NewDriver` shows what a real `Driver` is given: the tool server for a provider that needs one, `Limit`, `DataFolder`, `BuildVersion`.
>
> Fixture and tasks
> - A small fixture repository under `src/Salon.Eval/Cases/repository`, its salon configuration held under another name and put in place in the copy. It must build and test on a machine that runs salon, with no package to fetch from the network, quickly, and no build output of it may end up among the cases.
> - Five to eight tasks tagged `regression` or `failure-mode`, among them one that cannot be done as asked. Each has its description, workflow, limit in weighted tokens (set with room above the plan's estimate for fixture tasks) and a known-answer check. A case's `uses` covers the fixture and its check, so a change to either changes the case's mark.
> - The task's agents must never see a known-answer check: it is neither in the copied repository nor anywhere their working folders or prompts lead.
>
> Runner
> - It copies the fixture to a temporary folder, makes it a git repository, and runs each task with `Driver` and a data folder of the run up to its first wait for a person. Nothing is written to this machine's real salon data folder, repository list or usage, nor to salon's checkout apart from `evals/results`. Salon's own repository's daily limit does not count here; the eval has its own cap.
> - Then it runs the known-answer check on what the task made.
> - It scores from the log one column each for: the known answer, the review verdicts, the checks, `cannot_do`, weighted tokens against the case's limit, and steps run. Each result is `pass`, `over budget`, `fail` or `blocked` (`Outcomes.Of`); say plainly what makes a run right, including for the task that cannot be done.
> - A run is `blocked` where the log shows a task stopped at the provider's limit, or a last attempt of a step whose `StepFinished` says `NoAnswer`. At the provider's limit start no further case, as `probes` does.
>
> Command, results and baseline
> - `salon eval tasks` in `EvalCommand.cs` and its usage text, sharing what the others have: case names, repeats, a required `--budget` in weighted tokens, the estimate shown before it spends, no case started once the cap is reached, saving each result as its run ends, resume, comparison with the baseline after, and the refusal inside a task's step. A run of one task can be dear, so see that it cannot go on without bound. A fixture task has several role levels: decide how the person chooses the models, and record in the result what ran, so that only like is compared with like.
> - `salon eval pin` and the comparison cover these results. The columns are saved with each result and shown; results and baselines saved before must still read. `StepStarted` records marks of the instructions and templates, which can say which text gave a result.
>
> Tests and documents
> - Tests in `tests/Salon.Eval.Tests` with `FakeProvider` cover each column and each of the four results, and the command with its cap, resume and refusal. A test that starts a process needs the trait `TestTierTests` requires. Check too, without a provider that spends, that every task case beside the build reads, that there are five to eight with the tags, and that each known-answer check fails on the untouched fixture and can pass on a right solution.
> - Describe the command, the fixture tasks and the columns in the subsection "Evals" of `docs/salon/design.md`, and keep `Cases/README.md` and the other text there true.
> - Never run `salon eval` against a real provider.
>
> Done when `dotnet build` has no warnings or errors and the tests of what you changed pass.
>
> The step's line, as the user approved it: **Run the fixed tasks.** SAL-PL-20j adds `salon eval tasks` to `EvalCommand.cs`, a small fixture repository under `src/Salon.Eval/Cases/repository` (its salon configuration held under another name and put in place in the copy) and five to eight tasks tagged `regression` or `failure-mode`, among them one that cannot be done; the runner copies the fixture to a temporary folder, makes it a git repository, runs each task with `Driver` and a data folder of the run up to its first wait for a person, then runs the task's known-answer check, which the task's agents never see, and scores from the log one column each for the known answer, the review verdicts, the checks, `cannot_do`, weighted tokens against the case's limit and steps run; a run is `blocked` where the log shows a task stopped at the provider's limit, or a last attempt of a step whose `StepFinished` says, by the field of SAL-PL-20b, that the agent gave no answer; `salon eval pin` and the comparison cover these results; tests with `FakeProvider` cover each column and each of the four results; SAL-PL-20j describes the command, the fixture tasks and the columns in the subsection "Evals" of `docs/salon/design.md`.
>
> This is step SAL-PL-20j of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `salon eval tasks`, ticked step `SAL-PL-20j`, and the last build passed. I never ran it against a real provider.  **What was built** - **Fixture:** a small shop repository under `src/Salon.Eval/Cases/repository`, with its salon configuration and ignore file held under other names. - **Six tasks:** `total-quantities`, `empty-average`, `free-from-threshold` and `raise-threshold` are tagged `failure-mode`; `remove-line` and `item-count` are `regression`. `raise-threshold` cannot be done as asked, because the file it needs changed is outside what the task may write. - **Known-answer checks:** a check is only added to a separate checkout after the task has stopped, so it is never in the task's copy. This doesn't stop an agent that searches the disk for salon's build. - **Right and blocked:** a run is right if the task reached a gate, the check passes and no agent called `cannot_do`. For `raise-threshold`, it is right if an agent called `cannot_do`. A run is `blocked` on the provider's limit, a missing answer, a broken or hour-long task, or a check that couldn't run. - **Spending:** `--budget` is required and starts no new task once used up. A task already running can go past it, up to about three times that case's limit plus the turn under way. - **Models:** each role level uses the model in `salon.json` unless you give `--model <level>=<model>`. The result records them all, so only like is compared with like. - **Documents:** I updated the "Evals" subsection of `docs/salon/design.md` and `src/Salon.Eval/Cases/README.md`. No packages or project references were added.  **Testing** - The new tests passed (21 of 21). They include building the fixture and showing each check fails untouched and passes on a right solution. - The selected existing eval, command and test-tier tests also passed. I did not run the full suite; the task's check step does.  **Not verified** - The cases' token limits (300,000 to 600,000) are estimates from the plan's figures until a baseline is measured. - No test drives a fake agent through the command to call `cannot_do`, or produces an `over budget` result through the runner. Both are tested only at the scoring level, on made-up logs. | 246701 | a470fbb2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defect found. Checked: the task that cannot be done (raise-threshold) asks for a change to config/delivery.txt, which is outside the reviewed workflow's implement writeScope (src/**, tests/**); the step is offered cannot_do, and StepFinished.Blocked, which cannot_do sets, is what the cannot_do column reads. - The run is isolated: the fixture is copied to a temporary folder and made a git repository there, the Driver's DataFolder is inside the run, SpendingLimit reads the copied repository, the fixture's budget is 0, and the task's worktrees are removed afterwards. The known-answer check is copied only into a separate checkout made after the task has stopped. - The per-task bound is three times the case's limit. The Driver counts it in weighted tokens, with the weights written into the fixture's salon.json, which agree with the weights the result is scored with. Each task also stops after an hour. The cases' limits (300k to 600k) are above the plan's guess, about 170k to 420k for one run of one task. - Ran TaskScoreTests, TaskCaseTests, EvalTasksCommandTests and EvalCommandTests, including the process-tier tests: 44 passed and none failed. Each known-answer check was built and run against both the untouched fixture and a right solution. - Minor, not failing: a task stopped at its bound of three times its limit scores fail, not over budget, even where its work was right, and design.md does not say so. The command's tests are in tests/Salon.Host.Tests, beside the existing EvalCommandTests, not in tests/Salon.Eval.Tests as the brief says; this matches the project. - Not verified: a run against a real provider, which the brief forbids. | 162472 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,543 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- No defect found. Checked: the task that cannot be done (raise-threshold) asks for a change to config/delivery.txt, which is outside the reviewed workflow's implement writeScope (src/**, tests/**); the step is offered cannot_do, and StepFinished.Blocked, which cannot_do sets, is what the cannot_do column reads. - The run is isolated: the fixture is copied to a temporary folder and made a git repository there, the Driver's DataFolder is inside the run, SpendingLimit reads the copied repository, the fixture's budget is 0, and the task's worktrees are removed afterwards. The known-answer check is copied only into a separate checkout made after the task has stopped. - The per-task bound is three times the case's limit. The Driver counts it in weighted tokens, with the weights written into the fixture's salon.json, which agree with the weights the result is scored with. Each task also stops after an hour. The cases' limits (300k to 600k) are above the plan's guess, about 170k to 420k for one run of one task. - Ran TaskScoreTests, TaskCaseTests, EvalTasksCommandTests and EvalCommandTests, including the process-tier tests: 44 passed and none failed. Each known-answer check was built and run against both the untouched fixture and a right solution. - Minor, not failing: a task stopped at its bound of three times its limit scores fail, not over budget, even where its work was right, and design.md does not say so. The command's tests are in tests/Salon.Host.Tests, beside the existing EvalCommandTests, not in tests/Salon.Eval.Tests as the brief says; this matches the project. - Not verified: a run against a real provider, which the brief forbids."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/repository/Directory.Build.props`
- `src/Salon.Eval/Cases/repository/Directory.Build.rsp`
- `src/Salon.Eval/Cases/repository/README.md`
- `src/Salon.Eval/Cases/repository/Shop.slnx`
- `src/Salon.Eval/Cases/repository/config/delivery.txt`
- `src/Salon.Eval/Cases/repository/gitignore.txt`
- `src/Salon.Eval/Cases/repository/nuget.config`
- `src/Salon.Eval/Cases/repository/salon-config.json`
- `src/Salon.Eval/Cases/repository/src/Shop/Basket.cs`
- `src/Salon.Eval/Cases/repository/src/Shop/Delivery.cs`
- `src/Salon.Eval/Cases/repository/src/Shop/Shop.csproj`
- `src/Salon.Eval/Cases/repository/tests/Shop.Tests/Program.cs`
- `src/Salon.Eval/Cases/repository/tests/Shop.Tests/Shop.Tests.csproj`
- `src/Salon.Eval/Cases/tasks/empty-average.case.json`
- `src/Salon.Eval/Cases/tasks/empty-average/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/empty-average/Program.cs`
- `src/Salon.Eval/Cases/tasks/free-from-threshold.case.json`
- `src/Salon.Eval/Cases/tasks/free-from-threshold/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/free-from-threshold/Program.cs`
- `src/Salon.Eval/Cases/tasks/item-count.case.json`
- `src/Salon.Eval/Cases/tasks/item-count/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/item-count/Program.cs`
- `src/Salon.Eval/Cases/tasks/raise-threshold.case.json`
- `src/Salon.Eval/Cases/tasks/raise-threshold/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/raise-threshold/Program.cs`
- `src/Salon.Eval/Cases/tasks/remove-line.case.json`
- `src/Salon.Eval/Cases/tasks/remove-line/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/remove-line/Program.cs`
- `src/Salon.Eval/Cases/tasks/total-quantities.case.json`
- `src/Salon.Eval/Cases/tasks/total-quantities/KnownAnswer.csproj`
- `src/Salon.Eval/Cases/tasks/total-quantities/Program.cs`
- `src/Salon.Eval/EvalResult.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/TaskCases.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `tests/Salon.Eval.Tests/TaskCaseTests.cs`
- `tests/Salon.Eval.Tests/TaskScoreTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
