---
task: 20261214-0123-docs
address: SAL-TK-368
workflow: docs
stopped: gate
started: 2026-12-13T14:24:15Z
ended: 2026-12-13T14:42:38Z
branch: sal/tk-368
base: de3d27b3c6afe0f3e015b040a66a54aab8f48be8
tokens: 273086
by-model: claude-opus-5-5=89370, claude-sonnet-5-5=94346
budget: 0
---

# Task 20261214-0123-docs

## Task

> Two documents still describe lines that the plane no longer draws.
>
> SAL-TK-362, merged on 2026-12-14, removed every line at the plane's top from a repository's centre to its plans, tasks, finished marks and boards. The person: "we should drop the lines between the desk and its plans/steps in the plane view, as the repo circle already relates that relationship."
>
> - `docs/salon/design.md`, section 3, the point that begins "Every task is joined by a line to its repository's centre" (about line 331): say what holds now. At the plane's top no line runs from a repository's centre to what belongs to it, since the repository's circle says so. Lines at the top link one thing to another. Lines inside a scene are as they were. Record the date and the person's words, as the document does elsewhere.
> - `docs/salon/manual/page.md`, line 5, calls each repository "a tree about its Desk". Put what is now true, and mend any other sentence there about such lines.
>
> Check each against `src/Salon.UI/Plane/Plane.razor` as it now is. Change nothing else.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | failed: The task changes two documents, but this step may not write one of them, docs/salon/manual/page.md. The `docs` workflow writes only concepts/**, plans/**, design.md and README.md, so a change to the manual would be put back. Run the task with a workflow that may write docs/salon/manual/page.md as well as design.md, or widen the `docs` workflow. Nothing was changed. Text ready to use, checked against Plane.razor:  page.md line 5: "each repository a tree about its Desk" becomes "each repository a circle about its Desk". No other sentence there needs mending: lines 21 and 27 speak of lines in a scene and of links, and still hold.  design.md section 3: replace the point "Every task is joined by a line ... they are not links of the world." with:  - At the plane's top no line runs from a repository's centre to what belongs to it, since the repository's circle says so. Lines at the top link one thing to another. Lines inside a scene are as they were: in a task's scene, into the first part of its flow and back from the last; in a plan's, into each step that comes after none and out from each gate. Those are the skin's, drawn from what sits inside what, and are not links of the world. (Changed 2026-12-14, SAL-TK-362; the person: "we should drop the lines between the desk and its plans/steps in the plane view, as the repo circle already relates that relationship.")  The bold 2026-11-26 heading above it ("the plane is a tree about each Desk") and its quote can stay as dated history. | 45381 |  |
| write | 2 | claude-sonnet-5-5 | passed: I've updated the point in section 3 of `docs/salon/design.md`, checked it against `Plane.razor`, and recorded the change description. All that's left is my closing report.  As the retry note asked, I changed only `design.md`. That point now says:  - At the plane's top, no line runs from a repository's centre to what belongs to it. - Lines at the top link one thing to another. - Lines inside a task's or plan's scene are unchanged.  It also records SAL-TK-362, 2026-12-14 and the person's words. The old point's mention of lines to an opened task's parts and an agent's attempts is gone, as `Plane.razor` draws no such lines at the top. The dated heading "the plane is a tree about each Desk" and its quote stay as history.  **Left undone:** `docs/salon/manual/page.md` line 5 still calls each repository "a tree about its Desk". The retry note leaves it to another task. The wording I'd suggest is "each repository a circle about its Desk".  **Not verified:** I couldn't build or run anything, so I checked the text against the source only, not the rendered page. | 26183 | 44abf71d |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/design.md:332-335: the account of lines inside a scene is wrong as written. "Lines inside a scene are as they were: in a task's scene, into the first part of its flow and back from the last; in a plan's, into each step that comes after none and out from each gate. Those are the skin's ... and are not links of the world" reads as the whole list of a scene's lines, and so says that no line in a scene is a link of the world. Most are. `Plane.razor:74-79` draws `Links(...)` in a scene as well as at the top: hand-overs, reviews and send-backs between a task's parts, and the waits and holds between a plan's steps (made in `WorldView.cs:327-332` and `573-602`). `Plane.razor:63-70` also draws `layout.Joins`, which are links of the world. Only the lines of `Flow` (`Plane.razor:531-574`) are the skin's own. Mend: say that a scene draws the links between its parts, and that besides them the skin draws lines of its own between what holds the scene and what is in it. The present list and "drawn from what sits inside what, and are not links of the world" can then follow, said of those lines alone. - No fault, for the record: the rest of the point is right. No line runs from a repository's centre to what belongs to it at the top (`Plane.razor:73`). The listed flow lines match `Flow`. The date, SAL-TK-362 and the person's words match the task. Only design.md changed, as the retry note of 2026-12-14 asked, so `docs/salon/manual/page.md:5` still saying "a tree about its Desk" is not counted against this change. I checked by reading the source; I did not see the page drawn. | 84778 |  |
| write | 3 | claude-sonnet-5-5 | passed: I rewrote the point in section 3 of `docs/salon/design.md` that now begins "At the plane's top no line runs from a repository's centre". I changed no other file.  **What it now says:** - At the plane's top, no line runs from a repository's centre to what belongs to it, because the repository's circle says so. Lines at the top link one thing to another. - Lines inside a scene are as they were:   - A scene draws the links between its parts.   - A step's scene, or that of a step's task, also draws the links to the steps before and after it.   - The plane draws its own lines between what holds a scene and what is in it: into and back from a task's flow, into a plan's first steps and out from its gates. Only these are described as not being links of the world. - It records the change as 2026-12-14, SAL-TK-362, with the person's words.  This fixes the review's finding: the last version read as though no line in a scene was a link of the world.  **Left undone:** line 5 of `docs/salon/manual/page.md` still calls each repository "a tree about its Desk". The retry note of 2026-12-14 leaves that file to another task. My suggested wording is "each repository a circle about its Desk".  **Not verified:** I checked the text against `Plane.razor` and related source only. I didn't build, run tests or see the page drawn. | 22782 | ffe2caa0 |
| review | 2 | claude-opus-5-5 | passed: - The earlier finding is mended. docs/salon/design.md:331-340 now says a scene draws the links between its parts. A step's scene, or its task's, also draws the links to the steps before and after it, which matches `layout.Joins` (PlaneLayout.cs:690-714). Only the lines between what holds a scene and what is in it are called the skin's own and not links of the world, which matches `Flow` (Plane.razor:531-574). - The account of the plane's top is right. `Flow` and `Joins` are drawn only where there is a bound, so only `Links` draws at the top (Plane.razor:42-79). Every link WorldView.cs makes runs between steps of plans or parts of tasks, none from a repository's centre. The date, SAL-TK-362 and the person's words match the task. - Minor, does not block: design.md:333-334 leaves out one kind of line. A plan's scene also draws a link from each step of another plan that one of its steps waits on (`PlaceWaitedOn`, PlaneLayout.cs:724-759; `AcrossOf`, Plane.razor:413). Nothing the text says is false, and the task asked only that lines inside a scene be said to be as they were. - Left for another task, as the retry note of 2026-12-14 asks: docs/salon/manual/page.md is unchanged, so its line 5 still needs mending. Only design.md changed. - Not verified: I checked by reading the source. I did not see the page drawn, and I ran no build or tests. | 93962 |  |

## Texts that judged

- review attempt 2: role `F8F8C9B6EB895510`, templates `30799FE711FB4A56`

## Loops

- review back to write, iteration 1

## Escalations

- write: Cannot be done as asked: The task changes two documents, but this step may not write one of them, docs/salon/manual/page.md. The `docs` workflow writes only concepts/**, plans/**, design.md and README.md, so a change to the manual would be put back. Run the task with a workflow that may write docs/salon/manual/page.md as well as design.md, or widen the `docs` workflow. Nothing was changed. Text ready to use, checked against Plane.razor:

page.md line 5: "each repository a tree about its Desk" becomes "each repository a circle about its Desk". No other sentence there needs mending: lines 21 and 27 speak of lines in a scene and of links, and still hold.

design.md section 3: replace the point "Every task is joined by a line ... they are not links of the world." with:

- At the plane's top no line runs from a repository's centre to what belongs to it, since the repository's circle says so. Lines at the top link one thing to another. Lines inside a scene are as they were: in a task's scene, into the first part of its flow and back from the last; in a plan's, into each step that comes after none and out from each gate. Those are the skin's, drawn from what sits inside what, and are not links of the world. (Changed 2026-12-14, SAL-TK-362; the person: "we should drop the lines between the desk and its plans/steps in the plane view, as the repo circle already relates that relationship.")

The bold 2026-11-26 heading above it ("the plane is a tree about each Desk") and its quote can stay as dated history.

## What the human did

- after write escalated, had write run again: Change only docs/salon/design.md, with the text you wrote for section 3. Leave docs/salon/manual/page.md: another task will change it. The task is done when design.md is.

## Friction

- stopped: write attempt 1: escalated: "Cannot be done as asked: The task changes two documents, but this step may not write one of them, docs/salon/manual/page.md. The `docs` workflow writes only concepts/**, plans/**, design.md and README.md, so a change to the manual would be put back. Run the task with a workflow that may write docs/salon/manual/page.md as well as design.md, or widen the `docs` workflow. Nothing was changed. Text ready to use, checked against Plane.razor:  page.md line 5: "each repository a tree about its Desk" becomes "each repository a circle about its Desk". No other sentence there needs mending: lines 21 and 27 speak of lines in a scene and of links, and still hold.  design.md section 3: replace the point "Every task is joined by a line ... they are not links of the world." with:  - At the plane's top no line runs from a repository's centre to what belongs to it, since the repository's circle says so. Lines at the top link one thing to another. Lines inside a scene are as they were: in a task's scene, into the first part of its flow and back from the last; in a plan's, into each step that comes after none and out from each gate. Those are the skin's, drawn from what sits inside what, and are not links of the world. (Changed 2026-12-14, SAL-TK-362; the person: "we should drop the lines between the desk and its plans/steps in the plane view, as the repo circle already relates that relationship.")  The bold 2026-11-26 heading above it ("the plane is a tree about each Desk") and its quote can stay as dated history."
- waited: write attempt 1: the escalation stood 6 min until it was acted on
- waited: 6 min in all to start or for the machine's resources
- nothing new: write attempt 3: changed no file that its earlier attempts had not; 22782 weighted tokens
- review finding: review attempt 2: passed with findings: "- The earlier finding is mended. docs/salon/design.md:331-340 now says a scene draws the links between its parts. A step's scene, or its task's, also draws the links to the steps before and after it, which matches `layout.Joins` (PlaneLayout.cs:690-714). Only the lines between what holds a scene and what is in it are called the skin's own and not links of the world, which matches `Flow` (Plane.razor:531-574). - The account of the plane's top is right. `Flow` and `Joins` are drawn only where there is a bound, so only `Links` draws at the top (Plane.razor:42-79). Every link WorldView.cs makes runs between steps of plans or parts of tasks, none from a repository's centre. The date, SAL-TK-362 and the person's words match the task. - Minor, does not block: design.md:333-334 leaves out one kind of line. A plan's scene also draws a link from each step of another plan that one of its steps waits on (`PlaceWaitedOn`, PlaneLayout.cs:724-759; `AcrossOf`, Plane.razor:413). Nothing the text says is false, and the task asked only that lines inside a scene be said to be as they were. - Left for another task, as the retry note of 2026-12-14 asks: docs/salon/manual/page.md is unchanged, so its line 5 still needs mending. Only design.md changed. - Not verified: I checked by reading the source. I did not see the page drawn, and I ran no build or tests."

## Files reported changed

- `docs/salon/design.md`
