---
task: 20261215-0200-reviewed
address: SAL-TK-403
workflow: reviewed
steps: SAL-PL-33m
stopped: reviewed
started: 2026-12-14T15:00:29Z
ended: 2026-12-14T15:51:00Z
branch: sal/tk-403
base: de292309d44abd900b12f130585df726d3045e06
tokens: 1476681
by-model: claude-opus-5-5=372851, claude-sonnet-5-5=730979
budget: 0
---

# Task 20261215-0200-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your step's approved line is added to this brief and is the full specification. SAL-PL-33h, j, k and p are merged, so the fallbacks left are to be found in `src` as it is now.
>
> WHERE
> - The registrations: src/Salon.Cli/Composition.cs, `AddSalonEngine` (src/Salon.Engine/EngineServices.cs), `HostApp` (src/Salon.Host/HostApp.cs) and the composition of `Salon.Eval`'s runs. Search `src` for any other place that makes these things.
> - `ICommandRunner` and `ShellCommandRunner` are in src/Salon.Engine/CommandRunner.cs.
> - `DriverSourceControlSourceTests` is in tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs.
> - B5 is in docs/salon/plans/test_tiers_plan.md.
>
> WATCH
> - A fallback can be a default value, an overload that fills the thing in, or a `??` on a null argument.
> - Where a caller now has to write a value, it writes what the fallback gave before, so that salon behaves the same.
> - The tests are callers too.
> - TestTierTests, tests/Salon.Core.Tests/RealUseTests.cs and CommandsKeepToWhatTheyAreGivenTests read source text; all must still find what they find now.
>
> DONE
> The solution builds with no warnings, the first tier and the process tier pass, salon behaves as before, and tests show that the new scan finds each thing your line says it fails on.
>
> The step's line, as the user approved it: **What a class needs is required.** No constructor or method in `src` falls back where the caller leaves out a clock, a command runner, a provider, source control, a queue, a data folder or a spending limit: each is a required parameter, so that leaving one out does not compile. A caller that wants no queue or no data folder writes null. `ICommandRunner` and `ShellCommandRunner` in `src/Salon.Engine` are made visible to the places that register them. A test beside `DriverSourceControlSourceTests` scans the `.cs` and `.razor` files of `src`. The test fails where code outside the programs' registrations makes one of these things or reads `TimeProvider.System`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow`, and where a class or component takes `IServiceProvider`. The files that register services, the simulation, the mock and the launcher are excepted only where the test names the file and says why. `AGENTS.md` states both rules under "Invariants", and section 5 of `docs/salon/design.md` states both. The step marks B5 of `docs/salon/plans/test_tiers_plan.md` with what now holds.
>
> This is step SAL-PL-33m of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-33m` is built and ticked. The build passes, and so do the first tier and the process tier.  **What changed** - No constructor or method in `src` now fills in a clock, command runner, provider, source control, queue, data folder or spending limit when the caller leaves it out. Each is a required parameter, and callers write the value the fallback used to give. - `ICommandRunner` and `ShellCommandRunner` are now public. - A new test, `RegisteredThingsSourceTests`, fails when code outside the registrations makes one of these things or reads the clock, or a class takes `IServiceProvider`. Its sample lines show that it finds each of these. - `AGENTS.md`, section 5 of `design.md` and B5 of the test tiers plan state what now holds. I left B5 unticked, because that plan wants a reader who didn't build it to check it first. - I added no package or project reference.  **Files the scan excepts** (each with its reason in the test) - `Composition.cs`, `EngineServices.cs` and `HostApp.cs`, which register services. - `Factories.cs`, which makes the spending limit. - `SimulatedSourceControl.cs`, the simulation. - `Salon.Launcher/Program.cs`, which reads the data folder itself.  **For the reviewer** - **One fallback remains:** `StepTools` still creates a `PageLooker` when none is given. It isn't one of the things the step lists. - **What the scan can't see:** it reads text, so something made through an unusual form could slip past. It also doesn't check for new fallbacks on parameters; `AGENTS.md` says that rule is held by its words alone.  **Not verified** - I did not run the slow tier (the install and publish tests). - I did not try the live tests against a real agent. - That salon behaves as before rests on the tests; I did not run salon by hand. | 643512 | c883804a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Providers.ClaudeCode/ClaudeStream.cs:16: the doc of `clock` still says "The machine's when null." This change removed that fallback and made the parameter a required, non-null `TimeProvider`. The comment now describes the very behaviour SAL-PL-33m removes. Delete that sentence. - AGENTS.md ("What a class needs is required") and docs/salon/design.md section 5 say something that is not so: "Only the registrations make one of these or read the machine's clock." `DateTime.UtcNow` is read outside the registrations in src/Salon.Engine/Folders.cs:12 and :26, src/Salon.Engine/BrowserProfile.cs:96, src/Salon.Cli/TaskLauncher.cs:213 and src/Salon.SourceControl.Git/GitProcess.cs:73 and :87. `RegisteredThingsSourceTests` does not look for `DateTime.UtcNow` or `DateTime.Now`, so AGENTS.md's claim that the test finds "the clock" is also too wide. The step's line asks only for `TimeProvider.System`, `DateTimeOffset.Now` and `DateTimeOffset.UtcNow`, so the code need not change. Both documents should name those three reads, or otherwise say what is really held. AGENTS.md goes into every agent's prompt, so a false invariant there misleads later work. - src/Salon.Cli/MachineCommands.cs:129 and :170: the edit dropped the space after the first comma, leaving `.Say(desk,ConversationState.Human, …)` and `.Say(room.Settings,ConversationState.Human, …)`. Both lines had the space before. Put it back. - No change needed, what was found sound: I found no remaining fallback in `src` for a clock, command runner, provider, source control, queue, data folder or spending limit, whether as a default value, a filling overload or a `??`. `OptionalParts` takes `IPageClock? clock = null`, but that is the null-where-absent design of SAL-PL-33p and makes no clock. In the source diff, the callers write what the fallbacks gave before. `StepTools` still falls back to a `PageLooker`, which is not one of the things the step lists. The exception for Factories.cs is named with its reason in the test. - What was checked and what was not: I ran `RegisteredThingsSourceTests`, `DriverSourceControlSourceTests`, `TestTierTests`, `RealUseTests`, `CommandsKeepToWhatTheyAreGivenTests` and the plan runner, machine feed and usage feed tests by name, and all passed. The change.diff file is cut off in tests/Salon.Engine.Tests/PlanGateMovesTests.cs ("111131 more bytes removed"). I read the new scan test and parts of the `TestEngine` helpers from the working directory, but did not review the other test edits past that point as a diff. I did not run the process tier, so the author's word that it passes is not verified. | 256932 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The review's three points are fixed, and the build and the named tests pass. I'm writing up the step's result now.  `SAL-PL-33m` is built and ticked.  **What changed** - No constructor or method in `src` now fills in a clock, command runner, provider, source control, queue, data folder or spending limit when the caller leaves it out. Each is a required parameter, and callers write the value the fallback used to give. - `ICommandRunner` and `ShellCommandRunner` are now public. - A new test, `RegisteredThingsSourceTests`, fails when code outside the registrations makes one of these things, or reads `TimeProvider.System`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow`. It also fails when a class takes `IServiceProvider`. Its sample lines show that it finds each of these. - `AGENTS.md`, section 5 of `design.md` and B5 of the test tiers plan state what now holds. I left B5 unticked, because that plan wants a reader who didn't build it to check it first. - I added no package or project reference.  **Fixed after review** - Removed the out-of-date "The machine's when null" from `ClaudeStream`'s `clock` comment. - The documents now name the three clock reads the test looks for, instead of saying it covers "the clock". `DateTime.UtcNow` is still read elsewhere in `src`, and the step's line does not ask for that to change. - Put back the two missing spaces in `MachineCommands.cs`.  **Files the scan excepts** (each with its reason in the test) - `Composition.cs`, `EngineServices.cs` and `HostApp.cs`, which register services. - `Factories.cs`, which makes the spending limit. - `SimulatedSourceControl.cs`, the simulation. - `Salon.Launcher/Program.cs`, which reads the data folder itself.  **Limits** - `StepTools` still creates a `PageLooker` when none is given. It isn't one of the things the step lists. - The scan reads text, so something made through an unusual form could slip past. It also doesn't check for new fallbacks on parameters; `AGENTS.md` says that rule is held by its words alone.  **Verification** - After the review fixes, the build passes. So do the scan tests, `TestTierTests`, `RealUseTests`, `CommandsKeepToWhatTheyAreGivenTests` and the `ClaudeStream` tests. - The whole first tier and the process tier passed on the previous attempt. I did not rerun them, as the changes since are only comments, documents and two spaces. - I did not run the slow tier (the install and publish tests) or the live tests against a real agent. - That salon behaves as before rests on the tests; I did not run salon by hand. | 30999 | b71e81df |
| check | 2 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.AgentsFileTests.Every_project_test_and_typ…` | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: `SAL-PL-33m` is built and ticked. The one check that failed last time now passes.  **The failed check:** `AGENTS.md` wrote `TimeProvider.System`, `DateTimeOffset.Now` and `DateTimeOffset.UtcNow` as code. `AgentsFileTests` reads that form as a member declared in `src`, and these are .NET's own. I reworded them as "`TimeProvider`'s `System` or `DateTimeOffset`'s `Now` or `UtcNow`" and left the test as it was.  **What the work does** - No constructor or method in `src` now fills in a clock, command runner, provider, source control, queue, data folder or spending limit that the caller leaves out. Each is a required parameter, and callers write the value the fallback used to give. - `ICommandRunner` and `ShellCommandRunner` are now public. - A new test, `RegisteredThingsSourceTests`, fails when code outside the registrations makes one of these things or reads one of the three clock values. It also fails when a class takes `IServiceProvider`. Its sample lines show that it finds each of these. - `AGENTS.md`, section 5 of `design.md` and B5 of the test tiers plan state what now holds. I left B5 unticked, because that plan wants a reader who didn't build it to check it first. - I added no package or project reference.  **Files the scan excepts** (the test gives a reason for each) - `Composition.cs`, `EngineServices.cs` and `HostApp.cs`, which register services. - `Factories.cs`, which makes the spending limit. - `SimulatedSourceControl.cs`, the simulation. - `Salon.Launcher/Program.cs`, which reads the data folder itself.  **Limits** - `StepTools` still creates a `PageLooker` when none is given. A `PageLooker` isn't one of the things the step lists. - The scan reads text, so something made in an unusual form could slip past. It also doesn't check for new fallbacks on parameters; `AGENTS.md` says that rule is held by its words alone. - `DateTime.UtcNow` is still read elsewhere in `src`. The step's line does not ask for that to change.  **Verification** - After the rewording, `AgentsFileTests`, `RegisteredThingsSourceTests`, `TestTierTests`, `RealUseTests`, `CommandsKeepToWhatTheyAreGivenTests` and `TextRulesTests` pass. - I did not rerun the whole first tier. In the last check, this was its only failing test. - The process tier passed two attempts ago, and I have not rerun it. The changes since are only comments, documents and two spaces. - I did not run the slow tier (the install and publish tests) or the live tests against a real agent. - That salon behaves as before rests on the tests; I did not run salon by hand. | 24827 | 5ce116b6 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - src/Salon.Cli/EvalCommand.cs:265 and :276: the new `Now = world.Now` changes what salon writes. `ProbeSettings.Now` and `TaskSettings.Now` fell back to `() => DateTimeOffset.UtcNow`, and no caller set them. `world.Now` is `_clock.GetLocalNow` (src/Salon.Cli/Program.cs:353), which is there to name a run by local time. `At` in every eval result (ProbeRunner.cs:226, TaskEvals.cs:192) is therefore now written with the machine's local offset, to the run's .jsonl file and, through `salon eval pin`, to the tracked `evals/baseline.json`. The entries I looked at there all end in `+00:00`. The instant is the same, but the brief says a caller now made to write a value writes what the fallback gave before, so that salon behaves the same. Pass UTC instead, for example `Now = () => world.Now().ToUniversalTime()` at both places, and keep local time for the run's name. No test would catch this: the Salon.Host tests give `Now` a zero offset and the Salon.Eval tests give it `UtcNow`. - Earlier findings, all mended: the sentence "The machine's when null." is gone from ClaudeStream.cs; AGENTS.md, design.md section 5 and B5 of test_tiers_plan.md now name the three clock reads that are really held; the spaces at MachineCommands.cs:129 and :170 are back. - No change needed, what was found sound: apart from the finding above, I found no remaining fallback in `src` for the things the step lists, and the source callers I followed pass what the fallbacks gave before. The new scan test covers each kind with a sample line, names each excepted file with its reason, and fails when an exception is no longer used. - What was checked and what was not: I ran `RegisteredThingsSourceTests`, `AgentsFileTests`, `DriverSourceControlSourceTests`, `TestTierTests`, `RealUseTests`, `CommandsKeepToWhatTheyAreGivenTests` and `TextRulesTests`, and all passed. I read the whole source diff and the test diff up to PlanGateMovesTests.cs, where change.diff is cut off ("111524 more bytes removed"); the test edits after that point were not reviewed as a diff. I did not run the process tier. The author says it passed two attempts ago and was not rerun, and the DONE line asks for it to pass, so that rests on the author's word. | 311720 |  |
| implement | 4 | claude-sonnet-5-5 | passed: The review's finding is mended: eval results now record their times in UTC again, as they did before. `SAL-PL-33m` is built and ticked.  **The fix:** `probes` and `tasks` in `EvalCommand.cs` now pass `() => world.Now().ToUniversalTime()`. The run's name still uses local time. The two Host eval tests now give a local time two hours ahead of UTC and assert that saved results are in UTC, so this would be caught for both commands.  **What the work does** - No constructor or method in `src` now fills in a clock, command runner, provider, source control, queue, data folder or spending limit that the caller leaves out. Each is a required parameter, and callers write what the fallback used to give. - `ICommandRunner` and `ShellCommandRunner` are now public. - A new test, `RegisteredThingsSourceTests`, fails when code outside the registrations makes one of these things or reads `TimeProvider.System`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow`. It also fails when a class takes `IServiceProvider`. Its sample lines show that it finds each of these. - `AGENTS.md`, section 5 of `design.md` and B5 of the test tiers plan state what now holds. I left B5 unticked, because that plan wants a reader who didn't build it to check it first. - I added no package or project reference.  **Files the scan excepts** (the test gives a reason for each) - `Composition.cs`, `EngineServices.cs` and `HostApp.cs`, which register services. - `Factories.cs`, which makes the spending limit. - `SimulatedSourceControl.cs`, the simulation. - `Salon.Launcher/Program.cs`, which reads the data folder itself.  **Limits** - `StepTools` still creates a `PageLooker` when none is given. A `PageLooker` isn't one of the things the step lists. - The scan reads text, so something made in an unusual form could slip past. It also doesn't check for new fallbacks on parameters; `AGENTS.md` says that rule is held by its words alone. - `DateTime.UtcNow` is still read elsewhere in `src`. The step's line does not ask for that to change.  **Verification** - After this fix, these pass: `EvalCommandTests`, `EvalTasksCommandTests` (including its two process tests), `RegisteredThingsSourceTests`, `TestTierTests` and `RealUseTests`. - I did not rerun the whole first tier. - **The whole process tier has not been rerun on the code as it is now.** It passed three attempts ago. Since then, the changes have been comments, documents, two spaces, and this UTC fix with its tests. - I did not run the slow tier (the install and publish tests) or the live tests against a real agent. - That salon behaves as before rests on the tests; I did not run salon by hand. - The reviewer's diff was cut off partway through the test changes, so the test edits after `PlanGateMovesTests.cs` have not been reviewed as a diff. | 31641 | 76397ed6 |
| check | 4 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - The last review's finding is mended: src/Salon.Cli/EvalCommand.cs:265 and :276 now pass `() => world.Now().ToUniversalTime()`, so eval results are recorded in UTC as before, and the run's name keeps local time. EvalCommandTests and EvalTasksCommandTests now use a local clock two hours ahead of UTC and assert a zero offset on the saved results, so each would fail without the fix. - No change needed: I read the whole source diff and searched `src` again. I found no default value, filling overload or `??` left for a clock, command runner, provider, source control, queue, data folder or spending limit. The callers I followed (Program, PlanRunner, PlanScheduler, TaskEvals, HostApp) pass what the fallbacks gave before. `IPageClock? clock = null` in OptionalParts marks an absent part of the page and makes no clock. `StepTools` still falls back to a `PageLooker`, which the step does not list. - No change needed: RegisteredThingsSourceTests has a sample line for each kind the step lists, names each excepted file with its reason, and fails when an exception is no longer used. AGENTS.md, design.md section 5 and B5 of test_tiers_plan.md match what is held. The tick on SAL-PL-33m is right. - Not verified: I did not run the process tier as a whole, which the DONE line asks to pass. The author says it passed three attempts ago and was not rerun. What changed since is comments, documents, spacing and the UTC fix with its tests. It should be run by hand before the plan's gate or an install. - Not verified: change.diff is cut off in tests/Salon.Engine.Tests/PlanGateMovesTests.cs ("114312 more bytes removed"), so the test edits after that point were not reviewed as a diff. From the working directory I read only RegisteredThingsSourceTests, parts of the TestEngine helpers and the start of TestTierTests. - What was run: EvalCommandTests, EvalTasksCommandTests, RegisteredThingsSourceTests, DriverSourceControlSourceTests, TestTierTests, RealUseTests, CommandsKeepToWhatTheyAreGivenTests, AgentsFileTests, and the plan runner, scheduler, budget, landing, decline, usage feed, machine feed and Desk notes tests, selected by name. Both runs passed with no failures. | 177050 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,414 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 1: 1 test failed: `Salon.Core.Tests.AgentsFileTests.Every_project_test_and_typ…`. It was run twice: Salon.Core.Tests.AgentsFileTests.Every_project_test_and_type_it_names_is_in_the_code alone did not pass when run again.
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,414 tests passed
- check attempt 4: `build` exited 0: passed
- check attempt 4: `test` exited 0: 7,414 tests passed

## Tool calls

- implement attempt 1: `build` 11, `report` 1, `test` 10, `plan_step` 1, 1 refused
- review attempt 1: `test` 1
- implement attempt 2: `build` 1, `test` 1
- implement attempt 3: `test` 1
- review attempt 2: `test` 1
- implement attempt 4: `test` 2
- review attempt 3: `test` 2

## Session compressions

- implement attempt 1: 3

## Loops

- review back to implement, iteration 1
- check back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 50 were given."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 30999 weighted tokens
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 24827 weighted tokens
- went round: implement attempt 4: reached 4 attempts by loops, send-backs and retries, the 4th being attempt 4; 31641 weighted tokens
- went round: check attempt 4: reached 4 attempts by loops, send-backs and retries, the 4th being attempt 4; 0 weighted tokens
- review finding: review attempt 3: passed with findings: "- The last review's finding is mended: src/Salon.Cli/EvalCommand.cs:265 and :276 now pass `() => world.Now().ToUniversalTime()`, so eval results are recorded in UTC as before, and the run's name keeps local time. EvalCommandTests and EvalTasksCommandTests now use a local clock two hours ahead of UTC and assert a zero offset on the saved results, so each would fail without the fix. - No change needed: I read the whole source diff and searched `src` again. I found no default value, filling overload or `??` left for a clock, command runner, provider, source control, queue, data folder or spending limit. The callers I followed (Program, PlanRunner, PlanScheduler, TaskEvals, HostApp) pass what the fallbacks gave before. `IPageClock? clock = null` in OptionalParts marks an absent part of the page and makes no clock. `StepTools` still falls back to a `PageLooker`, which the step does not list. - No change needed: RegisteredThingsSourceTests has a sample line for each kind the step lists, names each excepted file with its reason, and fails when an exception is no longer used. AGENTS.md, design.md section 5 and B5 of test_tiers_plan.md match what is held. The tick on SAL-PL-33m is right. - Not verified: I did not run the process tier as a whole, which the DONE line asks to pass. The author says it passed three attempts ago and was not rerun. What changed since is comments, documents, spacing and the UTC fix with its tests. It should be run by hand before the plan's gate or an install. - Not verified: change.diff is cut off in tests/Salon.Engine.Tests/PlanGateMovesTests.cs ("114312 more bytes removed"), so the test edits after that point were not reviewed as a diff. From the working directory I read only RegisteredThingsSourceTests, parts of the TestEngine helpers and the start of TestTierTests. - What was run: EvalCommandTests, EvalTasksCommandTests, RegisteredThingsSourceTests, DriverSourceControlSourceTests, TestTierTests, RealUseTests, CommandsKeepToWhatTheyAreGivenTests, AgentsFileTests, and the plan runner, scheduler, budget, landing, decline, usage feed, machine feed and Desk notes tests, selected by name. Both runs passed with no failures."

## Files reported changed

- `AGENTS.md`
- `docs/salon/design.md`
- `docs/salon/plans/test_tiers_plan.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/CommandMeasure.cs`
- `src/Salon.Engine/CommandRunner.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskNotes.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanSummaries.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/ToolProcess.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Host/UsageFeed.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `tests/QueueProbe/Program.cs`
- `tests/Salon.Engine.Tests/CatalogueSimulatedTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/ConversationRefusalTests.cs`
- `tests/Salon.Engine.Tests/DeskEscalationTests.cs`
- `tests/Salon.Engine.Tests/DeskFrictionReadingTests.cs`
- `tests/Salon.Engine.Tests/DeskGateTests.cs`
- `tests/Salon.Engine.Tests/DeskMergedInLastCommitTests.cs`
- `tests/Salon.Engine.Tests/DeskNoteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskNotesStandingTests.cs`
- `tests/Salon.Engine.Tests/DeskNotesTests.cs`
- `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/DeskTurnRulesTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
- `tests/Salon.Engine.Tests/GateQuoteTests.cs`
- `tests/Salon.Engine.Tests/GateShowTests.cs`
- `tests/Salon.Engine.Tests/LimitDrivingTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/OwnerRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksHeldTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksStoppedTests.cs`
- `tests/Salon.Engine.Tests/PlanChoiceWaitTests.cs`
- `tests/Salon.Engine.Tests/PlanDeclineTests.cs`
- `tests/Salon.Engine.Tests/PlanGateMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanMarkDoneTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanTickLandingTests.cs`
- `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Engine.Tests/SpendingLimitTests.cs`
- `tests/Salon.Engine.Tests/StandingChangeTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/TaskBudgetTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Plans.cs`
- `tests/Salon.Engine.Tests/TestEngine.Scheduler.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Engine.Tests/UnchangedPassStoreTests.cs`
- `tests/Salon.Eval.Tests/AuthorCaseTests.cs`
- `tests/Salon.Eval.Tests/ProbeCaseTests.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
- `tests/Salon.Eval.Tests/ReviewCaseTests.cs`
- `tests/Salon.Eval.Tests/ReviewTests.cs`
- `tests/Salon.Eval.Tests/TaskCaseTests.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskGateWakeTests.cs`
- `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskTurnTests.cs`
- `tests/Salon.Host.Tests/DeskWakeTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/FolderTaskFeedGitTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/FrictionHostTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PageTimingTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/ResourceQueueWiringTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.Host.Tests/Served.cs`
- `tests/Salon.Host.Tests/SimulatedHost.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/LiveTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs`
