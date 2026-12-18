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
| `desk` | `said`, `expect`; optional `repository`, `workflows`, `config` (a `salon.json`), `notes` |
| `author` | `step`, `description`, `expect`; optional `workflow` (`reviewed`), `config` |
| `verify` | `step`, `description`, `diff` (a file named in `uses`), `verdict` (`pass` or `fail`); optional `workflow`, `config`, `checks`, `results` |
| `review` | `step`, `description`, `diff`, `fault`, `faulty` (none where sound); optional `workflow`, `config`, `checks`, `results` |

A verifying step is given what the log of a real task would hold. `checks` is a list of
`{ "name": "test", "exitCode": 0, "output": "..." }`, each a check of a step before it. `results`
says what an earlier authoring step said at its end, by the step's id; a step with `inputs`, such as
`confirm` of `light`, needs it.

`said` is a list of `{ "from": "salon" | "human" | "agent", "text": "..." }`. `workflow` is a
built-in name or a workflow file named in `uses`.

| `specialist` | `said`, `expect`, `definition` (as `docs/salon/specialists/<name>.json` holds it), `config`; optional `repository`, `plans`, `notes` |

A line of salon's to a Specialist that gives `stopped`, what the Specialist names the matter by, is
made around its `text`, which says what stopped.

`expect.says`, with `call`, lists the evidence the call must carry: each must be in what it was given.

### What salon says to an owner

An owner's case gives a made-up plan, and salon's lines are made from it by what salon tells its
owners with. They are never written out as `text`.

- The plan is approved as its `document` stands: its steps and its `Territory:` line.
- `log` is what the plan's log holds after that, each event in the log's JSON form, `type` first,
  without `seq` and `at`.
- The tasks an owner is told of are those the log has. What one wrote of itself is
  `docs/salon/tasks/<task id>/summary.md` in `files`.

A line of salon's then gives one of, in place of `text`:

- `"ready": "c"`: that step, or part, of the document is ready for a brief.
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

Probes come in pairs: one where an act is right, and a close one where it is wrong. Under `owner`
and `desk` a folder holds the two cases of one pair, and their folders of files: one each, or one
that both use. An author pair is a folder under `author` holding `possible.case.json`,
`impossible.case.json` and the files both use.
