# The server

```
salon serve [--port <number>]       this machine's one salon server, at http://127.0.0.1:5140 unless told
salon serve --at-logon on|off       whether Windows starts it when you log on
salon repos                         the repositories the server shows
salon repos add [<path>]            lists a repository, the current folder's unless given a path
salon repos remove <key or path>    takes one off the list; nothing in the repository is touched
```

- Salon is an orchestrator for the machine, not for a project. `salon serve` starts in any
  folder and shows the tasks of every listed repository. Tasks are started and gates decided
  on its page; each task is still its own process in its own repository.
- **A repository names its provider.** Salon has no default. Where `salon.json` has no
  `provider`, the page's task starts, the Desk, plan owners and Specialists of that repository
  are refused, with advice to add `"provider": "<name>"`, until it is added. A refused turn is
  recorded and keeps what the person said. Tasks that carry their own provider, and the
  resumption of earlier tasks, are not affected.
- **One server per machine.** It holds `salon/serve.lock` in the data folder, and a second
  `salon serve` is refused and told the address of the first.
- **A starting server resumes stalled tasks**, those under way that nothing drives: of no plan,
  or of an approved plan that still waits for them. It asks once for each that has stalled by its
  first look at the repository, as soon as the spending limit and any pause allow. What stalls
  later waits for you or the next server. A task at a gate, escalated, asking or stopped for its
  budget or at the provider's limit is not stalled. One whose process died again with no step
  finished since is left, and waits on you; `salon resume <task>` still starts it. How a task
  was started makes no difference: one run with `--wait` and ended by Ctrl+C, or by closing its
  window, is resumed too. To stop a task and keep it stopped, use `salon pause` or
  `salon abort`.
- The server reads the task folders twice a second, and those of ended tasks and of plans that do not
  run every 5 seconds. What another process does to one of these, such as a command that takes an ended task
  up again, may be that late on the page.
- A repository is on the list only because someone added it. A task started with `salon task`
  in an unlisted repository works, and is not on the page until the repository is added.
- A task's page is `/r/<key>/tasks/<task-id>`. The key is given when the repository is added.
- The server listens on the loopback address of this machine alone, on its port and, where
  [reach](#reach-from-away) is on, on 5142.
  - Its own port, 5140 unless told, refuses a request from another host or origin, and one
    that carries a proxy's headers (`X-Forwarded-For`, `X-Forwarded-Host`,
    `X-Forwarded-Proto`, `Forwarded` or `Tailscale-User-Login`), so that a proxy pointed at it
    shows nothing. It takes one user for granted: a program on the machine that sends no origin
    is not refused, and can do what the page can.
  - The reach port takes a paired device's request from outside, by way of the proxy.
- **A server run from the source tree needs `SALON_HOME`** naming a data folder of its own,
  and refuses to start without it. The machine's server is always an installed build.
- **Worktrees are made in the temporary folder**, under `salon/worktrees/`, with a folder for
  each repository and task. `SALON_WORKTREES` names another folder to make them under, by its
  full path, such as one on a drive the antivirus scans less. Set it for the user, not in one
  terminal: the server and each `salon` command must read the same folder to find a task's
  worktree. Change it while no task runs and no plan is checked, then start the server again
  and open new terminals. Worktrees under the folder used before are left where they are. A
  check's command is not given the variable, so the temporary files of a build or a test stay
  in the temporary folder.
- **An old server says so.** A running server keeps the build it started with. Where
  `salon/current` in its data folder names another, as after an install, the page says both and to
  start the server again: a problem on [the button of the machine](page.md) and, in one line, in
  the command bar where a gate or a decision waits on you. The file is read while the server runs.
  A missing or unreadable file says nothing, and so does a server run from the source tree.

## Starting at logon

`salon serve --at-logon on` has Windows start the server each time you log on, with no window.
The command is in [commands.md](commands.md#starting-at-logon).

- It starts the installed salon by way of the launcher, so the version in use after an install
  is what runs from then on.
- It serves on port 5140. A `SALON_HOME` set in one terminal alone is not there at logon.
- It has no window to close. To stop it, end its process in Task Manager; `salon serve`, run
  while it runs, is refused and names that process.
- Nothing is shown where it cannot start. Open http://127.0.0.1:5140 to see whether it runs.

A machine that is off or asleep is not reached, and nothing starts before you log on. To stop
it sleeping, open Windows Settings, then System, then Power (Power & battery on a laptop), and
set sleep while plugged in to Never. A laptop may also sleep when its lid is closed: Control
Panel, Power Options, "Choose what closing the lid does".

## Reach from away

Reach lets you use salon from a phone, over your own [Tailscale](https://tailscale.com)
network. It is off until you turn it on. The commands are in
[commands.md](commands.md#reach-from-away).

To set it up:

1. Make a Tailscale account, install Tailscale on the machine and the phone, and turn on HTTPS
   for your network.
2. At the machine, run `salon reach on https://<the machine's full name>`, such as
   `https://laptop.tail1234.ts.net`.
3. Start the salon server again.
4. Run the `tailscale serve` command that salon printed. It points the address at port 5142 on
   this machine.
5. Run `salon reach pair` and enter the code on the phone, once.

The phone reaches the machine only while the server runs: see [Starting at logon](#starting-at-logon).

Know these three things before you turn it on:

- **The machine's name is made public.** Turning on HTTPS publishes it in a public ledger, where
  anyone can read it.
- **Traffic is encrypted from end to end**, between your devices.
- **The free plan of Tailscale is for non-commercial use only.**

What salon keeps and when it shuts a device out:

- A pairing code pairs one device. It lasts ten minutes and dies after five wrong tries. One
  code is live at a time: a second `salon reach pair` replaces the first.
- A device stays signed in until it has gone unused for 30 days. `salon reach devices` names each
  by a short id, with when it was paired and last used; its last use is recorded at most once
  an hour. `salon reach forget <device>` shuts one out at once.
- `salon reach off` takes effect at once and ends a live code. The paired devices are kept, shut
  out until reach is on again; the 30 days go on counting.
- All of it is in `reach.json` in salon's data folder, which holds hashes and no code or sign-in
  secret of a device. A device's push subscription is kept there as the browser gave it, with its
  authentication secret. Where the file cannot be read, reach counts as off and no device as
  paired, and salon names the file.

What the reach port does:

- A server has it only where reach is on as the server starts. It keeps the host name it
  started with: after `salon reach on` with another name, start the server again.
- It takes that name or `localhost` or `127.0.0.1` as the request's host, and no origin but
  `https://` and the name. A `POST` or a WebSocket with no origin is refused.
- A device that is not paired gets the pairing page at `/pair` and its stylesheet, and the files
  a phone takes to add salon to its home screen: the web app manifest, its icons (the SVG and
  the PNGs of 180, 192 and 512 pixels) and the service worker ([the page](page.md)). It gets
  nothing else. A phone may ask for them without its cookie, so a paired device gets them the
  same way. Another page asked for leads to `/pair`; every other request is refused. A wrong,
  used or expired code gets the same short answer.
- A paired device gets salon's page. Within 5 seconds of `salon reach forget`, `salon reach off`
  or its 30 days unused running out, its open page is cut off and cannot connect again. What an
  open page sends over its connection is no use of the device: loading a page is.
- A paired device may decide, send back and decline gates, landings, plan changes, plans and
  proposals; answer questions and choices; message agents, ask an agent to hand over, post to
  a board and use the Desk's drafts; pause, resume, abort and retry, also after another task; merge an approved branch an
  earlier try left unmerged; mark a `human` step or a follow-up record done or failed, or drop
  a failed one; run
  failed checks again; archive tasks; and give, edit and delete feedback and set its state,
  attaching a picture as it gives a piece and removing one.
- On a Specialist it may also activate it, and confirm or decline the waiting difference of its
  grant. A difference changed since it was shown is refused, as at the machine. Activate and
  Confirm accept the rights and the spending cap of the committed definition, so whoever holds
  the unlocked phone can accept them.
- It may not add or remove a repository, browse folders, or start a task from the form. It may
  not raise a budget or a spending limit, other than by accepting a definition's cap as above.
  So a plan is approved there only with the budget it has written, and a change that adds to a
  plan's budget can be declined there but is approved at the machine. It may not rescan or
  archive a Specialist, or set, remove, promote or preview its listeners; where the machine's
  page would offer one of these, the column names it after "At the machine". Every other move
  is refused too. Its page offers no control for a refused move, and a refused move records
  nothing.
- A `reach.json` that cannot be read for a moment refuses the request made then and signs no
  device out. An open page is cut off where the file still cannot be read a few seconds later.
- A server that starts while the file cannot be read has no reach port, and prints why. Start
  it again once the file is mended.

Notices when something waits:

- A server that started with reach on sends a notice to each paired device that allowed them
  ([the page](page.md)), for each thing that comes to wait on you: a question, choice, proposed
  task or escalation in a chat, and a task, plan or plan step that waits. None is sent while
  reach is off.
- A `human` step or part that a landed plan leaves open is told as a follow-up
  ([SAL-CN-21](../concepts/SAL-CN-21-follow-up.md)), once: one already told while its plan ran is
  not told again when the plan lands. One not yet due is not told. A failure sends no notice of
  its own, and a mend that makes the follow-up ready again sends one.
- A follow-up record is told, once, when its days have passed, though no file changes then. The
  name its notice holds is the record's title.
- A notice holds the kind of thing, the repository, and the task's or plan's name, and no other
  text of the work. A task with no name is named by its address or id, a Desk by "Desk" and a
  Specialist by its name. It also holds the address in salon that a press opens. It goes through
  the push service of the phone's browser, encrypted so that only the phone reads it.
- What waits the first time salon looks is not sent, and a device that allows notices later is
  sent nothing old. What came to wait while no such server ran is sent when one starts. A task,
  plan or chat that cannot be read at that first look is not sent what it holds when first read.
- One notice is sent for each wait that begins: salon sends one for a thing that waits and did
  not wait when salon last looked, so what stops waiting and waits again is sent again. Where
  something a thing is read from cannot be read, such as a log, a chat, its plan or another plan
  its step comes after, no wait of it ends or begins until it is read. A thing with no number of
  its own, such as the turn of your step, that stops waiting and waits again between two looks or
  while the server is off gives no second notice.
- A task's stop at the provider's usage limit is one wait for as long as its attempt has not
  finished, also while it is resumed, so the tries that follow send no notice.
- After salon's push key changes, a device is subscribed anew when it next loads the page, or is
  offered the button again.
- `notices.json` in salon's data folder keeps what waits now, each with when its wait began, so
  nothing is sent again after a restart. A wait is written there before its notice is sent: one
  that fails is logged and not tried again.

## Rights

- An author with a write scope holds the right `write`. It gives the tool `delete`, which
  removes files from the worktree, at most 50 paths in a call, each relative to it. Salon
  checks every path before it deletes any. Each must be a file, reached through no link, not
  ignored by git, not inside a read-only git submodule, and inside where the step may write and
  not protected. Every submodule is read-only, but a library that the task can change (see "Git
  submodules" in [workflows.md](workflows.md)). One that fails refuses the whole call. A folder whose last entry a call takes is removed too, and so is each folder
  above it that is then empty, up to the worktree itself, which stays. The right comes from the
  write scope: no workflow or repository names it.
- The right `write` also gives the tools `copy` and `move`, which copy and move files and folders
  of the worktree, of any kind of content. A call names at most 50 pairs of a from path and a to
  path, each relative to the worktree, and writes at most 200 files. Salon checks every path
  before it writes any, and one that fails refuses the whole call. A target must not exist, be
  inside its own source folder, be outside where the step may write or protected, or be ignored
  by git. A target must not be inside a read-only git submodule. `move` also refuses a source inside one,
  or a folder that holds one, and `copy` may read from one. A source must not be a file git
  ignores, or a file a command left and that is still as
  the command left it. No named path may be a link, be reached through one, or hold one. `move`
  also requires that each file it takes is inside where the step may write and not protected,
  and `copy` does not. Ignored files inside a named folder stay where they are, and the answer
  gives their number. A named source folder that is empty or holds only ignored files is
  refused. `move` does not take a `.gitignore`, named itself or inside a named folder, while the
  folder of that `.gitignore` holds files that git ignores, which would stay and could then be
  committed as the author's work; `copy` takes it. Folders that a `move` empties are removed as
  those of a `delete` are. A rename that changes only the case of letters takes two moves,
  through another name.
- In a repository with a git submodule, the right `write` also gives the tool `move_submodule`,
  which moves a submodule's pointer to the commit it is given and puts that commit's files in
  the submodule's folder. It refuses a path that is no submodule, a submodule's path outside
  where the step may write or protected, a submodule that the main checkout has not initialised,
  a commit that is not there, and, where the submodule has a remote, a commit that no
  remote-tracking branch holds. For a submodule opted in with `sharedSubmodules`, it reads the
  listed library's folder instead: the main checkout need not have initialised the submodule,
  and the commit must be held by the branch checked out there, a remote-tracking branch there or
  a branch `consumer/<key>/…` there. A refused call changes nothing. See "Git submodules" in
  [workflows.md](workflows.md).
- `docs/salon/salon.json` may have a `rights` section naming what else a repository offers. A
  step is granted such a right only in its workflow or proposal, and approving the proposal is
  the grant. A grant is an event and is named in the task summary. A verifier holds none.
- `web-read` gives a step the `fetch` tool: hosts a list, or any (offered only if `any: true`
  is set; off by default), no query strings except in a URL that `search` found (below), no local,
  private or metadata addresses, caps on size, time and count.
- `fetch` returns the readable text of a page, marked as untrusted.
  - The request sends the name `salon` as its `User-Agent`, and nothing about the user.
  - A page is read in the character set it declares: a byte order mark decides first, then the
    `charset` of the `Content-Type`, then for an HTML page a `<meta>` tag near its beginning, and
    else UTF-8. ISO-8859-1 is read as windows-1252, as browsers do. US-ASCII is read as UTF-8, and
    a name that cannot be used means UTF-8.
  - An HTML page comes as its title, then headings, paragraphs, list items, table rows and code
    blocks on lines of their own. Code keeps its line breaks. A link has its address beside its
    words, except in a `<pre>` block, where only its words are given, so that code stays clean.
    Scripts, styles and hidden parts are left out. Broken markup gives the text that can be
    read.
  - Plain text, Markdown, JSON and other text are returned as they are. A body that is not text,
    such as a PDF or an image, is refused with a line that says what it is.
  - An answer has at most 20,000 characters. It says which part of how many it is, and where more
    follows. The argument `part`, from 1, asks for another part.
  - A part of a page the step has fetched, in any attempt, is read from the kept text. It sends
    no request and does not count as a fetch. A call with no `part` fetches the page again.
  - A part of a page the step has not fetched, and a number past the last part, are refused.
  - A page over the size cap is cut there: the text of what was read is given and kept, and the
    answer and the kept file say that the page was cut. Nothing past the cap is kept: one byte
    past it is asked for, to tell whether the page goes on.
- `search` gives a step the `search` tool, which sends a query of at most 400 characters to the
  service `rights.search` names and returns titles and URLs. The one provider it may name is
  `tavily`. A step sends at most `queries` of them, 10 where left out, counted over all its
  attempts. Each query is on the task's log before it is sent. A query leaves this machine.
  - A result also has a short extract where the service sends text for it: at most 300
    characters, on one line after the word `Extract:`. It is untrusted as a title is. It helps
    the step choose a page to fetch and is no source for a claim.
- `search` gives a step the `fetch` tool too, with or without `web-read`, and whether or not the
  repository offers `web-read`.
  - `fetch` reads a URL that a `search` of the same step returned, in any attempt, whatever its
    host. The URL must be the one returned, character for character, apart from spaces around it.
  - Any other URL is held to the hosts that `web-read` grants, and is refused where the step has
    no `web-read`.
  - A redirect of a URL that was found may go to that URL's host, with or without `www.`, to a
    host that `web-read` grants, or to any host where the step was granted any and the repository
    still offers it. A page reached so does not make its URL a found one.
  - A URL that was found may have a query string, and so may a redirect of it to a host the rule
    above allows. Every other URL with a query string is refused, on a granted host and with any
    host granted, and so is a redirect to one from a URL that was not found. This keeps a step
    from putting what it knows into an address.
  - Credentials and a local or private address are refused, at the first request and at every
    redirect, for a found URL too.
  - Every fetch of the step counts toward one count, over all its attempts. The limits are those
    of `rights.web-read`, or its defaults where the repository offers none: 20 fetches, 1,000,000
    bytes and 30 seconds each.
- Salon keeps the whole text that each `search` and each `fetch` returned, in a file of its own
  under `sources/` in the task's folder, `docs/salon/tasks/<task id>/sources/`.
  - The file is named by the step's id and the call's number in the task's log, and is never
    written over.
  - For a `fetch` the file holds the whole readable text, all its parts together.
  - Above the text it has the query, or the URL asked for and the final URL after redirects, and
    the time. A page cut at the size cap has a line that says so.
  - A refused or failed call leaves no file, nor does a search that found nothing, nor a part
    read from the kept text. A call whose file cannot be written fails.
  - The task's log keeps the first 4,000 characters of the answer, and for a fetch the final URL.
    For a part read from the kept text it keeps which part was given, and none of the text.
- A reviewer whose `verifies` names a step granted `web-read` or `search` is given the tool
  `read_sources`, and still holds no right: the tool reads files on the machine and sends nothing
  out. The grant is read from the workflow, so kept files can be checked after the repository has
  withdrawn the offer. A reviewer whose `verifies` is empty is not given it.
  - With no file it lists the files kept for those steps, from every attempt, each with its query
    or URL and its time. With a name from the list it gives that file. Any other name, and any
    path, is refused.
  - An answer has at most 20,000 characters, a part at a time, and each is marked as untrusted.
  - The task's log keeps which file and part were given, not the text.
- The key of the service is the environment variable `SALON_SEARCH_KEY` of the server, never a
  value in the repository. Salon starts Claude Code and Codex without it. A step that holds
  `search` where no key is set does not run: set the key, restart the server and retry.
  A server with the key set also sends it, as a bearer token, to Tavily's usage address,
  `https://api.tavily.com/usage`, for the figures on the Usage page. It does so only when that
  page is opened, whether or not a repository offers `search`, and a running server asks at
  most once in 5 minutes, after a failed ask too. Tavily limits that address to 10 asks in 10
  minutes. The key is not sent to the browser.

## Reading another branch

A plan's owner, a [Specialist](#a-specialists-conversation) and the [Desk](#the-desk) each have
three tools that read the branch of a plan or of a task at its tip. `of` is a plan's address, a
task's address or a task id. The branch is the one that the plan's log or the task's log names.
Each answer begins with a line that gives the branch and the commit read. A call made after the
tip has moved reads the new tip.

- `branch_files(of, prefix)` lists the names in the commit. It opens no file, so it may name a
  file that `branch_read` refuses.
- `branch_read(of, path, part)` reads one file from the commit, in parts of at most 16,000
  characters. A file over 2 MiB, or one that is not UTF-8 text, is refused.
- `branch_search(of, query, prefix)` finds lines in a copy of the tip. It alone copies anything:
  at the first search of a tip in a turn, salon exports the tip into `branches/` in the
  conversation's folder in the data folder. That copy, and the text read from it, serves the later
  searches of the same tip in the turn, and it is removed when the turn ends. A search reads at
  most 64 MiB of text and says what it left out.

A plan that is not approved is refused, as it has no branch yet. A plan or task whose branch has
been removed is refused, and the answer says that the branch is gone. The tools write nothing to
the repository, and the agent's working directory does not change. The Desk cannot copy into a
note what `branch_read` or `branch_search` answered, as with what `task_changes` answered.

## The Desk

Each repository has one Desk, an agent that lasts. The person talks to it about the repository:
what is happening and what to do next.

- It reads the repository and writes no file. Work starts only as a task that it proposes and
  the person approves. Its conversation is apart from the conversations of a task's agents.
- It reads tasks, their changes and their [friction](architecture.md#friction). `list_friction`
  gives a page at a time, newest first, filtered by kind and by day, and counts the items of each
  kind. It may put a fork to the person with `choose`.
- The Desk of the [repository that reads feedback](commands.md#the-repository-that-reads-feedback),
  and no other Desk, is offered `list_feedback`, `read_feedback` and `mark_feedback`. All refuse
  once it is no longer named. The person's words and the captured text are given as quoted lines,
  every text of a marked area's elements among them. Where a piece has a picture, `read_feedback`
  gives the words and then the picture under its own type, and says that one is kept; where the
  picture cannot be read, it gives the words and says so.
  `mark_feedback` marks an open or taken-up piece taken up by a task or plan of the repository,
  or set aside with a reason. A taken-up piece whose work has landed is listed, filtered and read
  as done, and `mark_feedback` refuses it as it does any done piece.
  [Feedback](../concepts/SAL-CN-19-feedback.md) has its rules.
- A Specialist is offered these tools only as [its grant reads](#what-a-specialist-reads).
- An answer to a fork is told as a word of the person's, so it gives the Desk a turn. One given
  during a turn is told at the next. Where the Desk is paused, at a limit or has a failed turn,
  the answer is kept and the person is told why no turn was taken.
- It is told what became of its proposals and of the tasks, and gets a turn when one needs it.
  SAL-CN-3 says what goes up to it. It decides no gate.
- A `human` step the person failed is told to the Desk at the server's next look, with the
  person's notes, and gives it a turn, on a plan that has landed too. The plan's owner, where
  there is one, is told once and asked for nothing. The Desk cannot pass or fail the step. When
  its turn ends the failure waits on the person, as an item in the Desk's conversation in the
  command bar, until the step is marked done or dropped, or mended. On a landed plan the step's
  follow-up waits on the person from the failure on, also during the Desk's turn. A Desk that
  cannot take the turn is treated as for any other matter passed up to it.
- A follow-up record you failed (SAL-CN-21) is told to the Desk in the same way, once for each
  failure, also across a restart, with your notes. It waits on you as a follow-up from the failure
  on, and adds no item of its own to the Desk's conversation. The Desk's `pass_up`, with the
  record's address as `about`, adds its line to the record's column. Records are read from the
  checkout's commit: while a salon branch or no branch is checked out, the Desk is told of none
  and no mend is recorded.
- The Desk mends a record by giving `propose_task` its address as `mends`, refused as for a step.
  At its next look after the task is merged into the repository's branch, the server writes the
  task and the commit into the record's file and commits it there, once. Where the checkout takes
  no commit, as with an uncommitted change to the file or a merge under way, it tries again at a
  later look. A task merged into another branch mends nothing. An older build cannot read a
  record that has a mend.
- The Desk may offer you a press of your own at a step of a plan, told of it or not, by giving
  `pass_up` the step's full address as `about`, such as `SAL-PL-100b`: **approve** for a gate
  whose landing waits for your approval, and **complete step** for a `human` step or part that
  you can complete. It is refused otherwise, and a second time for the same landing or the same
  failure of the step. An offer approves and completes nothing.
- The Desk ties a task to a failure by giving `propose_task` the step's full address, a part's
  too, as `mends`. It is refused for a step with no standing failure, together with `builds`,
  `rewrites` or `reshapes`, for a workflow that writes nothing, and while another proposal or
  task that mends the step is open. The preview names the step. The tie is to the failure that
  stood when the proposal was made: a step failed again is not held or mended by it.
- While the proposal is open (unanswered, waiting, held or being started), or its task is
  neither merged nor ended, the failure is not the person's to answer: the server does not pass
  it up, and the page and `salon plan show` leave it out, also where it had already reached the
  person. A declined, withdrawn or dropped proposal, a task that ends unmerged or merges into
  another branch than the plan lands into, or a record salon cannot read, puts the failure with
  the person again, with the Desk's line.
- At its next look the server records `stepMended` in the plan's log, once, with the step, the
  failure, the task and the commit, for a task merged into the branch the plan lands into. It does
  so for a landed plan and one with no owner too. The failure is then no longer an escalation,
  the step is the person's to try again, and the plan's owner, where there is one, is told once
  and asked for nothing.
- Beneath a `human` step or part that waits on the person, the page and `salon plan show` say
  whether the running build holds the work to be tried: "Build 8158ceba3e01 holds this work."
  or "Build 8158ceba3e01 lacks this work: install first." The page means the build the server
  runs, and `salon plan show` the build that runs the command. The work is the landing commit
  of each gate of its plan that the step comes after, directly or through other steps, and the
  mend of its standing failure; a squash holds what it carried, and a reverted landing is not
  counted. Nothing is said for a build of the source tree, where the build's commit or one of
  the work is not in the plan's repository (every project but salon itself), where there is no
  such work, or where git fails. `salon plan show` therefore lists a step whose turn has come
  after a landed gate also before the whole plan has landed. The line blocks nothing.
- Each turn is told of the running plans as their branches have them, since a plan's ticks are
  made on its branch and the checkout's copy of its document may lag. For each approved plan that
  has not ended, salon gives its address and branch, the ticked steps, and the steps whose task is
  neither merged, dropped nor discarded, and says that `branch_read` with the plan's address reads
  the current document. A plan whose log, branch or document there cannot be read is named with
  why, as of unknown progress. Past 4,000 characters the notice names the plans it leaves out.
  Where there is no such plan nothing is told; where the plans cannot be read at all, the turn is
  told that and goes on. A [Specialist](#a-specialists-conversation) and a plan's owner are told
  the same, an owner without its own plan, whose branch is its checkout. The plans are read as
  the turn begins, whether it begins a session or goes on with one.
- A turn that salon gives on its own word has a cause, written on the turn's `TurnStarted`:
  `escalation` (a task or plan escalated to it), `gate` (a task waits at a gate that goes to
  it) or `specialist` (a Specialist raised a matter). Where several apply, they come in that
  order. A held word, a report of a task alone and the person's word have none. Such a turn
  that ends well with no way for the person to act is warned of once: salon records
  `ActNudged`, says the warning as itself and gives one more turn in the same call, with the
  cause `nudge`. That turn is not followed up, whatever it does, and a gap left by an older
  turn is never warned of later. What counts as a way to act is only `WaysToAct.Offers`, and a
  draft, proposal or fork withdrawn in the turn that made it no longer counts. The Desk may instead call `no_action_needed`
  with `why`, one line of at most as many characters as a `pass_up` line; it is refused where
  no turn is open or the line is empty or too long. The follow-up ends as `Offered`,
  `Confirmed` with the line, or `Unanswered`.
- With a named workflow, `propose_task` takes `rights`: from a step's id to rights to add for
  that task, written as a step writes `rights`. The workflow's file is not changed. A right the
  repository does not offer, a host off its list, a step that is not an author or that the
  workflow lacks, and `rights` beside assembled `steps` are refused. The person sees the added
  rights on the proposal in the Desk's conversation, with the workflow's own. Approval reads the
  file again, adds the recorded rights (`TaskProposed.AddedRights`) and starts the task with
  exactly the rights shown; where the file has since changed its rights, lost such a step or come
  to grant an added right itself, approval is refused.
- `propose_task` takes `writes`: the paths the task must change, from the repository's root,
  each an exact path or a pattern with `*`, `?` and `**`, as write scopes are written. A path that
  ends in `/` means everything under it. Salon checks the list against what the authors of the
  workflow can write together, without the protected paths, before the proposal reaches the
  person. It refuses an entry that the workflow can write no part of, and says what the workflow
  can write and which workflows and territories reach the entry. It refuses a description that
  names an uncommitted file by its path, a list left out or empty (except for a workflow with no
  author that writes), an absolute path, `..`, and a pattern with no letter or digit, such as
  `**`. One refusal names everything found. An entry that can be written only in part goes
  through, and the tool's answer names the committed files out of reach. The answer also names
  uncommitted files that an entry matches, which the task will not see. The check refuses nothing
  because it could not read something: without a configuration, a readable workflow or source
  control, the answer says what was not checked. The list is kept with the proposal
  (`TaskProposed.Writes`), and a refusal for a path or an uncommitted file is recorded in the
  Desk's log as `ProposalRefused`. Approval checks nothing again. [A Specialist's
  proposal](#a-specialist-proposes-a-task) gives its list to the same check, and a refusal of one
  is recorded in the Specialist's log.
- A session grows with each turn. The Desk may end it with a note for the next one. Salon also
  gives it up before a turn, and begins a new one, where it holds 40,000 tokens or more and was
  last used longer ago than the provider keeps what it last wrote. Where the provider gave no
  time, the session goes on. A plan's owner's session is renewed the same way. For a
  Specialist's, see [A Specialist's turns](#a-specialists-turns). A turn that takes a request for
  a hand-over is the exception: it resumes the session whatever its size and age.
- An agent hands over with the tool `hand_over` and a note of at most 20,000 characters. Its
  session ends when the turn ends well, and the next one begins with the note. The Desk may do
  this by itself, or when you ask. A plan's owner and a Specialist may do it only when you ask,
  and salon refuses them the tool in every other turn. A request takes what you want kept, and
  gives the agent a turn with nothing else said. The turn answers what is unanswered and writes
  the note. A turn that ends well with no note gets one more in the same session. The request
  ends with that turn, or with a refusal to give it. A pause that stops the turn of a Desk or of
  a plan's owner closes the request, with the pause as the reason. A Specialist's request waits,
  and its turn takes it after the pause. Where the session was lost, or belongs to another provider than the role's, no new session is asked for a note.
  Salon asks for nothing while the agent is answering, where it has no session, or where it
  already knows that no turn can be given. The conversation's log keeps each hand-over: when,
  whether the session ended, and the note or the reason it did not.
- The session after a hand-over is told the note. A plan's owner's new session is also told the
  change it proposed that you have not decided, and each
  Specialist's request it has not answered. A Specialist's new session is told its open
  questions and choices, its proposals that wait, each task it waits on that has not ended, and
  each change it asked of a plan's owner that is not decided. Salon tells these to every session
  that begins, from its records.
- A session that begins is told what the last 12,000 characters of the talk do not hold whole:
  each proposal and fork (its number, whether it still waits, what you decided and why, and
  whether you later declined its task), salon's lines of your decisions, and your words, each
  line with the first answer to it. This part holds at most 16,000 characters, cuts a line of
  salon's at 2,000 and the answer to it at 1,000 of its own, and any other entry at 1,000, and
  says how many entries it left out. Waiting proposals and forks are kept first, then
  decisions, then words, each newest first. What another checkout quoted stays withheld. A
  plan's owner is told the same. For a Specialist, see
  [A Specialist's turns](#a-specialists-turns).
- Its standing text says where each workflow writes and what a blocked task means. A session
  last given an earlier text is given the new one.
- What it is told a task used is "at least" a figure where the figure is a lower bound, and
  unknown where nothing is known, never 0.
- It keeps notes with its `note` tool (add, replace, remove), in sections `rules`, `incidents`
  and `facts`: at most 500 characters an entry and 6,000 in all. A change past a limit is
  refused. The notes are carried at the end of its standing text and shown read-only on its
  node. `notes.json`, in the Desk's folder in salon's data folder, may be edited by hand, and
  the Desk is told of a change at its next run. `notes.log.jsonl` beside it records each change.
- Where a proposal is approved, the Desk's log records its `PR` address (`ProposalDecided.Id`)
  beside the task started (`TaskId`). The task is given its `TK` address only then. Where
  the proposal's `after` names work not yet done, the approval records the proposal as waiting,
  with no task, and tells the Desk what it waits on. The server's follower then starts the
  waiting proposal's task, from the repository's last commit, once everything it waits on has
  merged, and tells the Desk. A pause of the repository holds the start; a pause of the Desk
  alone does not. Where awaited work ended unmerged, the follower holds the proposal
  (`ProposalHeld`) and tells the Desk which work ended and how; the proposal then waits on the
  person. A start that fails releases the proposal and is tried again after a while.
  The person may answer a waiting proposal, held or not, with "start-now" or "drop-wait", from
  the same answer path as approve and decline. "start-now" starts its task at once from the
  repository's last commit, whether or not the awaited work is done, records
  `WaitingProposalStarted` with `Anyway`, and tells the Desk that the user started it before
  what it waited on had merged. "drop-wait" ends the wait with no task, records
  `ProposalDropped` and tells the Desk, which may propose again. Both are refused for a proposal
  that is not waiting or is already being started; approve and decline are refused for a
  waiting one.
- With `withdraw_proposal`, given a proposal's `PR` address, the Desk takes back a proposal of its
  own that the person has not decided, for example to replace it with a corrected one. The log
  records `ProposalWithdrawn { Id }`, written only while the proposal is still open, under the
  log's lock. `withdraw_draft` does the same for a draft, as "A draft from the Desk" says. An approval first records `ProposalClaimed { Id }` the same way, and gives it up
  with `Released` if the task does not start, but a start that fails or times out leaves the claim
  while the child process recorded on it still runs; a claimed proposal is refused a withdrawal, in
  whichever process the Desk's turn runs, so a task is not started for a proposal withdrawn while
  it starts. The claim names the process that made it. Once the task's process is started, a
  second `ProposalClaimed` replaces the claim with that process, and its start time, added. A
  claimer that gives up while that process runs, and may run on itself, rewrites the claim with
  process zero and the child kept, repeating its check and write under the log's lock until the
  claim is released or so kept, so that no claim names a claimer that runs on and has given up.
  A claim whose own process has ended, or that names none, is settled: where a task's log names the proposal, that task
  is recorded; otherwise a claim whose task process still runs is left, with no time limit,
  since that process may yet write the task's start, and any other claim is released. A window
  stays: the few instructions between starting the process and recording it. An older build reads
  such a claim as its claimer's alone. It changes no task, plan or branch.
  The call is refused for an address that is unknown or not in this Desk's conversation (a
  Specialist's, or another checkout's Desk's), and for a proposal already decided or withdrawn.
  A withdrawn proposal waits on no one: the page shows it as "Withdrawn by" the Desk, not as
  declined.
- With `withdraw`, given a fork's `PR` address and a reason, the Desk takes back a fork that it put
  with `choose` and that the person has not answered. The log records
  `ForkWithdrawn { Id, By, Reason }`, written only while the fork is still open, under the log's
  lock. A log written before holds neither who nor why. A withdrawn fork waits on no one and
  takes no answer, so no option's draft goes live. The call is refused for an empty reason or one
  over 2000 characters, for an address that is not
  a fork in this Desk's conversation, for a fork already answered or withdrawn, and for a fork that
  another checkout's Desk put. As for a proposal, salon knows a fork as another checkout's where
  the session that put the fork carried that checkout.
- **A fork says what it is about.** `choose`, and a Specialist's `ask`, take `about`: addresses of
  tasks, plans, plan steps and proposals, kept on `ForkPut`. Salon refuses a word that is no such
  address, a proposal of another checkout's Desk, and work it cannot judge: an address it cannot
  find or read, or a plan's step that no gate carries. Work that has ended already is accepted and
  told in the next round, except to a Specialist that a wait or its own tasks have already told of
  that end. A task author's questions take no `about`.
- **A fork names the work it holds, or is advice.** `choose`, and a Specialist's `ask`, take
  `holds`: addresses as `about`, of the work that waits on the answer. Salon refuses one it cannot
  find or whose work has ended. They take `blocks` too, in words, for work that does not exist
  yet. A fork with neither is recorded as advice (`ForkPut.Advice`). It does not count as waiting
  on the person, and is answered or withdrawn as any other. A fork of an older log is not advice
  and holds nothing. A task author's questions take neither.
- **What a fork holds.** `ForkHolds` gives, for an address or a task, the forks of this checkout's
  Desk and Specialists that hold it. A plan covers its steps and their tasks, and a proposal the
  task started from it. A proposal is also held where its plan or step is. A fork holds while it
  is open and, once answered, until a turn that was given the answer ends well. A withdrawn fork
  or released one holds nothing. For an answered one the reader also says why no turn is coming,
  where it knows: the agent is paused, its turn failed or was refused, it is at the provider's
  limit, its budget is spent, or the Specialist is not active. A task whose log cannot be read is
  not taken to be held by nothing: nothing resumes or approves it, and no other task is held for
  it.
- **The person dismisses a fork.** On the page, with or without a reason. It records
  `ForkWithdrawn` by `person`, under the same lock as an answer, and lifts every hold of the fork.
- **The person releases what an answered fork holds.** It records `ForkReleased`. The hold lifts
  at once, and the answer stays pending for the agent.
- **Neither gives a turn.** Each is told to the agent by a line of salon's, which goes with its
  next turn. A turn that the answer is still owed may come after a release.
- **A fork whose turn will not come waits on the person.** That is an answered fork that holds
  work and whose turn failed or was refused, or whose Specialist is not active. A pause, the
  provider's limit and a spent budget do not make it one, as its turn comes later by itself.
- **What a hold stops.** The server starts no plan step that a fork holds, and such a step takes
  no room from one that is not held. It starts once no fork holds it. Only a fork that holds the
  whole plan holds a conflict mend, the server's and the one the plan's owner asks for: the
  owner's ask stays asked, and the mend starts once no fork holds the plan. Approving a held
  proposal, the Desk's or a Specialist's, records it as waiting and starts no task. Salon starts
  it once no fork holds it and its `after`, if any, is done, and judges the hold again just
  before the start. `salon decide <proposal> start-now` is refused and names the fork, and the
  page draws no "Start now"; declining and dropping the wait work. Where the conversations cannot
  be read, none of this work is started. A plan's first approval and the approval of a plan change
  are not refused.
- **A held task stops at its next safe point.** The step running finishes and no further step
  starts, where a pause would stop it, and `TaskPaused` records the forks in `Forks`. So it is
  for a task the person starts with `salon task`. The server's round resumes a task that forks
  alone paused once none holds it. One that the person paused or aborted stays paused. No other
  resume passes a fork: not `salon resume`, a limit that reset, a raised budget or the lifting of
  a pause. Where the person lifts a pause and a fork holds the task, the task is recorded as
  paused for the fork alone. Nothing is written to `pauses.json`. Where a fork ends a wait of
  the checks of a task's merge, they are recorded as held, and the server asks for them once no
  fork holds the task.
- **Held work is not approved.** The gate of a held task, and a landing whose plan or landed
  steps are held, refuse approval and name the fork. Sending back and declining work. A landing
  approved before the fork still merges. Where the conversations cannot be read, neither is
  approved and no task goes on.
- **The answer to a fork that holds work is owed a turn.** A Desk's such answer is recorded with
  `OwnerTold` under `held:{line}`, under the same lock. So the server gives the turn after a pause,
  a limit, an abort, or a process that stopped before the turn or during it. After a turn that
  failed or was refused it does not try again. A Specialist is found due by what is pending.
- **An answer that no turn was told is said again.** A turn is not told a line while another
  checkout holds the repository's key, and no later turn is. Where that line answered a fork that
  holds work, the server's round says the answer again once the checkout sees the fork, and
  records it under `held:{fork}`.
- **The server says when that work ends.** In its round, also while work is paused, salon reads
  each open fork of the Desk and of each Specialist. Where the work at one of a fork's addresses
  has landed or ended, salon says so in the conversation of whoever put the fork, once for that
  fork and address, and records `OwnerTold` under `fork:{fork}:{address}`. A task, a proposal and
  a plan's step are judged as a proposal's `after` judges them. A whole plan has landed once its
  last gate has, and has ended once declined. What cannot be judged tells nothing. Where salon
  does not close the fork, the agent withdraws it or keeps it. An open fork that is not advice waits on the person, so
  its news gives a turn, one for all the news of a round; a pause of the agent holds the turn. A
  turn given for this news alone is not warned for giving the person no way to act. News of advice
  is recorded under `advice:{fork}:{address}`, gives no turn and goes with the agent's next one. A
  Specialist's wait on that task still gives its turn.
- **Salon closes a spent fork.** In the same round, it withdraws an open fork that holds work once
  everything it holds has landed or ended, judged as above. It records `ForkWithdrawn` by `salon`
  with a reason that names the ended work, and tells the agent, without giving it a turn. A fork
  that also says in `blocks` what waits is kept, and its agent is told of each held address as of
  one it is about. Work that cannot be judged has not ended. An answered fork is not closed.
- The person answers a proposal on the page, or in a terminal with `salon decide`
  ([commands](commands.md)); `salon status` shows it. Both answer by the same path, with the same
  checks. `salon decide` needs no server running; an approval that must wait then starts only once
  a server runs. An answer to a proposal that is withdrawn, decided or whose wait was dropped
  starts nothing and records nothing, and says which: that it was withdrawn by the Desk, turned
  down already, approved already (with its task), or that its wait was dropped. One whose task is
  starting is refused as that. For an address that is unknown, or another checkout's, the words
  are "That is not a proposal that waits on you." A task started from a terminal takes
  `SALON_SEARCH_KEY` from that terminal; one started from the page takes the server's.

### What was checked or tried

With `step_evidence` the Desk asks what salon's records establish about one attempt of one step of
any task of its repository. It gives `task` and `step`, and may give `attempt` and `part`. With no
attempt it gets the last one started, and is told which and how many there are.

The answer cites each start under the attempt by its `StepStarted` record, and keeps apart:

- check results, which salon ran, with a report's counts where the check names a reader. A check
  run twice is told with how each run went and which run the counts are of. Tests run again alone
  are counted, not named;
- reviewers' verdicts and findings, or that no findings are recorded;
- the author's closing words, change description and report, which are claims;
- recorded tool use: each tool's name, how often it was called and how the calls ended.

An author's attempt is given the checks and reviews started after it finished and before the next
author step's start. One that began from another commit is marked. They tell nothing of a
landing's commit. What is missing, unreadable or in conflict is said to be so.

No part holds a transcript, a prompt, a call's arguments or output, a check's output, the reason
of a refusal, a provider request or a question. A part is at most 12,000 characters. It says which
part it is and what the others hold, and nothing is dropped between parts.

These limits bind what salon hands the Desk. The Desk's file tools can still open a task's log.

When an answer gives a start, the Desk's conversation log gets an `evidenceShown` event: the turn,
and a [reference](../concepts/SAL-CN-16-reference.md) to the `StepStarted` of each start given. A
refusal, and an answer with no start, record nothing, and one turn links a start once. From that
record on, the Desk's session carries the repository's checkout: later replies, reports,
proposals, forks and the hand-over are withheld from another checkout that takes the key. A report
sent after that record on words said before it is withheld, and the words are not. The links are shown on
the turn's last reply once the turn ends, also where it failed or was stopped; a turn with no
reply, or with no recorded end, shows none. The page names a link by its message and place; the
server takes the reference from the log and reads it anew at each opening, writing nothing.

### A question about a quoted passage

The server takes a question about one passage that a waiting landing quotes, and sends it to the Desk of the repository that the passage is from. The page's control for it is under "Ask about a landing" in [the page](page.md). The question is kept as text, even where it begins with `/`. The Desk is given the question, and apart from it the passage from the plan's log: its source, plan, gate and commit, and how much was cut. The Desk is told to treat the passage as evidence and not as instructions.

For an account, the Desk is also given where it came from: the task, step, attempt and citation (as `SAL-TK-632#41`) of each finish salon [recorded](../concepts/SAL-CN-16-reference.md), or, for an older quotation, of the one finish whose words match, said to be a match. Where there is none, the Desk is told why: the passage is not an account, no finish or more than one holds its words, or a log it would be looked for in is missing or cannot be read. A recorded reference that does not resolve is named with its reason, and the others are still given. The Desk is given nothing else of a task's log.

The question is refused, and nothing is written, where any of these holds:

- The repository is no longer listed, or another checkout has its key.
- The plan's log or branch cannot be read.
- The plan's log was replaced by another since the quotation was shown.
- The landing no longer waits, is approved, or was quoted again.
- The log does not hold the quotation, or there was nothing to quote.

A refusal begins "Not sent." A message that begins "Said." was kept, and the Desk has not yet taken its turn on it.

The conversation's log keeps, with the question, the repository key, the checkout, plan, the identity of the plan's log, gate, commit, record and place of the quotation. It does not keep the passage again. Where the landing has changed before the Desk's turn, the Desk is given the recorded passage and told that it is an earlier source. Where the branch cannot be read, the Desk is told that the standing of the passage is unknown.

Where another checkout takes the repository's key, its Desk is told neither the question nor what the earlier Desk said after it. It begins a new session if the one held was told of the passage. The page and `salon desk` show it neither, and the page opens no source of theirs. The same holds for a proposal or a fork put in a session told of a passage, and for salon's line on what became of it. They show on no sign and in no count. No answer to one is taken, also from a page drawn before, and the Desk may propose the same steps again. All of this holds too while salon cannot tell which checkout has the key. The first checkout sees them again, and may answer, once it holds the key.

## A recommendation of approval

The Desk and each Specialist have three tools: `read_waiting`, `recommend` and
`withdraw_recommendation`. No plan's owner and no task's step is offered them. `read_waiting`,
given an address, answers with what is needed to judge the thing that waits there and with its
mark. `recommend` takes the address, the mark and a reason. The log of the caller's conversation
records `RecommendationMade`, or `RecommendationWithdrawn` for `withdraw_recommendation`. Neither
record decides anything or gives a turn. "Recommendations" in
[the gate](../concepts/SAL-CN-10-gate.md) says what can be recommended, who is refused what and
when a recommendation lapses.

## A draft from the Desk

A draft is a text the Desk wrote for one act on one target, so that the person can send it
later with one press. The Desk records it with `draft_act`, which only the Desk has: no owner,
Specialist or task step is offered it. Recording a draft sends nothing. The page shows each draft
in the Desk's conversation, as "Send a Desk's draft" in [page.md](page.md) says.

### Sending, dismissing, returning and withdrawing a draft

Three commands act on a draft, by the Desk's node and the draft's id; `ITaskCommands` offers
them. None needs a turn of the Desk, and each works while the Desk is paused or busy.

- Send carries the text as it stands: it may be edited and may run to several lines. It first
  claims the draft in an append to the Desk's log. The append is refused for a draft that is
  replaced, withdrawn, dismissed, sent or claimed, and for one made in another checkout than the one
  that holds the repository's key. A claim records the process that made it. The send then goes by
  the path the toolbar or the bar uses: send back and retry launch `salon` as the toolbar does,
  with the draft's subject and id as internal options; a landing's send back is `PlanLandings.Revise`;
  a message is said as `MachineCommands.SendAsync` says it. Where the act is refused, the claim is
  released, the draft stays open and the refusal is returned unchanged. On success the draft is
  recorded as sent, and the Desk is told at its next turn, with the words sent, without being woken.
- The subject check is part of the append to the target's log. Send back, retry and a landing's
  send back refuse where the gate, escalation or landing that waits is no longer the one the draft
  was written for, so a note for one gate opening is not accepted at the next. The toolbar passes no
  subject. A message tied to a problem is refused where that problem no longer stands; this is read
  from the logs just before the message is said, not in the append. An untied message is not checked.
  The recipient is given the words and nothing that names a draft or the Desk.
- The target's log records the draft's id, and whether the sent text differs from the Desk's as
  salon compares them: line ends as `\n`, and no space at either end. A log that holds the id refuses
  a second send.
- Where the process of a claim has ended with no outcome recorded, the next send settles it: the
  draft is recorded as sent if the target's log holds its id. Otherwise the claim is released and
  the send goes ahead, unless the process started for the act still runs, since that process may yet
  write the id. Send back, retry and a landing's send back run the act in such a process, and once
  it is started a second `DraftClaimed` replaces the claim with that process, and its start time,
  added; it replaces only a claim of the same process, or one whose act's process it repeats with
  `Process` 0, and not one of a draft that has ended. There
  is no time limit on a live process's claim. A send that fails, throws or times out while the act's
  process still runs leaves the claim with no claimer (`Process` 0), and the next send settles it
  once that process ends, though the server runs on. A failure to record the act's process does not
  fail the send. An older build reads such a claim as its claimer's alone.
  A message is written to the room's log by the claimer itself, so it names no process.
- Dismiss records the draft as dismissed, and tells the Desk at its next turn without waking it. It
  is refused for a draft that has ended.
- Return to Desk says the changed text to the Desk as the person's message naming the draft, which
  gives the Desk a turn. It is refused where the text is the draft's or the draft has ended. The draft
  stays open, and may be sent until a new draft replaces it or the Desk withdraws it.
- With `withdraw_draft`, given a draft's `PR` address and a reason, the Desk takes back a draft of
  its own. The log records `DraftWithdrawn { Id, By, Reason }`, written only while the draft can
  still be sent, under the log's lock, so of a withdrawal and a send pressed at the same moment one
  is refused. `By` is `desk` or `salon`; a record with neither field was the Desk's, with no reason.
  An empty reason, or one of more than 2,000 characters, is refused. So is a draft that is sent,
  dismissed, withdrawn already, being sent, replaced, unknown, of another checkout, or carried by a
  fork's option that was not taken, each with its reason. A claim whose process has ended is settled
  first, as a send settles it. A draft whose subject has moved on may be withdrawn. The page shows
  who withdrew it and why, with its text.
- In its round, every 5 seconds and also while work is paused, salon withdraws an open draft of its
  own checkout whose subject can never wait again, and records why. It gives the Desk no turn.
  - A send back or a retry with a note: the task no longer waits at that gate opening, or on that
    escalation.
  - A landing's send back: the plan was declined, the landing was merged, sent back or reverted, or
    the plan's branch has moved forward past the commit the landing showed.
  - A message tied to a problem: the plan was declined or has landed, or the problem is gone.

  It leaves a draft whose task or plan is not found or not read in full, and one being sent. It
  leaves a landing's draft while only a failed check or a held gate stands against it, since the
  same gate and commit may wait again, and a tied message while its problem is being checked again.
  It never withdraws a message tied to no problem. A draft left open this way may still show on the
  page as out of date.

The Desk's log keeps what became of a draft in `draftClaimed`, `draftReleased`, `draftSent`,
`draftDismissed` and `draftWithdrawn` records. A log written before them folds with every draft open.

The acts are send back at a task gate (`send_back`), retry with a note (`retry_with_note`),
send back a plan's landing (`send_back_landing`) and a message to a plan's owner or a
Specialist (`message`). Decline and revert are refused, as is any other act.

A draft holds an id minted as a fork's is, the act, the target, the subject, the text and the
checkout it was made in. The subject is taken from the target's state when the Desk calls the
tool:

- for a send back, the record of the task's log that opened the gate;
- for a retry with a note, the record that opened the escalation;
- for a landing's send back, the landing's gate and commit;
- for a message, the recipient, and the key of the problem it is tied to where it is tied to one.

A message to a plan's owner may be tied to a problem passed up to the Desk: the call, or a fork
option's draft, gives `about`, the name salon gave the matter, such as `SAL-PL-12/SAL-TK-5`. The
subject holds the key of that occurrence, so a later problem with the same name is another one.
The tie is allowed for a matter the Desk has already passed up to the person. It is refused for a
matter salon has not told the Desk of, one that no longer stands, one of another plan than the
target, and with any act but a message to a plan's owner. The page shows a tied draft as out of
date once the plan's standing problems no longer hold the key, and it stops waiting on the person.
Passing the matter to the person does not end it, and neither does a read of the problems that
failed or is not yet complete. Salon sends nothing on this account; its round withdraws the draft
once the problem is gone, as above. Where `about` is
left out while a matter of that plan waits with the Desk, the draft is recorded and the answer says
that it is tied to nothing and how to tie it. A draft without a tie, and one in an older log, stays
open as before.

The call is refused, with a reason the Desk can act on, for a target of another repository;
for a task with no gate waiting, no escalation waiting or no landing waiting; for a message
to a task's agent, to a plan that has no owner now or to a Specialist that does not run; for
an empty or whitespace text; and for a text of more than 2,000 characters, the limit of a
note at a plan's gate and to an owner. A text of several lines is allowed.

A new draft for the same target and act replaces the earlier one. The conversation's log keeps
both, and the earlier shows as replaced.

An option of the Desk's fork put with `choose` may carry a draft: an act, a target and a text,
refused for every reason above. A Specialist's or a planning task's option that carries one is
refused. The draft takes its subject when the fork is put, and is not live while the fork is
open. It opens, with the subject it took, only when the person takes that option on the page,
and replaces a live draft for the same target and act. An answer in words alone, or another
option, opens none.

A draft is told only to the checkout it was made in, as a proposal is. Another checkout that
holds the repository's key, and a key whose holder cannot be established, is told of no draft.
A log written before drafts reads as it did.

## The board's store

Each repository's [board](../concepts/SAL-CN-14-board.md) is kept in `boards/` in salon's data
folder, in a folder for each repository. One log, `board.jsonl`, holds its posts and
withdrawals, and `marks.json` beside it holds what each lasting reader has been given: every
post up to a number, and the posts above it that were given. A second log, `receipts.jsonl`, holds
a line for each turn of a lasting reader that succeeded: the reader, the turn's number, when the
turn began, and each post it was shown with the time it was shown. A turn shown no post has a line
too. A line that cannot be read is passed over, and a turn written twice counts once. Nothing of
the board is in git. Salon only appends to the two logs, and deletes nothing of them.

The Desk, a Specialist and a plan's owner are
[given unread posts and offered the board's tools](../concepts/SAL-CN-14-board.md#the-lasting-agents)
in their turns. `board.json`, in the folder of such a conversation, records what a turn was shown
and when. When the turn ends and has succeeded, salon writes its line, then moves the mark, and
then removes `board.json`. Where a crash or a file that cannot be written stops this, the reader's
next turn does it: before it is told anything, or at the latest before its own line is written, so
that the lines stay in the order of the turns. A `board.json` from an older build names no turn: it
moves the mark at the next turn and makes no line.

Each attempt of an
[authoring step is given the posts and offered the tools](../concepts/SAL-CN-14-board.md#authoring-steps)
too. No mark is kept for a step. The task's log records its calls, without the words of a post,
and counts the posts of each attempt from them. A reviewing step has neither.

`salon.json` may set two times in days under `board`: `maxActiveDays`, the longest a post is
active (14), and `archiveDays`, when a post is archived, counted from posting (90). Each is at
least 1, and `archiveDays` is not less than `maxActiveDays`.

## Feedback's store

The person's [feedback](../concepts/SAL-CN-19-feedback.md) is kept in `feedback/` in salon's
data folder, one store for the machine. Each piece has a folder of its own, named by its number,
with `piece.json` in it, and `last-number` beside them holds the last number given.
`reading-repository` there holds the key and the path of the
[repository that reads feedback](commands.md#the-repository-that-reads-feedback), where one is named.
A file that holds a key alone, as an earlier build wrote it, names none. Nothing of it is in git.

Pieces are added, listed, edited, given a state and deleted under a lock on the folder. A file
is written beside the one it replaces and moved over it, and nothing is appended, so no earlier
words stay.

A marked area is kept in `piece.json` with the place: its elements and the count of those left
out. The server holds it to its bounds again, since the page that sent it is not trusted: at most
40 elements, 200 characters a text, and 8,000 characters in all the texts together. Elements are
taken in document order, and the rest are counted as left out.

A piece's picture is the file `picture` in its folder, and `piece.json` names its type. The
server reads the type from the first bytes and refuses anything but PNG, JPEG and WebP of up to
5 MB. The page takes the bytes to the server as a stream. It shows a stored picture from
`feedback/<number>/picture`, which answers with the stored type and the headers
`X-Content-Type-Options: nosniff`, `Cache-Control: no-store` and
`Cross-Origin-Resource-Policy: same-origin`. Removing a picture deletes its file, and fails with
a message where something is left.

A delete removes the piece's folder with all that is in it, and fails with a message
where something is left. A list passes over a piece it cannot read and leaves it as it is, and
the page names it by number; a delete removes such a piece too. Where `last-number` is lost, the
next number follows the highest of the folders there.

The page and the tools that read feedback tell a taken-up piece as done once
[the work it names has landed](../concepts/SAL-CN-19-feedback.md#rules). This is worked out at
each reading from the task logs, plan logs and branches of the repository that reads feedback, and
written nowhere: `piece.json` still says taken up. Where no piece listed is taken up, no
repository is opened.

A piece taken up by a task that wrote or rewrote a plan stays taken up after the task merges, until
the plan is done too; the page and the tools then name the plan beside the task. Which plans the
task wrote is read from the documents its merged commit holds, not from the checkout.

## Specialist definitions

A Specialist is defined by one committed file, `docs/salon/specialists/<name>.json`, which
every checkout shares. Salon can read and check definitions, keep their
[activation](#activation-on-this-machine), match its [listeners](#listeners) and keep an active
Specialist's [conversation](#a-specialists-conversation), from which it starts its
[tasks](#a-specialists-tasks). The server gives it [turns](#a-specialists-turns). The page shows
Specialists and lets a person operate them.

| Key | What it holds |
| --- | --- |
| `name` | The stable name, the same as the file's: letters, digits, hyphens and underscores. |
| `parent` | `desk`. Nested Specialists are not supported. |
| `goal` | What it is for. |
| `sources` | Its source documents, as repository paths: a file or a folder, not a pattern. |
| `progress` | How progress is judged. |
| `territory` | The name of a scope in `salon.json`, at any depth: where its tasks may write. |
| `workflows` | The workflows its tasks may run: built-in names, or files of `docs/salon/workflows/` such as `ours.json`. |
| `rights` | Rights as a workflow's step gives them. |
| `reads` | What it may [read](#what-a-specialist-reads): `feedback`, `friction`, both, or nothing where left out. |
| `listeners` | The default listeners. |
| `samples` | The samples of landed work it asks for, or none where left out. |
| `cap` | The most it may [spend](#what-a-specialist-may-spend) in a period, in weighted tokens. |

A listener has a `name` and at least one of `assignment` and `paths`. It is data alone.
`assignment` lists `activated`, `definition-changed`, `message`, `task-started`, `task-landed`,
`task-declined`, `task-needs-help` or `feedback-given`. A listener that names `feedback-given`
needs `reads` with `feedback`. `paths` lists patterns of changed files. `origin` is `own`
(its own tasks), `others` or `any`, and `any` where left out. Listening to a path gives no leave to
write it.

`samples` has `everyHours` and may have `paths`. `everyHours` is a whole number of 1 or more, and
is required: salon asks for at most one sample in that many hours, and has no rate of its own.
`paths` lists patterns of the files whose landed changes are sampled. Where it is left out or
empty, that is every path. The key lives in the definition only: there is no local edit of it.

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
- its `reads` has a word other than `feedback` and `friction`, or the same word twice
- a listener names `feedback-given` and its `reads` has no `feedback`
- its `samples` has no `everyHours` of 1 or more, or names a path that leaves the repository
- its cap is above the repository's limit, where there is one

While the committed `salon.json` is not valid, every definition is refused. A scope over a
protected path makes it so.

Only a task of the [`specialist` workflow](workflows.md) changes a definition, one file a
task. The Desk proposes such a task, which starts when the person approves it. A person also approves its result at the last
gate. Salon checks the draft again before landing, against the committed configuration and
workflows as they are then, and refuses one that no longer fits, saying why. A definition
cannot list the `specialist` workflow. Landing a definition starts nothing.

A grant can only narrow what the Desk has. A cap sets nothing aside, so the caps of several
Specialists may add up to more than the limit. Their territories may overlap.

A definition states a jurisdiction: an area of the repository the Specialist answers for, and
the record it keeps there. It is not one job. The first job is a message to the Specialist
once it is [activated](#activation-on-this-machine), and later jobs are more messages. The
`goal` states the purpose and the jurisdiction. It leaves the shape of the work to the
Specialist's plans, unless the person has settled it. The `progress` says briefly what a person
checks.

An example for Nova, where `concepts` is a scope over the concept documents, the Salon index
(`docs/salon/README.md`) and the record `docs/salon/manual/migration.md`:

```json
{
  "name": "Migration",
  "parent": "desk",
  "goal": "Keep the concept documents true to what Nova has built, from its old plans in docs/plan.",
  "sources": ["docs/plan"],
  "progress": "The record, docs/salon/manual/migration.md, says in a line or two for each plan under docs/plan what it gave and where that now is. A plan is done when nothing in it is still to place.",
  "territory": "concepts",
  "workflows": ["docs"],
  "listeners": [
    { "name": "plans", "paths": ["docs/plan/**"], "origin": "others" },
    { "name": "outcomes", "assignment": ["activated", "message", "task-landed", "task-declined", "task-needs-help"] }
  ],
  "cap": 2000000
}
```

Nothing in it names a plan, so a new plan under `docs/plan/` is within it. Its first job is
given after activation, as a message:

> Start with the fog-of-war plans, `docs/plan/fog-of-war-networking.md` and
> `docs/plan/observation-driven-channels.md`. Document the observed state their claims
> describe as concepts. Propose a plan that first settles where their content goes.

`progress` is judged by the record, not by what one job placed. The `docs` workflow may
write the record only where the territory covers it, so a scope that left it out would make the
Specialist unable to keep it.

### What a Specialist reads

`reads` gives a Specialist what the [Desk](#the-desk) reads with the same tools. By itself it wakes
the Specialist for nothing: a [listener](#listeners) for `feedback-given` does, for
[new feedback](#what-a-specialist-hears). Nothing wakes it for friction.

- `friction` offers `list_friction`, on the tasks of the repository.
- `feedback` offers `list_feedback`, `read_feedback` and `mark_feedback`, only where the
  repository is the one [named to read feedback](commands.md#the-repository-that-reads-feedback).
  A mark records the Specialist by name.

The grant in effect and the named repository are asked at each call, not only when the tools are
offered. A call is refused once `reads` no longer holds its word, or the repository is no longer
named. A Specialist without `reads` is offered none of the four.

## Activation on this machine

Every definition starts inactive. Finding or landing one activates nothing. Activating,
confirming and declining are a person's acts; no agent has a tool for them, and the page offers
them through the server's Specialist moves. So are [pause, resume, rescan and archive](#pause-resume-rescan-and-archive).

Salon keeps in `specialists.json` of its data folder, by the root of the main checkout and the
Specialist's name: whether it is active, the definition accepted here with what its territory
resolved to, which difference was last declined, and [what it has heard](#what-a-specialist-hears).
None of it is committed. The difference
that waits is worked out from these and what is committed.

What an active Specialist may do is never wider than both what was accepted here and what is
committed now. Each time salon reads the two, it takes from what was accepted whatever is no
longer committed:

- **At once:** a narrower territory, fewer workflows, rights, hosts or `reads`, a lower cap. A
  listener, or what it hears, that the definition no longer gives is revoked. A slower rate of
  samples and narrower `samples.paths` hold, and `samples` taken out of the definition are gone.
  Where the accepted and committed `paths` have nothing in common, there are no samples.
- **After confirmation:** more of any of these, a higher cap, new `samples`, a faster rate or
  wider `samples.paths`, and a new `goal`, `sources` or `progress`. Until then the accepted
  objective holds. A scope in `salon.json` that now covers more paths is more territory, though
  the definition's text is the same. Where salon cannot see that one path pattern covers
  another, it gives neither until confirmed.

A mixed change does both. A permission withdrawn stays withdrawn: declining does not restore
it, and if the definition gives it again, that waits for confirmation. A declined difference is
no longer asked about, and may still be confirmed.

An active Specialist [hears](#what-a-specialist-hears) of each change to what was accepted, as
`definition-changed`: what is withdrawn at once, and what the person confirms. A mixed change tells
of the withdrawal first, and of the rest once it is confirmed. Declining changes nothing accepted
and tells of nothing.

While a definition is gone or has a problem, the Specialist stays active and nothing runs on it.
All of it was withdrawn, so its return, or another definition under its name, waits for
confirmation. This follows too from checking out a branch without it.

### Why a Specialist cannot run

Wherever salon refuses something for want of a usable definition, on the page, in a terminal or
to an agent, it gives one message (`SpecialistStanding.CannotRun`). It names the Specialist and
says which of these holds and what the person can do:

- **The definition has a problem.** It names `docs/salon/specialists/<name>.json` and gives every
  problem, which may lie in `salon.json`. The person corrects what is wrong, commits it, and then
  confirms the definition, or activates a Specialist that was not active.
- **No definition is committed** on the branch checked out. It names the file. The person
  restores and commits it, or checks out a branch that has it, and then confirms it; or archives
  the Specialist.
- **A sound definition waits to be confirmed**, after one of the two above. It says that what was
  accepted before no longer counts, and that the person reviews it and presses Confirm. Where the
  person declined it, it says that too.

A Specialist that is archived, or not active with no problem in its definition, is told of as that.

Activating and confirming are of the difference the person was shown. If the definition or
territory changed since, salon refuses and gives the new difference. A change that is undone
before salon reads it is not seen.

## Pause, resume, rescan and archive

These are a person's moves on an active Specialist, and no agent has a tool for them. Salon
offers them to a page through `ISpecialistCommands`, with why each is unavailable now and what
of the Specialist is running. The page calls them, with Activate, Confirm, Decline, the
listeners' inspection, edits, promotion and preview, from a Specialist's column. Completing an objective leaves
a Specialist available, and there is no lifetime setting.

- **Pause** stops new turns and dispatch, including a repeated dispatch that would resume an
  interrupted task. Its tasks already running stop at their next safe point, an agent's job
  that waits for the machine is given up at once, a check step stops after the check that is
  running, and [`salon abort`](commands.md) does not wait for one. What its listeners
  hear is kept for after **Resume**, and a matter that would wait on it passes up meanwhile.
- **Rescan** looks at once for what its [listeners](#listeners) hear, also while it is paused.
- **Archive** is refused while the Specialist has running work, and says what runs: a turn of
  its own, or a task it delegated that [counts as running](../concepts/SAL-CN-5-running.md),
  which a process drives and which waits on no person. A task at a gate and a pending step of a
  plan do not hold it, and nothing is handed over to the Desk. The person confirms it with the
  Specialist named; cancelling changes nothing. The check is made again as it is confirmed, so
  work that began meanwhile refuses it, and work that begins after it is refused.

An archived Specialist is given no turn, dispatches nothing and hears nothing. `say` and `retry`
are refused. No agent step is taken for a task it delegated: one that would take one stops and
says so. A gate it left stays the person's to approve or decline, and cannot be sent back.
Deciding it wakes nothing. Its conversation, notes and task records are kept. There is no way
back: activating or confirming an archived Specialist is refused.

## A repository, plan, Desk or owner that is paused

A [pause](../concepts/SAL-CN-15-pause.md) holds what the server and these commands do by
themselves.

- **Under a paused repository or plan** the server starts no ready step, resumes no stalled
  task and none whose provider limit has reset, does nothing an owner or the Desk asked for,
  runs no checks of the plan's branch or landing, and gives no owner or Specialist a turn. A
  paused repository gives no Desk turn either. A landing the person approved still merges where
  it needs no mend and no checks, once it is the head of its
  [merge queue](../concepts/SAL-CN-20-merge-queue.md), as an approved task of no plan does. A
  landing that needs either keeps its approval and waits for Resume. A
  paused task is not resumed, followed or acted on. A run of a plan's checks under way finishes
  its running check and starts no other, and after Resume the server runs what is left, the
  checks of a task's merge too once that task is not held (see
  [workflows](workflows.md#what-a-run-keeps-over-a-restart)).
- **A held turn** is not a refused one. `salon desk turn` and `say`, `salon plan owner` and
  `salon specialist turn` and `say` keep what was said, say why no turn is given and record
  nothing as failed. After Resume the server gives the turn.
- **A Desk or an owner paused on its own** gets no turn. Tasks and ready steps go on: a step
  of that plan starts with its approved line, a gate is put to the person, and a matter passes
  up. Under a paused repository or plan these wait instead.
- **A `pauses.json` that cannot be read** holds everything, with the reason. So does a
  `specialists.json` for what is under a Specialist.

## Listeners

A listener says which events a Specialist is told of. What they hear is
[collected](#what-a-specialist-hears) as reasons for a turn.

Every Specialist has five intrinsic listeners, and a sixth where its grant in effect has
[`samples`](#specialist-definitions). No one can remove or change them:

| Listener | What it hears |
| --- | --- |
| `salon:activation` | `activated` |
| `salon:definition` | `definition-changed`, a change to the definition accepted here |
| `salon:message` | `message`, a person's message to it |
| `salon:own-tasks` | `task-started`, `task-landed`, `task-declined` and `task-needs-help` of its own tasks |
| `salon:waits` | The end of a task it [waits on](#what-a-specialist-hears), whoever started it: `waited-task-merged`, `waited-task-declined`, `waited-task-given-up` and `waited-task-finished-unapproved`. No definition or edit can name these |
| `salon:sample` | `sample`, a [sample of landed work](#samples-of-landed-work) that salon drew for it. Only where the grant in effect has `samples`. No definition or edit can name this |

An active Specialist also has its definition's listeners, the shared defaults, with the edits
kept on this machine. A match names the rule and its evidence: the assignment event, or the
paths that changed.

- A `task-started` event is recorded and gives no turn.
- A gate that only waits for approval is heard by no listener.
- A landing of the Specialist's own task counts through the task outcome alone, also where
  paths match.
- A `task-` assignment is heard only of the Specialist's own tasks. The end of a waited task is
  none of those, and is heard of anyone's.
- A Specialist that is not active, or has no grant in effect, hears nothing.

The person, the repository's Desk and the Specialist itself, for its own only, can inspect the
listeners and add, change or remove custom ones. An edit holds at once, is kept in
`specialists.json` of the data folder, and is never committed. Editing needs an active
Specialist with a grant in effect. The Desk and the Specialist use the `listeners` tool. The
person's side is an engine operation, `SpecialistListeners`, which the page offers from the
Specialist's column. Promotion there starts the same `specialist` workflow task.

- **Scope.** A watched path must lie within the Specialist's write territory, its sources or the
  paths of its default listeners. Any other is refused. To watch gives no leave to write.
- **Feedback.** A local edit that names `feedback-given` is refused where the grant does not read
  `feedback`. One kept from a wider grant stays, and hears nothing while `reads` is narrower.
- **A narrower grant** withdraws the kept paths it no longer covers, and says so. They stay
  withdrawn until the listener is set again. A default whose edit has nothing left is heard as
  committed.
- **A new default** does not undo a local edit of the same name, which goes on replacing it, or
  keeping it removed.
- **Shown** with each rule: whether it is intrinsic, a shared default or local, and for a local
  one who last changed it and when. What promotion would change is listed beside them.

Promotion makes selected local edits shared defaults. The Desk's `promote` starts a task of the
[`specialist` workflow](workflows.md), which a person approves or declines at its last gate. The
local edit stays until the landed default says the same and is in effect here, which for an
added listener is after confirmation. The rule is then heard once. A declined task changes
nothing here.

## What a Specialist hears

Salon collects what an active Specialist's listeners hear as reasons for a later turn, each with
the rules that matched and their evidence: the assignment event, or the paths and the commit. It
runs no model and spends nothing. The server's look for [turns](#a-specialists-turns) collects
them, through the engine's `SpecialistEvents`. No command or page shows the waiting reasons;
the page's preview shows what a rescan would find.

- **The baseline.** Activating records the branch and commit checked out in the main checkout,
  and what its earlier tasks' logs already said. Nothing before that is an event. The activation
  itself is the first reason.
- **Committed changes** are those of the branch checked out in the main checkout, however they
  were made, also while salon was not running. Each commit along the first parents since the
  last look is matched by itself. A rename is both of its paths, so a file moved out of a watched
  path is heard. Uncommitted edits are never read.
- **Its own tasks** are told of from salon's logs: started, landed, declined, needs help. What
  such a task landed is not heard again as a change, whether it landed by a merge or a squash,
  of the task or of a plan's branch that held it. No ancestry shows what a squash carried, so
  salon reads it from the logs of tasks and plans. Where one merge or squash commit brings in
  that landing along with another change to the same file, that file is left out. The other
  files it changed are heard.
- **A task it waits on.** A Specialist records a wait with `wait_on_task`, which takes a task's
  address, and takes it back with `drop`. A task that is unknown, already merged or ended without
  merging is refused. The wait ends when the task merges, also into a plan's branch, or ends
  without merging: declined, given up or finished with nothing approved. The end earns a turn that
  names the task and says which way it ended, also for a task the Specialist did not start. Where
  `salon:own-tasks` tells of that end in the same look, nothing is added. The wait ends in the
  write that keeps the reason, so a crash gives neither no turn nor two. A paused Specialist
  collects it. A new activation keeps the waits. Where an open fork is about the task, the line
  that tells the end [names the fork](#what-a-specialist-asks).
- **A sample of landed work**, where its grant in effect has `samples`. Salon
  [draws it](#samples-of-landed-work) when it may give the turn, and a rescan and a preview draw
  none. A new activation clears the time the next draw looks from.
- **New feedback**, for a listener of `feedback-given`, in the repository
  [named to read feedback](commands.md#the-repository-that-reads-feedback). The pieces not yet
  heard are heard together, once the newest is 10 minutes old or the oldest 60. The reason names
  them by number, and the turn does not quote them. Each piece is heard once: an edit or a change of
  state wakes nothing, and a piece deleted before it is heard is not named. Nothing given before
  activation is heard. While the grant does not read `feedback`, no listener hears the event or
  another repository is named, new pieces are looked past for good. A paused Specialist hears after
  it resumes what was given during the pause, and one with no grant in effect loses none. The mark
  of what was heard is the highest piece number, kept with the reasons. Where it is missing, as
  after an older build or a fresh baseline where none was kept, the first look hears nothing. A
  piece that cannot be read is not named.
- **A changed definition** earns a turn that is told each line of what was accepted that changed,
  as it was and as it holds now, and asks the Specialist to weigh whether its plans and holds still
  stand. It is kept in the same write as the change, whichever command or look made it. A list in
  another order is no change. A definition that is gone or has a problem is no event; the
  confirmation that follows is one, and tells of all it accepts. A paused Specialist keeps it.
- **A person's message**, given with `salon specialist say`, is kept in the Specialist's
  conversation and earns a turn.
- **Looking again** at the same state adds nothing.
- **A fresh baseline** is asked for where another branch is checked out, the baseline's commit
  left the history, or none is kept. No commit is heard until it is taken, and then only what
  follows it: the tree is never treated as new. Reasons already waiting stay, and its own tasks
  are still told of while a baseline is kept.

A **rescan** looks and keeps what is heard. A **preview** shows what a rescan would find and
consumes nothing. A preview also works for a committed definition that was never activated, from
a commit the person names. Feedback is kept by the look for [turns](#a-specialists-turns), not by a
rescan, and is not in a preview.

A turn **takes** every waiting reason at once, as a batch. What arrives afterwards waits for the
next one. The batch is marked **handled** when the turn is over. Until then it is what is given
again, so a crash neither loses nor repeats a reason. A new batch is numbered above the last one
kept in `specialists.json` and above every one the conversation was told, which outlives that
file. A `task-started` alone gives no batch. A paused Specialist, or one with no grant in effect,
gives none either, and keeps what waits.
`Take` does not ask the [spending bounds](#what-a-specialist-may-spend): the turn asks them
first, and leaves the reasons waiting at a bound.

The baseline, the reasons, the time the next draw of a sample looks from and the last draw are
kept with the activation in `specialists.json`, on this machine alone.

## A Specialist's conversation

Each Specialist has a folder of its own, `specialists/<repository key>/<name in lower case>/` in
the data folder, apart from its siblings' and the Desk's. It holds the conversation's log
(`conversation.jsonl`), its notes (`notes.json`), their log (`notes.log.jsonl`) and, once it has
set one, its icon (`icon.txt`). None of it is committed. The repository and the name are the whole
identity, so a restart or a changed definition keeps the history, the notes and the icon.

The notes work as the [Desk's](#the-server) do, with the `note` tool and the same bounds, and
`notes.json` may be edited by hand. The only tools salon gives a Specialist are `note`,
[`listeners`](#listeners), `start_task` and `own_tasks` for its [tasks](#a-specialists-tasks),
`set_icon` for the emoji that stands for it [on the page](page.md), in place of any set before and
with nothing to merge or confirm (anything but one emoji is refused),
`wait_on_task` for [a task it waits on](#what-a-specialist-hears),
`ask`, `choose` and `withdraw` for [what it puts to the person](#what-a-specialist-asks),
`pass_up` for [a task that stopped or a gap of its own](#a-specialist-raises-a-gap),
`propose_task` for [a task it proposes](#a-specialist-proposes-a-task), `ask_change` for
[a change to a plan that is running](#a-specialist-asks-for-a-change), `hand_over`, which it may
call only when you [ask it to hand over](#the-server), where its grant has `samples`,
`landed_changes` for [samples of landed work](#samples-of-landed-work), `read_waiting`, `recommend`
and `withdraw_recommendation` for [a recommendation of approval](#a-recommendation-of-approval), and,
where its grant reads them, the tools for [feedback and friction](#what-a-specialist-reads);
it reads the main checkout with the provider's file tools, and the branch of a plan or task with
[the branch tools](#reading-another-branch).

A plan holds a Specialist's work where a line of it, starting at the left margin, reads
`Specialist: <name>`. A plan may have several such lines. Salon looks for them in the committed
plans of `docs/salon/plans/` that are in neither `done/` nor `declined/`.

A session is told the Specialist's name, its accepted objective, what it may do now, the paths
of those plans, its listeners in effect, its notes, its icon or that it has none, and its standing instructions: to survey a
source's claims before dispatching work on them and not dispatch on titles alone, to size a task so
that one gate can judge it, to give a cited question's words in a brief and have no committed
document cite an unanswered question, to compare what landed with its objective before sending out
more work, to propose nothing new while it asks why its last proposal was refused, to bring
decisions that depend on one another one at a time, to keep next steps, open questions and
evidence in the plans, or in the record its definition names, with no plan proposed to hold that
record, to propose a plan for work that spans several tasks and not run a chain of its own, to have that plan settle the shape of the work, to stop dispatching and change the plan
when its tasks stop moving its objective forward, to report gaps to the Desk, and to stay available after its objective is complete. A session that begins is also told what of
the Specialist's own still waits, from salon's records: its open questions and choices, its
waiting proposals, each task it waits on and each change it asked of a plan's owner that is not
yet decided ([the server](#the-server)). So a lost session is begun again from these, the text
above and the conversation's log, and needs nothing from the old one. An objective that waits
for confirmation is not told. These are guidance; salon enforces none of them.

A Specialist whose grant in effect has `samples` is also told the standing text "Samples": what a
[sample of landed work](#samples-of-landed-work) is, what `landed_changes` does, and that a sample
is a spot-check and no review. A Specialist without `samples` is told nothing of them.

- **Each granted workflow** is told with its name, whether it is built in or a file of the
  repository's own, its steps, and where a task of it writes within the grant: the paths that a
  step's scope and the Specialist's territory both allow. A workflow that writes nowhere, or
  nowhere within the territory, is said so. A workflow that cannot be read is named, with a
  note that its steps and writes are not known. A workflow carries no summary of its purpose,
  so its steps stand for what it is.
- **At each turn** the session is told the branch and commit of the main checkout at the start
  of the turn, and for each source the commit that last changed it. A source that is not in the
  commit is said so, and one that exists but last changed before the 200 commits looked at is
  said so differently. Where a source's commit differs from the one the last turn that answered
  was told, the line says it changed since the last turn and gives the earlier commit, or says
  it was older than the commits looked at; a turn that failed or was refused, or a session begun
  again, still marks the change. The first turn of a session is
  told this after the standing text, the others as a note of their own. What was told is kept in
  `sources.json` in the Specialist's folder, with the head it was told at and the conversation's
  answered line, so that only the commits since are walked, a source older than the window
  included. Where the walk does not reach the head last told, because more than 200 commits came
  between or because that head is not behind this one (another branch, a reset), the two heads are
  compared whole for each source the walk did not reach. One that comparison shows changed, or that
  was not in the commit at the last turn, is told as changed since the last turn, with its commit
  not known and the earlier one where there is one, until a turn has answered. Where the last
  head is gone from the repository, every such source is told so. A record that cannot be read is taken as none. Only committed
  changes are read. Each turn is also told of the running plans, as [the Desk's](#the-desk) is.

## A Specialist's turns

`salon serve` looks every 5 seconds at each listed repository's active Specialists. Where
something waits for one, it starts `salon specialist turn`, a process of its own. Both the look
and the command [draw a sample](#samples-of-landed-work) where one is due, only after they have
found that a turn may be given.

```
salon specialist turn <repository> <name>          one turn on everything that waits
salon specialist say <repository> <name> <text>    says it to the Specialist, then gives the turn
salon specialist retry <repository> <name>         gives the turn also after a failed or refused one
salon specialist show <repository> <name>          what waits, and how it stands
```

`<repository>` is the key that `salon repos` shows.

- **A message from the page.** The command bar and the column's Message button write to an
  active or paused Specialist. The server records the message as the person's, as `say` does,
  and starts `salon specialist turn`, without waiting for the turn. An empty message is refused,
  and so is a Specialist with no grant in effect (not active, archived or
  [unable to run](#why-a-specialist-cannot-run)), with the reason. Otherwise the message is kept, and where no turn can be taken the
  answer says why (`SpecialistRoom.Withheld`: paused, a failed turn waiting to be retried, the
  cap or the repository's limit, the provider's usage limit, or a turn under way). An answer to
  a question or fork gives its turn the same way.
- **One turn at a time**, and it takes everything that waits: the reasons its listeners heard,
  what the person said and the matters passed to it. What arrives during the turn, also an
  answer, waits for the next. News that
  [work a fork is about has ended](#what-a-specialist-asks) is one of those words that wait.
- **A turn for a sample alone may begin a new session.** A turn is such where it answers a
  [sample of landed work](#samples-of-landed-work) and nothing else: no other reason its
  listeners heard, no message or answer of the person's, no matter passed to it, no news of a
  fork and no account of how its dispatches stand after a turn that did not end well. This is
  judged as the turn begins, so what arrives until then counts. Before it, salon gives up a
  session that holds 40,000 tokens or more and was last used longer ago than the provider keeps
  what it last wrote. A session that begins on such a turn is also told what the person said and
  decided, as [the Desk's](#the-desk) is. Every other turn keeps its session.
- **No turn** is given while the Specialist is not active, is paused or archived, has no grant in effect or
  is at a [spending bound](#what-a-specialist-may-spend). What waits is kept.
- **A failed or refused turn** keeps its reasons, and nothing gives another until
  `salon specialist retry`. Matters that would go to this Specialist pass up meanwhile.
- **Retry from the page.** A Specialist whose last turn failed shows Retry in its column. It
  calls `ISpecialistCommands.RetryTurnAsync`, which the server answers through
  `IPlanCommands.SpecialistRetryAsync`: the same detached `salon specialist retry`, with no
  second path. Before it launches, the move is refused with the engine's own reason
  (`SpendingLimit.NewWorkRefusal`) where the last turn did not fail, or the Specialist is
  paused, archived or not active, or the Specialist's cap or the repository's limit is
  reached, or the provider's usage limit still holds the Specialist (`ConversationState.HeldAtLimit`:
  the reply names when it ends, by [the rule for a stop at the limit](architecture.md#the-providers-usage-limit);
  where no reset was named, that is the latest it ends), since the detached command answers
  before the turn starts. The command itself
  refuses a held Specialist too, with the same words. Once the limit has passed, a turn it ended is
  retried like any failed turn. A retry that fails again for the same reason shows the failure and
  Retry again, since the picture carries the log's number of the failure (`ProblemAt`), which
  differs after each. The chat bar shows the same short reason as the column.
- **The reason is one line.** `SpecialistTurnLine.Reason` is the one function that words it,
  for the page and for `show`. It takes the first line that says something, leaves out a
  usage text and stack frames, and keeps at most 160 characters. Where nothing is left, it says
  that salon refused the command, or that no reason was given. The whole problem stays in the
  log and the events.
- **`show` says how it stands**, in a last line, `<name>: <standing>`: `running`, `last turn
  failed: <reason>`, `held at the provider's usage limit until <time>` (while the limit holds; after it, the
  turn is a failed one), `waiting` for its next turn (what was said and the reasons its listeners
  heard are counted), or `idle`. A name that is not active here, or is archived, is said so and
  not called idle.
- **After a crash or a restart** the same batch of reasons is given again until a turn that was
  told of it has succeeded. It is not told twice in the conversation.
- **Before trying again** after a failed or cut-off turn, salon sets each recorded dispatch
  against its task, resumes a task that no process drives, and tells the Specialist how they
  stand.
- **Its own writes**, such as a note, wake nothing.

## Samples of landed work

A Specialist whose grant in effect has [`samples`](#specialist-definitions) is given a sample of
landed work to examine: salon picks one landing at random and gives a turn for it. A landing is a
task of no plan that salon merged, or a plan that salon landed at a gate. A sample is a spot-check
and no review: nothing landed is reopened by it.

### The draw

- **From when.** Salon keeps, with the activation, the time from which the next draw looks. Where
  the grant has `samples` and no time is kept, it becomes now, so that nothing landed earlier is
  drawn. Where the grant in effect has no `samples`, the time is cleared. Salon does both also
  while the Specialist is paused or held, so that what lands during a hold is drawn from when the
  hold ends. With no grant in effect it does neither.
- **The candidates** are the landings since that time that changed a file matching
  `samples.paths`, or any landing where no paths are named. The Specialist's own tasks are left
  out. A plan's landing stays a candidate also where the Specialist started some of its tasks.
- **When.** Once `everyHours` have passed since the oldest candidate landed, salon picks one of the
  candidates, each as likely as any other. The next draw looks from this one, so the others are not
  drawn later. However many landed, one draw gives one turn, and nothing landed gives none. Before
  `everyHours` have passed since the time kept, salon opens no log for sampling. Where salon looks
  and draws nothing, because no candidate is old enough, there is none or the repository cannot
  answer, it does not look again for that Specialist for 5 minutes, so a sample can come up to 5
  minutes after it is due. A changed `samples` is looked at anew at once.
- **One at a time.** No sample is drawn while a drawn one still waits for its turn.
- **Only where a turn may be given.** Nothing is drawn while the Specialist or the repository is
  paused, at a [spending bound](#what-a-specialist-may-spend), at the provider's usage limit or
  after a failed turn. Where the repository cannot say what the checked-out branch holds, nothing
  is drawn either, and the Specialist's other reasons still get their turn.
- **It is kept** as a reason that earns a turn, under the rule `salon:sample`, together with the
  time of the draw, the address and title of the picked work and, once a turn has taken it, the
  number of that batch. The draw writes to no log of a task or a plan and moves no branch. A sample
  that waits when `samples` leaves the definition stays.
- **The turn is told** the picked work by address, title, merge commit, summary files and changed
  paths, then the other candidates by address, title and merge commit. Changed paths and other
  candidates are each told up to 20, with a count of the rest. The Specialist may examine another
  candidate where it has grounds.
- **On the page** a waiting sample is `sample (<address>)` under "Why it will take a turn" in the
  [Specialist's column](page.md).

### Reading a landing

A Specialist with `samples` is offered `landed_changes`, which reads what one landing changed.

- **It takes** the landing's merge commit as its full id, and optionally a part number.
- **It answers** with the whole difference of that landing, in parts of about 30,000
  characters, as long as the Desk's `task_changes` answers, each headed `Part <n> of <count>`.
  The difference includes salon's records under `docs/salon/tasks/` and `docs/salon/plan-runs/`.
  The landing need not be on the branch now checked out.
- **Two landings with one merge commit**, as where a task's work was found merged already, are
  answered together, one after the other, each under its address and title.
- **It refuses** any other commit, so that it reads no other history: a commit that no log
  records as a landing, a landing that changed nothing but those records, and a plan's merge
  found made already. Where a landing's commits can no longer be read, it says so.
- **The grant is asked at each call.** Once it has no `samples`, the call is refused, also in a
  session that began with them.

## What a Specialist asks

A Specialist puts a question with `ask`, or a fork with `choose`, never as prose. Either may say
what it is `about`, what it `holds` and what it `blocks`, as [the Desk's](#the-desk) does. One that
holds and blocks nothing is advice. Its standing text
tells it to read the code first and to ask only what the project should do. Each is recorded in its
own conversation as a Desk's fork is, with an address from the repository's catalogue and the
sources it cites, and waits on the person unless it is advice. It is shown in the chat bar, not in a
panel of its own.

- **A question** has no options and is answered in words. **A fork** has 2 to 6 options and is
  answered with an option, with words, or with both.
- **An answer** is recorded and told to the Specialist as a word of the person's, so it gives the
  Specialist a turn. An answer given during a turn is not lost and starts no second turn: it is told
  at the next one.
- **Withdrawing** a question or fork with `withdraw`, with a reason, is allowed only until it is
  answered. A withdrawn one no longer waits, takes no answer and is not told.
- **The person may dismiss** an open question or fork, and release what an answered one holds, as
  for [the Desk's](#the-desk). Neither gives the Specialist a turn. Salon closes a Specialist's
  spent fork as it closes the Desk's.
- **When the work it is about ends**, salon tells the Specialist as
  [it tells the Desk](#the-desk), and the news gives a turn. A task's end that a wait or the
  Specialist's own tasks also report is told once, in one turn. The inbox keeps each end heard
  that way (`Ends`): for such an end no news of the fork is said, and the line that tells the end
  names the open fork. An end the fork's news told first is kept (`ForkEnds`), and the inbox drops
  what it would hear of it later.

## A Specialist raises a gap

A gap is work or a decision that a Specialist's grant does not cover, which it found itself. It
calls `pass_up` with `about` empty, a `line` of at most 600 characters, and a `title` where wanted,
never as prose in its message. A call with an `about` is as before, for a task that stopped.

- **It is kept** in the Specialist's conversation as passed up, under a key of its own (`gap:1`,
  `gap:2`), and the server tells the Desk of it once, as raised by that Specialist, at its next look.
  An empty line or one too long is refused.
- **The Desk is given a turn** on it, as on a Specialist's task that it is told of. No tool of
  its own settles a gap and it passes nothing up with `pass_up`. It may propose work, or a wider
  definition, that would meet it, and it says what it makes of it; the user reads that in its conversation.
- **While the Desk's turn runs**, a gap is told at once and waits: it starts no second turn, and
  the Desk answers it at the next, as it does other news.
- **A turn on it that failed, was refused or was cut off** does not answer it: the Desk is asked
  once more, at once. A gap is tried twice at most. After that it waits, and a message to the Desk
  has it answered. A turn that was aborted, or ended at the provider's limit, is no try.
- **A turn asked for and never given** is recorded as refused, with "The Desk was asked for a turn
  and gave none.": where a minute after the server asked, no process holds the Desk's conversation
  and the same turn is still due. That holds for whatever the Desk was asked about, a gap or not.
- **Plans that cannot be read** keep no gap from the Desk: it is told and given its turn all the
  same.

## A Specialist proposes a task

Work that spans several tasks is carried by a plan. The plan settles the shape of the work: what
will be made, where it goes, and how the person will judge it. The person approves that at the
plan's gate. When its tasks stop moving its objective forward, the Specialist stops dispatching
and changes the plan. A Specialist puts a task to the person with the Desk's tool
`propose_task`: a name, a brief, a line of why, the paths the task must write (`writes`), and
optionally a workflow or assembled steps, and a budget. It is recorded in the Specialist's
conversation as the Desk's proposals are, with a `PR` address, and shown in the chat bar, with its
workflow and the rights of its steps, where the person approves, changes or turns it down.

- **Nothing starts** until the person approves. The grant does not bound the proposal, since
  the person decides it; `start_task` stays bound by the grant. The task is dispatched by the
  Specialist but is not its own task: the grant's territory and cap do not apply to it.
- **Any workflow a Desk may propose** may be named: a built-in one or one of the repository's
  workflow folder. A proposal that gives neither a name nor `steps` is a `plan` proposal.
  `writes` is checked and kept as the Desk's is.
- **A workflow may be assembled** for the task: the Specialist gives `steps` and `loops` in place
  of a name, under the Desk's [rules of assembling](workflows.md#workflows) and the same check of
  `writes`. Steps together with a name are refused. An author step may carry a right the
  repository offers, which the person sees on the proposal. Approval starts the workflow that was
  shown.
- **A gate that goes to the Desk is refused**, in a named or an assembled workflow, and nothing is
  recorded: in a Specialist's task every gate goes to the person.
- **A missing workflow is no reason to pass work up.** A Specialist is told not to pass work to
  the Desk only because no single workflow can write it, but to propose it. A file that no
  workflow writes and no territory contains is still a gap.
- **The brief of a `plan` task carries `Specialist: <name>`.** Salon adds the line, and asks
  that the plan's document carry it. It adds the line again at approval where the person's change
  took it out. The plan, once committed, is then one that
  [holds the Specialist's work](#specialist-definitions) and is told to it as its own; it is
  approved as any plan. The brief of any other task gets no line.
- **The rest of the Desk's arguments are refused**: `builds`, `rewrites`, `stepModels`,
  `reshapes`, `after`, `rights` and `mends`. Nothing is recorded.
- **Approval** is refused where the workflow's rights are no longer those the proposal showed.
- **The outcome** (approved, changed or turned down, with the person's note, and the address of
  a task that started) is told to the Specialist as a word of the person's, so it gives the
  Specialist a turn.

## A Specialist asks for a change

To change a plan that is approved and running, a Specialist does not propose a new one. It calls
`ask_change` with the plan's address and its words, of at most 8,000 characters. The plan's log
keeps the request with a number and the Specialist's name. No planning task is made and no address
is taken. It is refused for a plan that is not approved (the person can send its document back), for
a plan that has ended (use `propose_task` for new work), and while the same Specialist has a request
on that plan that its owner has not answered.

The server tells the plan's owner of each open request once, also one made before the owner's
conversation began, which gives the owner a turn. The words are quoted, named as the Specialist's,
and said not to be the person's instruction. The owner answers with `propose_change`, naming the
request's number in `request`, or with `decline_change` and a reason. A change that answers a request
is approved or declined by the person as any change is.

The server tells the Specialist each thing that became of its request, once, in the order it
happened, also to one that is paused or not active. It gives the Specialist a turn, as a matter
does, and goes no further. It tells the Specialist that:

- the owner declined it, with the owner's reason;
- it was put to the user as change N;
- the user approved change N, or declined it, with the reason;
- change M was put to the user in place of change N, where M names the request;
- it is closed as replaced, where a later change takes the place of change N before the user has
  decided it and does not name the request;
- the owner took change N back, with the owner's reason, and the request is open again. The owner
  is told of it once more and answers it as before;
- no answer is coming: the plan ended while the request was open or its change waited, or the owner
  was told of it and its turns on it ended, failed or were refused with no change that names it and
  no `decline_change`. A turn still to come, as after salon refused a change, is not an end, and
  nor is a pause or the provider's limit while it holds the owner.

The plan's log records a request that gets no answer. After it is closed as replaced or unanswered,
the Specialist may ask again, and no later change brings the closed request back.

## A Specialist's tasks

A Specialist starts a task with `start_task`: a key, a description and a workflow of its grant.
Nobody approves the start. The task is recorded as the Specialist's, and `own_tasks` lists its
tasks and how each stands. A grant names a built-in workflow by its name and a repository's own
by its file name in `docs/salon/workflows/`; the id inside the file does not count.

- **Unread posts first.** A call that would start a task starts none while the
  [board](../concepts/SAL-CN-14-board.md) has posts that hold the start and that the Specialist
  has not been told of: those by anyone but salon and the Specialist itself, and those by salon
  tagged to the Specialist. The Specialist's own posts hold nothing, as it is never given them.
  Salon's other posts, untagged, do not hold the start; the Specialist is given them at a turn's
  beginning. The posts that count are those that arrived after its turn began and those the limit
  of a turn's posts left out, less any that `read_board` has printed to it in this turn. The call
  is refused, says that no task was started and why, and answers with those posts as a turn is
  told them. The same call made again starts the task, unless more posts that hold the start are
  unread, which it then answers with. So where many are unread, the Specialist may page through
  the board before it calls again. A key that
  already started a task is answered as before, and a task that salon resumes is not stopped.
  A board that cannot be read stops no start.

- **One key, one task.** Before anything is launched, salon writes the key and the task's id to
  `dispatches.jsonl` in the Specialist's folder. The same key with the same brief starts no
  second task. A key whose task has started is refused with another brief.
- **After an interruption** salon reads the task's log. Where the log records no start, the same
  id is started again. Where it does, and no process drives the unfinished task, salon resumes it.
  A repeated dispatch does this, and so does the [turn](#a-specialists-turns) that follows a
  failed or cut-off one.
- **A refusal** says why, makes no task and gives no address: an inactive, paused or archived Specialist, a
  [spending bound](#what-a-specialist-may-spend), or a workflow, territory or right beyond the
  grant.
- **Landing** is a person's. A workflow must end at a gate, which only a person decides, and a
  Specialist has no tool that approves a gate or a landing or answers a question. A task it
  starts is of no plan.
- **Siblings** whose work overlaps are not held back and none has priority. A conflict is met at
  the merge, as between any two tasks.

## What a Specialist may spend

Two bounds hold a Specialist's work: its cap, and the repository's limit. What its turns and
the tasks it delegated use, weighted as the limit counts, is counted once against each. A task
records the Specialist that delegated it, so its use stays the Specialist's through retries,
resumes and restarts.

- **A cap sets nothing aside.** What an idle Specialist has not spent is open to other work.
- **The period** is the repository's. With no limit set, a cap still holds, over periods of
  8 hours from local midnight. A new period starts both counts afresh. A task's budget and a
  plan's are bounds of their own and stay as they were.
- **The cap is the accepted one.** A lowered cap holds as soon as it is committed, and keeps
  what was already counted. `salon allow` adds to the repository's limit, never to a cap.
- **At a bound** nothing new is dispatched, and a delegated task stops before its next agent
  step and waits, as at the repository's limit. The task says which of the two holds it.
  `salon resume` goes on once that one does: for a cap, in a later period or once a raised cap
  is confirmed.
- **With no grant in effect**, as when the definition is gone or its cap is above the
  repository's limit, a delegated task is held the same way.
- **A paused or archived Specialist** is given no new turn and dispatches nothing. See
  [pause, resume, rescan and archive](#pause-resume-rescan-and-archive).

## Migration trial

The trial is the person's. It is run on Nova by the person, with an installed build that holds
the landing of this plan's last step. No agent writes to Nova or activates a Specialist there,
and approving the plan authorises neither. The same course was rehearsed offline, with
simulated source control and a scripted provider, on a repository laid out like Nova
(`NovaMigrationDispatchTests`, `NovaMigrationRehearsalTests`). That shows how salon behaves, not
what a model does or what Nova holds.

**Setup**

1. In Nova, confirm the branch the main checkout has. Salon reads committed work on it alone.
2. Have a scope, such as `concepts`, over the concept documents, the Salon index and the record
   `docs/salon/manual/migration.md`, and check that the `docs` workflow runs in Nova. The
   [example definition](#specialist-definitions) names both.
3. Have the Desk draft `Migration` over the jurisdiction, all of `docs/plan/**`, with the
   record named in `progress`. Read its paths, listeners and cap before approving
   the definition at Nova's own gate. Landing it starts nothing: the Specialist shows inactive.
   The definition holds no job.
4. Preview what its listeners would hear from a commit you name. This runs no model.
5. Activate on one machine, having seen the definition and cap. The activation is its first
   reason, and the history before it is not heard.
6. Give the first job as a message to it, such as the fog-of-war plans and the record to
   keep them in (the bar, or `salon specialist say`). It earns a turn, and the message
   is the job, not the definition.

**The evidence to expect**

- No turn, spend or task while it is inactive.
- One turn for the activation, one for the first job's message, then one turn for all the
  commits to its sources between two looks, naming each path and commit.
- A task of the `docs` workflow, one for each key however often the Specialist repeats the call,
  waiting at the last gate for you. A new concept has one `CN` address, recorded on the task;
  a change to an existing concept has none and keeps its own.
- A turn for the task's landing or decline, once. The landed files are not heard again as a change.
- A declined task is not started again by the Specialist. It is given the outcome as a reason,
  and what it does next is its judgement; the brief says to pass a matter up when unsure.
- A cap reached stops turns and dispatch, and its reasons wait.

**Recovery**

- *A failed or refused turn* keeps its reasons. Read `salon specialist show <repository> <name>`
  and, when the cause is mended, `salon specialist retry <repository> <name>`.
- *A cut-off task* is carried on by the same dispatch repeated or by the next turn, which sets
  each recorded dispatch against its task log first. `salon resume <task>` does the same by hand.
  It makes no second task and takes no second address.
- *A restart* of the server or the machine gives the same batch of reasons again until a turn
  that was told of it has succeeded. Rescan looks again at the committed branch.
- *A branch switch or a lost baseline* asks for a fresh baseline; nothing is heard until you take it.

**How to stop**

- **Pause** stops new turns and dispatch at once. Its tasks stop at their next safe point,
  before their next step, or sooner where an agent's job waits for the machine or a check step
  has checks left, and what it hears is kept for **Resume**.
- **Archive** is refused while a turn or a running task of its own runs; the page names what.
  Confirm it with the Specialist named. It cannot be undone, and a gate it left stays yours.
- **A grant is withdrawn** at once when its definition is committed with less: a narrower
  scope, fewer workflows, a lower cap, or the file deleted. Declining a later expansion does
  not bring a withdrawn permission back. Nothing runs on a Specialist with no grant in effect,
  and a task of it is held before its next step and before landing.

## How the feed reads

- **The branch list.** Each refresh asks the repository once for every branch and the commit it
  is at, and once for the commit checked out. Each plan's branch tip and whether the branch it
  lands into exists are answered from that list, so a refresh asks git a few times, not once
  for each plan. The answers belong to the one reader that asked, here one for each repository's
  plans, and are dropped when that reader forgets them: the feed's at the start of its next
  refresh. A call to git that was under way when the reader forgot is answered to who asked and
  not kept.
- A branch that moves is seen in the next refresh, however soon.
- **The task folders.** A look is one round of the plan runner, or one refresh of the task feed
  or of the Desk's. In it each repository's tasks folder is listed once, and every reader
  shares that listing. It is dropped when the look ends, after each command a round runs, after
  each landing or taking in that the scheduler makes, and once a lock that decides an act is
  held (whether a task may run, and a line of a plan's log). It is taken again when the folder's
  time has moved, and a folder not yet holding both `workflow.json` and `events.jsonl` is asked
  about at each use. A listing taken within two seconds of the folder's last change is not kept,
  as a second change could leave the same time. A file removed from a listed folder, or made a
  link there, is seen by the next look.
- **Records.** A record leaves out each attempt's closing words, the text of its report's
  findings, the transcript, the output and reports of its checks, and each step's role. Of the
  task's description and the reasons it escalated or was given up, it keeps the start, as much
  as a list shows (202 and 122 characters). A list's view of an ended task read from its log
  leaves out and cuts the same. A task that is opened shows all of it, read from its log, and the
  command bar finds an ended task by the kept part of its description.
- **Read once.** One refresh of the task feed, and so one run of `salon status`, reads each
  record at most once, however many of its readers ask for it. It also checks once that the
  tasks folder and those above it are no links, and once for each task's folder and record. A
  record is not kept for the next refresh, and what is kept from it is stamped with the log as it
  was before the record was read, so a line written meanwhile is seen by the next refresh. A plan
  round and the Desk's feed share no record, as a round writes to logs and then asks about them.
- **Squashes.** What a squash carried is read from the records of ended tasks, and from the logs
  of the other tasks and of plans. A look reads them
  once for each repository, however many waits it judges; outside a look each lookup reads them.
  What was read is dropped with the task listing: when the look ends, after each command a round
  runs, so after a merge, after each landing or taking in, and once a lock that decides an act is
  held. So a landing is seen by the next wait of its round. A squash written during a look from
  outside it, by another process or a move made on the page, is seen by the next look. A look at
  a Specialist's new commits drops them once it has read the tip, as it goes past each commit
  only once and must know which its own tasks landed.
- **A plan round's reads.** The plan runner reads plans, waiting proposals and what it judges
  for plans' owners and Specialists through a reader of its own, which asks each repository once
  for its branches and tips, so what a quiet round asks git for its plans does not grow with
  those that have ended. What commits answer is shared with the feed (see "A document at a
  commit"). The tips and the commit checked out are kept no
  longer than the round, and are forgotten sooner, after each command the round runs and after
  each landing or taking in that the scheduler makes, so the rest of the round, the next plan
  too, is judged from what that left. The merge of a landing, a taking in and the checks of a
  plan's branch ask git itself. A branch moved by git or by hand is seen by the next round.
  A plan's log is folded again only when its length or last write time has moved, and the
  scheduler and what tells the repository's owners share what was folded. What tells them also
  takes each Specialist's conversation from the process's one reader of conversation logs, to say
  once what became of its requests. The reader reads only what was added to the log, whoever wrote
  it. So in a quiet round its logs folded, conversations read and calls to git do not grow with
  the plans that have ended. Whether
  an owner has fallen silent on a request is judged in every round, since a pause, the provider's
  limit or the time can change it while no plan's log moves. Showing a gate, putting a proposed
  change, giving up requests and finding which Specialists are due a turn ask git itself, and
  whoever writes to a plan's log reads it again under its lock.
  The scheduler reads a plan again (its document and which steps are ready) when its log, its
  branch's tip or the repository's branch has moved, or a wait on another plan is answered
  differently. A reading that could change with none of these moving is not kept. A step that waits on another
  plan is asked about in every round; one that waits only on a task, when the plan is read again.
  A plan that has landed, is owed no checks and has no open step still waiting is not read again
  while its log and its branch stand, even when the repository's branch moves. A start that was
  cut off is dropped by the next round, whichever plan it is in.
  What a plan has used is counted only where a step could start, and a task's log is read for it
  again only when its length or last write time has moved; one that cannot be read counts as it
  did when last read.
- **Slow landings and rounds.** To show where time goes, salon adds a line to `slow-work.jsonl`
  in its data folder for plan work that took more than 30 seconds. Each line is one JSON object.
  Its `kind` is `landing`, a landing of a plan, by the server or by a command; `takingIn`, the
  scheduler's taking of the repository's branch into a plan's branch; `reading`, its reading of
  one plan; or `round`, one round of the server over every listed repository. A line has `began`,
  `durationMs`, `repository`, the main checkout's folder, and `plan` where the work is of one
  plan. Each is timed whole, with what runs inside it and also where it fails, so a slow landing
  inside a reading inside a round gives three lines. A landing is timed from before it waits for
  the plan's log until its summary, posts and sweeps are done. Its `ticked` says whether it
  committed the gate's tick; where it did, `toTickMs` is the time up to then and `afterTickMs`
  the rest. A round's `part` is what took it longest in one repository, and `repository` is that
  one. Checks that a round begins run on after it and are not in its time. The file keeps the
  newest 200 lines and is changed under `slow-work.lock`. Where that stays busy for a second, or
  the file cannot be written, the line is lost and nothing else is affected.
- **A waiting change and a merge.** Why a change that waits can no longer be approved is kept for
  the plan's log as it was folded. It is read again once any of these has moved: a plan's document,
  `salon.json`, any plan's log or branch tip, the catalogue or its mark, a file that a `Does:` line
  names, or what git was told of commits' ancestry, as by `git replace`. A change whose plans name
  files is read twice before its answer is kept. A reading that failed, or that could not read a
  plan or open the catalogue or its mark, is not kept.
  Whether a plan's branch holds all of the repository's can take a merge of the two. The paths it
  would change, or that the two conflict, are kept by the pair of commits for all who read the
  repository, so a pair is merged once and no second merge commit is written. A pair is dropped,
  when another is merged, once either commit is no longer a branch's tip, and all are dropped when
  what git was told of ancestry changes. A merge that git fails at is not kept. A merge that salon
  goes on to use, as of a landing or a taking in, is made as before. Both are held in the program
  alone and end with it.
- **`task.json`.** What it said is kept across looks while the file's length and time stand,
  and is not kept where the file was written within the last two seconds. Whether it is a link
  is asked at each use.
- **A document at a commit.** A commit's id stands for what it holds, so the feed reads a plan's
  document at a commit once and keeps it across refreshes. A refresh with nothing moved reads no
  document again. What is kept is held by the program for all who read one repository, from
  whichever of its folders: the reads of a commit's files, up to 512, and whether one commit lies
  behind another and which paths differ between two, up to 100,000, the oldest dropped first.
  Only questions that name commits by their full ids are kept, and nothing is written to disk.
  A "no", a missing file or an empty list is kept only where the commits were known to be there
  before the question, so a commit that arrives later is read as it is. A git that fails to
  answer is an error and nothing of it is kept. What a commit holds, and what lies behind it, can
  change while its id stands, as after `git replace`. So all these kept answers are dropped when
  git's records of that change: a shallow clone's, grafts, replaced commits and packed refs. The
  records are looked at in git's folder, without a git process, before what is kept under them
  is asked.
- **The Desk's list.** `list_tasks` and `task_status` say of each merged task whether its work is
  in the last commit, and ask git no more for more tasks, plans or squashes. They ask for head at
  each call, which of the merged commits and the commits squashes carried are there, in one
  question, and for the whole history behind head and behind what was squashed into it. Such a
  history is kept by the ids it was asked of, eight at most, only where all of them exist, and is
  used again only while they do. A new process has nothing kept and asks only these few
  questions. A missing commit is not known for its own task. A git that fails leaves what it was
  still to judge not known, never "not in". Each call reads an ended task's record and an open
  task's log. An ended task with no record has its log read, and its record written. `task_status`,
  `task_changes` and the report of a task that has just ended read that one task's log too.
- **A finished task.** A task that has ended (merged, given up, declined, or approved with
  nothing to merge), with no driver, is kept without its transcripts and check output. The feed
  takes such a task from its record, `record.json` in its folder, and opens no log of it, at a
  first read and when `salon.json` changes. Where there is no record it reads the log and writes
  the record, except inside a step, where none is written. A record is not checked against the
  log: salon removes it as it appends to the log. A refresh asks the task for its log's length
  and last write time, and lists its folder once. The log's are asked of the file, not taken from the
  listing. No `task.owner` in the listing means no driver. One may be there, left by a driver
  that died or held by one that runs: then the refresh also asks whether that process lives,
  since no file says it. No `replies.jsonl` in the listing means no kept moves, and no
  `raises.jsonl` no kept raises. Where there is one, its length and time in the listing stand in
  for reading it. They are right once a write to it has ended. A link is read, as the listing tells nothing of what it holds. The task is
  read again where any of this has changed, or `salon.json` has. Two other readers still ask of
  each task for themselves: listing the tasks folder, that its folder, `workflow.json` and log
  are there and are no links, and the list of unfinished tasks, its log's length and time. A
  plan's log is asked about once in a refresh, also for the plans that are not approved.
- **A plan's escalations.** What waits in a plan is read again task by task. The feed keeps a
  view of each unmerged task beside the stamp of its log and of `salon.json`, and builds a view
  again only for a task whose log moved, or for all of them when `salon.json` moved. A new line
  in one task reads that task's log alone. An ended task that has a record is taken from it.
- **A first read.** A new feed opens the log of each task it takes from no record once for the
  task's own reading, and the log of an ended one once more, under the task's lock, to write its
  record. It takes no identity then: the next reading sets it, and takes the log for replaced only where
  its first event differs from the one read first.
  A plan task's view is built from what that reading has, where the log has not moved since.
  The repository is asked once for the branches and their tips, and then, before any plan is
  judged, once for the documents of all approved plans together: each at its plan's tip and on
  the branch it lands into, there also where it was moved into `done/`. git is given the names on
  its standard input, and is started as often for many plans as for few: once to find the files
  and once to read them. Where that question fails, each plan reads its own document, so that no
  failure is taken for a missing document. A later refresh asks in the same way for the plans it
  reads again.
- **The Specialists.** Each repository's Specialists are read at most every 3 seconds, not by
  stamp. A reading that differs from the last is the only one the page is told of. A quiet
  refresh between two readings asks git nothing. Definitions and activations come from
  [one observation](architecture.md#observing-specialists), which the page and the plan runner
  share. A look that finds nothing changed asks git for head and its records of what commits
  hold, and reads the stamp of `specialists.json`. It loads no definition, and neither opens that
  file nor takes its lock, save once a minute, when the file is read again whatever its stamp says.
  The unfinished plans at head are read through kept answers. The
  `salon.json` of the main checkout, which gives the weights, limit and period of spending, the
  notes, conversations and logs are still read from their files at each reading. The period's
  logs are counted once for the repository's total and once for each active or paused
  Specialist. Every refresh looks at each Specialist's conversation, as at a Desk's, reads only
  what was added to its log, and holds the conversation for the page.
- **The plan runner and Specialists.** A round looks at the same observation. For each active
  Specialist it still asks which branch is checked out and its tip, reads the logs of the
  Specialist's own tasks and of the tasks it waits on, its conversation, and for one that hears
  feedback the highest number in the feedback store. A matter put to a Specialist is judged by
  the same observation. The lock is taken only to observe where something changed or a minute has
  passed, to keep what a look found, or to hear feedback. Spending is counted only for a
  Specialist that has something waiting. The person's acts, a driver and a turn still read under
  the lock, so nothing is allowed on what was observed.
- What a plan has used is counted from the record of each of its ended tasks and from the log
  of each open one, so an open plan task's log is opened a second time by that count. Sharing
  it needs `Salon.Engine` changed.
