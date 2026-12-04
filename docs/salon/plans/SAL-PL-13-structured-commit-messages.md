# Commit messages that say what they serve

Every commit salon makes says in its first line which task, step or plan it serves, what kind of
commit it is, and what changed. Commits made by hand get the same through `salon commit`.

The person, 2026-12-04: "our commit messages could be substantially improved. We generally want
to follow the commit message rules outlined in Agents.md (not sure if we define that right now),
prepending a short, structured message embedding relevant salon data (e.g. shortcode, step type)".

Territory: src/**, tests/**

## What is there already

- `ISourceControl.Open(folder, Signature author)` opens a repository with salon's author
  signature. `IRepository` commits through `Merge(commit, message)`,
  `MergeCommits(ours, theirs, message)`, `MergeMarked(ours, theirs, message)`,
  `CommitAll(copy, message)` and `CommitFile(copy, relativePath, message)`. Each message is a
  string. `CommitInfo` holds `Parents`, `Author` and `Subject`.
- `GitRepository` (`Salon.SourceControl.Git`) and `SimulatedRepository`
  (`Salon.SourceControl.Simulated`) hold the contract. `MergeByHand` in
  `SimulatedSourceControl.Scenarios.cs` makes a person's merge through `Merge`.
- `Salon.SourceControl.Abstractions` references no project. `SourceControlContractTests` in
  `Salon.Core.Tests` holds that, and that no file of the contract mentions git.
- Salon's messages begin `Git.CommitPrefix`, "salon: ", and are formatted by their callers:
  `Driver.cs` (a task's merge into a branch and into a plan's branch, a tick, an update, an
  author's attempt, an attempt stopped at its time, a task's summary and outcome),
  `PlanBranches.cs` (take in), `PlanLandings.cs` (tick of a gate, plan summary, land),
  `PlanSummaries.cs` (plan summary), `PlanChanges.cs` (change) and `PlanTasks.cs` (begin a
  merge).
- `Driver.BringUpToDate` knows a merge of its own that was cut off by its whole subject and by
  salon's author. `IsSalonChildOf` in `TaskBranches.cs` knows salon's commits by one parent,
  salon's author and a subject beginning `Git.CommitPrefix`. `RewindBranch` and
  `CommitRecord` use `IsSalonChildOf`.
- `src/Salon.Engine/Git.cs` holds a class `Git` with its own `CommitAll`, `CommitFile` and
  `IsSalonChildOf`. A search of `src` and `tests` found nothing that constructs `Git` or calls
  its `CommitAll` or `CommitFile`. Its constants for the author and the prefix, `Git.Discard`
  and `Git.DeleteDirectory` are used. No build was run to confirm the rest is unused.
- `Address` and `StepAddress` are in `Salon.Core` (`Addresses.cs`). `TaskState` has `Address`,
  `Description`, `Plan` and `PlanSteps`, which may hold several steps. `PlanStep` has no title
  yet; SAL-PL-9b adds titles.
- `Catalogue` (`Salon.Engine`) gives addresses and has no public way to ask whether an address
  has been given. `Program.cs` of `Salon.Cli` has no `commit` command.
- `AGENTS.md`, "Commits", describes `[address kind] line` for commits made by hand, with the
  kinds `plan`, `write-up` and `docs` in its examples, and a body under 100 words.

## Decided

- The person chose a prefix in brackets and git trailers, and the same prefix for commits made
  by hand (2026-12-04).
- The shape of an author's commit (2026-12-04):

      salon: [SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used

      <what changed, from the author's own account, short>

      Salon-Task: SAL-TK-136
      Salon-Step: SAL-PL-9e
      Salon-Kind: implement
      Salon-Attempt: 1

  Others, for example: "salon: [SAL-PL-9 take-in] main at 37fec8a",
  "salon: [SAL-TK-136 merge] into sal/pl-9", "salon: [SAL-PL-9 tick] SAL-PL-9e by SAL-TK-136",
  "salon: [SAL-PL-10 land] gate d",
  "salon: [SAL-TK-136 summary] Add budget beside what is used".
- "if you are a salon agent, prepend `salon`, otherwise just follow the task planning
  structure" (2026-12-04).
- "I think in our "asking the agent to omit" we have perhaps broken one of our own rules -
  relying on inference, instead of hard code. A better way might be to write the `salon`
  prepend into our source control adapter itself." (2026-12-04)
- "It might in fact be better to extend this even further. We are relying on the agent to
  format structured data, which it can do, but we can also ask it to pass in arguments to the
  source control adapter for those things (e.g. shortcodes, states) that can then be more
  strictly validated." (2026-12-04)
- From the request of 2026-12-04: the adapters write `salon: ` before every commit, merge and
  marked merge, and nothing outside the adapter builds the prefix, which a test holds. The
  commit, merge and marked merge take a typed message: its kind from a fixed set; the task,
  step and plan it serves, each optional; the attempt; and one checked line of what changed. A
  message that does not hold together is refused with what is wrong and the right form. Salon
  still tells its own commits by the author and `salon: `, old commits included. A task with
  no address, or no step, leaves out what it does not have. The line of what changed is the
  step's title where it has one, else the task's description cut short.
- From the same request: `salon commit <kind> [--for <address>]... -m <what changed>` commits
  what is staged, keeps the person's own author, writes no `salon: `, writes the prefix and
  trailers from its arguments, and refuses a kind not in the set and an address the repository
  has not given. `AGENTS.md` then says to commit with the command.
- **Choice 54, salon's kinds**, option a (the person, 2026-12-04): `implement`, `write`,
  `plan` and `work` for authors, an author's commit taking its step's id where that is one of
  the first three and `work` otherwise; `merge`, `take-in`, `up-to-date`, `tick`, `land`,
  `summary`, `outcome`, `change` and `begin-merge` for salon's own.
- **Choice 55, kinds by hand**, option a (the person, 2026-12-04): `plan`, `write-up`,
  `docs`, `fix`, `change` and `merge`; salon's other kinds are refused by hand.
- **Choice 56, the line of what changed**, option a (the person, 2026-12-04): as the person's
  examples, at most 72 characters after the prefix; the step's title where the task serves
  one plan step that has one, else the first line of the task's description, cut.
- **Choice 57, the body**, option a (the person, 2026-12-04): authors give it with a tool,
  `describe_change`, at most 100 words; with no call the commit has no body; `salon commit`
  takes a second `-m` as the body, under the same limit.
- **Choice 58, what an attempt needs**, option a (the person, 2026-12-04): a work kind needs
  an attempt and every other kind refuses one; no plan step is needed, so a task of no plan
  reads `[SAL-TK-139 plan·1]`.

## The author's choices

The steps are written on choices 54 to 58 as "Decided" records them.

- **The typed message** is a record `CommitMessage` in `Salon.SourceControl.Abstractions`:
  `Kind`, `Task` (`Address?`), `Plan` (`Address?`), `Steps` (a list of `StepAddress`, empty
  where there is none), `Attempt` (`int?`), `Line` and `Body` (`string?`). A list of steps is
  used because `TaskState.PlanSteps` may hold several.
- **The contract references `Salon.Core`**, so that the message holds `Address` and
  `StepAddress` as the request asks. The reason for the new reference is those two types. The
  test that the contract references no project is narrowed to allow `Salon.Core` alone.
- **Checking and rendering are written once**, in the contract, so that both adapters and the
  simulation agree. Rendering is internal, visible to the two adapters and to
  `Salon.Core.Tests`, so no caller can build a prefix.
- **The prefix** is the task, the plan where one is given, each step, then the kind, with
  `·<attempt>` after a work kind. The trailers `Salon-Task`, `Salon-Plan`, `Salon-Step` (one
  line a step), `Salon-Kind` and `Salon-Attempt` are the last paragraph, after any body. What
  is absent is left out. A plan beside a step of the same plan is refused as said twice.
- **The fields follow the person's examples**: a merge, summary or outcome of a task names
  the task; a take-in, tick, landing, change or plan summary names the plan; a begun merge
  names the task where it has an address, else the plan.
- **A task of several steps** names each step and takes its description as the line.
- **`Git.cs` does not move behind the adapter.** Its committing and recognising members have
  no caller found, so they are removed. Its processes, exception, author constants, `Discard`
  and `DeleteDirectory` stay.
- **Salon's own commits are recognised by the adapter**, which already holds the author:
  `CommitInfo` gains `BySalon`, true where the author is the one the repository was opened
  with and the subject begins `salon: `. Old subjects satisfy the same rule.
- **`salon commit` is a method of the contract** for what is staged in the opened checkout, so
  the command formats nothing. The person's hooks and signing apply as their configuration
  says.
- **A step address given by hand** counts as given where the plan's address is given and the
  plan's document in the checkout has the letter.
- **Order across plans.** SAL-PL-13b changes the files that SAL-PL-9, SAL-PL-11 and SAL-PL-12
  change most, so SAL-PL-13b waits for their last steps in those files and is written once.

## The words

These stand on choices 56 and 57.

The tool authors are given:

> `describe_change(text)`: Says what your change does, for its commit message. At most 100
> words of plain text. Call it before you end; a later call replaces an earlier one.

The command's usage:

> `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]`
> Commits what is staged. Kinds: plan, write-up, docs, fix, change, merge.

The form of a refusal, here for an unknown kind:

> `build` is not a kind of commit. Use one of plan, write-up, docs, fix, change, merge, as in
> `salon commit docs --for SAL-PL-13 -m "Say how commits are written"`.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-142} **A commit message has a type.** `Salon.SourceControl.Abstractions` defines
  `CommitMessage` and `CommitKind` in new files, and references `Salon.Core`. Salon's kinds are
  `implement`, `write`, `plan`, `work`, `merge`, `take-in`, `up-to-date`, `tick`, `land`,
  `summary`, `outcome`, `change` and `begin-merge`. The kinds by hand are `plan`, `write-up`,
  `docs`, `fix`, `change` and `merge`. One internal renderer writes the first line, the body and
  the trailers as "The author's choices" says. A check refuses, with what is wrong and the right
  form: a line that is empty, longer than 72 characters, of more than one line, or beginning
  `[` or `salon:`; a body over 100 words or with a line beginning `Salon-`; a work kind
  (`implement`, `write`, `plan` or `work` in a salon commit) with no attempt; an attempt below
  1 or on any other kind; a task address that is not a task's; a plan address that is not a
  plan's; a plan beside a step of the same plan; steps of two plans; a step named twice; and a
  kind outside the set for salon or for a hand commit. A hand commit never has an attempt.
  SAL-PL-13a defines the type, the check and the renderer, and changes no method of
  `IRepository`. Files: the contract's new files and `.csproj`;
  `tests/Salon.Core.Tests/SourceControlContractTests.cs`; a new test file in
  `Salon.Core.Tests`. Tests cover each of the person's example lines as rendered, an author's
  whole message as under "Decided", a task with no address, a task with no step, and each
  refusal.
- [x] [[b]] {after a, SAL-PL-9b, SAL-PL-9i, SAL-PL-11c, SAL-PL-11d, SAL-PL-12d; by SAL-TK-179; large}
  **Salon commits with typed messages.** `Merge`, `MergeCommits`, `MergeMarked`, `CommitAll`
  and `CommitFile` of `IRepository` take `CommitMessage`, defined by SAL-PL-13a. Both adapters
  check the message before anything is made, and write `salon: ` and the rendered message.
  `MergeByHand` of the simulation still writes a person's message with no `salon: `.
  Every call site of salon's passes fields, including any marked merge that SAL-PL-11c added.
  An author's attempt takes the kind of the step's id where the id is `implement`, `write` or
  `plan`, else `work`. The line of an author's commit, a task's summary and a task's outcome is
  the title of the task's one plan step where there is a title, else the first line of the
  task's description, cut to fit with `…`. An attempt stopped at its time ends the line with
  " (stopped at its time)". The other lines are: `merge`, "into <branch>"; `up-to-date`, "with
  <branch>"; `take-in`, "<branch> at <short commit>"; `tick`, "<steps> by <task>", or "gate
  <letter>" for a gate; `land`, "gate <letter>"; a plan's `summary`, the first heading of the
  plan's document, else the plan's address; `change`, "change <n>"; `begin-merge`, "of
  <branch>". Salon cuts every line it writes to the limit. `CommitInfo` gains `BySalon`, and
  `TaskBranches.cs` uses `BySalon`. Where `Driver.cs` still compares a whole subject after
  SAL-PL-11d, the contract gains a method that says whether a commit carries a given
  `CommitMessage`, and `Driver.cs` uses the method. `Git.CommitPrefix` and the uncalled
  members of the class `Git` are removed. Files: `ISourceControl.cs`, `Types.cs`,
  `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`,
  `Git.cs`, `TaskBranches.cs`, `SourceRepositories.cs` where needed, `Driver.cs`,
  `PlanBranches.cs`, `PlanLandings.cs`, `PlanSummaries.cs`, `PlanChanges.cs`, `PlanTasks.cs`,
  and the tests that commit or expect a subject. Tests: the contract suite holds both adapters
  to the same message, the refusal with nothing made, and `BySalon` for new and old subjects;
  `HardeningTests`, `MergeBackTests`, `RecordsTests` and `ResumeTests` expect the new
  subjects; a source scan fails where any file under `src` outside `src/Salon.SourceControl.*`
  holds the literal `salon: ` at the start of a string, or names a commit prefix.
- [x] [[c]] {after b, SAL-PL-11e; by SAL-TK-186} **Authors say what they changed.** Every step whose kind is
  an author's is given the tool `describe_change`, worded as under "The words", and told in the
  step's instructions to call the tool before ending. A call is refused where the text is empty
  or over 100 words, or holds a line beginning `Salon-`, and from any step that is not an
  author's. The text is recorded as an event of the task, kept for the attempt that said the
  text, and passed as `Body` of the attempt's commit, a field SAL-PL-13a defines. A later call
  replaces an earlier call. With no call the commit has no body. Files: a new file in
  `Salon.Core` for the tool, `Rights.cs`, `Events.cs`, `TaskState.cs`, `PromptBuilder.cs` or
  the text it reads, `StepTools.cs`, `Driver.cs`, `McpToolServer.cs`. Tests cover the tool's
  refusals, the body in the commit of a run with the fake provider, a retried attempt that
  does not take the earlier attempt's text, and a resumed task that keeps the text.
- [x] [[d]] {after b; by SAL-TK-187} **A person commits the same way.**
  `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]` commits what is
  staged, with the person's own author, no `salon: `, and the prefix and trailers rendered by
  SAL-PL-13a's renderer. SAL-PL-13d adds to `IRepository`, and to both adapters, a method that
  commits what is staged and takes `CommitMessage`. `--for` takes at most one task, and either
  one plan or steps of one plan. SAL-PL-13d adds to `Catalogue` a method that says whether an
  address has been given. The command refuses, naming the right form: a kind outside the kinds
  by hand; an address that does not read, is neither a task's, a plan's nor a step's, or has
  not been given; a step letter the plan's document does not have; what SAL-PL-13a's check
  refuses; and a checkout with nothing staged that is concluding no merge. Nothing is
  committed where the command refuses. The usage of `salon` lists the command. Files:
  `Program.cs`, a new file for the command in `Salon.Cli`, `Catalogue.cs`, `ISourceControl.cs`,
  `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`.
  Tests cover the contract suite for the new method on both adapters, including that unstaged
  changes stay uncommitted and a merge is concluded with both parents; the command's message
  for no address, for a task, and for a step; and each refusal.
- [x] [[e]] {after a, b, c, d; gate} **Landing.** What the plan built lands.
- [ ] [[f]] {after e; human} In `AGENTS.md`, "Commits", say to commit by hand with
  `salon commit`, give the command's form and the kinds by hand, and drop what the command now
  writes for the person.
