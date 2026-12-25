---
task: 20261225-1021-reviewed
address: SAL-TK-857
workflow: reviewed
steps: SAL-PL-83a
stopped: reviewed
started: 2026-12-24T23:21:21Z
ended: 2026-12-25T00:43:35Z
branch: sal/tk-857
base: 0d292f34b6e711ad9055e9761d0317b98898a344
tokens: 870034
by-model: claude-opus-5-6=260102, claude-sonnet-5-6=349830
budget: 0
---

# Task 20261225-1021-reviewed

## Task

> Build `salon measure --turns`: a read-only count, over the logs of this repository's conversations (Desk, plan owners, Specialists), of what turns cost, and above all turns after a long break. The person runs it next and decides from its figures whether the rest of the plan is built, so a figure that cannot be known must be printed as unknown, never as zero. The step's line gives every figure to print and each test. This brief says where things are and what is settled.
>
> ## Start here
> - `src/Salon.Cli/MeasureCommand.cs`: `Options`, `Request`, `Run`, and the helpers `Heading`, `Line`, `Date`, `Printable`, `Definitions`. The new option goes here. The present output without `--turns` stays as it is.
> - `src/Salon.Cli/Program.cs`: the usage line and the paragraph on `measure` in `Usage`, the arms for `"measure"`, and `Measure(string[])`, which makes the command from `ArchiveHere()`. The data folder is `_data`.
> - `src/Salon.Core/Conversation.cs`: the events `Said`, `TurnStarted` (`Turn`, `SessionId`, `Fresh`, `UpTo`, `Withheld`, `Provider`, `Model`, `Cause`), `TurnFinished`, `TurnUsage`, `TurnToolCall`, `TurnCompressed`, `SessionLost`, `OwnerTold`; and `ConversationState.Apply` and `Pending`, which say what a turn was told of.
> - `src/Salon.Core/Spending.cs`: `Spending.Uncached` is "fresh tokens", and `Spending.Weighted` with `Spent` is the weighted count. Use them; do not write a second formula. Fresh tokens leave output out, weighted tokens include it.
> - `src/Salon.Engine/SpendingLimit.cs`, `Logs(Period)`: the three places where conversation logs are kept. The folders come from `DeskRoom.Folder`, `PlanNoteFile.Folder` (one folder per plan, named by its address) and `SpecialistRoom.Folders`; the file is `ConversationHost.LogFile`.
> - `src/Salon.Engine/PlanNoteFile.cs`, `PlanNoteFolders.For`: how a repository's key on the machine's list is found from its main checkout.
> - `src/Salon.Engine/EventStore.cs`, `ReadFrom(0)`: reads a log while another process appends to it. `ReadAll` does not allow for that. `EventRead.Problem` says that the log could not be read to its end.
> - `src/Salon.Core/Owner.cs`, `EndKey`, `OverEstimateKey` and the `unchanged:` key in `All`: the keys of the news that asked for nothing.
> - `src/Salon.Engine/DeskRoom.cs`, `ReportTasks` and `ActCause`: how the Desk is told of tasks, and when a turn has a cause.
>
> ## Settled
> - `TurnMeasure` in `src/Salon.Core/TurnMeasure.cs` is pure: events and weights in, figures out. No file access, no clock, no printing. The command finds the logs, reads them and prints.
> - **Find the repository's key by its main checkout, not by the folder the command runs in.** The person may run a build from a worktree, and the list holds main checkouts only; `SpendingLimitFactory.OfFolder` compares the worktree's own root and would find none. Where the repository is not on the list, refuse with a message that says so. Do not print empty figures.
> - **Dates choose turns, not events.** Read each log whole and work out every turn from it, then keep the turns that began in the range (`--since` inclusive, `--until` exclusive, UTC, as now). Otherwise the first turn after `--since` loses its earlier session.
> - **Break:** from the `TurnFinished` of the last turn of the same `SessionId` to the turn's `TurnStarted`. A `Fresh` turn has no break, whatever ended the session before.
> - **Earlier session's size:** the last `SessionTokens` above zero recorded in the same session before the turn. After a `TurnCompressed`, a size recorded before the compression no longer counts. Where no size is known, the turn cannot be judged against the 80%: print the number of such turns apart, and do not count them as below 80%.
> - **Old session read again:** for a turn after a break, the smaller of its fresh tokens and the earlier session's size.
> - **No recorded usage:** a turn with no `TurnUsage` is counted as a turn and shown as having no recorded usage. It is in no median and no sum.
> - **The split** puts each turn in one place only, in this order: after a break, began a session, compressed, the rest. The parts must add up to all recorded fresh tokens.
> - **Cause:** `TurnStarted.Cause` where there is one. It is null for turns on the person's words, for older logs, and for some turns that salon gave. Where it is null, tell apart turns that were told of a line of the person's from turns told only of salon's lines, by the lines that were pending when the turn began, up to `UpTo` and without `Withheld`.
> - **News that asked for nothing:** a turn after a break counts only where every line it was told of is salon's and was told under a `merged:`, `over-estimate:` or `unchanged:` key. `OwnerTold.Line` is the `Seq` of the `Said` that told it, and `OwnerTold` is written after that `Said`. The Desk hears of its own tasks by a `TaskReported` written just before the `Said`, not by a key; check in `Desk` which standing is a merge. A line that matches nothing does not count.
> - **Estimate of the saving:** median fresh tokens of turns after a break, less the median of turns that began a session, times the number of turns after a break; for each of the three roles. Print a negative result as it is. Where either median has no turns, print `n/a`. Print the number of turns behind each median, and call the result an estimate.
> - Several model calls in one turn add up in `TurnUsage`, so a long turn can reach 80% without the session having been read again. The log cannot tell these apart. Say so in the printed definitions and in the manual. Record nothing new to mend it: a later step does that.
> - Name no provider and no cache lifetime in `Salon.Core`. Providers are printed by the name in the log.
> - `--build` belongs to the compression measure: refuse it together with `--turns`, by name. `--turns` takes no value.
> - A log that cannot be read to its end is listed by name in the output, as unreadable tasks are now. A missing log is no error.
> - Weights come from the repository's `salon.json`, as `SpendingLimit.Plan` reads them from the main root.
> - The command writes nothing, takes no lock and makes no provider.
>
> ## Tests
> - `tests/Salon.Core.Tests/TurnMeasureTests.cs`: copy the small `Log` builder of `tests/Salon.Core.Tests/CompressionMeasureTests.cs`, which adds one event at a time, and give the events times. The step's line names three faults to catch. Also cover the edges settled above that are easy to get wrong: a break of exactly one hour (not after a break), a `--since` that falls between two turns of one session, and a turn after a compression.
> - `tests/Salon.Engine.Tests/MeasureCommandTests.cs`: copy `Measuring_writes_nothing_to_the_archive_or_the_working_folder_and_starts_nothing`, with its `Left()` and `InProcessSalon.RunAsync`. `Left()` looks at the task folders and the repository only, so for the new test compare the data folder's files before and after too. List the repository with `new RepositoryList(_data, _repo.Source).Add(_repo.Root)`, whose `Key` names the folders, and write logs for the Desk, two owners and a Specialist with `SalonJson.SerializeEvent`, one event on a line. Assert that each owner is printed by its plan's address.
>
> ## Manual
> `docs/salon/manual/commands.md` gets the heading "Measuring turns" after "Measuring compression", in the same form: the usage, what it reads, the definitions, an example, what it refuses. The printed definitions and the manual must say the same. Update the usage text in `Program.cs`. Leave other headings and other commands alone: other plans are changing them.
>
> ## Done when
> The command prints every figure that the step's line names, the tests catch the faults that it names, the present `salon measure` tests still pass unchanged, and the manual holds the definitions. Do not run the command on the person's data to fill in a baseline, and do not write `docs/salon/manual/turn-cost-baseline.md`: that is the next step, and the person's. Do not change what a conversation records, or when a session begins: later steps do.
>
> The step's line, as the user approved it: **Measure the cost of conversation turns.** `src/Salon.Core/TurnMeasure.cs` defines `TurnMeasure`, a pure count over the events of conversations. `salon measure --turns [--since <date>] [--until <date>]` in `src/Salon.Cli/MeasureCommand.cs` reads the conversation logs of this repository's Desk, plan owners and Specialists from the data folder, writes nothing and takes no provider. Fresh tokens are input less cached. A turn began a session where its `TurnStarted` is marked `Fresh`, whatever ended the session before. A turn is after a break where it began over an hour after the last turn of the same session ended, and its fresh tokens came to 80% or more of the session's size before it. The command prints, for owners, the Desk and Specialists apart, and for each plan's owner: turns, fresh and weighted tokens, turns after a break, fresh in them and the old session read again. For each provider it prints turns by length of break (under 5 minutes, 5 to 15, 15 to 60, over 60), with the number of each whose fresh tokens reached 80% of the earlier session. It splits all other fresh tokens into turns that began a session, turns that compressed, and the rest by cause and by length of break, with their output tokens and tool calls. It prints the median fresh tokens of a turn that began a session beside that of a turn after a break, the difference times the turns after a break as an estimate of the saving, and the turns after a break whose lines told only of a merge, an expected cost passed or an unchanged check. Tests in `tests/Salon.Core.Tests/TurnMeasureTests.cs`, with made-up events, catch a turn of a new session counted as after a break, an old session counted as more than the turn's fresh tokens, and a turn with no recorded usage counted as free. A test copied from `tests/Salon.Engine.Tests/MeasureCommandTests.cs` catches a command that writes a file or leaves out an owner. `docs/salon/manual/commands.md` gets the heading "Measuring turns" with these definitions. SAL-TK-717 and SAL-TK-719, which built the compression measure, used 215,719 and 238,551 weighted tokens, so expect about 450,000.
>
> This is step SAL-PL-83a of the plan in docs/salon/plans/SAL-PL-83-new-session-after-a-long-break.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `salon measure --turns` (plan step `SAL-PL-83a`, now ticked), and its new tests pass.  **What changed** - The command reads the logs of the Desk, each plan owner and each Specialist, and writes nothing. It prints every figure the step names, showing `unknown` or `n/a` where a figure can't be known. - The counting is in `src/Salon.Core/TurnMeasure.cs`, with tests for it and for the command. - `docs/salon/manual/commands.md` has a new "Measuring turns" section. The sample output in it uses made-up figures. - I also changed two files the plan doesn't list. `Owner.cs` gained `AsksNothingKey` and `Desk.cs` gained `MergedStanding`, so "news that asked for nothing" is defined beside the code that writes it. The text salon writes is unchanged.  **Checks** - The build passes. - `TurnMeasureTests` and `MeasureCommandTests`, including the existing `salon measure` tests, pass with no tier filtered out (24 tests). - The nearby tests I selected also pass (103 tests), with the project's usual filter that skips the process, slow, live and flaky tiers. I did not run the full suite.  **Left for you:** I did not run the command on your data or write the baseline document; that is the next step.  **Before you rely on the figures** - A turn with several model calls can reach the 80% mark without having re-read the session, which would raise the after-a-break figures. - A turn that was cut off is only marked as ended when salon next looks at the conversation, so the break after it can read short.  The command's printed definitions and the manual both note these two limits. | 269429 | 88256e72 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The definition of tool calls is false   src/Salon.Cli/MeasureCommand.cs:422 prints "Tool calls: those of the harness's own tools. Salon's tools are not among them.", and docs/salon/manual/commands.md:363 says the same. Salon's tools are among them. DeskRoom.cs:452, OwnerRoom.cs:133 and SpecialistRoom.cs:299 each record a TurnToolCall for every call of a salon tool, with the open turn's number, and TurnMeasure.cs:226 counts every TurnToolCall. So the printed figure is the harness's calls and salon's calls together. For an owner or the Desk, whose work is mostly salon's tools, the person would read the figure wrongly, and would think that calls are missing which are there.      The count itself is sound: ClaudeStream.cs:314-316 leaves salon's tools out of what the provider reports, so none is counted twice. Correct the words in both places, to say that the figure counts the harness's own tools and salon's. The comment on TurnToolCall at src/Salon.Core/Conversation.cs:186 is what misleads ("Salon's tools record their own calls": they record them as this same event). Make that comment plain too. - follow-up: No test runs --turns from a worktree   The brief settles in bold that the repository's key is found by its main checkout, since the person may run a build from a worktree. RunTurns does this through PlanLandings.Open(working).MainRootFolder, and reads right. But MeasureCommandTests runs only from _repo.Root, so a change back to the worktree's own root would pass every test and refuse the person's run. SimulatedRepository.AddWorkingCopy gives a second checkout without git. One run from it that prints an owner would hold this. - follow-up: Split, output and tool calls are not asserted   No test asserts output tokens, tool calls, the turns by length of break for each provider, or that the four parts of the split add up to all recorded fresh tokens. I checked these by reading only: MeasuredTurn.Place gives each turn one place, and TurnFigures sums the same recorded turns, so the parts do add up. The step's line does not name a test for them. One test in TurnMeasureTests over a log with a turn in each place would hold the sum. | 297832 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I built `salon measure --turns` (plan step `SAL-PL-83a`, ticked), and this attempt fixes what the review rejected. The build passes and the tests I selected pass.  **What it does** - It reads the conversation logs of the Desk, each plan owner and each Specialist, and writes nothing. It prints every figure the step names, and shows `unknown` or `n/a` where a figure can't be known. - The counting is in `src/Salon.Core/TurnMeasure.cs`, with tests for it and for the command. - `docs/salon/manual/commands.md` has a new "Measuring turns" section. Its sample output uses made-up figures.  **Fixed since the review** - **Tool calls:** the printed definition and the manual wrongly said salon's tools were not counted. Both now say the figure counts the harness's own tools and salon's. I corrected the misleading comment on `TurnToolCall` to match. - **Worktree:** a new test runs `--turns` from a second checkout and checks it reads the listed main checkout's conversations. - **Split, output and tool calls:** a new test checks that each turn lands in one part, with its fresh tokens, output tokens and tool calls. The command test now also checks the count by length of break for a provider.  **Files the plan doesn't list** - `Owner.cs` gained `AsksNothingKey` and `Desk.cs` gained `MergedStanding`, so "news that asked for nothing" is defined beside the code that writes it. The text salon writes is unchanged. - `Conversation.cs` changed only in that comment.  **Checks** I ran `TurnMeasureTests`, `MeasureCommandTests` (including the existing `salon measure` tests), `ConversationTests`, `TextRulesTests`, `RealUseTests` and `TestTierTests` with no tier filtered out. I did not run the full suite.  **Left undone** I did not run the command on your data or write the baseline document; that is the next step.  **Before you rely on the figures** - A turn with several model calls can reach the 80% mark without having re-read the session, which would raise the after-a-break figures. - A turn that was cut off is only marked as ended when salon next looks at the conversation, so the break after it can read short.  The command's printed definitions and the manual both note these two limits. | 80401 | 1285346e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A cut-off turn puts the next break under 5 minutes   ConversationHost.cs:222 closes a cut-off turn just before the next turn starts, so TurnMeasure gives that next turn a break of about zero however long the wait was. If the old session was read again, the turn shows in the row 'Break under 5 minutes' as having reached 80%, and is missing from the turns after a break. This follows the brief's settled definition of a break, and both the printed definitions and docs/salon/manual/commands.md state the limit, so it does not hold this change. If the baseline shows turns under 5 minutes that reached 80%, look at this first. A later step could show such breaks as 'Break not known': the TurnFinished with the problem 'The turn was cut off before it finished.' marks most of them in the log. | 222372 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,462 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 1 test passed. It failed, then passed unchanged: run again were Salon.Host.Tests.MachineQueueViewTests.The_running_feed_notices_a_change_by_itself alone.

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 24, `build` 5, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 17, `search_files` 17, `test` 2, 2 refused
- implement attempt 2: `search_files` 9, `read_file` 7, `test` 1, `build` 1, 1 refused
- review attempt 2: `read_file` 17, `test` 2, `search_files` 12, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 1 h 0 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 1 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `read_file` refused once: "No match for after in this file."
- review finding: review attempt 2: passed with findings: "- follow-up: A cut-off turn puts the next break under 5 minutes   ConversationHost.cs:222 closes a cut-off turn just before the next turn starts, so TurnMeasure gives that next turn a break of about zero however long the wait was. If the old session was read again, the turn shows in the row 'Break under 5 minutes' as having reached 80%, and is missing from the turns after a break. This follows the brief's settled definition of a break, and both the printed definitions and docs/salon/manual/commands.md state the limit, so it does not hold this change. If the baseline shows turns under 5 minutes that reached 80%, look at this first. A later step could show such breaks as 'Break not known': the TurnFinished with the problem 'The turn was cut off before it finished.' marks most of them in the log."

Said by agents, in their own words:

- implement attempt 1:
  > build and test calls waited in the machine's queue: one build waited 5+ minutes and one test run 10+ minutes before starting, each needing repeated calls, for runs that took under 30 seconds. That was a large share of a 30-minute step. Letting a queued call block until it runs, or a lane for short selected runs, would have spared it.

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/MeasureCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/TurnMeasure.cs`
- `tests/Salon.Core.Tests/TurnMeasureTests.cs`
- `tests/Salon.Engine.Tests/MeasureCommandTests.cs`
