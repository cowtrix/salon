# Waiting tasks show on a plan, and ticks merge

A plan's page is to show that a task inside the plan waits on the person. Tasks
that tick neighbouring lines of a plan's document are to merge without
escalating. The person asked for both on 2026-12-10: "Yes to both".

SAL-TK-272 escalated because a conflict in the plan's document alone counts as one
of the task's two tries. "Why SAL-TK-272 escalated" has the account.

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**

## What is there already

The page:

- `WorldView.Of` in `src/Salon.Core/WorldView.cs` marks a plan's node running
  while the plan runs, and marks the plan as waiting on the person only while the
  plan is unapproved.
- A step's state is running while a task has the step and has not merged, as
  `StateOf` in `src/Salon.Core/PlanView.cs` reads it.
- An escalation marks the task's own node. The task's node is folded beneath the
  step that the task covers.
- `WaitsOnHuman` is counted by the sidebar (`Layout/Sidebar.razor`), the plane
  (`Plane/Plane.razor`) and the Desk's "Waiting on you" list
  (`World/WorldColumn.razor`), all in `src/Salon.UI`.
- `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, calls every task that is
  not merged, dropped or discarded "Under way", an escalated task included.

The ticks:

- SAL-PL-11c, "A task resolves its own conflict", is built. `TakeInConflict` in
  `src/Salon.Engine/Driver.cs` runs before an approved task ends. Salon merges the
  plan's branch into the task's, and an author, the check and the review run again.
  A task does so at most twice (`ConflictsResolved`), and a retry does not reset
  the count.
- Salon writes the plan's document itself in that merge, with the task's ticks put
  on the branch's document (`src/Salon.Core/TaskPlanChanges.cs`).
- A conflict in the plan's document alone still runs the author and counts as one
  of the two. The author is told that the document has conflict marks
  (`src/Salon.Core/Texts/step-conflict.md`), though salon wrote it without marks.
- A conflict found only as salon merges an ended task holds the merge
  (`MergeIntoPlan`), with no second try.
- `SimulatedTestRepo` merges by whole file (`MergeTrees` in
  `src/Salon.SourceControl.Simulated/Store.cs`), so any two changes to the plan's
  document conflict there, on neighbouring lines or not.
- The test `Ticks_of_adjacent_steps_are_written_by_salon_and_an_author_with_nothing_to_change_comes_to_a_merge`
  in `tests/Salon.Engine.Tests/PlanConflictTests.cs` covers one case: the plan's
  branch moves once, by the document alone, and the author then changes nothing.
  No test covers a second tick, or a tick after another conflict.

## Why SAL-TK-272 escalated

Read from the logs that the person gave under "Decided", and from `Driver.cs`.

- The first try went on a real conflict in
  `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`.
- The second try went on a tick: a conflict in the plan's document alone, with
  `sal/pl-25` at `61c38b53`. Salon merged `61c38b53` into the task's branch and
  wrote the document itself, giving `20a3edd7`. The author had nothing left to
  change, so its attempt committed nothing.
- The person's account says that the branch never took in `sal/pl-25` after the
  second conflict. The code reads that one point differently: the head of a
  `conflictBegun` line is salon's own merge, so `20a3edd7` already held
  `sal/pl-25` as far as `61c38b53`.
- SAL-PL-25b then merged into `sal/pl-25`, on the line beside SAL-PL-25c. The
  finish met that new conflict, and a third try is refused. The retry met the same
  refusal.
- The author's attempts did not add to the conflicts: the attempts after the tick
  conflict changed no file.
- The test of SAL-PL-11c stops after one move of the plan's branch, which is one
  try. SAL-TK-272 had already used one try, and the branch moved twice with ticks.

## Decided

From the request of 2026-12-10:

- "Yes to both".
- "A plan, and the step that a task covers, show that something inside waits on
  the person. That is an escalated task, or a task stopped for its budget or at
  its provider's limit, that the person has not ended."
- "The sidebar's count and the Desk's "Waiting on you" list count the task once.
  They do not also count its step and its plan. So the new mark is not
  `WaitsOnHuman`."
- "`salon plan show` does not call an escalated task under way."
- "A scene in `src/Salon.Mock/Scenes.cs` shows a running plan with an escalated
  task, and `docs/salon/manual/page.md` says what the page shows."
- "A plan whose steps run side by side should not escalate because their ticks
  sit on neighbouring lines."
- "The investigation is the plan's first step, and its result decides the fix's
  steps."
- "Tests of salon's logic run on `SimulatedTestRepo`, in the first tier."
- "Steps that change the same files come after one another."

- **Question 61 of SAL-TK-275: The logs of SAL-TK-272.** (cowtrix, 2026-12-10):
  "From docs/salon/tasks/20261210-1840-reviewed-3/events.jsonl, read on the machine
  on 2026-12-10. It has no mergeHeld or scopeViolation lines."
  - "1. seq 186, conflictBegun with sal/pl-25, base 116d81a3, head d3ba2977. Files
    and marked: tests/Salon.UI.Tests/Salon.UI.Tests.csproj, a real conflict over one
    comment. implement attempt 4 resolved it and committed 733f7afd. Check and
    review passed. This used the first try."
  - "2. seq 240, conflictBegun with sal/pl-25, base 61c38b53, head 20a3edd7. Files:
    the SAL-PL-25 document. Marked: []. implement attempt 5 found no marks and
    committed nothing: its stepFinished has no commit. Check and review ran on
    20a3edd7. Then seq 286, escalated, ofFinish true: "Its work conflicts with
    sal/pl-25 in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md. It has set
    out to resolve its own conflict twice already, and does not a third time.""
  - "3. seq 287, retried by the person to implement, with a note to take the
    document as sal/pl-25 has it and tick step c only. implement attempt 6 changed
    no files and committed nothing, still on 20a3edd7. No conflictBegun came before
    it. Check and review passed. seq 325, escalated again, same reason."
  - "So after the document-only conflict the branch never took in sal/pl-25. The
    author had nothing to resolve, nothing was committed, and the merge at finish
    met the same conflict. The two tries counted the unrelated csproj conflict, and
    the retry did not reset them."
  - "taskMerged in docs/salon/plan-runs/SAL-PL-25/events.jsonl: seq 5, SAL-TK-270
    (a), 116d81a3, 07:59:52Z; seq 10, SAL-TK-273 (d), 8b1526f5, 08:11:33Z; seq 15,
    SAL-TK-274 (j), 61c38b53, 08:24:14Z; seq 19, SAL-TK-271 (b), 8ad4b020,
    08:32:37Z."
  - "The second conflict began at 08:26 on base 61c38b53. Step b merged at 08:32,
    before the first escalation at 08:33."

## The author's choices

- The mark is a new flag on the world's node, beside `WaitsOnHuman`. The request
  rules out `WaitsOnHuman`, because three places count that flag.
- A split step and the part that a stopped task covers both show the mark. A
  split step's tasks already include the tasks of the step's parts.
- A stopped task that covers no step, such as a mend, marks the plan alone.
- The plane shows its existing waiting sign for the mark. A second sign would
  have to be told apart from the first at a very small size.
- `salon plan show` names a stopped task with the page's own words: "Escalated",
  "Over budget" or "Provider limit", in place of "Under way". The page's words
  are in `src/Salon.UI/Format.cs`.
- The limit of two tries stays for conflicts in other files, and a retry still
  does not reset the count. A tick is the only conflict that needs no author.
- No gate holds the fix open after SAL-PL-26a. The logs and the code give the
  cause, and the request leaves a step open only "Where the cause cannot be known
  before that step". SAL-PL-26a stays first, and shows the cause in a test.
- SAL-PL-26f comes after SAL-PL-25e. SAL-PL-25e rewrites the wording of the step
  texts, and `PlanConflictTests.cs` asserts some of that wording.
- No custom git merge driver and no blank lines between the lines of steps. Salon
  already writes the document correctly, so only the steps that follow the
  writing need to change.

## Open

- **Choice 62 of SAL-TK-275: The words of the new mark.** Written on option a.
  The rows of the plan and of the step keep "running" and add "waiting inside".
  The other options are "waiting on you" beside "running", and "waiting inside" in
  place of "running". Holds up: the words in SAL-PL-26c.
- **Choice 63 of SAL-TK-275: A conflict in the document alone.** Written on
  option a. Salon merges the work itself and runs no step. The other options are
  to run the check and the review again with no author, and to keep the steps as
  they are with a higher limit of tries. Holds up: SAL-PL-26f.

## Steps

<<<<<<< 0dc94922d74f067f8950920e21bf1420f05b9ddb
- [ ] [[a]] {small} **Reproduce the tick conflicts.** A new file, `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`, runs two cases on `SimulatedTestRepo`. In the first case a task resolves a conflict in a file of `src`, then a tick of another step lands, then a second tick of another step lands while the task runs again, and the task escalates because it has set out to resolve its own conflict twice. In the second case a tick of another step lands after the task's last step and before salon merges the task, and the merge is held. Each test asserts what salon does today and is named as a sentence that says so. The step's report says whether both cases behave as "Why SAL-TK-272 escalated" says, and where they differ, why. No code under `src` changes.
- [x] [[b]] {by SAL-TK-277} **Mark what holds a waiting task.** `src/Salon.Core/WorldView.cs` gives a node a new flag that says something inside waits on the person. The flag is set on a plan, and on each step and part that a task covers, where that task is escalated, over budget or at its provider's limit and the person has not ended it. `WaitsOnHuman` keeps its meaning. Tests in `tests/Salon.Core.Tests` cover each of the three stops, a task the person ended, a split step, and a task that covers no step.
=======
- [x] [[a]] {by SAL-TK-276; small} **Reproduce the tick conflicts.** A new file, `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`, runs two cases on `SimulatedTestRepo`. In the first case a task resolves a conflict in a file of `src`, then a tick of another step lands, then a second tick of another step lands while the task runs again, and the task escalates because it has set out to resolve its own conflict twice. In the second case a tick of another step lands after the task's last step and before salon merges the task, and the merge is held. Each test asserts what salon does today and is named as a sentence that says so. The step's report says whether both cases behave as "Why SAL-TK-272 escalated" says, and where they differ, why. No code under `src` changes.
- [ ] [[b]] **Mark what holds a waiting task.** `src/Salon.Core/WorldView.cs` gives a node a new flag that says something inside waits on the person. The flag is set on a plan, and on each step and part that a task covers, where that task is escalated, over budget or at its provider's limit and the person has not ended it. `WaitsOnHuman` keeps its meaning. Tests in `tests/Salon.Core.Tests` cover each of the three stops, a task the person ended, a split step, and a task that covers no step.
>>>>>>> d1a31a72a34dcb1bed08ca73feaaac0c8e89f3a7
- [ ] [[c]] {after b} **Show the mark on the page.** The rows of a plan and of a step show "waiting inside" beside "running" where the new flag is set. The changes are in `World/Outline.razor`, `World/WorldColumn.razor`, `WorldSession.cs` and `Plane/PlaneShape.cs` under `src/Salon.UI`. The plane shows its waiting sign, and the spoken name of a row says the same words. The sidebar's count and the Desk's "Waiting on you" list count the task once. `src/Salon.Mock/Scenes.cs` gains a scene of a running plan with an escalated task. `docs/salon/manual/page.md` names the scene and says what the page shows. Tests in `tests/Salon.UI.Tests` cover the words on the rows and the two counts.
- [x] [[d]] {by SAL-TK-278; small} **Plan show names a stopped task.** `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, prints an escalated task as "Escalated" with the task's address and steps, and not as "Under way". A task over budget prints as "Over budget", and a task at its provider's limit as "Provider limit". A task the person ended prints as before. Tests in `tests/Salon.Engine.Tests/PlanShowTests.cs` cover each case.
- [ ] [[e]] {after b, c, d; gate} **Land the waiting mark.** The plan's branch builds and passes its tests. The person looks at the new scene.
- [ ] [[f]] {after a, SAL-PL-25e} **Salon merges a tick conflict.** Where a task conflicts with its plan's branch only in the plan's document, and salon can write the document with the ticks of both sides, `src/Salon.Engine/Driver.cs` makes the merge itself. No author, check or review runs again, and the conflict does not count towards the limit of two. The merge is made where the task has used both tries, and where the task's workflow has no loop to an author. The rule holds both before the task ends and as salon merges the ended task, under the lock of the plan's log. Where salon cannot write the document, the task escalates, or its merge is held, as before. A conflict in any other file is handled as before. The tests in `PlanConflictTests.cs` and `PlanTickConflictTests.cs` under `tests/Salon.Engine.Tests` assert the new behaviour for both cases of SAL-PL-26a, and for a task that split its step. The section "Conflicts and mends" of `docs/salon/concepts/SAL-CN-9-plan-branch.md` says how a task's own conflict is resolved, and what salon does for the document alone.
- [ ] [[g]] {after e, f; gate} **Land the tick merge.** The plan's branch builds and passes its tests, and no test still expects a step to run for a conflict in the plan's document alone. The person reads what SAL-PL-26a found.
