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
