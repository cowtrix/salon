---
task: 20261228-1250-reviewed
address: SAL-TK-1079
workflow: reviewed
steps: SAL-PL-79x
stopped: reviewed
started: 2026-12-28T01:51:30Z
ended: 2026-12-28T02:59:26Z
branch: sal/tk-1079
base: 62c08adbd94c03fabbd5b958b4b48867baddbe5a
tokens: 143274
by-model: claude-opus-5-6=43900, claude-sonnet-5-6=55474
budget: 0
---

# Task 20261228-1250-reviewed

## Task

> The three PNGs are on the plan's branch in `src/Salon.UI/wwwroot/icons/`. You need no route for them: static files there are served by the mapping that serves `icons/salon.svg`.
>
> Where to change what:
> - `src/Salon.UI/wwwroot/salon.webmanifest`: leave the SVG's entry as it is. Add three entries of type `image/png`: the 192 (`192x192`), the 512 (`512x512`), and the 512 again with `"purpose": "maskable"`. The first two need no `purpose`. `src` is relative, as the SVG's is.
> - `src/Salon.Host/Components/App.razor`: put the `apple-touch-icon` link beside the manifest's link, with a plain `href` and not `@Assets[...]`. The comment above the manifest's link then holds for both links; word it so.
> - `src/Salon.Host/ReachSignIn.cs`: `OpenFiles` is the whole list of what an unpaired device gets. Add the three paths by name, with no pattern or folder.
> - `src/Salon.UI/wwwroot/worker.js`: the `icon` in the `push` handler.
> - `docs/salon/manual/page.md`, the item "A phone can add salon to its home screen.": its last sentence, "The three files keep their names, with no fingerprint.", does not say which three, and `install.js`, named in the same item, does have a fingerprint. Name the files that keep their names: the manifest, the icons and `worker.js`. Say there too that the PNGs are made by hand from `salon.svg`.
> - `docs/salon/manual/server.md`, under "What the reach port does:", the item "A device that is not paired gets...": it says "the three files" and "its icon". Change that item only. Another task may be changing the list on notices in the same document.
>
> Tests:
> - `tests/Salon.Host.Tests/ReachHostTests.cs`, `A_device_that_is_not_paired_gets_the_pairing_page_and_nothing_else`: its last loop asks for the home-screen files without a cookie, each also with a range past the end. Extend it to the icons. A device that is refused gets a redirect to `/pair`, so test for status 200 and, for the PNGs, the content type `image/png`.
> - The icons to ask for must be read from where they are named, not from a second list written in the test: each `src` in the manifest as served, the `apple-touch-icon` link in the head of a page as served, and the `icon` path in `worker.js` as served. Resolve a manifest's `src` against the manifest's address. Assert that each source named at least one icon, so that a pattern that stops matching fails the test. The head is the page's own, which an unpaired device does not get: read it as a paired device or on the machine's own port, then ask for its icon as an unpaired device. `ReachHostTests.cs` has both ways (`AskAsync`, `EnterAsync`, `Store.Pair()`).
> - `tests/Salon.Host.Tests/PublishedBuildTests.cs`: the loop over `salon.webmanifest`, `icons/salon.svg` and `worker.js` asks an installed build for these files by their lasting names. Add the three PNGs there.
>
> The step's line, as the user approved it: **PNG icons for the home screen.** Salon names and serves three PNG icons that are already committed on the repository's branch at 3c591106e: `salon-180.png`, `salon-192.png` and `salon-512.png` in `src/Salon.UI/wwwroot/icons/`. The files are used as they are: the task does not change or make them, and adds no code that draws an icon. If one of them is not in the task's worktree, the task stops and says so. - The manifest names the 192 and the 512, names the 512 again as maskable, and keeps the SVG. - The page's head names the 180 as `apple-touch-icon`, by its lasting name. - An unpaired device is given the three as it is given the SVG, and nothing else is opened to it. - A notice in `worker.js` has the 192 as its icon, because some phones show no SVG there. - `page.md` says plainly which files keep their names with no fingerprint, and says that the PNGs are made by hand from `salon.svg` and are to be made again if it changes. `server.md` names the PNGs among what an unpaired device gets. - Tests: an icon that the manifest, the head or a notice names and the server does not give; an unpaired device refused one of them. No test of how the picture looks. - The wait on SAL-TK-1074 is for the branch alone: its merge is on the repository's branch and not on the plan's, so the plan's branch takes the repository's branch in, with the PNGs, before this step starts.
>
> This is step SAL-PL-79x of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-79x is done: salon now names and serves the three PNG icons, and an unpaired device can fetch them. The build passed. `ReachHostTests`, `PublishedBuildTests` and `NoticeScriptTests` all passed with no tier filter (43 tests, none failed or skipped), including the published build.  - **Manifest:** `salon.webmanifest` names the 192, the 512 and the 512 again as maskable, and keeps the SVG. - **Page head:** `App.razor` links the 180 as `apple-touch-icon`, by its plain lasting name. - **Unpaired devices:** `ReachSignIn.OpenFiles` adds the three paths by name, and nothing else. - **Notices:** `worker.js` uses the 192 as its icon. - **Manual:** `page.md` names which files keep their names and says the PNGs are made by hand from `salon.svg`. `server.md` lists the PNGs among what an unpaired device gets. - **Tests:** the reach test now reads each icon from the manifest, the page head and `worker.js` as served, then asks for it unpaired. It fails if any of those three sources names no icon. The published-build test asks for the three PNGs too.  I ticked SAL-PL-79x in the plan. I changed only files the plan lists for this step and added no package or project reference. The PNGs were already in the worktree and are unchanged.  **Not verified:** I haven't tried the icons on a real phone. On a paired phone, add salon to the home screen and have a notice arrive; both should show salon's mark. If you have both an iPhone and an Android phone, try each. | 55474 | 55365812 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Icons and notice not seen on a real phone   No tool here reaches a phone. On a paired iPhone and a paired Android phone, add salon to the home screen: each should show salon's mark, and Android's rounded or circular crop should not cut into it (the 512 is named as maskable). Then let a notice arrive on Android: it should show the mark from salon-192.png. A phone that already has salon on its home screen may keep the old icon until it is removed and added again. - unverified: Pixel sizes of the PNGs not measured   The manifest declares 192x192 and 512x512, and the manual says 180, 192 and 512. I took these from the file names and the task: my tools do not read a PNG. The tests show only that the server gives the three files, as image/png. Open the properties of the three files in src/Salon.UI/wwwroot/icons/: each should be square and of the size in its name. | 87800 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,399 tests passed

## Tool calls

- implement attempt 1: `list_files` 1, `read_file` 8, `search_files` 3, `build` 3, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 4, `list_files` 1, `test` 4, 1 refused

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 53 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 1: passed with findings: "- unverified: Icons and notice not seen on a real phone   No tool here reaches a phone. On a paired iPhone and a paired Android phone, add salon to the home screen: each should show salon's mark, and Android's rounded or circular crop should not cut into it (the 512 is named as maskable). Then let a notice arrive on Android: it should show the mark from salon-192.png. A phone that already has salon on its home screen may keep the old icon until it is removed and added again. - unverified: Pixel sizes of the PNGs not measured   The manifest declares 192x192 and 512x512, and the manual says 180, 192 and 512. I took these from the file names and the task: my tools do not read a PNG. The tests show only that the server gives the three files, as image/png. Open the properties of the three files in src/Salon.UI/wwwroot/icons/: each should be square and of the size in its name."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Host/Components/App.razor`
- `src/Salon.Host/ReachSignIn.cs`
- `src/Salon.UI/wwwroot/salon.webmanifest`
- `src/Salon.UI/wwwroot/worker.js`
- `tests/Salon.Host.Tests/PublishedBuildTests.cs`
- `tests/Salon.Host.Tests/ReachHostTests.cs`
