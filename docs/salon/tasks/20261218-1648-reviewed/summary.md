---
task: 20261218-1648-reviewed
address: SAL-TK-554
workflow: reviewed
steps: SAL-PL-49j
stopped: reviewed
started: 2026-12-18T05:48:24Z
ended: 2026-12-18T05:57:47Z
branch: sal/tk-554
base: 5f0154f8841d2f40d4a474c74282eefa8876f1fd
tokens: 71297
by-model: claude-opus-5-5=21340, claude-sonnet-5-5=28617
budget: 0
---

# Task 20261218-1648-reviewed

## Task

> Wanted: in `src/Salon.Core/Texts/specialist.md`, a Specialist is told where each kind of finding belongs. Today one line under "## Shared plans" (about line 96) says: "A finding worth sharing goes into the project's documentation, through a plan that you propose." That is a catch-all. The person, 2026-12-18: "when an agent is given a suggested 'catch all fallback' option, it just tends to pick that even when a more structured choice would be clearly better."
>
> Replace it so that:
> - a finding about what a term means goes to the term's concept;
> - a finding about behaviour goes to the document that the repository's context files, map or README name for that behaviour.
> The text no longer offers the project's documentation at large as the home of a finding. A Specialist still writes no file: the finding gets there through a plan that it proposes, as the line says now.
>
> This text is given to Specialists of any repository, not only salon's. Name no file or folder of this repository (no `design.md`, no `docs/salon/concepts/`) in the new wording, and offer no new fallback home. The person, 2026-12-18: "salon's own structure ... is not necessarily the structure that should be done elsewhere."
>
> Change nothing else in the template. Follow `docs/salon/styles/language.md`.
>
> Done when the line is replaced as above and `TextRulesTests` in `tests/Salon.Core.Tests/` pass. Add no test that restates the words of the text.
>
> The step's line, as the user approved it: **A Specialist's findings have homes.** In `src/Salon.Core/Texts/specialist.md`, a finding about what a term means goes to the term's concept, and a finding about behaviour goes to the document that the repository's context files, map or README name for the behaviour. The text no longer offers the project's documentation at large as the home of a finding. The text rules of `TextRulesTests` pass.
>
> This is step SAL-PL-49j of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I replaced the catch-all line in `src/Salon.Core/Texts/specialist.md` with:  > A finding worth sharing goes through a plan that you propose: > > - A finding about what a term means goes to the term's concept. > - A finding about behaviour goes to the document that the repository's context files, map or README name for the behaviour.  - **Fallback:** the new wording offers no fallback home and names no file or folder of this repository. Nothing else in the template changed. - **Tests:** `TextRulesTests` passed (14 passed, 0 failed). I added no test, and ran no build or other tests. - **Plan:** I ticked `SAL-PL-49j`.  Nothing is left undone. | 28617 | 855f29b9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: The line is replaced as asked, nothing else changed   The diff changes only the line under "## Shared plans" in `src/Salon.Core/Texts/specialist.md` and the tick of `SAL-PL-49j` in the plan. The new lead line keeps "through a plan that you propose". Two bullets give the homes: a finding about a term's meaning goes to the term's concept, and a finding about behaviour goes to the document that the repository's context files, map or README name. Neither the lead line nor the bullets name the project's documentation at large, a file or folder of this repository, or any other fallback home. I checked the text against `docs/salon/styles/language.md` part 3. It has no semicolon and no pronoun standing for a thing named earlier. The longer bullet is exactly 20 words, so it is within the limit. The check run passed `TextRulesTests` along with the rest of the first tier. No test was added. The tick `{by SAL-TK-554; small}` matches what was built. - follow-up: Neither home fits a finding about neither   The person asked for no fallback, so the text gives none. A Specialist with a finding that is about neither a term nor behaviour, or one in a repository with no concepts, is now told nothing about where the finding goes. If that turns up in use, the answer is another structured home, not a catch-all. | 42680 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,521 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 3, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 3

## Friction

- review finding: review attempt 1: passed with findings: "- note: The line is replaced as asked, nothing else changed   The diff changes only the line under "## Shared plans" in `src/Salon.Core/Texts/specialist.md` and the tick of `SAL-PL-49j` in the plan. The new lead line keeps "through a plan that you propose". Two bullets give the homes: a finding about a term's meaning goes to the term's concept, and a finding about behaviour goes to the document that the repository's context files, map or README name. Neither the lead line nor the bullets name the project's documentation at large, a file or folder of this repository, or any other fallback home. I checked the text against `docs/salon/styles/language.md` part 3. It has no semicolon and no pronoun standing for a thing named earlier. The longer bullet is exactly 20 words, so it is within the limit. The check run passed `TextRulesTests` along with the rest of the first tier. No test was added. The tick `{by SAL-TK-554; small}` matches what was built. - follow-up: Neither home fits a finding about neither   The person asked for no fallback, so the text gives none. A Specialist with a finding that is about neither a term nor behaviour, or one in a repository with no concepts, is now told nothing about where the finding goes. If that turns up in use, the answer is another structured home, not a catch-all."

## Files reported changed

- `src/Salon.Core/Texts/specialist.md`
