---
task: 20261217-1116-reviewed
address: SAL-TK-508
workflow: reviewed
steps: SAL-PL-43a
stopped: reviewed
started: 2026-12-17T00:17:00Z
ended: 2026-12-17T00:49:18Z
branch: sal/tk-508
base: f7e7c0072603558726f16668d97eb4e532cbe046
tokens: 588733
by-model: claude-opus-5-5=101560, claude-sonnet-5-5=385613
budget: 0
---

# Task 20261217-1116-reviewed

## Task

> Goal: the page must be usable on a phone. At 390 x 844 the navigation now stacks above the content and fills most of the upper half. Collapsed, it leaves a vertical strip of icons above the content. Read docs/salon/plans/SAL-PL-43-narrow-layout.md. This task does step a only. Full-width detail and return (step b) and reflowing tables and controls (step c) are later tasks.
>
> Wanted, at 640 px and below (the existing breakpoint; above it the desktop layout stays as it is):
> - A labelled navigation drawer replaces the stacked sidebar. All routes stay reachable: All tasks, Usage, Friction, each repository, Add repository. So do commands, the machine popup and repository actions. Waiting counts and the Missing mark stay available.
> - Escape or a press outside closes the drawer. Keyboard focus stays within it while open. On dismissal, focus returns to the control that opened it.
> - No two overlays at once: the drawer, the command bar's panel, the machine panel (a bottom sheet at this width), the Add repository dialog and the View switch.
> - Choosing a route from the drawer, and resizing across 640/641 px with the drawer open, both leave a sane page: no stuck backdrop, focus trap or unreachable content.
> - The desktop collapse preference survives narrow use and resizing. A collapsed desktop sidebar must still give a full, labelled drawer when narrow.
> - The recipient of a message is identifiable before sending, with the command bar both closed and open. Try long agent and repository names.
>
> Where to look, under src/Salon.UI:
> - Layout/MainLayout.razor: the header (brand, CommandBar, MachineBlock) and .frame with Sidebar.
> - Layout/Sidebar.razor: the `_collapsed` field is the desktop preference. On /plane a repository link moves the plane (Choose, Session.GoTo) instead of navigating, so the drawer has to close in that case too.
> - Layout/CommandBar.razor and wwwroot/bar.js: .bar-fake and .bar-to show the recipient. bar.js handles Escape for the panel.
> - Components/MachineBlock.razor: the machine panel, its backdrop and its Escape handling.
> - Components/AddRepository.razor: the dialog opened from the sidebar.
> - wwwroot/salon.css: the `max-width: 640px` blocks, including `.side` and `body:has(.world) .side { max-height: 40vh }`, and `.bar-to { max-width: 50% }`.
>
> Docs: update docs/salon/manual/page.md for the changed behaviour, record the narrow layout rule there and in docs/salon/design.md, and put design decisions in section 3 of design.md. Write user-facing labels and prose plainly. The person's words: "We especially want to avoid \"agent writing\", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse."
>
> Verify: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Use Salon.Mock scenes and add states that are missing. Inspect light and dark at 1280 x 720 and 390 x 844, and check 640 against 641. Walk the changed controls with pointer and keyboard, including opening a route and resizing with the drawer open. Run the relevant first-tier tests. Test any changed browser script through the existing browser suite. In your account, give each scene, the steps, the result, and any view you did not look at.
>
> The step's line, as the user approved it: **Navigation drawer and recipient.** In Layout/ and wwwroot/salon.css replace stacked narrow navigation with a labelled drawer. Keep the recipient identifiable before sending. Preserve access to commands, the machine popup, repository actions and all routes. Support Escape, outside press, keyboard focus within the drawer and return to the opener on dismissal. Avoid simultaneous overlays. Test opening a route and resizing with navigation open. Preserve the desktop collapse preference.
>
> This is step SAL-PL-43a of the plan in docs/salon/plans/SAL-PL-43-narrow-layout.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step a of the plan is built: at 640 px and below, the sidebar is now a labelled drawer opened by a Menu button in the header. The button shows how many tasks are waiting on you. I ticked SAL-PL-43a.  **What changed** - **Drawer:** Escape, a press outside, Close or choosing a route shuts it. Focus stays inside while it's open and goes back to Menu when you dismiss it. Widening past 640 px also shuts it. - **One overlay at a time:** this covers the drawer, the command panel, the machine sheet, the Add repository dialog and the View switch. - **Recipient:** it has its own line in the closed bar, and long names above it show in full in the open panel. - **Desktop:** the layout and the collapse preference are kept. A collapsed sidebar still opens as a full, labelled drawer on a phone. - **Docs and scene:** I updated `page.md` and `design.md`, and added a `long-recipient` mock scene.  **Tests** The first-tier run passed before the doc edits. After them, a build passed, as did a selected run including `DrawerScriptTests` (new), `BarScriptTests` and `SidebarTests`.  **What I looked at** (all in the `long-recipient` scene)  \| View \| Steps \| Result \| \|---\|---\|---\| \| `/list`, 390×844, light \| open drawer, Escape \| Drawer opened, closed and returned focus to Menu \| \| `/plane`, 390×844, dark \| Shift+Tab, Add repository, choose a repository \| Focus wrapped, only the dialog showed, and the drawer closed as the plane moved \| \| `/plane`, 390×844, dark \| open the machine panel \| It shows as a bottom sheet \| \| `/list`, 640 and 641 wide, light \| open drawer at 640 \| Drawer layout at 640, desktop layout at 641 \| \| `/list`, 1280×720, light and dark \| collapse the sidebar \| Desktop looks right, with no Menu or Close button \| \| `/list`, 390×844, dark \| open the command bar \| The long repository name shows in full \|  **Not checked** - I didn't view `/usage`, `/friction`, a repository page or a task page at phone width. - I didn't see an agent with a long name as the recipient, only a Desk in a long-named repository. - I didn't view the View switch against the other overlays, or the dialog and machine sheet in light. - Resizing with the drawer open is covered by a browser test, not by a picture. - Of the browser-tier tests, I ran only the drawer and command bar ones. - Nothing was tried on a real phone or with an on-screen keyboard.  The content is still cramped on a phone: the Desk's column covers most of the plane, and list rows wrap badly. Those belong to steps b and c. | 295573 | 5b14d507 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: long-recipient scene has no agent with a long name   `LongRecipient` in src/Salon.Mock/Scenes.cs sets a long `Title` on the `implement` step and calls `MayTalkTo` on it. The page doesn't use that title. In the scene at 390×844, opening Resumable export (PAY-TK-2) lists the agent as plain "implement". No long agent name shows anywhere, and the bar's recipient stays "Desk in payments-…". So the scene doesn't hold what its description and docs/salon/manual/page.md say it holds ("an agent with a long name that may be sent a message"). The task asked for long agent names to be tried as the recipient, with the bar both closed and open, and for missing states to be added. The author's own account says this wasn't seen. Fix: give the scene an agent whose shown name really is long (use whatever the label comes from, not `Step.Title`). Then look at the recipient with that agent selected, with the bar closed and open, at 390×844. If the closed bar's wrapping line or the panel's crumbs don't hold up, fix those too. - note: What this review looked at, and it held   Build passed. Scene long-recipient. At 390×844 light, /list: the Menu button carries the waiting count. The drawer opens over a backdrop with the full labelled sidebar: All tasks, Usage, Friction, three repositories with their counts and the Missing mark, and Add repository. Choosing Usage shuts it and goes to /usage with no backdrop left behind. Dark, at 390×844: the closed bar puts the recipient on its own line, and the open panel shows the long repository crumb in full. At 1280×720 dark, /plane with the sidebar hidden: the desktop is unchanged and has no Menu or Close button. Reading drawer.js, Sidebar.razor and bar.js: repository links on /plane are `a[href]`, so the drawer shuts when the plane moves. bar.js's Ctrl+K and '/' keys respect the drawer's aria-modal. The header is inert while the drawer is open. The machine's backdrop and the View switch close when the drawer opens. Hiding a pinned bar panel under the other overlays covers the rest of the overlay pairs. The bottom-sheet machine panel was already in salon.css before this change. - unverified: Resize across 640/641 and focus trap not run here   `DrawerScriptTests` covers focus trapping, the three ways to dismiss, following a link, widening to 641 with the drawer open, and the collapsed sidebar opening as a labelled drawer. Those tests are in the process tier and I didn't run them. The workflow's checks don't run them either. I didn't look at the Add repository dialog or the View switch at phone width. - note: Step a ticked in the plan   Apart from the long agent name in the scene, the code meets everything step a asks for, so the tick stands once that is mended. | 122310 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The review's finding is fixed, and step SAL-PL-43a is built and ticked. At 640 px and below, the sidebar is now a labelled drawer, opened by a Menu button that shows how many tasks are waiting on you.  **What changed** - **Drawer:** Escape, a press outside, Close or choosing a route shuts it. Focus stays inside while it's open and goes back to Menu when you dismiss it. Widening past 640 px also shuts it. - **One overlay at a time:** this covers the drawer, the command panel, the machine sheet, the Add repository dialog and the View switch. - **Recipient:** it has its own line in the closed bar, and long names show in full in the open panel. - **Desktop:** the layout and the collapse preference are kept. A collapsed sidebar still opens as a full, labelled drawer on a phone. - **Docs and scene:** I updated `page.md` and `design.md`, and added a `long-recipient` mock scene. - **Since the review:** the scene's long agent name never showed, because the page names a step's agent by the step's id, not its title. The scene now uses a long step id. The name holds up with the bar closed and open, so no layout change was needed.  **Tests** The build passes. The last selected run passed with every test tier included, covering the scene tests, `DrawerScriptTests` (new), `BarScriptTests` and `SidebarTests`.  **What I looked at** (all in the `long-recipient` scene unless the row says otherwise)  \| View \| Steps \| Result \| \|---\|---\|---\| \| `/list`, 390×844, light and dark \| select the long-named agent, open the command bar \| The full agent and repository names show, closed and open \| \| `/list`, 390×844, light \| open the View switch, then the drawer; open the View switch, then the command bar \| The View switch closed each time \| \| `/list`, 390×844, light \| drawer, then Add repository; Escape; open the machine panel \| Only the dialog showed; the machine panel is a bottom sheet \| \| `/list`, 390×844, light \| open drawer, Escape \| Focus returned to Menu \| \| `/plane`, 390×844, dark \| Shift+Tab, Add repository, choose a repository, open the machine panel \| Focus wrapped, the drawer closed as the plane moved, and the panel is a bottom sheet \| \| `/list`, 640 and 641 wide, light \| open drawer at 640 \| Drawer layout at 640, desktop layout at 641 \| \| `/list`, 1280×720, light and dark \| collapse the sidebar \| Desktop looks right, with no Menu or Close button \|  The rows for `/plane`, 640/641 and 1280×720 are from my first attempt. Only the mock scene's agent name has changed since.  **Not checked** - I didn't view `/usage`, `/friction`, a repository page or a task page at phone width. - I didn't view any scene other than `long-recipient`. - Resizing with the drawer open is covered by a browser test, not by a picture. - Of the browser-tier tests, I ran only the drawer and command bar ones. - Nothing was tried on a real phone or with an on-screen keyboard.  **Left for later steps** - With the long agent selected, one command chip in the open panel is cut off beside the Pin button (SAL-PL-43c). - Lists still wrap badly on a phone, and the Desk's column covers most of the plane (SAL-PL-43b and c). | 90040 | 6ca8bc85 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Long agent name now shows as the recipient   Last review's to-fix is mended. LongRecipient in src/Salon.Mock/Scenes.cs now renames the implement step's id to `implement-reconciliation-adapters-and-provider-contract-tests`, because the page names an agent by its step id. It updates review's Verifies/Inputs and the loops to match. Build passed. Scene long-recipient at 390×844, light, /list: I opened Resumable export and selected the agent row. The agent row wraps its full name. The closed bar reads "To implement-reconciliation-adapters-and-provider-contract-tests in payments-reconciliation-service-and-provider-adapters" in full over three lines, above the Message field. Open, the panel's crumbs show repository / Resumable export / the agent name in bold, all in full. The scene's description and page.md now match what the scene holds. - note: Browser-tier drawer and bar tests run and pass   Last review left these unverified. This time I ran DrawerScriptTests and BarScriptTests with every tier: 47 passed. They cover the focus trap, Escape, outside press, Close, following a link, widening to 641 with the drawer open, and a collapsed sidebar opening as a labelled drawer. - follow-up: Command chip cut off beside Pin in open panel   At 390 px with the long agent selected, the open panel's last command chip (after /view) is clipped by the Pin button. The author's account puts this in SAL-PL-43c (reflowing controls), and it belongs there. - unverified: Not re-looked at this round   Since the last review, only the mock scene changed. So this time I didn't look at dark mode, 1280×720, 640 against 641, the Add repository dialog or the View switch at phone width. The last review looked at dark 390 and desktop 1280 and found them sound. | 80810 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,209 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,209 tests passed

## Tool calls

- implement attempt 1: `read_file` 52, `search_files` 50, `list_files` 4, `build` 5, `look` 11, `test` 6, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 18, `search_files` 2, `build` 1, `look` 8
- implement attempt 2: `search_files` 19, `read_file` 19, `build` 1, `look` 8, `test` 1
- review attempt 2: `read_file` 10, `search_files` 5, `build` 1, `look` 8, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 90040 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Long agent name now shows as the recipient   Last review's to-fix is mended. LongRecipient in src/Salon.Mock/Scenes.cs now renames the implement step's id to `implement-reconciliation-adapters-and-provider-contract-tests`, because the page names an agent by its step id. It updates review's Verifies/Inputs and the loops to match. Build passed. Scene long-recipient at 390×844, light, /list: I opened Resumable export and selected the agent row. The agent row wraps its full name. The closed bar reads "To implement-reconciliation-adapters-and-provider-contract-tests in payments-reconciliation-service-and-provider-adapters" in full over three lines, above the Message field. Open, the panel's crumbs show repository / Resumable export / the agent name in bold, all in full. The scene's description and page.md now match what the scene holds. - note: Browser-tier drawer and bar tests run and pass   Last review left these unverified. This time I ran DrawerScriptTests and BarScriptTests with every tier: 47 passed. They cover the focus trap, Escape, outside press, Close, following a link, widening to 641 with the drawer open, and a collapsed sidebar opening as a labelled drawer. - follow-up: Command chip cut off beside Pin in open panel   At 390 px with the long agent selected, the open panel's last command chip (after /view) is clipped by the Pin button. The author's account puts this in SAL-PL-43c (reflowing controls), and it belongs there. - unverified: Not re-looked at this round   Since the last review, only the mock scene changed. So this time I didn't look at dark mode, 1280×720, 640 against 641, the Add repository dialog or the View switch at phone width. The last review looked at dark 390 and desktop 1280 and found them sound."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AddRepository.razor`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/Layout/MainLayout.razor`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/wwwroot/drawer.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/DrawerScriptTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/SidebarTests.cs`
