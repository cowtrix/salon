---
task: 20261222-1836-assembled-2
address: SAL-TK-661
workflow: assembled
stopped: gate
started: 2026-12-22T07:36:12Z
ended: 2026-12-22T07:52:29Z
branch: sal/tk-661
base: e576bb853eb00c4a8a4056a40119dc7889372fb3
tokens: 151849
by-model: claude-opus-5-5=31216, claude-sonnet-5-5=89417
budget: 0
---

# Task 20261222-1836-assembled-2

## Task

> Make the `look` tool usable for a keyboard-only walk of the page.
>
> ## The problem
> An author in SAL-TK-658 had to take a button with the keyboard alone, and the button sat more than 20 Tab stops from where focus started. It could not do this with `look`, for three reasons:
> - A call has at most 20 steps (`ToolCommands.MostSteps`, `src/Salon.Core/ToolCommands.cs`, around line 111). One `press` step is one key stroke (`LookSteps.cs`).
> - Nothing in the answer says which element holds focus, so after a run of Tabs the author cannot tell where it is.
> - A target must match exactly one element (`TargetRefusal.SeveralMatches`, `src/Salon.Engine/HeadlessBrowser.cs`), so the author cannot start from one of several similar elements. That refusal is right and stays as it is.
>
> A run of separate `type` steps full of tab characters did not count one-to-one either.
>
> ## What is wanted
> 1. **Repeated keys.** A `press` step may give `times`, a whole number from 1 to a bound you choose and state, at least 40. The key is pressed that many times, one stroke after another. A value out of range is refused with a reason, in the style of the other step refusals in `LookSteps.cs`. Without `times`, a step presses once, as now.
> 2. **What holds focus.** Add a step, `focus`, that records what holds focus at that point. Also end every answer with what holds focus after the last step. Name the element the way a person would find it: its role, its accessible name, its tag, and something that tells apart elements of the same name. Take the role and name the way targets are already matched by name and role. Follow focus into iframes and open shadow roots where the page uses them. Say plainly when focus is on the page's body, which means nothing is focused.
> 3. **The tool's description** in `src/Salon.Tools.Mcp/McpToolServer.cs` and the paragraph on `look` in `docs/salon/manual/workflows.md` (around line 202) describe `times` and `focus`.
>
> ## Tests
> Copy the existing tests of `LookSteps` parsing for `times` and `focus`: accepted, refused out of range, and refused on a step other than `press`. Where the browser itself is needed, test with a page that has a few buttons: press Tab `times: N` and assert the focus report names the Nth button. Mark such tests with the tier the existing headless-browser tests use. Look for that tier in the tests of `HeadlessBrowser`.
>
> ## Done when
> An author can press Tab 30 times in one step and read which element holds focus. Both features are described in the tool's description and the manual. The build and the first-tier tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `look` now has `times` on `press` and a `focus` step. Every answer also ends with what holds focus. Pressing Tab 30 times in one step and reading the focused element now works in my browser test.  The build passes. The new parsing tests pass, along with the other `LookToolTests`, `AssemblyTests`, `PromptBuilderTests` and `TextRulesTests`. The new browser test, `Tab_pressed_many_times_in_one_step_leaves_focus_on_the_button_that_many_along_and_the_answer_says_which`, also passes. It carries `Tier=process`, the tier of the `PageLooker` tests in that file, so the first-tier run skips it. I ran it with `everyTier`.  **What I did** - **`times`:** a `press` step may give `times`, a whole number from 1 to 100 (`ToolCommands.MostPresses`). Anything else is refused with "`times` is a whole number from 1 to 100." Giving `times` on a step other than `press` is refused the same way as any other stray field. Without it, the key is pressed once. - **`focus` step:** it takes no fields and records what holds focus at that step. The answer gets a line such as `Focus at step 3: button "Button 3" (<button>, body > button:nth-of-type(3))`. - **Final report:** every answer for a path that loaded ends with `Focus at the end: …`, even a call with no steps. - **Naming:**   - Role and name come from the browser's accessibility tree, the same source targets are matched against.   - The parentheses give the tag and a path: the nearest ancestor's id, or the position from `body`.   - The line adds "in an iframe" or "in the shadow root of `<x>`" where that applies.   - When focus is on the page's body, it says "nothing is focused: focus is on the page's body." - **Descriptions:** I updated the tool description in `McpToolServer.cs`, the matching `look` text in `PromptBuilder.cs`, and the `look` paragraph in `docs/salon/manual/workflows.md`.  **Tests** - **Parsing:** accepted `times` of 1 and 100, refused 0, 101, 2.5 and "3", refused `times` on `click`, and refused a field on `focus`. - **Browser:** a page of 40 buttons. Tab 3 times, then 27 more, then Shift+Tab, and the report names Button 3 and then Button 29. It also covers the body-focused message.  **Not verified** - Focus inside iframes and open shadow roots is in the script but untested. Only iframes of the page's own origin are followed. - I added no test for the `Focus` lines in the printed answer (`StepTools.Looked`).  No packages or project references were added. | 89417 | c894957d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Focus in iframes and shadow roots is untested   The `Focused` script in `src/Salon.Engine/HeadlessBrowser.cs` follows focus through `shadowRoot.activeElement` and same-origin `contentDocument`. `Whereabouts` adds "in an iframe" or "in the shadow root of <x>". No test covers either. I also did not check that `Accessibility.getPartialAXTree` gives a role and name for an objectId inside a same-origin iframe. If it does not, the catch leaves 'an element' with only the tag and the path. The author says the same. - follow-up: The end-of-path focus line skips the origin check   `TryAsync` in `PageLooker.cs` refuses to act on or picture a tab that has gone to another origin, and a `focus` step is checked the same way. The 'Focus at the end' line in `ShootAsync` runs after an undone step too, so it can name an element on a page the repository does not serve. That is minor, but it could skip itself, or say it cannot tell, when the origin has changed. - follow-up: AGENTS.md's list of look steps lacks times and focus   The 'Looking at the page' part of AGENTS.md lists the `look` steps without `times` or `focus`. The task did not ask for this, but agents read that list as context. | 62432 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,525 tests passed

## Tool calls

- implement attempt 1: `search_files` 9, `read_file` 13, `build` 1, `test` 2
- review attempt 1: `read_file` 3, `search_files` 3, `test` 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Focus in iframes and shadow roots is untested   The `Focused` script in `src/Salon.Engine/HeadlessBrowser.cs` follows focus through `shadowRoot.activeElement` and same-origin `contentDocument`. `Whereabouts` adds "in an iframe" or "in the shadow root of <x>". No test covers either. I also did not check that `Accessibility.getPartialAXTree` gives a role and name for an objectId inside a same-origin iframe. If it does not, the catch leaves 'an element' with only the tag and the path. The author says the same. - follow-up: The end-of-path focus line skips the origin check   `TryAsync` in `PageLooker.cs` refuses to act on or picture a tab that has gone to another origin, and a `focus` step is checked the same way. The 'Focus at the end' line in `ShootAsync` runs after an undone step too, so it can name an element on a page the repository does not serve. That is minor, but it could skip itself, or say it cannot tell, when the origin has changed. - follow-up: AGENTS.md's list of look steps lacks times and focus   The 'Looking at the page' part of AGENTS.md lists the `look` steps without `times` or `focus`. The task did not ask for this, but agents read that list as context."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/LookSteps.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/HeadlessBrowser.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
