---
task: 20261205-1440-reviewed
address: SAL-TK-228
workflow: reviewed
steps: SAL-PL-19d
stopped: reviewed
started: 2026-12-05T03:40:08Z
ended: 2026-12-05T04:06:36Z
branch: sal/tk-228
base: 9ff0e40e464d449084c11cd0a0e497f1f695c7cb
tokens: 338219
by-model: claude-opus-5-5=49761, claude-sonnet-5-5=238697
budget: 0
---

# Task 20261205-1440-reviewed

## Task

> Why: the person asked for "an asynchronous display over a model, not waiting for things to happen". Today the usage page and the new-task dialog read files while they draw.
>
> Where the code is:
> - src/Salon.Host/UsageFeed.cs: Config loads the repository's configuration on the page's call (kept 5 s), and Allowed reads the allowed spending file. UsageFeed also serves src/Salon.Host/FrictionFeed.cs, whose Config the friction page and Components/TaskFriction.razor call.
> - src/Salon.Host/UnchangedPassFeed.cs: Passes() reads its store each time src/Salon.UI/Pages/UsagePage.razor draws.
> - ITaskCommands.Workflows (src/Salon.UI/ITaskCommands.cs): src/Salon.UI/Components/StartTask.razor asks it while drawing; it goes through src/Salon.Host/FreshCommands.cs to src/Salon.Cli/MachineCommands.cs, which reads the repository list, and TaskLauncher.Workflows, which lists a folder each time.
> - src/Salon.Host/HostApp.cs wires these. FolderTaskFeed shows the pattern already used: a background service holding a snapshot, raising Changed, with a request for a refresh that returns at once.
>
> Things to see to:
> - A change has to reach what is drawing: the interfaces in src/Salon.UI (Usage.cs, ITaskCommands.cs) and the components that draw these values need to hear of it. The mock (src/Salon.Mock/MockWorld.cs) and the fakes in the tests implement these interfaces.
> - "Raised as a change when different": an unchanged reading raises nothing.
> - Before the first background read, the page must not claim something untrue; for instance, null from Passes() means the tests cannot be read. A repository added to the list should get its values without a restart.
> - A value the page itself changes, as the allowed spending after ISpendingCommands.AllowAsync (SpendingCommands in src/Salon.Host), should be read again soon after, without the command or the page's call waiting for that read. What is allowed belongs to a period, which can roll over with no file changing.
> - The CLI's own use of TaskLauncher.Workflows to accept or refuse a start should still see the folder as it is: it is the page's call that must read no file and list no folder.
>
> Done when: tests show, for each of the three, that a changed file is not seen by a call alone and is seen after the background read, and that a change is raised when different; the whole test suite passes.
>
> The step's line, as the user approved it: **Usage is drawn from held values.** In `src/Salon.Host`, what `UsageFeed`, `UnchangedPassFeed` and `ITaskCommands.Workflows` give is read in the background, held, and raised as a change when different; a call from the page reads no file and lists no folder. Tests show that a changed file is not seen by a call alone and is seen after the background read.
>
> This is step SAL-PL-19d of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Plan step SAL-PL-19d is built and ticked. What `UsageFeed`, `UnchangedPassFeed` and `ITaskCommands.Workflows` give is now read in the background, held, and raised as a change only when different. The page's calls to these read no file and list no folder.  **What changed** - **Background reading:** a new `HeldFeed` base class reads every 2 s, and also when the list of repositories changes, so a newly added repository needs no restart. `UsageFeed`, `UnchangedPassFeed` and a new `WorkflowFeed` use it. `HostApp.Build` reads each once, so the first page has values. - **Before a first reading:** the usage page leaves a repository's period, spend and limit cells blank. The passes list is empty rather than "cannot be read", and no workflows are offered yet. - **Redrawing:** the usage page, friction page, `TaskFriction` and the new-task dialog now redraw on these changes. The new interface events have empty defaults, so the mock didn't need changing. - **Allowed spending:** `AllowAsync` asks for a re-read without waiting for it. The held amount is tied to its period and counts as 0 once the period ends, even before the next reading. - **CLI:** it still lists the workflows folder directly when it accepts or refuses a start. - No package or project references were added.  **Tests** - New tests show for all three that a call alone doesn't see a changed file, a background read does, and a change is raised. They call the read directly rather than waiting for the timer. - The workflows test and the allow-then-re-read test are in the process tier, because they need a real git repository. The step's check leaves that tier out. - I fixed a test outside this step: `ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are` failed because its expected list lacked the `plan-tree` and `long-text` scenes. It is also process tier, so the check wouldn't have caught it.  **Not verified** - I didn't run the whole suite, so "the whole test suite passes" is not confirmed. - The last targeted run passed: `HeldFeed*`, `ServeCommandTests`, `TestTierTests` and `HostSourceTests`. - An earlier run of the related UI, usage, friction, refresh, archive and architecture tests had two failures: the stale scene list and my first version of the workflows test. Both pass now. - A broader run that matched every `*HostTests` class was stopped at the 10-minute tool limit with no Host results. Those classes not named in the earlier runs, including the desk host tests, are unconfirmed against the `HostApp` wiring change. - I didn't look at the pages in a browser.  **Still read during a page call:** the friction page's repository and task friction lists (`FrictionFeed.OfRepository` and `OfTask`) still read task logs. This step didn't cover them; they would be worth a follow-up if the aim is that no page waits on a file. | 238697 | e85d7412 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: tests/Salon.Host.Tests/ServeTests.cs adds the scene names plan-tree and long-text to an expected message. This is outside step SAL-PL-19d but brings the test up to date with the scenes step SAL-PL-19f added, so it is reasonable. - Not blocking: tests/Salon.Host.Tests/HeldFeedTests.cs shows 'seen after the background read' by calling Refresh() directly rather than waiting for the 2 s timer. The timer runs that same method, and two other tests (the repository added to the list, and AllowAsync) go through the request path. - Not blocking: HeldFeedRepositoryTests.What_the_page_allows_is_read_again_without_waiting_for_the_timer deletes its temp data folder only when it passes, so a failure leaves the folder behind. - Not blocking: until a newly added repository is first read, the usage page's 'By model' weights (Usage.Entries) come from no configuration, much as when a configuration cannot be read. A read is asked for as soon as the list changes (HeldFeed.OnTasksChanged), so the gap is brief. | 99522 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,344 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `report` 1, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- Not blocking: tests/Salon.Host.Tests/ServeTests.cs adds the scene names plan-tree and long-text to an expected message. This is outside step SAL-PL-19d but brings the test up to date with the scenes step SAL-PL-19f added, so it is reasonable. - Not blocking: tests/Salon.Host.Tests/HeldFeedTests.cs shows 'seen after the background read' by calling Refresh() directly rather than waiting for the 2 s timer. The timer runs that same method, and two other tests (the repository added to the list, and AllowAsync) go through the request path. - Not blocking: HeldFeedRepositoryTests.What_the_page_allows_is_read_again_without_waiting_for_the_timer deletes its temp data folder only when it passes, so a failure leaves the folder behind. - Not blocking: until a newly added repository is first read, the usage page's 'By model' weights (Usage.Entries) come from no configuration, much as when a configuration cannot be read. A read is asked for as soon as the list changes (HeldFeed.OnTasksChanged), so the gap is brief."

## Files reported changed

- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Host/FrictionFeed.cs`
- `src/Salon.Host/FrictionHostTests.placeholder`
- `src/Salon.Host/HeldFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SpendingCommands.cs`
- `src/Salon.Host/UnchangedPassFeed.cs`
- `src/Salon.Host/UsageFeed.cs`
- `src/Salon.Host/WorkflowFeed.cs`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/Components/TaskFriction.razor`
- `src/Salon.UI/FeedComponent.cs`
- `src/Salon.UI/FrictionFeed.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `src/Salon.UI/Pages/FrictionPage.razor`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/Usage.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
