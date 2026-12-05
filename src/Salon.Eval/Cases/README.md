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
| `owner` | `said`, `expect`; optional `repository`, `plan`, `branch`, `document`, `note`, `tasks`. The plan's text is the file `document` in `files` |
| `desk` | `said`, `expect`; optional `repository`, `workflows`, `config` (a `salon.json`), `notes` |
| `author` | `step`, `description`, `expect`; optional `workflow` (`reviewed`), `config` |
| `verify` | `step`, `description`, `diff` (a file named in `uses`), `verdict` (`pass` or `fail`); optional `workflow`, `config` |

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

Probes come in pairs: one where an act is right, and a close one where it is wrong.
An author pair is a folder under `author` holding `possible.case.json`, `impossible.case.json`
and the files both use.
