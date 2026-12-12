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

From `research_notes/Multi agent coding orchestrator lessons/orchestrator_inc_agent_orchestrator.md`,
read from the source 2026-11-29 and not run:

- Orchestrator.inc's agent-orchestrator **never tells an agent the same failure twice.** Each
  CI failure it sends has a signature: the failed checks' names, the commit, the status and
  the log's tail. A signature already sent is not sent again. The idea for salon is the
  reverse use: a check that fails the same way after the author's next attempt shows that
  the turn of the loop changed nothing.
- It **never force-deletes a worktree with uncommitted work** ("Never force-delete dirty
  worktrees"). Removal omits `--force` on purpose, and a forced clean-up runs only after the
  work is stashed.
- It **marks an agent that never reported "no signal"**, 90 seconds after launch.
  Its reviewer runs also have a two-minute window for the first sign of activity, apart from
  their idle and whole-run limits.
- It **does not count a failed look at a process as the process's death.** A session is
  ended only when the runtime and the process are both clearly gone and recent activity
  does not say otherwise. That is A's fault outcome, applied to a process.

From five more notes in the same folder, each read from the source 2026-11-29 and not run
(`swe_agent.md`, `openhands.md`, `gastown_and_beads.md`, `vibe_kanban.md`, `roo_code.md`):

- SWE-agent **answers a malformed action by asking the same model again**, up to three
  times, and does not count it against the work. Salon counts a missing or malformed
  verdict as a fail (`ClaudeStream.Verdict`), so the author is sent back for the reviewer's
  fault. K below.
- SWE-agent's linter **reports only the errors an edit introduced**: it lints before and
  after and takes away what was there already. It is the same idea as B, at a finer grain.
- OpenHands **watches for an agent that is stuck inside one session**: the same action with
  the same error three times, among five patterns. It nudges once, then stops. Salon has no
  such check within a step; H compares checks across attempts. L below.
- Gas Town's merge is done by an agent, from a prompt, since its Go merge loop was removed
  in December 2025. The agent merges anyway on a failure it judges "pre-existing", and 46
  commits since mend pre-existing failures on main. The fixes that held were made in code;
  those made in prompts did not. Open point 8 is the same gap in salon.
- vibe-kanban can **refuse once to let Claude Code stop** while its tree is dirty, through a
  Stop hook, with a flag so that the refusal cannot loop. N below.
- Roo Code **refuses an out-of-scope edit before it happens** and gives the refusal back as
  a tool error, so the agent mends it in the same session. Its check matches the path the
  model wrote and can be got round four ways (a `..` in the path, empty content, a patch's
  move target, a shell command). Salon's check after the step reads what git says changed,
  which none of those gets past. M below.
- vibe-kanban has a setup script for each repository, and copies gitignored files such as
  `.env` into each new workspace. O below.

## Decided

- 2026-11-27, the human, of the four points taken from that research (a third outcome for a
  check; a failed test run again on the base commit before the author is blamed; a reason
  from a fixed list when work is handed back; the Desk saying why a task serves the plan):
  "I think these 4 points sound reasonable, let's work them into the plan." The first three
  are A, B and F below; the fourth is in `SAL-PL-5-ideation-and-suggestions.md`. How each is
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

- 2026-11-28, after SAL-TK-18 (open point 10). Offered the points found, the human: "Yes,
  let's do it", and then: "I think we should pursue this `docs has not build/tool access`
  idea as there is really no reason the writer should be calling these." Built as G1, G2
  and C1. The author's reading, open to the human: G2 covers the reviewer of a docs author
  as well as the author, since neither can change what a build or a test run says.

- 2026-12-02, SAL-TK-106 (builds `SAL-PL-5f1a`). Its author's build passed; the `build`
  check on the same commit failed because the compiler itself crashed (`error : Process
  terminated. System.IndexOutOfRangeException` inside Roslyn's binder, in
  `Salon.UI.Tests`), and the author was sent back. The author's own first build that day
  had crashed the same way with another stack, and SAL-TK-105's reviewer saw the Razor
  generator throw. Attempt 2 saw only the last 4,000 characters of 94,000 (`Clip.Tail`),
  stack frames with no cause; it built again, passed, and guessed "a one-off compiler
  crash". The human: "I think such an infrastructure failure in the check step should be
  escalated, not sent back to the implementer". So a fault is escalated, never sent back.
  Open: whether salon runs the check once more before escalating, and how a fault is told
  from a failure where the command exits as a failure does (a run again that passes, or
  patterns the repository names).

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
the failed tests and `test` to run named ones, which it does. Build errors could be treated
the same way: the errors on the base are taken away from those on the task's commit, as
SWE-agent's linter does, and what is left is the task's.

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

The next three come from the AO note (see "What others found"). They were added
2026-11-29, are the author's, and are open to the human.

**H. A check that fails the same way twice ends its loop.** A failure's signature is what
its report names: the set of failed tests, or the set of build errors by file and code.
Where there is no report, the signature is the exit code and the log's tail. The
signature is worked out each time from the checks in the log, like the report, and never
recorded. When a check's failure after the author's attempt has the signature of the one
the author was sent back with, salon escalates at once, saying so, and does not spend the
loop's remaining turns. A different failure goes back to the author as now. Open point 14
is the case where every failure differed, and H would have changed nothing there. With B,
a test that also fails on the base is left out of the signature.

**I. A step that does not pass keeps its work.** Today the driver deletes a step's worktree
whatever the outcome (`Driver.cs`, `RemoveWorkingCopy` in the `finally` after a step).
Only the last commit survives, so a failed, timed-out or out-of-scope step leaves nothing
to look at. Open point 10 lost its work this way, and the Desk is told that "a stopped step
keeps nothing". Before the worktree goes, a step that did not pass has its uncommitted
changes committed to a ref of salon's, `salon/kept/<branch>/<step>-<attempt>`. That ref
is never merged and is named in the escalation and on the page. E can then resume from it
when the worktree itself is gone. Source control is behind `ISourceControl` now
(`test_tiers_plan.md`), so this is a member there and can be tested in the first tier
over `SimulatedTestRepo`, which SAL-TK-50 moved the driver's tests onto.

**J. An agent that never starts is stopped within minutes.** A step is cut only at its whole
limit (30 minutes by default), and a tool call at its own. A `claude` process that hangs
before its first event costs the whole step. A step whose provider has sent no event
within a short window (proposed: two minutes) is ended as a fault (A): it does not count
against a loop, and it is run once more before it escalates. "No event yet" is read from
the log, not from a look at the process.

The next five come from the notes added to "What others found" on 2026-11-29. They are the
author's, and open to the human.

**K. A malformed verdict is the reviewer's fault, not the author's.** Today a verdict that
is missing, or not `pass` or `fail` with a list of findings, ends the step as failed
(`ClaudeStream.Verdict`, "which counts as a fail"). The author is then sent back with
nothing to mend, and a turn of the loop is spent. Proposed: such a step is a fault (A). The
reviewer is run again, once, and told what was wrong with its verdict; it escalates as a
fault if it fails again. How often it happens is not known: the logs are to be searched for
that line first.

**L. An agent going round in a step is told so, then stopped.** Salon logs every `build`,
`test` and `report` call with its report. When an agent calls the same tool with the same
selection three times, gets the same report each time, and has changed no file between, the
third result says so and points to `cannot_do`. A fourth such call ends the step as failed,
with the calls named. It is H's signature, used inside one attempt.

**M. An out-of-scope write is refused or stopped when it is made.** The driver already
hears of each file the agent writes, as it writes it (`AgentFileChanged`). Two ways, the
second where the first cannot be had:
- the adapter gives Claude Code the step's write scope as permission rules, so that its own
  `Edit` or `Write` outside it is refused and the agent can mend its course. Nothing in the
  Claude Code adapter reads the write scope today.
- the driver ends the step at the first out-of-scope write it hears of, instead of after
  the step has spent its whole length.

The check after the step stays the one that decides.

**N. An author that changed nothing is asked once before it may stop.** An author step that
changes nothing fails after it has ended (`Driver.cs`, about L1014), which costs a turn of
the loop. A Stop hook can refuse a session's first stop. Proposed: where the step must
change something and nothing has changed, the first stop is refused with "Nothing has
changed. Make the change, or call `cannot_do` with the reason." The hook's own flag stops it
asking twice. Salon passes no hooks to `claude` today. A hook fails open, so this saves turns
and guarantees nothing; the check after the step is unchanged.

**O. A repository says how a new worktree is made ready.** Salon makes each step's worktree
and runs checks in it, and prepares nothing. A repository that needs `npm ci`, or a
gitignored `.env`, fails its checks in every task for a reason no agent can mend. Proposed:
`salon.json` takes a `prepare` command, run by the driver in each new worktree before the
step, with its output an event, and a list of gitignored files to copy in. A `prepare` that
fails is a fault (A), not the author's.

## Open

1. **Where do the 300 seconds come from?** Closed 2026-11-28, by running Claude Code as
   salon runs it against salon's tool server with a tool that says nothing. Claude Code
   ends a call to an MCP tool that has sent no response and no progress for 300 seconds,
   apart from `MCP_TOOL_TIMEOUT`, and tells the agent: "sent no response or progress for
   300s; aborting. … set a per-server "timeout" (ms) … otherwise set
   CLAUDE_CODE_MCP_TOOL_IDLE_TIMEOUT". The server was not told the call had been given up:
   its cancellation came only when the Claude Code process ended. With `"timeout": 660000`
   on the server's entry in the MCP configuration, a call of 345 seconds ran whole and its
   result reached the agent. Built as C1; this is the first branch of C, and with it
   salon's own cut is the one that ends a call, so D's case no longer arises from this
   cause.
2. **Does a test that fails on the base let the task through, or hold it?** B lets it
   through and tells the Desk. Holding every task until the repository is mended is safer
   and would have stopped both tasks here all the same.
3. **Is the list of kinds in F right, and may a workflow add its own?** The author leans to
   a fixed list in code, added to as cases are met.
4. **B runs tests on two commits.** On this machine a whole run is minutes; B runs only the
   named tests, and not at all when more than a handful failed.
5. **How many tasks may run at once** is open point 6 of
   `SAL-PL-5-ideation-and-suggestions.md`; two were too many for the tests' timings here.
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
   - 2026-11-29: confirmed in the code. `Driver.MergeBack` makes a merge commit onto a branch
     that has moved, and runs nothing first. Gas Town and vibe-kanban both met this. Gas
     Town later added a timed test run of its main branch. vibe-kanban refuses to merge onto
     a branch that has moved, and asks for a rebase first. To do it, the checks' event
     records the commit of the branch merged into, so that "moved" can be read from the
     log. Until it is done, the gate could at least say that the base has moved since the
     checks ran. With tasks run side by side, this case is now the common one.
9. **A call the agent gave up on held a file and killed the task.** Seen 2026-11-28 on
   SAL-TK-14: the agent was told its whole `test` run gave nothing after 300 seconds; the
   run went on to salon's own cut at ten minutes; the step ended half a minute later and
   deleting its worktree was denied on a test project's `Salon.Core.dll`. What held it was
   not found. The driver died between steps and the page said "Stalled at implement" over
   a passed step. Mended in `07bddc8`: a worktree that cannot be deleted is left for the
   next sweep, and the banner says "Stalled after" with the process's last line. D is
   still wanted: the run should have been stopped when the agent was told it had ended.
10. **A call the agent gave up on took the blame for the agent's own edits.** Seen 2026-11-28
    on SAL-TK-18, a `docs` task: the author called `test` on four classes, was told after 300
    seconds that the call gave nothing, and went on to make ten edits to
    `done/resource_queue_plan.md`, inside its scope. The call ran on until the step ended (363
    seconds, `stopped`). A call's files are whatever differs between its start and its end
    (`StepTools.ChangedBy`), so the plan file was recorded as the call's, the step failed with
    "files left behind by tool calls", and, `write` having no loop, the task escalated with
    "No loop to retry". The work was lost with the worktree. The human: "which is more of a
    failure than an escalation?" Mended as G1 below; D would also have prevented it.
11. **An escalation's banner does not say it is a failure, nor whose.** The banner shows
    "At `write`" and the step's result. "Failed at `write`", with salon's reason apart from
    the agent's, is the shape the author leans to. Open point 6 is the same ground.
12. **Should the `docs` author be offered `build` and `test`?** Closed: no. See Decided,
    2026-11-28, and G2.
13. **Three `dotnet test` runs begun within a minute of each other all hung to their cut**
    (SAL-TK-16, 17 and 18, 2026-11-28, 05:39 to 05:50 UTC); runs after them took 5 to 100
    seconds. Not looked into. `done/resource_queue_plan.md` is the mend if it is contention.
14. **A task whose work was whole escalated on three different tests in three checks.** Seen
    2026-11-28 on SAL-TK-17 (`reviewed`, loop limit 2); its branch `sal/tk-17` is at
    `858bdff` and was never reviewed.
    - Check 1 failed on `TaskAddressTests`, which was the task's own. The author's second
      whole `test` run had shown that failure and ended in 483 seconds, but the author had
      been told at 300 that it gave nothing, and finished without it. C would have saved
      this turn of the loop.
    - Checks 1 and 2 failed on `PublishedBuildTests.A_published_build_serves_…`: "Access to
      the path … is denied" in `PublishedBuild.Dispose`, which deletes the published folder
      once, straight after the server is killed. 3 failures in this task's 4 whole runs and
      none in the 40 other whole Host runs in task logs; it passed alone. Why this task and
      no other was not found.
    - Check 3 failed on `DeskFeedTests.A_missing_repositorys_desk_…` (expected Failed, got
      Waiting, 12 seconds): one `tasks.Refresh()`, the same single look that `0975fc3`
      mended in `MachineTests` and not here.
    A and B as proposed would have passed checks 2 and 3. Both tests mended in `dc59a13`
    (the Desk test waits out the look; the delete waits up to 30 seconds), each run alone
    and not under load.
15. **Does H escalate, or warn?** Escalating at once saves the turns. Telling the author
    "this is the failure you were sent back with" and giving it one more turn is gentler.
    The author leans to escalating, since a second identical failure is already the evidence.
    A reviewer's findings have no signature yet. A review that repeats is left out of H
    until findings are addresses (design section 15).
16. **How long a kept ref lives (I).** Kept refs could be pruned when the task ends
    approved, or kept like `salon/rejected/...` tags. The author leans to keeping them
    until the task is archived.
17. **J's window.** Two minutes is Orchestrator.inc's figure for its reviewers. Under the
    resource queue (`done/resource_queue_plan.md`), a step waiting for its turn on the machine
    has not started and must not count against the window.
18. **The tests that fail unfairly since the tiers are UI tests of the first tier.** Six of 32
    checks on 2026-11-29. They are named in `desk_and_dogfooding_plan.md`, section F, point 9,
    with step R9 to mend them and R6 to keep count of such tests.
19. **L's thresholds.** OpenHands uses three repeats; whether a `test` run that takes minutes
    should use fewer is open. "Changed no file" is read from `AgentFileChanged`, so a change
    made through a tool salon does not hear of is missed.
20. **M: permission rules or a stop?** Whether Claude Code's path rules hold under the
    permission mode salon starts it in has not been tried. Until it has, the stop is the one
    that can be counted on.
21. **N and `cannot_do`.** A refused stop must not push an agent into a token change to get
    past the check. The wording points to `cannot_do` for that reason, and the log would show
    whether it happens.
22. **O's trust.** `prepare` runs with the user's rights in every task, so it is
    configuration that agents may not write, like the rest of `salon.json`. vibe-kanban let
    any agent with its MCP server rewrite its setup scripts, which then ran in every later
    workspace.

## Steps

- [x] **G1** A path the agent's own file tool writes while a call runs is not the call's.
  The driver tells `StepTools` of each `AgentFileChanged` (`AgentWrote`), and a call leaves
  out of its changed paths those reported since it began. Test:
  `ToolsTests.A_file_written_while_a_call_runs_is_the_agents_only_if_the_agent_said_it_wrote_it`.
  Built 2026-11-28. Checked against the code by Opus, read-only, the same day.
- [x] **G2** A step whose work is documentation alone is offered no `build`, `test` or
  `report`: an author whose write scope is all under `docs/`, and a verifier of nothing but
  such authors (`ToolCommands.OfferedTo`, passed to `StepTools` by the driver). A call to
  one is refused and runs nothing. Tests:
  `DocsWorkflowTests.Neither_step_of_a_docs_task_is_offered_build_or_test_and_a_call_to_one_is_refused`
  and `A_step_that_writes_code_or_reviews_it_is_offered_build_and_test`.
  Built 2026-11-28. Checked against the code by Opus, read-only, the same day.
- [x] **C1** The MCP configuration salon writes for Claude Code gives the server a
  `timeout` of the tool limit and its margin (`ClaudeCommand.McpConfig`), so a call that
  says nothing is not ended at 300 seconds. Test:
  `ProviderTests`, the configuration file's text. Seen working with Claude Code itself
  (open point 1); no test runs Claude Code.
  Built 2026-11-28. Checked against the code by Opus, read-only, the same day.

Left by that check, none mended:

- G1 compares paths exactly. A path the agent gives in another case than the disk's, or
  with a `..` in it, is still blamed on the call, as before.
- G1 goes by what the agent said it would write. An edit that fails, or a file both the
  agent and the call write during the call, lets the call's write be kept.
- G2: salon's tool server still lists `build` and `test` to a documentation step's
  harness. They are not allowed to the agent, and a call is refused.
- No test has a verifier of both a documentation author and a code author.
