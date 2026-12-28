---
task: 20261228-2136-plan
address: SAL-TK-1102
workflow: plan
stopped: gate
started: 2026-12-28T10:36:17Z
ended: 2026-12-28T10:52:09Z
branch: sal/tk-1102
base: c3167a9214d6fc0aaa733c582b00476841bd2ff8
tokens: 1243611
by-model: claude-opus-5-6=374350, claude-sonnet-5-6=494911
budget: 0
---

# Task 20261228-2136-plan

## Task

> Write a plan so that a person who opens a task or a plan waiting for approval sees at once what is needed to decide, and so that the pictures agents take with `look` are kept and shown.
>
> It takes up two pieces of the person's feedback, both design ideas of 2026-12-28.
>
> Feedback 11, given on SAL-TK-1097 (a planning task at its `approve` step), quoted: "A Task at approve, on the initial click in, should form a summary of relevant information towards that approval. In the case of a planning task, it should show the task in a nice markdown formatted format as a prominent artifact here. At gates as well - consider what the user should know in order to decide to approve. Consider: being able to attach a screenshot grabbed by `look` to present as an acceptance artifact."
>
> Feedback 12, given on a `look` call in the transcript of SAL-TK-1096's review, quoted: "Where a Task does a look, we could present a grid of thumbnails expanding to full modal view of the look results. Looks can be kept until the task is accepted."
>
> In feedback 11, "show the task" is read as the plan document that the planning task wrote.
>
> WHAT HAPPENS TODAY (found by reading the code; nothing was run)
>
> 1. Pictures are lost. src/Salon.Engine/PageLooker.cs writes them to `looks` in the attempt's scratch folder. `RunStepAsync` in Driver.cs (about 3292 to 3320) discards that folder when the step ends. The page shows only the call's text, so the file paths in it (`Picture: ...`, StepTools.cs about 1007) no longer lead anywhere.
> 2. The transcript draws a `look` call as plain text (src/Salon.UI/Components/StepDetail.razor, about 387).
> 3. A task at its approve step opens on the Step tab. There it shows "Waiting on you", the kind, the time and the check steps (TaskDetail.razor about 40 to 45 and 204 to 211; StepDetail.razor about 107 to 124). The author's report is in Records, the diff in Change and the brief in Brief. A plan that a planning task wrote can be read only as a diff.
> 4. A plan's gate already shows more: the quotations of its `Read:` lines, the owner's findings, carried checks and check results (PlanCommands.razor about 165 to 220; SAL-CN-10). It shows no pictures. A plan's own approval shows refusals, territory, budget and which plans run side by side (about 113 to 163).
>
> A pattern to weigh for keeping and serving a picture: feedback's own pictures (src/Salon.Engine/FeedbackStore.cs, src/Salon.Host/Feedback.cs), with their type and size checks.
>
> WHAT IS WANTED
>
> Pictures (feedback 12):
> - The pictures of a `look` outlive the step that took them, and are kept at least until the task is accepted. They are then removed. What happens for a declined or given-up task is settled in the plan. Pictures are not committed to the repository.
> - A `look` call in the transcript shows its pictures as a grid of thumbnails. Pressing one opens it large in a dialog, usable by keyboard and on a phone. Each says what it shows: the path, and the view, size and light or dark where recorded.
> - A picture that is gone or cannot be read is said to be so, and breaks nothing else.
>
> Approval of a task (feedback 11):
> - Opening a task that waits at approve shows a summary for the decision first, without another click: what was asked, what was done, what the reviewer found, whether the checks passed, what is unsettled, and the size of the change with a way to the diff.
> - For a planning task, the plan's document at the commit to be approved is shown as formatted Markdown and is the prominent thing there.
> - Pictures chosen to show the result stand in the summary.
>
> Gates of a plan (feedback 11):
> - Review what a landing shows against the question "what must the person know to decide?" and add what is missing, pictures included. Keep what SAL-CN-10 already gives.
>
> FOR THE PLAN TO SETTLE
>
> - Who picks the acceptance pictures. The suggestion is that the author or the reviewer names a few of its own pictures with a short caption, and that the page never presents all of them as proof. Keep clear who took and chose each one: a picture is an agent's evidence and not a check that passed.
> - Pictures and plans. A task of a plan merges on its review, before the person sees the gate. Pictures removed at that merge would be missing at the gate, so "accepted" probably has to mean the landing for such a task.
> - A picture can be out of date where a later attempt changed the work. Say which attempt and commit it is from.
> - Where the pictures are kept, any limit on their size and number, and how they are cleaned up. The summary should be worked out from what is recorded, with no model run for it, unless the author finds that this is not enough.
> - How pictures are served, including to a paired phone, so that only salon's own kept pictures can be fetched and not other files.
> - How this fits the rules of docs/salon/styles/layout.md for the right-hand column and a task's body. Those say that each thing is in one tab, and that what waits on the person comes first. A change to those rules is written there.
> - Order against running plans that touch the same files: SAL-PL-96, SAL-PL-98 and SAL-PL-99 (StepDetail and the views of attempts).
>
> Earlier decisions to keep: in SAL-PL-30, "a gate which has a 'please read' note presents said information to the user in that one spot", and both the planner and the owner gather what a gate shows (choice 51 of SAL-TK-360, option a). In SAL-PL-46, long texts are a short preview that opens in a dialog. The plan document of a planning task is asked to be prominent, so weigh that against the preview pattern. SAL-PL-16 left "pictures for a reviewer and at the gate" out of its own scope; this plan takes up the gate part.
>
> Order suggested: keep and serve the pictures, show them in the transcript, then the task's approval, then the plan's gate. Each part should be useful when landed alone.
>
> HOW TO TELL IT IS DONE
>
> - Tests show that pictures are still there after the step ends and are removed when the plan says, and that a request for any other file is refused.
> - Tests show the approval summary for an ordinary task, a planning task, a task with no pictures and a gate.
> - Mock scenes hold a task at approve with pictures, a planning task at approve and a gate with pictures. Each is looked at in light and dark, at desktop and phone width.
> - The documents say the new behaviour: page.md, workflows.md (look) and architecture.md in docs/salon/manual, SAL-CN-10 in docs/salon/concepts, and docs/salon/styles/layout.md where its rules change.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan in `docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md`. No code changed, and nothing was run.  **What the plan builds** - **Keeping pictures (`SAL-PL-102a`–`d`):** `look` pictures are copied into a `looks/` folder in the task's folder, which git ignores. They're removed once accepted. The transcript shows them as thumbnails that open in a large dialog. - **Task approval (`e`–`h`):** agents can choose pictures to show. A task waiting at approve opens with a summary, and a planning task also shows its plan document, formatted. - **Plan gates (`j`–`k`):** a landing adds chosen pictures, what reviews left unsettled, and the size and diff of the change. Today the page shows no diff for a landing at all. - **Trial (`m`):** you decide one task and one gate, on desktop and phone.  **Choices I made that you might change** - **Declined or given-up tasks:** their pictures are removed 7 days later, so a retry still has them. - **Plan tasks:** their pictures stay until the plan lands, because you only see the gate after the task has merged. - **Limits:** a task keeps at most 200 pictures of up to 5 MB each. The author and the reviewer can each choose up to 4 to show. - **Waiting on other plans:** the transcript thumbnails wait for `SAL-PL-96` and `SAL-PL-98` to land, because they change the same files. The later steps follow, but keeping and removing pictures can start now. - **Command line:** it shows no pictures and no summary.  I didn't need to ask you anything. The plan's format and its gate `Read:` lines haven't been validated yet; the plan check comes next. | 278689 | 9ad256ec |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I've finished the fix and I'm writing up the result now.  The plan is in `docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md`. No code changed and nothing was run.  **What the plan builds** - **Keeping pictures (`SAL-PL-102a`–`d`):** `look` pictures are copied into a `looks/` folder in the task's folder, which git ignores. They're removed once accepted. The transcript shows them as thumbnails that open in a large dialog. - **Task approval (`SAL-PL-102e`–`h`):** agents can choose pictures to show. A task waiting at approve opens with a summary, and a planning task also shows its formatted plan document. - **Plan gates (`SAL-PL-102j`–`k`):** a landing adds chosen pictures, what reviews left unsettled, and the size and diff of the change. - **Trial (`SAL-PL-102m`):** you decide one task and one gate on the installed build, on desktop and a paired phone.  **Choices I made that you might change** - **Declined or given-up tasks:** their pictures are removed 7 days later, so a retry still has them. - **Plan tasks:** their pictures stay until the plan lands, because you only see the gate after the task has merged. - **Limits:** a task keeps at most 200 pictures of up to 5 MB each. The author and the reviewer can each choose up to 4 to show. - **Command line:** it shows no pictures and no summary.  **Changed since the last attempt** - **Why the check failed:** steps listed files that open steps of other plans also list. - **Shared files:** each step that lists files now says why sharing them is safe. Those reasons rest on the other plans' step text, not on their code. - **One new wait:** `SAL-PL-102c`, the transcript thumbnails, now waits for `SAL-PL-99` to land as well as `SAL-PL-96` and `SAL-PL-98`. The later steps follow it, while keeping and removing pictures can start now. - **Not waited on:** `SAL-PL-85`, `86`, `100` and `101`, because several of their steps wait on you.  I didn't need to ask you anything. I couldn't run the plan check on the fixed plan, so the `check` step is the first test of it. The middle of the last failure output was cut, so another kind of refusal could have been hidden there. | 114308 | f16380c3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-102c breaks the one-line rule for transcript calls   The step has `StepDetail.razor` draw the thumbnail grid under a `look` call "without opening the call". `docs/salon/styles/layout.md`, "A task's body", says: "In the transcript the agent's text is the main reading, and each call is one collapsed line." The step breaks that rule. It names only the "Width" rule as the line of `layout.md` that it changes. Name the transcript rule in the step, and say that the step changes that line so that a `look` call also shows its thumbnails while it is collapsed. The step already updates `page.md`, which has the same rule ("Each call is one line that opens on its own"). - to fix: SAL-PL-102b's sweep breaks an AGENTS.md rule left out   The sweep removes `docs/salon/tasks/<task id>/looks/` when `serve` starts and once a day, so the server deletes files under `tasks/`. The invariants in `AGENTS.md` say "Only the driver writes under `tasks/`", with `record.json` as the only exception. Neither the plan's `Territory:` line nor the step's `Files:` item lists `AGENTS.md`, and the step does not mention the rule. Add `AGENTS.md` to both and have the step write the exception into the invariant, or have the plan do the removal in a way that keeps the invariant.      The step already lists `architecture.md`. Its "Project state" section says that once a task has started salon does not delete its folder or its records, apart from `record.json`. The step should say that this line gains the exception for `looks/`. - to fix: SAL-PL-102j names no layout rule for the plan's column   The step draws pictures, unsettled findings, and the size and diff of the landing in the landing section of the plan's column. It says only that `layout.md` changes "where the order in the plan's column changes", and names no rule that was checked. `docs/salon/styles/layout.md`, "The right-hand column", has rules for this place: the column leads with what waits on the person, then figures and findings, then what is folded away, and "What waits on the person is never folded behind the figures". Name the rule in the step, and say where the three additions stand among the quotations, the owner's findings and the checks. Then say definitely whether the line in `layout.md` changes. - to fix: SAL-PL-102f takes the change's size from a cut diff   The step works out the files and the lines added and removed "from `ChangeAsync`". `FolderTaskFeed.ChangeAsync` (`src/Salon.Host/FolderTaskFeed.cs:208`) returns `TaskArchive.Change`, which cuts the diff at `ChangeLimit`, 200,000 characters, and appends "[N more characters removed]" (`src/Salon.Engine/TaskArchive.cs:17` and `:323`). For a larger change the summary would show too few files and lines, and the person would approve on a wrong size. Have the step count from the whole diff, or show the size as a minimum where the diff was cut. Name a test that catches a cut diff counted as whole. If the count is made in the engine or the host, add those files to the step's `Files:` item, which has neither now. - to fix: Two earlier decisions carry the wrong date   Everything under "Decided" stands beneath "The person and the request, 2026-12-28:". The last two entries are older: `docs/salon/plans/done/SAL-PL-30-gates-show-and-ask.md` dates both the "please read" quotation (line 4) and choice 51 of SAL-TK-360 (line 88) to the person on 2026-12-14. The entry for choice 51 also does not say who answered. Give both entries the person and 2026-12-14, apart from the entries of 2026-12-28. - to fix: The display title is a list of two features   The plan's title lists two features, so `Display title:` should give the change in a few words. "Approval summaries and kept looks" lists the same two features again. A title that names the one change would do, such as "What an approval shows". - follow-up: SAL-PL-102c may need `src/Salon.Cli/Program.cs`   The route is to answer from `MockWorld` under `serve --mock`. `MockApp` in `src/Salon.Cli/Program.cs` (line 947) registers each interface of `MockWorld` by hand, `IFeedback` among them. If the pictures get an interface of their own and not a method on `ITaskFeed`, the step changes that file, and its `Files:` item does not list `src/Salon.Cli`. Say in the step which of the two it is, and list the file if it is needed. | 345782 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan is in `docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md`, revised to answer all six review points and the follow-up. No code changed and nothing was run.  **What the plan builds** - **Keeping pictures (`SAL-PL-102a`–`d`):** `look` pictures are copied into a `looks/` folder in the task's folder, which git ignores, and removed once accepted. The transcript shows them as thumbnails that open in a large dialog. - **Task approval (`SAL-PL-102e`–`h`):** agents can choose pictures to show. A task waiting at approve opens with a summary, and a planning task also shows its formatted plan document. - **Plan gates (`SAL-PL-102j`–`k`):** a landing adds chosen pictures, what reviews left unsettled, and the size and diff of the change. - **Trial (`SAL-PL-102m`):** you decide one task and one gate on the installed build, on desktop and a paired phone.  **Choices I made that you might change** - **Project rules:** removing pictures deletes files under `tasks/`, where `AGENTS.md` lets only the driver write. `SAL-PL-102b` adds an exception for `looks/` to `AGENTS.md` and `architecture.md`. - **Declined or given-up tasks:** their pictures are removed 7 days later, so a retry still has them. - **Plan tasks:** their pictures stay until the plan lands, because you only see the gate after the task has merged. - **Limits:** a task keeps at most 200 pictures of up to 5 MB each. The author and the reviewer can each choose up to 4 to show. - **Command line:** it shows no pictures and no summary.  **Fixed since the review** - **Transcript:** a `look` call stays one collapsed line with thumbnails beneath it, and the step changes the layout rule to say so. - **Plan's gate:** the step now names the column rules it keeps and the order of what a landing shows, and adds that order to `layout.md`. - **Change size:** it is counted from the whole diff, not the one cut at 200,000 characters. - **Smaller points:** the two older decisions are now dated 2026-12-14, the display title is "What an approval shows", and `src/Salon.Cli` needs no change for serving pictures.  **Order against other plans:** keeping and removing pictures can start now. The thumbnails (`SAL-PL-102c`) and every later step wait for `SAL-PL-96`, `SAL-PL-98` and `SAL-PL-99` to land. The reasons for sharing files with other open plans rest on their step text, not their code.  **Not verified:** I couldn't run the plan check, so the `check` step is its first test. | 101914 | 09d444b5 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-102g names no layout rule of its own   SAL-PL-102g says where the document stands (in the summary, after a short line of counts) and that `layout.md` will say so, but it names no rule. The rule is given for the whole summary under "Where the summary stands" and in SAL-PL-102f: "Each thing is in one tab", in "A task's body". The exception written there covers only "short previews", while SAL-PL-102g draws a whole document. The builder of SAL-PL-102g should make the line in `layout.md` cover the whole document too. SAL-PL-102h reads that section, so the person sees the result. - follow-up: SAL-PL-60c also adds a field to ToolCallFinished   SAL-PL-60c is open and adds an optional `Gave` to `ToolCallFinished`, in the same record and the same part of `StepTools.cs` where SAL-PL-102a adds its list of pictures. The "Same file" note of SAL-PL-102a does not name this. The two fields do not conflict in meaning, so no wait is needed. Whichever step lands second has a small merge to settle. - follow-up: server.md is in no step's Files   `docs/salon/manual/server.md` (lines 719-724) describes the route and headers of feedback pictures. SAL-PL-102c adds a second picture route and SAL-PL-102b a daily sweep in `serve`, but neither lists the document. I found no sentence there that becomes untrue, and the plan's `Territory:` covers the file, so a builder may add a line. - follow-up: The title of SAL-PL-102j is vague   "A plan's gate shows what it lacks" does not say what is added. "Pictures, findings and diff at a gate" would, and is under 40 characters. - unverified: Choice 51 was read in SAL-PL-30 only   The wording and date of choice 51 of SAL-TK-360 agree with the text of SAL-PL-30. I did not read the log of SAL-TK-360 itself. | 402918 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 29, `list_files` 5, `read_board` 1, `search_files` 58, `plan_note` 1, 2 refused
- plan attempt 2: `list_files` 2, `read_file` 6, `search_files` 19, `plan_note` 1
- review attempt 1: `read_file` 23, `search_files` 35
- plan attempt 3: `list_files` 1, `read_board` 1, `read_file` 8, `search_files` 9, `plan_note` 1
- review attempt 2: `read_file` 24, `search_files` 31, `list_files` 1

## Session compressions

- plan attempt 1: 1
- review attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-102g names no layout rule of its own   SAL-PL-102g says where the document stands (in the summary, after a short line of counts) and that `layout.md` will say so, but it names no rule. The rule is given for the whole summary under "Where the summary stands" and in SAL-PL-102f: "Each thing is in one tab", in "A task's body". The exception written there covers only "short previews", while SAL-PL-102g draws a whole document. The builder of SAL-PL-102g should make the line in `layout.md` cover the whole document too. SAL-PL-102h reads that section, so the person sees the result. - follow-up: SAL-PL-60c also adds a field to ToolCallFinished   SAL-PL-60c is open and adds an optional `Gave` to `ToolCallFinished`, in the same record and the same part of `StepTools.cs` where SAL-PL-102a adds its list of pictures. The "Same file" note of SAL-PL-102a does not name this. The two fields do not conflict in meaning, so no wait is needed. Whichever step lands second has a small merge to settle. - follow-up: server.md is in no step's Files   `docs/salon/manual/server.md` (lines 719-724) describes the route and headers of feedback pictures. SAL-PL-102c adds a second picture route and SAL-PL-102b a daily sweep in `serve`, but neither lists the document. I found no sentence there that becomes untrue, and the plan's `Territory:` covers the file, so a builder may add a line. - follow-up: The title of SAL-PL-102j is vague   "A plan's gate shows what it lacks" does not say what is added. "Pictures, findings and diff at a gate" would, and is under 40 characters. - unverified: Choice 51 was read in SAL-PL-30 only   The wording and date of choice 51 of SAL-TK-360 agree with the text of SAL-PL-30. I did not read the log of SAL-TK-360 itself."

## Files reported changed

- `docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md`
