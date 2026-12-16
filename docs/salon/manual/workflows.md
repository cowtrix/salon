# Built-in workflows and look

The built-in workflows `direct`, `light` and `reviewed` write `src/**` and `tests/**`.
`docs` writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and
`docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs
none before its review. Such an author, and the reviewer of nothing but such authors, is
offered no `build`, `test` or `report`. That is so of a task of no plan: in a task of an
approved plan the author writes the plan's territory instead, and what it is offered is judged
by that territory. A concept ticket is
`docs/salon/concepts/<address>-<term>.md`, as `SAL-CN-10-gate.md`.

`plan` writes a new plan: `docs/salon/plans/**` and `docs/salon/concepts/**`, not
`design.md`. Its task is given a plan's address, its planner may `ask` and `choose`, its
check is `plans`, salon's own (what `salon plan check` says of the plan the task writes,
refused too without a document or a territory; a repository may not define a check of that
name), and its reviewer holds the plan to the code only where it says what the code does
now. The texts are `src/Salon.Core/Texts/plan.md` and `review-plan.md`.

`salon.json` may say how the project's page is served, in `tools`:
`"look": { "serve": "<command with {port}, and {view} where it serves more than one thing>",
"env": { "NAME": "{home}" }, "settle": 6 }`. Every step offered `build` is then offered
`look`: it gives paths, each beginning with `/`, and salon runs the command in the step's
worktree on a free port, has headless Edge or Chrome take a picture of each path, and stops
both. The pictures are files in the step's scratch directory, which the agent reads to see.
`{home}` is an empty folder made for the call, `settle` the seconds a page is given before
its picture, `browser` the browser's executable where salon is not to look for one, and
`claims` what a call claims of the machine. `plans/done/look_plan.md` has the rest.

## A step's title

A step of a workflow file may give `title`: one word, with no white space, which the step's
detail on the page shows as its role. The role's text opens from it. The agent is given the
role and never the title. A step that names a step of the library with `step` and gives no
`title` takes the library's, as it takes the `role`: `implement` and `implement-contained`
Implementer; `write` Writer; `review`, `review-docs` and `review-plan` Reviewer; `confirm`
Verifier; `plan` Planner; `check` and `approve` none. An assembled step may not give its own.
A step with no title, as in a task that started before titles, shows its kind, with its role
beside it.

## Reading a cited log

Name a task or a plan in a task's description, as `SAL-TK-4`, `SAL-PL-2` or a task's id, and
its authors and reviewers are given `read_log`, which reads the log of that task or plan run
and of no other. It gives step starts and ends with their results, tool calls with their
times, waits, check results with their output and escalation reasons, and no conversation
text. An agent can read a secret which a check printed. `docs/salon/design.md`, section 5,
has the bounds.

## Failures of the base

When a task's check has failed, salon asks whether the base branch fails in the same way. The
base is the branch the task started from, or for a plan's task the plan's branch. Salon runs
the same check in a temporary worktree at the commit of the base that the task's branch last
took in. That run waits in the machine's queue like any check. It is not a result of the
task's check, and its time is not kept among the check's times. A passing check costs nothing
more.

Only a check whose reader names failures is compared. A failed test is matched by its whole
name, with a theory's arguments. A build error is matched by its code, file and message, and
not its line. A failure the task has more often than the base is the task's own.

- Where every failure of the task is also the base's, the task stops at once and waits. It is
  not sent back, and no turn of a loop is used. The reason names the base commit. A retry runs
  the check again. A base that has since been mended reaches the task only when the task is
  brought up to date (`salon update`).
- Where only some are the base's, the work goes back as usual, and the check's result names
  those that are the base's.
- The failure is handled as usual where the check names no failure, or was a fault, or where
  the base's run passes, is a fault or cannot be made. A run that counts more failures than it
  names is never all the base's.

The base's result is kept for one hour, in `base-results.json` in salon's data folder, for
every task of the repository with the same check and base commit. After that the base is run
again, since an outside advisory can appear on an unchanged commit. A fault and a run that
could not be made are not kept.

A check of a plan's branch and a check at landing are not compared with a base.

## Check reports

A report is what salon reads from the output of a check, or of a `build` or `test` call
(`CommandReport`). A reader makes the report from the text of one tool, and the rest of salon
knows only the report. Salon derives the report from the output again each time. A task's
log keeps the output and no report. Where a check fails on a plan's branch, salon also records
the report's text, since the plan's log may keep only the start and the end of the output.

A report holds:

- the name of the reader that made it;
- how the run ended: passed, failed, or broken off, which means the run did not finish;
- each test project that reported: its name, its framework, how many tests passed, failed and
  were skipped, and how long the project took;
- each failed test: its name, its message, and the first line of its stack trace that is in a
  file of the repository;
- each error and each warning of a build, once: the file, the line, the code and the message;
- for a broken-off run, the reason, and the tests that were running where the output names them.

An agent reads the report as text of at most 8,000 characters. The text shows at most 15
projects, 15 failed tests, 20 errors and 10 warnings, and says how many more there are.

### A run stopped at its time

Where salon stops a check, or a `build` or `test` call, at its time, salon keeps the whole
output until it has read what had finished. It then adds lines at the end of the output: each
test project that gave a result, with how many tests passed, failed and were skipped, the name
of each failed test, and last the time the run was stopped after. A check also says how long
its recent completed runs took. Salon's lines are under 4,000 characters in all, so a list that
is too long is shortened, and a line says how many projects or names were left out.

The report is read from those lines and from the rest of the output, and lists each project and
failed test once. So a failed test whose message was cut out of the output is still in the
report by its name. The text for an agent says how many more projects and failed tests there
were than it lists, and the page says how many failed tests it cannot name. Salon reads its lines only at the very end of an output.

### Readers

There are two readers.

- `dotnet-build` reads the output of `dotnet build`: the errors and the warnings. A run is
  broken off where the build could not start, where the build crashed, or where salon stopped
  the run at its time limit.
- `dotnet-test` reads the output of `dotnet test` as the VSTest console logger writes it: the
  projects and the failed tests. A run is broken off where the run was aborted, where a test
  hung, where the build failed and no test ran, or where salon stopped the run at its time
  limit. Only this reader can give one failed test's whole message, trace and output, which
  `report` returns.

A reader gives no report for text it does not know.

### Naming a reader

A check in `docs/salon/salon.json` is its command line, or an object with its command line in
`run`. The object names the check's reader in `reads`. Two of this repository's checks, without
their `ignores`:

```json
"checks": {
  "build": { "run": "dotnet build -m:6", "reads": "dotnet-build" },
  "test": { "run": "dotnet test -m:6 --filter \"Tier!=process&Tier!=slow&Tier!=live\"", "reads": "dotnet-test" }
}
```

A check given as a command line has no reader, and neither has an object without `reads`.
Salon refuses a `salon.json` where `reads` is neither a string nor null, or names no reader
that salon has.
The case of the name counts. The refusal of an unknown name lists the readers.

A `build` call is read by the reader of the check `build`, and a `test` call by the reader of
the check `test`. That holds for a `test` call with `select`, and where `tools` gives the call
a command of its own. A call has no report where `checks` has no check of its name.

`tools.test.within` filters every selection of tests; `design.md`, "Tools salon gives
agents", says how.

### Where there is no report

There is no report where no reader is named, or where the reader does not know the output.

A `build` or `test` call answers with how it ended, how long it took, and the files it left
changed. With a report, the report follows, and the answer gives the number of the call. The
output itself is left out. Without a report, the output follows. Of an output longer than
20,000 characters, the agent is given, and the task's log keeps, the first 2,000 and the last
18,000. That holds too where there is no reader for the project's runner.

A call that was stopped has a report only where the reader says the run was broken off. Where
a call was stopped, or its report gives no reason for breaking off, the last 4,000 characters
of the output follow the report. For a call stopped at its time, those end with salon's lines
of what had finished.

`report` needs a report to give a failed test. For a call without one, `report` refuses a
test's name, and with `log` it gives the last 4,000 characters of the output. It can give no
more of a failed test whose message was cut out. Without `call`, `report` takes the latest call
that has a report, and with `log` the latest call.

A failed check is told to the agent that the work goes back to, and to a reviewer, as its
report followed by the first 2,000 and the last 4,000 characters of what the check printed.
Without a report, they are given those characters alone. The same holds for a mend of a plan's
branch. A plan's owner is given a shorter report of at most 4,000 characters, and the first 500
and the last 1,500 characters of the output. Where a check on a plan's branch was run twice, a
mend and the plan's owner are given each run's output, and each output has half of the limits
that the mend or the owner has for one run. A report that says the run passed, or that gives no
reason for breaking off, is left out of what is told of a failed check.

A reviewer is also told of each check that passed: its exit code, and one line of its report
where there is one.

A reviewer is given the result of each step it verifies that has one, which is that step's own
account of what it did. It need not list the step in `inputs`. A result is given once.

A reviewer run again is also shown every earlier review its step gave in the task, oldest
first, each marked as passed or failed. That holds for reviews that passed, and for those
from before a retry or a mended conflict. It is told to judge the work as it is now, to treat
an earlier finding as something to check and not as a verdict, and not to hold to a finding
where the work has moved on. An attempt gave no review, and is not shown, if it gave no answer
or no verdict that could be read, was stopped at its time, said the work cannot be done,
failed for writing outside where it may, or ended with a question.

Such a reviewer is also given, beside the file with the whole change, a second file with the
change from the commit its step's last review began at to the commit now reviewed. The file
is cut at the same size as the first. The last review is that of the last attempt that gave
one. Where the log holds no commit for it, there is no second file. The reviewer is told where
nothing changed, and where the file also holds what was merged in from the branch the task
started from. It is told to check first whether each finding of the last review is mended, to
report each one that is not among its findings, and to read the whole change once before it
passes the work. This holds for every Verify step.

A reviewer answers with a verdict, `pass` or `fail`, and sends its findings with `send_report`.
Each finding has a kind (`to fix`, `unverified`, `follow-up` or `note`), a title of at most 60
characters and a detail of any length. A longer title or another kind is refused, and a later
call replaces an earlier one. The findings are the step's result, which the author sent back is
given. A passed review with none has the result `pass`. A reviewer is not failed for sending no
report: a failed review then has for its result what the reviewer wrote as text, at most the
last 8,000 characters.

An author, a planner among them, is asked to send its report with `send_report` before it ends:
a verdict, `done`, `partly done` or `needs you`, and findings of the same kinds. Any other
verdict is refused, and a later call replaces an earlier one. The author's last message stays the
step's result, with the full account. No loop reads the verdict, and an author is not failed for
sending no report.

An author run again, on its second attempt or later, is given its own result under "Your
account last time", and is told that its last message takes the place of that one. The result
is that of its last attempt that gave an account. An attempt gave none if it gave no answer,
was stopped at its time, said the work cannot be done, or failed for writing outside where it
may. An attempt that ended with a question gave one. Where the author sent itself back and the
prompt holds that result already, it is not printed again.
