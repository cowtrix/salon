---
task: 20270101-2211-plan
address: SAL-TK-1291
workflow: plan
stopped: gate
started: 2027-01-01T11:11:40Z
ended: 2027-01-01T11:26:01Z
branch: sal/tk-1291
base: 492e34440209afb1885376b4b6aae5d52328d23a
tokens: 1129127
by-model: claude-opus-5-6=365725, claude-sonnet-5-6=397677
budget: 0
---

# Task 20270101-2211-plan

## Task

> Give the repository a column of its own that is easy to reach, and make the Desk's column close to a Specialist's. This is the page half of feedback 39, given by the person on 2027-01-01. The person's words:
>
> > Reorganize how we interact with the Desk. The Desk should just be a Specialist of the entire repository, and the same tooling we use to define specialist behaviour should be used to define Desk (e.g. listeners), and the inspector for the Desk should therefore be a derivative close to the inspector for specialists. We should move things like Waiting on you, Tasks, Plans, Commits to what is shown when we have the repo selected, and make that much easier to do (e.g. selecting the circle of the repo, or as a tighter solution selecting the repo name at the top of the circle, focuses the repo).
>
> The other half, a Desk that is defined with the tooling of a Specialist (a definition, listeners), is not in this plan. A second plan is to be proposed for it after this one is written. This plan leaves a place for it: the Desk's column has the same shape as a Specialist's, so that a Listeners tab can be added there later. Show no empty or dead Listeners tab now.
>
> ## What is there now
>
> Found by reading main. Nothing was run.
>
> - `src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk` (near 279-440), draws the repository's lists in the Desk's column: Waiting on you, Tasks, Merge queue, Plans, Notes, Commits, and above the tabs the counts of finished tasks, Specialists and boards. Only Notes and what the Desk is doing are the Desk's own.
> - `case NodeKind.Repository` draws `RepositoryDetail.razor`: the path, three counts, "start a task" and "Remove repository".
> - `SpecialistColumn.razor` has the toolbar, what needs the person, and the tabs Status, Work, Notes and Listeners. `SpecialistPanel` draws the first three.
> - On the plane, the repository has no mark where there is a Desk: the Desk's mark stands for it (`Plane.razor` near 498). The repository's circle (`region-box`) and its name (`region-name`) have no press of their own, and the name is hidden from a screen reader. The Archive and Follow-ups controls in the same region are buttons.
> - `WorldSession.Subject` shows the Desk of the current repository where nothing is selected, and the repository only where there is no Desk. In the list view (`Outline.razor`) a repository's row can be selected.
> - `docs/salon/styles/layout.md` (the sections on a Desk's column and a Specialist's column, near 211-304) and `docs/salon/manual/page.md` state the present arrangement as rules.
>
> ## What the plan achieves
>
> 1. Selecting the repository shows its column: Waiting on you first, then Tasks, Merge queue, Plans and Commits, with the repository's path, counts, problems, pause and its acts. The rules that hold for these tabs now move with them: each tab is always there with its count, zero too, the waiting count stays in sight, and what could not be read is not drawn as none.
> 2. The repository is easy to select. Its name at the top of the circle is a button, by pointer, touch and keyboard, with a spoken label. A press on empty space inside the circle selects it too, if that does not get in the way of dragging the plane, of pressing a mark or of clearing a selection. The plan is to settle this from the code and say why where it leaves the circle out.
> 3. Where nothing is selected, the column shows the repository. The command bar still speaks to the Desk from there, as it does now.
> 4. The Desk's column is built from the parts of the Specialist's column, not from a copy of them: the same order, the same tabs where the Desk has the content (Status, Work, Notes), and the Desk's own facts in them, such as what the Desk is doing, its model and its problems.
> 5. No list is shown in both columns. What a person could do or see from the Desk's column before can still be reached, in one of the two.
> 6. The list view and a phone-width window have the same two columns and an equally short way to the repository's. Links that open what waits, from the left bar, notices or the phone, open the column that now holds it.
> 7. `layout.md` and `page.md` say the new arrangement in place of the old.
>
> ## Bounds and order
>
> - The Desk's powers, turns, tools and log do not change here.
> - SAL-PL-114 is running, and `SAL-PL-114b` changes the state words in `WorldColumn.razor` and `Outline.razor`. Order this plan's work on those files after it.
> - SAL-PL-120 changes conversation lines, not the columns.
> - Feedback 36, still open, asks that each row of Waiting on you says what kind of wait it is ("human, landing, etc"). Where that has landed, its rows move as they are. Where it has not, leave it to its own task.
> - Keep the plan small. Moving the lists and their way in comes first, and the Desk's column after.
>
> ## How to tell it is done
>
> - Scenes show the repository's column, the Desk's column and a Specialist's column side by side, wide and at phone width, and the last two have the same shape.
> - A test presses the repository's name on the plane, by pointer and by keyboard, and finds the repository's column.
> - Tests hold the tab rules in the repository's column as they held them in the Desk's.
> - The person, on the installed build, selects the repository from the plane in one press and finds what waits, and opens the Desk and finds only what is the Desk's own.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-122` at `docs/salon/plans/SAL-PL-122-repository-column-and-desk-column.md`. I changed no code.  **Steps** - **a:** the repository's column gets Waiting on you, Tasks, Merge queue, Plans and Commits. It also shows when nothing is selected. This waits on `SAL-PL-114c`. - **b:** the repository's name on the plane, empty space in its circle, and its link in the left bar all select it. - **c:** gate that lands the repository's column. - **d:** the Desk's column is built from the same parts as a Specialist's. - **e:** gate that lands the Desk's column. - **f:** you try both on the installed build.  **Choices I made that you might change at approval** - The Desk's column has Status and Notes but no Work tab. It has no list of its own that the repository's column doesn't already show. - When the Desk is waiting, it appears as one row in the repository's Waiting on you, replacing the Desk's buttons there. This keeps the count in line with the left bar. - A press on empty space in the circle only selects, so a stray tap on a phone doesn't cover the plane. Pressing the name opens the column straight away. - The waiting count stays on the mark at the circle's centre, although pressing that mark opens the Desk.  **Things to know** - With nothing selected, Pause and Abort now apply to the whole repository, not just the Desk. - On the installed build, the Desk's activity always reads "Idle." because the server never reports it. The plan doesn't fix this, so the Desk's Status tab will show very little.  **Not checked:** nothing was built, tested or viewed; the plan rests on reading the code, and salon's plan check runs next. The second plan, for defining the Desk like a Specialist, still has to be proposed. | 311244 | 8af6e0ec |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The Waiting on you list holds no board   "What is there already" in docs/salon/plans/SAL-PL-122-repository-column-and-desk-column.md says that the Waiting on you list holds the repository's "tasks, plans, steps, Specialists, follow-ups and board". The code leaves the board out. `src/Salon.UI/World/WorldColumn.razor:283` reads `held.Where(n => n.Kind != NodeKind.Board && n.WaitsOnHuman)`. The board is in `held` only for the count of boards at line 320. `WaitRule.Counted` (src/Salon.Core/WaitRule.cs:14) does not count a board either, and docs/salon/styles/layout.md:68 says "a board never waits on the person". An implementer who follows the sentence would add a row that breaks that rule and makes the tab disagree with the left bar. Fix: take the board out of that sentence, and say that the board is only counted above the tabs. - to fix: A press on empty circle space also moves the view   "The author's choices" says that a press on empty space in the circle "gets in the way of nothing that was found" and that it "only selects, as every press on the plane does". Step SAL-PL-122b repeats "only selects (`Session.SelectInPlace`)". The code does more when a repository is selected. `src/Salon.UI/Plane/Plane.razor:280-283` calls `FollowSelectionAsync` on every change of selection, however it was made. Line 1280 sends a Repository or a Desk to `MoveToAsync`, and `moveTo` in `src/Salon.UI/wwwroot/plane.js:502-510` fits the whole region to the view. Most other marks move the view only when they are out of it. So a stray press in a circle the person has zoomed into throws away their zoom and position, and the plan names neither this nor a choice about it. Fix: correct the claim under "The author's choices", and have step SAL-PL-122b say whether a press on empty space fits the circle to the view or leaves the view where it is. Either can be right, since the person's words are "focuses the repo". Show the choice under "The author's choices", and have a test of the step catch the other behaviour. If the view is to stay, `FollowSelectionAsync` must tell this press from the press on the name and from the left bar's link. | 403090 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-122` in `docs/salon/plans/SAL-PL-122-repository-column-and-desk-column.md` and fixed both of the reviewer's findings. I changed no code.  **Steps** - **a:** The repository's column gets Waiting on you, Tasks, Merge queue, Plans and Commits, and shows when nothing is selected. It waits on `SAL-PL-114c`. - **b:** The repository's name on the plane, empty space in its circle and its left-bar link all select it. - **c:** Gate that lands the repository's column. - **d:** The Desk's column is built from the same parts as a Specialist's. - **e:** Gate that lands the Desk's column. - **f:** You try both on the installed build.  **Fixed since the last review** - **Boards:** the plan no longer says a board can be in Waiting on you. Boards are only counted above the tabs. - **Empty circle space:** selecting a repository normally zooms to fit its whole circle, which the plan had missed. A press on empty space now selects the repository and leaves your zoom and position alone, and step b has a test for that.  **Choices you might change at approval** - **Zooming:** pressing the repository's name opens its column and zooms to fit the circle, even if it was already selected. Pressing empty space does not zoom. - **Phone:** pressing empty space only selects, so a stray tap doesn't cover the plane with the column. - **Desk tabs:** the Desk's column has Status and Notes but no Work tab, because it has no list that the repository's column doesn't already show. - **Waiting Desk:** it appears as one row in the repository's Waiting on you, replacing the Desk's buttons there. This keeps the count in line with the left bar. - **Waiting count:** it stays on the mark at the circle's centre, although pressing that mark opens the Desk.  **Things to know** - With nothing selected, Pause and Abort now apply to the whole repository, not just the Desk. - On the installed build, the Desk's activity always reads "Idle." because the server never reports it. The plan doesn't fix this, so the Desk's Status tab will show very little. - The second plan, for defining the Desk like a Specialist, still has to be proposed.  **Not checked:** nothing was built, tested or viewed, so the plan rests on reading the code. Salon's plan check runs next. | 86433 | 23c8717e |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: The Desk's Status tab says only "Idle." when installed   `DeskFeed.Desk` (src/Salon.Host/DeskFeed.cs:325) returns null, so the installed page has nothing to say of what a Desk is doing. SAL-PL-122d makes Status the default tab of the Desk's column and puts only that line in the tab. On the installed build the Desk's column will therefore open on "Idle.", also while the Desk takes a turn. The plan states the fact under "What is there already" and does not mend it, which fits the bound that the Desk's turns and log do not change here. The second plan, for a Desk defined with a Specialist's tooling, is a fit place to give the host's feed the Desk's real activity. - unverified: The press on empty circle space was judged by reading   Reading Plane.razor finds no click handler on `region-box` or the svg, every mark, link and control there stops its own click, and plane.js:407 stops the click that ends a drag. So the circle can take a press as SAL-PL-122b says. No browser was run to confirm it. The script test that SAL-PL-122b asks for is in the process tier, which no check of a task runs: the landing at SAL-PL-122c runs it as an advisory check. At that gate, read the result of `process` for `MockPageTests`, and expect the drag from empty circle space to select nothing. | 328360 |  |

## Texts that judged

- review attempt 2: role `6B78692D716DC8E8`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 31, `list_files` 3, `search_files` 49, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 18, `search_files` 33
- plan attempt 2: `read_file` 5, `search_files` 9, `plan_note` 1
- review attempt 2: `read_file` 21, `search_files` 27, 1 refused

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: review attempt 2: `read_file` refused once: "lines is given without line. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: The Desk's Status tab says only "Idle." when installed   `DeskFeed.Desk` (src/Salon.Host/DeskFeed.cs:325) returns null, so the installed page has nothing to say of what a Desk is doing. SAL-PL-122d makes Status the default tab of the Desk's column and puts only that line in the tab. On the installed build the Desk's column will therefore open on "Idle.", also while the Desk takes a turn. The plan states the fact under "What is there already" and does not mend it, which fits the bound that the Desk's turns and log do not change here. The second plan, for a Desk defined with a Specialist's tooling, is a fit place to give the host's feed the Desk's real activity. - unverified: The press on empty circle space was judged by reading   Reading Plane.razor finds no click handler on `region-box` or the svg, every mark, link and control there stops its own click, and plane.js:407 stops the click that ends a drag. So the circle can take a press as SAL-PL-122b says. No browser was run to confirm it. The script test that SAL-PL-122b asks for is in the process tier, which no check of a task runs: the landing at SAL-PL-122c runs it as an advisory check. At that gate, read the result of `process` for `MockPageTests`, and expect the drag from empty circle space to select nothing."

## Files reported changed

- `docs/salon/plans/SAL-PL-122-repository-column-and-desk-column.md`
