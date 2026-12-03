---
task: 20261204-0124-plan-2
address: SAL-TK-146
workflow: plan
stopped: gate
started: 2026-12-03T14:24:55Z
ended: 2026-12-03T14:37:40Z
branch: sal/tk-146
base: e68b2fa25fa6c21f948aad3fdb7a664f06218b12
tokens: 232767
budget: 0
---

# Task 20261204-0124-plan-2

## Task

> Write a plan by which the page's scripts are tested by running them, and an agent can see the page move.
>
> The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these are worth doing".
>
> What is so now. `plane.js` and `bar.js` in `src/Salon.UI` are tested as text: a test passes where certain words are in the file, and one failed for a comment added inside a block. Four hand-written summaries say defects lived there (`docs/salon/tasks/20261126-0900-chat-widgets`, `20261126-1100-plane-second-pass`, `20261126-1700-bar-and-archive`, `20261127-0100-one-chat`, each under Friction), the third saying it "wants a plan of its own". `look` (`docs/salon/plans/look_plan.md`) has headless Edge or Chrome take a still picture of a path: it cannot click, type, drag, scroll or wait for a passage to end, so focus, the bar's panel, the plane's pan and zoom and the passage between scenes are checked by no agent and no test.
>
> What the plan is to settle, as choices put to the person where two answers are plausible:
>
> - how a script is run in a test: a real browser driven over its debugging port, as `look` already starts one, or a package that does it, or a script engine with no browser; any new package must be justified, and `AGENTS.md` asks that it be said;
> - which tier such tests are in, and what they claim of the machine;
> - whether `look` gains steps before a picture (a click, keys, a wait), and how an agent names what to click without knowing where anything is drawn;
> - which behaviours of `plane.js` and `bar.js` get tests first, and what becomes of the tests that read the scripts as text.
>
> `styles_plan.md` S1 is near it and has no address. Say in the plan whether it is taken up.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan as `docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md` and left the note for its owner. I changed no code. I couldn't build or run anything, including `salon plan check`.  ## Four choices for you (round 1) The plan is written on option **a** of each:  \| Choice \| Question \| Option a \| \|---\|---\|---\| \| 50 \| How a script is run in a test \| The installed Edge or Chrome over its debugging socket, as `look` does, with no new package \| \| 51 \| Which tier \| `process`, failing where no browser is found. A task's `test` check won't run these tests; the landing check will \| \| 52 \| Steps in `look` \| Click, hover, type, press, wheel, drag, wait and picture. A target is named by role and spoken name, or by CSS selector, never by position \| \| 53 \| Tests that read `plane.js` as text \| Each is removed by the step that replaces it with a test that runs the script \|  Choice 52 also covers the wording under "The words" in the plan: the step syntax, the parameter's description and the refusal messages.  ## Steps - **a:** one shared browser driver and a fixture for script tests - **b:** the plane's view - **c:** the plane's motion and stopping - **d:** the bar - **e:** steps in `look` - **f:** a few tests that drive salon's mock page - **g:** the landing gate  ## Where the code differs from the request - **`bar.js` is not tested as text.** I found no test that runs it or claims anything about what it does. The text tests are on `plane.js`, with a few on `chat.js` and one line of `tooltip.js`. The plan leaves `chat.js` and `tooltip.js` alone. - **`styles_plan.md` S1 is not taken up**, because `look` already does what it asks. Its box is outside what the plan's tasks may write, so ticking it is left to you.  ## Other points - **Possible merge conflicts:** SAL-PL-13b and SAL-PL-14d change some of the same files as step e. I didn't make step e wait on either. - **Documentation:** `AGENTS.md` and `design.md` are to be brought up to date after the plan is carried out. - **Not verified:** nothing about the browser's behaviour has been tried, including finding things by spoken name over the debugging socket. Step a is where that gets proved. | 178500 | 70a2ad49 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Checked against the code, every claim under "What is there already" holds. plane.js exports start, resize, moveTo and stop, with GLIDE = 450, sessionStorage, data-passage and ViewSettled. bar.js exports start, open and stop and handles data-open, [data-bar-close], '/' and Ctrl+K; CommandBar.razor imports it. The classes that read plane.js as text are where the plan says: PlaneModuleTests (3 tests), PlaneScriptSecondPassTests, PlaneScriptFixTests, PlaneScriptPressTests, PlaneScriptTests, PlaneZoomOutScriptTests, and the dashes-of-focus test in PlanePageTests, which reads both plane.js and salon.css. No test runs bar.js: OneChatTests sets up a stand-in module. ChatTests and TooltipTests read chat.js and tooltip.js as the plan says. PageLooker has FindBrowser, a private Cdp class and a host-resolver rule that leaves only 127.0.0.1 and localhost. ToolCommands.Looking reads view, dark, width, height and then the paths. PageLookerTests is Tier=process, asserts FindBrowser and serves from salon.dll. In salon.json the test check is the first tier and process is a landing check. TestTierTests lists Process.Start( and new Driver(. Plane marks carry aria-label. styles_plan.md S1 and E say what the plan says of them. - Step b's figures match plane.js: a move under 4 is a click (line 270), the zoom-out limit is OUT = 3, and the wheel reads deltaMode 1 as lines. - "Decided" holds only the request's words, each dated 2026-12-04. Choices 50 to 53 have no answer, and all four are under "Open", each saying which steps it holds up. - The author's own choices are kept apart from "Decided", under "The author's choices". Each is either within what the request leaves to the plan (whether S1 is taken up, keeping chat.js and tooltip.js out of scope) or cheap to undo. - Each step can be checked and names what it comes after: b and d after a; c after b; e after a, which also changes PageLooker.cs; f after c and d; the gate g after all. The sizes are borne out: a and e are large, adding a driver with accessibility lookup and input, and threading the parameter through four layers; b, c and d are the middle size, each a list of behaviour tests on the shared fixture; f is small, a few assertions on the mock page. - Not blocking: "AGENTS.md and docs/salon/design.md are brought in line after the plan is carried out" names no step and no one to do it, so nothing in this plan can be checked against it. Docs are outside the plan's territory, so this is reasonable, but the person may want a follow-up noted. Also, the gate in g relies on pictures of a look that opens the bar and goes into a task, and no step says it takes them. | 54267 |  |

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1

## Files reported changed

- `docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md`
