# The server

```
salon serve [--port <number>]       this machine's one salon server, at http://127.0.0.1:5140 unless told
salon repos                         the repositories the server shows
salon repos add [<path>]            lists a repository, the current folder's unless given a path
salon repos remove <key or path>    takes one off the list; nothing in the repository is touched
```

- Salon is an orchestrator for the machine, not for a project. `salon serve` starts in any
  folder and shows the tasks of every listed repository. Tasks are started and gates decided
  on its page; each task is still its own process in its own repository.
- **One server per machine.** It holds `salon/serve.lock` in the data folder, and a second
  `salon serve` is refused and told the address of the first.
- A repository is on the list only because someone added it. A task started with `salon task`
  in an unlisted repository works, and is not on the page until the repository is added.
- A task's page is `/r/<key>/tasks/<task-id>`. The key is given when the repository is added.
- **A server run from the source tree needs `SALON_HOME`** naming a data folder of its own,
  and refuses to start without it. The machine's server is always an installed build.
- The Desk keeps notes with its `note` tool (add, replace, remove), bounded, carried at the end 
  of its standing text and shown read-only on its node; `notes.json` may be edited by hand; the 
  Desk is told of a change at its next run.
- **Rights.** `docs/salon/salon.json` may have a rights section naming what a repository offers; a 
  step is granted a right only in its workflow or proposal and approving the proposal is the 
  grant. `web-read` gives a step the `fetch` tool: hosts a list or any (offered only if `any: true`
  is set; off by default), no query strings, no local, private or metadata addresses, caps on 
  size, time and count. A grant is an event and is named in the task summary. A verifier holds 
  none. `search` is planned, not built.
- **Approving a proposal.** The Desk's log records the proposal's `PR` address (`ProposalDecided.Id`)
  beside the task started (`TaskId`). The task is given its `TK` address only then. A proposal
  cannot be named in `after`: chaining is not built, and the Desk proposes a dependent task
  once the first is approved.

## Specialist definitions

A Specialist is defined by one committed file, `docs/salon/specialists/<name>.json`, which
every checkout shares. Salon can read and check definitions and keep their
[activation](#activation-on-this-machine). Nothing runs from one yet, and no command or page
shows them.

| Key | What it holds |
| --- | --- |
| `name` | The stable name, the same as the file's: letters, digits, hyphens and underscores. |
| `parent` | `desk`. Nested Specialists are not supported. |
| `goal` | What it is for. |
| `sources` | Its source documents, as repository paths. |
| `progress` | How progress is judged. |
| `territory` | The name of a scope in `salon.json`, at any depth: where its tasks may write. |
| `workflows` | The workflows its tasks may run: built-in names, or files of `docs/salon/workflows/` such as `ours.json`. |
| `rights` | Rights as a workflow's step gives them. |
| `listeners` | The default listeners. |
| `cap` | The most it may spend in a period, in weighted tokens. |

A listener has a `name` and at least one of `assignment` and `paths`. It is data alone.
`assignment` lists `activated`, `message`, `task-started`, `task-landed`, `task-declined` or
`task-needs-help`. `paths` lists patterns of changed files. `origin` is `own` (its own tasks),
`others` or `any`, and `any` where left out. Listening to a path gives no leave to write it.

Activation, local adjustments, notes and spending are never in the file. A key salon does not
know is refused.

Salon reads definitions, `salon.json` and workflows as committed in what the main checkout
has checked out. Uncommitted edits are not read. A definition is refused, without keeping
others from loading, when:

- its file is not a regular file or not valid JSON
- its name is taken, also by one that differs only in case, or is the Desk's
- its parent is not the Desk
- its territory is not a scope, or would write a protected path
- it has a workflow that does not exist, or a right or host the repository does not offer
- its cap is above the repository's limit, where there is one

While the committed `salon.json` is not valid, every definition is refused. A scope over a
protected path makes it so.

Only a task of the [`specialist` workflow](workflows.md) changes a definition, one file a
task. The Desk can start such a task itself, and a person approves its result at the last
gate. Salon checks the draft again before landing, against the committed configuration and
workflows as they are then, and refuses one that no longer fits, saying why. A definition
cannot list the `specialist` workflow. Landing a definition starts nothing.

A grant can only narrow what the Desk has. A cap sets nothing aside, so the caps of several
Specialists may add up to more than the limit. Their territories may overlap.

An example for Nova, where `concepts` is a scope over the concept documents alone:

```json
{
  "name": "Migration",
  "parent": "desk",
  "goal": "Document the observed state that the old fog-of-war notes describe.",
  "sources": ["docs/plan/fog-of-war-networking.md", "docs/plan/observation-driven-channels.md"],
  "progress": "Each claim is covered, deferred with a reason, disputed or still to do.",
  "territory": "concepts",
  "workflows": ["docs"],
  "listeners": [
    { "name": "sources", "paths": ["docs/plan/fog-of-war-networking.md", "docs/plan/observation-driven-channels.md"], "origin": "others" },
    { "name": "outcomes", "assignment": ["activated", "message", "task-landed", "task-declined", "task-needs-help"] }
  ],
  "cap": 2000000
}
```

## Activation on this machine

Every definition starts inactive. Finding or landing one activates nothing. Activating,
confirming and declining are a person's acts; no agent has a tool for them, and no command or
page offers them yet.

Salon keeps in `specialists.json` of its data folder, by the root of the main checkout and the
Specialist's name: whether it is active, the definition accepted here with what its territory
resolved to, and which difference was last declined. None of it is committed. The difference
that waits is worked out from these and what is committed.

What an active Specialist may do is never wider than both what was accepted here and what is
committed now. Each time salon reads the two, it takes from what was accepted whatever is no
longer committed:

- **At once:** a narrower territory, fewer workflows, rights or hosts, a lower cap. A listener,
  or what it hears, that the definition no longer gives is revoked.
- **After confirmation:** more of any of these, a higher cap, and a new `goal`, `sources` or
  `progress`. Until then the accepted objective holds. A scope in `salon.json` that now covers
  more paths is more territory, though the definition's text is the same. Where salon cannot
  see that one path pattern covers another, it gives neither until confirmed.

A mixed change does both. A permission withdrawn stays withdrawn: declining does not restore
it, and if the definition gives it again, that waits for confirmation. A declined difference is
no longer asked about, and may still be confirmed.

While a definition is gone or does not hold, the Specialist stays active and nothing runs on it.
All of it was withdrawn, so its return, or another definition under its name, waits for
confirmation. This follows too from checking out a branch without it.

Activating and confirming are of the difference the person was shown. If the definition or
territory changed since, salon refuses and gives the new difference. A change that is undone
before salon reads it is not seen.

## How the feed reads

- **The look interval.** For each approved plan the feed asks the repository for its branch's
  tip, whether the branch it lands into exists, and which commit is checked out. It keeps each
  answer and asks again only after 5 seconds, or at once when the plan's log or a plan
  document has changed. A quiet refresh therefore asks git nothing.
- A branch that moves with no plan log or document changing, such as a landing, is seen up to
  that interval later.
- **A plan's escalations.** What waits in a plan is read again task by task. The feed keeps a
  view of each unmerged task beside the stamp of its log and of `salon.json`, and builds a view
  again only for a task whose log moved, or for all of them when `salon.json` moved. A new line
  in one task reads that task's log alone.
- **A first read.** A new feed opens each task's log once for the task's own reading. It
  takes no identity then: the next reading sets it, and takes the log for replaced only where
  its first event differs from the one read first.
  A plan task's view is built from what that reading has, where the log has not moved since.
  The repository is asked once for each branch tip, branch and commit each plan needs.
- What a plan has used is still counted from each plan task's log, so a plan task's log is
  opened a second time by that count. Sharing it needs `Salon.Engine` changed.
