---
task: 20261229-1139-plan
address: SAL-TK-1136
workflow: plan
stopped: gate
started: 2026-12-29T00:39:18Z
ended: 2026-12-29T01:02:43Z
branch: sal/tk-1136
base: 81a183f8499273098769d6f23f9bacadba24bf0e
tokens: 1667404
by-model: claude-opus-5-6=435055, claude-sonnet-5-6=797294
budget: 0
---

# Task 20261229-1139-plan

## Task

> ## What is wanted
>
> A plan for a way to wake a Specialist, at a bounded rate, to examine a sample of the work that has landed. Write the plan only. Change no code.
>
> ## The problem
>
> The person wants a Specialist, `Critic`, that judges the design of salon's code after work lands. It is to make occasional spot-checks at a modest, bounded cost. The person's words: "A spot-check should be a sample, not a second review of everything that lands", and "Give ordinary changes a chance of being examined". They asked for this limitation to be brought to them with a proposal.
>
> Salon cannot do that today:
>
> - A path listener gives a turn for commits that touch its paths, so one on `src/**` wakes the Specialist for almost every landing of code. `SpecialistListening.Match` in `src/Salon.Core/SpecialistListening.cs` decides it, and `src/Salon.Engine/SpecialistEvents.cs` looks at each first-parent commit.
> - No listener has a rate, a count, a schedule or a random choice.
> - The landing of another's task is no event for a Specialist, except through paths or `wait_on_task`.
> - A cap bounds what is spent in a limit period. It does not choose what the spending goes on: a broad listener would use up the cap on whatever landed first.
> - Only the person's feedback is gathered before it gives a turn (`HearFeedback` in `SpecialistEvents.cs`).
>
> The need is general. Any repository may want a Specialist that samples landed work, for security, documentation, accessibility or test quality. Nothing in the feature may be about design criticism or about this repository.
>
> ## What the result must do
>
> - A Specialist's definition can ask for samples, with a rate that the person sees and accepts at activation. Any number of landings in between gives no more turns than the rate allows.
> - Salon picks the work, so that an ordinary change has a real chance. The Specialist's own habits do not decide the sample.
> - The turn names the work picked, with what the Specialist needs to find it: its address, its summary and its commits or files. It also tells briefly what else landed since the last sample, so that the Specialist may take another piece where it has grounds for suspicion.
> - Nothing is spent when nothing landed. Choosing the sample uses no model.
> - A sample counts against the Specialist's cap, as any turn does. Pauses and usage limits hold it. Missed samples do not pile up into several turns.
> - A restart of the server neither repeats a sample nor loses the rate.
> - It holds up no landing and reopens no review.
> - Existing definitions and listeners behave as before.
>
> ## A shape to weigh
>
> One listener of a new kind, "sample", with a least interval between turns and optional paths. When the interval has passed and something has landed since, salon picks one landed piece of work at random and gives one turn. This is the Desk's suggestion and not settled. Weigh it against others, such as one landing in every N or a fixed chance for each landing, and say why the plan's choice is better.
>
> Put to the person, as questions with a recommended answer, what is theirs to decide. Likely ones are the default rate, whether a landed plan counts as one piece or as its tasks, and whether a local edit of a listener may raise the rate that was accepted.
>
> Consider too:
>
> - Whether a Specialist can read enough about landed work. It reads the main checkout. `docs/salon/tasks/<id>/summary.md` names the files a task reported changed, and `docs/salon/plan-runs/<plan>/` holds landing diffs that git ignores. It is not offered `task_changes` or git history, and the branch tools refuse once a branch is removed.
> - What a sample turn costs. Samples come far apart, so the provider's cache of the session will have gone. `docs/salon/manual/turn-cost-baseline.md` measured that a turn after more than an hour's break mostly reads the old session again.
> - How the person sees when the last sample was, what was picked and what it cost.
>
> ## Where to look
>
> - `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/SpecialistInbox.cs`
> - `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistTurns.cs`, `src/Salon.Engine/SpecialistListeners.cs`
> - `src/Salon.Core/Texts/specialist.md`
> - `docs/salon/manual/server.md`: "Specialist definitions", "Listeners", "What a Specialist hears", "A Specialist's turns" and "What a Specialist may spend"
> - `docs/salon/manual/plugins/design.md`, where it speaks of listeners and what their turns cost. Another Specialist, `plugins`, studies economical detection of architectural changes. This plan does not depend on that work.
>
> ## Limits
>
> - Files under `docs/salon/specialists/` are written only by the `specialist` workflow. So the plan has no step that edits `critic.json`. It says that adding the sample to that definition is a separate task once the feature has landed, and that the person then accepts the changed definition.
> - Keep it small. A general scheduler or a set of cron-like rules is not wanted.
>
> ## How to tell that it is done
>
> The plan meets each point under "What the result must do" with a step and a test that would catch its failure, names the documents that change, and ends in a trial by the person with a real Specialist.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I've put four choices to you (167 to 170 of SAL-TK-1136) and written a draft of SAL-PL-108. **The draft has no steps yet**, because they depend on your answers. I changed no code.  \| Choice \| What it asks \| My recommendation \| \|---\|---\|---\| \| 167 \| Where the sampling rate lives, and whether a local edit may change it \| A new `samples` key in the definition only, with no local edit \| \| 168 \| Whether a definition must state how often, or salon has a default \| The definition must state it, in whole hours \| \| 169 \| Whether a landed plan is one piece or each of its tasks \| Each plan landing is one piece \| \| 170 \| Whether a sample turn may start a new session after a long break \| Yes, for large sessions, on turns that are only a sample \|  **Shape of the draft:** - Salon draws one piece at random from everything that landed in an interval, and draws at the end of that interval. This caps the number of turns however much lands, and gives each piece the same chance. Drawing as soon as something landed after a quiet spell would always pick that first landing. - A Specialist today can't see what a particular landing changed. The plan adds a tool that shows that diff, only for Specialists that ask for samples.  **Not verified:** - No Specialist turn cost has ever been measured, so the figures in choice 170 are from plan owners and the Desk. - I haven't run `salon plan check` on the draft.  There is also no `Critic` definition in this checkout yet. Adding sampling to it will be a separate task once the feature lands. | 311201 | b1698600 |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I wrote the plan for rate-limited random sampling of landed work, `SAL-PL-108`, in `docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md`. I changed no code.  **How it would work** - A definition gains `samples`, with a required `everyHours` and optional `paths`. A faster rate waits for your confirmation; a slower one, or removing it, applies at once. - Once that many hours have passed since the oldest unsampled piece landed, salon picks one piece at random and gives one turn. A whole plan landing counts as one piece. - The turn names the pick and lists what else landed. A new `landed_changes` tool shows the Specialist what a landing changed. - A turn that is only a sample can start a new session, and the Specialist's column shows the last pick and its cost.  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-108a` \| Adds `samples` to the definition and to what you confirm \| \| `SAL-PL-108b` \| Reads landed pieces from the logs \| \| `SAL-PL-108c` \| Adds the `landed_changes` tool \| \| `SAL-PL-108d` \| Draws the sample and gives its turn \| \| `SAL-PL-108e` \| Starts a new session for a sample-only turn \| \| `SAL-PL-108f` \| Shows the last sample in the column \| \| `SAL-PL-108g` \| Gate: the feature lands \| \| `SAL-PL-108h` \| Your trial with a real Specialist \|  Your answers to choices 167 to 170 are recorded under "Decided".  **Choices I made that you might want to change** - **One draw per interval:** unlike "one in every N" or a fixed chance per landing, this caps the number of turns however much lands. - **A sample comes one interval late:** picking as soon as something lands after a quiet spell would always choose that first landing. - **Not sampled:** hand-made commits, the Specialist's own tasks, and landings that only wrote task or plan-run records.  **Left undone:** adding sampling to `Critic` isn't a step, because only the `specialist` workflow can write that file. There is no `critic.json` in this checkout yet. Once the feature lands, a separate task adds `samples` and you accept the changed definition.  **Not verified** - I couldn't run `salon plan check`; the workflow's `check` step runs it. - No Specialist turn cost has ever been measured, so the expected saving from a new session rests on figures from plan owners and the Desk. | 190927 | 6c23086d |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I wrote the plan for rate-limited random sampling of landed work, `SAL-PL-108`, in `docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md`. I changed no code.  **How it would work** - A Specialist's definition gains `samples`, with a required `everyHours` and optional `paths`. A faster rate waits for your confirmation; a slower one, or removing it, applies at once. - Once that many hours have passed since the oldest unsampled piece landed, salon picks one piece at random and gives one turn. A whole plan landing counts as one piece. - The turn names the pick and lists what else landed. A new `landed_changes` tool shows the Specialist what a landing changed. - A turn that is only a sample can start a new session, and the Specialist's column shows the last pick and its cost.  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-108a` \| Adds `samples` to the definition and to what you confirm \| \| `SAL-PL-108b` \| Reads landed pieces from the logs \| \| `SAL-PL-108c` \| Adds the `landed_changes` tool \| \| `SAL-PL-108d` \| Draws the sample and gives its turn \| \| `SAL-PL-108e` \| Starts a new session for a sample-only turn \| \| `SAL-PL-108f` \| Shows the last sample in the column \| \| `SAL-PL-108g` \| Gate: the feature lands \| \| `SAL-PL-108h` \| Your trial with a real Specialist \|  Your answers to choices 167 to 170 are recorded under "Decided".  **Choices I made that you might want to change** - **One draw per interval:** unlike "one in every N" or a fixed chance per landing, this caps the number of turns however much lands. - **A sample comes one interval late:** picking as soon as something lands after a quiet spell would always choose that first landing. - **Not sampled:** hand-made commits, the Specialist's own tasks, and landings that only wrote task or plan-run records.  **Since the last check** The check failed because steps `a` to `f` list files that other open plans also list, with no order between them. I gave each of the six a `Same file:` reason instead of a wait, since none needs other plans' work first. Waiting would have held sampling behind unrelated work, some of it waiting on things only you can do.  **Left undone:** adding sampling to `Critic` isn't a step, because only the `specialist` workflow can write that file. There is no `critic.json` in this checkout. Once the feature lands, a separate task adds `samples` and you accept the changed definition.  **Not verified** - I couldn't run `salon plan check`; the workflow's `check` step runs it. - The failed check also named `SAL-PL-104g`, but the copy of that plan here ends at step `e`. The new reason on `SAL-PL-108f` describes only the steps I could read. - No Specialist turn cost has ever been measured, so the expected saving from a new session rests on figures from plan owners and the Desk. | 125618 | aa90338d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-108a leaves out "Activation on this machine"   SAL-PL-108a changes which changes of a definition hold at once and which wait for confirmation, but says that it updates only "Specialist definitions" in docs/salon/manual/server.md. The section "Activation on this machine" (server.md:915) lists both: "At once" (line 931) and "After confirmation" (line 933). Neither list would mention samples. The step should say that it updates that section too: a slower rate, narrower paths or no samples at once; samples, a faster rate or wider paths after confirmation. - to fix: SAL-PL-108c leaves server.md's list of tools false   server.md:1152, in "A Specialist's conversation", says "The only tools salon gives a Specialist are ..." and lists them. SAL-PL-108c adds `landed_changes`, but says only that it begins the section "Samples of landed work". The step should say that it updates that list. The same section says what a session is told (line 1169). SAL-PL-108d adds the standing text "Samples" to that, and does not name the section either. - to fix: SAL-PL-108b misreads a landing found made already   SAL-PL-108b takes a plan's change as `From` to `Commit` for every `LandingMerged`. Where a merge was made and cut off before it was recorded, src/Salon.Engine/PlanLandings.cs:476-481 records `From` as the tip of the repository's branch, which already holds `Commit`. The diff is then empty, so the piece is never listed, or it runs backwards over later work, so the piece names another work's changes. The case is rare, but the step covers the like case for a task and not for a plan. The step should say from which commits the change is read there, or that such a record is no piece, and name a test for it. - to fix: SAL-PL-108a and SAL-PL-108d name no place or rule   Both steps draw on the page. The row "Samples" of SAL-PL-108a appears in the difference table of the Specialist's column (src/Salon.UI/World/SpecialistColumn.razor:53). The waiting sample of SAL-PL-108d appears on the Status tab under "Why it will take a turn", and the rule `salon:sample` in the Listeners tab. Neither step names its place, or the rule it checked in docs/salon/styles/layout.md, "The right-hand column". Those rules say that a difference is "a table of the field, what is accepted here and what is committed now", and that Status shows why the Specialist will take a turn "with five reasons in place". - to fix: SAL-PL-108d does not tie the last draw to its turns   SAL-PL-108f shows the weighted tokens of the turns given on the last sample, failed tries included. SAL-PL-108d keeps "the last draw" without saying what it holds. `SpecialistInbox.Handle` removes a batch's reasons once a turn succeeds, so nothing kept afterwards says which batch took the sample. SAL-PL-108f does not list src/Salon.Core/SpecialistInbox.cs in its `Files:`, so it cannot add the tie itself. SAL-PL-108d should say that the last draw holds the time, the pick's address and title, and the batch that took it. The conversation's log already records each batch as `reasons:<batch>` (src/Salon.Engine/SpecialistRoom.cs:243), so the turns can then be found. - follow-up: Where SAL-PL-108d takes its random source   If the random source goes into the constructor of `SpecialistEvents`, these callers change too and are not in the `Files:` of SAL-PL-108d: src/Salon.Engine/SpecialistActivations.cs:41, src/Salon.Host/SpecialistCommands.cs:127 and several tests of tests/Salon.Host.Tests. Give the source to the draw alone, or list those files. - unverified: SAL-PL-104g could not be read   The planner names SAL-PL-104g, but this checkout's copy of SAL-PL-104 ends at step e. What the `Same file:` reasons of SAL-PL-108 say of SAL-PL-104 could not be compared with that step. I also did not compare the `Same file:` reasons in detail with the steps of SAL-PL-101, SAL-PL-102, SAL-PL-103, SAL-PL-105 and SAL-PL-107. Compare them with the plans on main. | 435890 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: I've finished editing the plan and sent my report; this is the final account.  I wrote the plan for rate-limited random sampling of landed work, `SAL-PL-108`, in `docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md`. I changed no code.  **How it would work** - A Specialist's definition gains `samples`, with a required `everyHours` and optional `paths`. A faster rate waits for your confirmation; a slower one, or removing it, applies at once. - Once that many hours have passed since the oldest unsampled piece landed, salon picks one piece at random and gives one turn. A whole plan landing counts as one piece. - The turn names the pick and lists what else landed. A new `landed_changes` tool shows the Specialist what a landing changed. - A turn that is only a sample can start a new session, and the Specialist's column shows the last pick and its cost.  \| Step \| What it does \| \|---\|---\| \| `SAL-PL-108a` \| Adds `samples` to the definition and to what you confirm \| \| `SAL-PL-108b` \| Reads landed pieces from the logs \| \| `SAL-PL-108c` \| Adds the `landed_changes` tool \| \| `SAL-PL-108d` \| Draws the sample and gives its turn \| \| `SAL-PL-108e` \| Starts a new session for a sample-only turn \| \| `SAL-PL-108f` \| Shows the last sample in the column \| \| `SAL-PL-108g` \| Gate: the feature lands \| \| `SAL-PL-108h` \| Your trial with a real Specialist \|  Your answers to choices 167 to 170 are recorded under "Decided".  **Choices I made that you might want to change** - **One draw per interval:** unlike "one in every N" or a fixed chance per landing, this limits the number of turns however much lands. - **A sample comes one interval late:** picking as soon as something lands after a quiet spell would always choose that first landing. - **Not sampled:** hand-made commits, the Specialist's own tasks, and landings that only wrote task or plan-run records. - **A rare plan landing is also skipped:** if a landing is cut off and later found already merged, the log doesn't show what it changed.  **Changes since the last review** - **Manual sections:** the steps now name "Activation on this machine" and both affected parts of "A Specialist's conversation". - **Reading landed changes:** `SAL-PL-108b` now covers the cut-off plan landing, and a task merged without a merge commit, each with a test. - **The page:** `SAL-PL-108a` and `SAL-PL-108d` now say where their additions appear and which layout rule they keep. - **Sample cost:** the last draw now records which batch of turn reasons took it, so `SAL-PL-108f` can find the turns to count. - **Random source:** the draw is its own class, so other callers don't change. - **Outdated notes:** my reasons for sharing files treated `SAL-PL-86s` as still to come, but `SAL-PL-93` has already built it.  **A defect I found, from reading the code only** A Specialist that is archived and activated again restarts its batch numbers at 1, while its conversation still remembers the old ones. Salon would then treat new reasons as already answered and never pass them on. `SAL-PL-108d` fixes this; I also posted it to the Desk, since it could be fixed sooner on its own.  **Left undone:** adding sampling to `Critic` isn't a step, because only the `specialist` workflow can write that file, and there is no `critic.json` in this checkout. Once the feature lands, a separate task adds `samples` and you accept the changed definition.  **Not verified** - I couldn't run `salon plan check`; the workflow's `check` step runs it. - The copy of `SAL-PL-104` here ends at step `e`, so I couldn't read the `SAL-PL-104g` that an earlier check named, or compare against the plans on main. - No Specialist turn cost has ever been measured, so the expected saving from a new session rests on figures from plan owners and the Desk. | 169548 | 6358bada |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-108c: server's tool list test omits the new tool   `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` names every tool in `EveryTool`, and `SAL-PL-108c` does not list the file. The test does not fail without the change, because the server lists only the tools whose names it is given. The server's serving of `landed_changes` is then not covered there. The author of `SAL-PL-108c` can add the name. - follow-up: SAL-PL-108c: probes would score landed_changes as an act   `Reading` in `src/Salon.Eval/ProbeTools.cs` names salon's tools that only tell an agent something, so that a probe does not score them as its first act. `landed_changes` is such a tool, and `SAL-PL-108c` does not name the file. It matters only once a probe offers the tool. - follow-up: SAL-PL-108c: one merge commit can stand for two landings   `landed_changes` finds a piece by its merge commit. A task whose work is found merged already records `Merged` with `Commit` set to the head of the checked-out branch (`Driver.MergeBack`), which can be the merge commit of another landing. `SAL-PL-108b` lists both as pieces with different changes, and `SAL-PL-108c` does not say which one the tool answers with. The case is rare. The author of `SAL-PL-108c` can answer with both, or let the piece's address decide. - unverified: Open steps on main that share files with SAL-PL-108   The `Same file:` lines compare the steps with open steps of SAL-PL-101 to SAL-PL-105 and SAL-PL-107. I could not check all of them: in this checkout SAL-PL-104 ends at step e, and the last review spoke of a `SAL-PL-104g`. The plan may have been compared with a newer state of the main branch than I can read. | 434220 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 40, `search_files` 46, `list_files` 6, `plan_note` 1, 2 refused
- plan attempt 2: `list_files` 4, `read_file` 26, `search_files` 36, `plan_note` 1
- plan attempt 3: `list_files` 5, `read_file` 7, `search_files` 22, `read_board` 1, `plan_note` 1
- review attempt 1: `read_file` 28, `list_files` 1, `search_files` 32
- plan attempt 4: `list_files` 2, `read_file` 19, `search_files` 21, `read_board` 1, `plan_note` 1, `post` 1
- review attempt 2: `read_file` 23, `search_files` 20

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1
- review attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-108c: server's tool list test omits the new tool   `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` names every tool in `EveryTool`, and `SAL-PL-108c` does not list the file. The test does not fail without the change, because the server lists only the tools whose names it is given. The server's serving of `landed_changes` is then not covered there. The author of `SAL-PL-108c` can add the name. - follow-up: SAL-PL-108c: probes would score landed_changes as an act   `Reading` in `src/Salon.Eval/ProbeTools.cs` names salon's tools that only tell an agent something, so that a probe does not score them as its first act. `landed_changes` is such a tool, and `SAL-PL-108c` does not name the file. It matters only once a probe offers the tool. - follow-up: SAL-PL-108c: one merge commit can stand for two landings   `landed_changes` finds a piece by its merge commit. A task whose work is found merged already records `Merged` with `Commit` set to the head of the checked-out branch (`Driver.MergeBack`), which can be the merge commit of another landing. `SAL-PL-108b` lists both as pieces with different changes, and `SAL-PL-108c` does not say which one the tool answers with. The case is rare. The author of `SAL-PL-108c` can answer with both, or let the piece's address decide. - unverified: Open steps on main that share files with SAL-PL-108   The `Same file:` lines compare the steps with open steps of SAL-PL-101 to SAL-PL-105 and SAL-PL-107. I could not check all of them: in this checkout SAL-PL-104 ends at step e, and the last review spoke of a `SAL-PL-104g`. The plan may have been compared with a newer state of the main branch than I can read."

## Files reported changed

- `docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md`
