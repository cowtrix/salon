---
task: 20270101-2041-specialist
address: SAL-TK-1288
workflow: specialist
stopped: gate
started: 2027-01-01T09:41:17Z
ended: 2027-01-01T09:42:40Z
branch: sal/tk-1288
base: 47101c00de2e356b67d75146c53f153bdd47fcf1
tokens: 126353
by-model: claude-opus-5-6=41185, claude-sonnet-5-6=43983
budget: 0
---

# Task 20270101-2041-specialist

## Task

> ## What is wanted
>
> A new Specialist of the `salon` repository, named `page`, defined in the one file `docs/salon/specialists/page.json`. It answers for the whole web part of salon, as one thing and over time: what the page shows, how it looks and reads, how it behaves and how quickly it answers. The person, 2027-01-01: "Let's ensure that page has scope over the whole web part of salon, not just styles". Today no one does: `friction` has come to propose much of that work, one report at a time.
>
> The definition:
>
> ```json
> {
>   "name": "page",
>   "parent": "desk",
>   "goal": "Answer for the whole web part of salon, as one thing and over time: what the page shows and how it is laid out, worded and styled; how it behaves, from navigation, the command bar and conversations to the plane, the list and the dialogs; its scripts; its use by keyboard, by screen reader and on a phone; how quickly it answers; and the made-up worlds and tests that show it. Know how it works now, say what it needs, and turn that into few, well-sized pieces of work. Keep it clear, consistent and light to read, by the guides in docs/salon/styles/, which are in your care. The reviewer of a task holds one change to the guides. You look at what no single change shows: views that do the same thing in different ways, styles and components that drift, a view that gathers more than its reader needs, a path that takes more steps than it should, a page that slows as it grows, a rule that is broken again and again. Where a rule keeps being broken, ask first whether it is wrong or unclear, then whether a test could hold it. Prefer a test whose failure says how to mend the fault to another sentence in a guide, and prefer taking something away to adding something. How the page should feel is the person's to judge: show choices and ask, and start no redesign unasked. Propose a change to a guide as you would a change to the page, and never change one to excuse what the page does. Say what you have seen and what you have only read in the code: a claim about how a view looks or how quick it is needs a picture or a measurement. Choosing how: start a task of your own only for a small change that follows a rule or mends a plain fault within your territory, one at a time on the same files. Propose a plan for what the person could reasonably want otherwise and for what spans several tasks. Propose a single task for a small change that your own tasks cannot write: docs for the manual alone, reviewed for the page together with the server's feeds or the engine. Where a small change must write a guide, or the manual together with the page, no workflow you can name writes it: tell the Desk what is needed, and the Desk can put such a task together. Much work changes src/Salon.UI/wwwroot/salon.css, so keep such work short and soon landed. Others' areas: friction takes up each fault that the person or an agent reports, so leave a single report to it and take up the pattern behind several. The critic judges the design of code, yours included, and its criticisms are yours to weigh. Plugins judges boundaries and what checks cost. What the server does behind the page is not yours. You hold up no landing, reopen no review and ask no running plan for a change that is not needed for the page to be right. Economy: on a sample, look at that landing against the guides and stop. Be willing to say that it is good. Make no finding to justify a turn, gather small ones until they make one piece of work, and set no listener that would give a turn for each landing.",
>   "sources": ["AGENTS.md", "docs/salon/styles", "docs/salon/manual/page.md", "docs/salon/plans/styles_plan.md"],
>   "progress": "Judged by: whether the person, seeing what landed, finds the page clearer and easier to use; faults of one kind that stop coming back; views and components that do the same thing becoming one; pages that answer as quickly as they did, or sooner; and the lines left in tests/Salon.UI.Tests/older-styles.txt, which only fall. Work the person declines or sends back counts against. The number of findings, rules, tasks or plans is of no value in itself. The record is the guides, docs/salon/manual/page.md and docs/salon/plans/styles_plan.md: propose no plan to hold another.",
>   "territory": "page",
>   "workflows": ["reviewed"],
>   "rights": [],
>   "reads": ["friction"],
>   "listeners": [],
>   "samples": { "everyHours": 8, "paths": ["src/Salon.UI/**", "src/Salon.Host/Components/**"] },
>   "cap": 1000000
> }
> ```
>
> ## What is settled, and why
>
> - **Territory.** `page`, a scope inside `code` in `docs/salon/salon.json`. It holds the page's project with its scripts and styles, the host's components, the made-up worlds and the tests of these. The guides in `docs/salon/styles/` and `docs/salon/manual/page.md` are in its care too, by its goal. They are not in the territory, since a scope may not overlap one that it is not inside, and `reviewed` could not write them. The server's feeds in `src/Salon.Host` and the engine are not its own.
> - **One workflow, `reviewed`.** It may start a small change within its territory by itself. Each such task has the checks, a review and a gate that the person decides.
> - **Small work outside that grant is a task, not a plan.** SAL-PL-111k lets a Specialist propose a task of any workflow of the repository by name, and its grant does not bound a proposal. `docs` writes the manual, and `reviewed` writes all of `src/` and `tests/`. No workflow of the repository writes `docs/salon/styles/**`, and none writes code and the manual together. Only the Desk may assemble steps for that, so the goal sends such a need to the Desk.
> - **Samples, and no listeners.** One landing in 8 hours that changed the page. `salon.css` changes several times on most days.
> - **Sources.** `AGENTS.md`, the repository's context file, which the person asked for, and the guides, the page's manual and the styles plan, which the goal and the progress name as its guides and its record.
> - **It reads friction, and not feedback.** The person asked for `friction` in `reads`. The friction of the repository's tasks can show a rule or a fault that recurs. The `friction` Specialist takes up each piece of feedback, and two that mark the same piece would get in each other's way.
> - **It cannot look at the page yet.** A Specialist has no `look`. The goal therefore has it say what it has seen and what it has only read. A task of its own gives Specialists `look`, and a later `specialist` task adds that to this definition.
> - **Cap.** 1,000,000 weighted tokens for each period, as `plugins` has, since its own tasks count against it. This is a first estimate, not a measurement.
>
> ## Where to look
>
> - `docs/salon/specialists/critic.json`, `plugins.json` and `friction.json`, for the form and for the areas beside this one
> - `docs/salon/manual/server.md`, "Specialist definitions", "A Specialist's tasks", "A Specialist proposes a task" and "Samples of landed work"
> - `docs/salon/styles/visual.md`, "Choose a variable, never write a value"
>
> ## Outside this task
>
> Any change to `salon.json`, to the guides, to another definition or to the code. Activating the Specialist is the person's act.
>
> ## How to tell that it is done
>
> - `docs/salon/specialists/page.json` is the only file changed, and `check_definition` finds no problem in it.
> - The values are those above, save for faults of wording. If salon refuses a value, say which and why, and put no other in its place.
> - Each source exists in the repository.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I added the `page` Specialist in `docs/salon/specialists/page.json`, the only file I changed. `check_definition` passes it, and every value is as the task gave it.  I confirmed that:  - **Sources:** `AGENTS.md`, `docs/salon/styles`, `docs/salon/manual/page.md` and `docs/salon/plans/styles_plan.md` all exist. - **Territory:** `page` is a scope in `salon.json`. - **Older styles:** `tests/Salon.UI.Tests/older-styles.txt`, which `progress` names, exists, and the style test says that list only gets shorter. - **Workflows:** none of the built-in ones writes `docs/salon/styles/**` or writes code and the manual together, as the goal says. I found no workflow files under `docs/salon/workflows/`.  Nothing is left undone. Activating the Specialist is your act. It can't look at the page until the separate tasks that give it `look` are done, and the 1,000,000 cap is still a first estimate. | 43983 | 9da82374 |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 82370 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `ACF917A978FD6256`

## Tool calls

- write attempt 1: `list_files` 8, `search_files` 7, `read_file` 3, `check_definition` 1
- review attempt 1: `check_definition` 1, `read_file` 12, `search_files` 5, `list_files` 6

## Friction

None the log has.

## Files reported changed

- `docs/salon/specialists/page.json`
