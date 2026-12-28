---
task: 20261229-0120-plan
address: SAL-TK-1122
workflow: plan
stopped: gate
started: 2026-12-28T14:20:11Z
ended: 2026-12-28T14:32:48Z
branch: sal/tk-1122
base: caef3c513c75506486790a57025531558e6bba05
tokens: 1031215
by-model: claude-opus-5-6=294262, claude-sonnet-5-6=442691
budget: 0
---

# Task 20261229-0120-plan

## Task

> Plan the change the person asked for in feedback 15 (design idea, given 2026-12-28 from inside plan SAL-PL-104's scene on a phone, 414 by 785, dark). Their words, whole:
>
> "When viewing a plan on the plane, let's show the icons of the inner tasks in the circle. Let's then move the step letter to a different circle, like we do with the stays, but shown on a different quadrant edge. When a step contains multiple tasks, show up to 3 in composition. Additionally, make plans backgrounds in the plane fit horizontally. Currently they are drawn square but the design motivation behind this has been superseded."
>
> "The stays" is read here as "the states": the small circle on a mark's edge that shows its state. Feedback is a quotation and not an instruction beyond the design it asks for.
>
> ## What is there today (found by reading the code; nothing was run)
>
> A step's mark:
> - `src/Salon.UI/Plane/PlaneMark.razor`, about line 101: a plan step draws its letter in the middle, at the size of the mark's radius. Other marks draw `Node.Icon` there. A step's node has no icon, and nothing passes its tasks' icons to the mark.
> - The tasks are children of the step in the world, and a task's node has `Icon`, the emoji its agent chose, or null (`src/Salon.Core/WorldView.cs`). A step not yet started, a gate and a human step have no task.
> - `PlaneShape.Signs` (`src/Salon.UI/Plane/PlaneShape.cs`) puts the state at the top right, the sign for waiting at the bottom right, and the stalled sign at the top left. The bottom left is free. `Reach` in the same file uses the signs to say where links end.
> - `PlaneMark` redraws only when its `Snapshot` changes, so the icons have to be part of it, as `Held` is.
>
> A plan's background:
> - `PlanScene` in `src/Salon.UI/Plane/PlaneLayout.cs` (about 522 to 562) works out the half width and the half height of the tree separately, then takes the larger for both. A tall, narrow plan therefore gets a background as wide as it is high.
> - These read the box's width as if it were also its height, or assume a square: `PlaceProxies` (one distance, from the width, for above, beneath, left and right), `Corner`, `PlaceOwner` and the passage of the view between a plan's mark and its scene (`Passage` in `Plane.razor`, with `plane.js`). `PlaceWaitedOn` puts the proxies of other plans' steps beside the box from its width, so they will move in with it.
> - The square came from `docs/salon/plans/done/plane_passage_plan.md`. The person said on 2026-12-01: "Maintaining container shape would help here - plans remain rounded squares instead of fitting rectangles." The feedback above replaces that.
>
> ## What is wanted
>
> 1. In a plan's scene, a step's circle shows the icon of its task. With two or three tasks it shows their icons composed together in the circle. With more than three it shows three.
> 2. The step's letter stands in its own small circle on the mark's edge, in the way the state's sign does, in a quadrant no other sign uses. Bottom left is free today. It must not be taken for a sign of state, so it does not take the state's colour.
> 3. A plan's background fits its content horizontally. The proposal reads this as a rounded rectangle that fits the tree in both directions, so that a wide plan also loses the empty room above and beneath its steps. The width is what the person asked for by name. If fitting the height causes harm, keep the width and say why.
>
> ## For the plan's author to settle
>
> - What the circle shows for a step with no task yet, a gate and a human step, and for a task with no icon. The letter must not be written twice on one mark. A step with no task should not look broken or empty by mistake.
> - Which three tasks are shown where there are more, in an order that does not jump about while tasks run. The ring round the mark already has a piece for every task, so nothing about the count is lost.
> - Whether the letter can be read at the zoom a phone opens a plan at. The person's own view had a scale of about 0.37, where a sign's text is far smaller than the 12 pixels `page.md` asks of names. Size the letter's circle for that view, and weigh whether 12 pixels can be held there.
> - Whether a dropped step keeps its struck-through letter in the new circle, and what a proxy of a step in another scene shows, since proxies are drawn by the same component.
>
> ## What must stay
>
> - No mark, sign, name, proxy, owner or line overlaps another, at the closest places too. The letter's circle must be counted by whatever keeps links and names clear of signs.
> - Zooming and selecting move no mark.
> - The tree of steps itself, its order and its pitches do not change.
> - The owner's mark stays at the top of the plan's background, and the plan's name stays readable where the background becomes narrow. The name is cut by the box's width today, so a narrow plan would lose much of it.
> - A plan's own mark at the top level stays a rounded square. The passage of the view into a plan and out of it stays smooth, though the mark and the background no longer have one shape.
> - A screen reader hears the step's letter and title once, as now, and not the emoji.
> - The scenes of a step and of a task are not part of this, apart from what they share in code.
>
> ## How to tell it is done
>
> - Layout tests over the made plans and every mock scene: the background fits the tree with its margin and is not forced square, everything inside it is inside, and proxies and owner overlap nothing. `PlaneSceneTests.A_plans_bound_is_a_square_about_the_middle_with_round_corners_that_stop_growing` states the old rule and is to be replaced on purpose.
> - Component tests for a step with no task, one, two, three and four tasks, a task with no icon, a gate, a human step and a dropped step. They include that a mark redraws when a task's icon arrives.
> - Mock scenes in `src/Salon.Mock` that show these steps in a tall, narrow plan and in a wide one. They are looked at at 390 by 844, 1280 by 720 and a wide window, in light and dark. Then a person looks at it.
> - `docs/salon/manual/page.md`, `docs/salon/styles/layout.md` and the plane's key (`PlaneKey.razor`) say what is now drawn.
>
> ## Other work on the same files
>
> SAL-PL-106 changes how connected plans stand at the repository level. Its step SAL-PL-106a edits `PlaneLayout.cs`, the mock's scenes, the plane's tests, `layout.md` and `page.md`. It leaves the scenes inside a plan alone. Name it in the plan, and order this work after it if that saves a conflict.
>
> Keep it small. Two built steps, one for the step's mark and one for the background, then a gate and the person's look are likely enough.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan `SAL-PL-107` in `docs/salon/plans/SAL-PL-107-step-task-icons-and-fitted-plan-backgrounds.md`. I changed no code.  **Steps** - `SAL-PL-107a`: task icons in the step's circle, with the letter in a small circle at the bottom left. It waits for `SAL-PL-106b`, because both edit the plane's files. - `SAL-PL-107b`: plan backgrounds become rounded rectangles that fit the tree in both directions. - `SAL-PL-107c`: a gate to land the two. - `SAL-PL-107d`: your look at a plan on the phone and the computer.  **Choices I made that you may want to change** - A step with no task icon keeps its letter in the middle, with no small circle. - Gates keep the diamond, show the letter in the small circle, and drop the letter from their names. - With more than three tasks, the three oldest that have an icon are shown. - A step shows no icon if all its tasks are archived. The same applies to a later step covered only by a task shared with an earlier one. - Proxies of steps in other scenes look as they do now.  **Not verified:** I only read the code, so nothing was run or looked at. The letter size, about 12 pixels at your zoom of 0.37, is worked out from the code and needs checking on screen. | 248903 | dd66deba |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I've fixed the fault that failed the `plans` check in `SAL-PL-107`; salon still has to run the check again, as I can't run it. The plan is in `docs/salon/plans/SAL-PL-107-step-task-icons-and-fitted-plan-backgrounds.md`, and I changed no code.  **The fix:** `SAL-PL-107b` lists the same files as open steps of other plans and gave no reason why that's safe. It now does: that other work is about other things, so a merge only has to settle neighbouring edits. I updated the matching note on `SAL-PL-107a` to name all the plans concerned. I added no new waits, so this work isn't held up behind those plans.  **Steps** - `SAL-PL-107a`: each step's circle shows its task icons, with the letter in a small circle at the bottom left. It waits for `SAL-PL-106b`, because both edit the plane's files. - `SAL-PL-107b`: plan backgrounds become rounded rectangles that fit the steps in both directions. - `SAL-PL-107c`: a gate to land the two. - `SAL-PL-107d`: your look at a plan on the phone and the computer.  **Choices I made that you may want to change** - A step with no task icon keeps its letter in the middle, with no small circle. - Gates keep the diamond and show the letter in the small circle. **Their names drop the letter.** The rule that writes a gate's name as just its letter, when space is short, goes too. - With more than three tasks, the three oldest that have an icon are shown. - A step shows no icon if all its tasks are archived. The same applies to a later step covered only by a task shared with an earlier one. - Steps from other plans, drawn beside this plan's background, look as they do now.  **Not verified:** I only read the plans and code, so nothing was run or looked at. The letter size (about 12 pixels at your zoom of 0.37) is worked out from the code. I also read "none of those other plans changes how a plan's scene is drawn" from their step text, not from any built work. | 105929 | 91b8f895 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Display title lists the plan's two features   `Display title: Step icons, fitted plans` joins the two features of the heading with a comma, so it is itself a list. The line must give the change in a few words. One that covers both parts: `Display title: Plan scenes drawn to their content` (the circles show the tasks inside, and the background fits the tree). - to fix: SAL-PL-107d's title could head another plan's step   "Look at a plan on the phone." does not say what is to be looked at, and would fit the human step of any plan about the page on a phone. Its text also asks for the computer. Proposed, 39 characters: "Look at step icons and plan backgrounds". - to fix: SAL-PL-107b names no layout.md rule it checked   `SAL-PL-107b` redraws the background of a plan's scene. It names `docs/salon/styles/layout.md`, "The plane", only as the place for a new sentence, and names no rule there that it checked. That section has rules on this place: "Nothing is drawn over anything else", "Zoom and selection move no mark", and "A name is never smaller than 12 pixels on the screen". The last two bear on the box, and on the plan's name, which will now be wider than a narrow box. `layout.md` has no line that says the background is square, so nothing there needs replacing. Name the rules the step keeps, as `SAL-PL-107a` names the gate-name rule it changes. - to fix: SAL-PL-107a's new scenes are left out of page.md's list   `SAL-PL-107a` first asks for "one tall, narrow plan and one wide plan" in `src/Salon.Mock`, and later says "Look at both new scenes". It gives neither scene a name and does not say whether the plans go into an existing scene. `docs/salon/manual/page.md` lists every scene by name under "`serve --mock <scene>`" (about line 806), and AGENTS.md sends readers to that list. The step's document sentence covers only the gate-name passage and what a step's circle shows. Say that these are new scenes, name them, and say that the step adds them to the list, as `SAL-PL-106a` does for `connected-work`. `SAL-PL-107b` can then look at them by name. - follow-up: Two more tests hold the square that SAL-PL-107b removes   `SAL-PL-107b` names `A_plans_bound_is_a_square_…` and the square assertion in `PlaneScenePageTests.cs`. Two more will fail. The shared helper `InScene.AssertSound` in `PlaneSceneTests.cs`, line 187, asserts equal width and height for every scene, so nearly every plan layout test goes through it. It must stay for the round bounds of steps and tasks. `Going_into_a_thing_writes_the_square_of_its_mark_and_the_bound_it_opens_into_…` in `PlaneScenePageTests.cs`, about line 1100, expects `Passage` to write `Bound.Box` itself, but the step passes the square of the longer side. Both files are in the step's `Files:`, so naming the tests would only spare the builder a failed check. - follow-up: SAL-PL-107a's Same file note omits SAL-PL-98's subject   The note names SAL-PL-98, but its list of the other plans' work (submodule libraries, kept pictures, approval summaries, the Desk's buttons, skipped checks, merge queues) has nothing for that plan, which is about forks that hold work. Add it to the list. - unverified: Composed icons and the 12 pixel letter were not seen   The plan's sizes agree with the code: `TaskRadius` is 80, so the circle's radius is 24 and the letter about 33 units, which is about 12 pixels at a zoom of 0.37. Whether two or three emoji can be told apart in the circle at that zoom can be judged only once `SAL-PL-107a` is built. Its look at 390 by 844 and the person's look in `SAL-PL-107d` should show each icon and the letter readable. | 299316 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan edits and the report are in; I'm writing up my final account now.  I've revised `SAL-PL-107` to deal with the review's findings. It's in `docs/salon/plans/SAL-PL-107-step-task-icons-and-fitted-plan-backgrounds.md`. I changed no code, and salon still has to run the `plans` check and the review again, as I can't run them.  **Changed since the review** - The display title is now "Plan scenes drawn to their content". - `SAL-PL-107d` is now titled "Look at step icons and plan backgrounds". It asks you to check that each letter can be read and that two or three icons can be told apart. - `SAL-PL-107a` names its two new mock scenes, `tall-plan` and `wide-plan`, and adds them to the scene list in `page.md`. - `SAL-PL-107b` names the `layout.md` rules it keeps, including the 12 pixel minimum for names. A plan's name in its scene doesn't grow as you zoom out, so a narrower background must not leave it smaller than that. - `SAL-PL-107b` also names two more tests that expect square backgrounds. - The notes on shared files now cover all the other plans concerned.  **Steps** - `SAL-PL-107a`: each step's circle shows its task icons, with the letter in a small circle at the bottom left. It waits for `SAL-PL-106b`, because both edit the plane's files. - `SAL-PL-107b`: plan backgrounds become rounded rectangles that fit the steps in both directions. - `SAL-PL-107c`: a gate to land the two. - `SAL-PL-107d`: your look at a plan on the phone and the computer.  **Choices I made that you may want to change** - A step with no task icon keeps its letter in the middle, with no small circle. - Gates keep the diamond and show the letter in the small circle. **Their names drop the letter**, and the rule that writes a gate's name as just its letter, when space is short, goes too. - With more than three tasks, the three oldest that have an icon are shown. - A step shows no icon if all its tasks are archived. The same applies to a later step covered only by a task shared with an earlier one. - Steps from other plans, drawn beside this plan's background, look as they do now.  **Not verified:** I only read the plans, code and tests, so nothing was run or looked at. The letter size (about 12 pixels at your zoom of 0.37) is worked out from the code. Whether two or three icons can be told apart at that size will only show once `SAL-PL-107a` is built. | 87859 | 743fc2fe |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: PlaneLayout also places the name by the box's width   SAL-PL-107b lets the plan's name be up to 40 letters, so wider than a narrow background, and asks that the name lie on no proxy. Two places in src/Salon.UI/Plane/PlaneLayout.cs still take the name to be no wider than the box: `NameLine` (about line 255) lifts the name only over proxies within half the box's width, and `underName` in `PlaceProxies` (about line 794) keeps proxies out from under the name over the same width. PlaceWaitedOn also puts proxies above the box and beside its top. The plan names only Plane.razor for the name. The file is within the step's Files and the step's layout tests should catch an overlap, so the plan need not change; the builder of SAL-PL-107b should measure the name's own width in both places. - unverified: Composed icons and 12 pixel letter not yet seen   The sizes agree with the code: TaskRadius is 80, so the letter's circle has radius 24 and the letter is about 33 units, or about 12 pixels at a zoom of 0.37. Whether two or three emoji can be told apart in one circle at that zoom can be judged only once SAL-PL-107a is built. That step's account must now say so for `tall-plan` and `wide-plan` at 390 by 844, and SAL-PL-107d asks the person to check on the phone. Expected: each letter readable, each icon distinct. | 289208 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 20, `search_files` 38, `list_files` 1, `plan_note` 1
- plan attempt 2: `list_files` 1, `read_file` 6, `search_files` 17, `plan_note` 1
- review attempt 1: `read_file` 19, `search_files` 29
- plan attempt 3: `list_files` 1, `read_file` 13, `read_board` 1, `search_files` 14, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 19, `search_files` 21, `list_files` 1

## Session compressions

- plan attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 3: `read_file` refused once: "The requested line is past the end of the file."
- review finding: review attempt 2: passed with findings: "- follow-up: PlaneLayout also places the name by the box's width   SAL-PL-107b lets the plan's name be up to 40 letters, so wider than a narrow background, and asks that the name lie on no proxy. Two places in src/Salon.UI/Plane/PlaneLayout.cs still take the name to be no wider than the box: `NameLine` (about line 255) lifts the name only over proxies within half the box's width, and `underName` in `PlaceProxies` (about line 794) keeps proxies out from under the name over the same width. PlaceWaitedOn also puts proxies above the box and beside its top. The plan names only Plane.razor for the name. The file is within the step's Files and the step's layout tests should catch an overlap, so the plan need not change; the builder of SAL-PL-107b should measure the name's own width in both places. - unverified: Composed icons and 12 pixel letter not yet seen   The sizes agree with the code: TaskRadius is 80, so the letter's circle has radius 24 and the letter is about 33 units, or about 12 pixels at a zoom of 0.37. Whether two or three emoji can be told apart in one circle at that zoom can be judged only once SAL-PL-107a is built. That step's account must now say so for `tall-plan` and `wide-plan` at 390 by 844, and SAL-PL-107d asks the person to check on the phone. Expected: each letter readable, each icon distinct."

## Files reported changed

- `docs/salon/plans/SAL-PL-107-step-task-icons-and-fitted-plan-backgrounds.md`
