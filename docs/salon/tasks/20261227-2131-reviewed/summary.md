---
task: 20261227-2131-reviewed
address: SAL-TK-1044
workflow: reviewed
steps: SAL-PL-91z
stopped: reviewed
started: 2026-12-27T10:31:09Z
ended: 2026-12-27T11:47:04Z
branch: sal/tk-1044
base: 29a603e5f844cbe37db885bf249e09364d15ea88
tokens: 442324
by-model: claude-opus-5-6=121351, claude-sonnet-5-6=199622
budget: 0
---

# Task 20261227-2131-reviewed

## Task

> Feedback taken up by a planning task reads as done when that task merges, though the plan it wrote has only begun. Make it read as done only once the plan is.
>
> **Start from**
> - `src/Salon.Engine/FeedbackStanding.cs`: `TaskDone` asks only whether the task's merge is in the branch. `PlanDone` is the rule for a plan; use it as it is. `Of` turns a taken-up piece into a done one, for the page and for the tools alike. The class was built to write nothing.
> - `src/Salon.Core/TaskState.cs`, `WritesPlan` and `RewrittenPlans`: `TaskDone` already folds the log that gives them. For a rewrite, `WritesPlan` is the first of `RewrittenPlans`, so name each plan once.
> - `src/Salon.Engine/RoomReading.cs`, `MarkFeedback`: it refuses to move a piece that `FeedbackStanding` reads as done. Once such a piece reads as taken up, an agent may move it from the task to the plan. That is wanted, and should follow without a change there.
> - Where the state is put into words: `FeedbackTelling.State` in `src/Salon.Core/Feedback.cs` for the tools, and `State` and `Of` in `src/Salon.UI/FeedbackMarkdown.cs` for the page and its Copy.
>
> **Settled**
> - The piece is done when the task's merge has landed, as judged now, and every plan it names is done by `PlanDone`. Both are needed, so a planning task whose merge was taken back is not done.
> - The plan's address is given to the task at its start, before any document exists. Where the merged work held no document of that plan, the task wrote no plan and is judged as now. Tell this from what was merged, not from the files that happen to be checked out. Where it cannot be told, the piece reads as taken up.
> - A task that does a step of a plan has no `WritesPlan`, and is judged as now.
> - Naming the plan beside the task is wanted only where it stays simple. `Work` stays the task alone: the page fills its "taken up by" box from it (`FeedbackPage.razor`, `Act.TakeUp`), and `FeedbackStanding` looks the work up by it. If you add a property to `FeedbackState` for the plans, it is worked out at each reading and must never reach `piece.json`: `FeedbackRules.Clean` copies the state with `with`, so it would keep a new property. In the tools' text, give the plan as `Said` gives the work. If naming it grows past this, leave it out and say so in the summary.
>
> **Tests to copy**
> - `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`: extend it. It has `Approve`, `Take`, `Run` and `Reads`. `A_plan_reads_as_done_once_no_step_of_it_is_open_on_its_branch_and_never_once_declined` shows a plan running, finished and declined. `The_desk_is_told_such_a_piece_is_done_filters_it_so_and_may_not_move_it` shows the tools; add that a piece taken up by the planning task of a running plan may be moved to that plan.
> - `tests/Salon.Engine.Tests/PlanAddressStartTests.cs`, `Planning`: the short way to run a task of the `plan` workflow. Its script writes no plan document, so your merged planning task must be made to write one.
> - `tests/Salon.Engine.Tests/PlanRewritingTests.cs`, `A_task_that_rewrites_two_plans_takes_no_address_and_names_the_first_as_its_plan`: for a task of two plans, one done and one not.
> - Keep the test that nothing is opened where no piece is taken up, and assert that the stored state is unchanged.
> - `tests/Salon.UI.Tests/FeedbackPageTests.cs`, only if the page names the plan.
>
> **Documents**
> - `docs/salon/concepts/SAL-CN-19-feedback.md`, "Rules": the item that starts "A piece taken up **reads as done**" holds the rule. Check the items beside it against the new behaviour.
> - `docs/salon/manual/server.md`, "Feedback's store": its last paragraph. Under "What a Specialist hears", the item "New feedback" has one line that runs far past the width of the rest: wrap it, and change no word. "Feedback's store" has another such line, in the paragraph on a delete; wrap it too as you are in that section.
> - `docs/salon/manual/commands.md`, "The repository that reads feedback": it says that the Desk of the named repository reads feedback. Say that a Specialist of that repository whose accepted grant reads `feedback` does too. The concept's "The reading repository" has the wording.
>
> The step's line, as the user approved it: **Feedback done when its plan is done.** A piece taken up by a task that wrote or rewrote a plan reads as done only once that plan is done by the rule of `FeedbackStanding.PlanDone`, not when the planning task merges. The task's log names the plans (`TaskState.WritesPlan` and `RewrittenPlans`); where it names several, all must be done, and a declined plan is never done. Until then the piece reads as taken up, and the page and the tools name the plan beside the task where that stays simple. A task that wrote no plan is judged as now. Nothing new is stored. Tests: a merged planning task whose plan is running, finished and declined, and a merged task that wrote no plan. The rules of `SAL-CN-19-feedback.md` and "Feedback's store" in `server.md` say it. Two mends of documents go with it: the overlong line on a paused Specialist under "What a Specialist hears" in `server.md` is wrapped again, and "The repository that reads feedback" in `commands.md` says that a Specialist whose grant reads feedback reads it too, not only the Desk.
>
> This is step SAL-PL-91z of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Feedback taken up by a task that wrote or rewrote a plan now reads as done only once that plan is done. The change is finished, and I ticked `SAL-PL-91z`. The build passes, and the tests I ran by name pass, including the new ones.  **How it behaves** - **When it is done:** the task's merge must have landed, and every plan the task wrote or rewrote must be done. A declined plan never is. - **Whether a plan was written:** this is read from the files in the merged commit, not the checkout. A task that wrote no plan is judged by its merge, as before. If that commit can no longer be read, the piece reads as taken up. - **Naming the plan:** the page shows "Taken up by SAL-TK-7, plan SAL-PL-3". Copy and the reading tools name it too. Plans are named only after the task has landed, because before then there may be no plan document. - **Storage:** the new `FeedbackState.Plans` is marked `[JsonIgnore]`, so it never reaches `piece.json`. - **Moving a piece:** an agent can now move a waiting piece from the task to the plan. `RoomReading.cs` needed no change.  I also updated the rules in `SAL-CN-19-feedback.md`, "Feedback's store" in `server.md` and the reading-repository paragraph in `commands.md`, and wrapped the two overlong lines. All the files I changed are on the step's list.  **Not checked:** I didn't look at the page in a browser, because the mock scene has no piece waiting on a plan. The new line is covered by the page's component tests. | 166190 | a8d81768 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: "New feedback" in server.md still has an overlong line   The task asks for the overlong line of the item "New feedback", under "What a Specialist hears" in docs/salon/manual/server.md, to be wrapped with no word changed. The edit broke that line after "The mark" but joined its rest to the next line, so the fault moved down one line. Line 971 now reads "of what was heard is the highest piece number, kept with the reasons. Where it is missing, as after an older build or a fresh baseline where none", about 147 characters where the lines around it stay within 100. Step SAL-PL-91z is ticked and the summary says that both lines are wrapped, so this part is not built. Wrap the rest of the item, for example:        it resumes what was given during the pause, and one with no grant in effect loses none. The mark     of what was heard is the highest piece number, kept with the reasons. Where it is missing, as     after an older build or a fresh baseline where none was kept, the first look hears nothing. A     piece that cannot be read is not named.      The other line, in "Feedback's store", is wrapped rightly. I found nothing to mend in the code, the tests or the other documents. | 139944 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Feedback taken up by a task that wrote or rewrote a plan now reads as done only once that plan is done. All that was asked is built, and `SAL-PL-91z` is ticked.  **How it behaves** - **When it is done:** the task's merge must have landed, and every plan the task wrote or rewrote must be done. A declined plan never is. - **Whether a plan was written:** this is read from the files in the merged commit, not the checkout. A task that wrote no plan is judged by its merge, as before. If that commit can no longer be read, the piece reads as taken up. - **Naming the plan:** the page shows "Taken up by SAL-TK-7, plan SAL-PL-3". Copy and the reading tools name it too. Plans are named only after the task has landed, because before then there may be no plan document. - **Storage:** the new `FeedbackState.Plans` is marked `[JsonIgnore]`, so it never reaches `piece.json`. - **Moving a piece:** an agent can now move a waiting piece from the task to the plan. `RoomReading.cs` needed no change.  **Documents** - I updated the rules in `SAL-CN-19-feedback.md`, "Feedback's store" in `server.md` and the reading-repository paragraph in `commands.md`. - Both overlong lines in `server.md` are now wrapped. The review found that the "New feedback" one had only moved down a line, so this attempt wrapped the rest of that item, with no word changed. A search finds no line of 105 characters or more left in the file.  All the files I changed are on the step's list.  **Checks:** in the first attempt the build passed, as did the tests I ran by name, including the new ones. This attempt changed only the manual, so I did not run them again.  **Not checked:** I didn't look at the page in a browser, because the mock scenes have no piece waiting on a plan. The new line is covered by the page's component tests. | 33432 | 6dcf0259 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: "Taken up by …, plan …" not seen in a browser   No scene of src/Salon.Mock has a piece waiting on a plan, so neither the author nor I saw the longer state line drawn on /feedback. Its words, on the list and in Copy, are held by FeedbackPageTests. To check it once installed: take a piece up by a merged planning task whose plan still has open steps, and open /feedback at a wide and a narrow window. The row should read "Taken up by SAL-TK-n, plan SAL-PL-n" without running over what is beside it. | 102758 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,919 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,919 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 21, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 7, `build` 1, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 3
- review attempt 2: `read_file` 6, `search_files` 5, `test` 2

## Loops

- review back to implement, iteration 1

## Friction

- waited: 55 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: "Taken up by …, plan …" not seen in a browser   No scene of src/Salon.Mock has a piece waiting on a plan, so neither the author nor I saw the longer state line drawn on /feedback. Its words, on the list and in Copy, are held by FeedbackPageTests. To check it once installed: take a piece up by a merged planning task whose plan still has open steps, and open /feedback at a wide and a narrow window. The row should read "Taken up by SAL-TK-n, plan SAL-PL-n" without running over what is beside it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStanding.cs`
- `src/Salon.UI/FeedbackMarkdown.cs`
- `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
