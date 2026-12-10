# Waiting tasks show on a plan, and ticks merge

A plan's page is to show that a task inside the plan waits on the person. Tasks
that tick neighbouring lines of a plan's document are to merge without
escalating. The person asked for both on 2026-12-10: "Yes to both".

The cause of SAL-TK-272's escalation is **not known** to this plan. The logs that
would show it are ignored by git, and no agent working in a worktree can read
them. SAL-PL-26a finds what the code does, and the person judges the fix at the
gate SAL-PL-26e.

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

- SAL-PL-11c, "A task resolves its own conflict", is built. A task resolves a
  conflict with its plan's branch at most twice (`TakeInConflict` and
  `ConflictsResolved` in `src/Salon.Engine/Driver.cs`).
- Salon writes the plan's document itself, with the task's ticks put on the
  branch's document (`src/Salon.Core/TaskPlanChanges.cs`).
- A conflict in the plan's document alone still runs the task's author, then the
  check and the review, and counts as one of the two. The author is told that the
  document has conflict marks (`src/Salon.Core/Texts/step-conflict.md`), though
  salon wrote the document without marks.
- A conflict found only as salon merges an ended task holds the merge
  (`MergeIntoPlan`), with no second try.
- The test `Ticks_of_adjacent_steps_are_written_by_salon_and_an_author_with_nothing_to_change_comes_to_a_merge`
  in `tests/Salon.Engine.Tests/PlanConflictTests.cs` covers one case: the plan's
  branch moves once, by the document alone, and the author then changes nothing.
  No test covers several neighbouring merges in a row, an author that writes
  something, or a tick that arrives at the moment of the merge.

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
- SAL-PL-26f is written for the one weakness that the code shows for certain. The
  gate SAL-PL-26e keeps the fix open: the person may change SAL-PL-26f or add
  steps there.
- SAL-PL-26f comes after SAL-PL-25e. SAL-PL-25e rewrites the wording of the step
  texts, and `PlanConflictTests.cs` asserts some of that wording.
- No custom git merge driver and no blank lines between the lines of steps. Salon
  already writes the document correctly, so only the steps that follow the
  writing need to change.

## Open

**Question 61 of SAL-TK-275: The logs of SAL-TK-272.** The question asks for the
escalation's reason and the conflict, merge and step lines of the two logs.
Holds up: knowing the cause of SAL-TK-272, and so whether SAL-PL-26f is enough.

**Choice 62 of SAL-TK-275: The words of the new mark.** Written on option a.
The rows of the plan and of the step keep "running" and add "waiting inside".
The other options are "waiting on you" beside "running", and "waiting inside" in
place of "running". Holds up: the words in SAL-PL-26c.

**Choice 63 of SAL-TK-275: A conflict in the document alone.** Written on
option a. Salon merges the work itself and runs no step. The other options are to
run the check and the review again with no author, and to keep the steps as they
are with a higher limit of tries. Holds up: SAL-PL-26f.

## Steps

- [ ] [[a]] **Reproduce the tick conflicts.** A new file, `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`, runs three cases on `SimulatedTestRepo`. In the first case a neighbouring tick lands while a task runs, and the author's next attempt writes into the plan's document. In the second case three neighbouring ticks land one after another, each while the task runs again. In the third case a neighbouring tick lands after the task's last step and before salon merges the task. Each test asserts what salon does today and is named as a sentence that says so. The step's report says which cases escalate or hold the merge, and why. The report also says whether the merge of `SimulatedTestRepo` differs from the merge of git for neighbouring lines. No code under `src` changes.
- [ ] [[b]] **Mark what holds a waiting task.** `src/Salon.Core/WorldView.cs` gives a node a new flag that says something inside waits on the person. The flag is set on a plan, and on each step and part that a task covers, where that task is escalated, over budget or at its provider's limit and the person has not ended it. `WaitsOnHuman` keeps its meaning. Tests in `tests/Salon.Core.Tests` cover each of the three stops, a task the person ended, a split step, and a task that covers no step.
- [ ] [[c]] {after b} **Show the mark on the page.** The rows of a plan and of a step show "waiting inside" beside "running" where the new flag is set. The changes are in `World/Outline.razor`, `World/WorldColumn.razor`, `WorldSession.cs` and `Plane/PlaneShape.cs` under `src/Salon.UI`. The plane shows its waiting sign, and the spoken name of a row says the same words. The sidebar's count and the Desk's "Waiting on you" list count the task once. `src/Salon.Mock/Scenes.cs` gains a scene of a running plan with an escalated task. `docs/salon/manual/page.md` names the scene and says what the page shows. Tests in `tests/Salon.UI.Tests` cover the words on the rows and the two counts.
- [ ] [[d]] {small} **Plan show names a stopped task.** `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, prints an escalated task as "Escalated" with the task's address and steps, and not as "Under way". A task over budget prints as "Over budget", and a task at its provider's limit as "Provider limit". A task the person ended prints as before. Tests in `tests/Salon.Engine.Tests/PlanShowTests.cs` cover each case.
- [ ] [[e]] {after a, b, c, d; gate} **Land the mark and the findings.** The plan's branch builds and passes its tests. The person looks at the new scene, reads what SAL-PL-26a found, and decides whether SAL-PL-26f stands as written, is changed, or is joined by further fix steps.
- [ ] [[f]] {after e, SAL-PL-25e} **Salon merges a tick conflict.** Where a task conflicts with its plan's branch only in the plan's document, and salon can write the document with the ticks of both sides, `src/Salon.Engine/Driver.cs` makes the merge itself. No author, check or review runs again, and the conflict does not count towards the limit of two. The rule holds both before the task ends and as salon merges the ended task, under the lock of the plan's log. Where salon cannot write the document, the task escalates as before. A conflict in any other file is handled as before. The tests in `PlanConflictTests.cs` and `PlanTickConflictTests.cs` under `tests/Salon.Engine.Tests` assert the new behaviour for all three cases of SAL-PL-26a. The section "Conflicts and mends" of `docs/salon/concepts/SAL-CN-9-plan-branch.md` says how a task's own conflict is resolved, and what salon does for the document alone.
- [ ] [[g]] {after f; gate} **Land the tick merge.** The plan's branch builds and passes its tests, and no test still expects a step to run for a conflict in the plan's document alone.
