---
plan: SAL-PL-16
outcome: finished
approved: 2026-12-03T15:58:40Z
ended: 2026-12-04T07:11:36Z
branch: sal/pl-16
into: main
base: 83974077b78930a9c04649feac62e73936b1c195
tokens: 1821387
budget: 4748830
---

# Plan SAL-PL-16

Finished: its last gate, g, landed in main.

## Steps

- **a** **Salon has one browser driver.** A test can run a script in it. A new `Salon.Engine/HeadlessBrowser.cs` takes over what `PageLooker` now holds (finding, starting and ending the browser, and `Cdp`) and defines, on a tab: loading an address, emulating size, colour scheme and reduced motion, evaluating an expression, waiting until one is true, taking a picture, collecting errors; finding a target by role and spoken name, as the browser computes them, or by CSS selector; and click, hover, type, press, wheel and drag as input events of the browser. Finding refuses no match, more than one, a target not in view and one covered by another thing, saying which. `PageLooker` uses it and behaves as before. `TestTierTests` lists its start among the starters. In `tests/Salon.Engine.Tests/Scripts/` SAL-PL-16a defines the fixture that serves a page of the test's own and the files of `src/Salon.UI/wwwroot` on this machine, shares one browser among the script tests, which run one after another in a new tab each, fails a test on an error the page throws, and fails with the reason where no browser is found. Every class that uses it has `Tier=process`. Tests: the existing `PageLookerTests` pass, changed only where what they name has moved; each way of finding and each refusal; each input reaching a page that records it, with Tab moving the focus and Enter pressing a button; and `plane.js` loaded and started on a fixture page.
  Size: large. SAL-TK-161 (372,308 tokens): merged.
- **b** **The plane's view is tested by running it.** Using the fixture of SAL-PL-16a, tests of `plane.js` hold: the first view taken from `show`, else what the tab kept, else `first` or the bounds; the view kept in `sessionStorage` under the key and nothing in `localStorage`; what `ViewSettled` is told, and whether by the wheel; a wheel turn zooming about the pointer, by pixels and by lines; the zoom held between a third of the window for the whole picture and `maxZoom`; half a view past each edge and no more; `resize` moving those limits without moving the view; the grid's cells and the `far` class; a drag panning, a move under 4 points being a click, and the click that ends a drag reaching nothing; the wheel and a press on `.plane-key` doing nothing; the keys that must not scroll the page; the `pointed` class put by wheel and press and taken by keys; and a press reporting a wheel turn not yet reported. It removes the text tests these replace: the three of `PlaneModuleTests`, `PlaneScriptPressTests`, `PlaneZoomOutScriptTests`, the grid test of `PlaneScriptSecondPassTests`, the tests of the report and of the key in `PlaneScriptFixTests`, and the script assertions of the dashes-of-focus test in `PlanePageTests`, whose stylesheet assertions stay.
  Size: unmarked. SAL-TK-164 (221,150 tokens): merged.
- **c** **The plane's motion and stopping.** Both are tested by running it. Tests of `plane.js` hold: `moveTo` passing through views between and ending on the box; a later move or wheel turn replacing one under way; a wheel turn closing on its zoom over several frames, and ending where the zoom can go no further; with reduced motion, each arriving at once; a press stopping a glide, holding the view to its limits and reporting at once; a new `data-passage` number putting the new box where the old one was and gliding free to its end, the same number ignored, and a cut where there are no boxes or motion is reduced; the passage's number reported; a glide clearing a wheel turn waiting to be reported; an element with no size working out no view, and a fit asked then made once it has one; and after `stop`, no report, no movement, and every listener and observer that `start` added gone. It removes the rest of the text tests of `plane.js`: what is left of `PlaneScriptSecondPassTests` and `PlaneScriptFixTests`, and `PlaneScriptTests`. A claim of theirs about a word that no browser shows is restated as behaviour, or dropped and listed in the last message. No test then claims anything of the text of `plane.js`, save `PublishedBuildTests`, which asks that the published file is served.
  Size: unmarked. SAL-TK-168 (240,877 tokens): merged.
- **d** **The bar is tested by running it.** Using the fixture of SAL-PL-16a, with markup like `CommandBar.razor`'s and `salon.css`, tests of `bar.js` hold: the panel opening on focus from outside and on a press of the stand-in, with the box focused; closing when Shift+Tab returns to the stand-in, and on a press or focus elsewhere; staying open when the focus is lost to nothing; Escape and the close control dismissing it, the focus on the stand-in, and it staying shut until typing or a press; Enter submitting once, Shift+Enter making a line, and nothing sent when blank or composing; `/` and Ctrl+K leading to the box, `/` written into an empty one with its input event; `/` alone ignored while writing elsewhere, and Ctrl+K taken everywhere; neither taken with a modal open or when already taken; `open`; `start` twice doing once; and no key from the page is heard after `stop`.
  Size: unmarked. SAL-TK-165 (136,988 tokens): merged.
- **e** **`look` takes steps.** `ToolCommands.Looking` reads `steps` as "The words" give them into the `LookRequest`, and refuses, before anything starts, an unknown `do`, a missing or extra field, a target with both `name` and `css`, `ms` out of range, more than 20 steps and more than 12 pictures over the paths. `McpToolServer.Look` has the parameter with its description, `PromptBuilder` says what steps do, and `PageLooker` runs them on each path with what SAL-PL-16a defines. A path may then give several pictures, each in a file of its own, named in the result in order. A step that cannot be done ends that path's steps, keeps its pictures and is said as under "The words"; other paths go on. A call with no `steps` behaves as now. Changes `src/Salon.Core/ToolCommands.cs`, `PromptBuilder.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/PageLooker.cs` and `StepTools.cs`. Tests: the reading and each refusal in `Salon.Core.Tests`; `StepTools` with a looker that starts nothing; the tool server's parameter; and, in the `process` tier, a looker acting on a page of the test's own, with pictures between short waits that differ while something moves.
  Size: large. SAL-TK-166 (240,367 tokens): merged.
- **f** **Salon's own page is driven.** Tests in `Salon.Engine.Tests`, `Tier=process`, serve `serve --mock` from the built `salon.dll` as `PageLookerTests` does, and with the driver of SAL-PL-16a hold: the bar's panel opens on its stand-in, closes on Escape and opens on `/`; a click on a mark, found by its spoken name, selects it; a wheel turn and a drag change the plane's view, and the drag selects nothing; going into a task passes to its scene and comes to rest with the task's parts in view; and the page throws no error through any of them.
  Size: small. SAL-TK-173 (193,712 tokens): merged.
- **g** **Landing.** The scripts are tested by running them and `look` takes steps. The person looks at the work and, once the salon that runs holds it, has an agent take a `look` whose steps open the bar and go into a task, and sees its pictures.
  Landed 2026-12-04T07:11:36Z.
- **h** Bring the documents in line. In `AGENTS.md`, say that the `process` tier needs Edge or Chrome on the machine, that the page's scripts are tested by running them, and, under "Looking at the page", that `look` takes steps. Have `docs/salon/design.md` say the same of the tests and of `look`.
  Not done.

## Mends

- SAL-TK-180: merged.

## Landings

- 2026-12-04T07:11:32Z gate g: approved by cowtrix.
- 2026-12-04T07:11:36Z gate g: landed.

## Carried after taking in

- 2026-12-04T03:02:52Z checks at 500ac43d0898. No check was run there. Carried: 'build' passed at 6569a6e1ce34 (1 path changed since); 'test' passed at 6569a6e1ce34 (1 path changed since).
- 2026-12-04T03:12:54Z checks at f1281fb56abc. No check was run there. Carried: 'build' passed at 6569a6e1ce34 (4 paths changed since); 'test' passed at 6569a6e1ce34 (4 paths changed since).
- 2026-12-04T03:14:53Z checks at ed973ad551f4. No check was run there. Carried: 'build' passed at 6569a6e1ce34 (5 paths changed since); 'test' passed at 6569a6e1ce34 (5 paths changed since).

## Escalations

- Task `SAL-TK-161` (Headless browser driver and script tests): escalated. It stopped at step `implement`, which gave as its reason: "No loop to retry" Its last attempt said: "claude exited with code 1. You've hit your 5-hour limit · resets 5:50am (Australia/Sydney)" It changed 10 files, among them docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md, src/Salon.Engine/HeadlessBrowser.cs, src/Salon.Engine/PageLooker.cs, tests/Salon.Core.Tests/TestTierTests.cs, tests/Salon.Engine.Tests/PageLookerTests.cs, tests/Salon.Engine.Tests/Scripts/BrowserInputTests.cs. It used 235861 tokens.
  It went as far as the user.
  The plan's owner had no turn on it that ended well, so it went up by itself.
  The Desk had no turn on it that ended well, so it went up by itself.
- The landing's check `process` failed on the plan's branch at ed973ad551f4. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-16`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner passed it up, saying: "`process` hit the 60-minute stop at ed973ad. The 5 first errors are in queue and Host tests, not the plan's new browser tests, and look like timing (slow Host tests, timeouts); load is my guess, not shown, and I saw no code fix to name. Suggest `salon plan recheck SAL-PL-16` on a quiet machine. If it fails again, run `dotnet test -m:1 --filter 'Tier=process' --blame-hang --blame-hang-timeout 5m` on sal/pl-16 for per-test results."
  The Desk passed it up, saying: "Don't mend or recheck yet. Recheck SAL-PL-12 alone and land it first; SAL-PL-16 should then take in main and run its checks again. Then see whether `process` fits in 60 minutes with nothing else running. This plan adds browser tests to that tier, so if it times out again, run it by hand on sal/pl-16 with `--blame-hang` and `--logger 'console;verbosity=normal'` and compare per-test times. Load is a guess so far."

## Budget

1,821,387 of 4,748,830 tokens used: 1,491,708 by its tasks, 329,679 by its owner's turns.
- Approved with 4,748,830 by cowtrix.

## Friction

- The checks for the landing at gate g were stopped: the branch moved from 6569a6e1ce34 to 500ac43d0898.
- The checks for the landing at gate g were stopped: the branch moved from 500ac43d0898 to f1281fb56abc.
- The checks for the landing at gate g were stopped: the branch moved from f1281fb56abc to ed973ad551f4.
- The check 'process' failed for the landing at gate g.
- The check 'process' failed for the landing at gate g.
- The checks for the landing at gate g were stopped: the branch moved from 65d0a35d5d76 to d96c10ab5076.
