---
task: 20261224-2140-reviewed
address: SAL-TK-820
workflow: reviewed
steps: SAL-PL-77c
stopped: reviewed
started: 2026-12-24T10:40:15Z
ended: 2026-12-24T10:52:44Z
branch: sal/tk-820
base: d423e01fc2bffb95bf13343e08f34c5456871fa3
tokens: 101033
by-model: claude-opus-5-6=33719, claude-sonnet-5-6=33595
budget: 0
---

# Task 20261224-2140-reviewed

## Task

> **What is wanted**
>
> The scene `long-conversation` is in the branch. Two texts are to say so, so that whoever writes or reviews a change to the conversation comes to use it. Only text changes: `AGENTS.md` and `docs/salon/manual/page.md`.
>
> **Where to start**
>
> - `AGENTS.md`, "Looking at the page" (from line 111). It says how `look` is called, names some scenes and lists the steps. Agents read it before they work, so keep the addition to one short paragraph at the end of that section.
> - `docs/salon/manual/page.md`, the item that begins "`serve --mock <scene>`" (line 559). The scenes are one list inside line 562. `actions` there, with its description in brackets, is the form to copy. Put `long-conversation` straight after it.
> - `docs/salon/manual/page.md` lines 518-532, to be read: when a conversation is drawn as rows, and what the actions lane is. Use its words.
> - `src/Salon.Mock/Scenes.cs`, to be read: `LongConversation` and `ActionsAt` (from line 643) are what the scene holds, and line 149 is its description.
> - `docs/salon/manual/workflows.md` lines 238-244, to be read: what `look` says of a slow load or step, and its limits. Point to it or agree with it; do not repeat it all.
>
> **What the paragraph in `AGENTS.md` says**
>
> - A change to the conversation view, its scripts or its rows is looked at on `long-conversation` as well as on `actions`, by the author before the work is done and by the reviewer.
> - The conversation is opened in the chat panel, at a width of 1100 pixels or more. The call: the view `long-conversation`, the path `/plane?at=demo%2F%40desk`, width 1280, and the steps `{"do": "click", "name": "Message", "role": "button"}`, `{"do": "wait", "ms": 3000}`, `{"do": "picture"}`. `SAL-PL-77a` found that these work. JSON is written with double quotes, as the section's present example is.
> - A load alone does not show the fault, because the conversation is not open yet.
> - The page must answer in seconds there. A `look` that says a load or a step took long, or that the page did not answer, is a fault to report.
>
> **What the entry in `page.md` says**
>
> What the scene holds: a Desk conversation of 900 rows of mixed heights, with open and ended actions beside rows near the top, the middle and the end. How it is opened: the Desk's "Message" button, at 1100 pixels or more.
>
> **Facts to keep right**
>
> - `look` names a time only over 10 seconds. An answer that names none means 10 seconds or less; it does not say that the page was quick.
> - A `wait` step passes time on salon's side only and asks the page nothing. A page that is frozen after the click and recovers within the wait is therefore not named as slow. Do not write that the three steps show every freeze.
> - The scene has been opened only with the mend of SAL-TK-811 in place. Nobody has yet seen that it shows the old freeze. Do not write that it does, or that it would have caught it.
>
> **What is settled**
>
> - `docs/salon/styles/layout.md` is not changed. Neither are the scene, `look`, or `workflows.md`.
> - "Build and test" in `AGENTS.md` is changed by a later step, `SAL-PL-77g`. Leave it.
> - No test is wanted for a text.
>
> **How to tell it is done**
>
> - Both texts name the scene, and what they say of it agrees with `Scenes.cs`.
> - You called `build`, then `look` with exactly the path, width and steps you wrote in `AGENTS.md`, and the picture shows the Desk's conversation open in the chat panel. Say in your report what `look` said.
> - The checks pass.
>
> The step's line, as the user approved it: **Document the long-conversation scene.** In `AGENTS.md`, "Looking at the page", add: a change to the conversation view, its scripts or its rows is looked at on the scene `long-conversation` as well as on `actions`, by the author before it is done and by the reviewer; the page must answer in seconds there, and a `look` that says a load or a step took long, or did not answer, is a fault to report. Say that the conversation is opened in the chat panel, at a width of 1100 pixels or more, and give the `look` steps that do it: width 1280 and `{"do": "click", "name": "Message", "role": "button"}`, `{"do": "wait", "ms": 3000}`, `{"do": "picture"}`, on `/plane?at=demo%2F%40desk` (the steps `SAL-PL-77a` found to work). A load alone does not show the fault. In `docs/salon/manual/page.md`, add `long-conversation` to the list of scenes near line 562 and say what it holds and how it is opened. `docs/salon/styles/layout.md` is not changed: it holds no section on `look`.
>
> This is step SAL-PL-77c of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both texts now name the scene `long-conversation`, and `SAL-PL-77c` is ticked in the plan.  **What changed** - **`AGENTS.md`, "Looking at the page":** one new paragraph at the end of the section. It says who looks at the scene and when, gives the exact `look` call, and says what counts as a fault. It also warns that an answer naming no slow load or step doesn't show the page was quick, because `look` only names times over 10 seconds and may miss a freeze that ends during the `wait`. - **`docs/salon/manual/page.md`:** `long-conversation` is in the scene list straight after `actions`, with what it holds and how it is opened. This agrees with `Scenes.cs`.  **Checks** - `build` passed. - I called `look` with the view, path, width and steps written in `AGENTS.md`:   - It answered `look took 11.5 seconds`, which is the whole call. It named no slow load or step and no unanswered page.   - Focus ended on the Desk's message box.   - The picture shows the Desk's conversation open in the chat panel, with "9 below" at the foot of the list.   - The rows in view have no actions beside them, so the picture doesn't show the actions lane in use. - I ran the text rule and document tests (71 passed). The workflow's `check` step runs the rest.  **Not verified:** the scene has only been opened with the mend of SAL-TK-811 in place, so nobody has seen that it shows the old freeze. Neither text claims it does. | 33595 | 534356fe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "The fault" in AGENTS.md is not said to be what   AGENTS.md, "Looking at the page", new paragraph: "A load alone does not show the fault, as the conversation is not open yet." No fault is named before it, so an agent that has not read SAL-PL-77 must infer a slow or frozen page from the sentences after it. The wording is the approved step's own, so it is not held against this change. "A load alone does not show whether a long conversation is slow" would say it; SAL-PL-77g edits the same file and could take it along. - unverified: The scene has not been seen to show the old freeze   I opened long-conversation only with the mend of SAL-TK-811 in place, as the author did. Neither AGENTS.md nor page.md claims that the scene shows the old freeze. | 67438 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,344 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 1, `build` 1, `look` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 2, `build` 1, `look` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: "The fault" in AGENTS.md is not said to be what   AGENTS.md, "Looking at the page", new paragraph: "A load alone does not show the fault, as the conversation is not open yet." No fault is named before it, so an agent that has not read SAL-PL-77 must infer a slow or frozen page from the sentences after it. The wording is the approved step's own, so it is not held against this change. "A load alone does not show whether a long conversation is slow" would say it; SAL-PL-77g edits the same file and could take it along. - unverified: The scene has not been seen to show the old freeze   I opened long-conversation only with the mend of SAL-TK-811 in place, as the author did. Neither AGENTS.md nor page.md claims that the scene shows the old freeze."

## Files reported changed

- `AGENTS.md`
- `docs/salon/manual/page.md`
