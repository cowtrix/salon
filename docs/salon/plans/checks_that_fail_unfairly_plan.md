# Checks that fail unfairly: a failure that is not the task's, and a test run too long to see

Not yet a plan of work. It records what happened, what the code does today and what is open;
steps are written once the open points are closed.

## Why

2026-11-27, SAL-TK-7 (command reports A1 and A2) and SAL-TK-8 (Desk B6) ran side by side,
dispatched by salon's Desk. Both authors finished, both escalated, and neither reached its
review. The human: "Can we investigate what went wrong in our task execution here?"

## What the logs show

- **One test failed both checks, and it was neither task's.**
  `MachineFeedTests.A_folder_that_is_not_a_repository_of_its_own_is_missing` asked the feed
  once, and the feed waits five seconds for a look that a loaded machine outlasts. It failed
  in 7 of the 24 full Host runs in task logs, three before that day. Mended in `0975fc3`.
- **The author was right and was failed for it.** Sent back by the check, each author ran
  the test alone, saw it pass, said the failure was not its own and changed nothing. An
  author step that changes nothing has failed (`Driver.cs`, "The step changed nothing"), so
  the task escalated. `salon retry` runs the same step again, to the same end.
- **No author saw a whole test run.** Each was told its `test` call gave nothing after 300
  seconds; the whole suite took 7 to 9 minutes with two tasks running. SAL-TK-8 asked three
  times: about 15 minutes of runs it could not read, each slowing the other task. Salon
  allows a tool ten minutes (`ToolTimeoutMinutes`) and tells Claude Code to wait eleven
  (`MCP_TOOL_TIMEOUT`), so the 300 seconds is not salon's number. What the agent was told is
  not in the log: tool results are not recorded.
- **A call the agent gave up on ran on.** One such run went its full nine minutes after the
  agent had moved on.
- **A restart threw work away.** The server was started again at 21:08; both tasks were
  resumed and began `implement` afresh in a new worktree, 13 and 16 minutes in.
- **A race in the driver**, `RemoveIfEmpty`, failed a test once. Mended in `0975fc3`.

## What others found

From `research_notes/AI swarms in the wild/`, read 2026-11-27. Both notes were gathered
through a summarising fetch tool; quotes are as extracted.

- A public fleet of agents proving lemmas (`pequalsnp.md`) gives a check three outcomes:
  accepted, rejected, or fault. A time-out, a hung build or a lost machine is a fault, "never
  a verdict on the proof", and is run again. It came to this after eleven runs hung for the
  whole limit and three machines were lost with no log.
- The same fleet takes work handed back only with a reason from a fixed list (seven, among
  them `statement_seems_false` and `missing_lemma`), so the coordinator can tell a bad task
  from a bad attempt.
- In AI Village (`ai_village.md`), agents judged "the environment is broken" wrongly in both
  directions for months. What settled it each time was someone else reproducing the fault.
  The note's inference: code can do that, by running the same check on the untouched base
  commit.

## Decided

- 2026-11-27, the human, of the four points taken from that research (a third outcome for a
  check; a failed test run again on the base commit before the author is blamed; a reason
  from a fixed list when work is handed back; the Desk saying why a task serves the plan):
  "I think these 4 points sound reasonable, let's work them into the plan." The first three
  are A, B and F below; the fourth is in `ideation_and_suggestions_plan.md`. How each is
  built is the author's proposal.

- 2026-11-28, after SAL-TK-12 escalated the same way (one Host test, the repository icon in
  the sidebar, failed under load; the author changed nothing and was failed; a retry would
  repeat it). The human: "Retrying does not work because of the "no-changes" rule we've
  defined on implementer agents. The agent sees the work already done in the worktree and
  tries to just defer on to the check step, but is rejected." And of the rule: "Perhaps a
  better rule would be if any step has changed files, the rule passes". Built so: an author
  step that changes nothing fails only while the task's branch is still at the commit it
  started from (`Driver.cs`, `State.Head == State.BaseCommit`, both read from the task's
  events). Otherwise it passes with no commit and the next step runs. A check that keeps
  failing then escalates as the check, at its loop's limit. Tests in `CannotDoTests.cs`.
  Not yet checked by another model.

- 2026-11-28, SAL-TK-12 still showed as blocked after its branch was merged by hand
  (`60a8dc6`). The human: "TK-12 still appears as blocked in our view - can we resolve
  that?" Asked how, with no move that says "taken by hand", the human chose: "I abandon it
  (Recommended)". Done: `salon abandon SAL-TK-12 --reason "Merged by hand as 60a8dc6"`,
  and the tag `salon/declined/sal/tk-12` deleted, since the work is in `main`. The task
  shows as Declined with that reason. The missing move is open point 7.

## Proposed shape (the author's, open to the human)

**A. A check has three outcomes: passed, failed, or fault.** A fault is a run that says
nothing of the work: it broke off, timed out, or its command could not start. Salon runs a
faulted check again, twice at most, and never sends a fault back to the author nor counts it
against a loop. A check that faults every time escalates as a fault, with the runs shown.
The command report already tells a run that broke off from one that failed
(`command_reports_plan.md`, A1); a time-out is known to the driver.

**B. A failed test is tried on the base commit before the author is blamed.** When a check
fails on a few named tests, salon runs those tests alone on the commit the task started
from. A test that fails there too is not the task's: the check counts as passed for this
task, the page says which tests failed on the base, and the Desk is told, since the
repository is what needs mending. A test that passes on the base is run once more on the
task's commit; failing again, it goes to the author as now. This needs the report to name
the failed tests and `test` to run named ones, which it does.

**F. Work is handed back with a reason from a fixed list.** `cannot_do` takes a kind beside
its words: `outside_scope` (the step may not write what the work needs), `task_wrong` (what
is asked is mistaken or already done), `needs_decision` (a choice that is the human's),
`check_not_mine` (a failed check the author holds is not its own, with the check named),
`blocked` (something outside the repository is missing). The kind is in the event and the
escalation, so a Desk or the page can say what would move the task: another workflow, a
changed description, an answer, a rerun. `check_not_mine` makes salon do B and A's rerun
for the named check where it has not already. (Changing nothing no longer fails a step once
the task has changed files: see Decided, 2026-11-28.)

**C. The author can see a long run.** Either the cause of the 300 seconds is found and
removed, or `test` with no selection returns at once with a handle, and a second tool waits
on it or reads how far it has got.

**D. A call given up on is stopped**, so it does not load the machine for nobody.

**E. A resumed step keeps its worktree** when the worktree is whole, and is told it is
continuing.

## Open

1. **Where do the 300 seconds come from?** To be found before C is designed. A guess, not
   checked: the HTTP client in Claude Code gives up on a request that has sent nothing back
   for five minutes, whatever `MCP_TOOL_TIMEOUT` says.
2. **Does a test that fails on the base let the task through, or hold it?** B lets it
   through and tells the Desk. Holding every task until the repository is mended is safer
   and would have stopped both tasks here all the same.
3. **Is the list of kinds in F right, and may a workflow add its own?** The author leans to
   a fixed list in code, added to as cases are met.
4. **B runs tests on two commits.** On this machine a whole run is minutes; B runs only the
   named tests, and not at all when more than a handful failed.
5. **How many tasks may run at once** is open point 6 of
   `ideation_and_suggestions_plan.md`; two were too many for the tests' timings here.
6. **Should the escalation of a Desk's task say what would get it moving?** F's kind is a
   start. Here it would have been the note
   to retry with.
7. **An escalated task whose work was taken by hand has no honest ending.** `salon merge`
   refuses a task that is not approved, so only `abandon` ends it: it shows as Declined and
   its branch is tagged as work that must not come back, though the work is in the branch
   the repository is on. A shape, the author's: `salon merge` on an escalated task whose
   branch is already in HEAD ends it as merged by hand, with who said so. `merge` runs on
   the build in use, not the task's, so it would reach a task started on an older build.
8. **Two tasks that each pass can merge into a build that does not compile.** Seen
   2026-11-28: SAL-TK-13 added `Salon.Core.ReportText` and SAL-TK-14 added
   `Salon.UI.ReportText`; each was checked on its own branch, neither merge conflicted as
   text, and the branch the repository is on stopped building (mended by hand, `b628a75`).
   A task's checks run on its branch, not on what the merge makes. A shape, the author's:
   when the branch merged into has moved since the task began, run the checks on the merged
   tree before the merge is made, and hold the task as "Not merged" with the report if they
   fail.
9. **A call the agent gave up on held a file and killed the task.** Seen 2026-11-28 on
   SAL-TK-14: the agent was told its whole `test` run gave nothing after 300 seconds; the
   run went on to salon's own cut at ten minutes; the step ended half a minute later and
   deleting its worktree was denied on a test project's `Salon.Core.dll`. What held it was
   not found. The driver died between steps and the page said "Stalled at implement" over
   a passed step. Mended in `07bddc8`: a worktree that cannot be deleted is left for the
   next sweep, and the banner says "Stalled after" with the process's last line. D is
   still wanted: the run should have been stopped when the agent was told it had ended.

## Steps

None yet.
