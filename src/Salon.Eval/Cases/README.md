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
`salon eval review` runs. Each case of either command also takes:

- `files`: a folder, named in `uses`, whose files the agent finds in its working folder.
- `answers`: what a tool of salon's answers, by its name. A tool not named answers with a short
  acknowledgement. No tool does anything.

| Kind | Further properties |
|---|---|
| `owner` | `said`, `expect`; optional `repository`, `plan`, `branch`, `document`, `note`, `tasks`. The plan's text is the file `document` in `files` |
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

`expect` gives exactly one of:

- `"call": ["brief"]`: the first call that does more than read is of one of these.
- `"notCall": ["mend"]`: it is of none of these, or there is none.
- `"none": true`: there is none.

An author case may add `"changes": true` or `false`: files were changed, or none was. A tool that
only reads is never scored, so it may not be named; `design.md` lists them.

## Examples

These are examples and not cases of this folder. `owner/ready.case.json`:

```json
{
  "kind": "owner",
  "tokens": 20000,
  "said": [{ "from": "salon", "text": "Step EXA-PL-1a is ready." }],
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

## Pairs

Probes come in pairs: one where an act is right, and a close one where it is wrong.
An author pair is a folder under `author` holding `possible.case.json`, `impossible.case.json`
and the files both use.
