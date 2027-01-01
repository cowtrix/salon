# The page's right-hand column: the repository gets its own, and the Desk's matches a Specialist's

The plan moves the repository's lists out of the Desk's column into the repository's column,
makes the repository easy to select, and builds the Desk's column from the parts of a
Specialist's column. The plan is the page half of feedback 39. The person wrote on 2027-01-01:

> Reorganize how we interact with the Desk. The Desk should just be a Specialist of the entire
> repository, and the same tooling we use to define specialist behaviour should be used to
> define Desk (e.g. listeners), and the inspector for the Desk should therefore be a derivative
> close to the inspector for specialists. We should move things like Waiting on you, Tasks,
> Plans, Commits to what is shown when we have the repo selected, and make that much easier to
> do (e.g. selecting the circle of the repo, or as a tighter solution selecting the repo name
> at the top of the circle, focuses the repo).

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Display title: The repository's own column

Icon: 🏛️

Specialist: friction

## What is there already

Found by reading the code. Nothing was run.

- `src/Salon.UI/World/WorldColumn.razor`, `case NodeKind.Desk`, draws the tabs Waiting on you,
  Tasks, Merge queue, Plans, Notes and Commits. Above the tabs stand the Desk's problem, failed
  reads of the notes and of the merge queue, what the Desk is doing, and the counts of finished
  tasks, Specialists and boards. The column reads notes and commits by the Desk's node id.
  The Waiting on you list holds the repository's waiting tasks, plans, plan steps, Specialists
  and follow-ups, and never the Desk or the board. The board is only counted above the tabs.
- `case NodeKind.Repository` draws `RepositoryDetail.razor`: the path, a line for a missing
  folder, the counts Waiting on you, Running and Finished, "start a task" and "Remove
  repository". The column also draws the Desk's open items as buttons above that detail,
  because the Desk is who a message from a repository goes to.
- The toolbar of a Desk pauses and aborts the Desk. The toolbar of a repository pauses and
  aborts the repository.
- `WorldSession.Subject` gives the current repository's Desk where nothing is selected, and
  the repository only where there is no Desk.
- `SpecialistColumn.razor` draws the toolbar, what needs the person and the tabs Status, Work,
  Notes and Listeners. `SpecialistPanel.razor` draws the first three tabs. Both components take
  a `SpecialistPicture`.
- In `src/Salon.UI/Plane/Plane.razor` a repository's circle (`region-box`) and name
  (`region-name`) have no press. The name is hidden from a screen reader, takes no pointer
  (`salon.css`), and is left out where it has no room.
- Marks and the Archive and Follow-ups controls stop their own click. `plane.js` swallows the
  click that ends a drag or a pinch. No handler was found for a press on empty plane space.
- The plane's keyboard can stand on a repository (Escape from the Desk), and Space then
  selects the repository.
- On the plane, a repository's link in the left bar (`Sidebar.razor`) moves the view and
  selects nothing. In the list view (`Outline.razor`) a repository's row selects the
  repository.
- When the selection changes to a repository or a Desk, however it was made,
  `FollowSelectionAsync` (`Plane.razor`) fits the repository's whole circle to the view, which
  changes the zoom and the position. Most other things move the view only when they are out of
  it. The left bar's link (`WorldSession.GoTo`) fits the circle at each press. `plane.js`
  leaves a covered plane, as on a narrow window, where it is.
- `WaitRule.Counted` counts a waiting Desk. The left bar and the mark at a circle's centre
  count everything of the repository that the rule counts.
- `DeskFeed.Desk` returns null, so the installed page says "Idle." for what a Desk is doing.
- `docs/salon/styles/layout.md` ("The right-hand column", "The plane", "Width") and
  `docs/salon/manual/page.md` state the present arrangement.

## Decided

The request of `SAL-TK-1291`, made from the person's words of 2027-01-01, says:

- "Selecting the repository shows its column: Waiting on you first, then Tasks, Merge queue,
  Plans and Commits, with the repository's path, counts, problems, pause and its acts."
- "Where nothing is selected, the column shows the repository. The command bar still speaks to
  the Desk from there, as it does now."
- "The repository is easy to select. Its name at the top of the circle is a button, by
  pointer, touch and keyboard, with a spoken label."
- "The Desk's column is built from the parts of the Specialist's column, not from a copy of
  them".
- "No list is shown in both columns. What a person could do or see from the Desk's column
  before can still be reached, in one of the two."
- "Show no empty or dead Listeners tab now." A Desk defined with the tooling of a Specialist
  is left to a second plan.
- "Moving the lists and their way in comes first, and the Desk's column after."
- "The Desk's powers, turns, tools and log do not change here."
- What kind of wait each row of Waiting on you is stays with the task for feedback 36. The
  rows move as they are.

## The author's choices

- **A press on empty space in the circle selects the repository, and the view stays.** The
  circle can take the press: `plane.js` swallows the click of a drag or a pinch, marks and
  controls stop their own click, and no press on empty space clears a selection today.
  Selecting a repository fits its whole circle to the view today, so a stray press in a circle
  the person has zoomed into would throw away the zoom and the position. The press on empty
  space is therefore the one selection that does not fit the circle. The press also only
  selects, so a stray tap on a phone does not cover the plane with the column.
- **A press on the name opens the column at once and fits the circle to the view.** The name is
  a deliberate target, and the person's words are "focuses the repo". A repository has no
  graph to show first, so one press reaches what waits on a phone too.
- **The left bar's repository link selects the repository on the plane.** The request asks
  that a link which opens what waits opens the column that holds it.
- **Notices and the phone need no change.** By `layout.md` a pressed notice opens the command
  bar or selects the waiting thing, and neither goes through the Desk's column.
- **A waiting Desk is one row of the repository's Waiting on you.** The row takes the place of
  the Desk's buttons above the repository's tabs. The tab's count then agrees with the left
  bar, and the tab never says that nothing waits while the Desk waits.
- **The Desk's column has the tabs Status and Notes, and no Work tab.** A Desk has no list of
  plans or tasks apart from the repository's, and the request lets no list be in both columns.
- **The count of what waits stays on the mark at the centre.** The name, where a count could
  move to, is left out where the name has no room.
- **Two gates.** The lists and the way to them land first, as the request orders.

## Open

Nothing that waits on the person.

## Steps

- [ ] [[a]] {after SAL-PL-114c; large} **Repository column holds the lists.** With nothing selected, `WorldSession.Subject` gives the current repository, and the command bar still speaks to the repository's Desk. The repository's column (`WorldColumn.razor`, `RepositoryDetail.razor`) draws, from the top: title and state, the repository's toolbar, the problems (a missing folder, the repository's own problem, a failed read of the merge queue), the path, one list of counts (running, finished, Specialists, boards), "start a task" and "Remove repository" as offered today, and then the tabs Waiting on you, Tasks, Merge queue, Plans and Commits. Each count stands once, and the waiting count stands in the tab strip. The five tabs move from the Desk's column and keep the Desk's tab rules of `layout.md`: a tab never comes or goes, carries its count, zero too, and shows no count for what could not be read. Commits are still read by the Desk's node id. Where the Desk itself waits, Waiting on you holds one row for the Desk, with the label of one open item of the Desk, and a press on the row points the command bar at the Desk (`WorldSession.ShowItem`). The repository's column no longer draws the Desk's open items as buttons above the tabs. The Desk's column keeps the toolbar, open-item buttons, problem, failed read of notes, model, what the Desk is doing and Notes, and no longer lists anything of the repository. The step changes the rules on a Desk's column in `layout.md`, "The right-hand column", and the matching text of `page.md`. The tests of `tests/Salon.UI.Tests/WorldColumnTests.cs` that hold the tab rules on the Desk's column hold the same rules on the repository's column. The tests catch these faults: a column with nothing selected that shows the Desk; a repository with only the Desk waiting whose column says that nothing waits; and a list of the repository left in the Desk's column.
  - Files: `src/Salon.UI/World/WorldColumn.razor`, `src/Salon.UI/World/RepositoryDetail.razor`, `src/Salon.UI/WorldSession.cs`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-86w`, `SAL-PL-117g` and `SAL-PL-120c` to `SAL-PL-120h` list some of the same paths for other work: questions, a Specialist's wait, a resumed step, test time and status lines. A conflict is merged by hand.
- [ ] [[b]] {after a} **A press selects the repository.** On the plane (`Plane.razor`), a repository's name is a button with a spoken label that names the repository. A press on the name by pointer, touch, Enter or Space selects the repository, opens the column at once, at every width (`Session.Select`), and fits the repository's circle to the view, also where the repository was selected already. The plane's arrows reach the name as they reach the Archive control (`PassControl`), and the focus is drawn. The target of the name is at least 24 pixels high wherever the name is drawn, and a name with no room is left out as today. A press on empty space inside a repository's circle selects the repository, only selects (`Session.SelectInPlace`) and leaves the zoom and the position of the view as they were. `FollowSelectionAsync` therefore tells the press on empty space from the other ways of selecting a repository, which still fit the circle. A drag or a pinch that starts in the circle selects nothing, and a press on a mark, link or control inside the circle does what the press did before. On the plane, a repository's link in the left bar (`Sidebar.razor`) selects the repository, opens the column and moves the view, also from inside a scene. The step changes `layout.md`, "The plane" and "Width", and the matching text of `page.md`. Tests in `tests/Salon.UI.Tests`, on `PlaneContext`, press the name by pointer and by keyboard and find the repository's column. The tests catch these faults: a press on empty circle space that moves the view; a press on the name of a selected repository that leaves the circle unfitted; and a left-bar link that leaves the column on another thing. A script test beside `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs` catches a drag from empty circle space that selects the repository. The step's report shows pictures of the repository's column, wide and at 390 pixels.
  - Files: `src/Salon.UI/Plane/**`, `src/Salon.UI/wwwroot/plane.js`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.UI/Layout/Sidebar.razor`, `src/Salon.UI/WorldSession.cs`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-86w`, `SAL-PL-117g` and `SAL-PL-120c` to `SAL-PL-120h` list some of the same paths for other work: questions, a Specialist's wait, a resumed step, test time and status lines. A conflict is merged by hand.
- [ ] [[c]] {after b; gate} **Land the repository's column.** Judge from the checks, the two accounts and the pictures whether the repository's column holds the five lists by the tab rules, whether the name, the circle and the left bar each select the repository, the circle without moving the view, and whether everything the Desk's column offered is still reached from one of the two columns.
  - Read: account of SAL-PL-122a
  - Read: account of SAL-PL-122b
- [ ] [[d]] {after c} **Desk column from Specialist's parts.** The frame of `SpecialistColumn.razor` (the toolbar, the part for what needs the person, the counted tab strip and the panel) is defined once and used by both the Specialist's column and the Desk's column. The Desk's column draws, from the top: title and state with the About button, the Desk's toolbar, the open-item buttons, the Desk's problem, a failed read of notes and the model, and then the tabs Status and Notes. Status is the default and holds what the Desk is doing. Notes carries its count by the tab rules. The chosen tab is kept for each Desk. The Desk's column has no Work tab and no Listeners tab, and a Listeners tab can be added to the shared frame later. A Specialist's column shows what the column showed before. The step changes `layout.md`, "The right-hand column", to give the Desk's column the shape of a Specialist's, and changes the matching text of `page.md`. The tests catch these faults: a Desk's column without its problem, model or open items; unread notes counted as zero; and a Specialist's column that loses the chosen tab. One scene of `src/Salon.Mock/Scenes.cs` holds a repository with a Desk that has notes and a Specialist, and the step's report shows the Desk's column and the Specialist's column from the scene, wide and at 390 pixels.
  - Files: `src/Salon.UI/World/**`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-86w`, `SAL-PL-117g` and `SAL-PL-120c` to `SAL-PL-120h` list some of the same paths for other work: questions, a Specialist's wait, a resumed step, test time and status lines. A conflict is merged by hand.
- [ ] [[e]] {after d; gate} **Land the Desk's column.** Judge from the checks, the account and the pictures whether the Desk's column and a Specialist's column have the same shape, wide and at phone width, and whether no list is in both the Desk's column and the repository's.
  - Read: account of SAL-PL-122d
- [ ] [[f]] {after e; human} **Try both columns installed.** On the installed build, at the desk and on the phone, press the repository's name on the plane and read what waits. Then open the Desk's column.
  - Tell: Good is that one press on the name shows Waiting on you with what the left bar counts, and that the Desk's column shows only the Desk's own status and notes. Bad is a second press to reach what waits, a count on the left bar that the list does not explain, or something the Desk's column offered that neither column offers now.
