---
task: 20261224-1016-direct
address: SAL-TK-792
workflow: direct
stopped: gate
started: 2026-12-23T23:16:20Z
ended: 2026-12-23T23:17:00Z
branch: sal/tk-792
base: fa2e2504bdb0340e1bbfc87a6c000c224a187e4d
tokens: 63015
by-model: claude-opus-5-5=19906, claude-sonnet-5-5=23203
budget: 0
---

# Task 20261224-1016-direct

## Task

> Correct two passages of SAL-CN-7 (`docs/salon/concepts/SAL-CN-7-plan.md`). Change nothing else.
>
> 1. The rules for a wait written only in words and for `SharedFile` are described as never applying to an approved plan. Since SAL-TK-787 they also hold the steps that a change to an approved plan adds or rewrites; the plan's other steps are still not held to either. Say so where each rule is described. The behaviour is `TogetherAdded` in `src/Salon.Core/PlanChoices.cs`.
> 2. "A plan with no icon is shown as before" does not say how it is shown. Say that it is shown by its title alone.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made both corrections in `docs/salon/concepts/SAL-CN-7-plan.md` and changed nothing else. I ran no build or tests, since this is documentation only. I based the wording on the doc comment of `TogetherAdded` in `src/Salon.Core/PlanChoices.cs`, not on running it.  1. **Wait written only in words:** I added a sentence saying a change to an approved plan is held to this rule for the steps it adds or rewrites, and the plan's other steps are not. 2. **`SharedFile`:** the rule no longer says it is "never reported on a step of an approved plan". It now says it is never reported on a ticked step, nor on a step of an approved plan except one that a change to the plan adds or rewrites. Such steps are still compared with all the same. 3. **Plan icon:** "A plan with no icon is shown as before" now reads "shown by its title alone". | 23203 | 5c65436e |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Two edited lines break the file's ~100-column wrap   docs/salon/concepts/SAL-CN-7-plan.md: line 37 ("...shown by its title alone. An") and line 73 ("the plan adds or rewrites; such steps are compared with all the same. A `- Same file: <reason>` item ... is not") run past the roughly 100-column wrap the rest of the file keeps. Markdown renders them the same, so this does not change the meaning. Rewrapping the two paragraphs would match the file. | 39812 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `search_files` 2, `read_file` 1
- review attempt 1: `read_file` 2, `search_files` 2, 1 refused

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Two edited lines break the file's ~100-column wrap   docs/salon/concepts/SAL-CN-7-plan.md: line 37 ("...shown by its title alone. An") and line 73 ("the plan adds or rewrites; such steps are compared with all the same. A `- Same file: <reason>` item ... is not") run past the roughly 100-column wrap the rest of the file keeps. Markdown renders them the same, so this does not change the meaning. Rewrapping the two paragraphs would match the file."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
