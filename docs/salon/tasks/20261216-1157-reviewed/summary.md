---
task: 20261216-1157-reviewed
address: SAL-TK-464
workflow: reviewed
steps: SAL-PL-39a
stopped: reviewed
started: 2026-12-16T00:57:39Z
ended: 2026-12-16T01:05:04Z
branch: sal/tk-464
base: bb4ce8dd75be34918995cd0a5c360a8ebd18431c
tokens: 174438
by-model: claude-opus-5-5=44092, claude-sonnet-5-5=86254
budget: 0
---

# Task 20261216-1157-reviewed

## Task

> Make the build number read the same, and the header lie the same, whether the left bar is open or collapsed, and separate the three view links from the repository list.
>
> 1. `src/Salon.UI/Layout/Sidebar.razor`: add a separator element (`role="separator"`, or an `<hr>`) inside `<nav class="side-nav">`, between the Friction link and the `Repositories` heading. It shows both open and collapsed. The heading is hidden when collapsed (`.side.collapsed .side-heading`), so the separator must not use a class that rule hides. Style it in `src/Salon.UI/wwwroot/salon.css`.
>
> 2. `src/Salon.UI/wwwroot/salon.css`, the build number:
>    - Remove `body:has(.side.collapsed) .build` (about line 120) and its comment.
>    - Remove the narrow-window rule `.build, body:has(.side.collapsed) .build { ... }` (about line 678).
>    - `.build` keeps one place and size in the header, beside the brand in `.name`.
>    - Also remove `body:has(.side.collapsed) .top { --beside: 3.4rem; }` (about line 114) and its comment. It moves the command bar when the bar is collapsed, so the header would not be laid out the same. Check the first grid column of `.top` still fits brand and build, and that below 640px the header still leaves the command bar usable without the absolute placing.
>
> 3. Change `src/Salon.UI/Layout/MainLayout.razor` only where the header needs it. Leave `MachineBlock` where it is; a later step moves it.
>
> 4. Docs: in `docs/salon/manual/page.md`, update where it describes the left bar (if it says nothing about the bar or the build number, add nothing beyond what a reader needs). In `docs/salon/design.md`, update where it says where the build number is; search first, and change nothing there if it does not say.
>
> Tests (first tier):
> - A page test that renders `MainLayout` with the left bar open and then collapsed (the toggle's aria-label is "Hide sidebar") and compares the header: the build number is still shown and the command bar is placed the same. bUnit applies no CSS, so also hold the stylesheet: no `body:has(.side.collapsed)` rule changes `.top` or `.build` (see how `tests/Salon.UI.Tests/MainLayoutTests.cs` reads `salon.css` with `Sources.Wwwroot`).
> - The separator is present with the bar open and collapsed, between Friction and the repositories (`tests/Salon.UI.Tests/SidebarTests.cs`).
>
> Then build, and use `look` on the `plans` and `quiet-task` scenes of `src/Salon.Mock/Scenes.cs` with the bar open and collapsed (press "Hide sidebar"), in light, dark and below 640px. Say in your account what you saw.
>
> The step's line, as the user approved it: **Left bar: build number and separator.** In `src/Salon.UI/Layout/Sidebar.razor`, a separator element between the Friction link and the Repositories heading, drawn open and collapsed. In `src/Salon.UI/wwwroot/salon.css`, the rules `body:has(.side.collapsed) .build` and the narrow-window rule near line 672 that places `.build` differently are removed, and `.build` has one place and size in the header, so that the build number reads the same and the command bar and top toolbar are laid out the same with the bar open or collapsed. `Layout/MainLayout.razor` is changed only where the header needs it. The step updates `docs/salon/manual/page.md` where it describes the bar, and `docs/salon/design.md` where it says where the build number is. Looked at in the `plans` and `quiet-task` scenes with the bar open and collapsed, in light, dark and below 640px. Tests catch a collapsed bar that hides the build number or changes where the header places the command bar (a page test that renders `MainLayout` with and without the bar collapsed and compares the header), and a separator missing from the open or collapsed bar.
>
> This is step SAL-PL-39a of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The work is built, the selected tests pass and SAL-PL-39a is ticked, so I'm writing up my final account now.  **SAL-PL-39a is done.** The build number and header now read the same with the left bar open or collapsed, and a line separates the three view links from the repository list.  **Changes** - **Separator:** `Sidebar.razor` has an `<hr class="side-separator">` between Friction and the `Repositories` heading. I reduced the heading's top margin to suit it. - **Header:** I removed the three rules in `salon.css` that moved `.build` or the command bar when the left bar was collapsed or the window narrow. `MainLayout.razor` needed no change. - **Narrow windows:** below 640px the command bar now sits on its own line under the name and build. On the same row at 390px it was squeezed to "No … / for…". This makes the header a little taller there. - **Docs:** `docs/salon/manual/page.md` has one new bullet about the header. `docs/salon/design.md` doesn't say where the build number is, so I left it alone. - **Tests:** one checks that collapsing the bar leaves the header's markup unchanged and that no stylesheet rule for the collapsed bar targets the header. The other checks that the separator is there, open and collapsed.  **What I saw with `look`** - **Wide, light (`plans`) and dark (`quiet-task`):** brand, build number and command bar were in the same places open and collapsed, and the separator showed in both. - **390px, light (`plans`) and dark (`quiet-task`):** the build number read in full beside the brand, and the command bar had the full width. In `quiet-task` dark, its panel also opened properly.  The build passed, and the UI tests I selected by name passed. I didn't run the whole suite or the process tier. | 86254 | 7a0033de |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Header and separator look right open and collapsed   I built the change and looked at it. In `plans` (light, 1440px) the brand, the build `dev 7a0033dec1c5` and the command bar were in the same places with the bar open and collapsed, and the separator showed in both. In `quiet-task` (dark, 390px) the name and build stayed on one line, the command bar took a full-width line under them in both states, and the separator showed in the collapsed column too. The CSS has no `:has(.side.collapsed)` rule left. `--beside` is now a constant 17rem, so the first column is 15.25rem, which fits the brand and the build. - note: The markup half of the header test is weak alone   In `Collapsing_the_sidebar_leaves_the_header_as_it_was` (tests/Salon.UI.Tests/MainLayoutTests.cs), `MainLayout`'s header markup does not depend on the sidebar at all, so the `OuterHtml` comparison would pass whatever the CSS did. The stylesheet assertion in the same test is what catches the regression. The task asked for both, and the test's own comment says so, so I accept it. - note: design.md left alone, rightly   `docs/salon/design.md` does not say where the build number is (I searched for build, sidebar and left bar), so leaving it unchanged follows the brief. The page.md bullet says what a reader needs. | 88184 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,766 tests passed

## Tool calls

- implement attempt 1: `build` 3, `look` 5, `test` 2, `plan_step` 1
- review attempt 1: `build` 1, `look` 2

## Friction

- review finding: review attempt 1: passed with findings: "- note: Header and separator look right open and collapsed   I built the change and looked at it. In `plans` (light, 1440px) the brand, the build `dev 7a0033dec1c5` and the command bar were in the same places with the bar open and collapsed, and the separator showed in both. In `quiet-task` (dark, 390px) the name and build stayed on one line, the command bar took a full-width line under them in both states, and the separator showed in the collapsed column too. The CSS has no `:has(.side.collapsed)` rule left. `--beside` is now a constant 17rem, so the first column is 15.25rem, which fits the brand and the build. - note: The markup half of the header test is weak alone   In `Collapsing_the_sidebar_leaves_the_header_as_it_was` (tests/Salon.UI.Tests/MainLayoutTests.cs), `MainLayout`'s header markup does not depend on the sidebar at all, so the `OuterHtml` comparison would pass whatever the CSS did. The stylesheet assertion in the same test is what catches the regression. The task asked for both, and the test's own comment says so, so I accept it. - note: design.md left alone, rightly   `docs/salon/design.md` does not say where the build number is (I searched for build, sidebar and left bar), so leaving it unchanged follows the brief. The page.md bullet says what a reader needs."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/MainLayoutTests.cs`
- `tests/Salon.UI.Tests/SidebarTests.cs`
