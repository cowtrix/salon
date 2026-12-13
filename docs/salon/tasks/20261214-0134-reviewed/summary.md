---
task: 20261214-0134-reviewed
address: SAL-TK-369
workflow: reviewed
stopped: gate
started: 2026-12-13T14:34:31Z
ended: 2026-12-13T14:58:06Z
branch: sal/tk-369
base: 88cf94704825b865f10e56512f8540f3c2e0eab2
tokens: 110378
by-model: claude-opus-5-5=35831, claude-sonnet-5-5=38716
budget: 0
---

# Task 20261214-0134-reviewed

## Task

> The built-in `docs` workflow may write `docs/salon/manual/**`.
>
> The person agreed to this on 2026-12-14, after SAL-TK-368 stopped: it was asked to mend a sentence of `docs/salon/manual/page.md`, and the `docs` workflow (`src/Salon.Engine/Templates/docs.json`) writes only the concepts, the plans, `design.md` and `README.md`. This repository asks that a change to what salon does changes its concept or the manual, so the manual has to be within a documentation task's reach.
>
> 1. Add `docs/salon/manual/**` to what the workflow's author may write. Nothing else is widened. What salon protects (`Policy.BuiltInProtectedPaths`) stays protected.
> 2. Find whatever tells an agent or the person where the `docs` workflow writes, in `src/Salon.Core/Texts/` and elsewhere in `src/`, and make it agree.
> 3. Change the tests that hold the old scope where there are some. Add one only if it can fail for something a user would meet: see "What to test" in `AGENTS.md`.
>
> You may not write under `docs/`. If a document lists what the workflow may write, give the new words in your last message. The reviewer should not fail the work for those documents.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The built-in `docs` workflow may now write `docs/salon/manual/**`, and nothing else is widened.  **Changed** - `src/Salon.Engine/Templates/docs.json`: added `docs/salon/manual/**` to what the `write` step may write. - `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`: the test of what the Desk is told the workflow writes now includes the manual. I added no new test, because this one already fails if the manual drops out of the scope.  I ran `DeskRoomWritesTests` and `DocsWorkflowTests`: 23 passed. I left the full build and test run to salon's checks.  **Other places that say where `docs` writes:** I found none in `src/` that needed changing. The Desk's list of what each workflow writes is built from `docs.json`, and no text in `src/Salon.Core/Texts/` lists the scope. The protected paths are unchanged. The `plan` workflow still writes only plans and concepts.  **Documents to update** (I may not write under `docs/`):  - `docs/salon/manual/workflows.md`, replacing the sentence that starts on line 4:   > `docs` writes `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs none before its review.  - `docs/salon/design.md`, around line 410, replacing the first sentence of that point:   > `docs` is a built-in workflow. Its author writes `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and no code.  A running salon will only have the wider scope once a build with this change is installed. A follow-up `docs` task for the `page.md` sentence from SAL-TK-368, or for the two edits above, needs that first. | 38716 | c9cf7b7a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 71662 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Friction

- waited: 17 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.Engine/Templates/docs.json`
- `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`
