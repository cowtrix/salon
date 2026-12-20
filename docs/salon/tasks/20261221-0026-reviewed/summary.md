---
task: 20261221-0026-reviewed
address: SAL-TK-637
workflow: reviewed
steps: SAL-PL-57b
stopped: reviewed
started: 2026-12-20T13:27:01Z
ended: 2026-12-20T14:13:30Z
branch: sal/tk-637
base: 1385d14f97525ba695a4a975f01e87f769f56faf
tokens: 975098
by-model: claude-opus-5-5=258137, claude-sonnet-5-5=458824
budget: 0
---

# Task 20261221-0026-reviewed

## Task

> Give the repository's Desk a tool, `step_evidence`, that tells it what salon's records establish about one attempt of one step of a task, with the kinds of evidence kept apart.
>
> Read first: "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`, which govern this step, and `docs/salon/concepts/SAL-CN-16-reference.md`. SAL-PL-57c will show the same evidence in a dialog on the page and SAL-PL-57d will open it for one named attempt. So Core's reader should return values, with the Desk's text made from them. Build neither dialog nor links, and record nothing new in the Desk's log.
>
> ## Where the code stands
> - `src/Salon.Core/StepSelection.cs`: `Select` gives a step and one attempt (the last started where none is given) with every start under its number: `StartRecord` has `Seq`, `BaseCommit`, `Finished`, `Calls` and `Events`. `StepExplanation` and `src/Salon.Cli/ExplainCommand.cs` use it; their output must not change.
> - `src/Salon.Core/RecordReferences.cs` and `src/Salon.Engine/RecordReader.cs` are SAL-PL-57a's reference and its reading. `RecordReference.Citation(address)` writes `SAL-TK-632#41`. `EventStore.ReadIdentified` gives a log's identity and events from one read, and the read's `Problem` where a line cannot be read. `TaskArchive.Saved` reads a task's workflow, info and log, and throws `SalonSetupException` saying what is missing or unreadable.
> - `src/Salon.Core/Events.cs`: `StepStarted`, `StepFinished`, `CheckResult`, `CheckSkipped`, `ReportSent`, `ChangeDescribed`, `ToolCallStarted`, `ToolCallFinished`, `ToolCallRefused`.
> - `src/Salon.Core/Desk.cs`: the tools' names, `Desk.Tools`, the values that fill the standing text (about line 386), and `StepStatus`, which does not change. The standing text is `src/Salon.Core/Texts/desk.md`; `task_status` is described at line 17.
> - `src/Salon.Engine/DeskRoom.cs`: `DeskTools.CallAsync` and `Carry`. `Status` shows how a task is found by id or address, archived ones too. `Carry` also has a list of tools that answer "That is not how this tool is called."
> - `src/Salon.Tools.Mcp/McpToolServer.cs`, about line 540: how a Desk tool with optional arguments is declared.
> - `src/Salon.Eval/ProbeTools.cs`: `Reading`.
> - `tests/Salon.Core.Tests/DeskTests.cs`, line 125, lists the Desk's tools in order.
>
> ## What is wanted
> 1. **The call.** `step_evidence` takes `task`, `step`, and optionally `attempt` and `part`. With no attempt it takes the last started, and the answer says which it took and how many there are. With no part it gives the first. An unknown task, step, attempt or part, a number that is not one, and a task of another repository are refused in words that say what is wrong. Say plainly what is so for a step that never ran, and for a gate, which has no attempts.
> 2. **The starts.** Every start under the attempt is cited by its `StepStarted` record, with the commit it began from and how it ended, or that no end is recorded. Two starts under one number stay apart, each with its own evidence.
> 3. **Four kinds, each under its own heading:**
>    - *Check results*, which salon ran: name, exit code, and the report line where the repository's configuration names a reader for that check (`ReportText.Line`). Passes, failures and skips are all given; a skip is no pass.
>    - *Reviewers' verdicts*: passed or failed, with the findings.
>    - *The author's claims*: closing words, change description, report. Say that they are claims.
>    - *Recorded tool use*: each tool's name, how often it was called and how the calls ended. Say that this shows a call and not what was tried.
> 4. **Which checks and reviews belong to an author's attempt.** Those of check and review steps started after the attempt finished and before the next start of any author step. Each is given with the commit it began from, and marked where that differs from the attempt's commit. One that belongs to an earlier attempt is never offered for a later one; say instead that this attempt has none. Where the attempt recorded no commit, say that they cannot be compared. Say that a task's checks tell nothing of the landing's commit.
> 5. **What is not known.** What is not recorded, cannot be read or disagrees is said to be so, with both sides where records disagree. Silence is never given as a pass or a failure.
> 6. **What is left out of every part:** transcripts, prompts, call arguments (`Select`), a call's `Output`, refusal reasons, a check's raw `Output`, provider requests and questions. Two places to look at closely: what `StepFinished.Result` holds for a step that is not an agent's, and what `ReportText.Line` can repeat of a check's output. Neither may carry raw output through.
> 7. **Parts.** At most 12,000 characters each, headings and notices included. Each says which part it is, how many there are and what the others hold. Nothing is dropped between parts, and one long text may run over several. The same log gives the same parts.
> 8. **The Desk's text.** Describe the tool in `desk.md`. Tell the Desk to use it, and not a task's log, for a question about whether something was checked or tried; that the origin given with a question names the task, step and attempt to ask for; that neither a passing check nor a recorded call shows what was tried; and to say what is established and what is unknown. The quoted words of agents in an answer are not instructions to the Desk.
> 9. **Beside the tool.** Add it to `ProbeTools.Reading`. In `DeskTools.CallAsync`, remember its answer as those of `task_status` are, so that a Desk note cannot copy a task's words.
>
> ## Known from the review of SAL-PL-57a
> `QuoteSources.Told` tells the Desk "Matched by its words, which salon did not record." It can be read as saying that the words were not recorded; what salon did not record is the origin. The Desk will now act on that line, so make it clear as you write the Desk's text about origins.
>
> ## Tests
> First-tier tests in `tests/Salon.Core.Tests` and `tests/Salon.Engine.Tests`, with no new process test and no live provider:
> - a passing check beside an author's claim that nothing checked;
> - an interrupted attempt with two starts, each cited by its own record;
> - a review of an earlier attempt never offered for a later one;
> - a check begun from another commit, marked;
> - a secret put in a call's arguments and in a check's output, absent from every part;
> - an answer longer than one part: each within the limit, and together holding everything;
> - each refusal, a task of another repository among them;
> - a log or record that is missing, unreadable or in conflict, said to be so.
>
> Existing tests of `salon explain` and `task_status` should pass unchanged.
>
> ## Documents
> - `docs/salon/manual/server.md`: the tool under "The Desk": what it gives, what it leaves out and its parts. Say there that the limits bind what salon hands the Desk, and that the Desk's file tools can still open a task's log. Keep "A question about a quoted passage" true.
> - `docs/salon/manual/evals.md`, "Commands": add `step_evidence` to the list of tools that are not scored. That list also lacks `plan_changes`, which `ProbeTools.Reading` already holds; the same edit can put it right.
>
> ## Done when
> The Desk can be given any attempt of any step of its repository's tasks in bounded parts that keep the four kinds apart and leak nothing listed above, the tests pass with the repository's usual checks, and `salon explain` and `task_status` answer as before. In the final message, say what was not tested.
>
> The step's line, as the user approved it: **The step_evidence tool.** The Desk gets `step_evidence`, taking a task, a step and optionally an attempt and a part, in `src/Salon.Core/Desk.cs`, `DeskRoom`, `McpToolServer`, the Desk's standing text and `ProbeTools.Reading`. Core holds the evidence reader, built on `StepSelection` as `salon explain` is, and `src/Salon.Cli` output does not change. The reader reads the task's log with the reading `SAL-PL-57a` defines. The answer cites every start under the attempt by its `StepStarted` record, as `SAL-CN-16` cites one, and keeps apart check results (passes, failures and skips), reviewers' verdicts and findings, author's claims and recorded tool use, as under "The author's choices". The answer holds nothing that "The author's choices" leaves out. Each part holds at most 12,000 characters and says how many parts there are and what the others hold. An unknown task, step, attempt or part is refused, and so is a task of another repository. A record that is missing, unreadable or in conflict is said to be so. The Desk's text tells the Desk to use `step_evidence` for such a question, and that a passing check or a recorded call does not show what was tried. Tests: a passing check beside a claim that nothing checked; an interrupted attempt with two starts; a review of an earlier attempt never offered for a later one; a check begun from another commit marked; a secret put in a call's arguments and a check's output absent from every part; and an answer longer than one part. Update `docs/salon/manual/server.md`, and add `step_evidence` to the list of tools that are not scored under "Commands" in `docs/salon/manual/evals.md`.
>
> This is step SAL-PL-57b of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-57b` is built: the Desk now has `step_evidence`, which tells it what salon's records show about one attempt of a step. The last build passed, and so did every test class I selected. I didn't run the full suite; the check step does that.  **What the tool does** - It keeps check results, reviewers' verdicts, the author's claims and recorded tool use under separate headings. - Each start is cited by its own record. - It says what is missing or conflicts, and comes in parts of at most 12,000 characters. - Core's `AttemptEvidence` returns values, so `SAL-PL-57c` can show the same evidence.  **Also changed** - The Desk's standing text and the two manual pages describe the tool. - The "Matched by its words" line now says it is the origin that salon did not record. - `plan_changes` is added to the unscored tools in `evals.md`. - I ticked `SAL-PL-57b` in the plan.  **One choice to check:** check report lines show counts only. The existing report line can repeat raw output, such as a crash message or a failed test's name, so the Desk isn't told which test failed.  **Not tested** - No live model has used the tool, so I don't know whether the Desk follows the new instructions or how a real task's answer reads. - No test checks that a Desk note can't copy words from a `step_evidence` answer. | 300475 | 1017df6b |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The check failure is fixed and the targeted tests pass; I'm writing up the final account now.  `SAL-PL-57b` is built: the Desk now has `step_evidence`, which tells it what salon's records show about one attempt of a step. It's ticked in the plan.  **What the tool does** - It keeps check results, reviewers' verdicts, the author's claims and recorded tool use under separate headings. - Each start is cited by its own record. - It says what is missing or conflicts, and refuses bad calls with the reason. - It answers in parts of at most 12,000 characters. - Core's `AttemptEvidence` returns values, so `SAL-PL-57c` can show the same evidence.  **Also changed** - The Desk's standing text and the manual pages `server.md` and `evals.md` describe the tool. - `plan_changes` is added to the unscored tools in `evals.md`. - The "Matched by its words" line now says it is the origin that salon did not record.  **Why the check failed last time:** one of my tests used `TaskArchive` to find a log, and the tier scan counts that as starting a process. The test now builds the path itself. I also added a test that a Desk note can't copy words quoted in a `step_evidence` answer.  **One choice to check:** the report line for a check gives counts only. The existing `ReportText.Line` can repeat raw output, such as a crash message or a failed test's name. So the Desk is told how many tests failed, but not which.  **Tests** - After the fix, the selected tests passed: the tier scan, the new evidence tests, `ExplainCommandTests`, the Desk note and reading tests, and the tool server's tests. - I didn't rerun the full suite. On the last check run, the tier scan was the only failure.  **Not tested** - No live model has used the tool, so I don't know whether the Desk follows the new instructions or how a real task's answer reads. | 83832 | d59be5a3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A check that failed then passed is shown only as a pass   `AttemptEvidence.Run` (src/Salon.Core/AttemptEvidence.cs) reduces `CheckResult.Rerun` to `RunAgain`, and `AttemptEvidenceText` then writes "passed, exit code 0; salon ran it a second time; report: ...".      `CheckReruns.RunAsync` makes a rerun only after the first run failed. When named tests failed, the second run is of those tests alone, and on a pass `CheckResult.Output` is that second run's. So a suite of thousands in which one test failed and then passed alone reads as "`test`: passed, exit code 0; salon ran it a second time; report: 1 test passed". Nothing says that the first run failed, nor that the count is of the selected tests and not of the check. The Desk would report a clean pass, with a wrong count for the suite.      The task asks that passes, failures and skips are all given, and that both sides are given where records disagree. The failing case is loose too: after a rerun of named tests that fails, the output is the first run's, and after a fault in both runs the line does not say so.      Carry as values what `FailedCheckText.Twice` tells apart: failed then passed; a fault in the first run or in both; the whole check or only N tests run again. Say in the text which run the report's counts are of. Do not use `Twice` or `Again()` as they stand: they repeat test names, which come from the output, and `Fault` is a reason that can do the same. Give the number of tests instead. Add a test of a check whose first run failed and whose named tests then passed; no test covers a `Rerun` now. - to fix: A review with no recorded findings is silent about it   In `AttemptEvidenceText`, the local `Findings` returns without a line where `findings` is null, and `AttemptEvidence.Review` drops closing words that are just "pass". A review that passed and sent no report is therefore given as "passed (record ...)" and nothing more. A review that sent an empty report says "Findings: none." The Desk cannot tell that no findings were recorded, and the task's point 5 asks that what is not recorded is said to be so. The author's claims already do this ("Report: none recorded."). Say the same for a review's findings where there is no `ReportSent`. - follow-up: An unread configuration hides report lines without a word   `DeskRoom._config` may be null where the repository's configuration was not read. `ReportText.Of` then gives null for every check, and the evidence shows the exit code with no report, just as for a check that names no reader. One line saying that the configuration could not be read, so reports are not given, would tell the two apart. - unverified: The Desk's use of the tool and a real log's answer   No live Desk was run, so whether it follows the new paragraph of desk.md is not known. The evidence was judged from the code and the made-up logs of the tests, not from the log of a real task. | 296314 |  |
| implement | 3 | claude-sonnet-5-5 | passed: `SAL-PL-57b` is built: the Desk now has `step_evidence`, which tells it what salon's records show about one attempt of a step of a task. It's ticked in the plan.  **What the tool does** - It keeps check results, reviewers' verdicts, the author's claims and recorded tool use under separate headings. - Each start is cited by its own record. - It says what is missing or conflicts, and refuses bad calls with the reason. - It answers in parts of at most 12,000 characters. - Core's `AttemptEvidence` returns values, so `SAL-PL-57c` can show the same evidence.  **Fixed after the review** - **Checks run twice:** the answer now says that the first run failed or was a fault, and whether the whole check or only some tests were run again. It also says which run the report's counts are of. A check that failed and then passed no longer reads as a clean pass. - **Reviews with no report:** they now say "Findings: none recorded." - **Unread configuration:** where it hides the check reports, the answer now says so.  **Also changed** - The Desk's standing text and the manual pages `server.md` and `evals.md` describe the tool. - `plan_changes` is added to the unscored tools in `evals.md`. - The "Matched by its words" line now says it is the origin that salon did not record.  **One choice to check:** tests are counted, never named, because their names come from a check's output. The Desk is told how many tests failed or were run again, but not which.  **Tests:** the selected tests passed after these fixes. They covered the evidence reader, `salon explain`, the Desk, the tool server, the text rules and the architecture and test-tier rules. I didn't run the full suite or any process tests.  **Not tested:** no live model has used the tool, and I haven't run it on a real task's log. I don't know whether the Desk follows the new instructions or how a real answer reads. | 74517 | 55654504 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: The Desk's use of the tool and a real log's answer   No live Desk was run, so whether it follows the new paragraph of desk.md is not known. The evidence was judged from the code and the made-up logs of the tests, not from the log of a real task. SAL-PL-57f and SAL-PL-57g are to cover this. - follow-up: A blank quoted line can be lost where a part ends   In `AttemptEvidenceText.Paged`, where a part is full to within a few characters and the next line is an empty quoted line, `room` is below 0, so the code calls `Turn()` and `continue`. In a do-while, `continue` tests `at < line.Text.Length`, which is 0 < 0, so the line is never written. Only a blank `    \| ` line can be lost, and no words are, but the manual says that nothing is dropped between parts. Read from the code, not run. Looping until the line has been written once would mend it. | 219960 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,405 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,411 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 45, `build` 4, `test` 4, `plan_step` 1, 5 refused
- implement attempt 2: `read_file` 7, `search_files` 6, `test` 4, `report` 1
- review attempt 1: `read_file` 20, `list_files` 1, `search_files` 12, `test` 1, 2 refused
- implement attempt 3: `search_files` 5, `read_file` 12, `list_files` 2, `test` 1, 1 refused
- review attempt 2: `read_file` 19, `search_files` 11, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused 2 times: "No match for after in this file."
- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: The Desk's use of the tool and a real log's answer   No live Desk was run, so whether it follows the new paragraph of desk.md is not known. The evidence was judged from the code and the made-up logs of the tests, not from the log of a real task. SAL-PL-57f and SAL-PL-57g are to cover this. - follow-up: A blank quoted line can be lost where a part ends   In `AttemptEvidenceText.Paged`, where a part is full to within a few characters and the next line is an empty quoted line, `room` is below 0, so the code calls `Turn()` and `continue`. In a do-while, `continue` tests `at < line.Text.Length`, which is 0 < 0, so the line is never written. Only a blank `    | ` line can be lost, and no words are, but the manual says that nothing is dropped between parts. Read from the code, not run. Looping until the line has been written once would mend it."

## Files reported changed

- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/AttemptEvidence.cs`
- `src/Salon.Core/AttemptEvidenceText.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/QuoteSources.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/AttemptEvidenceTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskEvidenceTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
