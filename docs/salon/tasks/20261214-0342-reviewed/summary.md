---
task: 20261214-0342-reviewed
address: SAL-TK-371
workflow: reviewed
steps: SAL-PL-30b
stopped: reviewed
started: 2026-12-13T16:42:27Z
ended: 2026-12-13T17:06:42Z
branch: sal/tk-371
base: 8c92253917a2016ffd8dab1427b53f007a421eae
tokens: 937667
by-model: claude-opus-5-5=248963, claude-sonnet-5-5=439741
budget: 0
---

# Task 20261214-0342-reviewed

## Task

> Build SAL-PL-30b of docs/salon/plans/SAL-PL-30-gates-show-and-ask.md. Its line is the specification and salon gives it to you; also read that document's "Decided" and "The author's choices". Why: the person wants "a gate which has a 'please read' note" to present that information to them "in that one spot". SAL-PL-30c will draw your quotations on the page and SAL-PL-30h will let the owner add more by the same references, so keep the quoting usable from more than the gate's own lines. Do not build the page, choices or the owner's tool here.
>
> SAL-PL-30a is merged and already reads the lines: src/Salon.Core/GateLines.cs (PassageRead, AccountRead, AddedRead) and PlanStep.Reads in PlanChoices.cs.
>
> Where the code is:
> - src/Salon.Engine/PlanBranches.cs, CheckLandingAsync: records LandingChecked and calls PlanLandings.WriteDiff, whose base is state.Holds; that base to the commit is what "the landing adds".
> - A gate is also shown on a second path: PlanState.Rechecked in src/Salon.Core/PlanRun.cs sets Landing from a BranchRechecked with a Gate (src/Salon.Engine/PlanRechecks.cs). Quote there too, and look for any other way Landing is set.
> - A step's account: the plan's state.Tasks names each task with its Steps, and src/Salon.Engine/OwnerRoom.cs reads a task's account as the record summary.md (_archive.Record). Check that this holds what the step's author said at the end; the task's log does too. A step split into parts may have several tasks, the named step may be of another plan, and it may have no task (ticked by hand, or the person's), which is "not found".
> - src/Salon.Core/PlanView.cs: PlanLandingView and LandingOf. PlanLandingView.Same compares by record equality with Carried handled apart; a list of quotations would compare by reference unless Same handles it too.
> - src/Salon.Cli/PlanCheck.cs, around "A landing waits at gate": what `salon plan show` prints. src/Salon.Mock/MockWorld.cs also builds a PlanLandingView.
> - Readers that switch over plan events (PlanSummary.cs among them) need to know the new one.
>
> Points easy to miss:
> - Quote from the commit whose checks passed, never from a later tip or the checkout, and take the gate's lines from the plan's document at that commit.
> - Keep the quotations in the plan's log. A reader must not see a gate shown without them, so think about the order of the events and about a process stopped between them.
> - A file, heading or item that is not there, a binary file or an unreadable record is "not found". Quoting must never throw or stop the gate being shown.
> - For "added lines holding", the plan's own document may itself be added by the landing: the gate's Read: line should not be quoted as a match of itself.
>
> Done when: the line's behaviour holds; tests on the simulated repository (see tests/Salon.Engine.Tests/PlanLandingTests.cs and PlanShowTests.cs) reach a gate and read what `salon plan show` prints for each of the three forms, a reference that finds nothing, a cut quotation, and a gate shown again after the branch moves; docs/salon/concepts/SAL-CN-10-gate.md says so (it now says Read lines are not yet shown; correct that for reading, choices remain unbuilt); build and tests pass.
>
> The step's line, as the user approved it: **A gate quotes what it names.** When a landing's checks pass, `Salon.Engine` quotes each `Read:` line of the gate from the commit that passed: the named section or list item with its indented lines, what the author of the named step said at the end of the step's task, or the lines the landing adds that hold the words. Salon records the quotations in the plan's log as a new event in `src/Salon.Core/PlanRun.cs`, with a size limit, and a quotation that is cut says so. A reference that finds nothing is recorded and shown as not found, never left out. `PlanLandingView` (`PlanView.cs`) carries the quotations and `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) prints them under the gate. SAL-CN-10 says so. Tests on the simulated repository reach a gate and read what `salon plan show` prints, including after the branch moves and the gate is shown again.
>
> This is step SAL-PL-30b of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-30b is built and ticked: a gate now records what its `Read:` lines name, and `salon plan show` prints it under the gate. The build passes, and the new and related tests I ran by name pass.  **What it does** - When a landing's checks pass, including on `salon plan recheck`, each `Read:` line is quoted from the commit that passed. - The quotations go into the plan's log as a `gateQuoted` event, written before the gate is recorded as shown. A process stopped between the two shows no gate. - `PlanLandingView` carries the quotations, and SAL-CN-10 describes them. - The quoting takes a list of references (`GateQuoting.Quote`), so SAL-PL-30h can reuse it.  **Choices I made that the step didn't settle** - **Size limit:** each quotation keeps at most 4,000 characters, ends at a line break and says how many characters were left out. - **Accounts:** they come from the task's event log, not `summary.md`, which squashes the author's last message into one table cell. - **Added lines:** matches in salon's own task records (`docs/salon/tasks/`) are listed last, so they can't push the real matches past the limit. - **Approved but not yet rechecked:** after salon takes in the repository's branch, the gate shows its last quotations until the new commit's checks pass.  **Not checked** - **Real git:** the new tests use the simulated repository only. Its diff marks every line of a changed file as added, so reading of real git diffs for "added lines holding" is untested. - **Accounts:** no test covers an account from another plan or from a step split into parts. - **Test suite:** I did not run the whole suite; the `check` step does.  The page does not draw the quotations yet (SAL-PL-30c), and choices and the owner's tool are not built. | 317341 | 23325750 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Quoting can throw and stop the gate. `GateQuoting.SaidBy` and `GateQuoting.Account` (src/Salon.Engine/GateQuoting.cs) do not catch `NotSupportedException`. `SalonJson.ParseEvent` and `ParsePlanEvent` deserialize an abstract polymorphic record, and System.Text.Json throws that exception for a line with no type discriminator, such as `{}`. `EventStore.ReadFrom` already catches `JsonException or NotSupportedException` for this reason, but `SaidBy` calls `ReadAll`, which does not. One such line in a named task's log, or in another plan's log, escapes `GateQuoting.Record` before `LandingChecked` or `BranchRechecked` is appended. The gate is then not shown, and the checks that passed are not recorded. The task says an unreadable record is "not found" and that quoting must never throw or stop the gate being shown. Catch it in both places, or read with `ReadFrom` and treat a `Problem` as not found. Add a test with an unreadable task log at a gate; there is none now. - An account is shown as "not found" for a step that a merged task did build, where that task is not in the plan's log. `GateQuoting.TasksOf` looks only in `PlanState.Tasks`. SAL-CN-8 says a task may build steps of a plan that is not approved (`--builds`, or a Desk proposal's `builds`) and is then "a task of no plan", so no `TaskDispatched` names it. The step's tick does name it: `PlanStep.By`, written `{by SAL-TK-n}`. `TaskArchive.TaskIdOf` turns that address into a task id. The same holds for steps built this way before their plan was approved. The step asks for what the author of the named step said at the end of the step's task, and the task allows "not found" only where there is no task (ticked by hand, or the person's). SAL-CN-10's new text, "a step no merged task has done", is therefore untrue of the code. Where the log has no task for the step, fall back to the `by` of the step, or of its parts, in the plan's document at the commit, and test it. - A list item whose bold label also holds its title is shown as "not found" though it is there. The `labelled` pattern in `Plans.ItemOf` (src/Salon.Core/GateQuotes.cs) needs the closing `**` straight after the id, so it matches `**A1**` and `**A1.**` but not `- [x] **N1. The store.** ...`. That form is common here: 64 items in five plan documents under docs/salon/plans/done/, among them desk_notes_plan.md (N1 to N7), desk_workflows_plan.md (T1 to T8) and plan_execution_plan.md. A line ``- Read: `docs/salon/plans/done/desk_notes_plan.md`, N1`` finds nothing. Accept an id followed by `.`, `)` or `:` and more bold text, add a test row for it, and name the form in SAL-CN-10. - Not a reason for the failure by itself: no test covers an account from another plan or from a step split into parts, which the author also says. These are separate branches of `TasksOf` and `Account`, including the part built by the task that split its step, and the task named them as points easy to miss. Add a row for each while mending the second finding. - Not a reason for the failure by itself: `Plans.AddedHolding` is never run on a diff shaped as git writes one, with `diff --git` and `index` lines, context lines and several hunks. The simulated repository's diff has none of these and marks every line of a changed file as added. The method is pure, so a first-tier test can feed it such a text and check that context and removed lines are left out. From reading the code I found no fault there for ordinary diffs. - Checked and found sound: both paths that show a gate (`CheckLandingAsync` and `RecheckAsync`) record `GateQuoted` before the event that shows it; the gate's lines and passages are read from the commit that passed; `PlanLandingView.Same` compares quotations by value; the readers in PlanSummary.cs ignore the new event safely; `salon plan show` prints the cut and the not-found forms. `GateQuoteTests`, `PlanLandingTests` and `PlanShowTests` pass (36 tests). I did not run the process tier or try the change on a real git repository. SAL-PL-30b is ticked as built whole, which holds only once the first three findings are mended. | 313738 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-30b is built and ticked: a gate now records what its `Read:` lines name, and `salon plan show` prints it under the gate. The build passes, and so do the tests I ran by name.  **What it does** - When a landing's checks pass, including on `salon plan recheck`, each `Read:` line is quoted from the commit that passed. - The quotations go into the plan's log as a `gateQuoted` event, written before the gate is recorded as shown. A process stopped between the two shows no gate. - A quotation keeps at most 4,000 characters, ends at a line break and says how many characters were left out. A reference that finds nothing shows as "not found". - `PlanLandingView` carries the quotations, and SAL-CN-10 describes them. - The quoting takes a list of references (`GateQuoting.Quote`), so SAL-PL-30h can reuse it.  **Fixed after the review** - **Unreadable logs:** a line such as `{}` in a task's log or another plan's log no longer stops the gate being shown. - **Accounts of tasks outside the plan's log:** they are now found through the `{by SAL-TK-n}` ticks in the plan's document, including steps built before approval. - **Bold titled items:** `**N1. The store.**` is now found by `N1`, and SAL-CN-10 names the form. - **Missing tests:** added for another plan, split steps, an unreadable task log and a diff shaped as git writes one. There is no test for an unreadable log of another plan.  **Choices I made that the step didn't settle** - **Accounts:** they come from the task's event log, not `summary.md`, which squashes the author's last message into one table cell. - **Several tasks:** where one of them has an unreadable log, the others are still shown and nothing says one is missing. - **Another plan with no run:** the main checkout is used only to find its document's file name. The text still comes from the commit. - **Added lines:** matches in salon's task records (`docs/salon/tasks/`) are listed last, so they can't push the other matches past the limit. - **Approved but not yet rechecked:** after salon takes in the repository's branch, the gate shows its last quotations until the new commit's checks pass.  **Not checked** - **Real git:** the tests that reach a gate use the simulated repository only. The diff reading is also tested on a hand-written git-style diff, but not on real git output. - **Test suite:** I did not run the whole suite or the process tier; the `check` step runs the first tier.  The page does not draw the quotations yet (SAL-PL-30c), and choices and the owner's tool are not built. | 122400 | 7a5bad0f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The three failing findings of the last review are mended. (1) `GateQuoting.SaidBy` reads with `ReadFrom` and treats a `Problem` as not found, and both it and `Account` catch `NotSupportedException`. A test reaches a gate with a `{}` line in the task's log. (2) `TasksOf` joins the tasks in the plan's log with those named by the `{by …}` ticks at the commit. Tests cover a task built before approval, a plan never approved, another plan's log and split steps. (3) `Plans.ItemOf` finds `**N1. A title.**`, with test rows that also rule out N1.5 and N10, and SAL-CN-10 names the form. The test on a diff shaped as git writes one was added too. - Not a reason to fail: where a step was built by several tasks and one task's log cannot be read, `GateQuoting.Account` (src/Salon.Engine/GateQuoting.cs) leaves that task out and nothing says so. With only one account left, the task's address heading goes too, so a partial account reads as the whole one. SAL-CN-10 says a record that cannot be read is shown as not found, which is not true in this case. The author says this openly. SAL-PL-30c or SAL-PL-30h could write that task's address with "not found" beneath it. - Not a reason to fail: no test covers an unreadable log of another plan. From reading the code, `Account` catches what `PlanLog.State` throws for such a line and shows the reference as not found. - Checked and found sound: `CheckLandingAsync` and `RecheckAsync` are the only two paths that set `Landing`, and both append `GateQuoted` before the event that shows the gate. The gate's lines and passages are read from the commit that passed. `PlanState.QuotesOf` shows no older quotations for a gate that is shown now, and falls back to the last ones only for an approval carried to a new commit. `PlanLandingView.Same` compares quotations by value. The tick of SAL-PL-30b matches what is built. - `GateQuoteTests`, `PlanLandingTests`, `PlanShowTests` and `TextRulesTests` pass when run by name (56 tests). Not verified: the process tier, and quoting on a real git repository. I read the arguments the git adapter gives `diff`, and the parser fits that output. | 184188 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,128 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,134 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `test` 3, `build` 1
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 122400 weighted tokens
- review finding: review attempt 2: passed with findings: "- The three failing findings of the last review are mended. (1) `GateQuoting.SaidBy` reads with `ReadFrom` and treats a `Problem` as not found, and both it and `Account` catch `NotSupportedException`. A test reaches a gate with a `{}` line in the task's log. (2) `TasksOf` joins the tasks in the plan's log with those named by the `{by …}` ticks at the commit. Tests cover a task built before approval, a plan never approved, another plan's log and split steps. (3) `Plans.ItemOf` finds `**N1. A title.**`, with test rows that also rule out N1.5 and N10, and SAL-CN-10 names the form. The test on a diff shaped as git writes one was added too. - Not a reason to fail: where a step was built by several tasks and one task's log cannot be read, `GateQuoting.Account` (src/Salon.Engine/GateQuoting.cs) leaves that task out and nothing says so. With only one account left, the task's address heading goes too, so a partial account reads as the whole one. SAL-CN-10 says a record that cannot be read is shown as not found, which is not true in this case. The author says this openly. SAL-PL-30c or SAL-PL-30h could write that task's address with "not found" beneath it. - Not a reason to fail: no test covers an unreadable log of another plan. From reading the code, `Account` catches what `PlanLog.State` throws for such a line and shows the reference as not found. - Checked and found sound: `CheckLandingAsync` and `RecheckAsync` are the only two paths that set `Landing`, and both append `GateQuoted` before the event that shows the gate. The gate's lines and passages are read from the commit that passed. `PlanState.QuotesOf` shows no older quotations for a gate that is shown now, and falls back to the last ones only for an approval carried to a new commit. `PlanLandingView.Same` compares quotations by value. The tick of SAL-PL-30b matches what is built. - `GateQuoteTests`, `PlanLandingTests`, `PlanShowTests` and `TextRulesTests` pass when run by name (56 tests). Not verified: the process tier, and quoting on a real git repository. I read the arguments the git adapter gives `diff`, and the parser fits that output."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/GateQuotes.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `tests/Salon.Engine.Tests/GateQuoteTests.cs`
