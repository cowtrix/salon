---
task: 20261226-0035-reviewed-4
address: SAL-TK-903
workflow: reviewed
steps: SAL-PL-86d
stopped: reviewed
started: 2026-12-25T13:35:35Z
ended: 2026-12-25T13:42:10Z
branch: sal/tk-903
base: 0b77283d3dacbb47025f4bba3038a82de6ed90e3
tokens: 153949
by-model: claude-opus-5-6=48280, claude-sonnet-5-6=57389
budget: 0
---

# Task 20261226-0035-reviewed-4

## Task

> Where to start: the private `RetryNotes` in `src/Salon.Core/PromptBuilder.cs`, and its one call in the same file.
>
> - The notes are held in the order they were given, and the same words given twice are printed once, at the later date. So the last note printed is the latest.
> - A note is printed in one of two forms: with its date and its text, or as "the note above, on why this step runs again" where the prompt has printed its text already. The latest note is often the second form, so both forms need the mark.
> - An author sees only the notes of its own step. A reviewer (`StepKind.Verify`) sees the notes of every step. "Latest" is the latest of the notes that the prompt shows.
> - Today the author is told "keep what an earlier note asked unless a later one withdraws it", and the reviewer is told "Check that what each note asked was done." The reviewer's sentence is what makes a reviewer fail work that followed the later note. The rule on a later note must be one text that both prompts carry, and neither sentence may contradict it. What an earlier note asked still holds where no later note contradicts it.
> - Two notes can carry the same date, so the date alone does not show which is latest.
>
> Settled: the dates and the keeping of earlier notes are built, and stay. Notes amend the brief and never a plan's step line; keep that sentence.
>
> Tests: the new file is `tests/Salon.Core.Tests/RetryNotesTests.cs`. Copy the set-up from `tests/Salon.Core.Tests/InterveningTests.cs`, where `Every_note_given_at_the_gate_reaches_the_third_attempt_and_the_reviewer_in_order_and_survives_a_loop_back` builds both prompts from two notes, and `The_third_attempt_is_told_both_gate_notes_and_which_came_later_though_they_were_given_on_one_day` covers the "note above" form. Those tests compare exact text around each note, so some may need the new wording. Consider also a single note: say whether it is marked, and test it.
>
> Done when an author's and a reviewer's prompt with two contradicting notes each show which one holds, in the same words.
>
> The step's line, as the user approved it: **The latest note is marked.** The section of notes that `PromptBuilder.RetryNotes` writes marks which note is latest and says that a later note replaces what it contradicts in an earlier one. The reviewer is told the same, in the same words, so that a reviewer does not fail work for following the later note. A test is to catch a prompt of an author or of a reviewer, with two notes that contradict each other, that does not show which one holds.
>
> This is step SAL-PL-86d of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-86d is built and ticked. An author's and a reviewer's prompt now show which of two contradicting notes holds, in the same words. The build passed, and the 103 selected `Salon.Core` tests passed.  **What the prompts now say**, in `src/Salon.Core/PromptBuilder.cs`: - **Both prompts:** "The notes are listed in the order they were given. A later note replaces what it contradicts in an earlier one, and what an earlier note asked still holds where no later note contradicts it." - **Author:** "Do what still holds of each note." - **Reviewer:** "Check that what still holds of each note was done." This replaces "Check that what each note asked was done", which made a reviewer fail work that followed the later note. - **The mark:** the latest note reads "Given on 2026-12-17, the latest note", both when its text is printed and when it is "the note above".  The sentence saying notes never change a plan's step line is unchanged.  **A single note is not marked**, because "latest" would suggest there are earlier ones. It still carries the rule about later notes, so there is one text for every case.  **Tests:** the new `tests/Salon.Core.Tests/RetryNotesTests.cs` covers: - two contradicting notes, in both prompts - "latest" counting only the notes that prompt shows - the same words given again becoming the latest - the single note  **Files the plan does not list for this step:** - `tests/Salon.Core.Tests/InterveningTests.cs`: one expected string needed the new mark. - `docs/salon/concepts/SAL-CN-3-escalation.md`: it describes retry notes, so it now says a later note replaces what it contradicts and that the latest is marked.  **Not verified:** I haven't run a real reviewer on contradicting notes, so the tests show what the prompts say, not how a model acts on them. | 57389 | a4ce36aa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No model was run on contradicting notes   The tests and my reading show what the author's and the reviewer's prompts say. Nobody has run a real reviewer on two contradicting notes to see that it passes work that followed the later one. `src/Salon.Eval` has the place for such a case, should the friction come back. | 96560 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,032 tests passed

## Tool calls

- implement attempt 1: `search_files` 8, `read_file` 5, `list_files` 1, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 8, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: No model was run on contradicting notes   The tests and my reading show what the author's and the reviewer's prompts say. Nobody has run a real reviewer on two contradicting notes to see that it passes work that followed the later one. `src/Salon.Eval` has the place for such a case, should the friction come back."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Core/PromptBuilder.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Core.Tests/RetryNotesTests.cs`
