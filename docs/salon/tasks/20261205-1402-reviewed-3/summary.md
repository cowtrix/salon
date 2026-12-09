---
task: 20261205-1402-reviewed-3
address: SAL-TK-225
workflow: reviewed
steps: SAL-PL-19f
stopped: reviewed
started: 2026-12-05T03:02:59Z
ended: 2026-12-05T03:27:57Z
branch: sal/tk-225
base: 058bf6aa98f9ad9d7d77b8a683555b4706a5a2b4
tokens: 251631
by-model: claude-opus-5-5=54477, claude-sonnet-5-5=142677
budget: 0
---

# Task 20261205-1402-reviewed-3

## Task

> Wanted: two made-up worlds for the page (`serve --mock`), which later steps of this plan are looked at in: a redrawn plan view as a vertical tree with shared gates, and a modal for long text. Add scenes only; change nothing in how the page draws.
>
> Where the code is: src/Salon.Mock/Scenes.cs (the `Known` list and the builders; `Plans` shows how a plan with tasks is made through MockWorld.AddPlan), src/Salon.Mock/MockWorld.cs (AddPlan, and LeftToYou and CheckingLanding as ways a plan is adjusted after being added), MockTask.cs (what a task may do: Begin, Start, Say, Finish, Escalate and so on).
>
> Scene `plan-tree`: an approved plan that runs, in which steps c and d each come after both a and b; some step skips a row (it comes directly after a step two or more levels of depth above it); at least one step holds exactly one task; at least one step holds none; and there is a gate.
>
> Scene `long-text`: a long Markdown task description, a long role, a long step result and a long escalation, each of several paragraphs with ordinary Markdown (headings, lists, emphasis, code), so that how they are shown can be judged. The role is that of a step in the task's workflow, the result what a step said at its finish. The page shows escalation text for a plan's escalations (PlanView.Escalations, drawn in src/Salon.UI/World/WorldColumn.razor, where an escalation with no passes shows its Text), so the scene should hold a long one there; AddPlan does not take escalations today. Including a little raw HTML in one of the texts is useful, since a later step must show an agent's HTML as characters.
>
> Tests: a test checks that both scenes are listed and hold what is named above. tests/Salon.UI.Tests/MockTests.cs lists the scene names exactly (The_named_scenes_are_the_ones_the_plan_lists) and has theories that run over every scene (same on every load, mapped as real ones are, the proposal flag matching what is shown, no padded addresses, playing from the caller's clock); other test files under tests/Salon.UI.Tests run over every scene too, among them the plane layout's. The mock does no I/O and reads no clock. The whole test suite is to pass.
>
> Another task of this plan is changing src/Salon.Host at the same time; stay out of it.
>
> The step's line, as the user approved it: **Scenes for these observations.** `src/Salon.Mock/Scenes.cs` gains a scene `plan-tree` (a plan where steps c and d each come after a and b, a step that skips a row, a step with exactly one task, a step with none, and a gate) and a scene `long-text` (a long Markdown task description, role, step result and escalation). A test checks that both are listed and hold what is named here.
>
> This is step SAL-PL-19f of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the two mock scenes, `plan-tree` and `long-text`, and ticked `SAL-PL-19f`. The build passes and all 3508 tests in `Salon.UI.Tests` pass. I didn't run the other test projects; salon's `check` step will.  **`plan-tree`** is an approved, running plan in `demo`:  \| Step \| Comes after \| Tasks \| State \| \|---\|---\|---\|---\| \| a \| – \| 1 \| done \| \| b \| – \| 2 \| done \| \| c \| a, b \| 1 \| running \| \| d \| a, b \| 2 \| running \| \| e \| c \| none \| waiting \| \| f (gate) \| d, e \| none \| waiting \|  The link from d to f is the one that skips a row.  **`long-text`** is one task in a two-step plan. It has a long Markdown description, a long implementer role, a long step result and a long branch escalation on the plan with no passes. The result and the escalation contain raw HTML. The texts are in a new file, `src/Salon.Mock/LongTexts.cs`.  **Other changes** - `MockWorld.Escalate` is new, so a scene can put an escalation on a plan. - The long description is added to `Scenes.Named` so that its task gets a short name, and the test that counts those names now expects 13. - The test that compares the mock world with a freshly mapped one now compares escalations item by item. It compared the lists by reference, and no scene had an escalation before. - Two small helpers in `Scenes.cs` that were local to `Plans` are now shared with `plan-tree`. - I added no packages or project references, and changed nothing in how the page draws or in `src/Salon.Host`.  **What I checked in the browser:** `plan-tree` draws with all six steps. `long-text` shows the role and result as raw text, which is what the later modal step is meant to change, and lists the escalation with its "About" disclosure. These pictures were taken before the last change, which only altered how the long task is named. I did not open the "About" disclosure to see the escalation text: the second `look` was still waiting for the machine and I didn't wait for it. The test does check that the text is there. | 142677 | 7543e6bc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - `plan-tree` (src/Salon.Mock/Scenes.cs, PlanTree) is an approved plan that runs. Steps a and b have nothing before them, and c and d each come after both. e comes after c, and the gate f comes after both d and e. That puts e at row 2 and f at row 3, so the link from d (row 1) to f skips a row. Steps c and a each hold exactly one task, while e and f hold none. I looked at the scene on the plane: all six steps are drawn and the links are as described. - `long-text` (Scenes.cs, LongText; the texts are in src/Salon.Mock/LongTexts.cs) gives the task a long Markdown description. The implement step of the workflow `MockWorkflows.LongRole` has a long role, and the implement step ends with a long result. A new helper, `MockWorld.Escalate`, adds a long `branch` escalation to the plan; it is still with the owner, has no passes and is open. The result and the escalation both contain raw HTML (`<script>`, `<b>`, `<em>`). I looked at the scene: the plan shows its escalation, and the step shows the role and the result. The role shows as one run of text with its Markdown symbols in it, which is the drawing later steps of the plan are meant to change. - The mapping theory in tests/Salon.UI.Tests/MockTests.cs now compares Escalations item by item and leaves them out of the comparison of the whole record. This follows how Marks is already treated, and is needed because WorldView.Of builds a new list for them. The test is no weaker. - Two helpers, `Done` and `Step`, were local to the `Plans` builder; they are now shared by the class, with `Done` renamed to `Merged`. Nothing in `Plans` changes how it behaves. - The new tests check what the plan's step names, and both scene names are added to the exact list of scenes. The count of named descriptions goes up to 13 because the long description now has a name and an icon. The build passed and all 7,337 first-tier tests passed. Nothing under src/Salon.Host or in how the page draws was touched. Step f is ticked in the plan's document, and it is built whole. | 108954 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,337 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 2, `look` 3, `plan_step` 1
- review attempt 1: `build` 1, `look` 3

## Friction

- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- `plan-tree` (src/Salon.Mock/Scenes.cs, PlanTree) is an approved plan that runs. Steps a and b have nothing before them, and c and d each come after both. e comes after c, and the gate f comes after both d and e. That puts e at row 2 and f at row 3, so the link from d (row 1) to f skips a row. Steps c and a each hold exactly one task, while e and f hold none. I looked at the scene on the plane: all six steps are drawn and the links are as described. - `long-text` (Scenes.cs, LongText; the texts are in src/Salon.Mock/LongTexts.cs) gives the task a long Markdown description. The implement step of the workflow `MockWorkflows.LongRole` has a long role, and the implement step ends with a long result. A new helper, `MockWorld.Escalate`, adds a long `branch` escalation to the plan; it is still with the owner, has no passes and is open. The result and the escalation both contain raw HTML (`<script>`, `<b>`, `<em>`). I looked at the scene: the plan shows its escalation, and the step shows the role and the result. The role shows as one run of text with its Markdown symbols in it, which is the drawing later steps of the plan are meant to change. - The mapping theory in tests/Salon.UI.Tests/MockTests.cs now compares Escalations item by item and leaves them out of the comparison of the whole record. This follows how Marks is already treated, and is needed because WorldView.Of builds a new list for them. The test is no weaker. - Two helpers, `Done` and `Step`, were local to the `Plans` builder; they are now shared by the class, with `Done` renamed to `Merged`. Nothing in `Plans` changes how it behaves. - The new tests check what the plan's step names, and both scene names are added to the exact list of scenes. The count of named descriptions goes up to 13 because the long description now has a name and an icon. The build passed and all 7,337 first-tier tests passed. Nothing under src/Salon.Host or in how the page draws was touched. Step f is ticked in the plan's document, and it is built whole."

## Files reported changed

- `src/Salon.Mock/LongTexts.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/NamedTaskAndDeskFixTests.cs`
