---
task: 20261218-2134-plan
address: SAL-TK-563
workflow: plan
stopped: gate
started: 2026-12-18T10:34:14Z
ended: 2026-12-18T10:47:52Z
branch: sal/tk-563
base: 2afcbda401de98d5fb007cc8fd8f9e16a87b04b6
tokens: 578255
by-model: claude-opus-5-5=100994, claude-sonnet-5-5=376267
budget: 0
---

# Task 20261218-2134-plan

## Task

> Write a plan for an option that lands a task's work, and a plan's landing, as a single commit on the target branch, in place of today's merge commit. It is set per repository, and today's merge stays the default unless the person decides otherwise.
>
> Purpose, from the person: a shorter, linear history. Investigate before deciding the shape.
>
> Where to start: the source control seam, src/Salon.SourceControl.Abstractions/ISourceControl.cs (`Merge`, `MergeCommits`, `MergeMarked`) and its git implementation. Then find every caller that lands work: a task merged into `main` or into a plan's branch `sal/pl-N`, a plan landing its branch, and mends.
>
> The plan is to settle, with the person where it is a choice:
> - What "single commit" means at each level. A task into a plan branch, the plan branch into main, or both. Squash with the base as parent, or rebase then squash. What happens on a conflict, and how it is shown to the person as merge conflicts are now.
> - What in salon relies on merge commits or on a task's commits being ancestors of the target, and must change or be guarded. For example: how salon tells that a task's "work is in the last commit", the commit message trailers and subjects salon reads back, ticks of plans on other branches, a Specialist's sources read by commit, friction and accounts that name attempt commits, reverting a landing, and `update`. List each one found, with its file.
> - Where the setting lives (salon.json or similar), its name and values, and how a repository that switches midway behaves.
> - What the attempt commits and task branches become after a squash. Are they kept, and for how long?
> - Tests at the source control seam and in the engine, and which manual and concept pages change (SAL-CN-2 task among them).
>
> Done when the plan has ordered steps, each small enough for one task, with steps that change the same central file ordered one after another. It should also record what was decided and any risk left open.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I looked into what lands work today and what would break under squashing, and saved that as a draft. The plan isn't finished: its steps wait on two choices I've put to you.  - **Which landings become one commit (choice 126):** I recommend only those that reach `main`. A task with no plan would be one commit, and so would each plan gate's landing. Plan branches would keep today's merges inside them. - **What the setting is called (choice 127):** I recommend `"landAs": "merge" \| "squash"`, with `merge` when it's left out. `landing` already means the checks run before a landing.  **What squashing would break.** Several parts of salon work out whether work has landed by checking that its commits are ancestors of the target, which a squash removes:  - **Crash recovery:** a landing cut off before it was recorded would not be recognised. A plan landing could then be reverted after it had already reached `main`. - **Waits and messages:** waits on a plan's task, and "its work is in the last commit", would read as not landed. - **Specialists:** a Specialist could be told about its own task's work as if someone else had changed it, and spend budget on that.  The plan's steps will need to cover each of these.  **The draft** is `docs/salon/plans/SAL-PL-50-squash-landing.md`. It has no steps, territory or "Decided" section yet, and I'll add them once you've answered. I also left a note with step ideas for the plan's owner.  I changed no code and ran no builds or tests. The draft rests on reading the code, so nothing in it has been confirmed by running it. | 200459 | a42919b4 |
| plan | 2 | claude-sonnet-5-5 | passed: I wrote the plan, `SAL-PL-50`, in `docs/salon/plans/SAL-PL-50-squash-landing.md`, replacing my earlier draft. Both your answers are recorded under "Decided": only what reaches `main` is squashed, and the setting is `"landAs": "merge" \| "squash"`, with `merge` as the default.  **The steps** 1. `SAL-PL-50a`: two new git operations, making a commit with chosen parents and a fast-forward that never creates a merge commit. 2. `SAL-PL-50b`: the `landAs` setting, and a task with no plan landing as one commit. 3. `SAL-PL-50c`: one lookup that says whether work has landed, for places that currently rely on commit ancestry. 4. `SAL-PL-50d`: plan gate landings as one commit, including recovery if a landing is cut off. 5. `SAL-PL-50e`: Specialists still recognise their own landed work after a squash. It can run alongside `SAL-PL-50d`. 6. `SAL-PL-50f`: the gate where it all lands. To turn squashing on afterwards, set `landAs` in `docs/salon/salon.json` yourself.  **A choice of mine to check.** After a squashed gate, the plan branch gets one extra "join" commit that links its old history to the new commit on `main`. Without it, a task still running when the gate lands could conflict with its own plan's work. `main` stays linear.  **Risks the plan leaves open** - Switching from `squash` back to `merge` while a plan is running brings that plan's old branch history into `main`. The files are still correct. - If you squash a task by hand, `salon merge` only recognises it while `main` hasn't since changed the same lines. Otherwise it shows a conflict. - An older salon build may not be able to read logs that record a squash. - The tags that keep squashed commits are local, so a fresh clone won't have them.  **Not verified.** The plan rests on reading the code. I ran no builds, tests or plan check, and didn't try an older build against the new records. I changed no code. | 175808 | 655948fd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: How an older build reads a squash's records is unchecked   Under "Risks left open" the plan says nobody has checked how an older build reads an unknown record. Whether that happens depends on how SAL-PL-50b and SAL-PL-50d record the squash. New fields on `Merged` and `LandingMerged` are probably ignored by System.Text.Json's defaults. A new event type that the log records before the branch moves may make an older build's fold fail. I found no `IgnoreUnrecognizedTypeDiscriminators` under src. Before SAL-PL-50f lands, someone should check how `EventStore` and `PlanLog` treat an unknown event type, or the steps should prefer fields on existing events. - unverified: Docs coverage checked by search only   I searched docs/salon/concepts, docs/salon/manual and src/Salon.Core/Texts for merge and fast-forward behaviour. Each place that describes how a landing is merged is inside the Territory and is named by a step: SAL-CN-2 by SAL-PL-50b, SAL-CN-9 and SAL-CN-10 by SAL-PL-50d, and server.md by SAL-PL-50e. I did not read commands.md or page.md in full to confirm which passages SAL-PL-50d will change. | 201988 |  |

## Texts that judged

- review attempt 1: role `4B38BB727C16A85D`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 28, `search_files` 29, `list_files` 3, `plan_note` 1, 1 refused
- plan attempt 2: `list_files` 2, `read_file` 19, `search_files` 54, `delete` 1, `plan_note` 1, 2 refused
- review attempt 1: `read_file` 11, `search_files` 22, `list_files` 1

## Session compressions

- plan attempt 1: 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "This file has 3 part(s)."
- refused: plan attempt 2: `read_file` refused 2 times: "This file has 3 part(s)."
- review finding: review attempt 1: passed with findings: "- follow-up: How an older build reads a squash's records is unchecked   Under "Risks left open" the plan says nobody has checked how an older build reads an unknown record. Whether that happens depends on how SAL-PL-50b and SAL-PL-50d record the squash. New fields on `Merged` and `LandingMerged` are probably ignored by System.Text.Json's defaults. A new event type that the log records before the branch moves may make an older build's fold fail. I found no `IgnoreUnrecognizedTypeDiscriminators` under src. Before SAL-PL-50f lands, someone should check how `EventStore` and `PlanLog` treat an unknown event type, or the steps should prefer fields on existing events. - unverified: Docs coverage checked by search only   I searched docs/salon/concepts, docs/salon/manual and src/Salon.Core/Texts for merge and fast-forward behaviour. Each place that describes how a landing is merged is inside the Territory and is named by a step: SAL-CN-2 by SAL-PL-50b, SAL-CN-9 and SAL-CN-10 by SAL-PL-50d, and server.md by SAL-PL-50e. I did not read commands.md or page.md in full to confirm which passages SAL-PL-50d will change."

## Files reported changed

- `docs/salon/plans/SAL-PL-50-squash-landing.md`
