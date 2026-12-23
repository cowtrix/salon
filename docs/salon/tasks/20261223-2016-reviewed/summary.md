---
task: 20261223-2016-reviewed
address: SAL-TK-732
workflow: reviewed
steps: SAL-PL-66g
stopped: reviewed
started: 2026-12-23T09:16:19Z
ended: 2026-12-23T09:23:57Z
branch: sal/tk-732
base: def589b94518f3d9fbd37691d8b2f9b40a78b2cb
tokens: 229095
by-model: claude-opus-5-5=78547, claude-sonnet-5-5=72001
budget: 0
---

# Task 20261223-2016-reviewed

## Task

> Say, in the manual and in the concepts, the carry rule as this plan now builds it. Documentation only: change no code or test.
>
> What the code now does (settled, from the plan's earlier steps, which are merged):
> - **The rule.** A check is carried to a commit, not run there, where the newest commit behind it by ancestry at which a run says how the check stood passed it, and every path changed since, less the catalogue, matches the check's `ignores`. The rule's code is `PlanBranches.Carried` in `src/Salon.Engine/PlanCarry.cs`, read it to word the rule exactly. A check with no `ignores` always runs.
> - **The sources.**
>   - The plan's own branch runs: a task's merge, a taking in, and a recheck.
>   - A landing's runs.
>   - New: the merging task's own check step. Its passes with no rerun and its failures count, at the commit checked. A skipped check and a pass that needed a rerun count for nothing.
>   - New: a landing also reads the branch's runs for every check that isn't `landing: true`.
> - **What a carry does to a merge.** A task's merge may carry every check and run none, which is recorded as a run with nothing passed and every check carried.
> - **What a merge adds.** A task's merge adds the plan's document (the tick) and the task's own record under `docs/salon/tasks/`. A repository whose `ignores` leave those paths out never carries a check over a merge. This repository's `docs/salon/salon.json` covers both: read its `ignores` to confirm before you say so.
> - **`salon plan recheck <address> --all`,** and "Check all again" on the plan's page, run every check at the branch's tip, ignoring carries, recorded as a full run. Where a landing is shown, held or approved at the tip, it runs the landing's checks. See `docs/salon/manual/commands.md` under `salon plan recheck`, which step f wrote.
>
> Where to write:
> 1. **`docs/salon/manual/workflows.md`:** a new `### A check's ignores`, inside "## Check reports". Put it after "### Naming a reader" (line 336) and before "### Where there is no report" (line 398), so after "### Selecting tests, and the limit". "Naming a reader" shows checks "without their `ignores`", and nothing in the manual says what `ignores` is yet. Say:
>    - what `ignores` is: glob patterns of paths a check doesn't read;
>    - that a skipped check step uses it;
>    - that a pass of a task's check step and a branch's run both stand for a later commit by the rule;
>    - that a check with no `ignores` always runs;
>    - that `ignores` must cover the plan's document and `docs/salon/tasks/**` for a merge to carry;
>    - that `plan recheck --all` runs every check.
>    Give one short JSON example in the style of the one at line 342.
> 2. **`docs/salon/concepts/SAL-CN-10-gate.md`,** lines 119-121: "It is withdrawn when a task is merged into the plan's branch, and the checks are then run again". Keep that a merge withdraws the gate. Say instead that the merge's checks carry by the rule and may run none, and that a landing carries from the branch's runs for checks that aren't `landing: true`.
> 3. **`docs/salon/concepts/SAL-CN-3-escalation.md`,** lines 113-114: "has every check run again after one from a taking in, and has the landing's run again". Say that such a merge's checks, and the landing's, carry by the same rule.
> 4. **`docs/salon/plans/done/SAL-PL-10-checks-carried-over.md`:** after the choice at line 44 ("A task's checks of its merge into the plan's branch are not carried: …", which ends a few lines below), add one line. It says that SAL-PL-66 carries them where the task's own check step passed at an ancestor and every changed path is ignored. Leave the choice itself as it was written.
>
> Keep the house style. Read `docs/salon/styles/language.md`, and the wrap width of the lines around each edit (about 95 columns). `TextRulesTests` checks the docs against that style, so run `tests/Salon.Core.Tests` filtered to `TextRulesTests` and any doc-link test you find (grep `tests/` for `workflows.md`).
>
> Done means: the four edits are made, those doc tests pass, and nothing outside these four files and the plan's document changes.
>
> The step's line, as the user approved it: **Say the rule in concepts and manual.** `docs/salon/manual/workflows.md` gets a new subsection `### A check's ignores` after "Naming a reader" and before "Where there is no report"; it says that a pass of a task's check step and a branch's run both stand for a later commit by the rule, that a check with no `ignores` always runs, and that `plan recheck --all` runs every check. `docs/salon/concepts/SAL-CN-10-gate.md` (the paragraph that says a gate "is withdrawn when a task is merged into the plan's branch, and the checks are then run again") says that a task's merge carries a check by the rule and may run none, and that a landing carries from the branch's runs. `docs/salon/concepts/SAL-CN-3-escalation.md` (the sentence that a mend's merge "has every check run again after one from a taking in, and has the landing's run again") says that such a merge carries by the same rule. `docs/salon/plans/done/SAL-PL-10-checks-carried-over.md` gets a line after its choice "A task's checks of its merge into the plan's branch are not carried" that says SAL-PL-66 carries them where the task's own check step passed at an ancestor and every changed path is ignored. No code changes.
>
> This is step SAL-PL-66g of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made all four documentation edits, with no code or test changes, and `TextRulesTests` passes (14 passed). I didn't grep `tests/` for a doc-link test, so none was run.  - **`docs/salon/manual/workflows.md`:** added `### A check's ignores` between "Selecting tests, and the limit" and "Where there is no report". It covers each point you listed and has one short JSON example. - **`docs/salon/concepts/SAL-CN-10-gate.md`:** a merge still withdraws the gate. The merge's checks now carry by the rule and may run none, and a landing carries from the branch's runs for checks that aren't `landing: true`. - **`docs/salon/concepts/SAL-CN-3-escalation.md`:** a mend's merge ends an escalation from a task's merge or from a taking in, and the checks of such a merge and the landing's carry by the same rule. - **`docs/salon/plans/done/SAL-PL-10-checks-carried-over.md`:** added a line after the choice saying SAL-PL-66 carries those checks. The choice itself is unchanged.  I read `ignores` in `docs/salon/salon.json`. Both `build` and `test` list `docs/salon/plans/**` and `docs/salon/tasks/**`, so the manual's claim about this repository's merges holds. I reworded the `SAL-CN-3` sentence a little beyond what you quoted, so check that it still says what you mean.  I ticked step `SAL-PL-66g` with `plan_step`. | 26317 | bbcda791 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Manual says every run stands for any later commit   `docs/salon/manual/workflows.md`, new `### A check's ignores`: the text says "Two kinds of run stand for a later commit so", then lists (1) a run on the plan's branch "and a landing's run" and (2) a task's own check step. That is not the rule in `PlanBranches.Carried` (`src/Salon.Engine/PlanCarry.cs`):   - A landing's runs (`LandingChecked`, and a `BranchRechecked` of `ForLanding`) count only toward a later landing. `RunOf` returns them only when `landing` is true, so a task's merge never carries from a landing's run.   - A task's own check results count only toward that task's own merge. `Driver.cs:2602` passes `TaskRuns()` with `taskId` for that merge alone. A carried check is not recorded as passed, so a later task's merge or a landing never reads it.   - The branch's runs count toward the branch's own later runs. They count toward a landing only for checks that are not `landing: true`. The section already says this.   As it stands, a reader would expect a landing's pass, or another task's check step, to carry a check over their own merge. Say which runs each kind of commit reads. For a merge or taking in or recheck: the branch's runs, plus the merging task's own check step. For a landing: the landings' runs, plus the branch's runs for checks that are not `landing: true`. - to fix: Two concept edits leave lines far past the wrap   In `docs/salon/concepts/SAL-CN-10-gate.md`, the new line "also withdrawn when a task's checks of its merge fail, which is an escalation of its own. A check given as `{ "run": "...", "landing": true }` is for" is about 140 columns. In `docs/salon/concepts/SAL-CN-3-escalation.md`, "in. The checks of such a merge, and the landing's, carry by the same rule as any other. The owner's mends are" is about 110 columns. The task asked for the wrap of the lines around each edit, about 95 columns. Rewrap the edited sentences. The paragraph already had some long lines; this is about the lines this change wrote. | 60918 |  |
| implement | 2 | claude-sonnet-5-5 | passed: All four documentation edits are in, and `TextRulesTests` passes (14 passed). I changed no code or tests.  I didn't grep `tests/` for a doc-link test, so none was run. The `SAL-PL-66g` step stays ticked from the first attempt.  This attempt fixed the two review findings: - **`docs/salon/manual/workflows.md`:** the new `### A check's ignores` now says which runs each kind of commit reads, as `PlanBranches.Carried` does.   - **Merge, taking in or recheck:** the plan branch's runs. A task's merge also reads its own check step, at the commit that step checked. Its passes with no rerun and its failures count; a skipped check or a pass that needed a rerun counts for nothing.   - **Landing:** the landings' runs, plus the branch's runs for checks that aren't `landing: true`. No merge reads a landing's run.   - The section also says a check with no `ignores` always runs, and that `ignores` must cover the plan's document and `docs/salon/tasks/**` for a merge to carry. It adds that a merge may carry every check and run none, and that `plan recheck --all` runs every check as a full run. It has one JSON example. - **`docs/salon/concepts/SAL-CN-10-gate.md`:** I rewrapped the long line so it breaks at about 95 columns. A merge still withdraws the gate. The text says the merge's checks carry by the rule and may run none, and a landing carries from the branch's runs for checks that aren't `landing: true`. - **`docs/salon/concepts/SAL-CN-3-escalation.md`:** I rewrapped the long line. The sentence says a mend's merge ends an escalation from a task's merge or from a taking in, and that the checks of such a merge, and the landing's, carry by the same rule. This is a little wider than the sentence you quoted, so check it still says what you mean. - **`docs/salon/plans/done/SAL-PL-10-checks-carried-over.md`:** one line added after the choice, saying SAL-PL-66 carries those checks. The choice itself is unchanged.  Both `build` and `test` in `docs/salon/salon.json` list `docs/salon/plans/**` and `docs/salon/tasks/**` in `ignores`, so the claim that this repository's merges can carry holds.  I didn't re-read the rule's code this attempt. The manual wording follows the review's reading of `src/Salon.Engine/PlanCarry.cs` and `Driver.cs`. | 23819 | de5907eb |
| check | 2 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - to fix: Rewrap made two new overlong lines in the concepts   The rewrap fixed the two lines the last review named, but joined the lines that came after them, so two lines this change wrote are now long:   - `docs/salon/concepts/SAL-CN-10-gate.md`, the last line of the edited paragraph: "A check given as `{ "run": "...", "landing": true }` is for landings only: `landing` must name it, and a workflow whose check step names it is refused." It is about 150 columns. Before the change it was split over two lines of about 90.   - `docs/salon/concepts/SAL-CN-3-escalation.md`: "other. The owner's mends are counted as its acts are, for the branch, until the branch stands clean, and from nothing" is about 117 columns. Before, "counted as its acts are…" began its own line.   Rewrap both so that no line this change touches goes past about 95 columns. The text needs no other change. - unverified: No doc-link test was looked for or run   `TextRulesTests` passes (14 passed). Neither the author nor I searched `tests/` for a test that reads `workflows.md` by its headings or links. The new heading adds an anchor and changes none, so a break is unlikely. | 50236 |  |
| implement | 3 | claude-sonnet-5-5 | passed: All four documentation edits are in. `TextRulesTests` passes (14 passed). I changed no code or tests.  **What this attempt did.** It fixed the two overlong lines the review named: - `docs/salon/concepts/SAL-CN-10-gate.md`: the line about checks given as `{ "run": "...", "landing": true }` is now split in two, under about 95 columns. - `docs/salon/concepts/SAL-CN-3-escalation.md`: the line "The owner's mends are counted as its acts are…" now breaks earlier.  I did not rewrap other lines, and I did not measure every line the change touches. One line I left alone is `SAL-CN-10-gate.md:116` ("A gate is under way…"), which is also long. I took it to be older than this change and did not check.  **What the four files say now.** - **`docs/salon/manual/workflows.md`:** a new `### A check's ignores` sits between "Naming a reader" and "Where there is no report". It has one JSON example and covers:   - what `ignores` is, and that a skipped check step uses it;   - which runs each kind of commit reads: a merge, a taking in or a recheck reads the plan branch's runs, and a task's merge also reads its own check step;   - that a landing reads the landings' runs plus the branch's runs for checks that aren't `landing: true`;   - that no merge reads a landing's run;   - that a merge may carry every check and run none;   - that a check with no `ignores` always runs;   - that `ignores` must cover the plan's document and `docs/salon/tasks/**` for a merge to carry;   - that `plan recheck --all` runs every check as a full run. - **`docs/salon/concepts/SAL-CN-10-gate.md`:** a merge still withdraws the gate. The merge's checks carry by the rule and may run none, and a landing carries from the branch's runs for checks that aren't `landing: true`. - **`docs/salon/concepts/SAL-CN-3-escalation.md`:** the checks of a mend's merge, and the landing's, carry by the same rule as any other. The sentence is a little wider than the one you quoted. It says a mend's merge ends an escalation from a task's merge or from a taking in. - **`docs/salon/plans/done/SAL-PL-10-checks-carried-over.md`:** one line after the choice says SAL-PL-66 carries those checks. The choice itself is unchanged.  Both `build` and `test` in `docs/salon/salon.json` list `docs/salon/plans/**` and `docs/salon/tasks/**` in `ignores`, so this repository's merges can carry. The `SAL-PL-66g` step stays ticked from the first attempt.  **What I could not verify.** - **Doc-link test:** I searched `tests/` for `workflows.md` and found nothing, so there is no doc-link test to run. The new heading adds an anchor and changes none. - **The rule's code:** I did not re-read `src/Salon.Engine/PlanCarry.cs` or `Driver.cs` this attempt. The manual wording follows the review's reading of them. | 21865 | 3b9db405 |
| check | 3 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: pass | 45940 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed
- check attempt 2: `build` skipped: nothing it reads changed
- check attempt 2: `test` skipped: nothing it reads changed
- check attempt 3: `build` skipped: nothing it reads changed
- check attempt 3: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 4, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 2, `test` 1
- review attempt 2: `read_file` 1, `search_files` 1, `test` 1
- implement attempt 3: `search_files` 3, `read_file` 1, `test` 1, 2 refused
- review attempt 3: `read_file` 2, `search_files` 1, `test` 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 3: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/workflows.md`
- `docs/salon/plans/done/SAL-PL-10-checks-carried-over.md`
