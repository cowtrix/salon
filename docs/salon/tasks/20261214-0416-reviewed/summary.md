---
task: 20261214-0416-reviewed
address: SAL-TK-373
workflow: reviewed
steps: SAL-PL-30d
stopped: reviewed
started: 2026-12-13T17:16:37Z
ended: 2026-12-13T17:45:23Z
branch: sal/tk-373
base: 242c2e93006ca44ed5d95135d86f8fe37d03f0eb
tokens: 840862
by-model: claude-opus-5-5=220237, claude-sonnet-5-5=400388
budget: 0
---

# Task 20261214-0416-reviewed

## Task

> Build SAL-PL-30d of docs/salon/plans/SAL-PL-30-gates-show-and-ask.md. Its line is the specification and salon gives it to you; also read that document's "Decided" and "The author's choices". Why: the person wants a gate's decisions made through choices, and "we should probably block approval on plans without necessary choices made so we don't just automatically pick the recommended option".
>
> SAL-PL-30a and 30b are merged: src/Salon.Core/PlanChoices.cs reads choices (PlanStep.Choice, At, Options, Why, Does), and src/Salon.Engine/GateQuoting.cs records the GateQuoted event, read back by PlanState.QuotesOf.
>
> Where the code is:
> - What a gate holds is recorded when it is shown, on two paths: PlanBranches.CheckLandingAsync and PlanRechecks. GateQuoting.Record returns early for a gate with no Read: lines, but a gate with choices and no Read: lines must record its choices too. A reader must not see a gate shown without its choices.
> - src/Salon.Engine/PlanLandings.cs: Approve, Revise, Reject and Land. Land writes the gate's tick with Plans.Tick in a commit (the last gate's plan summary reads that text), and finds a merge cut off before it was recorded.
> - src/Salon.Core/PlanRun.cs: the plan's events and PlanState. PlanSummary.cs and other switches over events need to know new ones.
> - src/Salon.Core/PlanQuestions.cs: Move, and the reading of entries under "Decided" (Read, Refusals), which your new items must not confuse. A plan's document may have no "Decided" heading yet.
> - src/Salon.Cli/PlanCheck.cs: the plan commands and what `salon plan show` prints.
> - src/Salon.Core/Owner.cs and the Engine's code that tells the owner of a landing.
>
> Points easy to miss:
> - An approval given before salon takes the repository's branch in lands later without a second asking. Land must not merge while a choice of the gate as then shown is unanswered.
> - A change to a plan can alter or drop a choice between two showings of a gate. An answer is kept only where it still fits: never write an option letter against options it was not given for.
> - An `unawaited` choice is at the gate like any other: it is asked, blocks Approve and is ticked.
> - A choice of ticks (`Does:` lines) has no options. Letters and `none` for it are SAL-PL-30f's, so leave room and do not build them. Choices not written `at` a gate, and what the scheduler and a step's agents are told, are SAL-PL-30m's. The page is SAL-PL-30e's. SAL-PL-30c is building at the same time and edits PlanCommands.razor and the mock: you should not need to.
>
> Done when: the line's behaviour holds; its tests on the simulated repository (tests/Salon.Engine.Tests/PlanLandingTests.cs, PlanShowTests.cs) pass; SAL-CN-7, SAL-CN-10, SAL-CN-12 and docs/salon/manual/commands.md say what was built, correcting where SAL-CN-10 says choices are not yet asked; build and tests pass.
>
> The step's line, as the user approved it: **A gate's choices are answered.** The gate that SAL-PL-30b records also holds each choice written `at` the gate. An answer is an option's letter, words, or both. Answers are new events of the plan's log, taken by a new function of `PlanLandings.cs`, and may be changed until the gate is decided. `salon plan answer <choice address> <letter or words>` gives an answer, and `salon plan show` prints each choice, its address and its answer. Approve is refused while a choice has no answer, and the refusal names the unanswered choices. Send back and reject are not refused. On approve, the landing's commit ticks each answered choice and writes its answer as a list item under "Decided" headed with the choice's address and title, by a new function in `PlanQuestions.cs` that places the item as `PlanQuestions.Move` places an entry. A gate shown again keeps the answers already given, and a rejected landing's answers are not kept. In `src/Salon.Core/Owner.cs`, what the owner is told of an approved landing, and of a landing sent back, quotes the answers. SAL-CN-10, SAL-CN-7, SAL-CN-12 and `docs/salon/manual/commands.md` say so. Tests on the simulated repository check what approve says with a choice unanswered, what the plan's document holds after an approval, that a step waiting on a choice starts only after that approval, and what `salon plan show` prints after a gate is shown again.
>
> This is step SAL-PL-30d of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-30d whole and ticked it. The build and the full tests pass.  **What now works** - A gate records each unticked choice written `at` it, including `unawaited` ones and gates with no `Read:` lines. - `salon plan answer <choice address> <letter or words>` answers a choice, and can change the answer until the gate is approved. - `salon plan show` prints each choice with its address, options and answer. - Approve is refused while a choice has no answer, and the refusal names those choices. Send back and reject still work. - Landing ticks the answered choices and writes each answer under "Decided" in the plan's document. - The plan's owner is told the answers when a landing is approved or sent back. - SAL-CN-7, SAL-CN-10, SAL-CN-12 and `docs/salon/manual/commands.md` say what was built.  **Choices I made that you might change** - **Changed choices:** an answer is dropped if the choice's title, options or `Does:` lines change. Changing only the recommended option or the `Why:` keeps it. - **Reading letters:** only the first word is read as an option letter, so a quoted sentence such as `"a mix of both"` is taken as words. A single letter that isn't one of the options is refused. - **An earlier approval:** if the gate, shown again, has a choice with no answer, nothing is merged. The approval is withdrawn and the gate stays shown, so you only need to answer and approve again. - **Choices of ticks (`Does:` lines):** they take words only for now; letters and `none` are left for SAL-PL-30f.  **Limits** - The test for an earlier approval that must not land writes the changed gate record into the plan's log directly. My attempt to change the document on the repository's branch ended in a merge conflict on the simulated repository. - A gate already shown before this change has no choices recorded. It won't ask them until its checks run again on a new commit. - I didn't try `salon plan answer` from a real command line; the tests call the functions behind it. - The page doesn't show or take answers yet (SAL-PL-30e). | 324264 | be6daa18 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - A gate's choice loses its question. `GateQuoting.Record` (src/Salon.Engine/GateQuoting.cs, `new GateChoice(s.Letter, s.Title, s.Options)`) records only `PlanStep.Title`. That is `StepTitles.Of(Text)`: the bold run alone where one is written, otherwise the first words cut at 40 characters (`TaskNames.Longest`) with '…'. So for `**The header.** Should it be red or blue on the dark page?`, `salon plan show` (`WriteChoices` in src/Salon.Cli/PlanCheck.cs) prints only 'The header', and an untitled question over 40 characters is cut mid-sentence. The person is refused approval until they answer a question the gate does not show them, against the plan's aim that the person decides 'in that one place'. The gate's own line is printed from its full `Text`. Record the choice's whole text in `GateChoice` and print it; the title can stay as the heading under "Decided". The tests miss this because their only question, 'Which colour?', is shorter than 40 characters. - An answer can be kept for a question it was not given to. `GateChoice.Fits` (src/Salon.Core/PlanRun.cs) compares `Title`, options and `Does:` lines, and its comment says 'the question ... [is] the same'. Because `Title` is only the bold run or the first 40 characters, a change to the rest of the question goes unseen. Example: `**The colour.** Should the header be this?` changed to `**The colour.** Should the footer be this?` with the same options keeps the old answer. Approve then passes, and the landing ticks the choice and writes the old answer under "Decided". The task says an answer is kept only where it still fits. Compare the whole question text, add a test row where only the text after the title changes, and correct SAL-CN-10, which now says 'unless the choice's title, options or `Does:` lines have changed'. - No test covers that a rejected landing's answers are dropped. The step's line states this behaviour, and it has its own filter in `PlanState.Apply` for `LandingRejected` (`Answers = [.. Answers.Where(a => Landed.Any(l => l.Gate == a.Gate))]`, src/Salon.Core/PlanRun.cs). No test under tests/ that calls `PlanLandings.Reject` or applies `LandingRejected` involves an answer, so removing that line would fail nothing. Add one test: answer, reject, and see that the answer is gone; an answer given at a gate that landed earlier should stay. - Minor: SAL-CN-10 does not match the code on how a letter is read. It says an answer may be both, 'as `b but keep it small`', and that 'the first word is read as a letter'. `PlanLandings.Answer` tests only the first command-line argument, so `salon plan answer SAL-PL-1c "b but keep it small"`, quoted as one would usually type a sentence, is recorded as words with no option taken. The author's result says this is meant, but the concept does not. Say in SAL-CN-10 that the letter is an argument of its own and that a quoted sentence is all words. - Checked and found right by reading the code: choices are recorded before the event that shows the gate, on both paths (`CheckLandingAsync` and `PlanRechecks`); Approve is refused by name; Land withdraws an approval and keeps the gate shown where a choice is unanswered; the ticks and "Decided" entries are made in the landing's commit; the owner is told the answers. `PlanLandingTests`, `PlanShowTests` and the `PlanQuestions` tests pass. Not run: `salon plan answer` from a real command line. | 286386 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-30d is built and ticked, and the four review findings are fixed. After the fixes, the build and the selected tests passed: the plan show, landing, gate moves, gate quoting, `PlanQuestions` and text rules tests. I did not rerun the full suite.  **What works** - A gate records each unticked choice written `at` it, including `unawaited` ones and gates with no `Read:` lines. - `salon plan answer <choice address> <letter or words>` answers a choice, and can change the answer until the gate is approved. - `salon plan show` prints each choice with its address, whole question, options and answer. - Approve is refused while a choice has no answer, and the refusal names those choices. Send back and reject still work. - Landing ticks the answered choices and writes each answer under "Decided" in the plan's document. - The plan's owner is told the answers when a landing is approved or sent back. - SAL-CN-7, SAL-CN-10, SAL-CN-12 and `docs/salon/manual/commands.md` say what was built.  **Fixed since the review** - **Whole question:** the gate now records and shows the whole question, not only its short title. The title is still used in the "Decided" heading, the approve refusal and what the owner is told. - **Changed question:** an answer is now dropped if any part of the question changes. A test covers a change after the title. - **Rejection:** a new test checks that a rejected landing's answers are dropped and those of an earlier landed gate stay. - **Reading letters:** SAL-CN-10 now says the letter is an argument of its own, so a quoted sentence is all words.  **Choices you might change** - **What keeps an answer:** changing only the recommended option or the `Why:` keeps it. Changing the question, options or `Does:` lines drops it. - **Unknown letters:** a single letter that isn't one of the options is refused. - **An earlier approval:** if the gate, shown again, has a choice with no answer, nothing is merged. The approval is withdrawn and the gate stays shown, so you answer and approve again. - **Choices of ticks (`Does:` lines):** they take words only for now. Letters and `none` are left for SAL-PL-30f.  **Limits** - The test for an earlier approval that must not land writes the changed gate record straight into the plan's log. My first-attempt try at changing the document on the repository's branch ended in a merge conflict on the simulated repository. - A gate already shown before this change has no choices recorded. It won't ask them until its checks run again on a new commit. - I didn't try `salon plan answer` from a real command line; the tests call the functions behind it. - The page doesn't show or take answers yet (SAL-PL-30e). | 76124 | ee942966 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All four findings of the last review are mended. (1) `GateChoice.Text` records the choice's whole question, and `salon plan show` prints it. (2) `Fits` compares that whole text, and the `header`/`footer` row of `PlanShowTests` covers a change past the title. (3) `A_rejected_landings_answers_are_dropped_and_those_of_a_gate_landed_before_stay` covers rejection. (4) SAL-CN-10 says the letter is an argument of its own and a quoted sentence is all words. - Minor, not blocking: in src/Salon.Core/Owner.cs the answers to a landing sent back are put at the end of the event's text. `Escalations.OwnerEnding` is then joined to it with only a space, so ' If you cannot settle this, call …' runs on in the same list item as the last answer. The answer's quotation marks keep it readable. Putting the answers before the instruction, or a blank line after the list, would be clearer. - Minor, not blocking: a choice with no bold title and a question over 40 characters is cut with '…' by `StepTitles.Of`. Its heading under "Decided" then ends '….' and holds only part of the question (`PlanQuestions.Answered`). The line asks for the title there, and the whole question stays in the step above it. - Read and found right: choices are recorded before the event that shows the gate, on both paths. Approve is refused by name. `Land` withdraws an approval, keeps the gate shown and merges nothing where a choice is unanswered. Ticks and "Decided" entries go in the landing's commit. The new entries do not match the pattern `PlanQuestions.Read` takes for a task's questions. SAL-CN-7, SAL-CN-10, SAL-CN-12 and commands.md match the code, and the plan's tick of SAL-PL-30d is right. - Tests run here: PlanLandingTests, PlanShowTests, the PlanQuestions and GateQuoting tests by name, and TextRulesTests all passed. Not verified: `salon plan answer` from a real command line. Also, the test of an approval that must not land appends the changed gate record to the log itself, so no test takes a changed choice in from the repository's branch end to end; the author says so too. | 154088 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,138 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,140 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `report` 1, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `test` 1
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 76124 weighted tokens
- review finding: review attempt 2: passed with findings: "- All four findings of the last review are mended. (1) `GateChoice.Text` records the choice's whole question, and `salon plan show` prints it. (2) `Fits` compares that whole text, and the `header`/`footer` row of `PlanShowTests` covers a change past the title. (3) `A_rejected_landings_answers_are_dropped_and_those_of_a_gate_landed_before_stay` covers rejection. (4) SAL-CN-10 says the letter is an argument of its own and a quoted sentence is all words. - Minor, not blocking: in src/Salon.Core/Owner.cs the answers to a landing sent back are put at the end of the event's text. `Escalations.OwnerEnding` is then joined to it with only a space, so ' If you cannot settle this, call …' runs on in the same list item as the last answer. The answer's quotation marks keep it readable. Putting the answers before the instruction, or a blank line after the list, would be clearer. - Minor, not blocking: a choice with no bold title and a question over 40 characters is cut with '…' by `StepTitles.Of`. Its heading under "Decided" then ends '….' and holds only part of the question (`PlanQuestions.Answered`). The line asks for the title there, and the whole question stays in the step above it. - Read and found right: choices are recorded before the event that shows the gate, on both paths. Approve is refused by name. `Land` withdraws an approval, keeps the gate shown and merges nothing where a choice is unanswered. Ticks and "Decided" entries go in the landing's commit. The new entries do not match the pattern `PlanQuestions.Read` takes for a task's questions. SAL-CN-7, SAL-CN-10, SAL-CN-12 and commands.md match the code, and the plan's tick of SAL-PL-30d is right. - Tests run here: PlanLandingTests, PlanShowTests, the PlanQuestions and GateQuoting tests by name, and TextRulesTests all passed. Not verified: `salon plan answer` from a real command line. Also, the test of an approval that must not land appends the changed gate record to the log itself, so no test takes a changed choice in from the repository's branch end to end; the author says so too."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanQuestions.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
