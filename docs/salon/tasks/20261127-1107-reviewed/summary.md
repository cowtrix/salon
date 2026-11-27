---
task: 20261127-1107-reviewed
address: SAL-TK-2
workflow: reviewed
stopped: escalated
started: 2026-11-27T00:07:15Z
ended: 2026-11-27T00:49:54Z
branch: salon/20261127-1107-reviewed
base: 7cc8692c885858648e10916c96d844aa503d8f6c
tokens: 253427
budget: 0
---

# Task 20261127-1107-reviewed

## Task

> Write salon's first concept ticket (kind `CN`, "a project term with an agreed meaning"): the concept of **address**, with **shortcode** as its written form. This is a documentation task. Change no code.
>
> Source material: docs/salon/design.md section 15 (~lines 1435-1480, the restated human quote, the "Built 2026-11-26" paragraph and the kind table), docs/salon/plans/catalogue_plan.md, docs/salon/plans/canvas_plan.md (how the page shows an address), CLAUDE.md line ~46, and src/Salon.Engine/Catalogue.cs (the allocator). Read them first and do not contradict them.
>
> The ticket must contain:
> 1. Its own address, `SAL-CN-<n>`, and the title "Address".
> 2. The definition: an address is the one agreed, unmistakable way to refer to a thing, so agents and the human can collaborate without several good names for one concept. Include the reason: uniformity matters more than the quality of any single name.
> 3. The shortcode grammar: `<PREFIX>-<KIND>-<number>`, for example `SAL-TK-7`. The number has no leading zeroes. The prefix belongs to the repository. Kinds are fixed by salon (table in design.md) and a project may add kinds in `salon.json`.
> 4. Addressing parts beneath a thing: `SAL-TK-7/implement`, `SAL-TK-7/implement/2`. Files and symbols keep their paths and names.
> 5. Rules: addresses are issued by the Catalogue allocator and never reused. A task is named by either its address or its dated id. A task from before the Catalogue has no address and its id serves. A repository and a board have none. A Desk's is kind `DK` (see canvas_plan.md; note whether design.md's table needs `DK` added, but report that, do not edit the table).
> 6. Terminology: say that "address" is the concept and "shortcode" is the written form, and that other words (tag, handle, id) are not to be used for it.
>
> Where to put it: if the repo already has a convention for concept or catalogue records, follow it. Otherwise create docs/salon/concepts/SAL-CN-<n>.md.
>
> Allocating the number: do NOT hand-edit docs/salon/catalogue.json. Only salon writes it, and a mark inside the git directory also guards it. Look for a supported way to allocate a `CN` address (the CLI in src/Salon.Cli/Program.cs or Catalogue.cs). If one exists, use it. If none exists, write the ticket with the placeholder `SAL-CN-?`, and state plainly in your summary that no way to allocate a CN address exists, so the person can decide how to add one.
>
> Done when the ticket file exists, is consistent with design.md section 15, and the summary lists any inconsistencies found between the documents (such as `DK` missing from the kind table, or padded numbers still shown in canvas_plan.md).

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I haven't written the ticket, because the task and the write rules conflict.  The task asks for a documentation file at `docs/salon/concepts/SAL-CN-<n>.md`, or wherever the repo's convention puts concept records. I may only create or change files under `src/**` and `tests/**`, and the task says that creating or changing anything else discards the whole attempt. It also says to change no code. So there is nowhere I'm allowed to put the ticket.  I also haven't read the source documents or checked whether the allocator can issue a `CN` address. I stopped before that because the ticket couldn't be written in any case.  To go ahead, you could do either of these: - **Widen the write permission** to include `docs/salon/concepts/**` (or the right folder). I would then read the source documents, look for a supported way to allocate a `CN` address, and write the ticket. If there is no such way, I would use `SAL-CN-?` and say so in the summary. The summary would also list any inconsistencies I found, such as `DK` missing from the kind table. - **Change the task** so the ticket text comes back in my reply and you place it yourself. | 22800 (11065 cached) |  |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - The change is empty. change.diff has no content, so nothing was written for this task. - There is no concept ticket. docs/salon/concepts/ does not exist, and no file anywhere in the repository contains 'SAL-CN' (checked with a search of the whole repository). The ticket that would define 'Address', give the shortcode grammar, cover parts beneath a thing, set the rules and fix the terminology is missing. - There is no task summary. Nothing new is under docs/salon/tasks/ that says whether a CN address can be allocated or lists the inconsistencies between the documents (for example, DK missing from design.md's kind table, or padded numbers in canvas_plan.md). | 59041 (45813 cached) |  |
| implement | 2 | claude-sonnet-5-5 | passed: I can't write the ticket here, so I stopped before creating anything.  **The conflict.** Your instructions say I may only create or change files under `src/**` and `tests/**`, and that any other change discards the whole attempt. The ticket belongs at `docs/salon/concepts/SAL-CN-<n>.md`, and the task summary at `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`. Both are outside the allowed paths. The task also says to change no code, so I shouldn't put the ticket under `src/` or `tests/` either. That is probably why attempt 1 produced an empty change.  **What I found** - There is no existing convention for concept records: no `docs/salon/concepts/` folder and no file with "concept" in its name under `docs/salon`. - `Catalogue.Mint(kind)` in `src/Salon.Engine/Catalogue.cs` accepts any kind of two capital letters, so `CN` would be allocated like any other kind. - It is a library method, and I haven't yet checked whether `src/Salon.Cli/Program.cs` exposes it. It writes `catalogue.json` and the git-directory mark together. I have no shell and can't run the CLI anyway. - I haven't yet read the sections of `design.md`, `catalogue_plan.md` or `canvas_plan.md` that I'd need to check for inconsistencies, such as `DK` missing from the kind table or padded numbers in `canvas_plan.md`.  **What I need from you.** Either of these would let me finish: 1. Widen the write permission to include `docs/salon/concepts/**` and `docs/salon/tasks/**`. I would then write the ticket, using `SAL-CN-?` if no CLI route to allocate a `CN` address exists, and the summary. 2. Confirm that a `src/**` or `tests/**` location is acceptable, though that goes against the documented layout. | 40017 (23107 cached) |  |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - The change is empty: change.diff has no content, so nothing was written for this task. - No ticket file exists. There is no docs/salon/concepts/ directory, no file named with SAL-CN, and no text containing 'SAL-CN' anywhere in the working tree. The 'Address' concept ticket (definition, shortcode grammar, addressing of parts beneath a thing, rules and terminology) was never written. - There is no summary saying whether a CN address can be allocated through the Catalogue/CLI, and none listing the inconsistencies between the documents (for example DK missing from design.md's kind table, or padded numbers in canvas_plan.md). The task requires both. | 46238 (33679 cached) |  |
| implement | 3 | claude-sonnet-5-5 | passed: I could not write the ticket. The only paths I'm allowed to write are `src/**` and `tests/**`. The ticket belongs in `docs/salon/concepts/`, and the task says an attempt that touches any other path is discarded. I stopped rather than put a documentation file under `src/`, where it would be misplaced, or write outside the allowed paths and lose the attempt. This is probably why the earlier attempts ended empty. Nothing has been changed.  **Allocating a `CN` address:** `Catalogue.Mint(kind, inUse)` in `src/Salon.Engine/Catalogue.cs` accepts any two-capital-letter kind, so `CN` would work at the allocator level. I have not yet checked whether `src/Salon.Cli/Program.cs` or `Driver.cs` exposes a command for it. Only `Driver.cs` calls the Catalogue, which suggests it is used for tasks only. Until I check, I can't say whether a supported way to allocate `CN` exists. If none does, the ticket would use the placeholder `SAL-CN-?`. I have not read design.md section 15, catalogue_plan.md or canvas_plan.md, so I have no inconsistencies to report yet.  **Choices for you:** 1. Widen the write scope to include `docs/salon/concepts/**`. I would then read the sources, check the CLI, write `SAL-CN-?` or an allocated number, and list the inconsistencies. This is the option I'd pick. 2. Tell me a location under `src/**` or `tests/**` that you do want, though that contradicts the task's own convention rule. | 27913 (11246 cached) |  |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | failed: - The change is empty: change.diff has no content, so nothing was written for the task. - The ticket file does not exist. docs/salon/concepts/ does not exist, and no file in the repository contains `SAL-CN` (neither an allocated number nor the `SAL-CN-?` placeholder). Requirements 1–6 (address and title, definition and reason, shortcode grammar, addressing parts beneath a thing, rules including `DK`, terminology) are all missing. - No summary was written. Nothing says whether a supported way to allocate a CN address exists, and no inconsistencies between the documents are reported (for example `DK` missing from design.md's kind table, or padded numbers in canvas_plan.md). | 57418 (44983 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0
- check attempt 3: `build` exited 0
- check attempt 3: `test` exited 0

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Escalations

- review: Step 'review' failed and its loop limit of 2 is used up.

## What the human did

- gave the task up
