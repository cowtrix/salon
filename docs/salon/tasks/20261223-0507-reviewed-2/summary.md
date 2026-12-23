---
task: 20261223-0507-reviewed-2
address: SAL-TK-707
workflow: reviewed
steps: SAL-PL-65j
stopped: reviewed
started: 2026-12-22T18:07:11Z
ended: 2026-12-22T18:21:57Z
branch: sal/tk-707
base: dd6055a25b8d50c93328f1cd4fff84999ae65b3a
tokens: 167553
by-model: claude-opus-5-5=58723, claude-sonnet-5-5=50107
budget: 0
---

# Task 20261223-0507-reviewed-2

## Task

> Update the Desk's standing instructions, `src/Salon.Core/Texts/desk.md`, so the Desk knows that its proposals may now wait on other work. Steps a to g, already merged on this branch, built the feature:
> - `propose_task` takes an optional `after` (`src/Salon.Tools.Mcp/McpToolServer.cs`, near `ProposeTask` ~line 584; refusals in `src/Salon.Engine/DeskRoom.cs`);
> - approval records a waiting proposal;
> - the server starts its task when the awaited work has merged, or holds it when that work ended unmerged;
> - the person may start it now or drop the wait.
>
> Changes to `desk.md`:
> 1. Line 44 says a task cannot build on unmerged work, so do not propose it yet, tell the person, and propose it when the other task is merged. Replace that standing text. The Desk now proposes such a task at once, with `after`.
> 2. Line 66 explains `salon retry <task> --after <address>` and ends "Only a task can be waited on. A proposal or a plan's step cannot be waited on." Keep the retry text, and make clear that `salon retry --after` still waits on tasks only. Drop "A proposal or a plan's step cannot be waited on."
> 3. Tell the Desk, in the file's existing style: short declarative sentences, one rule each, with tool names through `{{...}}` placeholders where the file uses them for `propose_task`.
>    - It may name in `after` tasks (`SAL-TK-n`), proposals (`SAL-PR-n`), and a plan's step or gate (such as `SAL-PL-63f`).
>    - A wait ends when the awaited work has merged into the repository's branch. For a plan's step, that is when the gate that carries it lands.
>    - It must not wait on work that is done or has ended unmerged. Salon refuses that, and also refuses a plan step that no gate carries and a step the proposal itself builds.
>    - Where awaited work ends unmerged, the proposal is held, and the person decides whether to start it anyway or drop the wait.
>    - It is told when a waiting proposal's task starts, when the proposal is held, and when its wait is dropped. After a drop it may propose again.
>
> Read `ProposeTask`'s `after` description in `McpToolServer.cs` and make the two agree. If the description says something wrong or contradicts `desk.md`, correct the description too; it is in this plan's territory. Otherwise leave it.
>
> Read `tests/Salon.Core.Tests/TextRulesTests.cs` first. The template must pass those rules: words, sentence length, placeholders. Do not write a test that the Desk's prompt names `after`.
>
> Done when:
> - the solution builds;
> - `TextRulesTests` and the existing tests pass;
> - changes stay within `desk.md`, and `McpToolServer.cs` only if needed.
>
> Tick step j in `docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md`.
>
> The step's line, as the user approved it: **What the Desk is told about waits.** `desk.md` drops "A proposal or a plan's step cannot be waited on" and tells the Desk: it may name `after` as tasks, proposals and plan steps or gates; a wait ends on merge; where awaited work ends unmerged the proposal is held and the person decides; it will be told when a waiting task starts, is held or is dropped; it must not wait on work that is done; and `salon retry --after` still waits on tasks only. It also drops the standing text that says to hold a task back until another merges. The tool's `after` description in `McpToolServer.cs` is read for agreement. Tests in `tests/Salon.Core.Tests/TextRulesTests.cs` pass for the template; a test that a Desk's prompt names `after` is not written, since it would restate the text.
>
> This is step SAL-PL-65j of the plan in docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I updated `src/Salon.Core/Texts/desk.md` so the Desk knows its proposals may wait on other work. The text rules, template and Desk-prompt tests I selected passed, but I did not run the full suite or a separate build.  - **Standing text:** the "do not propose yet, tell the person" rule is gone. The Desk now proposes such a task at once and names the awaited work in `after`. The `{{conditions}}` placeholder stays at the end of that bullet. - **New paragraph on waits:** it uses `{{proposeTask}}` and says the following:   - `after` takes tasks (`SAL-TK-n`), proposals (`SAL-PR-n`), and a plan's step or gate (such as `SAL-PL-63f`).   - A wait ends when the awaited work has merged into the repository's branch. For a plan's step, that is when the gate that carries it lands.   - The Desk must not wait on work that is done or has ended unmerged. Salon also refuses a plan step that no gate carries and a step the proposal itself builds.   - Where awaited work ends unmerged, the proposal is held and the person decides whether to start it anyway or drop the wait.   - The Desk is told when a waiting task starts, when a proposal is held, and when a wait is dropped. After a drop it may propose again. - **Retry text:** the `salon retry <task> --after <address>` text stays. "A proposal or a plan's step cannot be waited on." is replaced by "The command `salon retry --after` waits on a task only." - **Tool description:** the `after` description in `McpToolServer.cs` already agrees with this text, so I left it alone. - **Tests:** I wrote none, as asked, and I did not run the process tier. - **Plan:** step `SAL-PL-65j` is ticked.  I added no package or project reference. | 32335 | a1236ab1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: desk.md:52 still says to propose only once merged   The task says to drop the standing text that tells the Desk to hold a task back until other work merges. The author changed line 44, but `src/Salon.Core/Texts/desk.md:52` still ends "When the work that a task needs is merged, propose the task." (just before `{{planFirst}}`). This now contradicts line 44 ("propose the task at once and name that work in `after`") and the new paragraph on waits. A Desk that reads both rules is told to hold back and also not to. Remove that sentence, or change it so it agrees: for example, where the work a task needs is not merged, name that work in `after`. Then tick step j again only once that is done. | 48890 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `desk.md` now tells the Desk that its proposals may wait on other work. I removed the leftover sentence the review found. `TextRulesTests` passed (14 tests). I did not run a separate build or the full suite.  - **Fix this attempt:** I removed "When the work that a task needs is merged, propose the task." before `{{planFirst}}`, around line 52. It contradicted the new rule. - **Standing text (line 44):** the Desk now proposes a task that needs unmerged work at once and names that work in `after`. The "do not propose yet, tell the person" rule is gone. `{{conditions}}` stays at the end of that bullet. - **New paragraph on waits**, using `{{proposeTask}}`:   - `after` takes tasks (`SAL-TK-n`), proposals (`SAL-PR-n`) and a plan's step or gate, such as `SAL-PL-63f`.   - A wait ends when the awaited work has merged into the repository's branch. For a plan's step, that is when the gate that carries it lands.   - The Desk must not wait on work that is done or has ended unmerged. Salon refuses that, and also refuses a plan step that no gate carries and a step the proposal itself builds.   - Where awaited work ends unmerged, the proposal is held. The person decides whether to start the task anyway or drop the wait.   - The Desk is told when a waiting task starts, when the proposal is held and when its wait is dropped. After a drop it may propose again. - **Retry text:** the `salon retry <task> --after <address>` text stays. "A proposal or a plan's step cannot be waited on." is replaced by "The command `salon retry --after` waits on a task only." - **`McpToolServer.cs`:** the `after` description already agrees with `desk.md`, so I left it alone. - **Tests:** I wrote none, as asked. I did not run the process tier. - **Plan:** step `SAL-PL-65j` was ticked in attempt 1 and stays ticked, now that the contradiction is gone.  I added no package or project reference. | 17772 | c0e7732f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: pass | 68556 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,728 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,728 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 4
- implement attempt 2: `read_file` 1, `test` 1
- review attempt 2: `read_file` 2, `search_files` 6, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Core/Texts/desk.md`
