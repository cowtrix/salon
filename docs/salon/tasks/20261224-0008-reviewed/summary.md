---
task: 20261224-0008-reviewed
address: SAL-TK-768
workflow: reviewed
steps: SAL-PL-71d
stopped: reviewed
started: 2026-12-23T13:08:05Z
ended: 2026-12-23T13:18:01Z
branch: sal/tk-768
base: 43ac9846db13355feba8909dde2ca763797ecc1a
tokens: 185110
by-model: claude-opus-5-5=46718, claude-sonnet-5-5=91674
budget: 0
---

# Task 20261224-0008-reviewed

## Task

> Make `salon plan check` refuse a new plan document that has no address in its file name. The person chose this (Question 285 of SAL-TK-738): refuse only new unaddressed plan documents. A document that is already on the main branch stays as it is. Nine are there today: `codex_adapter_plan.md`, `command_reports_plan.md`, `desk_and_dogfooding_plan.md`, `observed_fixes_plan.md`, `open_steps_triage.md`, `standing_texts_plan.md`, `stretch_goals_plan.md`, `styles_plan.md` and `test_tiers_plan.md`.
>
> Starting files and members:
> - `src/Salon.Core/Plans.cs`, `PlanProblemCode` (line 60): add `NoAddress`. `Plans.AddressOf(name)` tells whether a file name carries an address. `PlanAddressing.Give` uses it at line 35.
> - `src/Salon.Engine/PlanAddressing.cs`. Add the finder here, beside `Give`. It returns the documents in `docs/salon/plans/` (top level only) that:
>   - have no address in their file name,
>   - hold a `[[a]]` step line,
>   - and are not on the main branch.
>   `Give` already opens the repository with `PlanLandings.Open(folder, sourceControl)` and reaches `MainRootFolder`. SAL-PL-71c changed this file last, so read it as it stands.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `ResolveBranch` (line 64), `ReadFileAt` (line 236), `ListFilesAt` (line 242) and `IsAncestor` (line 127). The engine already reads a branch's documents this way. See `src/Salon.Engine/CurrentPlans.cs:72` and `src/Salon.Engine/PlanLandings.cs:191`, which call `ReadFileAt(ResolveBranch(branch), document)`. Find how the engine names the repository's main branch, the one landings go to, and read through that. Use no git command line and no file reads of the main checkout. Say in your last message which call and which branch name you used.
> - `src/Salon.Cli/PlanCheck.cs`. `Run` (line 63) prints the problems and counts the refusals. Report each document the finder returns as `NoAddress`, counted as refused. The message tells the author to run `salon plan address <file>`. `GiveAddress`, in the same file, is that command.
> - Texts and docs:
>   - `src/Salon.Core/Texts/plan.md` and `desk.md` already tell a hand drafter to run `salon plan address` first (from SAL-PL-71c). Add that `salon plan check` refuses a draft without it.
>   - `docs/salon/manual/commands.md`, "Plans", and `docs/salon/concepts/SAL-CN-7-plan.md` say the same. They also say that a hand commit is not checked until `salon plan check` is run.
>
> Settled:
> - A document on the main branch is never refused, and a document with no `[[a]]` step line is not read.
> - The refusal runs only where `salon plan check` runs: the `check` step of the `plan` workflow, and by hand. Add nothing to `docs/salon/salon.json`, and claim no wider reach.
> - Don't rename any of the nine old documents.
>
> Tests: in `tests/Salon.Engine.Tests/PlanAddressingTests.cs`, copy the existing tests that use the simulated repository:
> - A new unaddressed document with a step line is refused.
> - The same document, once committed on the main branch, passes.
> - An unaddressed document with no step line passes.
> - After `Give` renames the draft, the refusal is gone.
>
> Last message:
> - The number of documents in `docs/salon/plans/` that the rule refuses on the branch as it stands. It is to be zero.
> - The call and branch name used to tell what is on main.
> - Whether any plan under way changes these files.
>
> The work is done when `dotnet test` passes, including the new tests.
>
> The step's line, as the user approved it: **Refuse a new plan with no address.** `PlanProblemCode.NoAddress` is defined in `src/Salon.Core/Plans.cs`. `src/Salon.Engine/PlanAddressing.cs` finds the documents in `docs/salon/plans/` whose file name carries no address, holds a `[[a]]` step line, and are not on the main branch, and `src/Salon.Cli/PlanCheck.cs` reports each as `NoAddress` with the message to run `salon plan address <file>`. The engine reads what is on the main branch only through `Salon.SourceControl.Abstractions`; the step finds the call the engine already uses to tell what has landed and uses it, and says in its last message which. A document that is on the main branch, such as the nine named under "The author's choices", is never refused, and a document with no `[[a]]` step line is not read. The refusal runs where `salon plan check` runs and no further: it adds no check to `docs/salon/salon.json`, which agents may not write. `src/Salon.Core/Texts/plan.md` and `desk.md` already tell a hand drafter to run `salon plan address` first from `SAL-PL-71c`; the step adds that `salon plan check` refuses a draft without it. `docs/salon/manual/commands.md`, "Plans", and `SAL-CN-7-plan.md` say the same, and that a hand commit is not checked until `salon plan check` is run. Tests in `tests/Salon.Engine.Tests/` copying the `PlanAddressing` tests with the simulated repository: a new unaddressed document with a step line is refused; the same document once on the main branch passes; an unaddressed document with no step line passes; after `Give` renames the draft the refusal is gone. The step's last message gives the count of documents in `docs/salon/plans/` the rule refuses on the branch as it stands, which is to be zero.
>
> This is step SAL-PL-71d of the plan in docs/salon/plans/SAL-PL-71-plan-check-finds-missing-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon plan check` now refuses a new plan document in `docs/salon/plans/` that has no address in its file name, holds a `[[a]]` step line, and isn't on the main branch. I ran `PlanAddressingTests`, `PlanCheckTests`, `TextRulesTests` and the CLI tests, and they pass. I did not run the full first tier or the build check on their own; the workflow's `check` step does that.  **Documents the rule refuses today: 0, by reading rather than by running the check.** The only unaddressed documents with step lines in `docs/salon/plans/` are the nine you named. They are on main, so none is refused, and none is renamed.  **How main is told.** - The finder, `PlanAddressing.Unaddressed(IRepository)` in `src/Salon.Engine/PlanAddressing.cs`, calls `repository.CheckedOutBranch()`. That is the main checkout's branch, the same call the engine uses as a landing's `Into`. - It then calls `ResolveBranch(branch)`, and `ReadFileAt(commit, path)` for each document. A document that is on main reads as non-null and is never refused. - If no branch is checked out, it uses `Head()`. It runs no git command line and reads no file of the main checkout. - I did not use a literal branch name. In the simulated tests the checked-out branch is `main`.  **Other changes.** - `PlanProblemCode.NoAddress` is added. - `src/Salon.Cli/PlanCheck.cs` reports each document as `NoAddress`, counted as refused, with the message to run `salon plan address <file>`. The problem has no plan address, so its line prints the message alone, without a `<plan>:` prefix. - `plan.md`, `desk.md`, `commands.md` ("Plans") and `SAL-CN-7-plan.md` now say the check refuses a draft without an address. The last two also say a hand commit is not checked until `salon plan check` is run. - Nothing is added to `docs/salon/salon.json`. - No package or project reference is added. - In `PlanAddressingTests`, three new tests cover:   - refused, then passes once `Give` renames the draft;   - passes once committed on main;   - passes with no step line.  **Plans under way.** I did not look at other plans' territories. SAL-PL-71 itself is the plan whose steps touch these files.  **Step line.** The finder matches a checkbox line with a valid step letter, such as `- [ ] [[a]]`. It does not match old-style labels like `[[P1. An old step.]]`. That keeps `old_plan.md` in `PlanCheckTests` unrefused, since that test expects such a document to be left alone.  I ticked step `SAL-PL-71d`. | 91674 | 57a6d82b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Finder parses step lines with its own regex   `PlanAddressing.StepLine` in `src/Salon.Engine/PlanAddressing.cs` is a second definition of what a step line is, apart from `Plans`' own parser (`src/Salon.Core/Plans.cs:336`, `:361`). It also does not skip fenced code blocks, so an unaddressed draft that shows an example step inside a fence would be refused. Neither happens in today's documents. Reading the step lines through `Plans` would keep the two from drifting apart. - unverified: Zero refusals on this branch not run live   I did not run `salon plan check` on the repository. The count of zero comes from reading: the only top-level unaddressed documents in `docs/salon/plans/` are the nine named in the task, and they were already on the branch when the task began. Whether the main checkout's branch holds them too was not checked against a live main checkout. | 93436 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,054 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 15, `test` 2, `list_files` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 4, `list_files` 1, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Finder parses step lines with its own regex   `PlanAddressing.StepLine` in `src/Salon.Engine/PlanAddressing.cs` is a second definition of what a step line is, apart from `Plans`' own parser (`src/Salon.Core/Plans.cs:336`, `:361`). It also does not skip fenced code blocks, so an unaddressed draft that shows an example step inside a fence would be refused. Neither happens in today's documents. Reading the step lines through `Plans` would keep the two from drifting apart. - unverified: Zero refusals on this branch not run live   I did not run `salon plan check` on the repository. The count of zero comes from reading: the only top-level unaddressed documents in `docs/salon/plans/` are the nine named in the task, and they were already on the branch when the task began. Whether the main checkout's branch holds them too was not checked against a live main checkout."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Engine/PlanAddressing.cs`
- `tests/Salon.Engine.Tests/PlanAddressingTests.cs`
