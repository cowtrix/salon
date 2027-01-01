---
task: 20270101-1508-assembled
address: SAL-TK-1273
workflow: assembled
stopped: gate
started: 2027-01-01T04:09:00Z
ended: 2027-01-01T05:45:56Z
branch: sal/tk-1273
base: cc0bbc5d9d6dc1bbb67c0f7b92f44d8b7ef860b4
tokens: 1323152
by-model: claude-opus-5-6=401029, claude-sonnet-5-6=521094
budget: 0
---

# Task 20270101-1508-assembled

## Task

> The person's feedback 34, in their words: "In the resource queue, branch checks are not shown as links to the plan." They saw it on a phone-sized page, 414 by 785 pixels.
>
> The resource queue is the machine panel, opened from the header. In it, a task's entry links to the task's page. An entry for a check of a plan's branch reads "Branch check" and shows the plan's address as plain text.
>
> **Wanted**
> - Where salon knows the plan, a branch check's plan address is a link that opens the plan, as a plan's address does elsewhere on the page. This holds both for an entry that holds the machine and for one that waits in the queue.
> - Where the plan is not known, or more than one repository has a plan of that address, it stays plain text.
> - Pressing the link closes the panel, so that it does not cover the plan that opened. Let a task's link in the panel close it too. By reading the code, nothing closes the panel on such a press today; check that.
> - The link works by keyboard, and its entry fits at 414 pixels wide in light and dark.
>
> **What the Desk read in the code (nothing was run)**
> - `src/Salon.Host/MachineFeed.cs`, `Build()`: the entry's repository is found by matching `e.Task` with the ids of tasks. For a branch check, `e.Task` is the plan's address, so nothing matches and `Repository` stays null. `ITaskFeed.Plans` (`src/Salon.UI/ITaskFeed.cs`) lists the approved plans as `RepositoryPlan`, each with its repository. Fill `Repository` from it where exactly one plan matches.
> - `src/Salon.UI/Components/MachineBlock.razor`, `TaskLink`: wherever `Repository` is known it links to a task's page through `Format.Address(repository, entry.TaskId)`. Once a branch check has a repository, that would be a wrong link, so a branch check must take another way.
> - `src/Salon.UI/Components/WorkLink.razor` is the existing link to a plan. It calls a cascaded `LinkPressed` when pressed; `src/Salon.UI/Components/LongText.razor` shows a dialog that closes that way. The panel is drawn in the header by `MainLayout.razor`, outside the cascades of `CommandBar`.
> - The doc comments of `MachineEntry` in `src/Salon.UI/IMachineFeed.cs` say when `Repository` is filled in. Keep them true.
> - The mock's branch check is in `src/Salon.Mock/MockWorld.cs` (`DEM-PL-2`, with `BranchCheck: true`) and has no repository. The scene `queue` in `src/Salon.Mock/Scenes.cs` shows it, and its method `Queue` adds no plan. Give the scene the plan, so that the link can be seen and pressed there.
>
> **Manual**
> `docs/salon/manual/page.md`, in the passage on the machine panel, says that a branch check shows the plan's address, "not a link", and what closes the panel. Make both true.
>
> **Tests**
> - Host (`tests/Salon.Host.Tests/MachineFeedTests.cs`): a branch check of a known plan names its repository; one of an unknown plan, or of an address two repositories have, names none. The helper `TasksOf` gives only tasks today.
> - Page (`tests/Salon.UI.Tests/MachineBlockTests.cs`): a known plan's entry opens the plan and closes the panel; an unknown one has no link; a task's entry still leads to the task. `WorkLink` needs `WorldSession`, `ITaskFeed` and `IWorldFeed` in the services, which these tests do not all register. `tests/Salon.UI.Tests/PlanCardLinkTests.cs` shows how a plan's link is pressed in a test.
>
> **Done when** the above holds, the tests pass, and you have looked at the scene `queue` at 414 pixels wide and at a desktop width, in light and dark, with the panel open, and pressed the link.
>
> Other open tasks change `page.md`, `salon.css`, `MockWorld.cs` and `Scenes.cs` in other passages. Keep your changes there small and in place. Change `salon.css` only if the link needs it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Everything asked for is done, and I'm writing up the result.  In the machine panel, a branch check's plan address is now a link that opens the plan. This works both for an entry that holds the machine and for one that waits.  **What changed** - **Finding the repository:** `MachineFeed` takes it from the one plan that has that address. If salon knows no such plan, or two repositories do, the address stays plain text. - **The link:** `MachineBlock` uses the existing `WorkLink` for it. A task's entry still links to the task's page. - **Closing the panel:** by reading the code, you were right: nothing closed it on a link press. Now both kinds of link close it. - **Mock:** the `queue` scene now has the plan. Its branch check reads `DEM-PL-1` instead of `DEM-PL-2`, because it is the scene's only plan. - **Also updated:** the doc comment on `MachineEntry`, the passage in `page.md`, and the host and page tests. I did not change `salon.css`.  **What I checked** - The build passes. The selected tests pass (281 UI, 33 host), with the project's tier filter on. - I looked at `queue` with the panel open at 414×785 and 1440 wide, in light and dark. - At 414 the entry fits. The link has a finger-sized target, so that entry is a little taller than the others. - By keyboard, Tab reaches the link and Enter opens the plan, with focus moving to **Back**. Pressing the link at 1440 opened the plan and moved focus to its heading. - Pressing a task's link closed the panel and opened the task's page.  Nothing is left undone. The process-tier tests were not run, since the change starts no git, salon or server. | 161930 | bf077856 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A task's own branch check loses its link to the task   Not every branch check is queued under its plan's address. When a plan's task has merged, `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs:3572) calls `RunCheckAsync` with `of: null`, and Driver.cs:4124 then asks the queue with the task's id and the step name `CheckRuns.BranchCheckStep`. Only the checks in src/Salon.Engine/PlanBranches.cs:809-810 ask with `plan.ToString()`. SAL-CN-6 also names 'a task's merge' as one of the three cases.      For such an entry `e.Task` is an id like `20270101-1508-assembled`. `MachineFeed.Build()` finds no plan, falls back to `task?.Repository`, and fills `Address` and `Name` from the task, with `BranchCheck` true. `MachineBlock.TaskLink` then takes the `BranchCheck` branch and draws `WorkLink` with `Address="@entry.TaskId"`. `WorkIndex.Leads` looks that id up among node addresses, finds nothing, and `WorkLink` draws plain `<code>` text.      Before the change this entry was a link reading `SAL-TK-n` that opened the task's page. Now it is the raw task id with no link. That breaks 'a task's entry still leads to the task', and the person, who reported missing links on branch checks, would meet it after the merge of a plan's task. I found this by reading; the mock has no such entry.      Mend: choose the plan link only where the entry was matched to a plan, and keep the task's link with `entry.Reference` where it was matched to a task. Leading such an entry to the plan instead would also meet the person's words, but the queue entry does not carry the plan, so that needs more than this change.      Add a host test row (step `branch check`, `Task` a known task's id) and a page test (`BranchCheck: true` with a task's id, `Repository` and `Address`) that expects the task's link. - to fix: Doc comments and manual say every branch check is a plan's   These follow from the same case and are untrue for a branch check queued by a task after its merge, where the host fills `TaskId` with the task's id and `Address` and `Name` from the task:   - src/Salon.UI/IMachineFeed.cs, `MachineEntry`: 'TaskId is then the plan's address', and the added 'Address and Name are null'. The first part was there before; the task asked to keep these comments true.   - src/Salon.Host/MachineFeed.cs: the added comment 'A branch check is asked for under its plan's address.'   - src/Salon.UI/Components/MachineBlock.razor: the summary of `TaskLink`, 'a branch check's opens its plan'.   - docs/salon/manual/page.md, the machine panel's passage: 'its plan's address opens the plan'.      Say what an entry of a task's merge shows, in line with the mend of the first finding. | 155436 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: In the machine panel, a branch check of a plan now shows the plan's address as a link that opens the plan, whether the check holds the machine or waits. The review's finding is fixed too.  **What changed** - **Finding the repository:** `MachineFeed` takes it from the one plan with that address. If salon knows no such plan, or two repositories do, the address stays plain text. - **The plan link:** `MachineBlock` uses the existing `WorkLink`, only where the entry is queued under a plan's address. - **The review's finding:** the check after a task's merge also reads "Branch check", but is queued under the task's id. My first attempt lost its link. It now shows the task's address and links to the task's page again, with a host test and a page test for it. - **Closing the panel:** by reading the code, you were right that nothing closed it on a link press. Both plan and task links close it now. - **Mock:** the `queue` scene now has the plan. Its branch check reads `DEM-PL-1` instead of `DEM-PL-2`, because it is the scene's only plan. - **Comments and manual:** the `MachineEntry` doc comment and the passage in `page.md` now describe both kinds of branch check. I did not change `salon.css`.  **What I checked** - The build passes. The selected tests pass (282 UI, 34 host, 14 core), with the project's tier filter on. - I looked at `queue` with the panel open at 414×785 and 1440 wide, in light and dark. - At 414 the entry fits. The link has a finger-sized target, so its entry is a little taller than the others. - By keyboard, Tab reaches the link and Enter opens the plan, with focus moving to **Back**. - Pressing a task's link closed the panel and opened the task's page.  **Left over** - The check after a task's merge links to the task, not to the plan. Linking it to the plan would need the queue entry to carry the plan's address. I've listed this as a follow-up. - The `queue` scene has no check after a task's merge, so I checked that case by tests and reading only, not in the browser. - The process-tier tests were not run, since the change starts no git, salon or server. | 29343 | c958eda5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A merged task's branch check opens the task, not the plan   The check that `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs) runs after a plan's task has merged reads "Branch check" in the panel but is queued under the task's id, so its entry links to the task's page. That is what the last review asked for, and the manual and the comments now say so. To open the plan from it as well, the queue entry would have to carry the plan's address, which is a change of the queue's file and outside this task. | 134976 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: In the machine panel, task and plan links now look the same: both are the address badge used for links to work elsewhere on the page. A branch check's plan address opens the plan, whether the check holds the machine or waits.  **Changed for your note on link styling** - A task's link in the panel was bold plain text. It is now the same badge as a plan's link, and still opens the task's page. - You said "any entity link", so I also changed the task links on the Friction page, which were plain blue text. The "Open" links in lists are actions rather than addresses, so I left them.  **The rest of the work** - **Finding the plan:** the host takes the repository from the one plan with that address. If salon knows no such plan, or two repositories do, the address stays plain text. - **Check after a task's merge:** it also reads "Branch check", but it is queued under the task. It shows the task's address and links to the task. - **Closing the panel:** by reading the code, you were right that nothing closed it on a link press. Both plan and task links close it now. - **Mock:** the `queue` scene now has the plan. Its branch check reads `DEM-PL-1`, not `DEM-PL-2`, because it is the scene's only plan. - **Manual and comments:** `page.md` and the code comments describe the above. `salon.css` is unchanged.  **What I checked** - The build passes. The selected tests pass (269 UI, 11 host, 14 core), with the project's tier filter on. - I looked at `queue` with the panel open at 414×785 and 1440 wide, in light and dark. The entries fit at 414, and linked entries are now all the same height there. - By keyboard, Tab reaches the plan link and Enter opens the plan, with focus moving to **Back**. - Pressing a task's link closed the panel and opened the task's page. - I looked at the Friction page at 414 wide in light and at 1440 in dark.  **Left over** - The check after a task's merge links to the task, not the plan. Linking it to the plan would need the queue entry to carry the plan's address. - The `queue` scene has no check after a task's merge, so that case is checked by tests and reading only. - I added no test for the styling itself, since it is only visible on the page; the pictures are the check. - I did not run the process-tier tests, as the change starts no git, salon or server. | 131310 | 600556f0 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | failed: - to fix: Fork links are still plain blue text, not the address badge   The note of 2027-01-01 asks for 'a consistent styling for any entity link, regardless of type'. The panel and the Friction page now follow it, but a fork's link does not. `src/Salon.UI/Components/ForkWaits.razor` line 7 draws the bare address as `<button class="as-link">@fork.Fork</button>`, with no `<code class="address">`.      It shows in the scene `held-by-fork`, in the Desk's conversation: the proposal 'Show the export's progress' reads 'Waiting on DEM-TK-6, DEM-FK-1', with the task's address as a badge and the fork's as plain blue text, in one line. That is the fault the note describes, between two other types. The same component draws 'Held by' on a task, a landing, a plan's step and a step's part, so one change mends all of them. The search for links seems to have covered `<a>` elements only; this one is a button.      Mend: draw the fork's address in the same badge, either with `WorkLink` and its `Agent` and `Item`, or with `as-link work-link` around `<code class="address">`. Keep the spoken name 'Open fork DEM-FK-1'. Look at `held-by-fork` at 414 and at a desktop width, since `.work-link:not(.in-text)` gets a taller press target on a phone and these links stand inside a sentence. - to fix: A Specialist's 'Waits on' links show addresses as plain text   Found by reading; the mock's waits carry only names, so no scene shows it. `src/Salon.Host/DeskFeed.cs`, `Linked` (line 259), makes the label of a waited task its address, followed by its name where it has one. `src/Salon.UI/World/SpecialistPanel.razor` line 105 draws that label as one plain `as-link` button. So a task's address is a plain blue link there, while the Desk's lists (`WorldColumn.razor`, `TaskRow`) draw the address as a badge and the name as a link beside it. The note of 2027-01-01 covers this link too.      Mend: let the address reach the panel apart from the name, and draw it as `TaskRow` does. The 'Tasks' list in the same panel shows names with no address, so it needs no change. - follow-up: A merged task's branch check opens the task, not the plan   The check that `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs) runs after a plan's task has merged reads 'Branch check' in the panel but is queued under the task's id, so its entry links to the task's page. The manual and the comments say so. To open the plan from it, the queue entry would have to carry the plan's address, which changes the queue's file and is outside this task. | 242950 |  |
| implement | 4 | claude-sonnet-5-6 (high) | passed: Where salon knows the plan, a branch check's plan address in the resource queue is now a link that opens it. I also fixed both review findings: fork links and a Specialist's "Waits on" links now show addresses as badges. The build passes and the selected tests pass: 943 UI, 38 host, 14 core and 1 engine. The project's filter left out the slow, process, live and flaky tiers.  **The task** - The plan link works both for an entry that holds the machine and for one waiting in the queue. It stays plain text if the plan is unknown, or if more than one repository has that address. - Pressing a task or plan link closes the panel, and the plan link works by keyboard. Entries fit at 414 pixels wide. - The manual's machine panel passage is updated, and there are host and page tests.  **Consistent link styling (your note of 2027-01-01)** Links that show an address now draw it as the same badge: - in the resource queue and on the Friction page; - for forks ("Held by" and "Waiting on"); - in a Specialist's "Waits on" list, with the task's name as a link beside it; - in breadcrumbs, a link's From and To, and the landing link in the chat bar.  The review didn't ask for the last line; I changed those so the same fault doesn't turn up elsewhere.  **What I looked at** - **This attempt:** the queue at 414 light and desktop dark, fork links at 414 and desktop, "Waits on" at desktop, and a plan breadcrumb at 414. - **Previous attempt:** the queue in the other light/dark and width combinations, including keyboard use. The panel hasn't changed since.  **Not verified** - I didn't see the chat bar's landing link, a link's From and To, or a plan breadcrumb in the chat bar on a page. - The "Waits on" picture uses made-up data, and no host test covers how the real host now supplies the address and name. - The check that runs after a task merges isn't in the `queue` scene, so only tests cover it.  **Left undone** - That after-merge check also reads "Branch check", but its link opens the task, not the plan. Opening the plan would mean changing the queue's file, which is outside this task. - In the list view, a plan's row still shows its address as plain text, while a task's row shows a badge. These are selectable rows rather than links, so I left them. | 198511 | d7e1f36b |
| check | 4 | driver | passed: checks passed | 0 |  |
| review | 4 | claude-opus-5-6 (high) | passed: - follow-up: A merged task's branch check opens the task, not the plan   The check that `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs) runs after a plan's task has merged reads 'Branch check' in the panel but is queued under the task's id, so its entry links to the task's page. The manual and the comments say so. To open the plan from it, the queue entry would have to carry the plan's address, which changes the queue's file and is outside this task. - follow-up: No test holds the address and name of a waited task   `DeskFeed.Linked` (src/Salon.Host/DeskFeed.cs) now gives a Specialist's waited task its `Address` and `Name` apart, and `SpecialistPanel.razor` draws the badge and the name from them. By reading, this is right: `SpecialistPictures` puts the wait's address in `Label`. The scene `specialists` sets both fields itself, so it shows the panel and not the host's part. A first-tier host test of a wait on a named and on an unnamed task would hold it. - unverified: A link's From and To, and a plan crumb in the chat bar   Read but not seen on a page: `AddressedLabel` in From and To of a selected link (src/Salon.UI/World/WorldColumn.razor), and in the chat bar's breadcrumb where a plan stands above the one addressed (src/Salon.UI/Layout/CommandBar.razor). The same component was seen in the column's breadcrumb and is right there. To see the chat bar's, select a task of a plan, open its chat on a narrow and a wide window, and expect the plan's address as a badge before its title. | 268696 |  |

## Texts that judged

- review attempt 4: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,853 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,855 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 13,855 tests passed
- check attempt 4: `build` exited 0: passed
- check attempt 4: `test` exited 0: 13,855 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 18, `build` 1, `test` 1, `look` 5
- review attempt 1: `read_file` 15, `build` 1, `search_files` 10, `look` 3, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 5, `build` 1, `test` 1, `look` 4
- review attempt 2: `read_file` 13, `build` 1, `search_files` 6, `test` 1, `look` 8
- implement attempt 3: `search_files` 16, `read_file` 24, `build` 2, `look` 8, `test` 1
- review attempt 3: `read_file` 25, `build` 2, `search_files` 17, `look` 9, `test` 1
- implement attempt 4: `search_files` 37, `read_file` 38, `build` 1, `look` 20, `test` 1
- review attempt 4: `read_file` 22, `build` 1, `search_files` 20, `look` 16, `test` 2, 1 refused

## Session compressions

- implement attempt 4: 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## What the human did

- at gate approve, sent the work back to implement: TK and PL links display differently. Should be a consistent styling for any entity link, regardless of type.

## Friction

- waited: 36 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: A merged task's branch check opens the task, not the plan   The check that `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs) runs after a plan's task has merged reads "Branch check" in the panel but is queued under the task's id, so its entry links to the task's page. That is what the last review asked for, and the manual and the comments now say so. To open the plan from it as well, the queue entry would have to carry the plan's address, which is a change of the queue's file and outside this task."
- went round: attempts reached by loops, send-backs and retries: `implement` 4, `check` 4, `review` 4; 467207 weighted tokens
- refused: review attempt 4: `read_file` refused once: "lines is given without line. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 4: passed with findings: "- follow-up: A merged task's branch check opens the task, not the plan   The check that `CheckPlanCommitAsync` (src/Salon.Engine/Driver.cs) runs after a plan's task has merged reads 'Branch check' in the panel but is queued under the task's id, so its entry links to the task's page. The manual and the comments say so. To open the plan from it, the queue entry would have to carry the plan's address, which changes the queue's file and is outside this task. - follow-up: No test holds the address and name of a waited task   `DeskFeed.Linked` (src/Salon.Host/DeskFeed.cs) now gives a Specialist's waited task its `Address` and `Name` apart, and `SpecialistPanel.razor` draws the badge and the name from them. By reading, this is right: `SpecialistPictures` puts the wait's address in `Label`. The scene `specialists` sets both fields itself, so it shows the panel and not the host's part. A first-tier host test of a wait on a named and on an unnamed task would hold it. - unverified: A link's From and To, and a plan crumb in the chat bar   Read but not seen on a page: `AddressedLabel` in From and To of a selected link (src/Salon.UI/World/WorldColumn.razor), and in the chat bar's breadcrumb where a plan stands above the one addressed (src/Salon.UI/Layout/CommandBar.razor). The same component was seen in the column's breadcrumb and is right there. To see the chat bar's, select a task of a plan, open its chat on a narrow and a wide window, and expect the plan's address as a badge before its title."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/MachineFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AddressedLabel.razor`
- `src/Salon.UI/Components/ForkWaits.razor`
- `src/Salon.UI/Components/FrictionItems.razor`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/IMachineFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/Pages/FrictionPage.razor`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Host.Tests/MachineFeedTests.cs`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
