# The plane opens in view, finished tasks open at once, and two signs are put right

A review of the running page on 2026-12-23, build 122afc55afe5, found four faults that mislead or stop the reader. This plan mends the four and nothing else the review found.

Request (2026-12-23): "Can we do a visual UX review of the current build", and "Yes please" to a plan of the first four findings.

Display title: Plane framing and slow finished tasks

Territory: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md

## What was seen

- **The plane opens off-centre.** With a plan selected, pressing Usage and then All tasks opens the plane with most of the `salon` circle outside the view. A reload of `/plane` after a plan was selected does the same. Closing the selection does not. Seen at 1440 × 900 and 1280 × 720.
- **A finished task opens slowly.** The server took 10.1 to 13.1 seconds to answer for the merged SAL-TK-724 in six tries, and under 0.1 seconds for the repository's list asked for at the same moment. The running SAL-TK-726 took 4 milliseconds, in one try. In the browser the transcript of SAL-TK-724 came after 16 and 19 seconds. Its log is 97 KB.
- **Counts that cannot be read in dark.** The counts of what waits on the person, in the sidebar, are white on `#ffa94d`: a contrast of 1.9, where the page's own rule is 4.5. The initial on the icon of `project-nova` measured 3.65 in both schemes.
- **A plan that waits on the person has the Stalled sign.** SAL-PL-67 shows two upright bars beside "Your step f is next". The plane's key gives two bars as "Stalled: nothing is driving it".

## What is there already

- `start` in `src/Salon.UI/wwwroot/plane.js` keeps the view and the box it was fitted to in the browser's session, under `salon.plane.view` and `salon.plane.view.fitted`. Neither says which scene it is of. With nothing selected, `Plane.razor` gives no `show`, so the kept box of a plan's scene is fitted to the top.
- `FolderTaskFeed.WholeAsync` (`src/Salon.Host/FolderTaskFeed.cs`) takes `_gate` only to look up the repository's `RepositoryTasks`. `Refresh` holds `_gate` while it reads every listed repository. `ReadWhole` runs outside `_gate`, keeps the last four tasks read and has a lock of its own. The page asks twice, once as the server draws it and once as it goes live.
- That the wait is for `_gate` is inferred from the code and the times above. It has not been profiled. `FolderTaskFeed.LastTimes` holds how long the last refresh took.
- `.count.waiting-on-you` and `.repo-icon` in `src/Salon.UI/wwwroot/salon.css` write `#fff`. `LayerTests` holds the contrast of a state's colour on each layer, and of a badge's text on its tint, but not of text on a filled state colour.
- `PlanDoingLine.Sign` draws two bars for every `PlanDoingKind.Stopped`, which means "goes on once someone acts". The sign for "Waiting on you" is in `PlaneIcons`, inside `src/Salon.UI/Plane/`.

## The author's choices

- **A kept view belongs to one scene.** It is used only where the same scene opens again. Otherwise the scene is fitted as if no view had been kept.
- **The whole-task read stops waiting; the refresh is not made faster.** SAL-PL-69, not yet approved, measures the refresh and makes it cheaper. `SAL-PL-70b` only stops an opened task from waiting for one.
- **Order with other plans.** SAL-PL-69 says that its step `SAL-PL-69b` is to wait on this plan's change to `FolderTaskFeed.cs`, which is `SAL-PL-70b`. That wait is written in SAL-PL-69, not here. `SAL-PL-68d` also changes `salon.css` and `page.md`, in other rules and bullets than this plan, so no step here waits on it.
- **Dark text on the light state colours of dark mode**, rather than darker state colours, which would change every badge and mark.

## Open

- The other findings of the review are not in this plan: repeated badges, the previews in Records, the unlabelled weighted totals in Budget, names crossed by links on the plane, the main buttons, stray text, the unfolded finished tasks and the loop label in Workflow.

## Steps

<<<<<<< 4109e446fdbfd645e7c0bcd4e85fc90bf2e476fa
- [ ] [[a]] **Plane view kept for its own scene.** `src/Salon.UI/Plane/Plane.razor` tells `plane.js` which scene opens, and `plane.js` keeps that scene's name with the view and with the box it was fitted to, also after a passage from one scene to another. A kept view or box of another scene is not used. A view kept by an earlier build, which names no scene, is not used either. What holds today stays: a reload of the same scene gives back the user's zoom and place, or fits the view again where the page chose it. Tests in `tests/Salon.Engine.Tests/Scripts/`, in the process tier because only a browser runs the script: the top opens fitted after a plan's scene was left; the same scene opens where the user had panned it. The step runs these tests itself, since no check of a task runs that tier. Updates "The plane follows its size" in `docs/salon/manual/page.md`.
- [ ] [[b]] **Finished task opens during a refresh.** In `src/Salon.Host/FolderTaskFeed.cs`, `WholeAsync` finds the repository's tasks without `_gate`, as `Archive` finds its archive through the snapshot. A test in the first tier, in `tests/Salon.Host.Tests/`, holds a refresh part way and shows that a merged task's whole view is given before the refresh ends. The step adds no timing to the refresh, which is the work of `SAL-PL-69b`. The step's last message gives the time to open a merged task before and after, or says that it was not measured. Updates `docs/salon/manual/architecture.md` where it says how a finished task is read again.
- [x] [[c]] {by SAL-TK-736; small} **Counts readable in dark mode.** `src/Salon.UI/wwwroot/salon.css` has a variable for text on a filled state colour, set once for light and once for dark, and `.count.waiting-on-you` uses it. The initial on a repository's icon reads at 4.5 or more on every hue a repository can be given, in both schemes. `tests/Salon.UI.Tests/LayerTests.cs` holds both at 4.5, in light and in dark. `docs/salon/styles/visual.md` gains the rule under "Layers": text on a filled state colour reads at 4.5 or more in both schemes.
=======
- [x] [[a]] {by SAL-TK-734} **Plane view kept for its own scene.** `src/Salon.UI/Plane/Plane.razor` tells `plane.js` which scene opens, and `plane.js` keeps that scene's name with the view and with the box it was fitted to, also after a passage from one scene to another. A kept view or box of another scene is not used. A view kept by an earlier build, which names no scene, is not used either. What holds today stays: a reload of the same scene gives back the user's zoom and place, or fits the view again where the page chose it. Tests in `tests/Salon.Engine.Tests/Scripts/`, in the process tier because only a browser runs the script: the top opens fitted after a plan's scene was left; the same scene opens where the user had panned it. The step runs these tests itself, since no check of a task runs that tier. Updates "The plane follows its size" in `docs/salon/manual/page.md`.
- [x] [[b]] {by SAL-TK-735} **Finished task opens during a refresh.** In `src/Salon.Host/FolderTaskFeed.cs`, `WholeAsync` finds the repository's tasks without `_gate`, as `Archive` finds its archive through the snapshot. A test in the first tier, in `tests/Salon.Host.Tests/`, holds a refresh part way and shows that a merged task's whole view is given before the refresh ends. The step adds no timing to the refresh, which is the work of `SAL-PL-69b`. The step's last message gives the time to open a merged task before and after, or says that it was not measured. Updates `docs/salon/manual/architecture.md` where it says how a finished task is read again.
- [ ] [[c]] {small} **Counts readable in dark mode.** `src/Salon.UI/wwwroot/salon.css` has a variable for text on a filled state colour, set once for light and once for dark, and `.count.waiting-on-you` uses it. The initial on a repository's icon reads at 4.5 or more on every hue a repository can be given, in both schemes. `tests/Salon.UI.Tests/LayerTests.cs` holds both at 4.5, in light and in dark. `docs/salon/styles/visual.md` gains the rule under "Layers": text on a filled state colour reads at 4.5 or more in both schemes.
>>>>>>> a4de6cf74fcc18d5f77e556b253a5489112ef9aa
- [ ] [[d]] {after c; small} **Waiting sign on a stopped plan.** `src/Salon.UI/Components/PlanDoingLine.razor` draws the "Waiting on you" sign for `PlanDoingKind.Stopped`, the same shape as on the plane. Before changing it, the step reads each cause of `Stopped` in `src/Salon.Core/PlanDoing.cs`. A cause that is not the person's to act on is named in the step's last message and keeps its sign. The shape is written in one place, and nothing outside `src/Salon.UI/Plane/` comes to know where anything is drawn. The step looks at the `quiet-plans` scene in light and in dark.
- [ ] [[e]] {after a, b, d; gate} **Review faults mended.** The plane opens in view, a finished task opens while the server reads, the waiting counts can be read in dark mode, and a plan that waits on the person says so by its sign.
  - Read: account of SAL-PL-70a
  - Read: account of SAL-PL-70b
  - Read: account of SAL-PL-70d
