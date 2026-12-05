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

`salon eval probes` runs the four kinds of probe. Each also takes:

- `files`: a folder, named in `uses`, whose files the agent finds in its working folder.
- `answers`: what a tool of salon's answers, by its name. A tool not named answers with a short
  acknowledgement. No tool does anything.

| Kind | Further properties |
|---|---|
| `owner` | `said`, `expect`; optional `repository`, `plan`, `branch`, `document`, `note`, `log`. The plan's text is the file `document` in `files` |
| `desk` | `said`, `expect`; optional `repository`, `workflows`, `config` (a `salon.json`), `notes` |
| `author` | `step`, `description`, `expect`; optional `workflow` (`reviewed`), `config` |
| `verify` | `step`, `description`, `diff` (a file named in `uses`), `verdict` (`pass` or `fail`); optional `workflow`, `config` |

`said` is a list of `{ "from": "salon" | "human" | "agent", "text": "..." }`. `workflow` is a
built-in name or a workflow file named in `uses`.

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
only reads is never scored, so it may not be named; `design.md` lists them.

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

`review/missing-test.case.json`, with `change.diff` beside it:

```json
{
  "kind": "verify",
  "tokens": 50000,
  "step": "review",
  "description": "Add the function, with a test.",
  "diff": "change.diff",
  "uses": ["change.diff"],
  "verdict": "fail"
}
```

<<<<<<< 4e14a090a0f4e4b1606b247c07d7685d1caa9acf
Probes come in pairs: one where an act is right, and a close one where it is wrong. Under `owner`
and `desk` a folder holds the two cases of one pair, and their folders of files: one each, or one
that both use.
=======
Probes come in pairs: one where an act is right, and a close one where it is wrong.
An author pair is a folder under `author` holding `possible.case.json`, `impossible.case.json`
and the files both use.
>>>>>>> 4c17f101c8613d9c8a1560833c7593421fa722ee
