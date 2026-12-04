---
task: 20261204-1114-reviewed
address: SAL-TK-166
workflow: reviewed
steps: SAL-PL-16e
stopped: reviewed
started: 2026-12-04T00:14:37Z
ended: 2026-12-04T00:40:17Z
branch: sal/tk-166
base: d361f920987aa9a2f429e399435bd78f3dd0394a
tokens: 240367
budget: 0
---

# Task 20261204-1114-reviewed

## Task

> Give the `look` tool steps, so that an agent can click, type, press, turn the wheel, drag, wait and take pictures between. This is step SAL-PL-16e of docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md; read the whole document. The section "The words" is the user's own choice: the `do` values and what each needs, the limits, the parameter's description and the wording of a step that cannot be done. Follow it exactly. The step's line is added to this brief and sets the scope. Only src/** and tests/** may be written; no new package, no new project, no change to salon.json. Don't write AGENTS.md or docs/salon/design.md.
>
> What is there:
> - src/Salon.Core/ToolCommands.cs: `Looking` turns the call's list of strings (view, dark, width, height, then paths) into a `LookRequest` or a refusal. How steps travel in that list is yours to choose, but `ViewAndPaths` must still give the right view and paths: `LookMade.Of` (TaskState.cs) reads them from the logged call, and logs already written must read as before.
> - src/Salon.Tools.Mcp/McpToolServer.cs: `Look` declares the parameters.
> - src/Salon.Core/PromptBuilder.cs: the line for `look` in what a step is told of its tools. If approved text in the tests holds that line, bring it in step.
> - src/Salon.Engine/StepTools.cs: carries the call out through `IPageLooker`; `Looked` writes the result, which must now name each path's pictures in order.
> - src/Salon.Engine/PageLooker.cs: `ShootAsync` loads a path, waits `Settle` and takes one picture; `LookedPage` holds one file.
> - src/Salon.Engine/HeadlessBrowser.cs (step a, merged): `BrowserTab` has FindAsync, ClickAsync, HoverAsync, TypeAsync, PressAsync, WheelAsync, DragAsync and PictureAsync. A target is `PageTarget.Named(name, role)` or `PageTarget.Selected(css)`. A refusal is a `TargetRefusedException` carrying the kind, the count, `Others` and `CoveredBy`; its own message is not the wording of "The words", so word it from those. `Others` holds every named thing of the page when no role was asked, so choose from it what the message lists. Other things can fail too, such as a selector that does not parse or a key that `PressAsync` does not know (it throws InvalidOperationException): each is a step that cannot be done, not a lost call.
>
> What must hold: every refusal the line lists is made before anything starts. `look` keeps the refusals, record and claims it has, and the browser still reaches nothing but this machine; a step acts only on the page the repository's own command serves. A call with no `steps` behaves as now, with the same file names and result text. A step that cannot be done ends that path's steps and keeps the pictures taken before it; other paths go on. Where the last step is not `picture`, salon waits one second and takes one, and that picture counts toward the 12.
>
> Other plans also change StepTools.cs, McpToolServer.cs and PromptBuilder.cs: change only what concerns `look` there. Other tasks of this plan are adding script tests in tests/Salon.Engine.Tests/Scripts/ on the same fixture, so keep changes to the shared fixture and to HeadlessBrowser to what you need.
>
> Tests, as the line gives them: the reading and each refusal in tests/Salon.Core.Tests; `StepTools` with a looker that starts nothing (tests/Salon.Engine.Tests/LookToolTests.cs has a fake looker); the tool server's parameter; and, with [Trait("Tier", "process")], a real `PageLooker` acting on a page of the test's own (PageLookerTests.cs shows how one is served), with pictures between short waits that differ while something moves. The task's `test` check runs only the first tier, so run PageLookerTests, your `process` tests and TestTierTests by name with `test`, and say in your last message what you ran and how it went.
>
> The step's line, as the user approved it: **`look` takes steps.** `ToolCommands.Looking` reads `steps` as "The words" give them into the `LookRequest`, and refuses, before anything starts, an unknown `do`, a missing or extra field, a target with both `name` and `css`, `ms` out of range, more than 20 steps and more than 12 pictures over the paths. `McpToolServer.Look` has the parameter with its description, `PromptBuilder` says what steps do, and `PageLooker` runs them on each path with what SAL-PL-16a defines. A path may then give several pictures, each in a file of its own, named in the result in order. A step that cannot be done ends that path's steps, keeps its pictures and is said as under "The words"; other paths go on. A call with no `steps` behaves as now. Changes `src/Salon.Core/ToolCommands.cs`, `PromptBuilder.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Engine/PageLooker.cs` and `StepTools.cs`. Tests: the reading and each refusal in `Salon.Core.Tests`; `StepTools` with a looker that starts nothing; the tool server's parameter; and, in the `process` tier, a looker acting on a page of the test's own, with pictures between short waits that differ while something moves.
>
> This is step SAL-PL-16e of the plan in docs/salon/plans/SAL-PL-16-scripts-tested-by-running.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `look` now takes `steps`, and plan step SAL-PL-16e is ticked. The build passes with exit code 0, and so do the tests listed below.  ## What changed - **Reading and refusals** (new file `src/Salon.Core/LookSteps.cs`, and `ToolCommands.cs`): steps are read as "The words" give them. Everything on the step line's refusal list is refused before anything starts. So are `role` without `name`, a field given twice, a badly formed `by`, and a list that isn't one. - **How steps travel:** they are one extra string after the paths, `steps:` followed by the JSON. A call without steps is passed on and logged as before, and `ViewAndPaths` leaves the extra string out. - **Running them** (`PageLooker.cs`): the steps run on each path. A step that can't be done ends that path's steps, keeps the pictures already taken, and is worded as in the plan. Other paths go on. - **Result** (`StepTools.cs`): each path's pictures are listed in order. The exit code is 1 if any step couldn't be done. - **Tool and prompt:** `McpToolServer.Look` has the `steps` parameter with your description, and the `look` line in `PromptBuilder` says what steps do. - No new package or project, and `HeadlessBrowser` and the shared script fixture are unchanged.  ## Choices I made that the plan didn't settle - **File names:** with steps, pictures are named `{call}-{path}-{n}.png`. Without steps they are still `{call}-{path}.png`. - **Leaving the served page:** before every step except `wait`, salon checks that the tab is still on the served port at `127.0.0.1` or `localhost`. If not, the step is said as one that can't be done. - **After a failed step:** no final picture is taken for that path. - **"… on the page:" list:** it shows the role asked for. With no role, it shows textboxes for `type` and buttons for anything else. It stops at 20 names.  ## Tests run - **By name** (`LookToolTests`, `PageLookerTests`, `TestTierTests`, `ServerTests`): 119 passed, none failed or skipped (Core 61, Tools.Mcp 25, Engine 33). This includes the `process` tests, where a real browser acts on a page of the test's own: pictures taken between short waits differ while a bar moves, and a failed step keeps its pictures while the other path goes on. - **`test` with nothing selected:** all passed (Providers.ClaudeCode 76, Host 70, Core 1968, Engine 1190, UI 3332).  I didn't try `look` with steps through the salon tool itself against the project's own pages. `AGENTS.md` and `docs/salon/design.md` are left for SAL-PL-16h, as the brief says. | 192119 | bf0aa4b0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. The change does what step SAL-PL-16e asks, and the tick in the plan's document is right: every part of the step's line is built. - Reading the steps (`src/Salon.Core/LookSteps.cs`, `ToolCommands.Looking`): the steps travel as the last string of the call, after the paths, starting with `steps:`. No path can start that way, because a path must begin with '/'. So `ViewAndPaths` still gives the right view and paths, and logs already written read as before; a test checks both kinds of logged call. Each refusal the line lists is made before anything starts: an unknown `do`, a missing or extra field, a target with both `name` and `css`, `ms` outside 1 to 10000, more than 20 steps, and more than 12 pictures over the paths. The count of pictures includes the one salon takes when the last step is not `picture`. The rest of the reading follows "The words". - The tool server (`McpToolServer.Look`): the `steps` parameter has the user's description word for word. It reuses the existing `Raw` helper, so steps given as a list and steps given as text both reach `Looking` the same way. A test checks both, and the description. - `PromptBuilder`: the `look` line now says what steps do, using the limits from `ToolCommands`. No approved text in the tests holds that line, so none needed bringing in step. - `PageLooker`: a call with no steps keeps the same file name (`{call}-{n}.png`), the same title and the same failure text. With steps, each picture gets its own file (`{call}-{n}-{k}.png`) and they are kept in order. When the last step is not `picture`, salon waits 1 second and takes one. A step that cannot be done ends that path's steps, keeps the pictures taken before it, and is said in the form of "The words"; other paths go on. A selector that does not parse and a key the browser does not know are both treated as steps that cannot be done, not as a lost call. Before each step that acts or takes a picture, salon checks the tab is still on the page the repository's command serves. - `StepTools.Looked`: names each path's pictures in order, then the step that could not be done if there was one. The call succeeds only when every path has a picture and every step was done. With no steps, the result text is the same as before. - Tests run by name with `test`: PageLookerTests (process tier, including the 4 new tests that act on a page of the test's own), LookToolTests in Salon.Core.Tests and Salon.Engine.Tests, TestTierTests, and Salon.Tools.Mcp.Tests.ServerTests. All passed: 61 in Core, 25 in Mcp and 33 in Engine. | 48248 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,636 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/LookSteps.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
