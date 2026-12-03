---
task: 20261204-0414-reviewed
address: SAL-TK-161
workflow: reviewed
steps: SAL-PL-16a
stopped: reviewed
started: 2026-12-03T17:14:46Z
ended: 2026-12-03T23:23:24Z
branch: sal/tk-161
base: 83974077b78930a9c04649feac62e73936b1c195
tokens: 372308
budget: 0
---

# Task 20261204-0414-reviewed

## Task

> Give salon one headless browser driver, and a fixture by which a test runs a page script in it. This is step SAL-PL-16a of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document. The step's line is added to this brief and sets the scope. Later steps build on what you make: tests of plane.js (b, c) and bar.js (d), `look` gaining steps (e), and tests that drive salon's mock page (f). Don't build those here.
>
> Settled by the user: the machine's Edge or Chrome over its debugging socket with salon's own client, and no new package. Script tests are in the `process` tier, and a machine with no browser fails them. No new test project and no change to Salon.slnx or salon.json: only src/** and tests/** may be written.
>
> Where things are:
> - src/Salon.Engine/PageLooker.cs holds FindBrowser, BrowserStartInfo (keep the --host-resolver-rules line, so the browser reaches nothing but this machine), BrowserSocketAsync (DevToolsActivePort), ending the process tree and discarding the profile folder, the private class Cdp, and in ShootAsync the tab handling and error collection. Move the browser's part into a new src/Salon.Engine/HeadlessBrowser.cs and have PageLooker use it. Serving the page and its command stay PageLooker's.
> - PageLooker must behave as before: same failure texts, the same limits on errors (5, each cut at 300 characters), LoadWait and the "had not finished loading" note, the settle wait, the `browserStarted` callback, tools.look.browser, and nothing left running or on disk after a call, including after a stop or a timeout.
> - tests/Salon.Engine.Tests/PageLookerTests.cs: change only where what it names has moved (e.g. PageLooker.FindBrowser).
> - tests/Salon.Core.Tests/TestTierTests.cs: add the browser's start to `Starters`, in a form that is found by text where a test or a test helper starts the browser. It scans source: a test class that names a helper which starts a process is reported unless it has the Tier trait.
> - tests/Salon.Engine.Tests/Scripts/ (new): the fixture. tests/Salon.Engine.Tests already sees the engine's internals. The files served are the real ones in src/Salon.UI/wwwroot (find the source tree from AppContext.BaseDirectory, as PageLookerTests and TestTierTests do). PageLookerTests shows serving a page with HttpListener on a free loopback port.
>
> For the fixture: one browser shared by the script tests (an xunit collection fixture or like), those tests run one after another, each in a new tab; a page the test supplies, which can import a module from wwwroot; a test fails on an error the page throws; where no browser is found it fails with a reason saying so, and does not skip or pass. Waits are for conditions, with a deadline and a failure that says what was awaited, not fixed sleeps, save where the claim is that nothing happens. Make sure the shared browser and its profile folder are gone when the run ends.
>
> For the driver on a tab: load an address; emulate size, colour scheme and reduced motion; evaluate an expression; wait until one is true; take a picture; collect errors. Find a target by role and spoken name as the browser computes them (its accessibility tree over the socket, not a reimplementation in script), the name whole and role optional, or by CSS selector. Refuse no match, more than one, a target not in view and one covered by another thing, each saying which. Step e will word these to an agent, e.g. `nothing is named "Pin it". Buttons on the page: "Pin", "Close", "Send".`, "3 things are named …", "… is not in view", "… is covered by …", so let a refusal carry what is needed for that (the kind, the count, the other names, what covers). The plane's marks have role="button" and a spoken name in aria-label. click, hover, type, press, wheel and drag are input events of the browser (the Input domain), not events made in script. press must handle keys such as Enter, Escape, Shift+Tab, Control+K and /, with their default actions: Tab moves the focus and Enter presses a button.
>
> Tests wanted (see the step's line): each way of finding and each refusal; each input reaching a page that records it, including Tab moving focus and Enter pressing a button; plane.js (exports start, resize, moveTo, stop) loaded and started on a fixture page; and the existing PageLookerTests passing. Every class that uses the fixture has [Trait("Tier", "process")]. The task's `test` check runs only the first tier, so run your `process` tests, PageLookerTests and TestTierTests by name with `test`, and run your script tests more than once to see they aren't flaky. Say in your last message what you ran and how it went.
>
> Don't remove or change the existing tests that read plane.js as text: steps b and c do that. If a running test shows that a script does not do what the step's line or docs/salon/design.md says, mend it with its test and say so in your last message; where it is unclear which behaviour is meant, leave the script, claim neither, and say so.
>
> The step's line, as the user approved it: **Salon has one browser driver.** A test can run a script in it. A new `Salon.Engine/HeadlessBrowser.cs` takes over what `PageLooker` now holds (finding, starting and ending the browser, and `Cdp`) and defines, on a tab: loading an address, emulating size, colour scheme and reduced motion, evaluating an expression, waiting until one is true, taking a picture, collecting errors; finding a target by role and spoken name, as the browser computes them, or by CSS selector; and click, hover, type, press, wheel and drag as input events of the browser. Finding refuses no match, more than one, a target not in view and one covered by another thing, saying which. `PageLooker` uses it and behaves as before. `TestTierTests` lists its start among the starters. In `tests/Salon.Engine.Tests/Scripts/` SAL-PL-16a defines the fixture that serves a page of the test's own and the files of `src/Salon.UI/wwwroot` on this machine, shares one browser among the script tests, which run one after another in a new tab each, fails a test on an error the page throws, and fails with the reason where no browser is found. Every class that uses it has `Tier=process`. Tests: the existing `PageLookerTests` pass, changed only where what they name has moved; each way of finding and each refusal; each input reaching a page that records it, with Tab moving the focus and Enter pressing a button; and `plane.js` loaded and started on a fixture page.
>
> This is step SAL-PL-16a of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-16a: salon now has one headless browser driver and a fixture that runs page scripts in it, and I ticked step `a`. The last build was clean, and no package or project reference was added.  ## What changed - **`src/Salon.Engine/HeadlessBrowser.cs` (new):** it finds, starts and ends the browser and holds `Cdp`. The `--host-resolver-rules` line is kept. - **`BrowserTab` (same file):**   - It loads, emulates, evaluates, waits for a condition, takes pictures and collects errors (5, each cut at 300 characters).   - It finds a target by role and name from the browser's accessibility tree, or by CSS selector.   - `click`, `hover`, `type`, `press`, `wheel` and `drag` are sent through the `Input` domain. - **Refusals, for step e:** `TargetRefusedException` carries the kind, the count, the other named things (role and name) and what covers the target. With no role asked for, "others" lists every named thing, so step e will need to choose what to show. - **`PageLooker.cs`:** it now uses the driver and keeps only serving the page and its command. - **Tests:** `PageLookerTests` changed in one line (`HeadlessBrowser.FindBrowser`). `TestTierTests` lists `HeadlessBrowser.StartAsync(` as a starter. - **`tests/Salon.Engine.Tests/Scripts/`:** it holds the fixture and tests of the fixture, finding and refusals, inputs, and `plane.js` starting. Every class that uses the fixture is in the `process` tier. The fixture serves `wwwroot` at the root, so a test page imports `/plane.js`.  ## Small differences inside the driver - A command to the browser is no longer cancelled halfway through being sent, because that would break the socket for every later test. Waiting for the answer is still cancelled. - The browser's profile folder is now created only when the browser is started. - A navigation that stays within the same page counts as loaded at once. `look` opens a new tab for each path, so it is not affected.  ## What I ran All runs passed, with nothing skipped:  \| Run \| Selected \| Result \| \|---\|---\|---\| \| 1 \| the four script test classes, `PageLookerTests`, `TestTierTests` \| 42 passed \| \| 2 \| script tests \| 31 passed \| \| 3 \| script tests, `PageLookerTests` \| 38 passed \| \| 4, after adding a test that stops the browser while it starts \| script tests, `PageLookerTests`, `TestTierTests`, `LookToolTests` \| 85 passed \|  The script tests ran four times with no flaky failure.  ## Not verified - I did not run the whole first tier; salon's `test` check does that. - I tried only this Windows machine and the browser it found, not macOS or Linux. - I couldn't look in the system temp folder for leftovers. Tests assert that the browser process and profile folder are gone after the fixture is disposed and after a stopped start. If the test host itself is killed, nothing cleans them up. - `press` sends modifiers as flags on the key, with no separate key events for Shift or Control. I would not expect editing shortcuts such as Control+A to select text, and I did not test it.  Starting `plane.js` showed no defect. The existing tests that read it as text are unchanged. | 170720 | 8063d743 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: claude exited with code 1. You've hit your 5-hour limit · resets 5:50am (Australia/Sydney) | 65141 |  |
| implement | 2 | claude-sonnet-5-5 | failed: claude exited with code 1. You've hit your 5-hour limit · resets 5:50am (Australia/Sydney) | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Salon now has one headless browser driver and a fixture that runs page scripts in it, so step SAL-PL-16a is built. An earlier attempt had written the work and ticked the step before it hit the usage limit; `plan_step` confirms it is already ticked. I read through the driver, `PageLooker`, the fixture and the tests, ran them, and made one small fix.  ## What is there - **Driver (`src/Salon.Engine/HeadlessBrowser.cs`):** it finds, starts and ends the browser, keeps the rule that it reaches only this machine, and holds `Cdp`. On a tab it does everything the step lists: loading, emulation, evaluating, waiting, pictures, error collection, finding targets and the six kinds of input. - **Refusals, for step e:** `TargetRefusedException` carries the target, the kind of refusal, the match count, what covers the target and, when a name matches nothing, the other named things. Those are limited to the role asked for, if one was. - **`PageLooker`:** it now uses the driver, and serving the page and its command stay with it. - **Fixture (`tests/Salon.Engine.Tests/Scripts/`):** one shared browser, a new tab per test, and the test's own page served beside the real `wwwroot` files. A page error fails the test, and so does a missing browser, with the reason. - **Tests:** they cover each way of finding, each refusal, each input (including Tab moving the focus and Enter pressing a button), and `plane.js` loading and starting. - **Other tests:** `TestTierTests` lists `HeadlessBrowser.StartAsync(` among the starters. `PageLookerTests` refers to `HeadlessBrowser.FindBrowser()` where the method moved. - **My fix:** the test that stops a browser while it starts now says that no browser was found, instead of failing on a null path.  ## What I ran The build passed, including after the fix.  \| Tests \| Result \| \|---\|---\| \| Script tests (`ScriptFixtureTests`, `BrowserTargetTests`, `BrowserInputTests`, `PlaneStartTests`), 32 tests, run four times in this attempt \| passed every time \| \| `PageLookerTests` (7) and `TestTierTests` (4) \| passed, including in the final run after the fix \| \| Final run, which also took in `LookToolTests` and `ArchitectureTests` \| 97 passed, none failed or skipped \|  ## Not verified - I did not run the whole first tier or the whole `process` tier. - Everything ran on this Windows machine only, so the macOS and Linux browser paths are untested. - I had no shell to compare `PageLooker` line by line with its earlier version. My view that it behaves as before rests on reading the current code and on `PageLookerTests` passing. - `PageLookerTests` covers a stopped look but not one that times out. I saw no test of cleanup after a timeout.  No package or project reference was added. I changed no page script, and the tests that read `plane.js` as text are left for steps b and c. | 74020 | 0f035b1a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No defects found. I read the whole diff against the brief and the step's line. src/Salon.Engine/HeadlessBrowser.cs now holds finding, starting and ending the browser, and Cdp. The --host-resolver-rules line is kept. StartAsync ends the browser and discards its profile when a start fails or is stopped. On a tab it can: load an address; emulate size, colour scheme and reduced motion; evaluate an expression; wait until one is true, with a deadline and a message saying what was awaited; take a picture; and collect errors, limited to 5 and each cut at 300 characters. Targets are found by name and optional role from Accessibility.getFullAXTree, or by CSS selector. The refusals (no match, more than one, not in view, covered) carry the kind, the count, the other names and what covers the target. Click, hover, type, press, wheel and drag are sent through Input.dispatchMouseEvent and Input.dispatchKeyEvent. - PageLooker keeps its failure texts, LoadWait and the 'had not finished loading' note, the settle wait, the browserStarted callback, and cleanup in finally. The profile folder is now made inside StartAsync and removed by the browser's DisposeAsync, so nothing is left on disk. PageLookerTests changed only for HeadlessBrowser.FindBrowser. - TestTierTests now lists "HeadlessBrowser.StartAsync(" among the starters. Because ScriptFixture calls it, the scan treats ScriptFixture as a helper that starts a process. All 5 classes that use the fixture have [Trait("Tier", "process")]. - The fixture in tests/Salon.Engine.Tests/Scripts/ is a collection fixture: one browser, one test at a time, a new tab for each test. It serves the test's own page and the files of wwwroot on loopback. A test fails on an error the page throws, on console.error and on an unhandled rejection. Where no browser is found it fails with a reason. Disposing the fixture ends the browser and removes its profile, and a test checks this. - Small behaviour change, harmless: LoadAsync treats a navigation that loads no new document (no loaderId) as already loaded. PageLooker always opens each path in a fresh about:blank tab, so this does not affect it. - No package or project reference was added. The plan's tick of step a is matched by the code: every part of the step's line is built and tested. - What I ran: (1) Salon.Engine.Tests.Scripts, PageLookerTests, TestTierTests and LookToolTests: 85 passed, 0 failed. (2) Salon.Engine.Tests.Scripts again: 32 passed. (3) Salon.Engine.Tests.Scripts with PageLookerTests: 39 passed. No flakiness seen. I did not run the full process or slow tiers. | 62427 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,551 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,551 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 3: `build` 2, `test` 4, 1 refused
- review attempt 2: `test` 3

## Loops

- review back to implement, iteration 1

## Escalations

- implement: No loop to retry

## What the human did

- after implement escalated, had implement run again

## Files reported changed

- `src/Salon.Engine/HeadlessBrowser.cs`
- `src/Salon.Engine/PageLooker.cs`
- `tests/Salon.Core.Tests/TestTierTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
- `tests/Salon.Engine.Tests/Scripts/BrowserInputTests.cs`
- `tests/Salon.Engine.Tests/Scripts/BrowserTargetTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs`
- `tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs`
- `tests/Salon.Engine.Tests/Scripts/ScriptFixtureTests.cs`
