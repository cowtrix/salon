# One salon server for the machine

Status: in progress, 2026-11-25. Read cold once (Opus, 29 findings: buildable with changes)
and revised from it; the revision has not been read cold. Section A is verified by Sonnet,
A2 at a second look by Opus. B1 to B5, B8, C1, C3 to C7, C9 to C12, D1 and D2 are verified by
Opus. B6, B7, C2, C8 and D3 were found partial and fixed; B6, B7, C2 and D3 are verified by
Sonnet at a second round. C8 was partial again for one sentence on the tasks page; that
is fixed and verified by Haiku from the page sources. Every step but E1 is ticked. E1 is
the human's.

## Goal

Salon is an orchestrator for a computer, not for a project (human, 2026-11-25). `design.md`
section 11 already says so: "The service is not started inside a repository, so it keeps a
list of the repositories it watches." The installed build left that out, so `salon serve`
still refuses to start outside a git repository and shows one repository only.

When this plan is done:

- `salon serve` starts from any directory and shows the tasks of every repository on the
  machine's list.
- Only one server runs on a machine. A second `salon serve` is refused and names the
  address of the first.
- A task is started from the page in a chosen repository, and a gate is decided there, as
  now.

## Not in this plan

- Starting at logon, the tray icon and notifications.
- The update flow: restart on a new version, the health check, going back. A server goes on
  starting tasks on its own build after `salon install` until it is restarted.
- `salon task` and the like starting the server when none is running (`design.md` section 11,
  the projects table).
- Stopping a running step or task from the page.
- Removing old versions.
- A machine with several users (`design.md` section 11: salon assumes one).
- Changing where a task's files live. They stay in the repository, under
  `docs/salon/tasks/`, written by the task's own process.
- Old addresses. `/tasks/{id}` becomes a 404; nothing redirects.
- Listing a repository without being told to: no scan, and `salon task` or `salon start` in
  an unlisted repository does not list it. Such a task is not on the page until its
  repository is added.

## Current state

- `salon serve` is tied to the current folder twice: `Program.Launcher()` builds a
  `TaskArchive` from it before the host is entered, and `HostApp.Build` builds another.
  `TaskArchive` finds the git root and throws where there is none.
- `ITaskFeed` has one `Repository` and addresses a task by its id alone (`Find`,
  `ChangeAsync`, `RecordAsync`). `FolderTaskFeed` follows one `TaskArchive`, refreshing every
  500 ms under one lock. Pages are `/`, `/tasks/{TaskId}` and `/not-found`.
- `ITaskCommands` (`Workflows`, `StartAsync`, `DecideAsync`) names no repository.
  `TaskLauncher` is built with one repository root.
- Page text assumes one repository: the header shows `Feed.Repository` and says
  "read-only"; the gate and the resume hint say "in a terminal in the repository".
- Nothing stops two servers. A second on the same port fails on the port; on another port
  it starts.
- A source test scans `src/Salon.Host/**` for the text `File.`, `FileStream`, `Process`,
  `Driver` and `.Append(`. So host code cannot read the list or the server's owner file, nor
  hold an identifier such as `ProcessId`; both come through an interface implemented in
  `Salon.Cli` or `Salon.Engine`. `Salon.UI` has its own scan.
- The data folder is `SalonHome.Root`: `salon/` under local application data, or
  `SALON_HOME`. A build of the source tree (`dotnet run`) and an installed build use the
  same one.
- `salon install` checks a new build by starting its `serve --port 0` with the installer's
  environment, and reads the address from the line `listening on <url>`.
- Tests start servers in two ways: in process through `HostApp.Build(repositoryPath, port,
  commands)`, and as a real `serve` process, several without `SALON_HOME` set. They expect
  the line `watching <repository>` and the repository's tasks on the page.
- `salon task`, `resume`, `decide` and `start` work on the repository they are run in, need
  no server, and print no page address. That stays.

## Design

### The list

- `<data>/repositories.json` holds, for each repository, its root path and a key used in
  addresses.
- **A key** is the folder's name in lower case with every character outside `a-z0-9`
  turned into `-`, hyphens at either end dropped, and `repo` if nothing is left. If another entry has that key, `-2`,
  `-3` and so on is added until it is free. A key does not change while its entry is
  listed. A repository removed and added again gets a key by the same rule, usually the
  same one.
- **A path** is the root of the main checkout, as a full path. Two paths are the same
  repository if they are equal after that, ignoring case on Windows. A folder inside a
  linked worktree is refused with a message naming the main checkout.
- **Writes** are read-change-replace under `<data>/repositories.lock`, replaced by
  rename, retried while a reader has the file open. Reads open the file shared. The code
  is `RepositoryList` in `Salon.Engine`, given the data folder by the CLI.
- **A list that cannot be read** stops `salon repos` and a starting server with a message
  naming the file. A running server keeps the last list it read and shows the problem at
  the top of every page until the file is readable again.
- **A repository that has gone**, or whose folder is no longer a repository, stays listed
  and is shown as missing. It is looked at again every 10 seconds, not on every refresh,
  and never while holding the lock the other repositories refresh under.
- **The server reads the list again** on its refresh timer, so a change shows within two
  seconds.

### One server

- `salon serve` holds `<data>/serve.lock` open for its life, as a task holds `task.lock`.
  The order is: take the lock, bind the port, write `<data>/serve.owner` with the process
  id, address and version.
- **A second server** under the same data folder is refused. Its message gives the address
  from the owner file, or says a server is starting if there is none yet after a short
  wait.
- **A port in use** with the lock free is reported as that: something that is not this
  salon has the port.
- `SALON_HOME` separates servers, each with its own list. Tests rely on it.
- **A build of the source tree** refuses to serve the machine's own data folder, named or
  not, and so serves only when `SALON_HOME` names another,
  so it never holds the machine's lock or reads its list. The machine's server is always
  an installed build.
- **`salon install`'s check** gives the server it starts a data folder of its own, inside
  the install's work folder, so it neither needs nor takes the real lock, and reads no
  real list.
- **Output at start**: `repositories <n>` then `listening on <url>`. The second line is
  what install reads and is kept as it is.

### Pages and commands

- `/` lists tasks grouped by repository; `/r/{key}/tasks/{id}` is a task. Task ids are unique
  only within a repository. The route accepts keys of `a-z0-9-` only.
- The header names salon and the number of repositories, not one path, and no longer says
  "read-only". A task's page names its repository's folder, and the commands it offers for
  a terminal say which folder to run them in.
- `ITaskFeed` lists repositories (key, path, whether missing) and takes a key wherever it
  takes a task id. `ITaskCommands` takes a key for the workflows on offer, for a start and
  for a decision.
- **Starting a task** names the repository. The server starts `salon --detached task` with
  that repository as its working directory, on the server's own build, as now. Workflows
  and settings are that repository's.
- **The host** is built from a source of repositories, `IRepositorySource` in
  `Salon.Engine`. `HostApp.Build(repositoryPath, ...)` stays as a form with one fixed
  repository for tests. `HostApp.Main` only says to use `salon serve`: the project is an
  executable and must have one.
- **An empty list** is served, and the page says how to add a repository.

## Steps

### A. The list of repositories

- [x] A1. The file: written whole by rename, read shared; an unreadable file is an error
  that names it, not an empty list.
- [x] A2. Adding: from any folder inside a repository the git root is stored; adding one
  already listed, by a path differing in case or form, changes nothing; a folder outside
  any repository is refused; a folder in a linked worktree is refused naming the main
  checkout.
- [x] A3. Keys follow the rule above: characters, case, the fallback, a clash with an
  existing key including a folder really named `name-2`, and no change to listed keys when
  others are added or removed.
- [x] A4. Two adds at the same moment, from two processes, both end up listed.
- [x] A5. `salon repos` prints key and path for each entry and marks missing ones;
  `salon repos add [<path>]` adds, the current folder unless told; `salon repos remove
  <path or key>` removes and touches nothing in the repository.

### B. One server

- [x] B1. `salon serve` starts from a folder that is not in a repository, with an empty
  list, serves the page, and prints `repositories 0` and `listening on <url>`.
- [x] B2. A second `salon serve` under the same data folder is refused with the first
  one's address, on the same port and on another.
- [x] B3. A second server arriving before the first has written its owner file is refused
  with the "starting" message.
- [x] B4. A server that was killed does not block the next.
- [x] B5. Servers under different data folders do not block each other; and a port held by
  something else is reported as a port in use, not as another server.
- [x] B6. `salon install` succeeds while a server holds the lock in the same data folder,
  and after an install with no server running the data folder holds no `serve.owner`
  written by the check.
- [x] B7. Every test that starts a server names its own data folder and list; none reads
  or writes the real one.
- [x] B8. A build of the source tree refuses `serve` without `SALON_HOME`, before it
  touches the data folder, and serves with it.

### C. Every repository on the page

- [x] C1. `ITaskFeed` and `ITaskCommands` take a repository key; `FreshCommands`, the fakes
  in `Salon.UI.Tests` and every component compile against them. The host is built from a
  source of repositories, and the one-repository form remains for tests.
- [x] C2. Tasks of every listed repository are shown.
- [x] C3. A repository added while the server runs appears within two seconds, and a
  removed one disappears, without a restart.
- [x] C4. A missing repository is shown as missing while the others go on updating, and is
  not asked about more than once in 10 seconds.
- [x] C5. A list made unreadable while the server runs leaves the last list showing with
  the problem named on the page; mending the file clears it.
- [x] C6. Routes: `/` groups by repository; `/r/{key}/tasks/{id}` shows the task; an unknown
  key, an unknown id and the old `/tasks/{id}` are 404. Every link on the pages uses the
  new form.
- [x] C7. Two repositories with a task of the same id show each its own task, change and
  records.
- [x] C8. The header, the gate's terminal commands and the resume hint name the task's
  repository folder; nothing says "read-only" or "the repository" without naming it.
- [x] C9. The start form chooses a repository and offers that repository's workflows.
- [x] C10. A task started from the form runs in the chosen repository with that
  repository's `salon.json`, and the page goes to its address.
- [x] C11. Approve and Reject reach the task's own repository, tested with the same task id
  at a gate in two repositories.
- [x] C12. A repository is added from the page by its path and removed from the page; a
  path that is refused shows why.

### D. Documents

- [x] D1. `CLAUDE.md`: `serve` is the machine's one server; `salon repos`; a server from
  the source tree needs `SALON_HOME`.
- [x] D2. The help text of `salon` describes `serve` and `repos`.
- [x] D3. `design.md` section 11: "The first UI reads the task folder" no longer says one
  repository or read-only, and the one-user paragraph says a page that adds repositories
  by path lets a program on the machine aim tasks at any repository on disk.

### E. The human's

- [ ] E1. One real task on salon's repository, started and approved from the page of a
  server started outside the repository, on an installed build.

## Decided while building, by the author

- A task view names its repository: `TaskView.Repository` in `Salon.Core`, set by the reader
  as `Problem` and `DrivenBy` are. Components take a task and need no second parameter.
- `ITaskFeed.Tasks` is every repository's tasks in one list; the page groups them.
- A listed folder counts as present while it holds a `.git` folder or file. That is looked at on
  every refresh and costs no git call; the full check with git is the one made every 10
  seconds for a missing repository.
- A repository is looked for off the refresh loop. A read asked for by a command, or at
  start, waits for it; the timer does not.
- The page takes a whole path only when adding. A relative one would be read against the
  folder the server happened to start in.
- Removing a repository from the page does not ask first: it touches nothing in the
  repository and adding it again undoes it.
- A task is started and decided by a `TaskLauncher` for its repository, as before;
  `MachineCommands` in `Salon.Cli` picks the repository by key from the list.
- Every process the host tests start gets a data folder under the temp directory unless
  the test names one, set once for the test assembly.

## Open questions

1. **How does a repository get on the list?** (juncture, asked 2026-11-25)
   Answered 2026-11-25: "Yes, we should explicitly add." Taken as: a repository is listed
   only when the human adds it, with `salon repos add` or from the page. Nothing lists one
   as a side effect.
2. **What may a build of the source tree do with the machine's server lock?** (juncture,
   asked 2026-11-25) A dev server shares the data folder with the installed one. If it takes
   the lock, the installed server cannot start, and tasks started from its page execute the
   working tree, which `CLAUDE.md` forbids for salon's own tasks.
   Answered 2026-11-25: the recommendation. A source-tree server refuses the machine's data
   folder and serves only with `SALON_HOME` naming another.

## Known limits

- `salon repos` asks git about each repository in turn with no time limit, so a folder on
  a drive that does not answer holds up the listing.
- A folder name with no letters or digits of `a-z0-9` in it gives a poor key.
- An installed build older than this plan takes no lock and can run beside a new server.
- One refresh loop reads every task of every repository twice a second; its cost grows with
  both.
- `installed_build_plan.md` step C7 stays its own step: it needs only `salon serve` in the
  repository, on the build installed today.
- A listed repository that loses its `.git` is marked missing at the next refresh; one
  that is turned into something else while keeping a `.git` is not noticed.
- A reading asked for by a command waits at most five seconds for a repository being
  looked for, then shows it without tasks until it is found.
- The handling of a data folder that cannot be written has no test.
- B7 first also said the whole suite passes while a real server is running. That was seen
  for the tests that are not slow, by the second verifier, and never for the slow ones.
  What keeps tests off the real folder is each test naming its own, and one setting for
  the host tests' process that gives a temp folder to any that does not.
- A test run that is killed can leave servers it started. Nothing ties them to the test
  process.
- The address of a task's page takes any text as a key; one that is not listed is a 404.
- No test stops a server cleanly, so nothing shows the owner file is removed then. A
  killed server's file is tested: the next server replaces it.
- "Within two seconds" for a change to the list is the design, from a refresh every half
  second. The tests wait longer than that before failing.
- No test presses a button in a real server for the new commands. The components are
  tested with bUnit and the commands against real repositories, separately.
