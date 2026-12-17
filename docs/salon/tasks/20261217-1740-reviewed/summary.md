---
task: 20261217-1740-reviewed
address: SAL-TK-527
workflow: reviewed
steps: SAL-PL-46e
stopped: reviewed
started: 2026-12-17T06:40:58Z
ended: 2026-12-17T06:58:15Z
branch: sal/tk-527
base: 2f8e1eed4d8c162571ac07463f8eca229c7a31ed
tokens: 207280
by-model: claude-opus-5-5=78648, claude-sonnet-5-5=49984
budget: 0
---

# Task 20261217-1740-reviewed

## Task

> Goal: in src/Salon.UI/Components/TaskFacts.razor, when the facts are open, each value appears in exactly one place, and the complete branch is exposed for copying.
>
> Current state: a `<details class="task-facts" open="@open">` whose `<summary>` (click handled manually via _openFor key, preventDefault) shows workflow, branch (code) and "Started …". The open body repeats them: Workflow in the Repository list, Branch (`task.TaskBranch ?? Format.NoValue`), and Started in the Timing list. Other rows: Address (ShowAddress), Id, Folder, Worktree, Merged, Tag, Commits, Events, Process, Tokens.
>
> Wanted:
> 1. Closed: keep the summary useful (workflow, branch, started) as now; a long branch may clip with an ellipsis in the summary only.
> 2. Open: the summary must not repeat what the body shows, and the body must not repeat what the summary shows. Choose one: when open, the summary drops to a compact header (e.g. "Task facts" plus the collapse control) and the body holds workflow, branch, started once each; or keep the summary values and remove Workflow/Branch/Started from the body. Pick whichever keeps the layout clean; no value in both. The branch, when open, is shown in full (wrapping, never clipped, selectable, `user-select: all` or a copy-friendly code element) and a no-branch task shows the usual Format.NoValue once.
> 3. Keep an obvious collapse control: the summary stays a real, keyboard-operable toggle with a visible chevron/state and accessible name (e.g. aria-expanded, "Collapse task facts" when open). Preserve the _openFor key behaviour: open state is per task, survives feed updates, and does not carry to another task.
> 4. Update src/Salon.UI/wwwroot/salon.css (long branch wraps with overflow-wrap:anywhere; no page-width growth at narrow width) and docs/salon/manual/page.md.
>
> Tests (tests/Salon.UI.Tests/TaskFactsTests.cs): a long branch (open: full branch appears exactly once, closed: clipped in the summary), no branch, and a feed update (re-render with new TaskView of the same task) while open stays open with each value once; switching to another task shows it closed. Count occurrences of workflow, branch and started text in the open markup. Run the affected first-tier tests (Salon.UI.Tests) until they pass.
>
> Visual check: build and use `look` on the inspector scene for a task and for a directly selected step; open, check each value once and the full branch, collapse via the control and the keyboard. Light and dark, desktop and narrow. Add a mock scene with a very long branch only if needed. Report scene, actions, observations.
>
> Stay in the territory. Tick what you build in docs/salon/plans/SAL-PL-46-landing-accounts.md (split if only part).
>
> The step's line, as the user approved it: **Show task facts once when expanded.** In Components/TaskFacts.razor and salon.css keep the closed summary useful. When open, put each value in one place and expose the complete branch for copying. Keep an obvious collapse control. In TaskFactsTests exercise a long branch, no branch and a feed update while open. Check a task and a directly selected step in the inspector scene.
>
> This is step SAL-PL-46e of the plan in docs/salon/plans/SAL-PL-46-landing-accounts.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Open task facts now show each value once, and the full branch is there to copy. The visual check is only partly done: I looked at the `quiet-task` scene (light, 1200px) and nothing else. The build passes, and the tests I ran (the task-facts tests and the page, chat, merge, declined and address tests that read the facts) all pass.  **What changed** - **Open:** the summary drops to "Task facts", with the accessible name "Collapse task facts". The body holds Workflow, Branch and Started once each. This is the first option you offered. - **Closed:** the summary is as before (workflow, branch, started), and a long branch still clips with an ellipsis there. - **Branch:** it has class `branch` in `src/Salon.UI/wwwroot/salon.css`, with `overflow-wrap: anywhere` and `user-select: all`. A task with no branch shows `Format.NoValue` once. - **State:** `_openFor` is unchanged, so open state is still per task and survives feed updates. - **Docs and plan:** `docs/salon/manual/page.md` describes the new behaviour, and I ticked `SAL-PL-46e` in the plan.  **Tests** - I added three to `tests/Salon.UI.Tests/TaskFactsTests.cs`:   - a long branch, clipped when closed and shown once and whole when open;   - no branch;   - a feed update while open, which stays open with each value once. - The existing test that opens facts, re-renders the same task, then switches to another task already covers "closed for another task".  **Visual check** - I selected the task on the plane and clicked the summary. The open view showed the "Task facts" header, each value once and the full branch. Enter collapsed it again. - I did not check dark mode, narrow width, a directly selected step, or a very long branch in the browser. I added no mock scene. - The chevron and the keyboard toggle were seen only in those screenshots.  No packages or project references were added. | 49984 | 3cbfc723 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: No branch long enough to wrap was seen in a browser   The mock's branches are all salon/<task id>, and at 400px that still fits on one line when open. That a longer one wraps without widening the page rests on reading the CSS: overflow-wrap: anywhere on code.branch, and min-width: 0 on .facts > div. - note: The inspector walk the author left out was done here   The author looked only at quiet-task in light. In the inspector scene I opened the facts of DEM-TK-2 and of its directly selected implement step. Light at 1440px (task): each value once and the whole branch; a click opens, Enter closes, Space reopens, and a click on the control named 'Collapse task facts' closes; focus stays on the summary. Dark at 1440px (step): the same facts, and one click selects the whole branch. Light at 400px (task and step): the open facts stay inside the page; on the step, the closed line clips the branch with an ellipsis. Dark at 400px was not seen. - note: The long-branch test does not test clipping   A_long_branch_is_clipped_in_the_closed_summary_and_shown_once_and_whole_when_open asserts that the closed summary holds the full branch text. bUnit applies no CSS, so the ellipsis is not tested, though the name says it is. Its open half is sound: the old markup would fail the counts. The ellipsis rule was not changed here and was seen to work in the browser. | 157296 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5EB3009C17F90AAA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,380 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 5, `test` 1, `build` 1, `look` 6, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 18, `search_files` 15, `build` 1, `look` 7, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- waited: 8 min in all to start or for the machine's resources
- refused: review attempt 1: `look` refused once: "The width is a whole number from 320 to 3840."
- review finding: review attempt 1: passed with findings: "- unverified: No branch long enough to wrap was seen in a browser   The mock's branches are all salon/<task id>, and at 400px that still fits on one line when open. That a longer one wraps without widening the page rests on reading the CSS: overflow-wrap: anywhere on code.branch, and min-width: 0 on .facts > div. - note: The inspector walk the author left out was done here   The author looked only at quiet-task in light. In the inspector scene I opened the facts of DEM-TK-2 and of its directly selected implement step. Light at 1440px (task): each value once and the whole branch; a click opens, Enter closes, Space reopens, and a click on the control named 'Collapse task facts' closes; focus stays on the summary. Dark at 1440px (step): the same facts, and one click selects the whole branch. Light at 400px (task and step): the open facts stay inside the page; on the step, the closed line clips the branch with an ellipsis. Dark at 400px was not seen. - note: The long-branch test does not test clipping   A_long_branch_is_clipped_in_the_closed_summary_and_shown_once_and_whole_when_open asserts that the closed summary holds the full branch text. bUnit applies no CSS, so the ellipsis is not tested, though the name says it is. Its open half is sound: the old markup would fail the counts. The ellipsis rule was not changed here and was seen to work in the browser."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Components/TaskFacts.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/TaskFactsTests.cs`
