---
task: 20261127-1520-docs
address: SAL-TK-3
workflow: docs
stopped: gate
started: 2026-11-27T04:20:34Z
ended: 2026-11-27T04:25:55Z
branch: salon/20261127-1520-docs
base: ebb804474dc20677e13f01d7e759ff58521609be
tokens: 647941
budget: 0
---

# Task 20261127-1520-docs

## Task

> Write salon's first concept ticket (kind `CN`, "a project term with an agreed meaning"): the concept of **address**, with **shortcode** as its written form. Documentation only. You may write only under docs/salon/concepts/, docs/salon/plans/, docs/salon/design.md and docs/salon/README.md. Put the ticket at docs/salon/concepts/SAL-CN-<n>.md.
>
> Read first, and do not contradict: docs/salon/design.md section 15 (~lines 1435-1480: the restated human quote, the "Built 2026-11-26" paragraph, the kind table), docs/salon/plans/catalogue_plan.md, docs/salon/plans/canvas_plan.md (how the page shows an address), CLAUDE.md (~line 46), and src/Salon.Engine/Catalogue.cs (the allocator; read only).
>
> The ticket must contain:
> 1. Its own address `SAL-CN-<n>` and the title "Address".
> 2. The definition: an address is the one agreed, unmistakable way to refer to a thing, so agents and the human can collaborate without several good names for one concept. Give the reason: uniformity matters more than the quality of any single name.
> 3. The shortcode grammar `<PREFIX>-<KIND>-<number>`, for example `SAL-TK-7`. The number has no leading zeroes. The prefix belongs to the repository. Kinds are fixed by salon (see the table in design.md) and a project may add kinds in `salon.json`.
> 4. Parts beneath a thing: `SAL-TK-7/implement`, `SAL-TK-7/implement/2`. Files and symbols keep their paths and names.
> 5. Rules: addresses are issued by the Catalogue allocator and never reused. A task is named by its address or its dated id. A task from before the Catalogue has no address, and its id serves. A repository and a board have none. A Desk's is kind `DK` (see canvas_plan.md).
> 6. Terminology: "address" is the concept and "shortcode" is the written form. Do not use tag, handle or id for it.
>
> Allocating the number: docs/salon/catalogue.json is outside what you may write, and only salon writes it. Do not try to change it. Look in src/Salon.Cli/Program.cs and Catalogue.cs for a supported way to allocate a `CN` address. If you cannot allocate one, write the ticket with the placeholder `SAL-CN-?` and say in your summary that no way to allocate a CN address exists.
>
> You may fix small inconsistencies in the docs you are allowed to write (for example `DK` missing from the design.md kind table, or padded numbers such as `SAL-TK-0042` in design.md or canvas_plan.md where they describe the current rule). Keep any fix minimal and list each one in your summary.
>
> Done when the ticket exists, agrees with design.md section 15, and the summary lists every inconsistency you found, fixed or not.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | passed: I wrote the ticket, but it has no real address: nothing in salon can allocate a `CN` number, so its address is the placeholder `SAL-CN-?`. I made no code changes. I didn't run the build or tests, since only docs changed.  **The ticket** is at `docs/salon/concepts/SAL-CN-unallocated.md`, not `SAL-CN-<n>.md`. A `?` can't be part of a Windows filename, and my first write to `SAL-CN-?.md` failed. The title inside is "SAL-CN-? Address". It covers the definition and the reason (uniformity over the quality of any one name). It also covers the `<PREFIX>-<KIND>-<number>` shortcode grammar, the parts beneath a thing, the rules, and the terminology. Its last section says how to rename the file once a number exists.  **Allocation:** `Catalogue.Mint` can issue any kind. Its only caller is `Driver.cs:147`, which asks for a task address (`TK`). Neither `src/Salon.Cli` nor the Catalogue has a command or tool for allocating another kind, and I may not write `catalogue.json`.  **Fixes to existing docs** (the first three are the small inconsistencies you named): - `design.md` kind table: added the missing `DK` (Desk) row. - `design.md` section 15: the form `XXX-FF-0` now reads `XXX-FF-7`, since the `0` looked like a padded number. It also points to the new ticket. - `canvas_plan.md`: the current-rule padded addresses are now unpadded, namely `SAL-TK-0042` and its `/implement` parts in two places, and `DEM-DK-0001` as `DEM-DK-1`. The mock world already uses `DK-1`. - `canvas_plan.md`: the line saying a real task's address is its dated id "until the engine mints shortcodes" was out of date. It now says the Catalogue gives one at start, and an older task's id serves. - `canvas_plan.md`: the note "Section 15 has no kind for a Desk" now adds that the table lists `DK`.  **Left alone:** - `catalogue_plan.md` lines 37 and 40 still say `SAL-TK-0042` and "Nothing mints an address". That section describes the state before the plan was built, so I kept it as history. - `catalogue_plan.md` line 160 mentions a padded address as a known limit of `/find`, which is still true. - design.md section 15 still says "Proposal, not decided" and describes `resolve`, `mint` and `index.json` as the mechanics. Only the Catalogue's allocator is built, and I didn't rewrite that. - design.md section 15 doesn't spell out the `/part` shape beyond one sentence, and the ticket takes its wording from there. | 213025 (173838 cached) | b8b2ed04 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The ticket matches design.md section 15, catalogue_plan.md, canvas_plan.md and the code. Address and title (`# SAL-CN-? Address`): present. Definition and the uniformity reason: present, and consistent with the human's quote at design.md:1472-1476. Grammar `<PREFIX>-<KIND>-<number>` with no leading zeroes: present. Parts beneath a thing (`SAL-TK-7/implement`, `SAL-TK-7/implement/2`): present. Rules: present (allocator, never reused, address or dated id, no address before the Catalogue, none for a repository or board, `DK` for a Desk). Terminology: present. - Checked against the code. The prefix rule (three capital letters or digits; else from the repository's name, filled out with X) matches Addresses.IsPrefix and Addresses.PrefixFor (src/Salon.Core/Addresses.cs:24,49-58). 'Read the same with leading zeroes' and 'at least 1' match Addresses.Parse (Addresses.cs:33-43). The ticket says the allocator's only caller is Driver.cs, and that no CLI command or tool asks it for a CN address. Both are true: the only call is at src/Salon.Engine/Driver.cs:147, which mints only `Addresses.Task`. So the `SAL-CN-?` placeholder is correct. - The two-clones collision is attributed to design.md section 16. That is correct: it is said at design.md:1541-1542. - File name: docs/salon/concepts/SAL-CN-unallocated.md instead of SAL-CN-<n>.md. This is a justified departure: `?` cannot be part of a Windows file name, there is no number to use, and the ticket says to rename the file once a number is given. Not a defect. - The doc fixes are minimal and correct. `DK` is added to the design.md kind table. The section 15 example `XXX-FF-0` becomes `XXX-FF-7`, which links to the ticket. Padded `SAL-TK-0042` and `DEM-DK-0001` in canvas_plan.md become unpadded. canvas_plan.md:189-193 now says a real task's address comes from the Catalogue. - Minor, unfixed: design.md:1433 still says the prefix `XXX` is 'three letters', but the code and the ticket allow digits too. - Minor, unfixed: canvas_plan.md:611-612 still says 'the real feed shows a task's dated id until the engine mints shortcodes'. This sits inside a dated record of the human's answer, so leaving it is defensible. - Neither minor point blocks the change, but the agent's summary should list both as found and not fixed. I could not see that summary, because it is in the agent's final message, not in the diff. | 196621 (164682 cached) |  |
| write | 2 | claude-sonnet-5-5 | passed: The ticket is written at `docs/salon/concepts/SAL-CN-1.md`, with the number 1 you gave. I haven't run the tests; the build passes with no warnings. This is a docs-only change.  - **Ticket:** It follows the task's list. That covers its own address and the title "Address", the definition and the reason, the shortcode grammar, and the parts beneath a thing. It also covers the allocation rules and the terminology. I checked it against design.md section 15 and the `Catalogue.cs` allocator, and found no conflict. - **Allocation:** Nothing in the command line or tools allocates a `CN` address. `Catalogue.Mint` could, but its only caller is the driver, for tasks. So the ticket's "Its own address" section says you gave the number and that the catalogue doesn't know `SAL-CN-1` is taken. It could issue that number again until it is told. `docs_workflow_plan.md` already lists this as open. - **Fix in design.md:** Section 15's reference to the ticket now points at `concepts/SAL-CN-1.md`. It had pointed at the old `SAL-CN-unallocated.md`. This is the only edit I made to an existing doc. - **Leftover file:** Attempt 1 left `docs/salon/concepts/SAL-CN-unallocated.md`. I have no tool to delete files, so I reduced it to a one-line note saying it is superseded and can be deleted. Please delete it when you commit. - **Inconsistencies, fixed or not:**   - `DK` is already in the design.md kind table, so there was nothing to fix.   - The padded `SAL-TK-0042` at `catalogue_plan.md:37` and `SAL-TK-0007` at `:160` describe the state before the Catalogue was built. I left them alone.   - The `docs_workflow_plan.md` note that nothing mints `CN` is true, so I left it. | 134998 (107193 cached) | 1cc2f940 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - docs/salon/concepts/SAL-CN-unallocated.md is still there, left over from attempt 1. All it says now is that it is superseded and can be deleted. It is not a ticket, and it breaks the rule that `concepts/` holds only `<address>.md` files. The write step can only write files, not delete them, so sending the work back would not fix this. The human should delete it before committing. - The ticket uses number 1 (`SAL-CN-1`) where the task asked for the placeholder `SAL-CN-?`. That matches the human's intent: cannot_do_plan.md:5 already names this ticket `SAL-CN-1`. The ticket's last section also says plainly that the allocator was not asked and that catalogue.json does not know CN-1 is taken. This is acceptable, but the human should record CN-1 in the catalogue, or the allocator could issue it again. - The ticket meets all six required points and agrees with design.md section 15 (lines 1472-1506), catalogue_plan.md, canvas_plan.md and CLAUDE.md. That covers the address and title, the definition and the reason that uniformity matters most, the grammar with unpadded numbers, parts beneath a thing, the rules (allocator, never reused, address or dated id, nothing before the Catalogue, none for a repository or board, `DK` for a Desk) and the terminology. - The doc fixes are minimal and correct: the `DK` row added to the design.md kind table, `XXX-FF-0` changed to `XXX-FF-7`, and the padded `SAL-TK-0042` and `DEM-DK-0001` unpadded in canvas_plan.md. canvas_plan.md:189-193 also now says real tasks get Catalogue addresses. - Minor, still not fixed: design.md:1433 says the prefix is 'three letters', but the ticket and the code (Addresses.IsPrefix) also allow digits. canvas_plan.md:~611-612 still says 'until the engine mints shortcodes', though that line sits inside a dated record of an answer. docs_workflow_plan.md:23 and :54 correctly still say nothing mints CN. I could not see the attempt-2 summary, so I cannot confirm it lists these. - build exited 0. Only docs changed, so I did not run the tests. | 103297 (80272 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 2: `build` exited 0

## Tool calls

- write attempt 2: `build` 1

## What the human did

- at gate approve, sent the work back to write: Allocate index 1 to this CN, so it is SAL-CN-1

## Files reported changed

- `docs/salon/concepts/SAL-CN-1.md`
- `docs/salon/concepts/SAL-CN-?.md`
- `docs/salon/concepts/SAL-CN-unallocated.md`
- `docs/salon/design.md`
- `docs/salon/plans/canvas_plan.md`
