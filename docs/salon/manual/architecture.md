# Architecture

How salon is built: its projects, its processes, what it asks of a provider and what it keeps.

## Projects

Salon is written in .NET. Each project is under `src/`.

| Project | Holds |
|---|---|
| `Salon.Core` | workflows, events, task state and the rules on them. It does no input or output |
| `Salon.Engine` | the driver that runs a task, and what reads and writes a task's folder |
| `Salon.Providers.Abstractions` | what salon asks of a provider |
| `Salon.Providers.ClaudeCode`, `Salon.Providers.Codex`, `Salon.Providers.Fake` | one adapter each; the fake one follows a script |
| `Salon.SourceControl.Abstractions` | what salon asks of source control |
| `Salon.SourceControl.Git`, `Salon.SourceControl.Simulated` | git, and a repository held in memory |
| `Salon.Tools.Mcp` | serves salon's tools to an agent |
| `Salon.Eval` | the cases of `salon eval` ([evals.md](evals.md)) |
| `Salon.Host` | the server behind `salon serve` |
| `Salon.UI` | the page, in Blazor, and the feeds it reads |
| `Salon.Mock` | the made-up world of `serve --mock` ([page.md](page.md)) |
| `Salon.Cli` | the `salon` command |
| `Salon.Launcher` | the `salon` on the path, which starts the installed version in use ([installing.md](installing.md)) |

## Processes

- A task is driven by a process of its own. A lock in the task's folder lets one process drive
  a task at a time.
- A task's steps run one at a time. Work that goes side by side is several tasks, each with
  its own working copy, branch and gate, ordered by what each waits on.
- The server supervises. It starts each command on a task as a process of its own, so the task
  goes on when the server or a shell closes. [commands.md](commands.md#what-a-command-waits-for)
  says what a command waits for.
- The server reads the task folders for what it shows ([server.md](server.md)).
- The build in use continues a task, whichever build started it ([installing.md](installing.md)).

Two rules hold for state:

- A task's status is worked out from its event log. It is not stored beside the log.
- A process counts as gone only where that is certain. Salon records a process's id together with
  the time it started, so another process with the same id is not taken for it.

## Providers

Salon reaches a model only through an adapter. Each adapter is a project, `Salon.Providers.*`,
that implements `IAgentProvider` from `Salon.Providers.Abstractions` and declares itself in a
`ProviderRegistration`. The registrations that ship are listed in
`src/Salon.Cli/ProviderRegistrations.cs`, the one place the program names its adapters.
[providers.md](providers.md) says what an adapter does and how one is added.

- Where a provider cannot do what a step needs, salon refuses. It does not fall back to another
  provider or model.
- `salon.json` maps role levels to models. The `verifier` level must name a model that differs
  from the author's ([workflows.md](workflows.md)).
- Source control is behind a seam of its own. An adapter for a provider does not reach it.
- An agent cannot start agents of its own. Claude Code runs a step with none of its built-in
  tools, and Codex with its sub-agents and shell off. No step can be granted the right to
  start one.
- An agent gets no skills or plugins of the project's or the person's. Claude Code runs with
  its slash commands off and only salon's tool server. The one exception is the run that
  compresses [an author's session](#an-author-that-goes-on): that run has slash commands on, as
  `/compact` is one. Codex runs with plugins off and the user's configuration and rules ignored.

## What a step is given

An attempt starts a session of its own, with no memory of another, unless it is
[an author that goes on](#an-author-that-goes-on). Salon builds its prompt, and every provider is
given the same text:

1. salon's standing text on the step's place
2. the step's role
3. the files that `contextFiles` in `salon.json` names
4. the task's description, quoted
5. a new plan's or concept's address
6. any note on why the step runs again
7. where the step may write; for a reviewer, the change, each rename or deletion an author's
   account claims that the recorded changed paths do not bear out, the check results and earlier
   reviews
8. what else the step needs: what sent the work back, its own last account, answers, commits

In a repository with git submodules, the prompt also names which are read-only and which are
empty. Where a step's write scope reaches into a library that the task can change, its prompt
and its reviewer's name the library as writable, list the paths of the library that are
protected, and carry the files that the library's `contextFiles` names, read at the commit the
task started from. See "Git submodules" in [workflows.md](workflows.md).

An author that goes on is not given again what its session holds: items 1 to 5, how to use its
tools and send its report, and its own last account. It is given the rest as it now stands, and
then the files that differ from what its last attempt left. An author whose session salon
[compressed](#an-author-that-goes-on) is given the whole prompt, as the summary may have dropped
any part, and then the same files.

Salon's standing texts are the files under `src/Salon.Core/Texts/`.

## A compressed session

A provider may compress a long session. Salon records each time, and the task's summary counts
them by step and attempt. A Desk's `task_status` says on a step's line how many times its
session was compressed and in how many attempts, and `task_status` given a step says it on each attempt
with the size in tokens before each compression. A resumed attempt keeps its number, so both
count what came before and after the resume together. Twice or more in one attempt is friction.
`compressAt` in `salon.json`, or on a step, sets the size at which a
provider is asked to compress. A Desk whose session was compressed is given its standing text
again.

With an attempt's tokens, `UsageReported` records the size its session held at the last model
call (`SessionTokens`), how long the provider keeps what it wrote (`KeptFor`), the fresh tokens
of its first call (`FirstCallFresh`), and the tokens written to the cache to be kept five minutes
(`FiveMinuteWriteTokens`) and an hour (`HourWriteTokens`). One that the provider did not say is
left out, as all are in an older log, and is unknown, not zero. A task's state holds each step's
last size and when it was reported. Salon acts on two of these figures for
[an author that goes on](#an-author-that-goes-on): the time the session is kept, and the size that
the last attempt reported.

## An author that goes on

`authorSessions` in `salon.json` says whether an author's step that runs again goes on in its
session: `fresh`, the default, `kept`, `compressed` or `trial`. With `kept` or `compressed`, on a
provider that can go on in a session, `StepStarted` records the session's id, whether the attempt
went on, and where it did not, why. A reviewer's session is never kept.

With `trial`, each task is drawn one of the other three values, its arm, a third of tasks to each.
The first four bytes of the SHA-256 of the task's id, read as a number with the highest byte first,
are divided by three: a remainder of 0 is `fresh`, 1 `kept` and 2 `compressed`. So every author
step and attempt of a task has one arm, in every process and build, and runs as that value does.
`StepStarted` records the arm of every author attempt, in the `fresh` arm too and on a provider
that cannot go on in a session. Under any other value it records none.
[The session trial](session-trial.md) says how the arms are measured.

The session is that of the step's last attempt. It is gone on in after an attempt whose work salon
kept: one that succeeded, asked a question, or was stopped at its time with its work committed.
The next attempt begins fresh:

- after an attempt that was interrupted, stopped by a pause or stopped at the provider's limit,
  and after one that failed, gave no answer, wrote outside where it may or said the work cannot be
  done
- when the person retries the step after an escalation
- when an attempt that had gone on was sent back again, by a loop or at a gate. A question
  answered, a time-out and a conflict do not send back. Where a reply of the person is not yet in
  the plan, salon sends the author back by itself, and that does not count either
- when the time the provider said it keeps the session has passed since the attempt before ended.
  Where it said none, the session has not expired
- on another provider or model. Another effort keeps the session
- where the step's folder cannot be made again, and in the attempt after that one, as its session
  was begun in another folder

Every attempt of the step uses one folder, made from the task and the step, so that the provider
finds its session. The continued prompt names the files that differ between the commit the last
attempt left and the one this attempt begins from, less the task's own records under
`docs/salon/tasks/`, which salon commits. Where the provider no longer has the session,
salon records `StepSessionLost` and runs the attempt once more, under the same number, in a new
session with the whole prompt. The lost run is not judged and uses no attempt.

Salon removes a session that is given up for a fresh one, and all of a task's sessions when the
task is approved, rejected, declined or abandoned. A task that waits keeps them. A task reopened
for a conflict begins fresh. A removal that fails does not fail the task.

With `compressed`, salon has a session compressed before the author goes on, where all of these
hold:

- the author was sent back, by a loop or at a gate. Salon's own send-back does not count
- the last attempt reported a session size of 150,000 tokens or more. A session of unknown size
  is not compressed
- the provider can compress a session

The compression runs after `StepStarted`, in the step's folder, with a time limit of ten minutes,
and is part of the attempt. The template `keep-on-compression.md` says what the summary must keep.
Where the provider did not compress, salon records `SessionCompressionFailed` with the reason, and
the author goes on uncompressed. A refusal, a hang, an error, the provider's usage limit and a lost
session are all such failures.

The tokens of a compression count on the task. They are the difference between the session's
totals after the compression and the totals after the attempt before, which `UsageReported`
records. Where either figure is unknown, salon records what the run itself reported and marks the
usage as a lower bound (`AtLeast`). The cache that a compression writes is priced as a five-minute
one, and does not change how long the session is kept.

## The provider's usage limit

A step that meets the usage limit is not judged and does not count against a loop. The task
stops at `ProviderLimit`, and what the attempt wrote goes. Where the limit ends a turn of the
Desk, a plan's owner or a Specialist, what the turn was told of waits.

One rule says when what stopped may be tried again (`LimitRetry` in `Salon.Core`), counted from
when the stop was recorded:

- where the provider named a reset after the stop: at the reset
- where the reset it named was not after the stop: 5 minutes after the stop
- where it named none: 15 minutes after the stop

The server then resumes the task, unless it is paused, held by a fork, given up or finished.
`salon resume` resumes it at any time. No turn of a Desk, an owner or a Specialist is given
before that time, except that where no reset was named, the person saying something ends the
hold.

Claude Code words the limit's line as it likes, and Codex names no reset. A line that gives a
time of day passed at most 10 minutes ago is read as that time, and an older one as tomorrow's.
A line that gives a date, or other words, names no reset.

A task that meets the limit again on the same attempt sends the phone no further notice. Where no
reset is ahead, the task's banner and `salon status` say when salon tries again.

## Where a step may write

A step's scope is enforced by salon, whatever the provider does. A provider's own controls are a
second layer. Salon has no sandbox of the operating system, so a command that an agent's tool
runs is not held to the scope while it runs.

Before a `build`, `test`, `run_check` or `look` call runs its command, salon looks at what is
changed outside the scope. A file there that a command left and that is still as the command left
it is put back first, where the file would not end the attempt: the answer says so, and the log
records it as put back and left by a command. The call is refused where a file outside the
scope is the author's, would end the attempt, or cannot be put back. What a call's command
wrote is recorded as left by it however the call ended, also where the selection was refused as
over the limit or the command could not be run to its end.

When an attempt ends, salon looks at what changed in its working copy:

- A file outside the scope is put back as it was, and so is a file that a `build`, `test`,
  `run_check` or `look` call left and that is still as the call left it, in the scope or outside
  it. The rest of the work is kept, and the log records the files put back and which of them a command left.
  The next attempt and the reviewer are told.
- The whole attempt fails where a change reaches a protected path or changes a plan's document
  as is not allowed, where a step may write nothing, or where a file cannot be put back.
- The whole attempt also fails where a command left a file that is protected or is the plan's
  document, where the step is a reviewer's or may write nothing and a command left a file, and
  where a command changed a file that held the author's work: one the author had written, copied
  or moved to, or a committed one the author had deleted or moved away. A new file that the
  author deleted and a command made again holds no work, and is only put back. A file that git
  ignores when the attempt ends is left as it is and ends nothing, as nothing of it is committed.

[workflows.md](workflows.md) says which tools a step has, and [server.md](server.md#rights)
which rights a step can be granted.

## Sharing the machine

Claims, the queue and admission are in SAL-CN-6. The queue is a file in salon's data folder,
with no service, so a task started while no server runs still waits its turn. Commands that work
for the head of a merge queue go first (SAL-CN-6, "Heads go first"): each waiter asks while it
waits and marks its own entry. Among them, and among the rest, short commands
go first: each waiter's turn is when it asked plus four times the time its command is expected
to take, at most ten minutes, and ten minutes where it was never measured. Lowest goes first, and
ties go in the order asked. The first in that order that does not fit still holds the rest. The
file lists waiters in the order asked; whoever reads it works out the order. With nothing held,
the first in line starts whatever memory is free. A claim
decides when a command may start and sets no limit on what it then takes, so a command in
`salon.json` caps its own parallel work, as `-m` does for `dotnet`. An agent's model turns claim
nothing.

A check marked `alone` or `landing` also never runs beside another run of itself. Such runs
take turns, one at a time for each repository and check name, across all tasks on the machine.
Runs that work for the head of a merge queue have their turns before the other runs that wait,
and each of the two kinds in the order asked (SAL-CN-6, "Heads go first"). The turns are kept in
`check-turns.json` in salon's data folder, the run that has the turn written first; a waiting run
moves its own entry behind it. A turn
is held while its driver or its command lives, and a rerun of the check keeps it. A run that
waits for its turn holds no claim, has no place in the queue, and its wait does not count
against the check's time limit. An author's `run_check` call of a check marked `alone` takes the
same turns, and stops waiting after as long as a call waits in the queue. `run_check` does not
take a check marked `landing`.

Salon's server runs with the server garbage collector: the installed `salon.runtimeconfig.json`
has `System.GC.Server` true, on purpose. Ten minutes after a start, with no task running, the
two collectors on one build were read with `dotnet-counters`, as means over a minute. Workstation
(`DOTNET_gcServer=0`): generation 2 289 MB, committed 524 MB, working set 662 MB, paused 0.9% of
the time. Server: generation 2 250 MB, committed 490 MB, working set 630 MB, paused 0.4%. Processor
time was alike. Workstation saves no memory, and the difference is small enough to be chance.

A check is stopped after `checkTimeoutMinutes` in `salon.json`, 60 where it is not given.

The server's page feed keeps what lists show of every task, and no more of an ended one. A task
that has ended (merged, given up, declined, or approved with nothing to merge), and that no
process drives, holds no events, no transcript and no check output; its figures, `LatestTests`
and queued-call flag stay. The feed and a plan's readers take such a task from the task's record,
and read the log when the task is looked at or has no record yet. A change of `salon.json`
weighs the record's figures again. A refresh whose log stamp has not moved does not open its log.
Opening such a task reads its log, and the feed keeps the last four so read until their logs move
or `salon.json` changes. Opening such a task does not wait for a refresh in progress. A log that
moves, as after a retry, loses its record, and is read whole and followed like any other.

## How a task lands

`landAs` in `salon.json` says how work reaches the repository's branch, an approved task of no
plan and a plan's gate alike: `squash`, which is what it is where not given, as one commit
(SAL-CN-2, SAL-CN-10), or `merge`. Any other value makes the settings invalid. It is read when
work lands, not when it starts, so a plan under way may land one gate by a merge and the next by
a squash. A task of a plan merges into the plan's branch with either setting. The log records a
squash commit before the branch moves to it, so a landing that was cut off is recorded as merged
when it is tried again, and is not made twice.

`PlanScheduler` decides at every look which plans want a place in the
[merge queue](../concepts/SAL-CN-20-merge-queue.md) of the repository's branch, and gives up the
places nothing wants; `PlanLandings.Land` merges an approved landing only at the head. Being the
head is in no log, so it is asked again each time. A conflict recorded after an approval says that
the approval stands (`approvalStands`), and a log without it folds as before.

## Project state

What salon knows about a project is under `docs/salon/`; `docs/salon/README.md` says what each
part holds. A task's folder is `docs/salon/tasks/<task id>/` in the main checkout. It holds
`task.json`, `workflow.json`, the log `events.jsonl`, `record.json` once the task has ended,
`driver.out`, `sources/` with the whole text of each search and fetch ([server.md](server.md),
"Rights"), `looks/` with the pictures of each `look` ([workflows.md](workflows.md)), and the
records below. The files of `sources/` and `looks/` are not committed. `looks/` holds at most 200
pictures, and salon removes the oldest that no report chose to make room.

Salon removes `looks/` whole once its pictures are no longer needed:

- A task of no plan: once it is approved and merged, or has finished with nothing to merge. Its
  log records either as a merge. An approved task with no merge recorded keeps its pictures.
- A task of a plan: once a landing has landed that holds its merge. That is judged from the commit
  of the plan's branch the landing was made from, so a task merged after that commit was fixed
  keeps its pictures.
- A task declined or given up, or of a plan that is declined or set back by a rejected gate:
  seven days after.

A task that has not ended keeps them, such as one that waits, is escalated or whose merge is held.
Salon sweeps as it lets an ended task go, after a landing, and in `serve` as it starts and once a
day, across every repository it lists. It removes the folder under the task's lock and writes
nothing. Where something cannot be told, such as from a log that cannot be read or while the lock
is held, or where the folder cannot be removed, the pictures stay until a later sweep. A salon run
inside a step removes none.

- Only the driver writes a task's log. A reader may write `record.json`, under the task's lock.
  Salon removes `record.json` before it writes a line to the log. A step can change neither file.
- `record.json` holds what readers ask of an ended task, so that they need not read its log: one
  given up, or finished with no merge waiting. The driver writes it before it lets the task go,
  and a reader that finds none makes it from the log. Its tokens are unweighted, and each reader
  weighs them with its own weights. Nothing compares it with the log: one that is missing,
  unreadable or of another version counts as none. Inside a step salon writes none.
- A record is kept small. It leaves out the long words that no list, `status`, line of the Desk or
  graph shows, such as an attempt's closing words and the text of its findings, and keeps a
  description or reason only as far as a list shows it. One refresh of the task feed, or one run
  of `salon status`, reads each record once. [server.md](server.md), "How the feed reads", says
  more.
- A build from before records does not know `record.json`. Once salon is updated, restart the
  server, and do not use an older build to take an ended task further: lists and `status` would go
  on showing the task as ended until a newer build acts on it.
- `workflow.json` is the workflow as validated when the task started, with the rights of its
  steps. The task keeps it, and no agent has a tool that changes it.
- Of a task's folder only `summary.md` and `outcome.md` are committed.
- Once a task has started, salon does not delete its folder or its records, apart from
  `record.json`, which can be made again from the log, and `looks/`, as above. A start that fails
  removes the folder it had made.
- Salon's data folder holds what belongs to the machine and not to a repository
  ([server.md](server.md)).

### The task's summary and outcome

Salon writes both from the log. No agent writes them, and the same log gives the same text.

`summary.md` records the process and not the outcome. It begins with front matter: the task, its
address, workflow, plan steps, how it stopped, its times, branch, base, tokens and budget. Then
come the task's description and a table of attempts: model, result, tokens and commit. Then, where
there is something to say: stopped attempts, the texts that judged (the role and templates of each
review), rights granted, checks, tool calls, session compressions, scope violations, files put back,
loops, escalations, budget stops, updates, waits, gate decisions, what the person did, friction and
the files changed.

A stopped attempt is one that was stopped while it ran: by an abort, by the end of the driving
process, by the provider's usage limit or by a decline of the task. Each stop has a line that says
what became of it: a later run began the attempt anew, from the commit it began at, or no later
attempt came. An attempt that ran to its end and failed, as at its time, was not stopped.

`outcome.md` records the decision: accepted or declined, by whom, when, at which gate, where the
task ran, the commit and the reason. A task of a plan, which no person decided, has the outcome
of its review.

- The summary is written when the task reaches its last gate, or ends before it. At the last
  gate, and for an approved task, it is committed on the task's branch. The outcome is committed
  there too when the task is approved.
- A declined task's branch is never merged. Its summary is committed in the main checkout, where
  salon may commit (SAL-CN-2).
- A task that ends rejected keeps both files in its folder, not committed.

### Friction

Friction is what got in a task's way. Salon works it out from the log:

| Kind | Listed for |
|---|---|
| refused | a tool call salon refused |
| broke off | a tool call that failed or was stopped at its time |
| repeated | the same call 3 times with no file changed between, or 3 refusals or break-offs for one selection |
| went round | a step's 4th attempt reached by loops, send-backs and retries; an attempt run for answers, for a conflict alone or again after its time is not counted. A task has one item, naming each such step with its count in the order they reached their 4th, with the tokens of each step's 4th counted attempt and all after it |
| nothing new | a second or later attempt of an authoring step that succeeded and committed nothing, with its tokens. A failed attempt is not one, nor is one that committed, whichever files it changed |
| passed unchanged | a check that failed and then passed on the same files |
| waited | 5 minutes or more in all, waiting to start and for resources; and how long each escalation or budget stop stood |
| stopped | an escalation, a budget stop, a step or check stopped at its time, a write outside the step's scope, or a file that a `build`, `test`, `run_check` or `look` call left and salon put back |
| review finding | what a review that passed said beyond its verdict |
| compressed | an attempt whose session was compressed twice or more, listed at the second compression, with the count and the size in tokens before each where the record gives it. One compression is not listed. A resumed attempt keeps its number, and its compressions before and after the resume count together |
| said | what an agent reported with `report_friction` |

A step may report friction twice an attempt, at most 600 characters each. A summary keeps what
agents said apart from what salon counted, quoted whole. `salon friction` lists the friction of
all tasks ([commands.md](commands.md)). The Desk reads it with `list_friction`, a page at a time,
and so does a Specialist whose [grant reads friction](server.md#what-a-specialist-reads).

What a passed review leaves behind reaches whoever asked for the task. salon's report to the
Desk of a task it dispatched, once the task has ended, and what a plan's owner is told of a task
that was merged or ended unmerged, carry the `follow-up` and `unverified` findings of each review
step's last passed attempt. Other findings are not carried. They are read from the task's log, and
nothing new is stored. The report says they are text to weigh and not instructions, and that work
is to be proposed for any worth doing and the rest let lapse. Each is cut at 500 characters and all
of them together at 4000, with the number left out said. A task with none says nothing of findings,
and one whose log cannot be read says its findings are unknown. A task that waits escalated or
stopped carries none.

### Check times

Salon keeps how long each passed whole run of a check took, in `check-times.json` in its data
folder. A run is slower than usual where it took more than 1.5 times, and at least 30 seconds
more than, the median of up to 10 earlier runs, of which there must be at least 5. A run is
counted only where other work took at most a quarter of the processors while it ran. Salon reads
that on Windows. A slow run is recorded with the check's result.

## Observing Specialists

`SpecialistObservations` lasts as long as the program and is the one component that observes
Specialist definitions and activations for the loops that run in the background.

- **Offers:** the Specialists of one repository as an immutable observation, one for each data
  folder and repository. It says what was so at some time and is no authority.
- **Inputs:** the commit checked out, git's records of what commits hold, the committed
  definitions at them, `specialists.json`, marked by its length and last write, and the time.
- **State:** in memory only, the definitions last loaded for each repository and the last
  observation. A start reads the durable inputs again.
- **Effects:** none of its own. Where a mark moved it looks through `SpecialistActivations`,
  which stays the only writer of `specialists.json` and whose locked look may write a withdrawal
  and the reason that tells of it. What a look that wrote found is not kept.
- **Failures:** thrown as that look throws them, and nothing is kept of them.
- **Consumers:** the page's readings (`SpecialistPictures`) and the plan runner's rounds
  (`OwnerNews`).

Whoever acts or writes asks `SpecialistActivations` under its lock, where the inputs of a
decision are judged again.

The mark can miss a write that keeps the file's length and date. Salon dates each write at least
100 ns after the file it replaces, which tells the two apart on NTFS, ext4 and APFS. A file system
that rounds times more coarsely, an older salon writing to the same folder or a hand edit that
restores both can defeat it. So an observation is kept for a minute at most. A missed write is
seen at the first look after that: by the plan runner at its next round, and by the page at its
next reading.

## Explaining a step

`salon explain` ([commands.md](commands.md#explaining-a-step)) says why a step was there and what
it could do. `TaskArchive.Saved` reads the task's folder, `StepSelection` picks the step and
attempt, and `StepExplanation` builds the account. `salon measure`
([commands.md](commands.md#measuring-compression)) reads the same folders and picks attempts
the same way, and `CompressionMeasure` counts them. Neither command starts anything, and
`salon measure` writes nothing. Nor does `salon explain`, except for a task that a Specialist
delegated, where the configuration can be read: `TodaysWriting.Bounds` calls `SpendingLimit.Grant`,
whose `SpecialistActivations.Look` takes the lock on `specialists.json` and writes the file where a
record there has fallen behind what is committed ([commands.md](commands.md#explaining-a-step)).

It needs a readable `workflow.json` and an `events.jsonl` that records the task's start. A
`task.json` that is absent is left unknown, and the task is then found by its id only. One that is
present and unreadable is refused.

### Where each fact comes from

| Source | What it tells |
|---|---|
| `workflow.json` | the workflow's id and whether it was assembled; the step's kind, place, inputs, judged steps, checks and gate; its library step, role text, models, write scope, named territories and extra rights |
| `task.json` | the task's address, and the provider to ask about today |
| `TaskStarted` | the task's plan, the plan's territory, the Specialist that delegated it and, for today's rules, the name a grant names its workflow by |
| `TerritoryTaken` | the plan's territory that a continue ran under, and the one before; an attempt ran under the last one taken before its start, else the start's |
| `StepStarted` | an attempt's start: the commit it began from, the model and effort requested (no effort in older logs), the provider where the step is assigned one, the role and texts marks and the build |
| `RightsGranted` | the rights the start was granted beyond the baseline |
| `ToolCallStarted`, `ToolCallFinished` | a call by the tool's name, how it ended and its exit code. The finish names its start's sequence |
| `ToolCallRefused` | a refused call, by the tool's name |
| `TaskNamed`, `ChangeDescribed`, `ReportSent`, `FrictionReported`, `QuestionAsked`, `ChoicesOffered`, `FollowUpLeft`, a blocked `StepFinished` | uses of `name_task`, `describe_change`, `leave_follow_up`, `send_report`, `report_friction`, the two question tools and `cannot_do`. These are logged as events of their own, not as calls (`RecordedUse`) |
| `ModelsReported` | what the provider said ran, kept apart from the model requested |
| `ProviderVersionReported` | the version of the provider's program that a session itself reported, one for each session; none where the provider reports none |
| `FileChanged`, `ScopeViolation`, `FilesPutBack` | the paths an attempt changed, had refused or had put back |
| `GateOpened`, `GateDecided`, `GateSentBack` | what happened at a gate |

The build that started the task, which `task.json` holds, is not part of the account.

### Which starts are shown

- Without `--attempt`, the number is that of the step's last `StepStarted` in log order. A given
  number must have a start. A gate has no attempts.
- An interrupted attempt starts again under its own number. Every start under the number is shown,
  in log order.
- A start's events are those after it and before the step's next start, whatever that start's
  number, that carry this step and number. `TaskNamed` carries no step. It is counted for the
  first attempt of the first agent step, up to that attempt's finish.
- A start with no `StepFinished` is unfinished, even where a later start succeeded.
- Delivery of the request is shown where the log holds something from the provider or the agent
  after the start, or an agent's step finished successfully. Otherwise it is unknown, which is not
  a finding that nothing was sent (`Delivery`).
- A start of a step that holds no rights was granted none. Where the step holds rights and the log
  has no `RightsGranted`, the grant is unknown.

### Three kinds of answer

- **Recorded.** A fact read from the task's folder, with its file and, from the log, its event,
  sequence and attempt (`RecordedFact`).
- **Under today's rules.** What this build's rules give for the saved step and log, with the
  repository's configuration, workflow files and Specialist, and the provider, as they are now
  (`TodaysFact`, `WritingToday`, `ToolsToday`). It does not say what held then. A step's tools are
  given as eligible or undecided, never as what a start was offered. A step not yet started is
  judged on the log as it stands, with the attempt number left missing. A tool that hangs on the
  number, as `name_task` can, is then undecided.
- **Unknown.** Evidence that no record holds (`UnknownFact`): the source of the workflow, the
  protected paths, a Specialist's authority, the tools offered, where they were served, what the
  provider could do, and any field an older record lacks. An assembled workflow had no source
  file, so the command does not report its source as missing.

### Limits

- The list of workflows that carry the saved id today matches built-ins by name and repository
  files by the id they declare (`Templates.Today`). It is not how a name or path resolves. A file
  that cannot be read is left out.
- Where `salon.json` cannot be read, the protected paths are this build's built-in ones and the
  harness folders of every registered adapter (`.claude/**`, `.codex/**`). Each adapter's registration
  declares its folders; the program hands them to Core as plain data, and they are protected in
  every run, whichever provider it uses.
  Tools that only the configuration can turn on are undecided, and a delegated task's files are not
  judged.
- The list of files refused today is not the driver's whole decision. It leaves out the drafting
  task's rule of exactly one definition file, and the rules on what a change to the plan's document
  may say. That document is judged by its path only.
- The tools a start was offered, the endpoint that served them and the provider's capabilities are
  never known. A call or a use shows that one tool was used, not what else was offered.
- A refused call is never a grant, and does not show that the tool was offered
  (`Each_start_keeps_its_own_calls_and_refusals_and_a_refusal_adds_to_no_grant_or_offer`).
- Task text, prompts, call arguments, reasons for refusals and results are not printed.

### What a later change leaves alone

Recorded facts come from the task's folder. Changing or removing a workflow file, the settings or a
Specialist does not change them
(`A_source_changed_or_deleted_after_the_start_changes_only_what_follows_today`,
`A_Specialist_changed_and_then_removed_changes_only_what_follows_today`,
`Two_attempts_are_told_apart_and_a_later_change_of_settings_rewrites_neither`). Another build reads
the same records, though what it draws from them, such as whether delivery is shown, follows its
own rules.

Everything under today's rules can change with the configuration, the repository's workflow files,
the Specialist, the provider or the build. That includes eligibility, the paths refused and whether
a delegation allows the task. A delegation that is missing today was not necessarily missing then.

## Previewing a profile

`salon profile preview` ([commands.md](commands.md#previewing-a-profile)) puts a workflow as
ordinary selection gives it beside the same workflow under a profile. It writes nothing, and no
profile takes effect anywhere in salon.

### What each project does

| Project | Does |
|---|---|
| `Salon.Core` | holds the values. Reads a trial's bytes as data (`TrialDocument`), digests each declaration (`PluginDeclaration`, `ProfileDeclaration`), resolves (`ProfileResolver`), describes a selection (`SelectionDescription`) and compares (`ProfileComparison`). It reads no file |
| `Salon.Engine` | reads the one trial file (`TrialFile`). Takes a workflow through a start's binding and checks, `ConfigLoader.Bind` and `ConfigLoader.RequireAtStart`, without starting a task (`OrdinarySelection`). Puts the two sides together (`ProfilePreview`) |
| `Salon.Cli` | reads the workflow and `salon.json`, prints, and sets the exit code (`ProfileCommand`) |

### The order

1. The command reads the trial, where one is given, and resolves the profile. A profile that cannot
   be followed ends here, before the workflow and `salon.json` are read.
2. It reads the workflow and `salon.json`, once each. Both sides start from that parsed workflow and
   those settings.
3. The ordinary side is checked with the workflow's assignments intact. It never passes through the
   resolver. A refusal here ends the comparison, even where the profile would mend it
   (`A_workflow_refused_today_is_never_presented_as_a_safe_change`,
   `A_stale_assignment_fails_the_ordinary_side_even_on_the_overridden_review`).
4. A choice for a step the workflow does not have, or one that is no review, is refused. There is
   then no candidate.
5. `ProfileComparison.Apply` puts each supplied review's model in the step models of a copy and
   clears that step's assignment. The copy is bound and checked afresh. Other steps keep their
   choices and assignments. With no choice, as under the shipped `default`, no copy is made: the
   candidate is the same workflow, checked and described a second time.

### What counts as a difference

| Difference | When |
|---|---|
| model | a step's provider, model id, weight or effort differs, or the proposed model is not mapped |
| source only | the provider, id, weight and effort are the same under another configured name, origin or supplier. Every supplied step is listed, even where its model does not change |
| definition | anything else in the workflow or a step differs, apart from step models and assignments (`A_difference_outside_what_is_described_is_not_missed`) |

`ProfileComparison` finds these. The command treats a definition difference, or a difference that no
plugin supplies, as a failure: neither side is to be relied on.

### What is outside the answer

- A plan's territory and delegation. The question is about a standalone task.
- A provider other than the one `salon.json` names.
- Whether a provider is available. A start makes the providers its steps need and checks that each
  agent step has one. Preview does neither.
- The tools an attempt is offered.
- Whatever else a start can refuse for, such as the spending limit or a pause.
