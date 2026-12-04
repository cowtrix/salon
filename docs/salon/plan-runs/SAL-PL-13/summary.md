---
plan: SAL-PL-13
outcome: finished
approved: 2026-12-03T14:10:14Z
ended: 2026-12-04T08:29:32Z
branch: sal/pl-13
into: main
base: c29aea0deb6aeb5a19e8ae48d42a7c537d57ea9f
tokens: 1505959
budget: 3076565
---

# Plan SAL-PL-13

Finished: its last gate, e, landed in main.

## Steps

- **a** **A commit message has a type.** `Salon.SourceControl.Abstractions` defines `CommitMessage` and `CommitKind` in new files, and references `Salon.Core`. Salon's kinds are `implement`, `write`, `plan`, `work`, `merge`, `take-in`, `up-to-date`, `tick`, `land`, `summary`, `outcome`, `change` and `begin-merge`. The kinds by hand are `plan`, `write-up`, `docs`, `fix`, `change` and `merge`. One internal renderer writes the first line, the body and the trailers as "The author's choices" says. A check refuses, with what is wrong and the right form: a line that is empty, longer than 72 characters, of more than one line, or beginning `[` or `salon:`; a body over 100 words or with a line beginning `Salon-`; a work kind (`implement`, `write`, `plan` or `work` in a salon commit) with no attempt; an attempt below 1 or on any other kind; a task address that is not a task's; a plan address that is not a plan's; a plan beside a step of the same plan; steps of two plans; a step named twice; and a kind outside the set for salon or for a hand commit. A hand commit never has an attempt. SAL-PL-13a defines the type, the check and the renderer, and changes no method of `IRepository`. Files: the contract's new files and `.csproj`; `tests/Salon.Core.Tests/SourceControlContractTests.cs`; a new test file in `Salon.Core.Tests`. Tests cover each of the person's example lines as rendered, an author's whole message as under "Decided", a task with no address, a task with no step, and each refusal.
  Size: unmarked. SAL-TK-142 (134,196 weighted tokens): merged.
- **b** **Salon commits with typed messages.** `Merge`, `MergeCommits`, `MergeMarked`, `CommitAll` and `CommitFile` of `IRepository` take `CommitMessage`, defined by SAL-PL-13a. Both adapters check the message before anything is made, and write `salon: ` and the rendered message. `MergeByHand` of the simulation still writes a person's message with no `salon: `. Every call site of salon's passes fields, including any marked merge that SAL-PL-11c added. An author's attempt takes the kind of the step's id where the id is `implement`, `write` or `plan`, else `work`. The line of an author's commit, a task's summary and a task's outcome is the title of the task's one plan step where there is a title, else the first line of the task's description, cut to fit with `…`. An attempt stopped at its time ends the line with " (stopped at its time)". The other lines are: `merge`, "into <branch>"; `up-to-date`, "with <branch>"; `take-in`, "<branch> at <short commit>"; `tick`, "<steps> by <task>", or "gate <letter>" for a gate; `land`, "gate <letter>"; a plan's `summary`, the first heading of the plan's document, else the plan's address; `change`, "change <n>"; `begin-merge`, "of <branch>". Salon cuts every line it writes to the limit. `CommitInfo` gains `BySalon`, and `TaskBranches.cs` uses `BySalon`. Where `Driver.cs` still compares a whole subject after SAL-PL-11d, the contract gains a method that says whether a commit carries a given `CommitMessage`, and `Driver.cs` uses the method. `Git.CommitPrefix` and the uncalled members of the class `Git` are removed. Files: `ISourceControl.cs`, `Types.cs`, `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`, `Git.cs`, `TaskBranches.cs`, `SourceRepositories.cs` where needed, `Driver.cs`, `PlanBranches.cs`, `PlanLandings.cs`, `PlanSummaries.cs`, `PlanChanges.cs`, `PlanTasks.cs`, and the tests that commit or expect a subject. Tests: the contract suite holds both adapters to the same message, the refusal with nothing made, and `BySalon` for new and old subjects; `HardeningTests`, `MergeBackTests`, `RecordsTests` and `ResumeTests` expect the new subjects; a source scan fails where any file under `src` outside `src/Salon.SourceControl.*` holds the literal `salon: ` at the start of a string, or names a commit prefix.
  Size: large. SAL-TK-179 (424,951 weighted tokens): merged.
- **c** **Authors say what they changed.** Every step whose kind is an author's is given the tool `describe_change`, worded as under "The words", and told in the step's instructions to call the tool before ending. A call is refused where the text is empty or over 100 words, or holds a line beginning `Salon-`, and from any step that is not an author's. The text is recorded as an event of the task, kept for the attempt that said the text, and passed as `Body` of the attempt's commit, a field SAL-PL-13a defines. A later call replaces an earlier call. With no call the commit has no body. Files: a new file in `Salon.Core` for the tool, `Rights.cs`, `Events.cs`, `TaskState.cs`, `PromptBuilder.cs` or the text it reads, `StepTools.cs`, `Driver.cs`, `McpToolServer.cs`. Tests cover the tool's refusals, the body in the commit of a run with the fake provider, a retried attempt that does not take the earlier attempt's text, and a resumed task that keeps the text.
  Size: unmarked. SAL-TK-186 (273,151 weighted tokens): merged.
- **d** **A person commits the same way.** `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]` commits what is staged, with the person's own author, no `salon: `, and the prefix and trailers rendered by SAL-PL-13a's renderer. SAL-PL-13d adds to `IRepository`, and to both adapters, a method that commits what is staged and takes `CommitMessage`. `--for` takes at most one task, and either one plan or steps of one plan. SAL-PL-13d adds to `Catalogue` a method that says whether an address has been given. The command refuses, naming the right form: a kind outside the kinds by hand; an address that does not read, is neither a task's, a plan's nor a step's, or has not been given; a step letter the plan's document does not have; what SAL-PL-13a's check refuses; and a checkout with nothing staged that is concluding no merge. Nothing is committed where the command refuses. The usage of `salon` lists the command. Files: `Program.cs`, a new file for the command in `Salon.Cli`, `Catalogue.cs`, `ISourceControl.cs`, `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`. Tests cover the contract suite for the new method on both adapters, including that unstaged changes stay uncommitted and a merge is concluded with both parents; the command's message for no address, for a task, and for a step; and each refusal.
  Size: unmarked. SAL-TK-187 (431,661 weighted tokens): merged.
- **e** **Landing.** What the plan built lands.
  Landed 2026-12-04T08:29:32Z.
- **f** In `AGENTS.md`, "Commits", say to commit by hand with `salon commit`, give the command's form and the kinds by hand, and drop what the command now writes for the person.
  Not done.

## Landings

- 2026-12-04T08:29:30Z gate e: approved by cowtrix.
- 2026-12-04T08:29:32Z gate e: landed.

## Carried after taking in

- 2026-12-04T07:21:41Z checks at 8968b383089e. No check was run there. Carried: 'build' passed at b75424a92900 (3 paths changed since); 'test' passed at b75424a92900 (3 paths changed since).

## Escalations

- Task `SAL-TK-179` (Salon commits with typed messages): escalated. It stopped at step `implement`, which gave as its reason: "No loop to retry" Its last attempt said: "claude exited with code 1. You've hit your 5-hour limit · resets 5:20pm (Australia/Sydney)" It changed no files. It used 0 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "SAL-TK-179 (step b) hit Claude's 5-hour usage limit before changing anything (resets 5:20pm Australia/Sydney). I can't schedule a retry for later; it needs retrying after the reset, with the brief unchanged."
  The Desk passed it up, saying: "Not a fault in the task: Claude's 5-hour usage limit, which is account-wide. After 5:20pm Australia/Sydney run `salon retry SAL-TK-179` with no note; nothing was changed or spent. SAL-TK-180 and SAL-TK-181 were still under way when I looked and may stop the same way; check them then too."

## Budget

1,505,959 of 3,076,565 weighted tokens used: 1,263,959 by its tasks, 242,000 by its owner's turns.
- Approved with 3,076,565 weighted tokens by cowtrix.

## Friction

- The checks for the landing at gate e were stopped: the branch moved from 7ba79627aa5a to 1094c8a30f0e.
