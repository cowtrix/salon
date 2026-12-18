---
task: 20261219-0115-reviewed
address: SAL-TK-578
workflow: reviewed
stopped: gate
started: 2026-12-18T14:15:54Z
ended: 2026-12-18T15:09:52Z
branch: sal/tk-578
base: 45b91d0e78138fdac61f0535453e4526fa35ebef
tokens: 422938
by-model: claude-opus-5-5=51301, claude-sonnet-5-5=320336
budget: 0
---

# Task 20261219-0115-reviewed

## Task

> A task's check skips a check whose `ignores` covers every path the task changed
>
> A check in `salon.json` may name `ignores`, globs of paths whose change cannot make it fail, as Nova's do: `"build": { "run": "tools\\salon\\check.cmd build", "ignores": ["docs/**", "AGENTS.md", "CLAUDE.md"] }`. Salon reads `ignores` only for a plan's branch (`PlanCarry` in src/Salon.Engine/PlanCarry.cs, `PlanHolds`), never in a task's own check step. So a task that changed only manual pages still waits in the resource queue and runs a full build and test: Nova's NOV-TK-21 spent 27 minutes on that, NOV-TK-20 12 minutes (2026-12-18).
>
> What is wanted:
> - A task's check step does not run a check whose `ignores` matches every path the task's branch changed from its base. It records the check as not run because nothing it reads changed, in the task's log, and the step goes on with the checks that remain; where none remain, the step passes.
> - The task's page and `salon` output show such a check as skipped, with that reason in a few words, not as passed.
> - A check with no `ignores`, or a task with one changed path it does not ignore, runs as now.
> - A plan's landing and branch checks keep their own rules (they already carry checks this way); a skipped task check must not count as a pass that a plan's landing carries.
>
> Tests on the first tier, on the simulated repository: a docs-only change skips an ignoring check and runs one that does not ignore; one code path among docs paths runs it.
>
> Concepts and manual: the manual does not say what `ignores` does today. Give, in your last message under "Concepts", the words the manual (likely docs/salon/manual/workflows.md or the part that describes `salon.json` checks) should say about `ignores` for a task and for a plan. Do not write docs/salon/concepts/** or docs/salon/manual/**; this workflow cannot write them.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task's check step now skips a check whose `ignores` covers every path the task's branch changed from its base. The build succeeded and the first-tier tests I selected passed.  **What changed** - **Skipping:** a skipped check doesn't wait in the resource queue, and the step goes on with the other checks. If none are left, the step passes. - **Record:** the task's log gets a new `checkSkipped` event rather than a check result, so nothing can read it as a pass. A plan's landing only carries passes from the plan's own log, so plan behaviour is unchanged. - **Where it shows:** the task's page, `salon`'s output, the summary, `read_log`, the Desk's status and the reviewer's prompt all say skipped, "nothing it reads changed". - **Step result:** for example, `checks passed; test skipped: nothing it reads changed`. Where every check is skipped it doesn't say "passed", though the step itself still shows as passed. - **Tests:** `CheckSkipTests` runs on the simulated repository and covers a docs-only change, one code path among docs, and every check skipped. `SkippedCheckTests` covers the page.  **Behaviour to know about** - A task that changed no files also skips every check that has `ignores`, because all of its (zero) changed paths are covered. - Salon's catalogue file never counts as a changed path, as with plan checks. - If salon can't tell what changed, every check runs. - An older build reading a log that holds `checkSkipped` will report that line as unreadable, so update the server along with the command.  **Not verified** - I didn't look at the new line in a browser, because no mock scene has a skipped check. - The line `salon` prints for a skipped check isn't tested; only the data behind it is. - I didn't run the process-tier tests.  No packages or project references were added.  ## Concepts Suggested words for `docs/salon/manual/workflows.md`, or wherever `salon.json` checks are described:  > A check may name `ignores`, a list of path patterns whose change cannot make it fail: `"build": { "run": "…", "ignores": ["docs/**", "AGENTS.md"] }`. Salon's catalogue never counts as a changed path. > > **In a task**, a check step does not run a check that ignores every path the task's branch changed from its base. It waits for no resources. The task shows it as skipped, "nothing it reads changed", not as passed. The other checks run, and where none remain the step passes. A check without `ignores` always runs. > > **In a plan**, a landing's checks and the checks salon runs on the plan's branch after taking in the repository's branch may carry a check: it is not run where it passed at an earlier commit, in a run of the same kind, and ignores every path changed since. A task's skipped check is no pass and is never carried. The checks of the plan's branch after a task is merged into it run in full. While a landing's checks run, salon holds off taking in the repository's branch where every landing check ignores all it would change. | 320336 | f6c90980 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A task that changed no paths skips every ignoring check   In `Driver.RunChecks` (src/Salon.Engine/Driver.cs:2731) `changed.All(...)` is true when nothing changed, so a check step on a task with no changes runs no check that has `ignores`. This follows the task's wording, and `PlanCarry.Carried` treats no changes the same way, so I don't count it as a fault. But it means such a task is never checked on its base. The person may want to settle this in the manual's words on `ignores`. - follow-up: No style or mock scene for a skipped check line   `StepDetail.razor` draws the skipped line with `Css="skipped"`, but salon.css has no `.skipped` rule, so the line is drawn plain. It uses the same ↷ sign as a carried plan check. No scene in src/Salon.Mock/Scenes.cs has a skipped check, so `look` cannot show it. The text and the absence of `passed` are tested in `SkippedCheckTests`. - unverified: The skipped line was not seen in a browser   No mock scene holds a `checkSkipped` event, so I did not use `look`. The CLI line in Program.cs is untested; it reads `TaskResult.SkippedChecks`, which `CheckSkipTests` asserts. | 102602 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,621 tests passed

## Tool calls

- implement attempt 1: `search_files` 58, `read_file` 56, `list_files` 3, `build` 1, `test` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 9, `test` 1, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: A task that changed no paths skips every ignoring check   In `Driver.RunChecks` (src/Salon.Engine/Driver.cs:2731) `changed.All(...)` is true when nothing changed, so a check step on a task with no changes runs no check that has `ignores`. This follows the task's wording, and `PlanCarry.Carried` treats no changes the same way, so I don't count it as a fault. But it means such a task is never checked on its base. The person may want to settle this in the manual's words on `ignores`. - follow-up: No style or mock scene for a skipped check line   `StepDetail.razor` draws the skipped line with `Css="skipped"`, but salon.css has no `.skipped` rule, so the line is drawn plain. It uses the same ↷ sign as a carried plan check. No scene in src/Salon.Mock/Scenes.cs has a skipped check, so `look` cannot show it. The text and the absence of `passed` are tested in `SkippedCheckTests`. - unverified: The skipped line was not seen in a browser   No mock scene holds a `checkSkipped` event, so I did not use `look`. The CLI line in Program.cs is untested; it reads `TaskResult.SkippedChecks`, which `CheckSkipTests` asserts."

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanHolds.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Engine.Tests/CheckSkipTests.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.UI.Tests/SkippedCheckTests.cs`
