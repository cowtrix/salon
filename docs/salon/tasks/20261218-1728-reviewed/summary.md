---
task: 20261218-1728-reviewed
address: SAL-TK-557
workflow: reviewed
steps: SAL-PL-49r
stopped: reviewed
started: 2026-12-18T06:28:31Z
ended: 2026-12-18T06:35:11Z
branch: sal/tk-557
base: 4c87a9c7abb3a19e41f0e9f22ac5c90fc409bcf8
tokens: 464209
by-model: claude-opus-5-5=107892, claude-sonnet-5-5=248425
budget: 0
---

# Task 20261218-1728-reviewed

## Task

> Wanted: the concepts and the manual say everything salon does now that only sections 9, 10, 13 and 15 of `docs/salon/design.md` say today. design.md is being turned into a short map and will later be cut, so behaviour you miss is lost.
>
> The sections: 9 "Boards: shared spaces for agents", 10 "Spawn rights", 13 "Blazor skills" and 15 "Addressable things". Parts record changes by date: a later paragraph can replace an earlier one, so say what holds now.
>
> For each behaviour those sections state:
> - Check it against the code under `src/`. Where design.md and the code disagree, write what the code does, and say so in your account.
> - If salon has it now and no concept or manual page says it, add it to `docs/salon/concepts/` or `docs/salon/manual/`. `docs/salon/README.md` lists what each file is for, and earlier steps have added to the manual, `manual/architecture.md` and `manual/evals.md` among the pages. Cite a concept by its address.
>
> Check these in particular:
> - the Specialist's grant, against section 10 and `docs/salon/concepts/`;
> - the addresses of section 15, against `docs/salon/concepts/SAL-CN-1-address.md`;
> - the page's render mode of section 13, against `docs/salon/manual/page.md`.
>
> What is not this step's
> - Unbuilt proposals are already moved to `research_notes/salon unbuilt/` (`boards-and-spawn.md`, `catalogue.md`, `skills.md` and others). Read those notes so you know what was judged unbuilt, and do not write it into the concepts or manual. If the code has something a note calls unbuilt, say so in your account.
> - Incidents are now in `docs/salon/tasks/`, and their unbuilt fixes in `docs/salon/plans/observed_fixes_plan.md`.
> - Rules about where things appear on the page are in `docs/salon/styles/layout.md`; point to it rather than repeat it.
>
> Write behaviour as it is now: no dates, no history, no quoted discussion. Follow `docs/salon/styles/language.md`; plain short sentences, British spelling.
>
> Do not change `docs/salon/design.md`.
>
> Done when your account lists every `###` heading of those sections with its home (a named file) or the reason for dropping the content. Where a section has content above its first `###` heading, or a `##` heading with no `###`, list that too. Where one heading's content splits between homes, name each.
>
> The step's line, as the user approved it: **Concepts cover sections 9, 10, 13, 15.** The step goes through sections 9, 10, 13 and 15 of `docs/salon/design.md`, leaving out the unbuilt proposals. Behaviour that salon has now and that no concept or manual page says is added to `docs/salon/concepts/` or `docs/salon/manual/`. The step checks in particular the Specialist's grant against section 10 and `docs/salon/concepts/`, the addresses of section 15 against `docs/salon/concepts/SAL-CN-1-address.md`, and the page's render mode of section 13 against `docs/salon/manual/page.md`. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with its home or the reason for dropping the content. `design.md` is not changed.
>
> This is step SAL-PL-49r of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The concepts and manual now cover what salon does today from sections 9, 10, 13 and 15, and SAL-PL-49r is ticked. I ran no build or tests because only docs changed; I checked the statements by reading code. `design.md` is unchanged.  **What I changed** - **`concepts/SAL-CN-1-address.md`:**   - Lists the four address kinds salon gives: `TK`, `PL`, `CN`, `PR`.   - Says how slash parts and plan step parts work, how `catalogue.json` is numbered and committed, and what `salon commit --for` refuses.   - Says a plan branch behind only by `catalogue.json` needs nothing taken in.   - Drops the dates, the pointers to `design.md` and the `DK` line. - **`manual/page.md`:** the page is Blazor Interactive Server, with the render mode set once. - **`manual/architecture.md`:**   - Agents can't start agents and get no project skills or plugins.   - A task's steps run one at a time, and parallel work is several tasks.   - A task keeps its `workflow.json`.  **Where design.md and the code disagree** - **Project plugins:** section 13 says Claude Code agents pick up the project's plugins. Salon turns them off. - **`DK` addresses:** the kinds table lists them, but only the mock world makes one. A Desk has no address. - **Other listed kinds:** salon never gives `ST`, `DC`, `FN`, `QN`, `IF` or `RS`. - **Code a note calls unbuilt:** `catalogue.md` calls address checking unbuilt. `salon commit` does check the addresses given with `--for`; nothing checks addresses in a step's output.  **The specific checks** - **Specialist grant:** section 10 doesn't mention Specialists. `manual/server.md` and SAL-CN-2 already say a grant only narrows, which matches the code, so I changed neither. - **Addresses:** updated in SAL-CN-1 as above. - **Render mode:** no manual page said it; `manual/page.md` does now.  **Every heading and its home**  \| Heading \| Home, or why dropped \| \|---\|---\| \| **9** text above the first `###` \| Dropped: boards are unbuilt (`boards-and-spawn.md`) \| \| Scopes \| Dropped: unbuilt \| \| How agents reach it \| Dropped: unbuilt \| \| Free text with a few messages that have teeth \| Dropped: unbuilt \| \| Swarms \| One step at a time and parallel tasks: `manual/architecture.md`. Swarms: dropped, unbuilt \| \| Rules \| Dropped: board rules, unbuilt \| \| Storage \| Dropped: unbuilt \| \| Open points \| Dropped: unbuilt \| \| **10** text above the first `###` \| Spawning is unbuilt; "agents start no agents" is in `manual/architecture.md` \| \| The grant \| Rights granted per step and recorded: `manual/server.md` (Rights). Workflow kept from the start: `manual/architecture.md`. Narrowing: `manual/server.md` and SAL-CN-2. Spawn limits: dropped, unbuilt \| \| How a spawn happens \| Dropped: unbuilt \| \| Rules \| Dropped: spawn rules, unbuilt \| \| What others got wrong \| Dropped: reasoning for the unbuilt design \| \| Provider-native sub-agents \| `manual/architecture.md`. The capability flag and leaf guarantee are dropped, as nothing spawns \| \| **13** text above the first `###` \| Dropped: where the research came from \| \| Relevance to salon's UI \| Dropped: advice on skills (`skills.md`) \| \| Render mode \| `manual/page.md` \| \| How to integrate \| The plugin is dropped, unbuilt. What agents actually get: `manual/architecture.md` \| \| **15** text above the first `###` \| SAL-CN-1 (The shortcode) \| \| Why it is useful \| Dropped: reasoning, not behaviour \| \| Where it goes wrong \| "Agents never make one up" and the single allocator: SAL-CN-1. The rest is risk and writing advice \| \| Proposed shape \| Definition, parts, allocator and commits: SAL-CN-1. Unbuilt kinds, index, `resolve`, `mint` and output checking: dropped (`catalogue.md`) \| \| Open points \| Two clones colliding: SAL-CN-1. Concept register and "start small": dropped, unbuilt \| | 248425 | aef134a6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Added statements match the code   Checked against src/:   - The kinds given are TK, PL, CN and PR: Addresses.cs constants and the Mint calls in Driver.cs, DeskRoom.cs and PlanAddressing.cs. No DK, ST, DC and so on are given.   - Step parts are written `SAL-PL-1a.2` (StepLetters.IsStepOrPart).   - The page's `/merge` part exists (WorldView.AddMerge, Address `{ref}/merge`). ParseAfter reads no slash parts.   - The `salon commit --for` refusals match CommitCommand.NotGiven, which uses Catalogue.HasGiven and the plan document's steps.   - The commit rules for catalogue.json match Catalogue.MayCommitIn: main checkout, a branch that is not a task's or a plan's, nothing under way. LeftUncommitted is reported from Driver, DeskRoom and PlanAddressing.   - A plan branch behind only by catalogue.json counts as holding it (PlanBranches.HoldsAllOf and BearingOnChecks).   - The prefix refusal matches Catalogue.Read.   - The render mode is InteractiveServer on HeadOutlet and Routes in App.razor, and nowhere else.   - Claude steps run with `--tools ""`, `--strict-mcp-config` and `--disable-slash-commands`. Codex runs with `agents.enabled=false`, shell_tool and plugins off, and `--ignore-user-config` and `--ignore-rules`. - note: Heading list complete; drops agree with research notes   The account lists every `###` heading of sections 9, 10, 13 and 15, plus the text above each section's first heading. I compared it with the headings in design.md. What it drops (boards, spawn grants, the skills plugin, the index, resolve and mint, and checking addresses in output) is described as proposed or unbuilt in design.md itself. The Specialist grant check is sound: section 10 does not name Specialists, and SAL-CN-2 and manual/server.md already say a grant only narrows. - unverified: Claude Code plugins off by flags alone   architecture.md says Claude Code gets no plugins of the project's or the person's. The code passes `--disable-slash-commands`, `--restricted` and `--strict-mcp-config`. Whether those flags also stop the plugins in a project's `.claude/settings.json` from loading depends on Claude Code's own behaviour, which I could not run here. | 215784 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,561 tests passed

## Tool calls

- implement attempt 1: `search_files` 61, `list_files` 3, `read_file` 36, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 16, `search_files` 16, `list_files` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 1: passed with findings: "- note: Added statements match the code   Checked against src/:   - The kinds given are TK, PL, CN and PR: Addresses.cs constants and the Mint calls in Driver.cs, DeskRoom.cs and PlanAddressing.cs. No DK, ST, DC and so on are given.   - Step parts are written `SAL-PL-1a.2` (StepLetters.IsStepOrPart).   - The page's `/merge` part exists (WorldView.AddMerge, Address `{ref}/merge`). ParseAfter reads no slash parts.   - The `salon commit --for` refusals match CommitCommand.NotGiven, which uses Catalogue.HasGiven and the plan document's steps.   - The commit rules for catalogue.json match Catalogue.MayCommitIn: main checkout, a branch that is not a task's or a plan's, nothing under way. LeftUncommitted is reported from Driver, DeskRoom and PlanAddressing.   - A plan branch behind only by catalogue.json counts as holding it (PlanBranches.HoldsAllOf and BearingOnChecks).   - The prefix refusal matches Catalogue.Read.   - The render mode is InteractiveServer on HeadOutlet and Routes in App.razor, and nowhere else.   - Claude steps run with `--tools ""`, `--strict-mcp-config` and `--disable-slash-commands`. Codex runs with `agents.enabled=false`, shell_tool and plugins off, and `--ignore-user-config` and `--ignore-rules`. - note: Heading list complete; drops agree with research notes   The account lists every `###` heading of sections 9, 10, 13 and 15, plus the text above each section's first heading. I compared it with the headings in design.md. What it drops (boards, spawn grants, the skills plugin, the index, resolve and mint, and checking addresses in output) is described as proposed or unbuilt in design.md itself. The Specialist grant check is sound: section 10 does not name Specialists, and SAL-CN-2 and manual/server.md already say a grant only narrows. - unverified: Claude Code plugins off by flags alone   architecture.md says Claude Code gets no plugins of the project's or the person's. The code passes `--disable-slash-commands`, `--restricted` and `--strict-mcp-config`. Whether those flags also stop the plugins in a project's `.claude/settings.json` from loading depends on Claude Code's own behaviour, which I could not run here."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/page.md`
