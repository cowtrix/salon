---
task: 20261227-2106-reviewed
address: SAL-TK-1042
workflow: reviewed
steps: SAL-PL-79j
stopped: reviewed
started: 2026-12-27T10:06:47Z
ended: 2026-12-27T10:58:18Z
branch: sal/tk-1042
base: 22b2e01cc47527c31c91dcf143585430e505c49c
tokens: 324635
by-model: claude-opus-5-6=50044, claude-sonnet-5-6=224547
budget: 0
---

# Task 20261227-2106-reviewed

## Task

> Where to start, read on the plan's branch at 22b2e01c. Nothing below was run.
>
> **The page**
> - `src/Salon.Host/Components/App.razor`: the head and the scripts of every page of salon's. The server on 5140, the reach port and `serve --mock` all draw it, so the manifest is named and the worker registered on all three.
> - `src/Salon.Host/Components/PairPage.razor`: the pairing page. It has no script by design, and it stays without one.
>
> **The scope is the hard part**
> - `HostApp.Build` in `src/Salon.Host/HostApp.cs` serves the files of `src/Salon.UI/wwwroot` through `MapStaticAssets`, under `_content/Salon.UI/`. A worker served from there may not claim `/` unless its answer carries `Service-Worker-Allowed: /`, or it is served from the root instead. Choose either and say why in the account.
> - `@Assets[...]` gives a file a name with a fingerprint, which changes with its content. The worker needs one lasting address, and so does whatever the sign-in lets through by name.
> - `AssetManifest()` in the same file picks another list of files in a published build. What you add must be served there too; `tests/Salon.Host.Tests/PublishedBuildTests.cs` is the test of that build.
>
> **The unpaired device**
> - `ReachSignIn.Invoke` in `src/Salon.Host/ReachSignIn.cs`: this is where an unpaired device is let have `/pair` and `salon.css`, and is sent to `/pair` for any other address. It is not in the step's list of files, and the change is needed there. Follow how `salon.css` is done: an exact path, only for a reading request, with the file's endpoint called directly. The comment there gives the reason: a request that goes further can be answered with a page that lists the repositories.
> - A browser may ask for a manifest and its icons without the cookie, so do not count on a paired device being recognised for them.
> - `tests/Salon.Host.Tests/ReachHostTests.cs`, `A_device_that_is_not_paired_gets_the_pairing_page_and_nothing_else`: add the new files here, with the same check of a `Range` past the end that `salon.css` has, and keep its list of refused addresses (`plane.js` and `blazor.web.js` among them).
>
> **The worker**
> - It takes no push yet: that is a later step. It needs no handler of `fetch`, and without one it can keep no page and stand in front of no request. The page's own handling of a lost connection (`src/Salon.UI/wwwroot/lost.js`) must go on working as it does.
> - A browser with no service workers, or a registration that fails, must leave the page as it is and throw nothing: `ScriptFixture` fails a test on any error the page throws or writes to its console, and `LostLinkTests` cuts the connection under a loaded page.
>
> **The manifest and icons**
> - Opened from the home screen, salon starts at `/` in a window of its own. An unpaired device is led from there to `/pair` as now.
> - Phones differ in which icon formats they take for the home screen. Check in the platforms' documentation, if you have a way to read it, whether PNG files are needed beside an SVG; otherwise say in the account that it was not checked. Say how any PNG was made. If you cannot make one, report that rather than leaving it out silently.
> - The manifest's content type is to be that of a web app manifest; check what the server really sends.
>
> **Tests to copy**
> - The script test: `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs` with `MockPageServer.cs`, which run the built `salon serve --mock` in a real browser. Do not use `ScriptFixture.RunAsync` for this one: it serves `wwwroot` at the root itself, so a worker there would get the scope `/` whatever the server does. Assert the scope of the registration that becomes ready, not only that a call to register was made.
> - `tests/Salon.Host.Tests/HostTests.cs`, `The_stylesheet_and_the_script_the_page_names_are_served_with_content`: the pattern for a file the page names being served, for the manifest and each icon it names.
>
> **Documents**
> - `docs/salon/manual/server.md`, "Reach from away", under "What the reach port does": the line that begins "A device that is not paired gets the pairing page at `/pair` and its stylesheet, and nothing else".
> - `docs/salon/manual/page.md`: the opening list of points, where the render mode, the scripts in `Salon.UI/wwwroot` and the pairing page are described.
>
> **Done** when the browser test shows the worker ready with the whole page as its scope, an unpaired device gets the new files and nothing else new, and both documents say so. Whether a real phone installs it is not known from this work; say so in the account.
>
> The step's line, as the user approved it: **Salon installs as a phone web app.** The page names a web app manifest with icons and registers a service worker whose scope is `/`, so that a phone adds salon to the home screen and the worker can later take a push. The reach port serves the manifest, the icons and the worker to a device that is not paired, and nothing else more than `SAL-PL-79c` set. The service worker keeps no copy of any page. The step updates `docs/salon/manual/page.md`, and in `docs/salon/manual/server.md` adds the three files to what an unpaired device gets. A script test is to catch a worker that does not register for the whole page, which a person would meet as notices that never arrive.
>
> This is step SAL-PL-79j of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-79j` is built: the page now names a web app manifest and icon, and registers a service worker for the whole page (`/`). No real phone has tried it, so whether one installs it is not known.  **What changed** - **New files** in `src/Salon.UI/wwwroot`: `salon.webmanifest`, `icons/salon.svg` (two rings, like the Desk's mark), `worker.js` and `install.js`, which registers the worker. - **Page:** `App.razor` links the manifest and loads `install.js`. `PairPage.razor` is unchanged. - **Scope:** I kept the worker under `_content/Salon.UI/` and added `Service-Worker-Allowed: /` to its answer in `HostApp.cs`. The published build and the sign-in already handle files there, so serving it from the root would have needed a second way of serving files. - **Unpaired devices:** they now also get the manifest, the icon and the worker, by exact path and only for reading requests. `install.js` is still refused. - **Documents:** `server.md` and `page.md` say so, and `SAL-PL-79j` is ticked.  **Files outside the step's list** - `src/Salon.Host/ReachSignIn.cs`: it is where an unpaired device is let have a file. - `tests/Salon.Host.Tests/ReachHostTests.cs`: checks what an unpaired device gets. - `tests/Salon.Host.Tests/PublishedBuildTests.cs`: checks that a published build serves the new files.  **Checked** - The build passes. - `HostTests`, `ReachHostTests`, `MockPageTests`, `LostLinkTests`, `ChatPageTests` and `PublishedBuildTests` pass, including their slow and process-starting tests. I did not run the rest of the tests; the `check` step runs the first tier. - The new browser test fails when the header is removed, and passes with it. - The server sends the manifest as `application/manifest+json`.  **Not done or not verified** - **No PNG icons.** My tools write only text files, so I could not make one. - **Whether PNGs are needed** was not checked against the platforms' documentation, as I had no way to read it. From memory, an iPhone does not take an SVG for its home screen icon, so it would probably show a letter or screenshot instead. - **On a real phone:** turn reach on, open the outside address, pair, and add salon to the home screen. It should show the two-ring icon and open at `/` in its own window. It may ask you to pair again there, if the installed app does not share the browser's cookies. | 224547 | b30e51ba |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: iPhone home screen icon needs a PNG   `salon.webmanifest` names one icon, an SVG, and `App.razor` has no `apple-touch-icon`. The author could write only text files, and said so, as the task asked. From memory, not checked in Apple's documentation: iOS takes no SVG for a home screen icon and shows a screenshot or a letter instead. Someone who can make image files should add a 180 px PNG as `apple-touch-icon`, and 192 px and 512 px PNGs to the manifest. Each new file must also be added to `OpenFiles` in `src/Salon.Host/ReachSignIn.cs` and to the lists in `ReachHostTests` and `PublishedBuildTests`, or an unpaired device is sent to `/pair` for it. - follow-up: page.md: "The three files" follows four named files   In `docs/salon/manual/page.md`, the point "A phone can add salon to its home screen" names `salon.webmanifest`, `icons/salon.svg`, `install.js` and `worker.js`, then ends "The three files keep their names, with no fingerprint". `install.js` is the one that does have a fingerprint: `App.razor` loads it through `@Assets`. Better: "The manifest, the icon and the worker keep their names, with no fingerprint, since the sign-in lets them through by name." - unverified: No real phone has installed salon   No tool here reaches a phone. To check: turn reach on, open the outside address on an Android phone and on an iPhone, pair, and add salon to the home screen. Expect it to open at `/` in a window of its own, with the two-ring icon on Android. On the iPhone the icon may be a screenshot or a letter (see the PNG finding), and the installed app may ask to be paired again if it does not share the browser's cookies. | 100088 |  |

## Stopped attempts

- implement attempt 1: began anew

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,938 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `list_files` 3, `search_files` 19, `build` 4, `test` 3, `look` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 3, `build` 1, `test` 1, `look` 1

## Budget

- stopped at the budget of plan SAL-PL-79: 8823003 of 8461217 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- stopped: stopped at the budget of plan SAL-PL-79
- waited: the budget stop stood 2 min until it was acted on
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: iPhone home screen icon needs a PNG   `salon.webmanifest` names one icon, an SVG, and `App.razor` has no `apple-touch-icon`. The author could write only text files, and said so, as the task asked. From memory, not checked in Apple's documentation: iOS takes no SVG for a home screen icon and shows a screenshot or a letter instead. Someone who can make image files should add a 180 px PNG as `apple-touch-icon`, and 192 px and 512 px PNGs to the manifest. Each new file must also be added to `OpenFiles` in `src/Salon.Host/ReachSignIn.cs` and to the lists in `ReachHostTests` and `PublishedBuildTests`, or an unpaired device is sent to `/pair` for it. - follow-up: page.md: "The three files" follows four named files   In `docs/salon/manual/page.md`, the point "A phone can add salon to its home screen" names `salon.webmanifest`, `icons/salon.svg`, `install.js` and `worker.js`, then ends "The three files keep their names, with no fingerprint". `install.js` is the one that does have a fingerprint: `App.razor` loads it through `@Assets`. Better: "The manifest, the icon and the worker keep their names, with no fingerprint, since the sign-in lets them through by name." - unverified: No real phone has installed salon   No tool here reaches a phone. To check: turn reach on, open the outside address on an Android phone and on an iPhone, pair, and add salon to the home screen. Expect it to open at `/` in a window of its own, with the two-ring icon on Android. On the iPhone the icon may be a screenshot or a letter (see the PNG finding), and the installed app may ask to be paired again if it does not share the browser's cookies."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Host/Components/App.razor`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/ReachSignIn.cs`
- `src/Salon.UI/wwwroot/icons/salon.svg`
- `src/Salon.UI/wwwroot/install.js`
- `src/Salon.UI/wwwroot/manifest.webmanifest`
- `src/Salon.UI/wwwroot/salon.webmanifest`
- `src/Salon.UI/wwwroot/worker.js`
- `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs`
- `tests/Salon.Host.Tests/HostTests.cs`
- `tests/Salon.Host.Tests/PublishedBuildTests.cs`
- `tests/Salon.Host.Tests/ReachHostTests.cs`
