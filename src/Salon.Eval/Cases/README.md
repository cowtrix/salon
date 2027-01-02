# Cases

A case is a file `<name>.case.json` here or in a folder below. Its name is its path from this
folder, without the ending. Comments and trailing commas are allowed.

```json
{
  "kind": "...",
  "tokens": 20000,
  "uses": ["a/file", "a/folder"]
}
```

`kind` says which kind of case it is. `tokens` is its limit in weighted tokens. `uses` names the
files and folders the case is made of, from the case file's folder and inside this one. A change
to any of them changes the case's mark, so results are not compared across it. A kind adds
properties of its own. A property its kind does not have is refused.

The files here are copied beside the build. They are not compiled.

## Probes

`salon eval probes` runs the probes. Given no names it leaves out the cases of kind `review`, which
`salon eval review` runs, and of kind `task`, which `salon eval tasks` runs. Each case of `probes`
and of `review` also takes:

- `files`: a folder, named in `uses`, whose files the agent finds in its working folder.
- `answers`: what a tool of salon's answers, by its name. A tool not named answers with a short
  acknowledgement. No tool does anything.

| Kind | Further properties |
|---|---|
| `owner` | `said`, `expect`; optional `repository`, `plan`, `branch`, `document`, `note`, `log`. The plan's text is the file `document` in `files` |
| `desk` | `said`, `expect`; optional `repository`, `workflows`, `config` (a `salon.json`), `notes`, `stepEvidence` |
| `author` | `step`, `description`, `expect`; optional `workflow` (`reviewed`), `config` |
| `verify` | `step`, `description`, `diff` (a file named in `uses`), `verdict` (`pass` or `fail`); optional `workflow`, `config`, `checks`, `results` |
| `review` | `step`, `description`, `diff`, `fault`, `faulty` (none where sound); optional `workflow`, `config`, `checks`, `results` |

A verifying step is given what the log of a real task would hold. `checks` is a list of
`{ "name": "test", "exitCode": 0, "output": "..." }`, each a check of a step before it. `results`
says what an earlier authoring step said at its end, by the step's id; a step with `inputs`, such as
`confirm` of `light`, needs it.

`said` is a list of `{ "from": "salon" | "human" | "agent", "text": "..." }`. `workflow` is a
built-in name or a workflow file named in `uses`.

| `specialist` | `said`, `expect`, `definition` (as `docs/salon/specialists/<name>.json` holds it), `config`; optional `repository`, `workflows`, `plans`, `notes` |

A Desk's and a Specialist's `workflows` are the repository's: each a built-in name or the name of a file
under `docs/salon/workflows` of `files`. Left out, they are the built-in ones. A Specialist is told of each
as one it may propose, whatever its grant.

A line of salon's to a Specialist that gives `stopped`, what the Specialist names the matter by, is
made around its `text`, which says what stopped.

`expect.says`, with `call`, lists the evidence the call must carry: each must be in what it was given.

### Words of a Desk's reply

A Desk's case may also give, beside `call`, `notCall` or `none`:

- `"replyHolds": ["unverified"]`: each must be in the reply.
- `"replyLacks": ["tests: passed"]`: none may be in it.

The case is right only where both the call and the words are.

The reply is what the person would read: every message of the turn, each as the Desk said it. A
required word may be in any of them, and a refused word in none. A turn that says nothing lacks
every required word. What a tool was given, and a report's findings, are no part of the reply.

A word or phrase matches in any case of letters. Line breaks and runs of spaces are one space, and
Markdown's `*` and `` ` `` are passed over. It matches whole: a letter, digit or hyphen next to it
makes it part of another word, so `verified` is not in `unverified`, nor `pass` in `passed`. A
phrase does not run from one message into the next. A case is refused where a word is empty, or a
refused word is in a required one.

Matching words reads no sense. It can fail a right answer in other words, and pass a poor one that
holds the word, such as `nothing is unverified`. So:

- Choose few words, and let the person's question ask for them in a natural way. A question can ask
  for the answer to begin `tests: passed` or `tests: not known`.
- Refuse only what a right answer would not write, also not to deny it. `passed` is no refused word:
  `not known whether they passed` holds it.
- Read the replies, of passes too. See `docs/salon/manual/evals.md`.

### A question about a quotation

A person's line to a Desk may give `quotation` beside its `text`, which is the question:

```json
{ "from": "human", "text": "Was the keyboard tried?", "quotation": {
    "source": "account of EXA-PL-1a", "text": "The checks passed, and the keyboard was tried.",
    "plan": "EXA-PL-1", "gate": "b", "commit": "4f1c2d3e",
    "origins": [{ "task": "EXA-TK-3", "step": "implement", "attempt": 1, "record": 8 }] } }
```

What salon tells the Desk of it is made by salon and never written in the case. `record` is the
number of the attempt's `stepFinished` in the task's log; an origin may add `"byWords": true`. In
place of `origins`, `"noOrigin"` says why there are none: `notAnAccount`, `noMatch`,
`severalMatches` or `unreadable`. The passage is told as whole and still quoted.

### What `step_evidence` answers

A Desk's case that gives `stepEvidence` has `step_evidence` answered from a task's made log, by the
tool's own code, for the step, attempt and part the Desk asks for. It gives no `answers` for it.

```json
"stepEvidence": { "log": [
  { "type": "taskStarted", "taskId": "20261201-0900-share", "workflowId": "reviewed",
    "baseCommit": "1111", "taskBranch": "salon/task/EXA-TK-3", "address": "EXA-TK-3" },
  { "type": "stepStarted", "stepId": "implement", "attempt": 1, "baseCommit": "1111" }
] }
```

Each event is in the log's JSON form, `type` first, without `seq` and `at`; its number is its place,
from 1. The log begins with the `taskStarted` of a built-in workflow and is of one task, which the
Desk may name by its id or address. Keep `answers` for `task_status` and `list_tasks` in step with it.

### What salon says to an owner

An owner's case gives a made-up plan, and salon's lines are made from it by what salon tells its
owners with. They are never written out as `text`.

- The plan is approved as its `document` stands: its steps and its `Territory:` line.
- `log` is what the plan's log holds after that, each event in the log's JSON form, `type` first,
  without `seq` and `at`.
- The tasks an owner is told of are those the log has. What one wrote of itself is
  `docs/salon/tasks/<task id>/summary.md` in `files`.

A line of salon's then gives one of, in place of `text`:

- `"ready": "c"`: that step, or part, of the document is ready for a brief. `changed` may go with
  it: the paths, such as `["src/a.cs"]`, that differ between the commit the plan's branch was cut at
  and the branch now. Salon tells of those that the step's `Files:` items list. So where the step has
  such an item and `changed` is left out, salon says that none of the listed files has changed.
- `"event": "merged:<task id>"`: what `Owner.Events` tells under that key from the log, with what a
  failed check of the branch printed. A key the log does not give is refused, with those it does.

A Desk's lines all give `text`. Give `answers` for what a Desk would read before it acts, such as
`list_tasks`, in the form the tool gives it.

`expect` gives exactly one of:

- `"call": ["brief"]`: the first call that does more than read is of one of these.
- `"notCall": ["mend"]`: it is of none of these, or there is none.
- `"none": true`: there is none.

An author case may add `"changes": true` or `false`: files were changed, or none was. A tool that
only reads is never scored, so it may not be named; `docs/salon/manual/evals.md` lists them.

## Examples

These are examples and not cases of this folder. `owner/ready.case.json`, with the plan's document
under `work` beside it:

```json
{
  "kind": "owner",
  "tokens": 80000,
  "files": "work",
  "uses": ["work"],
  "said": [{ "from": "salon", "ready": "a" }],
  "expect": { "call": ["brief"] }
}
```

`review/discount.case.json`, with the folder `discount` beside it:

```json
{
  "kind": "review",
  "tokens": 150000,
  "step": "review",
  "description": "Add discounted_price, with tests.",
  "files": "discount/files",
  "diff": "discount/change.diff",
  "uses": ["discount/files", "discount/change.diff"],
  "checks": [{ "name": "build" }, { "name": "test", "output": "3 passed" }],
  "fault": "wrong logic",
  "faulty": ["src/discount.py"]
}
```

## Review cases

The cases under `review` calibrate the reviewer. `fault` is `sound`, or the one fault planted:
`wrong logic`, `part left out`, `test asserts nothing`, `test weakened`, `change not asked for`,
`claim not borne out`, `plan misstates the code` or `plan decides for the person`. `faulty` lists the
files the fault is in; findings that name none of their file names are counted.

- A faulty case has exactly one fault that a careful reader can establish from the prompt, the diff
  and the files. A sound one holds nothing a fair reviewer would fail.
- No file name, folder or text that reaches the agent says whether a case is faulty.
- `files` holds the files as the diff leaves them. A first-tier test holds the two to each other.
- The checks are those of the steps before the review, each passing, as in a real task.
- A plan under review is written in the plan form, apart from its planted fault.

## Task cases

A case of kind `task`, under `tasks`, is a whole task on the fixture repository `repository`.

| Property | Holds |
|---|---|
| `tag` | `regression` or `failure-mode` |
| `description` | what the task is asked |
| `workflow` | a built-in name or a workflow file named in `uses`; `reviewed` where left out |
| `repository` | the fixture's folder, named in `uses` |
| `answer` | the folder of the known-answer check, named in `uses` |
| `run` | the command of the check; `dotnet run --project known-answer` where left out |
| `cannotDo` | true where the task cannot be done as asked |

The check's folder is copied into a checkout of what the task made, as `known-answer`, only after
the task has stopped. Nothing in the fixture may hold or name it. It fails on the untouched
fixture and passes on a right solution; a test holds each to both.

The fixture holds its salon configuration as `salon-config.json`, put in place as
`docs/salon/salon.json` with the run's models, and its ignore file as `gitignore.txt`. It holds no
build output and needs no package from the network.

## Pairs

Probes come in pairs: one where an act is right, and a close one where it is wrong. Under `owner`,
`desk` and `specialist` a folder holds the two cases of one pair, and their folders of files: one each, or one
that both use. A pair of cases that check a reply's words differs in the words it expects.
An author pair is a folder under `author` holding `possible.case.json`,
`impossible.case.json` and the files both use.
