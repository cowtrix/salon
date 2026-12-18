---
task: 20261218-1641-reviewed
address: SAL-TK-553
workflow: reviewed
steps: SAL-PL-49f
stopped: reviewed
started: 2026-12-18T05:41:55Z
ended: 2026-12-18T05:55:55Z
branch: sal/tk-553
base: 5f0154f8841d2f40d4a474c74282eefa8876f1fd
tokens: 602141
by-model: claude-opus-5-5=97057, claude-sonnet-5-5=408027
budget: 0
---

# Task 20261218-1641-reviewed

## Task

> Wanted: everything in `docs/salon/design.md` that is an unbuilt proposal, an open point or research has a home outside it. design.md is being turned into a short map and will later be cut, so what you leave out is lost.
>
> Go through every section of design.md (16 numbered sections, about 3,500 lines). Leave out the incidents (the "Observed" sections and other passages that tell an incident with a proposal): an earlier step has drafted them under `reports/frictions/`. Read those files to see which passages it took, so that nothing falls between the two. A proposal that sits outside an incident and is not in those files is yours.
>
> Where each unbuilt proposal goes, under `research_notes/salon unbuilt/` (the folder name has a space; create it):
> - The person's choice 150 of SAL-TK-548 (2026-12-18), "A research note": `boards-and-spawn.md` holds the proposals of sections 9 and 10 (boards, swarms, spawn rights). No plan owes them.
> - Choice 151 (2026-12-18), "A research note": `catalogue.md` holds the Catalogue's clerk and concept register, the address resolve and mint tools, the address index and the unused address kinds of sections 15 and 16. No plan owes them.
> - Choice 152 (2026-12-18), "A research note": one note for each subject: the triage tiers and model profiles of section 4, the unbuilt provider features of section 5, and skills as a step feature of section 13. No plan owes them.
> - An unbuilt proposal or open point that no choice names goes into a research note of its subject in the same folder.
>
> Check each moved proposal against the code under `src/` and confirm that it is not built. Much of design.md describes what is built, and some "proposals" have since been built: do not move those. Where a proposal is partly built, move the unbuilt part and say what exists. Each note should read on its own, with no "section N of design.md" left as the only explanation, and should keep the person's quoted words with their dates where a proposal rests on them.
>
> Research findings that a reader may still want (what others do, what others got wrong) go under `research_notes/`, one file for each subject. Look at what is already there first, and do not repeat it. Other history is dropped. Behaviour that salon has now belongs to other steps, which put it in the concepts and manual; do not write it there.
>
> Do not change `docs/salon/design.md`. Follow `docs/salon/styles/language.md`; British spelling.
>
> Done when your account:
> - lists each proposal and open point with its home, or says why it was dropped or found built;
> - names each unbuilt proposal that closes a security gap, such as a write outside a step's worktree going unseen (so that, for example, a planted git hook would run at salon's next commit). For each, say what you checked in the code and whether the gap is still there. Change no code.
>
> The step's line, as the user approved it: **Unbuilt proposals and research leave.** The step goes through every section of `docs/salon/design.md`, leaving out the incidents that `SAL-PL-49d` moves. Each proposal that is not built and that the three choices under "Decided" name goes into the research note that the choice names, under `research_notes/salon unbuilt/`. An unbuilt proposal or open point that no choice names goes into a research note of the proposal's subject in the same folder. The step checks against the code that each moved proposal is not built. Research findings that a reader may still want go under `research_notes/`, one file for each subject, and other history is dropped. The step's account lists each proposal and its home, and names each unbuilt proposal that closes a security gap, such as a write outside a step's worktree going unseen. `design.md` is not changed.
>
> This is step SAL-PL-49f of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The unbuilt proposals and open points from `design.md` now have notes under `research_notes/salon unbuilt/`. I ticked `SAL-PL-49f`. `design.md` and the code are unchanged. I checked against `src/` by reading and searching only, with no build or test run.  **Security gaps, all still open** (details and proposals are in `security-gaps.md`):  \| Proposal \| What I checked \| State \| \|---\|---\|---\| \| Catch writes outside the worktree, and run salon's git with hooks off \| Scope checks look only at the worktree. No `core.hooksPath` is set. `--no-verify` skips only some hooks. \| **Open.** Agents' own tools can't write there, but the checks, builds and tests salon runs can. A planted `post-checkout` or `prepare-commit-msg` hook would run at salon's next git command. \| \| Sandbox the commands salon runs \| `Shell.cs` runs them with your full rights and network. \| **Open** \| \| A secret per server start, for shared machines \| The server is loopback only, but accepts requests with no `Origin` header and has no sign-in. \| **Open on a shared machine.** You decided to assume one user. \| \| Secret scan over the task summary before commit \| No scan exists. \| **Open** \| \| Protect salon's own validator and engine code \| `salon.json` adds no `protectedPaths`. \| **Open.** A protected path blocks every step from writing it, so this needs a new kind of rule. \|  Some security rules only matter once a feature exists: script approval, board isolation, injection through catalogue definitions and protected skills. Each is recorded with its feature. A shell right would also carry your full rights.  **Where everything else went**  \| Note \| Proposals and open points \| \|---\|---\| \| `boards-and-spawn.md` \| Boards and their tools, rules and storage; whether the project board is committed; delivering messages mid-session; swarms (decided not to build); spawn rights \| \| `catalogue.md` \| Clerk and requests; concept register; resolve and mint tools; address index and checking; unused address kinds; part-of-task addresses; collisions between two clones; automatic expansion \| \| `triage.md` \| Tiers; floors and promotion; recording the choice; confirming instead of reviewing; running in the main tree \| \| `model-profiles.md` \| Profiles; choosing a model; review by a different vendor \| \| `provider-features.md` \| Missing capability flags; raw API adapters; compressing on demand; telling a step to re-read its brief; usage reported while a step runs \| \| `skills.md` \| Skills as a step feature; the Blazor plugin \| \| `tools-and-rights.md` \| Shell right; `script` tool; probe tests; `search`; a tester that can't see the code; free-form roles; project role prompts \| \| `review-feedback.md` \| Findings only for the author; the form of a finding; verdict naming its commit; comments on diff lines \| \| `server-and-desktop.md` \| HTTP API and hub; stopping a running step; tray icon, logon start and updates; desktop shell; listening beyond localhost; chaining Desk proposals; kept slots on the plane; provisional numbers; a second real user \| \| `project-state.md` \| Summary volume; docs generators; path overrides; prune command; summary front matter; `stretch_goals.md` harvest; two state rules to write down \|  **Found built, so not carried as unbuilt** - A second provider (Codex). - Switching off the providers' own sub-agents. - Reviewers reading through salon's tools, though not pinned to fixed commits. - A verifier on a different model from the author. - Who may edit a plan mid-task (`plan_step`). - Level B of designer freedom. - Rerunning a check whose run broke off, which `design.md` still calls unbuilt.  The notes say what exists where something is only partly built.  **Dropped as history:** the build order, the bootstrap steps and first-iteration rules, the decided items among the open decisions, and most of the MAUI comparison. "No check on edit" is a decision not to do something, so I left it out too.  **Research:** I added no research file, because the existing notes already cover what others do and got wrong. The `dotnet/skills` review is in `skills.md`. The incidents stay with the drafts under `reports/frictions/`.  **Not verified:** whether every step of the update flow is built. For the Blazor plugin I only searched `.claude/`, which doesn't show whether it is installed elsewhere. | 408027 | e70bfbbd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Code claims in the notes checked and they hold   I confirmed these against `src/`. `HostApp.RefuseOtherOrigins` lets a request with no `Origin` header through, and Kestrel listens on loopback only. Nothing in `src/` sets `core.hooksPath`. `--no-verify` is on salon's commits and merges in `GitSourceControl.cs`. A task step starts Claude Code with `--tools ""`. A conversation gets `Read,Glob,Grep` only. Codex runs with `--sandbox read-only` and `agents.enabled` false. `ProviderCapabilities.Sandbox` is declared and no adapter sets it. `ISessionCompressor.CompressAsync` is declared and nothing implements or calls it. `SearchConfig` exists and no tool uses it. `docs/salon/salon.json` adds no `protectedPaths`. So the five security gaps in `security-gaps.md` are still open, as the account says. - note: Coverage of design.md against the notes   I went through the headings of all 16 sections and searched for every "Proposed", "not built", "Open:" and "not yet" line. Each unbuilt proposal or open point outside the "Observed" sections has a home in one of the notes: the open points of sections 8, 9, 15 and 16; scripts and the probe directory; reading through tools; writes outside the worktree; the sandbox; review feedback; two rules of state; the server's process model and live control; tray, logon start and updates; one user per machine; chaining Desk proposals; kept slots; provisional numbers; skills; render mode, found built. Proposals inside "Observed" sections are left to `reports/frictions/` (SAL-PL-49d), as the task asks. The notes read on their own and keep the person's quoted words with dates. design.md and the code are unchanged. - note: One built item missing from the 'found built' list   design.md, section 16, says of the Desk executing on a plan basis (2026-11-30, `plans/done/plan_execution_plan.md`) "Not built". It is built: approved plans have branches, owners and landings. It is rightly not carried into a note, but the account's "Found built" list does not name it. This changes no file. - unverified: Not every design.md section read word for word   Section 3 (GUI, about 600 lines) and section 11's Evals part were checked by headings and keyword searches, not read in full. An unbuilt proposal written there without the words "Proposed", "not built" or "Open" could have been missed. | 194114 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,521 tests passed

## Tool calls

- implement attempt 1: `read_file` 63, `list_files` 11, `search_files` 89, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 12, `search_files` 20

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 1 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Code claims in the notes checked and they hold   I confirmed these against `src/`. `HostApp.RefuseOtherOrigins` lets a request with no `Origin` header through, and Kestrel listens on loopback only. Nothing in `src/` sets `core.hooksPath`. `--no-verify` is on salon's commits and merges in `GitSourceControl.cs`. A task step starts Claude Code with `--tools ""`. A conversation gets `Read,Glob,Grep` only. Codex runs with `--sandbox read-only` and `agents.enabled` false. `ProviderCapabilities.Sandbox` is declared and no adapter sets it. `ISessionCompressor.CompressAsync` is declared and nothing implements or calls it. `SearchConfig` exists and no tool uses it. `docs/salon/salon.json` adds no `protectedPaths`. So the five security gaps in `security-gaps.md` are still open, as the account says. - note: Coverage of design.md against the notes   I went through the headings of all 16 sections and searched for every "Proposed", "not built", "Open:" and "not yet" line. Each unbuilt proposal or open point outside the "Observed" sections has a home in one of the notes: the open points of sections 8, 9, 15 and 16; scripts and the probe directory; reading through tools; writes outside the worktree; the sandbox; review feedback; two rules of state; the server's process model and live control; tray, logon start and updates; one user per machine; chaining Desk proposals; kept slots; provisional numbers; skills; render mode, found built. Proposals inside "Observed" sections are left to `reports/frictions/` (SAL-PL-49d), as the task asks. The notes read on their own and keep the person's quoted words with dates. design.md and the code are unchanged. - note: One built item missing from the 'found built' list   design.md, section 16, says of the Desk executing on a plan basis (2026-11-30, `plans/done/plan_execution_plan.md`) "Not built". It is built: approved plans have branches, owners and landings. It is rightly not carried into a note, but the account's "Found built" list does not name it. This changes no file. - unverified: Not every design.md section read word for word   Section 3 (GUI, about 600 lines) and section 11's Evals part were checked by headings and keyword searches, not read in full. An unbuilt proposal written there without the words "Proposed", "not built" or "Open" could have been missed."

## Files reported changed

- `research_notes/salon unbuilt/boards-and-spawn.md`
- `research_notes/salon unbuilt/catalogue.md`
- `research_notes/salon unbuilt/model-profiles.md`
- `research_notes/salon unbuilt/project-state.md`
- `research_notes/salon unbuilt/provider-features.md`
- `research_notes/salon unbuilt/review-feedback.md`
- `research_notes/salon unbuilt/security-gaps.md`
- `research_notes/salon unbuilt/server-and-desktop.md`
- `research_notes/salon unbuilt/skills.md`
- `research_notes/salon unbuilt/tools-and-rights.md`
- `research_notes/salon unbuilt/triage.md`
