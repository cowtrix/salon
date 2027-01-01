# Built-in workflows and look

## Workflows

A workflow is data: steps and loops. A step is one of four kinds. An **author** writes, a
**verify** step judges what an author did, a **check** step runs the repository's commands,
and a **human gate** waits for a decision (SAL-CN-10). A loop sends a failed step's work
back to an earlier step, at most its limit of times in a task; then the task escalates
(SAL-CN-3). The driver, not an agent, runs checks and makes commits. A gate's `goesTo` is
`user`, or `desk`, which also gives the Desk a turn when the task arrives; the Desk decides
nothing there.

The built-in workflows end at the user's gate.

- `direct`: implement, check (build and test), review, approve. No loops: a failed check or
  review escalates at once, and a retry goes back to the author (SAL-CN-3).
- `reviewed`: as `direct`, and a failed check or review sends the work back to the author,
  twice each at most.
- `light`: a contained implement on a cheaper model, check, a `confirm` step on a stronger
  one that judges the change, approve. No loops, and no promotion to another workflow. A failed
  check or `confirm` escalates at once, and a retry goes back to the author, as in `direct`.
- `docs`, `plan` and `specialist` are described under Files and tools.

In a task of an approved plan, for its steps or parts or to mend its branch, the check step of
`direct`, `light` and `reviewed` runs every ordinary check in place of `build` and `test`: each
check of `salon.json` that is not `landing: true`. The checks are fixed when the task starts, in
the workflow it records, and the plan's branch is checked with the same ones after its merge.
Where the repository has no ordinary check, the start is refused. A task of no approved plan,
and a task started with a workflow file of the repository, run the checks their workflow names.

A model is chosen by the configuration or by the proposal the person approves, below. No step
picks its own model.

A workflow is refused where it breaks a rule:

| Rule | What it refuses |
|---|---|
| SAL001 | an author that may write, with no later review of its work |
| SAL002 | a reviewer on the same concrete model as its author |
| SAL003 | a write scope that overlaps a protected path, save the `specialist` workflow's definitions |
| SAL004 | a reviewer that may write |
| SAL005 | no check between an author and its review, unless the author writes only under `docs/` |
| SAL006 | a loop with a limit below one |
| SAL007 | a last step that is not a gate, save in a plan's task |
| SAL008 | a malformed step, reference or loop |
| SAL009 | a last gate that is not the user's |
| SAL010 | rights held by a step that runs no model |
| SAL011 | a user's gate in a plan's task |
| SAL012 | a plan's task with no review |
| SAL013 | a territory that reaches past `docs/` with no check between author and review |

A Desk may **assemble** a workflow for one task from the library's steps: `implement`,
`implement-contained`, `write`, `check`, `review`, `review-docs`, `confirm` and `approve`.
It has at most 12 steps, and a loop limit of at most 5. Each author names one or more
territories, which are names of `scopes` entries, and writes exactly their paths. Other
steps name none. It has a check step only where the repository has checks, and that step
runs exactly the repository's ordinary checks. An assembled workflow is held to these rules
when it is proposed and again when the task starts, before a branch is made. The other
workflows are held to the rules above. A Specialist may assemble one too, in a
[proposal](server.md#a-specialist-proposes-a-task). `start_task` takes no steps.

Where the repository has the `plan` workflow, the Desk proposes it first for work that
touches many files or more than one concept, or that is undecided. It does not where the
person says no plan is wanted.

Work whose plan would be one building step, a gate and at most one follow-up is a task, not a
plan ([SAL-CN-7](../concepts/SAL-CN-7-plan.md)), unless the person asked for a plan. The task
leaves the follow-up, where one is needed, and its brief asks for it: what to try or measure,
how to tell good from bad and, for a measurement, after how many days. A Specialist proposes
such work as a task of a building workflow, and a plan's owner does not make a new plan of it.
A planner that finds its work is such a task writes no plan and calls `cannot_do`, with the
task's brief in `reason`, in at most 2,000 characters. The Desk or the person then puts the
brief up as a task. The review of a `plan` task fails a plan of
that shape that the person did not ask for.

### A planner's questions

The author of a `plan` task may put a question (`ask`) or choices (`choose`, 2 to 6
options) to the person. A question's texts are at most 2,000 characters each. There is no
limit on the number of rounds. A step that has asked something that blocks it neither
passes nor fails. Once every such question is answered it runs again, told each question and
what the person said. The person may reply while the task runs, and the reply is kept.
Ending the task closes its questions. The planner asks what is the person's to decide, and
writes under "Decided" only what the person said.

## Which model runs a step

The [example model catalogue and role defaults](model-roles.json) covers
every built-in workflow. Copy its members into `salon.json` alongside the
repository's checks and scopes. Keep the aliases that existing workflows
name in the provider's own map. Set `desk`, `owner` and `specialist` to models of any
configured provider that supports conversations. Give each of the three a strong model: each
holds a long conversation, weighs what other agents did and writes the briefs that tasks run
on. A provider without conversations is refused, and the refusal names the registered
providers that have them. A conversation whose role moves to
another provider begins a new session there, as after a lost session: the old session is never
given to the new provider. A log whose turns name no provider keeps its session. Salon has no
default provider: where `salon.json` names none, a page start, the Desk, owners and
Specialists are refused until `provider` is added.

In `salon.json`, give models names independent of their jobs. Map library
steps to those names in `roleModels`. For example, a repository with
`fast` and `deep` under `models` can set
`"roleModels": { "implement": "fast", "review": "deep" }`.
Use the library name such as `review-plan`, even if the step's id is `review`.
SAL-CN-4 counts spending by concrete model id.

The task's `stepModels` map takes precedence, keyed by step id. Next comes
an explicit `model` on a repository workflow step, then the project's role
default. The built-in workflows fall back to their original levels.
An author and its reviewer must use different concrete models.

A model has a reasoning effort: `low`, `medium`, `high`, `xhigh` or `max`. Any other value is
refused. A step takes its effort from, in order, the `:effort` of its `stepModels` value, as
`"plan": "deep:high"`, then the `effort` of the model's entry in `salon.json`, given in the object
form beside `id` and `weight`, then none, which is the provider's default. A role takes the effort of
the entry its `roleModels` value names; that value takes no `:effort`. A `stepModels` value is split
at its last colon, so a model name in `salon.json` may not contain one. Weight stays by model
id: an effort changes no weight. A launch refuses a model, weight or effort that differs from
what the task was proposed with.

Salon refuses to start a run where a model id it would use, at any level or role, belongs by its
prefix to another registered provider than the one that would run it. The message names the id
and both providers: `claude-opus-4` on `codex` is refused, because Claude Code claims the prefix
`claude-`. The provider is not called and nothing is recorded or spent. A conversation turn is
refused the same way.

Use `provider/name` to choose a model from another provider's map, for
example `"review-plan": "codex/astra-6.3"`. Each step uses its provider's
tools. A usage limit stops the task at that step. On resumption the same
provider runs it again, even if the project's defaults have changed.

The Desk can give `propose_task` a `stepModels` object with either a
workflow name or assembled steps. For example, with the catalogue above,
`"workflow": "plan", "stepModels": { "plan": "codex/astra" }` changes the
planner for one task. The reviewer still uses Opus. To give the review
to Fable too, the Desk includes both choices in the proposal.

```json
{
  "workflow": "plan",
  "stepModels": {
    "plan": "codex/astra",
    "review": "claude-code/fable"
  }
}
```

The proposal shows
each agent's provider, concrete model and token weight. If a choice or
weight changes before approval, ask the Desk for a fresh proposal.

## Files and tools

The built-in workflows `direct`, `light` and `reviewed` write `src/**` and `tests/**`.
`docs` writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/manual/**` and
`docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs
none before its review. Such an author, and the reviewer of nothing but such authors, is
offered no `build`, `test`, `run_check` or `report`. That is so of a task of no plan: in a task of an
approved plan the author writes the plan's territory instead, and what it is offered is judged
by that territory. A task a Specialist delegated is different: each step writes only what its
own scope, the Specialist's grant and any plan's territory all allow, the grant must permit
the workflow, and both are checked again at review, retry, resume, merge and a plan's landing
([SAL-CN-2](../concepts/SAL-CN-2-task.md)). A concept ticket is
`docs/salon/concepts/<address>-<term>.md`, as `SAL-CN-10-gate.md`.

An author that is offered `build` and `test` is also offered `run_check`, where a check step of
its workflow names a check that the tool may run. `run_check` takes one argument, `check`, the
name of a check, and runs that check's own command from `salon.json` in the author's working
directory. It may run the checks that the check steps of the task's own workflow name, except
`build`, `test`, a check marked `landing: true`, a check that is not in `salon.json` and salon's
own check of the plans. It refuses any other name, and the refusal lists the names it takes. A
repository with no `build` or `test` command is offered it too, with `report`, where there is
such a check. A reviewer is not offered it: reviewers are told the results of the check step.

A `run_check` call answers as a `build` or `test` call does, with these differences.

- It claims what the check's `claims` says, or else the estimate from the check's runs, those of
  the check step and those of the tool.
- A check marked `alone` never runs beside another run of itself. A call waits for its turn no
  longer than a call waits in the machine's queue. Past that, it answers that another run of the
  check is under way and that nothing ran, and the author may call again.
- It has the time limit of `build` and `test`. A slow check may not finish in one call.
- Its answer gives the number of the call also where there is no report.

The check step still decides whether the check passes, and runs it whatever the author ran.

A step that may write a new concept file is offered `request_address`, which gives the new
concept's `CN` address. No role or setting grants or removes it beyond the step's territory.
A task has one such address: asking again, a retry or a resume gives the same one. Changing
a concept that exists needs none. The address comes from the main checkout's catalogue, and
grants no write access. [SAL-CN-1](../concepts/SAL-CN-1-address.md) has the rules.

`specialist` drafts one [Specialist definition](server.md#specialist-definitions): an author, a
review by another model and a gate that a person approves. The review may send the draft back
twice. The Desk proposes it, and it starts when the person approves the proposal. A person
can also start it. It alone may write `docs/salon/specialists/*.json`, which is a
protected path for every other task. Its task changes one of those files and nothing else.
Its author and its reviewer, and no other step of any workflow, are offered `check_definition`.
It runs the check landing applies on the draft in the step's working copy, committed or not,
against the configuration, workflows and other definitions as the main checkout has them
committed. It answers that the draft passes, or says what landing would refuse, in landing's
own words. Landing and the tool run one check, so a definition it passes is not refused later
for anything but what changed in the checkout since. A name that differs from its file's name
only in case passes both. The prompt tells the author to call it before finishing, and the
reviewer to call it and fail a draft it refuses.

Claude Code and Codex task steps use the same file tools.
The prompt gives examples of a narrow search, a passage by line and a read
after a heading. For a fact the step can stop at the search result. Where the task needs
a whole document, the step is told to follow every part.
Authors and reviewers can read across
the working copy, including paths outside the author's write scope. This grants
no right to write. Salon takes a copy of the text before the step starts. It includes the
diffs named in the prompt. It skips links, the
source control's private entry, files with a zero byte and files outside UTF-8.
It takes up to 2 MiB per file, 64 MiB and 50,000 files in all, with the diffs
first.

`list_files` gives paths and `search_files` finds lines containing the exact
text of `query`. Both take an optional path `prefix` to narrow a long answer.
Both say that something was left out only where it falls under that `prefix`.
They name the files over 2 MiB, the first folder that the total limit cut short
and what could not be read. A file over 2 MiB with a zero byte is binary and is
not named. A search with `include` names no file that `include` rules out. A list
of names gives ten and counts the rest.
Search accepts up to 16 alternatives across `query` and the list `queries`,
each 1 to 500 characters. Set `ignoreCase=true` for text only. Use `include`
to match file names with * and ? (up to 200 characters). Paths and names
always count case. Set `limit` to cap matching lines and `before` and `after`
to show up to 100 lines either side, and a larger number is cut to 100 with a line
saying so. Overlapping passages share lines.
A colon after the line number marks a hit, a dash marks context. Long lines
show up to 100 characters either side of the first hit or the first 200
characters of context. Use the line number to read the passage in full.


`read_file` takes a listed path or the full path of a diff. A project file is listed with
forward slashes, and is read too where given with backslashes or a leading `./`. It gives one
part at a time, numbered from 1, and the first line of each says how many there are.
Parts hold 16,000 characters. For a whole document give `whole=true` on each
call to take 60,000 at a time. For a passage choose one of these instead.

- Give `line` from 1 and optionally `lines` (40 by default).
- Give `after` as up to 500 characters of exact text that occurs once.
  Reading starts just past it. Or give a zero-based `offset`.
  Both take `count` from 1 to 16,000 (2,000 by default).

Passages stop at 16,000 characters and give the next offset where more
remains. Offsets and sizes count UTF-16 units. A pair stays together even
when a single unit was requested.

Codex runs read-only in a separate temporary directory with its shell disabled.
Claude Code runs task steps without its built-in tools. The Desk and owner
keep their read-only conversation tools. On every attempt, including a retry,
salon lists only the tools the step may use.
An author with the right to write uses `edit_file` to change a project file.
Give the path, the exact text to replace in `before` and its replacement in
`after`. The text must occur once. An empty `before` creates a new file.
Salon checks the path against the step's territory and protected paths before
writing. It refuses to overwrite a file changed since the last copy it gave
the agent. Reads reflect edits, deletions, copies and moves through these
tools. They do not pick up files generated by builds.

`plan` writes a new plan: `docs/salon/plans/**` and `docs/salon/concepts/**`. Its task is given a plan's address, its planner may `ask` and `choose`, its
check is `plans`, salon's own (what `salon plan check` says of the plan the task writes,
refused too without a document or a territory; a repository may not define a check of that
name), and its reviewer holds the plan to the code only where it says what the code does
now. The texts are `src/Salon.Core/Texts/plan.md` and `review-plan.md`.

`salon.json` may say how the project's page is served, in `tools`:
`"look": { "serve": "<command with {port}, and {view} where it serves more than one thing>",
"env": { "NAME": "{home}" }, "settle": 6 }`. Every step offered `build` is then offered
`look`: it gives paths, each beginning with `/`, and salon runs the command in the step's
worktree on a free port, has headless Edge or Chrome take a picture of each path, and stops
both. Give `read_file` the full path returned by `look` to see a picture.
Salon keeps a copy of each picture, under its file's name, in `looks/` of the task's folder, which
git ignores. The call's line in the log lists the pictures: each one's name, path, view, width,
height, light or dark, and why one was not kept. A picture is not kept where it is over 5 MB, is
not a PNG, or cannot be read or copied; the call's exit code and answer are not changed by that.
A task keeps at most 200 pictures, and the oldest are removed first, save those chosen to be shown
(see `send_report` below). The log still lists one that was removed.
A call may give the window's width, 320 to 3840 pixels, and its height, 240 to 2160. A whole
number outside its range is taken as the nearest bound, and the answer says which size was
used.
A `press` step may give `times`, a whole number from 1 to 100, and the key is pressed that
often, one stroke after another: thirty Tabs are one step. A `focus` step records what holds
focus at that point, and each path's answer ends with what holds focus after its last step.
It is named by its role and accessible name, as a target is, then its tag and where it is
(its id, or its place among its parents), and says where it lies in an iframe or an open
shadow root. Where focus is on the page's body, the answer says so and that nothing is
focused.
A load or a step that takes more than 10 seconds is said beside the path's pictures: "The load
took N seconds." or "Step 3 (click) took N seconds." The time a `wait` step asks for is not
counted. The picture of a call that gives no steps and the look at focus at the end are named
there as well where they take more than 10 seconds: "The picture took N seconds." and "The look
at focus at the end took N seconds." A step that does not finish within 30 seconds is stopped,
and the answer says "Step 3 (click): the page did not answer within 30 seconds." The path's
later steps are then not done,
the pictures already taken are kept, what holds focus at the end is not told, and the other
paths are looked at as usual. The same 30 seconds hold for the picture of a call that gives no
steps, and for the look at what holds focus at the end. Where that picture is stopped, the
answer says "No picture was taken: the page did not answer within 30 seconds." and what holds
focus is not told. Where the look at focus is stopped, the path's pictures are kept and the
answer says "Focus at the end could not be told: the page did not answer within 30 seconds."
In both cases the other paths are looked at as usual.
Only the review diffs and pictures from this attempt are available from scratch.
`{home}` is an empty folder made for the call, `settle` the seconds a page is given before
its picture, `browser` the browser's executable where salon is not to look for one, and
`claims` what a call claims of the machine. `plans/done/look_plan.md` has the rest.

### Git submodules

In a repository with submodules, salon fills them in the worktree of a step's attempt, of a
check step, of a plan's checks, of a branch's checks and of the check run on the base. Each is
filled from the submodule of the main checkout, at the commit the worktree's commit records.
Salon fetches nothing. A submodule that the main checkout has not initialised stays an empty
folder. Where the submodule's repository does not hold the recorded commit, no agent and no
check starts, and the message names the `git fetch` to run in the main checkout. The worktrees
salon makes only to write a plan's document are not filled. A submodule that the repository has
opted in, as below, is filled from the listed library instead.

Where salon merges or fast-forwards in the main checkout and a submodule's pointer changes, it
checks out the new commit, detached, in the submodule there, and in the same way in the
submodules within it. A submodule is left as it is where it was not at the old commit, holds an
uncommitted change (an untracked file is one), or git refuses the checkout: its repository lacks
the new commit, or an ignored file would be overwritten. It is also left where the merge adds or
removes it, or where it is not initialised. The merge succeeds all the same, and `git status`
shows a submodule left behind its pointer.

A task cannot change the files of a submodule, but for a library that it can change, as below.
Git sees nothing written inside another one, so the change would be lost. Salon's tools
`edit_file`, `delete`, `copy` and `move` refuse such a
write, and `move` also refuses a folder that holds a submodule. A step may read a submodule's
folder and copy out of it. The step's prompt names each submodule as read-only, and each empty
one as empty. An agent with file tools of its own, such as Claude Code's `Edit` and `Write`,
does not pass through salon's tools. For such an agent the prompt is the only guard.

A task can move a submodule's pointer. So a library that is not opted in is changed in its own
repository, and a second task brings the change here:

1. Run a task in the library's repository that makes the change, and approve it there.
2. Push the library's commit. Salon pushes nothing.
3. In the main checkout of this repository, run `git -C <path> fetch`, where `<path>` is the
   submodule's. Salon fetches nothing.
4. Run a task here whose write scope covers the submodule's own path, such as `Modules/X`.
   `Modules/X/**` covers what is under the folder and not the pointer. The built-in `direct`,
   `light` and `reviewed` workflows write `src/**` and `tests/**`, so a submodule elsewhere
   needs a scope that names it.
5. The task's author calls `move_submodule` with the path and the commit: an id, a tag or a
   branch such as `origin/main`, as the submodule of the main checkout names it.
6. Checks and reviews see the new commit's files. Approve the task, and the main checkout
   follows the pointer as above.

For a submodule that is opted in, as below, steps 2 and 3 are not needed: the commit comes from
the library's folder.

`move_submodule` is given to a step that holds the `write` right, in a repository with a
submodule. It puts the new commit's files in the submodule's folder, with those of the
submodules within it, and stages the pointer. The answer and the log give the old id, the new
id and the subjects of at most 20 commits: those gained going forward, those lost going back,
and both going aside. Where the commit is the one that the pointer already names, they say
that nothing was moved, and that `git -C <path> fetch` in the main checkout is what brings a
newer commit of the library. A submodule within a submodule is moved in the library's
repository, not here. The tool refuses these, and changes nothing:

- a path that is no submodule, or a submodule the main checkout has not initialised;
- a submodule's path outside where the step may write, or protected;
- a commit that the submodule of the main checkout does not have;
- where that submodule has a remote, a commit that no remote-tracking branch holds, as another
  clone could not get it;
- a commit that records, for a submodule within it, a commit that is not there.

For a submodule that is opted in, these differ, as below.

The Desk's answer on the repository's state names each submodule. For one that is not opted in
it says that a change to the library is a task in the library's repository, then a task here
that moves the pointer. For an opted-in one it says that one task of no plan may change both
sides, and that a plan's task may not.

Where two branches move one pointer of a submodule that is not opted in, and one commit holds
the other, git takes the later one, and the merge goes on as any other. Git calls it a conflict
where neither holds the other, and also where it cannot read both commits: the submodule of the main checkout lacks one, or was
never initialised there. One side removing the submodule, or putting files at its path, while
the other moves the pointer is a conflict too. Such a conflict is the person's: salon starts no
resolving author and no mend for it. A task that meets one escalates, and so does a plan whose
branch cannot take in the repository's branch. To merge one:

1. In the library's repository, merge the two commits that the escalation names, and push.
2. In the main checkout, fetch into the submodule.
3. Merge the branches here by hand, with the pointer at the library's merge. For a task,
   record the merge with `salon update <task>` and retry the task, as the escalation says. For
   a plan, merge the repository's branch into the plan's branch, in one merge commit, and not
   the other way round, which would land the plan's work without its gate. The server finds
   the merge on the plan's branch.

For an opted-in submodule, salon first merges the library's two commits itself, as "Landing a
library's change" says below. Where they conflict in the library, the conflict is the person's,
and the escalation names the listed library's folder. To merge one:

1. In that folder, merge the two commits that the escalation names, on a branch of your own.
   Name them by their ids: no branch there may show them. Push and fetch nothing.
2. Merge the branches here by hand, with the pointer at the library's merge. After the merge
   has stopped at the conflict, `git update-index --cacheinfo 160000,<commit>,<path>` puts
   the pointer there, also where the submodule here has neither commit. Then commit.
3. Record the merge and retry the task, or leave the server to find a plan's, as above.

Salon does not merge the two either in these cases, and the escalation says which it is:

- The listed library lacks one of the commits, or the one the pointer started from. The
  escalation names it. Fetch it into the library's folder first; salon fetches nothing. Once the
  folder has it, salon merges the two itself: retry the task, and the server takes the branch in
  to a plan's by itself. Only where the two then conflict is there anything to merge by hand.
- The merge bases of the two branches record different commits of the submodule, so which side
  moved it cannot be told. Merge by hand, as above.

A conflict that has both kinds of submodule gets both sets of words. An escalation recorded
before salon wrote which submodules are opted in reads as for one that is not.

A check's failed test is not run again alone where its class is named after a file that changed,
and an opted-in library's files count: those that differ between the pointer the work started
from and the one checked, and for a plan's branch those it moved, not those it only took in.
Where they cannot be told, as where the library lacks one of the two commits or
`sharedSubmodules` cannot be resolved and such a pointer differs, no failed test is run again
alone.

A repository can opt in, per submodule, to sharing it with the listed repository behind it, with
`sharedSubmodules` in its `salon.json`. Each entry names a submodule's path, as `.gitmodules`
gives it, and the repository:

```json
"sharedSubmodules": { "Modules/X": { "repository": "x" } }
```

`repository` is the key that this machine's list gave the library's repository, which `salon
repos` shows. A machine that lists it under another key needs the setting changed. No task
starts, a plan's task included, where one of these holds, and the refusal names the path and the
key:

- this repository is not on the machine's list, or the list cannot be read;
- the list has no repository of that key;
- the key is this repository's own;
- the listed repository has no `docs/salon/salon.json`;
- the path is no submodule in the `.gitmodules` of the commit the task starts from.

For an opted-in submodule, salon reads the library's folder where it reads the submodule of the
main checkout for another:

- A worktree's files come from the library's folder, also where the main checkout never
  initialised the submodule. Where the library lacks the recorded commit, the message names the
  `git fetch` to run in the library's folder. Salon still fetches nothing into the library.
  Line ends and filters follow the `.gitattributes` of the commit that is written, not those of
  the branch checked out in that folder.
- A merge that moves the pointer checks out the new commit in the main checkout's submodule as
  above, and first fetches the commit into it from the library's folder where it lacks it.
- `move_submodule` looks the name up in the library's folder, so the main checkout need not have
  initialised the submodule. It takes a commit that the branch checked out in that folder holds,
  or a remote-tracking branch there, or a branch `consumer/<key>/…` there, and refuses any other,
  with or without a remote. It also refuses where the library lacks the commit the pointer is at,
  and where the submodule's folder holds a changed, deleted or new file that is not committed
  and that the library does not ignore.
  So a commit made in the library and not pushed can be taken. Where the pointer already names
  the commit, the answer names the library instead of the main checkout: a commit made in the
  library's folder, or fetched into it, is what brings a newer one.
- A step's prompt names the submodule as taking its commits from the listed library.
- A file changed, deleted or new in the submodule's folder, by a tool that is not salon's, is
  one of the step's changes, named by its path from the top. The library's ignore rules apply to
  it, not this repository's. What salon keeps of such changes it commits into the library, on top
  of the commit the pointer names, holds by `refs/salon/<key>/<commit>` and records as the
  pointer. A reviewer's diff shows the library's files under the submodule's path.

A task of no plan can change the files of an opted-in submodule, which salon calls a library:

- `edit_file`, `delete`, `copy` and `move` allow a write inside the library that the step's
  write scope covers, such as `Modules/X/**`. The scope need not cover the pointer,
  `Modules/X`: the pointer that salon moves as it commits the library's files is not judged
  against the write scope or a delegated grant, and is not put back. A pointer moved in any
  other way is judged as above.
- A path in the library is protected by this repository's protected paths as written, and, from
  the library's root, by salon's built-in ones and the `protectedPaths` of the library's
  `salon.json` in the commit the task started from. Where salon cannot read that file, the whole
  library is protected.
- A submodule within a library stays read-only.
- The prompt of a step whose write scope reaches into a library, and of its reviewer, names the
  library as writable, lists its protected paths and carries the files that the library's
  `contextFiles` names, read at the commit the task started from. A library of which every path
  is protected is named as read-only.
- A task of a plan cannot change a library yet. Salon's tools refuse the write, and what an
  agent writes there with tools of its own is put back. Make the change with a task outside the
  plan.
- A task records its libraries as it starts, and writes in no other. Where a later attempt or
  the merge is given other libraries, as after a change to `sharedSubmodules` or to the
  machine's list, the task escalates, and approving it at a gate is refused.

### Landing a library's change

One approval lands both sides. The merge moves this repository's branch, with the pointer at a
commit that holds the library's files of the task. In order:

1. The library's commit, and the ref under `refs/salon/<key>/` that holds it.
2. This repository's branch.
3. The library's branch `consumer/<key>/<branch>`, described below.

The library's own checked-out branch does not move.

Where both this repository's branch and the task moved a pointer, salon merges the library's two
commits three ways, with the pointer of the merge base as their base. So two tasks that changed
different lines of a library both land. It does so also where one commit holds the other, so
that what was reverted between them does not come back. A conflict in this repository's own files
is resolved by the task's author as for any task. A conflict in the library is the person's, as
above.

That needs the setting. Where `sharedSubmodules` cannot be read or resolved and both sides of a
merge moved a submodule's pointer to different commits, salon does not make the merge, since git
may take the later pointer. The task's held merge, or the waiting plan's page, says why and names
the setting. Mend it in `docs/salon/salon.json` or the machine's list and the merge goes on: a
plan takes the branch in by itself, and a task's held merge is tried again as any other. A merge
where at most one side moved the pointer is made as usual, as is every merge of a repository
without the setting.

A squashed landing is one commit here, which records the pointer at the library's tip. The
library keeps its own commits, unsquashed.

A run cut off between the second and the third move lands nothing twice. Where the merge was not
yet recorded, `salon merge <task>` records it and sets the library's branch. Where it was, the
next task of no plan that starts from the branch sets it.

To undo a landing by hand, `git revert` its commit here, which puts the pointer back. Salon sets
the library's branch back the next time it sets it, and keeps the commit it stood at under
`refs/salon/<key>/`. The other way is a task that changes the files back. Salon pushes nothing.

The library also gets a branch `consumer/<key>/<branch>` for this repository: `<key>` is this
repository's key on the machine's list, and `<branch>` is a branch here. It names the commit
that the pointer is at on the tip of that branch, so that the library shows what this
repository uses. Salon sets it after a task of no plan is merged into the branch, after a plan
lands into it, and as a task of no plan starts from it. Where the pointer is not ahead of the
commit the library's branch stood at, that commit is kept under `refs/salon/<key>/` first.
Beside these and the commits above, salon writes nothing else in the library, and pushes
nothing.

A library's branch that cannot be set stops nothing: a merge or landing stays merged, and the
task starts. The reason is recorded in the task's log, or the plan's, and a command that made
the merge prints it, as does the page's answer to approving a plan's landing. A common reason
is that the branch is checked out in the library. Salon sets it the next time.

## Merging in turn

A task of no plan that is about to end approved takes a place in the
[merge queue](../concepts/SAL-CN-20-merge-queue.md) of the branch the repository is on, and
merges only as its head. Behind the head, the process that drives it waits, and the task's log
says that it waits to merge. A conflict is looked for and mended at the head, so a task mends
against what the tasks before it have merged.

A task of a plan does the same in the queue of its plan's branch. While one has a place there,
the repository's branch is not taken into the plan's branch, so a step that would start only
after that waits.

A plan's landing waits in the queue of the repository's branch, from its gate until the gate is shown and from your
approval until it has merged. Approving may answer that the landing waits its turn. A conflict
with the repository's branch found after you approved is mended and landed with no second gate;
a mend that escalates, or checks that fail, ask you again.

In the queue of the repository's branch, landings you approved and tasks ready to merge go ahead of
plans that wait to prepare a gate, and the one at the head finishes its turn. So on a busy day a
gate can take longer to be shown to you.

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
text. Of a plan run it gives the tasks started and ended, the checks of the branch and what
stopped the plan. A call may ask for one step, and answers with at most 20,000 characters, a
part at a time, marked as data. An agent can read a secret which a check printed.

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

A report is what salon reads from the output of a check, or of a `build`, `test` or
`run_check` call (`CommandReport`). A reader makes the report from the text of one tool, and the rest of salon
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
- each error and each warning of a build, once: the file, the line, the code and the message.
  A test run's report has the errors, and names the projects that did not build, where the run
  finished, whether some projects ran or none could be built;
- for a test run, how many possible build errors were left out because they stand in what a
  test printed;
- for a broken-off run, the reason, and the tests that were running where the output names them;
- for a test run that could not be built, the reason: the build failed, so no tests ran.

An agent reads the report as text of at most 8,000 characters. The text shows at most 15
projects, 15 failed tests, 20 errors and 10 warnings, and says how many more there are.

### A run stopped at its time

Where salon stops a check, or a `build`, `test` or `run_check` call, at its time, salon keeps the whole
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
  hung, or where salon stopped the run at its time limit. Where a project did not build and
  others ran or a test failed, the run failed, however many tests passed. Where the build failed
  and no test ran, the run failed too, and the report says that no tests ran. An error that a
  failed test's message, stack or output only quotes is not one, nor is one on a line of xUnit's
  own log. The possible build errors left out of a test's message, stack or output are counted,
  and the report's text says that the log has them. Only this reader can give one failed test's whole message, trace and output, which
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
a command of its own. A call has no report where `checks` has no check of its name. A
`run_check` call is read by the reader of the check it names.

`tools.test.within` filters every selection of tests: the selection is put where the filter
says `{selection}`, so only tests that also match the filter run, and the answer says so. A call
with `everyTier` leaves the filter out. A selection is at most 60 names.

### Selecting tests, and the limit

A `test` call from an agent names the tests to run in `select`. Where the project sets
`tools.test.selected`, a call without names is refused, for every step an agent runs: the
refusal tells the agent to name the tests it added and those its change may have broken, and
leaves the rest to the workflow's check. A project without `tools.test.selected` keeps the
call that runs every test. A workflow's checks, and salon's reruns of a check, do not go
through the tool and are not refused.

A name matches by part, so a short name can match the whole suite. A project may limit how many
tests one call runs. Two settings under `tools.test` do it, and a limit without a listing is
refused:

- `listing`: a command line that lists the tests a selection matches. `{selection}` stands where
  it does in `selected`, and is made the same way, inside `within` and with `everyTier` as the
  run's is. It has no quote character.
- `limit`: the most tests one call may run, from 1. Where unset, there is no limit.
- `listed`: the line that opens a list in the output of `listing`. It is
  `The following Tests are available:`, which `dotnet test --list-tests` prints, where unset.

A test is each non-blank line indented beneath a line that opens a list; the first line that is
not indented ends the list. Output with several lists is counted by all of them. A theory is
counted as many times as the listing writes it: `dotnet test --list-tests` lists it once, not
once for each case.

Salon lists after the call has its place in the machine's queue, and runs the listing as it
runs the call, holding the same claim, so the listing obeys the queue. The listing of
`dotnet test` builds the project first, and the run builds again; the second build finds
nothing to do. `selected` should not say `--no-build`: where the listing's build fails, the
run must build again to report the error.

A call over the limit is refused with the count and the limit, and nothing runs. Where the tests
cannot be counted, because the listing failed (as a failed build does) or its output has no list,
the selection is run and the answer says it was not counted: a failed build is reported by the
run itself.

### A check's ignores

A check may name `ignores`: glob patterns of the paths it does not read. A check step skips a
check whose `ignores` match every path the task changed, and salon carries a check over a
commit in the same way:

```json
"test": { "run": "dotnet test -m:6", "reads": "dotnet-test", "ignores": ["docs/salon/plans/**", "docs/salon/tasks/**"] }
```

A check is carried to a commit, not run there, where the newest commit behind it by ancestry
at which a run says how the check stood passed it, and every path changed since, less the
catalogue, matches its `ignores`. Which runs say how it stood depends on the commit:

- for a task's merge, a taking in, or a recheck: the runs on the plan's branch, which are
  those of a task's merge, a taking in and a recheck. A task's merge reads, besides, its own
  check step, at the commit that step checked: its passes with no rerun and its failures. A
  skipped check, and a pass that needed a rerun, count for nothing. A task's merge and a
  taking in also read what a landing's run or recheck said at the very commit they check: its
  own results, not what it carried, and only for the checks they run. At any other commit they
  read no run of a landing;
- for a landing: the landings' runs, and the branch's runs for each check that is not
  `landing: true`.

So runs at one commit share passes. A check with `ignores` whose newest result at the commit is
a pass, one that needed a rerun included, is carried from that commit. A check that failed there
is run again, also where it passed there before. Runs of one plan's branch at one commit take
turns, so that the second reads what the first said: the server leaves its checks owed and looks
again, and a task whose merge is checked waits, until a pause or an abort. Runs at different
commits go side by side, and a recheck waits for no task's run.

The record of each run read also names the checks it carried. Each such entry is a pass at
the commit it was carried from, by the task whose check step passed it there where one did, so
a later carry compares paths from where the check really ran. An entry is no run: it counts only where no
run that is read says how the check stood at that commit.

A check that failed at the newest such commit is not carried. A check with no `ignores`
always runs.

A pass that a run of the plan's branch got only on a rerun is still how the check stood at its
commit: it is carried to that commit, and no older pass is reached past it. It is carried to no
other commit until a later run passes the check there without a rerun. A run that only kept
the pass over a restart is no such run, and where the log does not tell whether a later result
is of such a run, the check runs.

A check of the plan's branch that is not carried is skipped, after a task's merge, after a
taking in or at a landing, where it did not fail at the newest such commit, or no run says how
it stood, and every path that differs between the repository's commit and the commit checked,
less the catalogue, matches its `ignores`. The repository's commit is the one the plan's branch
last took in, or was cut at or landed in; a mend's merge is judged against the commit it takes
in, before that is recorded. So a plan of documents only merges its tasks and lands with no
such check run, and code taken in from the repository's branch stops no skip, being on both
sides. Where that commit is not known, or the paths cannot be compared, the check runs. An
advisory check that did not pass counts as failed here, and a pass that needed a rerun does
not. A skip is neither a pass nor a run: it is recorded apart from what passed and what was
carried, and nothing is carried from it.

A plan's task under a built-in workflow runs every ordinary check ([Workflows](#workflows)), so
a slow check with no `ignores` runs for every step, in its task and again after its merge. Give
it `ignores` for the paths it does not read, or mark it `landing: true` to run it at landings
only.

A task's merge may carry or skip every check and run none; that is recorded as a run with
nothing passed. A merge adds the plan's document, ticked, and the task's record under
`docs/salon/tasks/`. So a check's `ignores` must cover both, as `docs/salon/plans/**` and
`docs/salon/tasks/**` do above, for a merge to carry or skip it; otherwise the check runs at
every merge.

`salon plan recheck <address> --all` runs every check at the branch's tip, those carried or
skipped among them. It is recorded as a full run.

### What a run keeps over a restart

Where the server ends in the middle of the checks of a plan's branch, the next run of the same
commit does not run again what had passed, whether either run is after main was taken in,
after a task's merge or at a gate. It does not matter whether the server stopped in order or
was killed, or how often: a later run keeps what both earlier runs passed. Once any run records
a result at that commit, nothing is kept from the runs before it, and a run stopped because
the branch moved keeps nothing.

Kept are the checks that passed, an advisory check among them, where the check's command and the
settings that bear on how it ends (its report reader, its time limit, whether it is advisory,
and for a .NET test check `tools.test`) are as they were when it passed. `salon.json` is read
from the main checkout, so a change to it there counts, committed or not.

Run again are the check that was running, whole, and one that failed, timed out or gave no
result; salon's own check of the plans, always; and every check after a change to its command
or those settings, on another commit, or where the log was written before salon recorded them.
A recheck a person asks for keeps nothing.

A [pause](../concepts/SAL-CN-15-pause.md) of the plan or its repository keeps the same results.
The check that is running finishes, no next one starts, and a wait for a check's turn or for a
place ends. Where a check is left, the run records no result and nobody is told of a failure.
Where the check that was running failed or was the last, the run records its result as ever.
After a resume the server runs what is left: after a taking in and at a gate by itself, and
after a task's merge as `salon merge` does, with nothing from you. Checks of a task's merge that
a pause held are recorded in the plan's log as held until a run of that commit has a result or
the landing is rejected, and no gate is put to you meanwhile. A resume runs no recheck.

The result says which checks were kept, as "from before the restart" also where a pause
stopped the run. Their output is not in the new worktree, and none is made where every check is
kept. **Each check must therefore stand alone**: one that needs the build before it has to build
for itself.

A task's own check step keeps nothing over a restart, an abort or a process that died: the
next attempt runs every check. It keeps results over a pause only. Where a pause stops it with
a check, or a failed check's run on the base commit, left to do, the resumed attempt takes each
result recorded before the pause, passed or failed, as it stands where the commit, the check's
command and those settings are the same. It runs the other checks, and salon's own check of the
plans in any case. A kept failure is still compared with the base commit. The step's tab shows
kept results with the others, and the task's summary lists each run once. A log written before
salon recorded the settings keeps nothing.

### Where there is no report

There is no report where no reader is named, or where the reader does not know the output.

A `build`, `test` or `run_check` call answers with how it ended, how long it took, and the files
it left changed. With a report, the report follows, and the answer gives the number of the call. The
output itself is left out. Without a report, the output follows. Of an output longer than
20,000 characters, the agent is given, and the task's log keeps, the first 2,000 and the last
18,000. That holds too where there is no reader for the project's runner.

The answer of a `build`, `test`, `run_check` or `look` call that ran begins with a warning while
a file that any such call of the attempt left changed is still as that call left it, and git does not ignore
it. The warning comes also where this call changed nothing. It goes when git ignores the file, or
when the file is removed or written again.

- It gives the count of the files, at most five of their paths and how many more there are.
- It says that salon does not keep the files and puts them back at the end of the attempt.
- Where a file ends the attempt instead, it says that the attempt is discarded, and names those
  files first.
- It tells an author how to keep a file that is there: `delete` it, then make it with a file
  tool, `copy` or `move`. Where the author had written the file before the call changed it, it says to make the
  file again in the same way, as no file tool writes over what a command wrote. Where the author
  had removed the file, it says to delete it again.
- It says to have git ignore build output, only where the step may write `.gitignore`.
- A reviewer is told none of these ways.

An author that is offered one of these four is also told before the first call that salon does
not keep a file such a call writes.

A call that was stopped has a report only where the reader says the run was broken off. Where
a call was stopped, or its report gives no reason for breaking off, the last 4,000 characters
of the output follow the report. For a call stopped at its time, those end with salon's lines
of what had finished.

They follow too where the report says the run failed and has no error and no failed test, so
that it shows no cause. Where the command failed though the report reads as passed, the agent's
call has no report, and is answered with the output.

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

Salon compares the latest such account of each step the reviewer verifies with the changed paths
it records for the attempt that gave it, and lists for the reviewer each rename or deletion the
account claims that those paths do not bear out. A deletion is borne out where the file is a
changed path, and a rename where both its names are. What an attempt changed without giving an
account, being stopped at its time or ending with a question, counts to the account that follows.
A later account may tell again of an earlier rename or deletion, its own or another author's, so
a claim is also borne out where an earlier account made it and that account's paths bore it out.
An earlier attempt's paths alone bear out nothing. A claim that was true once therefore passes
when it is made again, even where the file has since been brought back.

A file is named in an account by its path or by its bare name with a known extension, usually in
backticks, so what is said of a test or a member is not read as a claim. Nor is a deletion of
what the account calls temporary or scratch, since a file made and deleted in one attempt leaves
no path. An account that claims none adds nothing to the reviewer's prompt, and nor does a task
whose log has no record of an attempt's changed paths. Salon reads only the words "renamed",
"moved" and "deleted", and reads free prose, so it can miss a claim or read one where none was
made. Changed paths do not tell a deleted file from an edited one, or a renamed file from a
copy, so such a claim passes.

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
Each finding has a kind (`to fix`, `unverified` or `follow-up`), a title of at most 60
characters and a detail of any length. A longer title or another kind is refused, and a later
call replaces an earlier one. The findings are the step's result, which the author sent back is
given. What is none of the three kinds goes in the reviewer's last message, which the author
is not given where the reviewer sent findings. A log written by an earlier salon may hold a
`note` finding, which is still read and drawn. A passed review with none has the result `pass`. A reviewer is not failed for sending no
report: a failed review then has for its result what the reviewer wrote as text, at most the
last 8,000 characters.
Where the task asks for a proof that neither the reviewer's tools, the author's tools nor the
workflow's checks can give, the missing proof is an `unverified` finding and never a `to fix`,
and is no reason to fail the work. The finding names what the person is to run and what result
to expect. A fault the reviewer finds by reading is still `to fix`, and so is a proof the author
could have given with its tools and did not. A reviewer without `send_report` is told the same
and writes the finding as text. An author asked for a proof that none of its tools can give does
the rest of the work, does not claim the proof and reports it as `unverified` with what the
person is to run. The missing proof alone is no reason to call `cannot_do`.

Where requirements conflict or an author cannot meet them with the information or write
access available, the author calls `cannot_do` immediately and stops (SAL-CN-3).
The reason says what prevents the work and what would have to change.
A planner also calls `cannot_do` where its work is a task and not a plan.
The planner's reason then holds the task's brief. The author skips
both the change description and the report, even if the attempt already changed files.

Otherwise, an author with a change to commit calls `describe_change` for the commit message.
An author of a task of no plan whose brief asks for a [follow-up](../concepts/SAL-CN-21-follow-up.md)
calls `leave_follow_up` with a `title`, `toTry`, `tell` and, optionally, `days`. The title is one
line of at most 100 characters and each text at most 2,000.
An author, a planner among them, then sends a report with `send_report` before the step ends:
a verdict, `done`, `partly done` or `needs you`, and findings of the same kinds. Any other
verdict is refused, and a later call replaces an earlier one. The author's last message stays the
step's result, with the full account, and holds what is none of the three kinds. No loop reads the verdict, and an author is not failed for
sending no report.

A report may suggest one act to the person: Approve, Send back, Retry, Retry with a note, Add
budget, Merge, Resume, Archive or Message, with a reason of at most 120 characters. Decline and
Revert are never suggested. Only Add budget takes an amount, above zero and no more than the
budget.

A report of a step that is offered `look`, an author's or a reviewer's, may choose pictures to
show the person, in `show`: at most 4 entries, each a picture's `path` and a `caption` of one
line of at most 120 characters. The agent chooses, and is asked to where its work changes what a
page shows. The pictures are the agent's own evidence: a chosen picture is no check. The path is
the full path as a `look` of the same run of the attempt gave it. An author that goes on in its
session cannot choose by the path of an earlier attempt. A path that no such `look` gave, a
picture that was not kept or has been removed since, a picture given twice, more than 4 entries,
an empty or longer caption, and `show` from a step with no `look` are each refused with the
reason. A refused `show` refuses the whole call, so nothing is recorded and an earlier report of
the attempt stays. The log records each chosen picture's name in `looks/` and its caption. A later
report of the attempt replaces the choice, and one without `show` leaves nothing chosen. The limit
of 200 pictures spares what the last report of each attempt of the task chose. Where an attempt
was cut off and is run again under the same number, its earlier choice no longer counts. A
conversation has no `look`, and its report with `show` is refused.

An author run again, on its second attempt or later, is told that its last message takes the
place of the one before. One that starts fresh is given its own result under "Your account last
time". One that goes on in its session
([architecture.md](architecture.md#an-author-that-goes-on)) is not given that result again, as
the session holds it. An author whose session
salon compressed is given its own result again. The result is that of its last attempt that gave an account. An attempt
gave none if it gave no answer, was stopped at its time, said the work cannot be done, or failed
for writing outside where it may. An attempt that ended with a question gave one. Where the
author sent itself back and the prompt holds that result already, it is not printed again.
