---
task: 20261218-0057-reviewed
address: SAL-TK-536
workflow: reviewed
stopped: gate
started: 2026-12-17T13:57:05Z
ended: 2026-12-17T14:01:46Z
branch: sal/tk-536
base: 0dd86f57285297acb81dfd903bce6810511a28d1
tokens: 189397
by-model: claude-opus-5-5=82210, claude-sonnet-5-5=24977
budget: 0
---

# Task 20261218-0057-reviewed

## Task

> A Specialist settles where work goes before it fills it
>
> Read design.md, "Observed: a Specialist filled pages before it shaped them". In short: Nova's Migration Specialist moved Nova's old plans into two files, by the order it read them. Gameplay and rendering notes were massed in one `manual/design.md`, and its record grew to a table row per claim, most of them "deferred". Its definition's goal named that one file for all rationale. Nothing told it to settle the layout first. The person, 2026-12-17: "It's just dumping things into design.md and migration.md, with no real rhyme or reason."
>
> This is a change to salon's texts. Change no code unless a test of the texts needs it.
>
> Do, in `src/Salon.Core/Texts/specialist.md`:
> - In "Shared plans", say that where the objective adds to a body of documents or code, the Specialist's first plan lays out where things go before content is moved. The layout is by the subject a reader would look under. The person approves it at the plan's gate. Later steps fill one part of the layout each.
> - Say that a finding goes where its subject lives, never in a page kept for its source or its batch.
> - Say that when a task places little of what it read, for example when most of it is deferred, the Specialist stops dispatching and changes the plan instead of going on.
> - Say that the progress record stays short enough for the person to read: what each source gave and where it now is. The detail lives where the content went.
> - Keep the text's voice and its rules (`docs/salon/styles/language.md`, `TextRulesTests`). Say each thing once, and add no more than the four points need.
>
> Do, in `src/Salon.Core/Texts/desk.md`, in the bullet on drafting a Specialist definition:
> - The `goal` states the purpose and the jurisdiction. It names no file to put work in: where work goes is for the Specialist's own plan to settle. The `progress` says what a person checks, briefly.
>
> Tests: only where something outside the texts depends on these words. Write no test that restates them.
>
> Docs: you may not write `docs/`. In your last message, give the words to add to `docs/salon/manual/server.md` (the Specialist sections, and the example definition's notes) and to `docs/salon/concepts/` where a Specialist is described, and a decision bullet for `docs/salon/design.md` quoting the person with the date.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I changed both texts. `TextRulesTests` passes (14 tests). I didn't run the rest of the suite, since salon's check does that.  **`src/Salon.Core/Texts/specialist.md`** ("Shared plans", before "Work that spans several tasks…"): - The first plan lays out where things go before any content is moved. The layout is by the subject a reader would look under, the person approves it at the plan's gate, and later steps each fill one part. - A finding goes where its subject lives, never in a page kept for its source or its batch. - When a task places little of what it read, for example when most of it is deferred, the Specialist stops dispatching and changes the plan. - The progress record stays short enough for the person to read: what each source gave and where it now is. The detail lives where the content went.  **`src/Salon.Core/Texts/desk.md`**, in the bullet on drafting a Specialist definition: - The `goal` states the purpose and the jurisdiction, and names no file to put work in. Where work goes is for the Specialist's own plan to settle. - The `progress` says briefly what a person checks.  I added no test, because nothing outside the texts depends on these words.  I couldn't write `docs/`, so here are the words for it.  **`docs/salon/manual/server.md`** (the Specialist sections, and the notes on the example definition): > A Specialist whose objective adds to a body of documents or code makes its first plan a layout: where things go, by the subject a reader would look under. The person approves the layout at the plan's gate, and later steps each fill one part. A finding goes where its subject lives, never in a page kept for its source or its batch. When a task places little of what it read, the Specialist stops dispatching and changes the plan. Its progress record stays short: what each source gave and where it now is. > > In a definition, the `goal` states the purpose and the jurisdiction and names no file to put work in. The `progress` says briefly what a person checks.  **`docs/salon/concepts/`** (where a Specialist is described): > A Specialist settles where work goes before it fills it. Its first plan lays out the places, by subject, and the person approves that layout. Its goal names no file.  **`docs/salon/design.md`** (decision bullet): > - A Specialist settles where work goes before it fills it. Its first plan lays out the layout by subject, and the person approves it at the gate; a finding goes where its subject lives; a task that places little stops the dispatching and changes the plan; the progress record stays short. A definition's goal names no file. Observed in Nova's Migration Specialist, which massed notes into `manual/design.md`; the person, 2026-12-17: "It's just dumping things into design.md and migration.md, with no real rhyme or reason." | 24977 | a5abb3bc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: The manual's example still asks for a row per claim   The author's words for docs/salon/manual/server.md say the record stays short, but do not say that the Migration example there contradicts them. Its `progress` has the record list "each plan under docs/plan with its claims: covered, deferred with a reason, disputed or still to do", and the first-job message says to "record each claim in `docs/salon/manual/migration.md`". That is the shape the person objected to, and a Desk may copy it. When the docs are written, change both.      Suggested `progress`: "The record, docs/salon/manual/migration.md, says in a line or two for each plan under docs/plan what it gave and where that now is. A plan is done when nothing in it is still to place."      Suggested end of the first job: "Propose a plan that first lays out where their content goes, by subject." The paragraph after it, "`progress` is judged by the record, not by the claim states of one job", then needs its mention of claim states reworded. - follow-up: Where the proposed docs words go, and one to reword   The author's message names no place for the words. In server.md, the layout paragraph fits "A Specialist proposes a plan", and the list of standing instructions under "A Specialist's conversation" ("A session is told...") should also name the layout, the stop when little is placed, and the short record. The `goal` and `progress` sentences fit beside "A definition states a jurisdiction".      No document in docs/salon/concepts/ describes a Specialist itself: SAL-CN-2, 3, 4, 8 and 12 mention one only for grants, escalation, caps and ownership. The proposed concept paragraph therefore has no natural home, and can be left out unless a Specialist concept is written.      The design.md bullet says the first plan "lays out the layout by subject". Better: "Its first plan lays out where things go, by subject". - unverified: No model has been run on the new wording   Whether a Specialist now proposes a layout first, or stops when a task places little, was not tried. The two Specialist eval cases in src/Salon.Eval/Cases/specialist/observed-state/ are about settling observed state, not layout. Migration's next turns on Nova would be the first evidence. Its accepted goal, as design.md quotes it, names docs/salon/manual/design.md for rationale, so that definition needs a redraft too. - note: All four points and the Desk's bullet are in the texts   I compared the diff with the task and with design.md, "Observed: a Specialist filled pages before it shaped them". specialist.md, "Shared plans", has the layout by subject approved at the plan's gate, findings placed by subject, the stop when a task places little, and the short progress record. desk.md says that `goal` names no file and that `progress` is brief. Only these two templates changed. TextRulesTests passes (14 tests). Adding no test is right: I found nothing outside the texts that depends on the words. | 164420 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `7CCAB3A0D870F754`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,465 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 2, `test` 1
- review attempt 1: `read_file` 12, `search_files` 12, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: The manual's example still asks for a row per claim   The author's words for docs/salon/manual/server.md say the record stays short, but do not say that the Migration example there contradicts them. Its `progress` has the record list "each plan under docs/plan with its claims: covered, deferred with a reason, disputed or still to do", and the first-job message says to "record each claim in `docs/salon/manual/migration.md`". That is the shape the person objected to, and a Desk may copy it. When the docs are written, change both.      Suggested `progress`: "The record, docs/salon/manual/migration.md, says in a line or two for each plan under docs/plan what it gave and where that now is. A plan is done when nothing in it is still to place."      Suggested end of the first job: "Propose a plan that first lays out where their content goes, by subject." The paragraph after it, "`progress` is judged by the record, not by the claim states of one job", then needs its mention of claim states reworded. - follow-up: Where the proposed docs words go, and one to reword   The author's message names no place for the words. In server.md, the layout paragraph fits "A Specialist proposes a plan", and the list of standing instructions under "A Specialist's conversation" ("A session is told...") should also name the layout, the stop when little is placed, and the short record. The `goal` and `progress` sentences fit beside "A definition states a jurisdiction".      No document in docs/salon/concepts/ describes a Specialist itself: SAL-CN-2, 3, 4, 8 and 12 mention one only for grants, escalation, caps and ownership. The proposed concept paragraph therefore has no natural home, and can be left out unless a Specialist concept is written.      The design.md bullet says the first plan "lays out the layout by subject". Better: "Its first plan lays out where things go, by subject". - unverified: No model has been run on the new wording   Whether a Specialist now proposes a layout first, or stops when a task places little, was not tried. The two Specialist eval cases in src/Salon.Eval/Cases/specialist/observed-state/ are about settling observed state, not layout. Migration's next turns on Nova would be the first evidence. Its accepted goal, as design.md quotes it, names docs/salon/manual/design.md for rationale, so that definition needs a redraft too. - note: All four points and the Desk's bullet are in the texts   I compared the diff with the task and with design.md, "Observed: a Specialist filled pages before it shaped them". specialist.md, "Shared plans", has the layout by subject approved at the plan's gate, findings placed by subject, the stop when a task places little, and the short progress record. desk.md says that `goal` names no file and that `progress` is brief. Only these two templates changed. TextRulesTests passes (14 tests). Adding no test is right: I found nothing outside the texts that depends on the words."

## Files reported changed

- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist.md`
