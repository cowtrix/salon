# Commands

What salon's command does, by what it acts on. What each term means is in `docs/salon/concepts/`.

Where a person answers what an agent asks is the command bar's chat: a plan's choice in its owner's conversation, a planning task's question in the task's, a Desk's fork (put with its `choose` tool) in the Desk's. `salon answer` and `salon plan answer` below are the terminal's way for the others and change the same record. Neither answers a Desk's fork, which is answered on the page only. An option of a Desk's fork may open a draft. A fork's answer gives the Desk a turn, which is told it.

## Tasks

Run one workflow from the repository with a named provider.

```
salon task direct --provider codex --description "Simplify the dispatch function"
```

Use `--codex-path <executable>` if `codex` is not on the path. The same option
works with `salon eval`. The task keeps the path for later attempts.

Each adapter declares its own options, and the command line is built from the list of adapters
that `src/Salon.Cli/ProviderRegistrations.cs` holds: the flags `task` and `eval` accept, the
provider lines of their usage text, how paths are made whole, and which providers need a
description. An adapter declares its name, its options, its sign-in advice, whether a task
needs a description, and how it is made. `--script <script.json>` (the fake provider's, a file
that is always made whole), `--claude-path` and `--codex-path` (programs: a bare name is looked
up on the path, one with a directory in it is made whole) come from the fake, Claude Code and
Codex adapters.

Salon refuses:

- an unknown provider name, naming the registered providers;
- a list in which two adapters declare one option, or an adapter declares a flag salon takes
  itself (such as `--budget`), naming the option and the adapters, before any command runs;
- a program that cannot be started, with the adapter's sign-in advice added to the error: how
  to install the harness or sign in to it. The advice is part of the error's message, so it
  shows wherever that does.

For a repository that already names Claude models under `models`, add the
`providers` member from [the Codex example](codex-models.json) to `salon.json`.
Name the repository's `provider` in `salon.json`, for example `"provider": "claude-code"`.
Codex runs steps only. `roleModels` may map `desk`, `owner` and `specialist` to a model of any
provider configured under `providers`, written `provider/name`, and the turn runs on that provider;
a role with no entry runs on the repository's `provider`. A provider that holds no conversations is
refused for a turn, and the refusal names the registered providers that do.

Salon has no default provider. Where `salon.json` names none, a task started from the page,
a plan's scheduled start of a step, and a turn of the Desk, a plan owner or a Specialist are
refused with advice to add `"provider": "<name>"` and a list of the registered names. Nothing
is recorded or spent, and a refused turn keeps the person's message. `salon profile preview`
and `salon explain` say the same. These carry their own provider and still run: `salon task
<workflow> --provider <name>`, `--default-provider <name>`, `salon eval --provider <name>`,
and the resumption of an earlier task, which reads its provider from its own `task.json`.

For projects that choose agents by role, see [model selection](workflows.md#which-model-runs-a-step).
Task evals still compare a single provider. For a catalogue without the
original levels, supply the levels the cases use, for example
`--model strong=sol --model verifier=sol-6.1`.

Tasks and evals use the chosen provider's whole `providers.<name>.models` map.
Only a provider without a map uses the top-level `models`. Include every level
the workflow uses. For `direct`, give `strong` and `verifier` different ids.
A task keeps the ids it started with when it resumes. For a probe, `--model`
takes a level from the chosen map or a concrete id.

A task is refused at its start where a model id it would use belongs, by its prefix, to another
registered provider than the one that would run it. The message names the id and both providers:
`claude-opus-4` on `codex` is refused, because Claude Code claims the prefix `claude-`. The
provider is not called and nothing is recorded or spent. The match ignores case.

A task is refused at its start in the same way where a model's effort, from its entry in
`salon.json` or a `stepModels` value, is one that the provider does not take. The message names
the provider, the model and the effort. A model with no effort is never refused for effort.

The example includes extra levels for trying Terra and Astra in evals.
The [trial weights](../plans/codex_adapter_plan.md) are estimates.
SAL-CN-4 explains how the same weights apply across providers.

For a task with more than one provider, use `--default-provider claude-code`
in place of `--provider claude-code`. The former chooses the provider for
unqualified names. The latter pins the whole task and refuses a step that
requires another provider. The page uses the repository's `provider`, and is refused where there is none.
Give each executable its own option, such as `--codex-path` and `--claude-path`.
On resumption salon uses the original providers, executable paths and model ids.

A Specialist's [dispatch](server.md#a-specialists-tasks) starts its task with this command:

```
salon task <workflow> ... --specialist <name> --task-id <id> [--new-address CN]
```

The task is held to the Specialist's grant and spending bounds, and waits for a person at its
last gate. A refused start says why, makes no task and gives no address. `--new-address CN` asks
for a concept's address, for a task that writes a new concept.

With `--specialist`, giving a `--task-id` again starts over where the earlier start was cut off
before its log recorded that the task started. It gets a new `TK` number and the same concept
address. Where the log records the start, `salon task` refuses the id, and `salon resume <task-id>`
continues the task from its log.

`salon task`, and so a dispatch, is refused while a pause holds the new task: of the
repository, of its plan or of the Specialist dispatching it. The refusal names what is paused.

`salon pause <target>`, `salon resume <target>` and `salon abort <target>` take as `<target>`:

- a task's id or address;
- a plan's address;
- a Specialist's name;
- `repository`, the one you are in;
- `desk`, that repository's Desk;
- `owner <plan address>`, a plan's owner.

A target that names nothing, a finished task, a plan that is not approved, is finished or is
declined, and a word that names two things, such as a Specialist called `desk`, are refused. So is
any of these commands while `pauses.json` cannot be read.

`pause` records the pause, so that nothing new starts under it, then records as paused each task
under it that no process is driving though it should be running. A task being driven stops at its
next safe point, and the command names it. A step under way runs to its end, save a check step,
as below, and that an agent
whose `build`, `test`, `run_check` or `look` waits for the machine, or for a check's turn, is
stopped: the wait is given up, a command already running finishes first, what an author wrote is
committed with ` (paused)`, and the attempt runs again under the same number after the resume. A
check step lets the check that is running finish, its second run with it, and starts no other:
a wait for the machine or for a check's turn is given up, and with a check, or a run on the base
commit, left to do, the attempt runs again under the same number after the resume, keeping the
results it had (see [workflows](workflows.md#what-a-run-keeps-over-a-restart)). The checks of a
held plan's branch and landing stop the same way, and are run after the resume (see the same
part). A task that waits on you is left as it is. One that
cannot be recorded, as where its plan's log cannot be read, is named, and the others are still
seen to. So is a task whose own log cannot be read, by `pause repository` and `resume repository`
only, since its plan and Specialist are not known. Pausing the Desk or an owner touches no task.

`resume` is refused while something above the target is paused, and then lifts nothing. Otherwise
it lifts the target's own pause and no other, and starts a process of its own for each task under
it that is paused or stalled and that nothing else holds. A task paused by itself stays paused,
and a stalled task that waits on you stays stalled. Each task is held to the usual budget and
limits; one that cannot be resumed is named, and the others go on. Pausing and resuming a
Specialist on the page does the same. A Specialist, like a plan, may be paused or resumed again,
and its tasks are then gone through again, so that one that could not be started is tried once
more. Where the target cannot be looked up, `resume` gives the reason, as `pause` does.

`abort` is a pause that does not wait. It records the pause first, then ends the process driving
each task under the target and the process giving a turn to each agent under it, with everything
those started: for a repository its Desk, its plans' owners and its Specialists; for a plan its
owner; for a Specialist itself. `desk` and `owner <plan address>` end only that agent's turn. A
task started by an ended turn goes on unless it is itself under the target, and the server and the
command itself are never ended. Checks of a plan's branch or landing running under an aborted plan
or repository are cancelled, also ones just beginning, record nothing and run again after the
resume. A cut task shows
Paused; after `resume` its step runs again from where it began, and what it had not committed is
lost. It counts nothing against a loop's limit. A cut turn is not a failed one: it is given again
with what it was told. A process that cannot be ended, also one that salon may not open, is
named, the command fails and the pause stays; aborting again tries again. Once the process driving
a task or giving a turn is gone, the task or turn is recorded as cut, though something it started
runs on. What runs on is remembered with its start time, so that each further abort tries to end
it, and names it and fails while it runs. One whose start time the system does not say is named in
the same way but never ended later, as a new process of its id could not be told from it.

`abort repository`, and `abort` of the task itself, name a task whose own log cannot be read, end
its driver, and fail, as the task cannot be recorded as paused. An abort of a plan or a Specialist
cannot tell whether such a task is its own, and leaves its driver running.

What runs on is kept in `abort.left`, in the folder of the task or the conversation. A damaged one
keeps nothing from being ended. The abort renames it to `abort.left.damaged` (`-2` and so on where
that is taken), names both files and fails, as what it named may still be running; a later abort
no longer looks at it. One that cannot be read for another reason, such as access to it, stays
where it is, is named, and fails each abort until it can be read.

A paused task stops before its next agent step or check step, shows Paused and keeps its branch
and worktree. `salon resume <task-id>` lifts the task's own pause and drives it on; where its
plan, the repository or its Specialist is paused, it is refused and says which. Only your resume
of that task lifts its own pause: a resume by the server, by a Specialist's dispatch or of
something above the task does not (salon gives those `--keep-pause`). A send back or retry that the server makes from a Desk's
draft also takes `--subject <text> --draft <id>`, and `--edited` where the person changed the text:
internal options, not for the person. The landing's send back takes the same options:
`salon plan decide <plan> revise --reason <text> --subject <text> --draft <id> [--edited]`. The command is refused where the gate,
escalation or landing that waits is not the one the subject names, or where its log holds the draft's id.
The server also passes `--subject` alone, saying what the page showed, for an approval, a decline
or a send back of a task's gate. The command is refused where another gate waits. A command you
type names no gate and is taken for the one that waits. A gate's
approval still merges; a task of no plan waits for the head of its
[merge queue](../concepts/SAL-CN-20-merge-queue.md) first, which the pause does not end, and
`salon resume <task-id>` of it then lifts its pause and leaves the process that drives it to go
on. A retry, a send back, an answer or an added budget is recorded, and the
next step runs after the resume. A paused task can be declined, and must be before it is
archived.

A task that a fork holds also shows Paused, or stays at its gate. `salon status` says "Held by"
with each fork's address, and why no turn is coming where an answered fork still holds it.
`salon resume <task-id>` of it says the same, resumes nothing and lifts no pause. `salon decide`
and `salon plan decide` refuse to approve a held gate or landing and name the fork. The server
resumes a task that forks alone paused once no fork holds it.

`salon status` calls a repository, plan or task that a pause holds Paused, or Pausing while its
work still runs to its safe point, as the page does, and says what holds it: `its own pause`,
`held by` each paused parent, or both. A held repository has a line of its own, and a held task is
not called Stalled. A task at a gate, escalated or asking, and a plan with something for you, still
say what waits, with the pause after it, and stay under `Waiting on you`. A turn counts as running
only while a process gives it: one whose process has ended leaves what is held Paused. Where
`pauses.json`, `specialists.json`, or whether an agent is taking a turn, cannot be read,
`salon status` prints what it can, writes the reason to the error output and fails.

A plan or task with nothing at work does not read as running: its line says `Waiting` and what
it waits on, as `Waiting: a free place`. A plan whose owner is taking a turn is running: its
line says no wait, and still says what the plan stopped on and what starts next.

Where a task waiting at its gate leaves a [follow-up](../concepts/SAL-CN-21-follow-up.md),
`salon status` names its title after the gate, `salon status <task>` shows it whole, and a command
that stops at the gate prints it.

`salon status` also shows each [merge queue](../concepts/SAL-CN-20-merge-queue.md) of the
repository in which something waits, under `Merge queue into <branch>`: the tasks and plans in it
by address, numbered by place, the head marked with what it is doing where its own state tells. A
task or plan behind the head reads `Waiting: a turn to merge` with the branch and its place, and
waits on nobody: it is under `Under way`. A queue of one is not shown, and a place whose process has gone
is left out. Where the queues cannot be read, `salon status` writes the reason to the error output
and fails.

In a listed repository `salon status` also shows the Desk's proposals. One that is open, or held,
is under `Waiting on you` with its address and name, and a held one says what holds it. One that is
approved, waits on other work or a fork and is not held is under `Under way` with what it waits
on. One that is open and that a [fork holds](server.md#the-desk) says `held by` the fork's
address, and an approved one names the fork among what it waits on; once the fork is answered,
the address is followed by that the agent has still to act on the answer, and why no turn is
coming where salon knows. `salon status <proposal>` gives the whole proposal, as the page previews it and with what it
reshapes: its state, workflow or assembled steps, rights, budget, what it waits on, the Desk's
reason and the description.

`salon decide <proposal> approve|decline|start-now|drop-wait` answers it, as the page does, and
needs no server. It is the person's: it is refused inside a task's step. It runs in the shell you
type it in, so `--wait` changes nothing, and it takes the repository from the list
(`salon repos add`). An approval or a start prints the proposal's name, the task started, its
workflow and budget, and what it mends, builds, rewrites or reshapes. An approval that must wait prints
the same without a task, says what it waits on, a fork by its address, and, where no server runs,
that it starts only once one does. `start-now` is refused for a proposal that a fork holds, and
names the fork; `decline` and `drop-wait` work on it. A Desk's question and a Specialist's proposal are answered on the page. Where
the Desk's fork holds work and its turn cannot be given at once, the server gives it when it can. A refusal
goes to the error output and exits with a setup failure.

```
salon decide <task-id> approve|decline [--reason <text>]      at a gate
salon decide <task-id> revise --reason <text> [--to <step>]   at a gate: send the work back with a note
salon decide <task-id> revise --reason <text>                 a task merged into its plan's branch: gives the plan's owner the note
salon decide <proposal> approve [--description-file <file>]   a Desk's proposal: start its task, with a changed text if given
salon decide <proposal> decline [--reason <text>]             a Desk's proposal: turn it down
salon decide <proposal> start-now|drop-wait                   a proposal that waits: start it now, or end the wait
salon retry <task-id> [--note <text>]                         after an escalation: run the failed work again, from its author where a review or check failed it
salon budget <task-id> <tokens>                               adds to an open task's budget; after a stop at it, the task goes on
salon update <task-id>                                        after an escalation: brings the task up to date with its plan's branch, or the repository's
salon decline <task-id> [--reason <text>] [--yes]             declines a task that waits or runs: ends it; one that runs only with --yes, else it says what it would stop and exits 6
salon pause <target>                                          holds what the target names (below)
salon resume <target>                                         lifts that pause; given a task: a paused task, a task nothing is driving, or one stopped at the limit
salon abort <target>                                          pauses it and ends what runs under it now (below)
salon merge <task-id>                                         an approved task whose branch was not merged
salon answer <task-id> <question> <text>                      a planning task's question, by its number: answers it, or follows it up
salon answer <task-id> <question> --option <letter> [<text>]  takes an option of choices not yet answered
salon answer <task-id> <question> --withdraw                  withdraws an open question
salon allow <tokens>                                          lets this repository spend more than its limit, this period only
```

`salon budget` adds weighted tokens to a task's budget in any state in which the task is open:
under way, waiting to start, at a gate, escalated, waiting on answers, paused, or stopped at a
limit or at its plan's budget. After a stop at the task's own budget, or at twice its step's
estimate, the task goes on. Otherwise only the budget changes: nothing is resumed, approved or
started. Where a task has both bounds, the amount goes to the one shown: the one that stopped it,
or else the lower. While a process holds the task, one waiting to start included, the raise is
kept in the task's folder, the command says so, and that process records it before the task next
checks its budget. A raise already kept counts when the next is judged. It is refused for a task
with no budget, one that has ended or was declined, an amount of zero or less, and one that leaves
the budget at or below what is used. A plan's owner and the Desk still add only to a task stopped
at its own budget that no process holds (salon gives theirs `--stopped`, an internal option).

`salon merge` lands a task of no plan as one commit (SAL-CN-2). Where an earlier squash reached
the branch but was not recorded as merged, it records it and makes no other. Where the branch was
merged or squashed by hand and holds the task's work, it records the task as merged and makes no
commit. With `"landAs": "merge"` in `salon.json`, it merges the task's branch instead; where that
was merged by hand already, it records the task as merged and makes no commit.

`salon plan decide <address> approve` lands a gate as one commit on the repository's branch, with
no merge commit. The plan's branch keeps its history through a join commit, and the stretch landed
is tagged `salon/landed/<plan branch>` (SAL-CN-10). `salon plan done`, `salon plan drop` and
`salon plan finish` move a checked-out branch up and never merge into it. With
`"landAs": "merge"`, a gate's landing is merged instead, and so is what those three commands
write.

`salon friction` lists what got in the way of this repository's tasks, newest first, as their
logs on this machine show it ([friction](architecture.md#friction)). `salon eval` is in
[evals.md](evals.md).

## Starting at logon

```
salon serve --at-logon on    from the next logon, Windows starts the installed salon serve, with no window
salon serve --at-logon off   removes that
```

These are the person's and work from any folder. Neither starts or stops a server that runs
now. What it does at logon is in [server.md](server.md#starting-at-logon).

- The entry is the value `salon` under the logged-on user's `Run` key,
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, so no administrator is asked. It runs
  `conhost.exe --headless` with the launcher's full path and `serve`: `salon` need not be on
  your path.
- `on` is refused for a build of the source tree, elsewhere than Windows, where no launcher is
  installed, and where a value `salon` runs something else. A refusal writes nothing. Given
  again, it leaves one entry.
- `off` is refused for a build of the source tree and elsewhere than Windows. It removes only
  an entry that starts this salon's launcher, and says so where there is none.

## Reach from away

```
salon reach on https://<host name>   turns reach on for that address; takes effect when the server next starts
salon reach off                      turns it off at once
salon reach pair                     shows a one-time code that pairs one device
salon reach devices                  the devices that are signed in: id, when paired, when last used
salon reach forget <device>          signs out at once the device with that id
```

These are the person's, work from any folder and keep what they know in salon's data folder. The
setup is in [server.md](server.md#reach-from-away).

- `on` takes `https://` and a host name, and keeps the name in lower case. A slash or a dot after
  the name is dropped. It refuses `http` or no `https://`, a user name, a port, a path, a query or
  fragment, `localhost` and names under it, an IP address, and anything else that is not a host
  name of letters a to z, digits, hyphens and dots. It prints the `tailscale serve` command that
  points the address at port 5142 on this machine, and says to start the server again.
- `off` refuses nothing. It ends a live code and keeps the paired devices.
- `pair` is refused while reach is off. A new code replaces a live one.
- `devices` prints nothing where no device is signed in.
- `forget` refuses an id that no signed-in device has.

All five are refused, naming the file, where `reach.json` cannot be read.

## The repository that reads feedback

```
salon feedback take <key or path>   names the one listed repository whose agents read feedback
salon feedback take none            takes the name away
```

These are the person's, work from any folder and keep what they know in salon's data folder. At
most one repository on the machine is named, and none until then, so that
[feedback](../concepts/SAL-CN-19-feedback.md) is read by no agent. Once one is named, its Desk
reads it, and so does a Specialist of it whose accepted grant reads `feedback`.

- `take` takes a key or a path as `salon repos remove` does, replaces a name given before and
  prints the repository it named. It refuses a repository that is not on the list, and leaves the
  earlier name.
- `take none` also succeeds where none was named. `none` is always the word: a folder or a key
  called so is named by its path.
- Taking a repository off the list with `salon repos remove` leaves the name as it is. The name
  holds the key and the path, so another folder that is given the key reads nothing. Name again a
  repository that an earlier build named.

Where none is named, the page's feedback dialog says **Stays on this machine**.

## Explaining a step

```
salon explain <task-id> <step-id> [--attempt <number>] [--role]
```

It says why a task's step was there and what it could do. It takes the task's id or its address.
Without `--attempt` it shows the attempt the log started last. It starts no provider, check,
server or working copy. It writes nothing, with one exception: for a task that a Specialist
delegated it looks at the Specialist, which takes the lock on the machine's record of Specialists
and brings that record up to date.

The output begins with the step's purpose: what kind of step it is, its place in the workflow,
what it judges or checks, and for a gate who decides. Then come three parts:

- **Recorded**: what the task's `workflow.json` and `events.jsonl` hold, each fact with its source.
  Every start of the attempt is shown in log order, with the calls, refusals and changed files
  of that start. A start with no finish is marked unfinished.
  A start says the effort it asked its provider for and where it was chosen, a task's `stepModels`
  or the model entry, or that it asked for none and the provider's default stood. A start logged
  before efforts were recorded reads as the provider's default.
- **Under today's rules**: what this build and this repository's settings say now, each with what
  it came from. It does not say what held when the step ran. The list of files refused today is
  not the driver's whole decision, and it says where it leaves something out.
- **Unknown**: what no record holds, and what could not be read today.

`--role` adds the role text saved with the step. Where the step saved none, it says the role is
unavailable. Task text, prompts, call arguments, reasons for refusals, results, environment values
and credentials are never printed.

When `salon.json` cannot be read, the saved facts are still shown. The protected paths are then
this build's own, and the tools that only the settings can turn on are shown as undecided.

```
salon explain 20261219-0441-reviewed review
salon explain SAL-TK-12 implement --attempt 1
salon explain SAL-TK-12 implement --role
```

| It refuses | Why |
|---|---|
| a task that is not found | no task has that id or address. A task with no `task.json` is found by its id only |
| a step | the workflow has no step of that id |
| `--attempt 0` or less | attempts are numbered from 1 |
| an attempt with no start | the log holds no start of that attempt |
| `--attempt` on a gate | a gate has openings and decisions, not attempts |
| a record it cannot read | `workflow.json` or `events.jsonl` is missing or broken. The message names the task and the file |

A refusal ends with exit code 4. An option it does not know ends with exit code 1.

## Measuring compression

```
salon measure [--since <date>] [--until <date>] [--build <id>]...
```

It counts how the first implement attempt of each `reviewed` task read and changed files, and
how that goes with a compressed session. It reads this repository's task folders, as `salon
explain` does. It starts no provider, check, server or working copy, takes no lock and writes
nothing. The figures show association. They do not show that one thing causes another.

The output gives the dates, the builds, what is left out, the missing evidence, then the figures
for each build and for the builds together, and last the definitions it used. A figure is given
with the number of attempts and of characters behind it. A share with nothing to divide by is
`n/a`. The figures are given for all attempts, for compressed and for not compressed attempts,
and for each size band.

- **Sample:** the first implement attempt of each task whose workflow is `reviewed`. A task of
  another workflow, or with no implement attempt, is not in it. An attempt that was restarted is
  counted once.
- **Compressed:** the attempt's log holds a session compression.
- **Read file:** a distinct path of a successful read by `read_file` that gave text. A refused
  read and a picture are not counted. A path read twice is one read file and two reads.
- **Whole-file share:** the characters of reads of a part or of `whole`, over all characters
  read as text. Both are summed over the attempts before they are divided, so a large attempt
  weighs more than a small one. Reads by line range, `after` anchor or `offset` are passages.
  The log records the size of a read as "Gave N characters."
- **Rereading:** of the characters read after an attempt's first compression, those of a path
  that the attempt read before it. Only compressed attempts count. A path read again need not
  be the same passage.
- **Changed file:** a distinct path the log records as changed.
- **Named in the brief:** the file's path from the repository's root, with forward slashes,
  appears in the task's description. For a plan step's task the description holds the step's
  line. A bare file name does not count, nor does a path inside a longer one.
- **Size bands:** by the number of changed files: none, 1 to 2, 3 to 5, and 6 or more. A set of
  fewer than 20 attempts is marked as weak evidence.
- **Builds:** the figures group attempts by the build the log records when the attempt started,
  and not by a date or by the build that runs the command. Each `--build` selects one exact
  recorded build. With one or more, each build is printed, then their totals together. With
  none, every build is printed. An attempt with no recorded build, one whose recorded build
  holds a space or control character, and one whose starts record different builds are listed
  apart and left out of every figure. So is an attempt that never finished.
- **Dates:** `--since` is inclusive and `--until` is exclusive. A date is read as UTC. They
  bound which attempts are searched, by when the task's first implement attempt started. The
  output says so.
- **Missing evidence:** an attempt, by task id, with a read whose result has no recorded size.
  Its characters are left out of every share and per-attempt figure, and it is counted by
  reads. A read path as long as the log keeps may have been cut: where it matches no brief and
  no changed file, the attempt is listed too. A task whose records cannot be read is listed.
- **Overviews:** file overviews are not recorded, so their consumption is printed as
  "unrecorded".

```
salon measure --since 2026-12-18 --until 2027-01-01
salon measure --build 0.9.2 --build 0.9.3
```

| It refuses | Why |
|---|---|
| a date it cannot read | `--since` and `--until` take a date such as `2026-12-18` |
| `--until` not after `--since` | the range would be empty |
| an option with no value, or one it does not know | it names the option |

A refusal ends with exit code 1.

## Measuring repeat attempts

```
salon measure --attempts [--since <date>] [--until <date>] [--build <id>]...
          [--cache-read-share <number>] [--cache-write-share <number>]
          [--cache-hour-write-share <number>] [--output-share <number>]
```

It counts what the first and the repeat attempts of implementer steps took, so that the cost of
sending an author back can be seen. It reads this repository's task folders and the weights in
`salon.json`. It starts no provider or server, takes no lock and writes nothing.

The output gives the dates, the builds, the shares, and what is left out. Then, for first and
for repeat attempts apart, it gives: their number, the builds their starts record, the median
fresh input tokens, tool calls, minutes and session size, and the cost in total and as a median.
For first attempts it gives the share of read files that an earlier step had read. For repeats it
gives how many began within an hour of the attempt before, and how many followed a session at or
over 50,000, 75,000, 100,000 and 150,000 tokens. Then come the share of weighted tokens that
repeats took, [the trial arms](#the-trial-arms) and the definitions. Each figure is given with the
number of attempts behind it. A median of nothing is `unknown`, and a share with nothing to divide
by is `n/a`.

- **Implementer:** an author step titled `Implementer`, or taken from the step `implement` or
  `implement-contained`. A step of an older workflow with neither a title nor such a source
  counts where its id is `implement`. Every workflow is counted.
- **First and repeat:** a first attempt is number 1. A repeat is any higher number, whatever
  sent the step back. A restarted attempt is one attempt. An attempt that never finished is
  listed and is in no figure.
- **Tokens, tool calls and minutes:** summed over all starts of an attempt. The minutes of a
  start run to its finish, or else to its last event. The pause between starts is not counted.
  Tool calls are the calls of salon's tools that the log records.
- **Fresh input tokens:** input less cached, what was written to the cache included.
- **Cost:** in fresh input tokens. A fresh input token counts 1, a cache write 1.25 for five
  minutes or 2 for an hour, a cache read 0.05 and an output token 5. The four options set the
  last four. Each model's figure is then weighted as budgets weigh it. Where a log gives no
  count of writes, those tokens count as fresh input and the cost is marked as too low. It is
  also marked where the use is recorded as a lower bound.
- **Weighted tokens:** as budgets count them: no cache reads, output as input, times the
  model's weight.
- **Session size:** the last size the attempt records. It is unknown where the session was
  compressed after it.
- **Attempt before ended at a size or over:** of the repeats whose attempt before has a known
  size. That number is printed. A repeat counts here even where its own use was not recorded.
- **Within an hour:** from the finish of the attempt before to the repeat's first start. It is
  unknown where the log holds no such finish.
- **Read files an earlier step had read:** distinct paths a first attempt read as text, summed
  over the attempts, and of those the ones that another step of the task had read before the
  attempt started. First attempts with no earlier agent step are left out and counted.
- **No recorded usage:** the attempt is counted as an attempt, and is in no median, cost,
  weighted share or file share.
- **Builds:** with no `--build`, all attempts are counted together, those with no recorded
  build or mixed builds among them. With one or more, each build is printed, then their totals
  together, and only attempts of one known build are counted. The others are listed.
- **Dates:** `--since` is inclusive and `--until` is exclusive. A date is read as UTC. They
  choose attempts by their first start. The attempt before is found also outside the range.

### The trial arms

The figures of [the session trial](session-trial.md) are given for the `fresh`, `kept` and
`compressed` arms apart. An attempt is in the arm that its start records, also where it began
fresh. The measure never draws an arm again. An attempt that records none is in no arm, and the
number of those is printed. Where no attempt records one, the output says only that. For each arm
it gives its finished attempts and their builds, and then:

- **Sent-back attempts:** those sent back by a loop or at a gate since the attempt before, and
  how many of them have a recorded usage. Salon's own send-back, an answered question, a time-out,
  a retry and a conflict send nothing back.
- **Went on in a session:** the sent-back attempts that did, and did not lose the session.
- **Over the line:** the sent-back attempts whose attempt before ended at 150,000 tokens or more.
  They are counted in every arm. Those whose attempt before has no known size are counted apart.
- **Cost and weighted tokens:** of the sent-back attempts, counted as above, in total and as a
  median.
- **Compression calls:** those salon asked for in the sent-back attempts. A provider's own
  compression is none. The tokens of a call are in the cost and its time is in the minutes.
- **Median minutes:** of the sent-back attempts.
- **Next review passed:** for a sent-back attempt, the first review of the step that gave a
  verdict after the attempt and before the step's next one. An attempt with none, such as one a
  check sent back, is left out of the share, and the number of those is printed.
- **Steps that reached their loop's limit:** of the steps of the arm's attempts, those whose task
  escalated because a loop back to the step was used up. A step is counted once.
- **Findings with a title of the review before:** over all the arm's attempts, the findings of
  each review whose step's attempt before sent a report, and those of them with a title of that
  report. A finding given again in other words is missed, so repeats are undercounted.

```
salon measure --attempts --since 2026-12-18
salon measure --attempts --build 0.9.3 --cache-read-share 0.1
```

| It refuses | Why |
|---|---|
| `--turns` with `--attempts` | one measures conversations, the other tasks |
| a share option without `--attempts` | it prices the cost of attempts |
| a share that is no number, or is below zero | a number is written with a point, such as `1.25` |

It also refuses what "Measuring compression" refuses. A refusal ends with exit code 1.

## Measuring turns

```
salon measure --turns [--since <date>] [--until <date>]
```

It counts what turns of this repository's conversations cost, and above all turns after a long
break. It reads the logs of the Desk, of each plan's owner and of each Specialist in salon's data
folder, and the weights in `salon.json`. It may be run from a worktree: the repository is found by
its main checkout. It starts no provider or server, takes no lock and writes nothing. It counts
only what the logs already hold, so it says nothing of what a turn or an older build did not
record.

The output gives the dates and the conversations left out. Then it gives the figures for owners,
for each plan's owner, for the Desk and for Specialists: turns, fresh and weighted tokens, turns
after a break, the fresh tokens in them, the old session read again, the turns after a break
that were told of nothing that asked for anything, and the sessions given up for age. For each
provider it counts turns by length of break (under 5, 5 to 15, 15 to 60 and over 60 minutes), and
how many of each reached 80% of the earlier session. Under each length it gives the first call's
fresh tokens beside the earlier session's size, or says that they are unknown. Next it splits all fresh tokens, gives the size of a compressed session, estimates the saving, and prints the definitions
it used. A figure that cannot be known is printed as `unknown`, and not as zero.

- **Fresh tokens:** input less cached, output left out. **Weighted tokens:** fresh and output,
  times the model's weight in `salon.json`.
- **Began a session:** the turn's start is marked as beginning one, whatever ended the session
  before.
- **Break:** from the end of the last turn of the same session to the turn's start. A turn that
  began a session has none.
- **After a break:** the turn began over an hour after that end, and its fresh tokens came to 80%
  or more of the session's size before it.
- **Size before:** the last size above zero the log records in the session before the turn. A
  size from before a compression does not count.
- **Cannot be judged:** over an hour, with no known size or no recorded usage. Such turns are
  counted apart, and not as below 80%.
- **Old session read again:** of a turn after a break, the smaller of its fresh tokens and the
  earlier session's size.
- **Given up for age:** a session salon ended as large and no longer kept by the provider, counted
  by when it ended. A session the provider lost, or one left for another provider, is not one. The
  turn that followed began a session.
- **First call:** the fresh tokens of a turn's first model call, input and written to the cache.
  It is summed beside the size before, over the turns that record both. A turn that began a
  session has no size before.
- **No recorded usage:** the turn is counted as a turn, and is in no median and no sum.
- **Size of a compressed session:** the size a turn records after it compressed its session. It
  is given as a median for owners and for the Desk apart, with the number of turns behind it. A
  turn that records no size after its compression is not counted.
- **Split:** each turn is in one place: after a break, else began a session, else compressed,
  else the rest. The rest is shown by cause and by length of break, with output tokens and tool
  calls. The cause is the one salon recorded, else whether the turn was told of the person's words
  or of salon's lines only.
- **Tool calls:** every call the log records in the turn, of the harness's own tools and of
  salon's.
- **Told only of a merge, an expected cost passed or an unchanged check:** every line the turn was
  told of is salon's telling of one.
- **Estimate:** the median fresh tokens of turns after a break, less the median of turns that
  began a session, times the turns after a break. It is given for owners, the Desk and Specialists
  apart, with the number of turns behind each median. It is an estimate and no measured saving. It
  is printed as it comes out, below zero too. The median of an even number is the mean of the
  middle two. It is `n/a` where a median has no turns.
- **Dates:** `--since` is inclusive and `--until` is exclusive. A date is read as UTC. They choose
  turns by when each began. Each log is still read whole, so a turn knows the session before it.

Two limits on what the log can show. Several model calls in one turn add up, so a long turn can
reach 80% without the session having been read again. And a turn that was cut off is ended in the
log only when salon next looks at the conversation, so the break after it reads short.

A part of the output, for one plan's owner:

```
== Owner of SAL-PL-4 ==
Turns: 12. No recorded usage: 1, in no sum.
Fresh tokens: 410000. Weighted tokens: 455000.
Turns after a break: 3. Over an hour and cannot be judged: 1.
Fresh tokens in turns after a break: 270000.
Old session read again: 240000.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 1.
```

A conversation whose log cannot be read to its end is listed by name and is in no figure.

| It refuses | Why |
|---|---|
| `--build` with `--turns` | a build selects builds of tasks, and `--turns` measures conversations |
| a repository that is not on this machine's list | salon keeps no conversations of it; `salon repos add` lists it |
| a bad date or option | as for `salon measure` above |

A refusal ends with exit code 1.

## Previewing a profile

```
salon profile preview <workflow>
salon profile preview <workflow> --file trial.json --profile second
```

It asks what would change if a different model judged a step. `<workflow>` is a built-in name or
a workflow file, as for `salon task`. The first form compares ordinary selection with the shipped
`default` profile, which changes nothing, and needs no file. The second runs a trial: it reads one
local file, such as this one. Here `other` stands for a configured model name that differs from
the usual reviewer and the author.

```json
{
  "version": 1,
  "plugins": [
    { "id": "alternative", "revision": "1", "requires": [],
      "review": { "step": "review", "model": "other" } }
  ],
  "profiles": [
    { "id": "second", "parent": "default", "enable": ["alternative"] }
  ]
}
```

`version` is 1 and every field shown is required. `plugins` and `profiles` may be empty. Ids are a
letter, then letters, digits, `_` or `-`. A profile has one parent, `default` or another profile,
and `default` cannot be redefined. A UTF-8 byte order mark at the start of the file is skipped.
Paths are resolved from the folder the command runs in.

The output gives:

- the workflow and its source;
- the steps in workflow order, with each agent step's provider, model, weight and effort (where
  one is set) and where the model was chosen, and beneath a changed step what a plugin proposes;
- whether the two sides agree;
- for each change, the author the step judges and its model, the old and the new model, and the
  chain from the profile to the plugin that supplies it. The same provider, model and weight under
  another name or supplier is a change of source only;
- the checks, write scopes, rights and gates, which no profile changes;
- each declaration involved, with its source, revision and digest.

A weight describes a relative charge. How many tokens a step uses is unknown, and a choice asks for
no extra turn or access.

It only reads: the trial file, the workflow and `salon.json`. It makes no provider, runs no check,
starts no server, and creates no task, approval or working copy. **No profile takes effect**, and
the next task is chosen as before. It asks about a task of no plan, started with the provider that
`salon.json` names. A task started with another provider can select differently. A plan's
territory, delegation and whether a provider is available now are outside the answer.

It refuses, and names the side and the sources:

- `--file` or `--profile` without the other, a repeated option or an unknown one;
- a workflow or trial file that is missing or cannot be read as one. What the file holds is not
  repeated: the file, and the JSON path or the line where known, are named;
- a profile that cannot be followed: a missing profile or plugin, or a cycle;
- two plugins that supply one step. Both are named with the chain to each; select a profile that
  enables only one of them;
- the ordinary side, where the workflow would be refused as it stands today;
- the proposed side, where a plugin names a step that is no review or a model that is not mapped,
  or puts a review on its author's model;
- two sides that differ where no plugin asks for it.

| Exit code | Means |
|---|---|
| 0 | a valid comparison, whether the sides agree or a plugin changes a step |
| 1 | the command is not valid, or the workflow or trial file is missing or cannot be read as one |
| 4 | the profile or a side of the comparison is refused, or salon could not be set up: no repository, or no readable `salon.json` |

## Inside a task's step

Salon sets `SALON_STEP` for every check and tool command it runs for a task, and for every process
its agents start. Where it is set, only these commands run:

- what only reads: `validate`, `status`, `friction`, `measure`, `profile preview`, `version`,
  `plan check`, `plan show`, `followup list`, `repos` with no more words, and `reach devices`;
- `serve --mock`, which the `look` tool starts.

All others are the person's and are refused, and so is any command not in this list. Among them are
`specialist show` and `explain`, which can bring a Specialist's record up to date as they look. A
leading `--detached`, and `--wait` first or last, make no difference. The refusal names the command,
goes to the error output and exits with 4, and nothing is read, recorded, started or written first:

```
salon plan approve is the person's to run, and this is inside a task's step: SALON_STEP is set.
```

A mistyped line may get this in place of the usage. This guards against a mistake. It is not a wall:
what runs in a step could clear the variable.

## What a command waits for

`task`, `resume`, `retry`, `decide`, `budget` and `answer` return once a process of their own has
the task in hand. The task goes on when the shell is closed. They print the task's id, and what
drives the task writes to `driver.out` in the task's folder. `--wait`, given first or last, keeps
the command in the shell until the task stops. A command that drives no task returns when its work
is done.

| Exit code | Means |
|---|---|
| 0 | done; without `--wait`, the task is in hand |
| 1 | the command or the workflow is not valid |
| 2 | the task is escalated |
| 3 | its budget stopped it |
| 4 | refused, or salon could not be set up to do it |
| 5 | the provider's usage limit stopped it |
| 6 | a decline would stop what runs, so nothing was done: give it again with `--yes` |

## Plans

```
salon plan check                                              reads every plan with an address and says what its steps are refused for
salon plan address <file>                                     gives a plan in docs/salon/plans/ written without an address the next one, and renames it, though the plan check would refuse it; a step waits on it by that address
salon plan finish <address>...                                moves finished plans' documents to docs/salon/plans/done/, and commits the move; salon does so itself after a landing, a mark or a change that leaves a plan finished
salon plan approve <address> [--budget <tokens>]              approves a plan as committed, with the territory it names, and cuts its branch; the page's Approve on a plan not yet approved does the same; a finished or declined plan is refused
salon plan show <address>                                     where an approved plan stands, the checks of its latest run, one a line with their state and time, the landing that waits, and each choice that is asked with its answer
salon plan done <step> [--note <text>]                        marks a human step or part done (SAL-CN-7)
salon plan fail <step> --note <text>                          records that a human step or part you tried did not work, and what did not; it ticks nothing (SAL-CN-7)
salon plan drop <step> --note <text>                          gives up a failed human step or part: marks it dropped, and nothing waits on it any more (SAL-CN-7)
salon plan budget <address> <tokens>                          adds to an approved plan's budget
salon plan recheck <address> [--all]                         runs the failed checks again on the commit they failed at, and refuses where none failed. `--all` runs every check at the tip instead, those carried or skipped among them, and records it as a full run: a landing's checks where a landing is shown, held or approved at the tip, the ordinary ones otherwise. Refused for a plan not approved, one declined, and one whose checks are running
salon plan answer <choice address> <letter or words>          answers a choice that is asked; the answer may be changed until its gate is approved, or, away from a gate, until a task begins on a step that waits on it
salon plan answer <choice address> <letters or none>          answers a choice of ticks: `a c` or `none`, any words after them; the landing ticks the steps picked in their plans
salon plan decide <address> approve                           at a plan's gate: lands what the plan's branch holds; refused while a choice there has no answer
salon plan decide <address> revise --reason <text>            at a plan's gate: sends the landing back with a note, the work kept
salon plan decide <address> revert [--reason <text>]          at a plan's gate: discards the stretch and holds the plan
salon plan change <address> approve <number>                  approves the change to a plan that waits, by its number
salon plan change <address> decline <number> [--reason <text>] declines it, and the plan stays as approved
salon plan decline <address> [--reason <text>] [--yes]        where a task of it runs, needs --yes, else says what it would stop, declines nothing and exits 6; ends an approved plan and each of its tasks under way; declines a plan not approved by moving its document to docs/salon/plans/declined/ and ending its tasks
salon plan owner <address> [<text>]                           says something to an approved plan's owner, and prints what it answers
```

`salon plan recheck` is refused while a pause holds the plan, and says that the plan is paused.
One that waits for a check's turn or for a place when the pause comes gives it up, starts no
further check and says so, and a resume does not run it. A check that is running finishes, and
where it fails or is the last, the recheck records its result.

`salon plan check` refuses a document in `docs/salon/plans/` (its top level) that has no address in its file name, holds a step line and is not on the main branch, the branch checked out in the main checkout, and tells the author to run `salon plan address <file>`. A document already on the main branch is not refused, and one with no step line is not read. The refusal runs where `salon plan check` runs: the `check` step of the `plan` workflow, and by hand. A hand commit is not checked until `salon plan check` is run.

`salon plan show` lists each human step with a standing failure, with every note given of it and the command that marks it done. In a landed plan such a step is not listed among those that wait on you, unless it is mended. A mended step is listed among them, with the task that mended it and the commit. Failures that no longer stand follow under "Failed before".

`salon plan show` heads the checks with why the run was made, as a landing's, after a task was merged or after the repository's branch was taken in, and its short commit. Each check follows, in order: passed, failed with its exit code, carried, skipped, running, waiting its turn or still to run, with its time where the log recorded it. A carried check says the commit it passed at and how many paths changed since, and the task whose own check step passed it where a task did. A skipped check says "nothing it reads changed" and is no pass. A check that passed in a run the server's end cut short, and did not run again, says "kept from before the restart" after its time. Where every check of a run was carried or skipped, the heading says that no check was run, and whether they were carried, skipped or some of each; an advisory check left out of the run does not change this, as it was not run either. A landing that waits says how its commit stands: it passed the landing's checks, passed those that were run, has them carried to it, or had none run on it. Where a check was left out and none ran, it says that none was run, not that the checks were carried to it. The carried and the skipped ones are named apart. Once `salon plan recheck --all` has run a check at a commit, it is no longer named as carried or skipped there. A failed check says that its output is on the plan's page; the command does not print it. An advisory check's line stands where the check ran, among the others; one that failed or timed out says which, and that it does not hold the gate, with no exit code where it timed out. The advisory checks an approved landing left out are named apart, as "Advisory, not run on this commit": beneath the checks of the run, and beneath a landing that waits or is approved and not merged. A plan with no run prints no section.

Where the checkout refused the merge of an approved landing, `salon plan show` says so beneath the landing: git's reason, then the files in the way and that they are to be committed, stashed or discarded in the folder, after which salon merges by itself.

Where an approval of a landing was withdrawn by anything but the person's own act or the merge, `salon plan show` says the gate, when it was approved and why it asks again, in one line, the words of the plan's page: above the landing where one waits, and also while the plan is still on its way back to the gate. The "Started again: …" line, which says why a landing went round again, is left out where this line already gives that cause for the same gate: a task merged, or the branch changed by hand. SAL-CN-10, "Why a gate asks again", lists the causes and what ends the line.

## Follow-up records

A follow-up record ([SAL-CN-21](../concepts/SAL-CN-21-follow-up.md)) is read and marked by its
address, in the repository the command is run in:

```
salon followup list [<address>]              the records nobody has marked done or dropped, or the one given, in full
salon followup done <address> [--note <text>]  marks it done
salon followup fail <address> --note <text>    records that what you tried did not work, and what did not
salon followup drop <address> --note <text>    gives up a failed one: nothing waits on it any more
```

`list` gives each open record its state: "waiting on you", "failed", "Mended, try again", or the
day it is due. Records are read from the commit the checkout is at. Given an address, it shows each
mark, and beneath a mended failure the task and the commit that mended it. Under a record that waits
on you to be tried, an installed `salon` says whether its own build holds the work: "Build
8158ceba3e01 holds this work." or "Build 8158ceba3e01 lacks this work: install first." The work is
the record's commits and the mend of its latest failure.

Each mark is one commit on the repository's branch, and is refused, with nothing committed or
written, where no repository's branch is checked out or the checkout is on a task's or a plan's
branch, where a merge or the like is under way, where the record's file holds a change that is not
committed, where the record is already marked done or dropped, where `fail` or `drop` has no note,
and where `drop` has no failure that stands. The refusal says which, and the command exits with 1.
Inside a task's step the three marks are refused; `list` runs there.

A `human` step with a `Tell:` item that comes after a plan's last gate, and that nothing waits on,
becomes a record when that gate lands, and the step is ticked: mark the record. The other steps a
landed plan leaves to you are follow-ups too, and are not records: mark them with
`salon plan done`, `fail` and `drop`.
