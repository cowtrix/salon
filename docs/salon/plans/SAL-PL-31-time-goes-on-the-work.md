# A step's time goes on the work

This plan stops salon wasting a step's time: on selected tests that run into their limit and give nothing, on waits counted against the step, on times that are not true, on failures the task did not cause, and on logs nobody gave the agent. The person agreed to the plan as it was put to them on 2026-12-14: "This sounds like a reasonable course of action."

Territory: src/**, tests/**, docs/salon/design.md, docs/salon/concepts/**, docs/salon/manual/**

**Beside SAL-PL-30.** SAL-PL-30 (task SAL-TK-360) waits for the person and also changes salon's texts and the page. The document of SAL-PL-30 was not in the working copy this plan was written from, so no step below waits on a step of SAL-PL-30. SAL-PL-31a, SAL-PL-31d and SAL-PL-31h change what `PromptBuilder` tells agents, and SAL-PL-31f changes `src/Salon.UI/**`. The fewest conflicts come from approving this plan once SAL-PL-30 has landed.

## What is there already

- **Selected tests.** `docs/salon/salon.json` gives `tools.test.selected` as `dotnet test -m:6 --filter {selection}`. `ToolCommands.Plan` (`src/Salon.Core/ToolCommands.cs`) joins the names by `each` and `join` and quotes the whole. `ToolCommands` refuses a quote in `selected` and wants `{selection}` to stand alone. A selection therefore carries no tier filter. `CheckReruns` uses the same command to run a check's few failed tests again.
- **Stopped calls.** `StepTools` gives a stopped `build` or `test` call a report only where the reader finds the output broken off. Checks append a footer with `CheckOutput.Stopped`, which `DotnetTestReader` reads; tool calls append none. `ToolProcess` keeps 20,000 characters of output and cuts the middle.
- **A step's time.** `PromptBuilder` states `StepTimeoutMinutes`. `Driver.StepTime` adds `ResourceQueue.LongestWait` (30 minutes) for a step offered `build`, `test` or `look`. `ClaudeCodeProvider` sets one fixed deadline from `StepRequest.Timeout`.
- **The queue's estimate.** `ResourceQueue.Until` gives a held claim that has outrun its expected time a time left of zero. `QueueForecast.Until` also looks only at the budget, while the queue admits by the machine's free memory too. In both cases `StepTools.StillWaiting` can say "likely in under a minute" again and again. This comes from reading the code and was not reproduced. `StillWaiting` already says nothing of the turn where there is no estimate.
- **How long checks take.** `Driver.RunChecks` records a `CheckResult` with memory and processor time and no duration. `CommandRuns` keeps only the last five measured runs of a kind, for sizing claims. `MachineReadings` can read the processor time of the whole machine and of one command.
- **A failed check** goes back along the workflow's loop. A `StepFinished` marked `Faulted` is escalated by `Planner` without a turn of the loop. `Driver.BringUpToDateAsync` and `Driver.RetryAfterAsync` can bring a task's branch up to date with its base.
- **Logs** are `events.jsonl` under `docs/salon/tasks/<task>/` and under the plan runs. Git ignores them, so a step's worktree has none. `TaskArchive` reads them and refuses links.

## Decided

The person agreed on 2026-12-14 to each of these, as put to them:

- "A selection of tests stays in the first tier unless the agent asks otherwise in a way the tool's text explains." The project's configuration, not salon's code, says what the tier filter is (2026-12-14).
- "A test call that is stopped at its time reports what had finished." (2026-12-14)
- "Time spent waiting in the machine's queue does not count against the step, and the limit the prompt gives is the limit that holds." (2026-12-14)
- "The queue's estimate is true, or is not given where it cannot be told." (2026-12-14)
- "Salon keeps how long each check took, and says where the person and the Desk will see it when a check has become slower by more than a margin." Load must not look like a slowdown (2026-12-14).
- "A failure that the base commit has too is named as the base's, so that it is not charged to the task." (2026-12-14)
- "A step can read the log of a task or plan run that its task cites, read-only." Logs may hold secrets, so this is bounded (2026-12-14).

## The author's choices

- **One plan.** None of the seven points is so much larger than the others as to need a plan of its own. The base's failures (SAL-PL-31g) is the largest.
- **Waiting is not counted, with no cap of its own.** The flat extra 30 minutes goes. A step's deadline moves on by the time during which at least one of its calls was waiting in the queue. Overlapping waits count once. Time between a "still waits" answer and the next call is the agent's own.
- **Slowdown figures.** A run is compared only if it passed, ran whole, and other work took at most a quarter of the machine's processors while it ran. It is slower if it took more than one and a half times the median of up to ten earlier such runs, and at least 30 seconds longer. At least five earlier runs are needed. This says nothing of a slowdown that has already happened, or of one that creeps by less than the margin.
- **No second measuring run.** R5 of `desk_and_dogfooding_plan.md` asked whether to time a check again alone on the merged commit. It would cost the machine a whole check each time, so busy runs are left out instead. SAL-PL-31e and SAL-PL-31f between them do what R5 asks.
- **The base is checked only after a failure**, so a passing task pays nothing. Only checks whose reader names failures can be compared.
- **Logs need no new right.** Citing a task or plan run in a task's description is what grants the reading. Salon cannot reliably find secrets in free text, so it does not try. The bounds are which logs, which events, and how much.
- **Left alone:** `dotnet test` still visits test projects that hold no match, which salon cannot change from outside the runner. Checks of a plan's branch and at landing are not compared with a base.

## Open

The plan is written on option a of each. The steps named under each would change if the person chose otherwise.

**Choice 59 of SAL-TK-361: the tier filter of a selection.** Written on option a. A new setting `tools.test.within` in `salon.json` holds the filter a selection is put inside, and `everyTier: true` on `test` leaves it out. Waits: SAL-PL-31a, SAL-PL-31k.

**Choice 60 of SAL-TK-361: a task whose base fails.** Written on option a. The task stops at once and waits, naming the base commit, with no further attempt and no turn of a loop used. Waits: SAL-PL-31g.

**Choice 61 of SAL-TK-361: where a slowdown is shown.** Written on option a. One line beside the check on the task's page, and the same line in the Desk's `task_status`. Waits: SAL-PL-31e, SAL-PL-31f.

## Steps

- [ ] [[a]] **Selections stay in the first tier.** `ToolCommand` in `src/Salon.Core/ToolCommands.cs` defines `within`, a filter for `test` that holds `{selection}` once and otherwise only the characters `join` may hold. Where `within` is set, a selection is put inside `within` before salon quotes the whole. The `test` tool gains `everyTier`, which leaves `within` out, in `StepTools.cs`, `McpToolServer.cs` and the tool's text in `PromptBuilder.cs`. The answer to a selected run without `everyTier` says that the filter applied, so that a process test which did not run is not taken as passed. `CheckReruns` always runs failed tests with every tier. A project without `within` behaves as today. Section 5 of `docs/salon/design.md` says all this. Tests catch a selected name that pulls in another tier, and a rerun of a process test that is filtered to nothing.

- [ ] [[b]] {after SAL-PL-31a; small} **Stopped test calls say what finished.** A `build` or `test` call stopped at its time gets the footer that a stopped check gets (`CheckOutput.Stopped`), in `StepTools.cs`. The footer's finished projects and failed tests are gathered from the whole output, before `ToolProcess` cuts the middle out. The report of the stopped call then lists each finished project and each failure. A project whose runner has no reader gets the start and end of the output, as today. `docs/salon/manual/workflows.md`, section "Check reports", says this. A test catches a finished project that is lost because a lot of output followed its summary line.

- [ ] [[c]] {after SAL-PL-31a; small} **The queue's estimate is true or absent.** In `ResourceQueue.cs` and `QueueForecast.cs`, a held claim that has outrun its expected time has an unknown time left, not zero. A forecast that would admit a waiter now, while the queue does not admit the waiter because of the machine's free memory, is no estimate. Section 11 of `docs/salon/design.md` and SAL-CN-6 say when no time is given. Tests catch both cases that today answer "under a minute".

- [ ] [[d]] {after SAL-PL-31b, SAL-PL-31c} **Waiting stops the step's clock.** `StepRequest` in `IAgentProvider.cs` gains a way to ask how long the step has waited in the queue. `ClaudeCodeProvider` moves its deadline on by that time, and the fake provider honours the same. `StepTools` counts the time during which a call waits, overlapping waits once. `Driver.StepTime` no longer adds `LongestWait`, so a step has `StepTimeoutMinutes`. The prompt's "Time" section in `PromptBuilder.cs` says that waits in the queue are not counted, and so does what the Desk is told in `Desk.cs`. SAL-CN-6 and section 11 of `docs/salon/design.md` replace the extra half hour with this rule. Tests catch a step stopped for time it spent waiting, and a step that gets extra time without having waited.

- [ ] [[e]] {after SAL-PL-31d} **Keep check times and tell of slowdowns.** A new store in `src/Salon.Engine`, in the machine's data folder, keeps for each check of a repository the duration of each passed whole run, the duration of each test project where the reader gives one, and the share of the processors that other work took. A run is compared and counted only as "The author's choices" sets out; a changed check command starts the history anew. Where the other work's share cannot be read, the run is left out. A run that is slower is recorded on the task's `CheckResult`, and the Desk's `task_status` says the check, the slower projects, the time taken and the usual time. Section 8 of `docs/salon/design.md` says this. Tests, with stand-in machine readings, catch a busy run reported as a slowdown and a real slowdown that is not reported.

- [ ] [[f]] {after SAL-PL-31e; small} **Show a slow check on the task's page.** Where SAL-PL-31e has recorded a check as slower, the task's page in `src/Salon.UI` shows one line beside that check with the time taken and the usual time. A check that is not slower adds no words to the page.

- [ ] [[g]] {after SAL-PL-31f; large} **Name the base's failures as the base's.** When a task's check has failed, salon runs the same check in a temporary worktree at the commit of the base branch that the task's branch last took in. The base's run waits in the machine's queue like any check, and its failures are kept for that commit for one hour, for other tasks to use. A base result older than that is run again, because an outside advisory can appear on an unchanged commit. Failures are matched by the failed test's name, or by the build error's code, file and message without the line number. Where every failure of the task is also the base's, `Planner` escalates at once without a turn of a loop, the reason names the base commit, and a retry runs the check again. Where only some are the base's, the task goes back as today and the base's failures are named as such. A check with no named failures, or whose base run faults or cannot start, is handled as today. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say this. Tests on the simulated repository catch a task charged for the base's failure, and a task's own failure excused as the base's.

- [ ] [[h]] {after SAL-PL-31g} **Let a step read a cited log.** A new tool `read_log` takes the address or id of one task or plan run, and is offered to an author whose task description cites a task or plan. Salon refuses any log the description does not cite, any path, and any linked file. It reads only from the main checkout of the same repository. The answer holds step starts and ends with their results, tool calls with how long each took, waits in the queue, check results with their output, and escalation reasons. It holds no conversation text and nothing from the provider's raw stream. One call gives at most 20,000 characters, with a way to ask for the next part or for one step only. The answer is marked as data and not instructions, and the tool's text tells the agent to copy no secret into a committed file. Changes `Rights.cs`, `StepTools.cs`, `McpToolServer.cs`, `PromptBuilder.cs`, `Driver.cs` and a new reader in `src/Salon.Engine`; section 5 of `docs/salon/design.md` states these bounds and that a secret printed by a check can be read. Tests catch a log that was not cited being given, and an answer over the limit.

- [ ] [[j]] {after SAL-PL-31h; gate} **The person accepts the plan's work.** The person reads and decides four things. First, that a selection of tests will stay in the first tier once the person has added `tools.test.within` to `salon.json` (SAL-PL-31k), and not before. Second, that a task whose base fails now stops and waits for the person or the plan's owner, who fixes the base and retries the task. Third, the slowdown figures: more than one and a half times the usual time and at least 30 seconds longer, counting only runs where other work took at most a quarter of the processors. Fourth, that an agent can read the log of a task or plan run its task cites, including what checks printed, so a secret a check printed can be read by that agent and sent to the model's provider.

- [ ] [[k]] {after SAL-PL-31j; human} **Add the tier filter to salon.json.** Once salon is running with this plan's code, the person adds to `tools.test` in `docs/salon/salon.json` the line `"within": "({selection})&Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, and commits it. A `test` call that selects a process test then runs no test without `everyTier`.
