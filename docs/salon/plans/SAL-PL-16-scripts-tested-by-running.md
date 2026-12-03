# The page's scripts are tested by running them, and an agent can see the page move

`plane.js` and `bar.js` are run in a real browser by tests that hold what they do. `look`
gains steps, so that an agent can click, type, drag, scroll, wait and take pictures between.

The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these are
worth doing". The request of that day: "Write a plan by which the page's scripts are tested by
running them, and an agent can see the page move."

Territory: src/**, tests/**

## What is there already

- `src/Salon.UI/wwwroot/plane.js` exports `start`, `resize`, `moveTo` and `stop`. It owns the
  plane's view: pan by drag, zoom by wheel about the pointer, a glide of 450 ms, the passage
  between scenes read from `data-passage` on `.plane-view`, the view kept in `sessionStorage`,
  and `ViewSettled` called on the page object it is given.
- `src/Salon.UI/wwwroot/bar.js` exports `start`, `open` and `stop`. It opens and closes the
  bar's panel by `data-open`, sends on Enter, dismisses on Escape or `[data-bar-close]`, and
  leads to the bar on `/` or Ctrl+K. `CommandBar.razor` imports it, and holds its markup.
- Tests in `Salon.UI.Tests` read `plane.js` as text:
  - `PlaneModuleTests` (`PlaneBehaviourTests.cs`): three of its tests.
  - `PlaneScriptSecondPassTests` (`PlaneSecondPassTests.cs`): the whole class.
  - `PlaneScriptFixTests` (`BarAndArchiveFixTests.cs`): the whole class.
  - `PlaneScriptPressTests` (`NamedTaskAndDeskFixTests.cs`): the whole class.
  - `PlaneScriptTests` (`PlaneFollowTests.cs`): the whole class.
  - `PlaneZoomOutScriptTests` (`PlaneThirdPassTests.cs`): the whole class.
  - One test of `PlanePageTests.cs`, of the dashes of focus, which reads both `plane.js` and
    `salon.css`.
- No test runs `bar.js` or claims anything of what it does. `OneChatTests` gives bUnit a
  stand-in module in its place, and `SkinContractTests` only scans it, among other files, for
  words. The request says both scripts are tested as text; for `bar.js` the code does not bear
  that out.
- `ChatTests` reads `chat.js` as text, and `TooltipTests` looks for one line of `tooltip.js`.
- `PageLooker` (`Salon.Engine/PageLooker.cs`) starts the command that serves the page, finds
  Edge or Chrome (`FindBrowser`), starts it headless with every host but this machine not
  found, and drives it through a private class `Cdp` over its debugging socket. For each path it
  sets the window's size and colour scheme, loads, waits `settle` seconds and takes one picture.
- `ToolCommands.Looking` (`Salon.Core`) turns the call's list of strings (view, dark, width,
  height, then paths) into a `LookRequest` or a refusal. `McpToolServer.Look` declares the
  tool's parameters, `StepTools` carries the call out through `IPageLooker`, and
  `PromptBuilder` tells a step what `look` does.
- `PageLookerTests` is in the `process` tier, fails where no browser is found, and one of its
  tests serves salon's mock page from the built `salon.dll`.
- `salon.json`: the `test` check is the first tier. The `process` check runs `Tier=process` and
  is a landing check.
- `TestTierTests` (`Salon.Core.Tests`) fails for a test with no tier that reaches one of its
  listed starters, such as `Process.Start(` or `new Driver(`.
- The plane's marks have `role="button"` and a spoken name in `aria-label`.

## Decided

- 2026-12-04, the human, of a review of where salon needs improvement: "I think all of these are
  worth doing".
- 2026-12-04, the request: "Write a plan by which the page's scripts are tested by running them,
  and an agent can see the page move."
- 2026-12-04, the request, of what the plan is to settle: "how a script is run in a test", "which
  tier such tests are in, and what they claim of the machine", "whether `look` gains steps before
  a picture (a click, keys, a wait), and how an agent names what to click without knowing where
  anything is drawn", and "which behaviours of `plane.js` and `bar.js` get tests first, and what
  becomes of the tests that read the scripts as text".
- 2026-12-04, the request: "any new package must be justified, and `AGENTS.md` asks that it be
  said".
- 2026-12-04, the request: "`styles_plan.md` S1 is near it and has no address. Say in the plan
  whether it is taken up."
- 2026-12-04, cowtrix, choice 50 of SAL-TK-146, how a script is run in a test, took option a:
  "The machine's Edge or Chrome over its debugging socket, as `look` does, with salon's own
  client; no new package".
- 2026-12-04, cowtrix, choice 51 of SAL-TK-146, the tier and what is claimed, took option a:
  "The `process` tier; a machine with no Edge or Chrome fails them, as PageLookerTests does now".
- 2026-12-04, cowtrix, choice 52 of SAL-TK-146, steps in `look`, took option a: "Steps, naming a
  thing by its role and spoken name, or by a CSS selector".
- 2026-12-04, cowtrix, choice 53 of SAL-TK-146, the tests that read `plane.js` as text, took
  option a: "Each is removed by the step that tests the same claim by running the script; none is
  left for plane.js at the end".

## The author's choices

- **`styles_plan.md` S1 is not taken up as a step: `look` has met it.** S1 asks that named mock
  scenes be rendered to images, with a browser already on the machine, in light and dark. `look`
  does that with `view`, `dark` and the installed browser (`look_plan.md`, steps 1 to 6). The
  box in `styles_plan.md` is outside this plan's territory and is left to the person. The
  checks E of that document, pictures for a reviewer and at the gate, are not taken up.
- **No new package and no new project.** The tests are in `tests/Salon.Engine.Tests`, which
  already sees the engine's internals. A new test project would need an entry in `Salon.slnx`,
  which a task here cannot write.
- **A script is tested on a small page of the test's own**, which loads the real file from
  `wwwroot`, with markup like the component's and a page object that records what it is told.
  This reaches states exactly and quickly. A few tests drive salon's mock page, to hold the
  markup and the script together.
- **One browser for the test run**, shared, with a new tab for each test, and the tests that use
  it run one after another. This is all they claim of the machine beyond choice 51.
- **A test waits for a condition, not for a time**, save where the claim is that nothing
  happens. Exact figures are asserted with reduced motion emulated; motion is asserted by what
  the view passes through.
- **Behaviours first, in this order:** the plane's view at rest and under the pointer; its
  motion and its stopping; the bar. The plane comes first because its text tests are the ones
  that fail unfairly, and the write-ups the request names speak of defects in script that no
  test ran. `bar.js` has no test of its behaviour at all.
- **`chat.js` and `tooltip.js` are left.** The request names `plane.js` and `bar.js`. The
  harness serves them as well as these.
- **A defect a running test finds is mended by the step that finds it**, with the test, and said
  in the step's last message. A defect is where the script does not do what the step's line or
  `docs/salon/design.md` says. Where it is unclear which behaviour is meant, the step leaves the
  script as it is, claims neither, and says so in its last message.
- **`look`'s steps stay within what `look` already holds to**: the same refusals, record and
  claims, and a browser that reaches nothing but this machine. A step acts on the page the
  repository's own command serves.
- **No change to `salon.json`.** `tools.look` serves as it is.
- **No wait on another plan.** SAL-PL-13c also changes `StepTools.cs`, `McpToolServer.cs` and
  `PromptBuilder.cs`, and SAL-PL-14d `StepTools.cs`. SAL-PL-16e changes only what concerns
  `look` in them, and neither plan should hold this one.
- **`AGENTS.md` and `docs/salon/design.md` are brought in line after the plan is carried out**,
  by SAL-PL-16h. It is the person's: no task of this plan may write either file.

## Open

- **Choice 150 of SAL-TK-146: the words and limits of `look`'s steps.** It holds up SAL-PL-16e,
  and through it the gate, SAL-PL-16g. The options: the words and limits as under "The words"
  (elevated, and what the plan is written on); the same with 50 steps, 24 pictures and `ms` up to
  30000; or the same with no picture added, a call with steps and no `picture` being refused.

## The words

Proposed, and not yet the person's: choice 150 settles them.

`look` takes `steps`, a list run in order on each path once the page has loaded and settled.
Each is an object with `do` and what that needs:

| `do` | Needs | Does |
|---|---|---|
| `click`, `hover` | a target | the pointer, at the middle of the target |
| `type` | `text`; a target or none | types into the target, or what has the focus |
| `press` | `key`, such as `Enter`, `Escape`, `Shift+Tab`, `Control+K`, `/` | one key |
| `wheel` | a target; `by` as `[x, y]` | turns the wheel over the target |
| `drag` | a target; `by` as `[x, y]` | presses on the target, moves that far, lets go |
| `wait` | `ms`, 1 to 10000 | waits |
| `picture` | nothing | takes a picture |

A target is `name`, the spoken name whole, with `role` where wanted (`button`, `textbox`), or
`css`, a selector. A call has at most 20 steps and gives at most 12 pictures. Where the last step
is not `picture`, salon waits one second and takes one.

The description of the parameter:

> What to do on each path before and between pictures, in order. Name a thing by its spoken
> `name`, with `role` if wanted, or by a `css` selector, never by position.

What is said of a step that cannot be done, with the pictures taken before it kept:

> Step 2 (click): nothing is named "Pin it". Buttons on the page: "Pin", "Close", "Send".

and likewise "3 things are named …", "… is not in view" and "… is covered by …".

## Steps

- [ ] [[a]] {large} **Salon has one browser driver, and a test can run a script in it.** A new
  `Salon.Engine/HeadlessBrowser.cs` takes over what `PageLooker` now holds (finding,
  starting and ending the browser, and `Cdp`) and defines, on a tab: loading an address, emulating size,
  colour scheme and reduced motion, evaluating an expression, waiting until one is true, taking
  a picture, collecting errors; finding a target by role and spoken name, as the browser
  computes them, or by CSS selector; and click, hover, type, press, wheel and drag as input
  events of the browser. Finding refuses no match, more than one, a target not in view and one
  covered by another thing, saying which. `PageLooker` uses it and behaves as before.
  `TestTierTests` lists its start among the starters. In `tests/Salon.Engine.Tests/Scripts/`
  SAL-PL-16a defines the fixture that serves a page of the test's own and the files of
  `src/Salon.UI/wwwroot` on this machine, shares one browser among the script tests, which run
  one after another in a new tab each, fails a test on an error the page throws, and fails with
  the reason where no browser is found. Every class that uses it has `Tier=process`. Tests: the
  existing `PageLookerTests` pass, changed only where what they name has moved; each way of finding and each refusal; each input reaching a
  page that records it, with Tab moving the focus and Enter pressing a button; and `plane.js`
  loaded and started on a fixture page.
- [ ] [[b]] {after a} **The plane's view is tested by running it.** Using the fixture of
  SAL-PL-16a, tests of `plane.js` hold: the first view taken from `show`, else what the tab kept,
  else `first` or the bounds; the view kept in `sessionStorage` under the key and nothing in
  `localStorage`; what `ViewSettled` is told, and whether by the wheel; a wheel turn zooming
  about the pointer, by pixels and by lines; the zoom held between a third of the window for the
  whole picture and `maxZoom`; half a view past each edge and no more; `resize` moving those
  limits without moving the view; the grid's cells and the `far` class; a drag panning, a move
  under 4 points being a click, and the click that ends a drag reaching nothing; the wheel and a
  press on `.plane-key` doing nothing; the keys that must not scroll the page; the `pointed`
  class put by wheel and press and taken by keys; and a press reporting a wheel turn not yet
  reported. It removes the text tests these replace: the three of `PlaneModuleTests`,
  `PlaneScriptPressTests`, `PlaneZoomOutScriptTests`, the grid test of
  `PlaneScriptSecondPassTests`, the tests of the report and of the key in `PlaneScriptFixTests`,
  and the script assertions of the dashes-of-focus test in `PlanePageTests`, whose stylesheet
  assertions stay.
- [ ] [[c]] {after b} **The plane's motion and its stopping are tested by running it.** Tests of
  `plane.js` hold: `moveTo` passing through views between and ending on the box; a later move or
  wheel turn replacing one under way; a wheel turn closing on its zoom over several frames, and
  ending where the zoom can go no further; with reduced motion, each arriving at once; a press
  stopping a glide, holding the view to its limits and reporting at once; a new `data-passage`
  number putting the new box where the old one was and gliding free to its end, the same number
  ignored, and a cut where there are no boxes or motion is reduced; the passage's number
  reported; a glide clearing a wheel turn waiting to be reported; an element with no size working
  out no view, and a fit asked then made once it has one; and after `stop`, no report, no
  movement, and every listener and observer that `start` added gone. It removes the rest of the
  text tests of `plane.js`: what is left of `PlaneScriptSecondPassTests` and
  `PlaneScriptFixTests`, and `PlaneScriptTests`. A claim of theirs about a word that no browser
  shows is restated as behaviour, or dropped and listed in the last message. No test then claims
  anything of the text of `plane.js`, save `PublishedBuildTests`, which asks that the published
  file is served.
- [ ] [[d]] {after a} **The bar is tested by running it.** Using the fixture of SAL-PL-16a, with
  markup like `CommandBar.razor`'s and `salon.css`, tests of `bar.js` hold: the panel opening on
  focus from outside and on a press of the stand-in, with the box focused; closing when Shift+Tab
  returns to the stand-in, and on a press or focus elsewhere; staying open when the focus is lost
  to nothing; Escape and the close control dismissing it, the focus on the stand-in, and it
  staying shut until typing or a press; Enter submitting once, Shift+Enter making a line, and
  nothing sent when blank or composing; `/` and Ctrl+K leading to the box, `/` written into an
  empty one with its input event, and neither while writing elsewhere, with a modal open or when
  already taken; `open`; `start` twice doing once; and nothing heard after `stop`.
- [ ] [[e]] {after a; large} **`look` takes steps.** Waits on choice 150, under "Open": its words
  and limits are built as the person settles them. `ToolCommands.Looking` reads `steps` as "The
  words" give them into the `LookRequest`, and refuses, before anything starts, an unknown `do`,
  a missing or extra field, a target with both `name` and `css`, `ms` out of range, more than 20
  steps and more than 12 pictures over the paths. `McpToolServer.Look` has the parameter with its
  description, `PromptBuilder` says what steps do, and `PageLooker` runs them on each path with
  what SAL-PL-16a defines. A path may then give several pictures, each in a file of its own,
  named in the result in order. A step that cannot be done ends that path's steps, keeps its
  pictures and is said as under "The words"; other paths go on. A call with no `steps` behaves as
  now. Changes `src/Salon.Core/ToolCommands.cs`, `PromptBuilder.cs`,
  `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/PageLooker.cs` and `StepTools.cs`.
  Tests: the reading and each refusal in `Salon.Core.Tests`; `StepTools` with a looker that
  starts nothing; the tool server's parameter; and, in the `process` tier, a looker acting on a
  page of the test's own, with pictures between short waits that differ while something moves.
- [ ] [[f]] {after c, d; small} **Salon's own page is driven.** Tests in `Salon.Engine.Tests`,
  `Tier=process`, serve `serve --mock` from the built `salon.dll` as `PageLookerTests` does, and
  with the driver of SAL-PL-16a hold: the bar's panel opens on its stand-in, closes on Escape and
  opens on `/`; a click on a mark, found by its spoken name, selects it; a wheel turn and a drag
  change the plane's view, and the drag selects nothing; going into a task passes to its scene
  and comes to rest with the task's parts in view; and the page throws no error through any of
  them.
- [ ] [[g]] {after b, c, d, e, f; gate} **Landing.** The scripts are tested by running them and
  `look` takes steps. The person looks at the work and, once the salon that runs holds it, has an
  agent take a `look` whose steps open the bar and go into a task, and sees its pictures.
- [ ] [[h]] {after g; human} Bring the documents in line. In `AGENTS.md`, say that the `process`
  tier needs Edge or Chrome on the machine, that the page's scripts are tested by running them,
  and, under "Looking at the page", that `look` takes steps. Have `docs/salon/design.md` say the
  same of the tests and of `look`.
