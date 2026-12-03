---
task: 20261204-0056-plan
address: SAL-TK-139
workflow: plan
stopped: gate
started: 2026-12-03T13:56:15Z
ended: 2026-12-03T14:04:18Z
branch: sal/tk-139
base: b131eb798632afd04e2191c34c7a62c45b6ab5c5
tokens: 295816
budget: 0
---

# Task 20261204-0056-plan

## Task

> Write a plan by which every commit salon makes says, in its first line, which task, step or plan it serves, what kind of commit it is, and what changed.
>
> The human, 2026-12-04: "our commit messages could be substantially improved. We generally want to follow the commit message rules outlined in Agents.md (not sure if we define that right now), prepending a short, structured message embedding relevant salon data (e.g. shortcode, step type)". They chose a prefix in brackets and git trailers, and the same prefix for commits made by hand, which `AGENTS.md` now describes under "Commits".
>
> What is there now: every message salon writes begins `Git.CommitPrefix`, "salon: ", followed by little else. An author's work is "salon: implement (attempt 1)", with "Task <task id>" beneath; a task's records are "salon: summary of task <task id>" and "salon: outcome of task <task id>"; a plan's are "salon: take in main", "salon: merge SAL-TK-134", "salon: tick SAL-PL-10d", "salon: land SAL-PL-10d", "salon: summary of plan SAL-PL-10", "salon: change SAL-PL-1, 2" and "salon: begin the merge of main". They are written in `Driver.cs`, `PlanBranches.cs`, `PlanLandings.cs`, `PlanSummaries.cs`, `PlanChanges.cs` and `PlanTasks.cs`. `Git.cs` and `TaskBranches.cs` tell salon's own commits by that prefix and by salon's author signature.
>
> The shape the human chose, for an author's commit:
>
>     salon: [SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used
>
>     <what changed, from the author's own account, short>
>
>     Salon-Task: SAL-TK-136
>     Salon-Step: SAL-PL-9e
>     Salon-Kind: implement
>     Salon-Attempt: 1
>
> and for the others, for example: "salon: [SAL-PL-9 take-in] main at 37fec8a", "salon: [SAL-TK-136 merge] into sal/pl-9", "salon: [SAL-PL-9 tick] SAL-PL-9e by SAL-TK-136", "salon: [SAL-PL-10 land] gate d", "salon: [SAL-TK-136 summary] Add budget beside what is used". The human, 2026-12-04: "if you are a salon agent, prepend `salon`, otherwise just follow the task planning structure". Then: "I think in our "asking the agent to omit" we have perhaps broken one of our own rules - relying on inference, instead of hard code. A better way might be to write the `salon` prepend into our source control adapter itself."
>
> So `salon: ` is not written by any caller. A repository is opened with salon's author signature (`ISourceControl.Open(folder, Signature author)`), and the adapter, `Salon.SourceControl.Git` and `Salon.SourceControl.Simulated` alike, writes `salon: ` before the message of every commit, merge and marked merge it makes, as it writes the author. Callers pass only `[…] what changed`, and nothing outside the adapter builds the prefix; a test holds that. `Git.cs` in `Salon.Engine` also commits and recognises salon's commits: say whether it moves behind the adapter or how it comes to write the prefix the same way. Salon still tells its own commits by the author and `salon: `, old commits included. A task with no address yet, or no step, leaves out what it does not have. The line of what changed is the step's title where it has one, else the task's description cut short.
>
> Then: "It might in fact be better to extend this even further. We are relying on the agent to format structured data, which it can do, but we can also ask it to pass in arguments to the source control adapter for those things (e.g. shortcodes, states) that can then be more strictly validated."
>
> So no caller formats a message. The adapter's commit, merge and marked merge take a typed message: its kind, from a fixed set; the task, step and plan it serves, as `Address` and `StepAddress`, each optional; the attempt; and the line of what changed, one line, which is checked. The adapter writes `salon: `, the bracketed prefix and the trailers from these, and refuses a message that does not hold together, such as an attempt with no step, saying what is wrong and the right form.
>
> Commits made by hand get the same: `salon commit <kind> [--for <address>]... -m <what changed>` commits what is staged, the person's own author kept and no `salon: `, with the prefix and trailers written from its arguments. It refuses a kind not in the set and an address the repository has not given, with the right form. `AGENTS.md`'s "Commits" then says to commit with it: make that a `human` step after the landing, as `AGENTS.md` is outside the territory.
>
> Settle with the person what the code does not: the set of kinds, for salon's commits and for those made by hand; where the line of what changed comes from for each kind, and how long the body may be.
>
> Read the code before you say what it does. Name for each step the files it changes, and order steps that change the same files, across plans too: SAL-PL-9, SAL-PL-11 and SAL-PL-12 are approved and running.
>
> The territory is `src/**, tests/**`. The budget is worked out from the steps' sizes: write no `Budget:` line.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan to `docs/salon/plans/SAL-PL-13-structured-commit-messages.md` and left the note for its owner. I changed no code.  ## Steps \| Step \| What it does \| Waits on \| \|---\|---\|---\| \| `a` \| Defines the typed commit message, its checks and the one renderer, in the source control contract \| nothing \| \| `b` (large) \| Both adapters take the typed message and write `salon: `; every call site passes fields; a test scans for the prefix outside the adapters \| `a`, SAL-PL-9b, 9i, 11c, 11d, 12d \| \| `c` \| Authors give the commit body through a new `describe_change` tool \| `b`, SAL-PL-11e \| \| `d` \| `salon commit` \| `b` \| \| `e` \| Landing (gate) \| `a`–`d` \| \| `f` \| `AGENTS.md` says to commit with `salon commit` (a person's step) \| `e` \|  Step `b` waits on a long chain in the running plans, because it changes many of the same files, `Driver.cs` among them.  ## Waiting on you The plan is written on the first option of each of these:  \| Choice \| Question \| Option the plan assumes \| \|---\|---\|---\| \| 54 \| Salon's kinds \| `implement`, `write`, `plan` and `work` for authors; `merge`, `take-in`, `up-to-date`, `tick`, `land`, `summary`, `outcome`, `change`, `begin-merge` \| \| 55 \| Kinds by hand \| `plan`, `write-up`, `docs`, `fix`, `change`, `merge` \| \| 56 \| Line of what changed \| As in your examples, at most 72 characters after the prefix \| \| 57 \| Commit body \| A new `describe_change` tool, at most 100 words \| \| 58 \| What an attempt needs \| An author's kind, but no plan step, so a task in no plan still shows `plan·1` \|  The tool description, command usage and sample refusal under "The words" also need your approval.  ## What I found in the code - **`Git.cs`:** the plan removes its commit and recognition methods instead of moving them behind the adapter. A search of `src` and `tests` found nothing that calls its commit methods or constructs the class. - **New project reference:** the source control contract would reference `Salon.Core` so the message can hold `Address` and `StepAddress`. This means narrowing the test that currently forbids any project reference.  ## Not verified - I had no shell, so nothing was built or tested. That includes the claim that those `Git.cs` methods are unused. - I did not run `salon plan check`; the workflow's `check` step does that next. - The files listed for each step, especially `c`, are my reading of today's code and may shift once the earlier plans land. | 230918 | eb335330 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No finding fails the plan. I checked the claims under "What is there already" against the code, and they hold. `IRepository`'s `Merge`, `MergeCommits`, `MergeMarked`, `CommitAll` and `CommitFile` each take a string message (`ISourceControl.cs:137-230`). `CommitInfo` is `(Parents, Author, Subject)` (`Types.cs:14`). Every caller builds the `Git.CommitPrefix` messages itself, in the files the plan names; `Driver.cs` also writes `bring … up to date`, and the plan counts it as 'an update'. `Driver.cs:1371` recognises a cut-off merge by its whole subject and salon's author. `TaskBranches.IsSalonChildOf` is used by `RewindBranch` and by `Driver.CommitRecord`. Nothing in src or tests constructs `Git` or calls `Git.CommitAll` or `Git.CommitFile`; `DriverSourceControlSeamTests` forbids them, and `Git.Discard` is used. `Catalogue` has only `Mint` and no way to ask whether an address was given. `Salon.Cli` has no `commit` command. `TaskState.PlanSteps` is a list. `PlanStep` has no title. `SourceControlContractTests` holds both that the contract references no project and that none of its files mentions git. - Every file a step names exists. The built-in workflows' author step ids are exactly `implement`, `write` and `plan`, which bears out choice 54(a) and step b. - Decided and Open are in order. Decided holds only the person's quoted words of 2026-12-04 and what the request says. All five questions, 54 to 58, are under Open, with what each holds up. The author's own choices are kept apart under "The author's choices". - Ordering holds. Step b comes after SAL-PL-9b, 9i, 11c, 11d and 12d, and through those after SAL-PL-12a to 12c and 11a. That covers every step of SAL-PL-9, 11 and 12 that changes `Driver.cs`, `PlanSummaries.cs`, `PlanChanges.cs`, `Program.cs`, `McpToolServer.cs`, `TaskState.cs`, `Events.cs` or `PromptBuilder.cs`; c and d come after b. No step of those plans changes the contract, the adapters, `TaskBranches.cs`, `PlanBranches.cs`, `PlanLandings.cs`, `PlanTasks.cs`, `Catalogue.cs`, `StepTools.cs` or `Rights.cs`. Steps c and d share no file. The step sizes are borne out: only b, which reaches about fifteen source files and four test suites, is marked large. - Note for approval, not a failure: "The contract references `Salon.Core`" reverses a rule a test holds now, `The_contract_references_no_other_project_of_salon`, which the plan says it narrows. The request names `Address` and `StepAddress`, and `Salon.Providers.Abstractions` already references `Salon.Core`, so I don't count this as a choice that had to be put to the person. They should still see it when they approve. The alternative is to move the two types into the contract. - Note: with the adapter writing `salon: ` on every commit, step b relies on `MergeByHand` writing a person's message with no `salon: `, and step d's new method commits with no `salon: ` either. Each step says this, and a reviewer can check it, but neither says how the adapter tells a person's commit from salon's. The implementer will have to settle that. - I could not build or run anything. In particular I did not confirm by building that the uncalled members of `Git` are unused; the plan states that same limit itself. | 64898 |  |

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Files reported changed

- `docs/salon/plans/SAL-PL-13-structured-commit-messages.md`
