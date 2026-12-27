---
task: 20261227-1932-plan
address: SAL-TK-1036
workflow: plan
stopped: gate
started: 2026-12-27T08:32:34Z
ended: 2026-12-27T09:09:29Z
branch: sal/tk-1036
base: d647a828fb2d0b496084c5f2a213f34977389b4b
tokens: 1364970
by-model: claude-opus-5-6=326741, claude-sonnet-5-6=711488
budget: 0
---

# Task 20261227-1932-plan

## Task

> Plan a structured layout for a repository on the plane (`/plane`, the top scene), for all screen sizes and not only the phone.
>
> ## What the person asked
>
> Feedback 1, a design idea of 2026-12-27, given on `/plane` in a dark window of 414 x 785:
>
> > "General feedback on placement of entities in the plane, at the repo level. Instead of scattering entities around haphazardly, consider a more structured sectional approach. The bottom "complete/archived" section is rarely used and could be replaced by a single "Archive" control which opens up completed tasks in a new explorer modal. Specialists should be given a consistent, prominent place. They could sit in a tighter ring around the Desk, rendered smaller like the Board. Both the desk and specialists could have an icon (the desk consistent, the specialists choosing their own)."
>
> When asking for this plan the person added that it is "for all screen sizes and not only the phone".
>
> ## What the code does today (found by reading; nothing was run)
>
> - `src/Salon.UI/Plane/PlaneLayout.cs`, `Place`, lays out one repository. The Desk is at the centre (radius 100) and boards stand on a ring at 190 (radius 26).
> - Specialists, running plans and live tasks are put in one list, in that order, and share the same rings from 380 outward, all at radius 80. Their angles are shares of the free circle by count, so any arrival or ending moves the others, Specialists included. This is the scatter the person describes.
> - The bottom section is a wedge of small marks (radius 28): the last 6 ended plans (`EndedPlansShown`), up to 20 finished tasks (`FinishedShown`) and a "+N" mark that leads to the list (`Region.Earlier`, drawn in `Plane.razor`). The wedge takes its angle from the live work.
> - These marks are finished work, not archived work. "Archived" already means something else: a task put away with `/archive` or the toolbar, kept in the machine's `archived.json`, given apart in `ITaskFeed.Archived`, and shown in no list, count or skin. It is found with `/find` and brought back with `/unarchive`.
> - `PlaneMark.razor` draws a Desk and a Specialist with `PersistentMark`, a second ring and no glyph. Tasks and plans already carry one emoji each (`WorldNode.Icon`, checked by `TaskNames.IsOneEmoji`).
> - `SpecialistDefinition` (`src/Salon.Core/Specialists.cs`, files in `docs/salon/specialists/<name>.json`) has no icon. It is read strictly (`UnmappedMemberHandling.Disallow`), so a build that does not know a new key refuses the whole definition.
>
> ## What the plan is to achieve
>
> 1. **Sections.** Each kind of thing has a place of its own round the Desk that a reader can learn: Specialists, the board, plans, and tasks of no plan. The arrival or end of one kind does not move another kind to a different section.
> 2. **Specialists** stand in a tighter ring near the Desk, smaller, in a consistent place in every repository. Many Specialists, one and none all work, beside the board on or near the same ring. Their names, signs of state and press targets stay usable at a phone's width.
> 3. **One Archive control** replaces the bottom section. It opens an explorer dialog of finished work, from which an entry can be found and opened.
> 4. **Icons.** The Desk has one icon, the same everywhere. Each Specialist has one it chooses. Both show on the plane, in its key and wherever the agent's mark is drawn, such as the header of its conversation and the list. A Specialist with no icon still has a clear mark.
>
> ## To put to the person as choices
>
> - How the sections are arranged, for example by rings or by sectors, and whether a narrow window has the same arrangement or one of its own. Describe each option by what stands where.
> - Whether finished work leaves the plane at once, or a few recent ones stay for a while.
> - What the Archive holds, since the word already has a meaning: finished work only, or finished and put-away work together with the two told apart. The second changes the rule that an archived task is in no list.
> - How a Specialist chooses its icon. A key in its shared definition needs a merge, may ask the person to confirm the changed definition on each machine, and is refused by older builds. The other way is something the Specialist sets itself, kept by the machine.
>
> ## What must hold
>
> - Everything that waits on the person still shows as a sign on a mark on the plane. Check a landed plan with a human step left to the person (scene `plan-waits-on-you`), a failed or escalated task, and an ended plan with a live task in it (`Place` counts that plan with the running ones). None may be reachable only through Archive.
> - The layout is worked out from the world, never simulated, and keeps no history. Zoom and selection move no mark. Marks and names do not overlap, and names are never under 12 pixels.
> - The scenes inside a plan, step or task are laid out as now.
> - On a phone one thing lies over the page at a time, a press on an agent opens its chat, and the browser's Back behaves with the new dialog as `layout.md` says of the others.
> - The dialog works by keyboard and screen reader and returns the focus to its control. It stays usable with thousands of finished tasks. Consider paging or searching.
>
> ## Read first
>
> - `docs/salon/styles/layout.md` ("The page", "The plane", "The list", "Width"), `visual.md`, `language.md` and `audit.md`, and what `docs/salon/manual/page.md` says of the plane and archived tasks.
> - `docs/salon/plans/done/plane_stable_layout_plan.md`: its unbuilt stage 2 weighed remembered slots. The person has since said a continuous position matters less now that scenes are independent.
> - `docs/salon/plans/done/bar_and_archive_plan.md` (what archiving means), `SAL-PL-41` and `SAL-PL-87`.
> - Tests: `tests/Salon.UI.Tests/Plane*Tests.cs`, chiefly `PlaneLayoutTests.cs`, `PlaneStableLayoutTests.cs`, `PlaneKeyTests.cs` and `PlaneMarkTests.cs`.
> - Running plans that touch the same files or data: `SAL-PL-91g` and `h` (the feedback dialog and its scripts), `SAL-PL-86s` (a Specialist's node and column), `SAL-PL-94` (records of ended tasks and done plans, which the explorer may read), and `SAL-PL-79j` and `m` (the phone web app). Say which steps must wait for which.
>
> ## Suggested shape
>
> Land the layout at a gate of its own, so that the person sees it before the explorer and the icons build on it. Update `layout.md`, `page.md`, the plane's key and the affected concept in the same steps as the behaviour, since several of their rules change.
>
> ## Out of scope
>
> - Moving or regrouping the list, beyond showing the icons.
> - How repositories are placed beside each other, unless the new region sizes force it.
> - Activating or managing a Specialist from a phone (feedback 4) and changes to running plans (feedback 3).
>
> ## How to tell it is done
>
> - Tests show that each kind keeps to its section as others arrive and end, that Specialists stand on their ring in every repository, that nothing overlaps from none to many of each kind, and that nothing waiting on the person is missing from the plane.
> - Every finished task and ended plan that the plane no longer draws can be found and opened from the Archive control.
> - The page is looked at in light and dark at 1280 x 720 and 390 x 844, in mock scenes that include `three-repositories`, `sixty-finished`, `plan-among-finished`, `thirty-live`, `fifty-live`, `plan-waits-on-you` and a scene with several Specialists.
> - A human step has the person try it on their own repositories, on a desktop and on their phone.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I put four choices to you, and I haven't written the plan yet. They decide the layout, the Archive dialog and the icons, so no file has changed.  \| Choice \| Question \| Option I elevated \| \|---\|---\|---\| \| 107 \| How are the sections arranged, and what happens in a narrow window? \| Sectors, the same at every width: Specialists and the board on a small ring round the Desk, plans above, tasks of no plan below, and Archive at the bottom. \| \| 108 \| Does finished work leave the plane at once? \| Yes. The plane shows only what is still to do. \| \| 109 \| What does the Archive hold? \| Finished tasks and ended plans, plus a filter for tasks you have put away, which you could bring back there. \| \| 110 \| How does a Specialist get its icon? \| It sets its own, kept on the machine, and shows its initial until then. \|  **What I found that the plan has to handle:** - Today your put-away ("archived") tasks and the plane's bottom section are different things. The bottom section shows finished work, and that is why choice 109 asks what "Archive" should mean. - A human step left to you on a plan that has landed waits on the step, not on the plan. The new layout must keep that plan on the plane, and I haven't yet checked whether such a plan still counts as unfinished. - A task that can't be read isn't counted as live. If finished work leaves the plane, such a task could go with it, so the plan needs to keep it visible.  I haven't finished checking which steps of other open plans (including `SAL-PL-90`) the new steps must wait for. Nothing was run or looked at. Once you've answered, I'll write `SAL-PL-96`. | 201149 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-96`, "Plane sections, Archive dialog, agent icons", in `docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md`, and left a note for its owner. I changed no code.  **What it builds, following your four answers:** - **Sections:** Specialists sit on a tighter ring to the left of the Desk and the board to the right. Plans fan out above, and tasks of no plan below. - **Finished work:** it leaves the plane at once. One Archive control at the bottom of each repository opens a dialog of finished tasks and ended plans, with a filter for the tasks you put away. - **Icons:** the Desk gets a fixed desk-lamp icon. Each Specialist sets one emoji with a new tool, and shows its initial until it does.  **Order of work:**  \| Steps \| What happens \| \|---\|---\| \| `SAL-PL-96a`, `b` \| New sections, and finished work leaves the plane \| \| `SAL-PL-96c` \| Gate: you land the layout \| \| `SAL-PL-96d`, `e`, `f` \| Archive dialog, then the icons \| \| `SAL-PL-96g` \| Gate: you land the dialog and icons \| \| `SAL-PL-96h` \| You try it on a desktop and your phone \|  **Choices I made that you might change:** - **Archive before the dialog exists:** between the two gates, the control opens the list, so no finished work is out of reach. - **Always shown:** every repository has the control, with the word "Archive" and no count. - **What the dialog lists:** one repository at a time, including finished tasks that belonged to plans. - **Kept on the plane:** anything waiting on you stays, and so does a task that can't be read, since salon can't tell whether it finished.  **Waits on other plans:** only the Specialist icon tool (`SAL-PL-96f`) waits, on `SAL-PL-86s`, because both add a tool in the same places. `SAL-PL-91h` also changes two of those files, so `SAL-PL-96f` may need a merge there; the plan explains why the other running plans need no wait.  **Not verified:** I worked from reading the code and documents. I ran no build, tests or plan check, and looked at no scene. Whether the new sections fit well at phone width is for `SAL-PL-96a` to settle by looking. | 264887 | 0431a3dc |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I fixed the plan that failed the check. The plan is `SAL-PL-96`, "Plane sections, Archive dialog, agent icons", in `docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md`. I also left a note for its owner and changed no code. I haven't re-run the plan check, since only the workflow's `check` step can.  **What the plan builds, following your four answers:** - **Sections:** Specialists sit on a tighter ring to the left of the Desk and the board to the right. Plans fan out above, and tasks of no plan below. Every screen width gets the same arrangement. - **Finished work:** it leaves the plane at once. One Archive control at the bottom of each repository opens a dialog of finished tasks and ended plans, with a filter for the tasks you put away. - **Icons:** the Desk gets a fixed desk-lamp icon. Each Specialist sets one emoji with a new tool, and shows its initial until it does.  **Order of work:**  \| Steps \| What happens \| \|---\|---\| \| `SAL-PL-96a`, `b` \| New sections, and finished work leaves the plane \| \| `SAL-PL-96c` \| Gate: you land the layout \| \| `SAL-PL-96d`, `e`, `f` \| Archive dialog, then the icons \| \| `SAL-PL-96g` \| Gate: you land the dialog and icons \| \| `SAL-PL-96h` \| You try it on a desktop and your phone \|  **What changed since the failed check:** - **No waits on other plans:** the only one was on `SAL-PL-86s`, which the check reports as dropped. `SAL-PL-93` took over that work, and it is already in the code. - **Shared files:** other open plans (`SAL-PL-79`, `85`, `91`, `95`) list some of the same files or folders. Each affected step now says why the changes don't clash. Some could still need a merge. - **A missing document:** `server.md` lists every tool a Specialist has, so `SAL-PL-96f` now updates it for the new icon tool.  **Choices I made that you might change:** - **Archive before the dialog exists:** between the two gates, the control opens the list, so no finished work is out of reach. - **Always shown:** every repository has the control, with the word "Archive" and no count. - **What the dialog lists:** one repository at a time, including finished tasks that belonged to plans. - **Kept on the plane:** anything waiting on you stays, and so does a task that can't be read, since salon can't tell whether it finished.  **Not verified:** - I worked from reading the code and documents, and ran no build, tests or look at a scene. - Whether ten Specialists stay pressable and readable at phone width is for `SAL-PL-96a` to settle by looking. - This copy of the `SAL-PL-86` plan still shows `SAL-PL-86s` as open, although the check calls it dropped. | 133965 | 31f14b7a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Display title is itself a list of two features   `Display title: Plane sections and archive` joins two of the plan's three features with "and", as the heading does, and leaves out the icons. The line has to give the change in a few words and may not be a list. One that covers the whole plan: `Display title: Structured plane layout`. - to fix: SAL-PL-96d gives put-away tasks a column they lack   SAL-PL-96d says "Pressing a row closes the dialog and opens the thing's column", and that Unarchive is "offered only where the column would offer Unarchive". A task under the filter "Put away" has no column. `ITaskFeed.Archived` is kept apart from `ITaskFeed.Tasks`, so the task has no node in `WorldView`, and `WorldColumn.razor` draws only a node. `Bar.Archived` returns such a task with a null `NodeId`, and `PickAsync` in `src/Salon.UI/Layout/CommandBar.razor` opens it by `Navigation.NavigateTo(Format.Address(repository, taskId))`, which is the task's page at full width. The Unarchive act is `Stands.Archived` in `src/Salon.UI/Acts.cs`, which the toolbar on that page draws.      Say in SAL-PL-96d what a press on a put-away row does (for example, opens the task's page at full width, as `/find` does), and name the toolbar's rule in `Acts.cs`, not the column, as the measure of where Unarchive is offered. Say also whether the search field narrows the put-away tasks and whether the 50-row limit holds for them: the step says the search narrows "both", meaning ended plans and finished tasks. - follow-up: SAL-PL-96f omits the test that lists every tool   `EveryTool` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` names each tool the server offers, and line 133 compares the server's list with it, so `set_icon` makes that test fail until the name is added. The `Files:` item of SAL-PL-96f has the engine, host and core tests but not `tests/Salon.Tools.Mcp.Tests/**`. `Territory:` already covers the folder. Add it to `Files:` and name the list in the step. - follow-up: server.md also lists what a Specialist's folder holds   Under "A Specialist's conversation", `docs/salon/manual/server.md` says the folder holds `conversation.jsonl`, `notes.json` and `notes.log.jsonl`. SAL-PL-96f keeps the icon in that folder, but tells the author to change only the list of tools in `server.md`. Have the step add the icon's file to that sentence too. - unverified: SAL-PL-86s still stands open in this checkout   The plan says SAL-PL-93 took over SAL-PL-86s. SAL-PL-93d is ticked and `wait_on_task` is in `SpecialistAgent.Tools` and `McpToolServer.cs`, so SAL-PL-96f can build beside it. But `docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md` here still has SAL-PL-86s unticked and not dropped. `salon plan check` run by the person should report it as dropped and refuse no shared file of SAL-PL-96. | 349338 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: I've finished the fixes and I'm writing up the account now.  `SAL-PL-96`, "Plane sections, Archive dialog, agent icons", is revised for the review's points, in `docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md`. I also updated the note for its owner and changed no code.  **What the plan builds, following your four answers:** - **Sections:** Specialists sit on a tighter ring to the left of the Desk and the board to the right. Plans fan out above, and tasks of no plan below. Every screen width gets the same arrangement. - **Finished work:** it leaves the plane at once. One Archive control at the bottom of each repository opens a dialog of finished tasks and ended plans, with a filter for the tasks you put away. - **Icons:** the Desk gets a fixed desk-lamp icon. Each Specialist sets one emoji with a new tool, and shows its initial until it does.  **Order of work:**  \| Steps \| What happens \| \|---\|---\| \| `SAL-PL-96a`, `b` \| New sections, and finished work leaves the plane \| \| `SAL-PL-96c` \| Gate: you land the layout \| \| `SAL-PL-96d`, `e`, `f` \| Archive dialog, then the icons \| \| `SAL-PL-96g` \| Gate: you land the dialog and icons \| \| `SAL-PL-96h` \| You try it on a desktop and your phone \|  **Fixed since the review:** - **Short title:** it is now "Structured plane layout". - **Put-away tasks:** they have no side column, so `SAL-PL-96d` now says a press opens the task's page at full width, as `/find` does. Unarchive is offered wherever the toolbar offers it, and search and the 50-row limit apply to these tasks too. - **Test data:** no mock scene has a put-away task, so `SAL-PL-96d` now adds a few to `sixty-finished`. - **Specialist icon tool:** `SAL-PL-96f` now adds `set_icon` to the test that lists every tool, and records the icon's file in `server.md`. It also explains why sharing files with the submodule plan, `SAL-PL-92`, does not clash.  **Choices I made that you might change:** - **Archive before the dialog exists:** between the two gates, the control opens the list, so no finished work is out of reach. - **Always shown:** every repository has the control, with the word "Archive" and no count. - **What the dialog lists:** one repository at a time, including finished tasks that belonged to plans. - **Kept on the plane:** anything waiting on you stays, and so does a task that can't be read, since salon can't tell whether it finished.  **Not verified:** - I worked from reading the code and documents, and ran no build, tests or look at a scene. The plan check has not run on this revision; the workflow's `check` step runs it. - Whether ten Specialists stay pressable and readable at phone width is for `SAL-PL-96a` to settle by looking. - This copy of the `SAL-PL-86` plan still shows `SAL-PL-86s` as open, although an earlier check reported it dropped. `SAL-PL-96` does not wait on it. | 111487 | 52769e34 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-96a: a new arc of tasks moves the old wedge   SAL-PL-96a keeps the wedge of finished work "outward of the tasks' fan" until SAL-PL-96b, and asks for a test that catches "a new task that moves any other mark". A task that starts a new arc pushes the wedge outward, so the two sentences cannot both hold for the wedge's marks. SAL-PL-96b has the same case with the Archive control at the very bottom. The author of SAL-PL-96a should limit the test to the Desk, Specialists, boards, plans and tasks of no plan, and measure places from the repository's centre, because a region that grows also moves the regions beside it. - follow-up: SAL-CN-7 does speak of the plane   "No concept changes" says that no concept in docs/salon/concepts/ describes the plane. docs/salon/concepts/SAL-CN-7-plan.md says that a plan's icon stands in the plan's square on the plane, in place of the document sign. No step of SAL-PL-96 changes that, so the conclusion holds and no document is missing from `Territory:`. Only the reason is worded too widely: it should say that no concept describes what this plan changes. - unverified: SAL-PL-86s still stands open in this checkout   SAL-PL-96 says that SAL-PL-93 took over SAL-PL-86s. SAL-PL-93d is ticked and `wait_on_task` is in `SpecialistAgent.Tools`, so SAL-PL-96f can build beside it. In this checkout docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md still has SAL-PL-86s unticked and not marked dropped, and I cannot read the plan's run log. The person can run `salon plan check` in the main checkout: it should show SAL-PL-86s as dropped and refuse no step of SAL-PL-96. | 304144 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 21, `list_files` 4, `read_board` 1, `search_files` 33
- plan attempt 2: `list_files` 4, `read_file` 24, `search_files` 40, `plan_note` 1
- plan attempt 3: `list_files` 4, `read_file` 12, `search_files` 24, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 24, `search_files` 29, `list_files` 3, 1 refused
- plan attempt 4: `list_files` 1, `read_file` 8, `search_files` 16, `plan_note` 1
- review attempt 2: `read_file` 18, `search_files` 26, `list_files` 1, 1 refused

## Session compressions

- plan attempt 1: 1
- plan attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 3: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: review attempt 1: `read_file` refused once: "No match for after in this file."
- refused: review attempt 2: `read_file` refused once: "lines is given without line. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-96a: a new arc of tasks moves the old wedge   SAL-PL-96a keeps the wedge of finished work "outward of the tasks' fan" until SAL-PL-96b, and asks for a test that catches "a new task that moves any other mark". A task that starts a new arc pushes the wedge outward, so the two sentences cannot both hold for the wedge's marks. SAL-PL-96b has the same case with the Archive control at the very bottom. The author of SAL-PL-96a should limit the test to the Desk, Specialists, boards, plans and tasks of no plan, and measure places from the repository's centre, because a region that grows also moves the regions beside it. - follow-up: SAL-CN-7 does speak of the plane   "No concept changes" says that no concept in docs/salon/concepts/ describes the plane. docs/salon/concepts/SAL-CN-7-plan.md says that a plan's icon stands in the plan's square on the plane, in place of the document sign. No step of SAL-PL-96 changes that, so the conclusion holds and no document is missing from `Territory:`. Only the reason is worded too widely: it should say that no concept describes what this plan changes. - unverified: SAL-PL-86s still stands open in this checkout   SAL-PL-96 says that SAL-PL-93 took over SAL-PL-86s. SAL-PL-93d is ticked and `wait_on_task` is in `SpecialistAgent.Tools`, so SAL-PL-96f can build beside it. In this checkout docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md still has SAL-PL-86s unticked and not marked dropped, and I cannot read the plan's run log. The person can run `salon plan check` in the main checkout: it should show SAL-PL-86s as dropped and refuse no step of SAL-PL-96."

## Files reported changed

- `docs/salon/plans/SAL-PL-96-plane-sections-archive-and-agent-icons.md`
