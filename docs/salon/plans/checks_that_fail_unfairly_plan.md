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

## Proposed shape (the author's, open to the human)

**A. An author may say a failed check is not its own.** A tool beside `cannot_do`, taking
the check and the reason. Salon then runs that check once more on the same commit. Passing,
the task goes on and its page says a check failed once and passed when run again; failing
again, the task escalates with both runs shown. Changing nothing without saying so still
fails the step.

**B. A check that fails is run again before the author is troubled**, when only a few tests
failed: those tests alone, once. This needs the command report to name the failed tests
(`command_reports_plan.md`, A1), and a way to run named tests, which `test` has.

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
2. **A, B or both?** The author leans to both: B costs no tokens and handles the common
   case; A covers what B cannot see, such as a check that broke off.
3. **How many tasks may run at once** is open point 6 of
   `ideation_and_suggestions_plan.md`; two were too many for the tests' timings here.
4. **Should the escalation of a Desk's task say what would get it moving?** Here, the note
   to retry with.

## Steps

None yet.
