---
task: 20261205-0017-reviewed-2
address: SAL-TK-200
workflow: reviewed
steps: SAL-PL-15f
stopped: reviewed
started: 2026-12-04T13:17:49Z
ended: 2026-12-04T14:08:13Z
branch: sal/tk-200
base: 24bf25f4aae4e27bc433be93236d7eb30536525e
tokens: 882240
by-model: claude-opus-5-5=204376, claude-sonnet-5-5=473488
budget: 0
---

# Task 20261205-0017-reviewed-2

## Task

> Build step SAL-PL-15f of `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`: the page shows friction. Read the plan whole first. Already built: `src/Salon.Core/Friction.cs` (items and kinds, `said` among them), `src/Salon.Engine/FrictionReader.cs` (the one reader of every task on this machine, newest first, with the logs it skipped) and `src/Salon.Engine/FrictionText.cs` (an item as a line, and `FailedTests` of a check that passed unchanged, through the check's report reader). Use these; write no second versions.
>
> 1. A task's details (`src/Salon.UI/Components/TaskDetail.razor`) have a disclosure "Friction" with the task's items. It is absent where there are none.
>
> 2. A page "Friction" at `/friction`, linked in the sidebar (`src/Salon.UI/Layout/Sidebar.razor`) as Usage is (`src/Salon.UI/Pages/UsagePage.razor` shows how such a page is made and gets its data). It lists the items of the shown repository's tasks, newest first, each leading to its task, and says how often each check and test is under `passed unchanged`. Some items have no step (a budget stop, the waits summed).
>
> 3. Neither carries a sentence of explanation. Free text from a log, what an agent said or a review found among it, reads as a quotation, apart from what salon counted, and is shown as text, never as markup. Long text and long lists must stay readable.
>
> Items are worked out from the logs on reading, with no store; see that a page which refreshes while tasks run does not read every log over again without need. A log that cannot be read must not break the page, nor read as a task with no friction.
>
> 4. `src/Salon.Mock` has scenes with items and with none. Tests are in `tests/Salon.UI.Tests`: the disclosure present and absent, the page with items and with none, the order, the links and the counts of `passed unchanged`.
>
> 5. Look at both pages (a task's details and `/friction`) with `look`, light and dark, with items and with none, and mend what reads badly.
>
> Do not build the Desk's part (step e). Build and tests pass. Tick or split the step with `plan_step` according to what you built.
>
> The step's line, as the user approved it: **The page shows friction.** A task's details have a disclosure "Friction" with its items, absent where there are none, and a page "Friction" at `/friction`, linked in the sidebar as Usage is, lists the items of the shown repository's tasks newest first, each leading to its task, with how often each check and test is under `passed unchanged`; neither carries a sentence of explanation; `Salon.Mock` has scenes with items and with none; tests are in `Salon.UI.Tests`, and the step looks at both pages, light and dark.
>
> This is step SAL-PL-15f of the plan in docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step f is built and ticked: a task's details now have a "Friction" disclosure, and there is a new `/friction` page linked in the sidebar under Usage. The build passed. The tests I selected passed on the last run (393 across five projects, `Salon.Host.Tests` included). I didn't run the whole suite; the `check` step does that. The Desk's part (step e) is not built.  **What you see** - **Task details:** the disclosure shows the item count and the task's items, newest first, in a box that scrolls. It is absent when there are none. If the log can't be read, it says "cannot be read" and gives the reason. - **`/friction`:** it lists the shown repository's items newest first, each linking to its task and step. It counts how often each check and test is under "passed unchanged". Tasks whose logs couldn't be read are listed separately. With more than one repository, there are tabs to switch between them. - **Free text:** text from logs, agents and reviews appears as a quotation, as plain text. Long quotes scroll, and long lists have an "N more" button or line.  **How it works** - A new `FrictionMemory` in the engine sits on top of `FrictionReader`. It keeps a task's items until its log or workflow file changes; unreadable tasks are retried each time. The page still lists the task folders and checks their file stamps on each refresh. - I moved the failed-test naming into `Salon.Core` (`Friction.FailedTests`) so the mock can use it. `FrictionText.FailedTests` now calls it, so there is still only one version. - `Salon.Mock` has a new `friction` scene with several kinds of item, awkward free text, a task with none and one unreadable log. I added tests for the page, the disclosure and the cache, and updated the sidebar and scene-list tests. - I added no package or project references.  **What I looked at** - `/friction` with items in light, and in dark at a narrow width. - `/friction` with no items in dark. - A task's open disclosure in light and dark. I added the scrolling box after the dark picture. - A task with no friction in light.  **Not checked** - I didn't look at an empty page in light or an empty task in dark. - I didn't look at the disclosure in the narrow task column on the plane. - I didn't try it against real logs on this machine, only the mock and test fixtures. So I haven't measured how long the first load takes with many tasks. - The page's tabs for several repositories have no test and I didn't look at them. | 322057 | 50cfb2dd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Nothing blocks the merge. A task's details have a 'Friction' disclosure (src/Salon.UI/Components/TaskFriction.razor) that is absent where a task has no friction. Where a task's log cannot be read, the disclosure says 'cannot be read' rather than showing nothing. The page /friction (src/Salon.UI/Pages/FrictionPage.razor) is linked in the sidebar as Usage is. It lists items newest first, each linking to its task (with ?step=, which TaskPage reads). It counts checks and tests under 'passed unchanged' and lists the tasks whose logs could not be read. Neither view carries a sentence of explanation. - The change reuses what was already built. FailedTests moved from FrictionText (Engine) into Friction (Core), so the UI can use it, and FrictionText forwards to it with the same behaviour. FrictionMemory reads through FrictionReader.Gathered/Of and keeps each task's items until its events.jsonl or workflow.json changes size or modification time. The stamp is taken before the read, so a write made during the read is picked up next time. A log that fails to read is never kept and is read again each time. One Engine test covers this. FrictionMemory never drops tasks that have been deleted, which is minor. - Free text is shown as Razor text inside blockquotes and is never rendered as markup. A test checks this with <script> in the text, and I saw it in the pictures. Long text wraps or scrolls: the quote is limited to 9rem and the task's list to 24rem, both with overflow:auto. Long lists show 50 items with a 'N more' button, and tests and unread tasks are capped at 20. 'Said' items sit among the counted items, marked 'said' / 'its agent reported', with the agent's words as a quotation. That meets 'apart from what salon counted' less strictly than the plan summary's separate section, but it reads clearly. - Each render works out FailedTests again from the check output for every item. That is parsing text in memory, not reading a log again, so it is acceptable. - Mock: the new scene 'friction' has tasks with items, one task with none, and one task whose log cannot be read. MockTests and SidebarTests were updated. FrictionPageTests covers the disclosure present and absent, the unread task, the page with items and with none, the order, the links, the counts of passed unchanged and the sidebar link. - Step f is ticked whole. That matches what was built, and nothing from step e (the Desk) was built. - I built the project, then looked at /friction in dark mode, and at a task's details in light mode with the disclosure open and its list scrolled. Both read well. I did not run the tests again myself; the check step reports all 7,047 passing. | 135680 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step f, "The page shows friction", is built, and the merge with `sal/pl-15` now compiles.  ## The merge - **Plan document:** I found no conflict markers left in it when this attempt began. It keeps both sides, with step e ticked by SAL-TK-199 and step f by SAL-TK-200. - **What broke:** the build failed in `tests/Salon.UI.Tests/FrictionPageTests.cs`. The branch added a record `Salon.Core.TaskFriction`, and the page already had a component of the same name. I added a `using` alias in that test file. The two names still exist; renaming one would make the code clearer.  ## What the step built - **Task details:** a "Friction" disclosure with the task's items, absent where there are none. - **`/friction`:** linked in the sidebar. It lists the shown repository's items newest first, each leading to its task, with how often each check and test passed unchanged. - **Unreadable logs:** both places say a log cannot be read, so it doesn't look like a task with no friction. - **Free text from logs:** shown as quoted plain text. - **Re-reading:** `FrictionMemory` holds a task's items in memory until its log or workflow changes. - **Mock and tests:** the `friction` scene has tasks with items, one with none and one unreadable log. Tests are in `Salon.UI.Tests`.  ## Verification - **Build:** passes. - **Selected tests:** 3,440 passed and none failed, including all of `Salon.UI.Tests` and the friction tests. I did not run the whole first tier or the process tier. - **Looks, light and dark:**   - `/friction` with items (`friction` scene) and with none (`quiet-task` scene).   - Task details with the disclosure open, and for a task with none, where it is absent.   - Nothing needed mending. - **Not checked:** I did not try the pages under `salon serve` on real logs.  `plan_step` refused my tick because step f is already ticked. I added no package or project reference, and did not build step e's part. | 78525 | ed9db76a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - `src/Salon.Host/FrictionFeed.cs:29` creates a new `TaskArchive(found.Path)` on every call. That constructor calls `SourceRepositories.OpenOrThrow`, which runs `git rev-parse` through `GitSourceControl.Open`. `FrictionPage` is a `FeedComponent`, so it renders again on every feed change, and `TaskFriction` renders again with every `TaskDetail`. So while tasks run, every render of `/friction` or of a task's details starts a git process, synchronously on the page's render. `FrictionMemory` avoids reading logs again, but the brief asked that a page refreshing while tasks run do no needless work. Other code holds its archive instead: `FolderTaskFeed` keeps one per repository (`Archive(repository)`, `_tasks ??= new TaskArchive(root)`), and `OwnerNews` and `RetryWaits` cache theirs. The fix is to keep one `TaskArchive` per repository path in `FrictionFeed`, or to reuse the archive the task feed already holds. - `src/Salon.Host/FrictionFeed.cs:32` catches only `SalonSetupException`, `IOException` and `UnauthorizedAccessException`. `OpenOrThrow` throws `GitException`, which derives from `Exception` directly (`src/Salon.Engine/Git.cs:6`). Starting git can also throw a `Win32Exception`, for example when git is not on the path. Either one escapes into the render of `/friction` and of every task's details, and breaks the page. That should give 'Cannot be read' instead. This failure is a direct result of opening the repository on each call, as in the first finding. No test in the Host tests covers `FrictionFeed`. - Otherwise the step matches its line. A task's details have a 'Friction' disclosure, absent where there are none and saying 'cannot be read' for a log that cannot be read. `/friction` is linked in the sidebar after Usage and lists items newest first, each leading to its task, with `?step=`, which `TaskPage` accepts. It counts each check and test under passed unchanged. Free text is shown as escaped text in blockquotes, kept apart from salon's counted words, and long text scrolls inside a capped height. The mock scene `friction` has tasks with items and without, and the tests in `FrictionPageTests` cover what was asked. Moving `FailedTests` into `Salon.Core` with `FrictionText` delegating to it is not a second version; `ReportText` is in Core and does no I/O. The plan-document conflict keeps e ticked by SAL-TK-199 and ticks f by SAL-TK-200. Ticking f whole would be right once the findings above are mended. - I looked at `/friction` dark and a task's opened Friction disclosure dark (scene `friction`), and a task with no friction in light. Each reads well. Build passed; I did not run the tests myself, and the check step reports 7,063 passing. | 147618 |  |
| implement | 3 | claude-sonnet-5-5 | passed: I mended both review findings in `src/Salon.Host/FrictionFeed.cs`.  - **No git on each render:** the feed now keeps one `TaskArchive` for each repository path. Pages redrawn while tasks run no longer start git, and `FrictionMemory` still re-reads only the logs that changed. - **A failure no longer breaks the page:** any failure to open or read a repository, including `GitException` and `Win32Exception`, now shows as "cannot be read". It is logged once for each new message, and the repository is opened afresh at the next read. A repository that keeps failing is therefore retried on each render.  I added `tests/Salon.Host.Tests/FrictionHostTests.cs`, which covers opening only once, both kinds of failure and recovery afterwards. It is in the `process` tier, so salon's `check` step won't run it. To let the tests reach the internal class, I added `InternalsVisibleTo Salon.Host.Tests` to `Salon.Host.csproj`. I added no package or project reference.  The build passes, and so did the tests I selected: `FrictionHostTests`, the other friction tests, `TestTierTests`, `HostSourceTests` and `UsageHostTests`. I did not run the whole suite. I did not look at the pages again, because this attempt changed nothing they draw; the last review looked at `/friction` and a task's details and found they read well.  The plan-document conflict has no markers left. Step f was already ticked, so `plan_step` refused a second tick. `plan_note` was also refused, because the plan is already approved. For the plan's owner, the note would have said that later changes to `FrictionFeed` should keep both the cached archive and the catch-all, since it is read while pages render. | 72906 | 39fd1c58 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - Minor, does not fail the change: FrictionMemory (src/Salon.Engine/FrictionMemory.cs) never drops entries for tasks that no longer exist, so the memory only grows over a server's lifetime. - Checked and correct: the conflict merge in the plan document keeps both sides. Step e stays ticked by SAL-TK-199 and step f is ticked by SAL-TK-200; the whole step was built, so the tick is right. - Checked and correct: FailedTests moved from FrictionText into Salon.Core's Friction, and FrictionText now calls it, so there is still one version. It reads no file, and the way it puts a name on one line is unchanged. - Checked with look, light and dark, in the friction scene: the task's Friction disclosure and the /friction page read well. Long quotes wrap and are capped in height with a scroll bar. HTML and Markdown in quotes show as literal text. Logs that cannot be read are listed apart, not shown as tasks with no friction. The pages with no friction were not looked at by the reviewer; the author looked at them in the quiet-task scene. | 125454 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,047 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,063 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,063 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `look` 7, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 2
- implement attempt 2: `build` 2, `test` 1, `look` 8, 1 refused
- review attempt 2: `build` 1, `look` 2, 1 refused
- implement attempt 3: `build` 1, `test` 1, 2 refused
- review attempt 3: `build` 1, `look` 4, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Friction.cs`
- `src/Salon.Engine/FrictionMemory.cs`
- `src/Salon.Engine/FrictionReader.cs`
- `src/Salon.Engine/FrictionText.cs`
- `src/Salon.Host/FrictionFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/Salon.Host.csproj`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/FrictionItems.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskFriction.razor`
- `src/Salon.UI/FrictionFeed.cs`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/Pages/FrictionPage.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/FrictionListTests.cs`
- `tests/Salon.Host.Tests/FrictionHostTests.cs`
- `tests/Salon.UI.Tests/FrictionPageTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/SidebarTests.cs`
