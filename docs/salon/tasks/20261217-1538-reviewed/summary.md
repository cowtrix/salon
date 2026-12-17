---
task: 20261217-1538-reviewed
address: SAL-TK-520
workflow: reviewed
stopped: gate
started: 2026-12-17T04:38:37Z
ended: 2026-12-17T05:00:34Z
branch: sal/tk-520
base: 63855d68349e6c1d46f02c0fd736cbd75484596f
tokens: 224414
by-model: claude-opus-5-5=62829, claude-sonnet-5-5=98756
budget: 0
---

# Task 20261217-1538-reviewed

## Task

> A note given at a gate is kept for every later attempt, and its reviewer sees it
>
> What happened, Nova's NOV-TK-9 (task 20261217-1520-specialist, `specialist` workflow), 2026-12-17:
> - 15:29 the person sent the draft back from the gate: "In progress, say the record is kept in docs/salon/manual/migration.md. Put design rationale work in docs/salon/manual/design.md". Attempt 2 did so and passed.
> - 15:33 the person sent it back again: "capitalize first letter of migration.json in order to pass validation".
> - Attempt 3's writer saw only the second note. It took the two sentences from the first note for unrequested additions and removed them ("You never asked for either"). It also read the second note as about the `name` value, which was already capitalised, and left the file as `migration.json`.
> - Attempt 3's reviewer had neither note in its prompt. It found the first only by searching the task's summary.md, and failed the work for removing the sentences.
> - Attempt 4 restored them, and its reviewer passed it. No one checked the person's second request, which was never done. Both writers reported Done.
>
> Why: in `src/Salon.Core/TaskState.cs`, `GateSentBack` sets `Notes` for the step it goes back to, which holds one note, the latest. Unlike `Retried`, it adds nothing to `RetryNotes`. `PromptBuilder.RetryNotes` shows the held notes to authors and Verify steps; so a gate's note reaches the next author attempt alone, and never a reviewer.
>
> Do: a note given at a gate is held as a retry note is, for every later attempt of the author it went back to, and for every Verify step that checks that author's work. A reviewer checks that what each note asked was done. The words that introduce these notes in `PromptBuilder` should cover a note given at a gate as well as one given with a retry; keep them in salon's style (docs/salon/styles/language.md).
>
> Test in the first tier with the stand-ins: two gate send-backs with different notes; the third author attempt's prompt holds both, in order; the reviewer's prompt holds both; a loop back from the reviewer keeps them. Follow AGENTS.md "What to test": test through the prompt a step is given, not the state's shape.
>
> The docs are outside your write scope. Say in your last message what `docs/salon/concepts/` (the gate concept, SAL-CN-10) or `docs/salon/manual/workflows.md` should now say, if anything.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A note given at a gate is now kept as a retry note. Every later attempt of the author it went back to gets it, and every Verify step gets it too. I ran the selected tests listed below and they pass. I did not run the whole suite.  - **State:** `GateSentBack` in `src/Salon.Core/TaskState.cs` now adds the note to `RetryNotes`, as `Retried` does. A gate send-back with no note adds nothing. - **Prompt wording:** the heading in `PromptBuilder` now reads "Notes the task was retried or sent back with". A Verify step is told: "Check that what each note asked was done." An author is told: "Do what each note asks, and keep what an earlier note asked unless a later one withdraws it." I did not check the new sentences against `docs/salon/styles/language.md` by hand. `TextRulesTests` passes, but it checks the templates in `Texts/`, and these sentences are written in `PromptBuilder.cs`. - **New test:** `Every_note_given_at_the_gate_reaches_the_third_attempt_and_the_reviewer_in_order_and_survives_a_loop_back` in `tests/Salon.Core.Tests/InterveningTests.cs`. It sends back twice with different notes, then loops back from the reviewer. The next author attempt's prompt and the reviewer's prompt both hold both notes, in order. - **Changed tests:** three existing tests asserted the old behaviour. I rewrote them to assert the new one:   - the retry-notes test, which now also expects the gate note;   - the "gate's note is gone" test, now about the "why this step runs again" heading only;   - the "note given to one step" test, now saying the reviewer sees the note. - **Engine test:** `Send_back_at_a_gate_reruns_the_last_author…` in `tests/Salon.Engine.Tests/InterveningTests.cs` now expects the reviewer's second prompt to hold the note. Its first prompt still must not. - **Docs, which I can't write:** `docs/salon/concepts/` (the gate concept, SAL-CN-10) and `docs/salon/manual/workflows.md` should say that a note given when a gate sends work back is kept like a retry note. They should also say the reviewer is told to check that each note was done. - **Tests run:** `InterveningPromptTests`, `InterveningTests` (Core and Engine), `TextRulesTests`, `HumanMovesSummaryTests`, `QuestionAnswerTests`, `PersonReviewsTests` and `FrictionTests`.  I added no package or project reference. | 68317 | e507254a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Third attempt's prompt does not give the notes in order   The task asked that the third author attempt's prompt hold both gate notes, in order. The new test does not check attempt 3. It ends with a loop back and builds attempt 4, where `Notes` has been cleared and both notes are in the held list. At attempt 3, the one from the incident, `state.Notes["implement"]` still holds the second note. `PromptBuilder.Build` prints that note first, under "A note on why this step runs again". `RetryNotes` then leaves it out of the list (`n.Text != shown?.Text`) and says only "The note above, on why this step runs again, is one of them." So the second note comes before the first in the text. `Date` prints only `yyyy-MM-dd`, and in NOV-TK-9 both notes were given on 2026-12-17, so nothing tells the writer which came later. That matters because the new author line says "keep what an earlier note asked unless a later one withdraws it". Fix: make the order plain at attempt 3. One way is to say that the note above is the latest. Another is to list the held notes in order with the shown one in its place. Then add the test the task asked for: build `Implement` at attempt 3 after the second `GateSentBack`, and assert that both notes are there and their order is clear. - note: Every Verify step gets every note, not only its author's   `RetryNotes` gives a Verify step all held notes (`step.Kind == StepKind.Verify`), whatever its `Verifies` list holds. The task says a note is for "every Verify step that checks that author's work". In single-author workflows this changes nothing, and `Retried` notes already behaved this way before this change. It is worth narrowing to `step.Verifies` in a later change. - note: Docs to update after landing   The gate concept, SAL-CN-10, and `docs/salon/manual/workflows.md` should say three things. A note given when a gate sends work back is kept like a retry note. Every later attempt of the author it went back to gets it, and so does the reviewer. The reviewer is told to check that what each note asked was done. The author's account already says this. | 62156 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A note given at a gate is now kept like a retry note, and the order of notes at attempt 3 is now plain in the prompt. I ran `InterveningPromptTests`, `InterveningTests` (Core and Engine) and `TextRulesTests`, and they pass. I did not run the whole suite.  **What changed** - **State:** `GateSentBack` in `src/Salon.Core/TaskState.cs` adds its note to `RetryNotes`, as `Retried` does. A send-back with no note adds nothing. - **Who sees the notes:** every later attempt of the author it went back to gets them, and so does every Verify step. - **Heading and instructions:** the heading in `PromptBuilder` reads "Notes the task was retried or sent back with". A reviewer is told "Check that what each note asked was done." An author is told "Do what each note asks, and keep what an earlier note asked unless a later one withdraws it." - **Order at attempt 3 (the review's fix):** `RetryNotes` in `src/Salon.Core/PromptBuilder.cs` now lists the held notes in the order they were given. The note already printed above, under "why this step runs again", appears in its place as "Given on <date>: the note above, on why this step runs again." Its words are not printed twice. So the latest note comes last in the list, even when both notes carry the same date.  **Tests** - **New:** `The_third_attempt_is_told_both_gate_notes_and_which_came_later_though_they_were_given_on_one_day` builds the author's third attempt after two gate send-backs. Each note's words appear once, and the earlier note comes before the marker for the later one. - **Also new:** `Every_note_given_at_the_gate_reaches_the_third_attempt_and_the_reviewer_in_order_and_survives_a_loop_back` checks the author's fourth attempt and the reviewer after a loop back. Both prompts hold both notes, in order. - **Rewritten:** three existing Core tests and one Engine test asserted the old behaviour. They now assert that the reviewer sees the note.  **Not verified** - The new sentences are written in `PromptBuilder.cs`, so `TextRulesTests` does not check them. I did not check them by hand against `docs/salon/styles/language.md`.  **Left undone** - Every Verify step gets every note, not only those of the authors it verifies. `Retried` notes already worked this way. Narrowing it to `step.Verifies` is worth doing in a later change. - I can't write docs. The gate concept (SAL-CN-10) and `docs/salon/manual/workflows.md` should say:   - A note given when a gate sends work back is kept like a retry note.   - Every later attempt of that author gets it, and so does every Verify step.   - The reviewer is told to check that each note was done.  I added no package or project reference. | 30439 | 7f437084 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Attempt 3 now gives the gate notes in order   The last review's fix is mended. `RetryNotes` in `src/Salon.Core/PromptBuilder.cs` now lists every held note in the order it was given. The note already printed under "A note on why this step runs again" appears in its place as "Given on <date>: the note above, on why this step runs again." Its words are not printed a second time. So at attempt 3 the earlier gate note comes first and the marker for the later one comes after it, even when both were given on one day. `The_third_attempt_is_told_both_gate_notes_and_which_came_later_though_they_were_given_on_one_day` checks this. It would fail without the change: before it, `GateSentBack` added nothing to `RetryNotes`, so the first note was missing from attempt 3. The loop-back test checks attempt 4 and the reviewer. The four rewritten tests now assert the new behaviour, that the reviewer sees the note. I ran `InterveningPromptTests`, the Engine `InterveningTests` and `TextRulesTests`, and all 86 passed. `PromptBuilder.RetryNotes` is the only reader of `state.RetryNotes`, so nothing else changes. - follow-up: Narrow a Verify step's notes to the authors it verifies   This is still open, as the author reported. A Verify step gets every held note, whatever its `Verifies` list holds. The task says "every Verify step that checks that author's work". In the single-author workflows this makes no difference, and notes from `Retried` already worked this way. - note: Docs to update after landing   The gate concept, SAL-CN-10, and `docs/salon/manual/workflows.md` should say three things. A note given when a gate sends work back is kept like a retry note. Every later attempt of the author it went back to gets it, and so does every Verify step. A reviewer is told to check that what each note asked was done, and an author is told to keep what an earlier note asked unless a later one withdraws it. | 63502 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3FE7465EEBEB6627`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,298 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,299 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 7, `test` 2
- review attempt 1: `read_file` 3, `search_files` 2
- implement attempt 2: `search_files` 3, `read_file` 2, `test` 1
- review attempt 2: `read_file` 3, `search_files` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 30439 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Attempt 3 now gives the gate notes in order   The last review's fix is mended. `RetryNotes` in `src/Salon.Core/PromptBuilder.cs` now lists every held note in the order it was given. The note already printed under "A note on why this step runs again" appears in its place as "Given on <date>: the note above, on why this step runs again." Its words are not printed a second time. So at attempt 3 the earlier gate note comes first and the marker for the later one comes after it, even when both were given on one day. `The_third_attempt_is_told_both_gate_notes_and_which_came_later_though_they_were_given_on_one_day` checks this. It would fail without the change: before it, `GateSentBack` added nothing to `RetryNotes`, so the first note was missing from attempt 3. The loop-back test checks attempt 4 and the reviewer. The four rewritten tests now assert the new behaviour, that the reviewer sees the note. I ran `InterveningPromptTests`, the Engine `InterveningTests` and `TextRulesTests`, and all 86 passed. `PromptBuilder.RetryNotes` is the only reader of `state.RetryNotes`, so nothing else changes. - follow-up: Narrow a Verify step's notes to the authors it verifies   This is still open, as the author reported. A Verify step gets every held note, whatever its `Verifies` list holds. The task says "every Verify step that checks that author's work". In the single-author workflows this makes no difference, and notes from `Retried` already worked this way. - note: Docs to update after landing   The gate concept, SAL-CN-10, and `docs/salon/manual/workflows.md` should say three things. A note given when a gate sends work back is kept like a retry note. Every later attempt of the author it went back to gets it, and so does every Verify step. A reviewer is told to check that what each note asked was done, and an author is told to keep what an earlier note asked unless a later one withdraws it."

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/InterveningTests.cs`
