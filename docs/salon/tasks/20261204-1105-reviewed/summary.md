---
task: 20261204-1105-reviewed
address: SAL-TK-165
workflow: reviewed
steps: SAL-PL-16d
stopped: reviewed
started: 2026-12-04T00:05:02Z
ended: 2026-12-04T00:33:53Z
branch: sal/tk-165
base: d361f920987aa9a2f429e399435bd78f3dd0394a
tokens: 136988
budget: 0
---

# Task 20261204-1105-reviewed

## Task

> Test `src/Salon.UI/wwwroot/bar.js` by running it in a real browser. Nothing tests its behaviour today. This is step SAL-PL-16d of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document, above all "The author's choices". The step's line is added to this brief: it lists every behaviour to hold, and sets the scope. Only src/** and tests/** may be written. No new package, no new project.
>
> The script: it exports `start(wrap)`, `open(wrap)` and `stop(wrap)`. The markup it works on is in src/Salon.UI/Layout/CommandBar.razor: `.bar-wrap` holding the stand-in `button.bar-fake[data-bar-open]`, and `.bar-panel` with a `form.bar`, `textarea.bar-input`, the send button and, in the panel's head, the close control `[data-bar-close]`. The panel is shown by `data-open` through the rules in wwwroot/salon.css, and what a browser does with focus depends on that, so the fixture page links /salon.css and its markup follows the component's. salon.css also shows the panel for the class `pinned`, which the component sets, not the script.
>
> The fixture, built by step a and merged: tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs (collection `ScriptCollection.Name`; `RunAsync(page, test, width, height, dark, reducedMotion)` serves a page of the test's own with wwwroot at the root and fails the test on a page error). Every class that uses it has [Trait("Tier", "process")] and [Collection(ScriptCollection.Name)]. PlaneStartTests.cs there shows a fixture page that imports a module and records what it is told. The tab (`BrowserTab` in src/Salon.Engine/HeadlessBrowser.cs) has EvaluateAsync, WaitUntilAsync, ClickAsync, PressAsync, TypeAsync, FindAsync and others; read it before writing helpers.
>
> How to test: the page stops the form's real submission and counts it, and records whatever else a claim needs, such as the box's input events. A test waits for a condition, not for a time, save where the claim is that nothing happens. Use the browser's own input events (focus moved by Tab and Shift+Tab, presses, keys). Where they cannot say what is meant, as may be so for a key pressed while composing, an event made in the page is acceptable. Assert what can be seen: whether the panel is shown, where the focus is, what the box holds, how many submissions.
>
> By design, only `/` is held back while the user writes elsewhere; Ctrl+K is taken everywhere. Of `stop`, claim only what the line says: no key from the page is heard after it.
>
> Defects: where the script does not do what the step's line or docs/salon/design.md says, mend it with its test and say so in your last message. Where it is unclear which behaviour is meant, leave the script, claim neither, and say so.
>
> Another task may be adding plane.js tests in the same Scripts folder, so keep your files and helpers to the bar's, and change the shared fixture only if you must.
>
> The task's `test` check runs only the first tier, so run your new classes by name with `test`, more than once to see they aren't flaky, and TestTierTests. Say in your last message what you ran and how it went.
>
> The step's line, as the user approved it: **The bar is tested by running it.** Using the fixture of SAL-PL-16a, with markup like `CommandBar.razor`'s and `salon.css`, tests of `bar.js` hold: the panel opening on focus from outside and on a press of the stand-in, with the box focused; closing when Shift+Tab returns to the stand-in, and on a press or focus elsewhere; staying open when the focus is lost to nothing; Escape and the close control dismissing it, the focus on the stand-in, and it staying shut until typing or a press; Enter submitting once, Shift+Enter making a line, and nothing sent when blank or composing; `/` and Ctrl+K leading to the box, `/` written into an empty one with its input event; `/` alone ignored while writing elsewhere, and Ctrl+K taken everywhere; neither taken with a modal open or when already taken; `open`; `start` twice doing once; and no key from the page is heard after `stop`.
>
> This is step SAL-PL-16d of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`, which tests `bar.js` by running it in the browser. Every behaviour in step SAL-PL-16d's line passed against the script as it is, so I found no defect and left `bar.js` unchanged. I changed no other code, left the shared fixture alone, added no package or project, and ticked step d in the plan.  ## How the tests work - The fixture page links `/salon.css`, and its markup follows `CommandBar.razor`. It stops the form's real submission and counts it, records the box's input events, and records whether each key was taken. - They use the browser's own presses and keys, with these exceptions made by script in the page:   - **Composing:** the Enter key events (`isComposing`, and `keyCode` 229) are made in the page.   - **`open`, `stop` and the second `start`:** these are called from the page.   - **Setting up states:** the tests place focus, disable a focused control (focus lost to nothing), blur and refocus the stand-in, set a blank box's content, add a modal, and mark a key as already taken. - **"Stays shut until typing":** only a pinned bar leaves a dismissed bar with a box to type in. That test adds the `pinned` class as the component would, dismisses, Tabs to the box, types or doesn't, then unpins. The panel stays shown only if typing opened it. - It also holds that a dismissed bar opens again when focus leaves the bar and comes back from outside.  ## What I ran \| Run \| Result \| \|---\|---\| \| `BarScriptTests` with `TestTierTests` \| passed twice (44 in the engine tests, 4 in `TestTierTests`) \| \| `BarScriptTests` alone \| passed once more (44) \| \| `build` \| passed \|  One further `test` call only waited in the machine's queue and ran nothing. I did not run the other script tests or the rest of the suite.  ## Left unclaimed - **`/` on a focused checkbox, radio or button-type `<input>`:** the script ignores it, as it does for any `<input>`. It is unclear whether that counts as "writing elsewhere", so I claim neither. - **`start` after `stop`:** from reading the code, `stop` removes only the page-wide listeners. Starting the same element again would add its own listeners a second time, so Enter would likely submit twice. `CommandBar.razor` never does this, and the brief limited `stop` to keys from the page, so I neither tested nor changed it. | 98513 | 9f0569dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects. The change adds tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs (Tier=process, ScriptCollection) and ticks SAL-PL-16d. It does not touch bar.js or the shared fixture. Each claim in the step's line has a test: opening on focus from outside and on a press, with the box focused; closing on Shift+Tab back to the stand-in, on a press elsewhere and on focus elsewhere; staying open when focus is lost to nothing (a control is disabled); Escape and the close control (by mouse and by key) putting the focus on the stand-in; staying shut until typing or a press (the pinned case shows focus alone does not reopen it); Enter submitting once; Shift+Enter making a line; blank and composing sending nothing (composing uses an event made in the page, with the reason given); `/` and Ctrl+K leading to the box, with `/` and one input event in an empty box; `/` left alone in an input, a textarea, a select and a contenteditable while Ctrl+K is taken in all four; neither key taken with a modal open or when already taken; `open`; `start` twice; and `stop`. The tick is right. - Minor point, not a failure: A_dismissed_panel_opens_when_the_focus_comes_from_elsewhere_again claims that once the focus has gone elsewhere, the dismissed state is cleared. The line does not say this directly. It fits the script's comment ('stays shut while focus moves about the bar') and 'opening on focus from outside', so I accept it. - What I ran: BarScriptTests and TestTierTests together once (48 passed), then BarScriptTests twice more (44 passed each time). None were flaky. The workflow's build and first-tier test checks had already passed. | 38475 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,600 tests passed

## Tool calls

- implement attempt 1: `test` 4, `build` 1, `plan_step` 1
- review attempt 1: `test` 3

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`
