---
task: 20261204-0111-reviewed
address: SAL-TK-142
workflow: reviewed
steps: SAL-PL-13a
stopped: reviewed
started: 2026-12-03T14:11:08Z
ended: 2026-12-03T14:16:21Z
branch: sal/tk-142
base: c29aea0deb6aeb5a19e8ae48d42a7c537d57ea9f
tokens: 101705
budget: 0
---

# Task 20261204-0111-reviewed

## Task

> Plan: docs/salon/plans/SAL-PL-13-structured-commit-messages.md. Read "Decided" (the person's examples) and "The author's choices". This step defines the typed commit message, its check and its renderer. It changes no method of IRepository, no adapter and no caller; SAL-PL-13b to 13d do that.
>
> Where
> - New files in src/Salon.SourceControl.Abstractions (it now holds ISourceControl.cs, Types.cs and an empty csproj).
> - The csproj gains a reference to Salon.Core, for Address and StepAddress (src/Salon.Core/Addresses.cs; Addresses.Task = "TK", Addresses.Plan = "PL"). Salon.Core references no project, and must not come to reference the contract.
>
> The type
> - A record CommitMessage with Kind (CommitKind), Task (Address?), Plan (Address?), Steps (list of StepAddress, empty where there is none), Attempt (int?), Line (string), Body (string?).
> - Salon's kinds: implement, write, plan, work, merge, take-in, up-to-date, tick, land, summary, outcome, change, begin-merge. Kinds by hand: plan, write-up, docs, fix, change, merge.
> - Whether a message is checked as salon's or as a hand commit has to be expressible, since the allowed kinds and the attempt rules differ. Later steps need the check from the adapters (and the command, through them) and need to tell a refused message apart with its reason.
>
> The check refuses, saying what is wrong and the right form:
> - a line that is empty, longer than 72 characters, of more than one line, or beginning `[` or `salon:`
> - a body over 100 words, or with a line beginning `Salon-`
> - in a salon commit, a work kind (implement, write, plan, work) with no attempt
> - an attempt below 1, or on any other kind; a hand commit never has an attempt (so `plan` by hand takes none)
> - a task address that is not a task's; a plan address that is not a plan's
> - a plan beside a step of the same plan (said twice); steps of two plans; a step named twice
> - a kind outside the set for salon, or outside the set for a hand commit
> No plan step and no address is required: a task of no plan reads `[SAL-TK-139 plan·1]`.
> The form of a refusal, from the plan's "The words", for an unknown kind:
> `build` is not a kind of commit. Use one of plan, write-up, docs, fix, change, merge, as in `salon commit docs --for SAL-PL-13 -m "Say how commits are written"`.
> The command passes kinds as text, so a kind that is not in the set must be refusable from its written name.
>
> The renderer
> - One renderer, internal. Make it visible (InternalsVisibleTo) to Salon.SourceControl.Git, Salon.SourceControl.Simulated and Salon.Core.Tests only, so no caller can build a prefix.
> - It does not write `salon: `; the adapters write that before what it renders (13b).
> - First line: `[prefix] line`. The prefix is the task, the plan where one is given, each step, then the kind, space separated, with `·<attempt>` (U+00B7) after a work kind. What is absent is left out.
> - Then the body, if any, then the trailers as the last paragraph: Salon-Task, Salon-Plan, Salon-Step (one line a step), Salon-Kind, Salon-Attempt. What is absent is left out; paragraphs are separated by one blank line.
> - An author's whole message, with `salon: ` as the adapter will add it:
>
> salon: [SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used
>
> <body>
>
> Salon-Task: SAL-TK-136
> Salon-Step: SAL-PL-9e
> Salon-Kind: implement
> Salon-Attempt: 1
>
> - The person's other examples: `salon: [SAL-PL-9 take-in] main at 37fec8a`, `salon: [SAL-TK-136 merge] into sal/pl-9`, `salon: [SAL-PL-9 tick] SAL-PL-9e by SAL-TK-136`, `salon: [SAL-PL-10 land] gate d`, `salon: [SAL-TK-136 summary] Add budget beside what is used`.
>
> Tests
> - tests/Salon.Core.Tests/SourceControlContractTests.cs: The_contract_references_no_other_project_of_salon is narrowed to allow a reference to Salon.Core and no other.
> - The same file's No_file_of_the_contract_mentions_git scans the csproj too, and the InternalsVisibleTo naming Salon.SourceControl.Git will trip it. Let the scan pass exactly that one declaration in the csproj and nothing else; keep every other hit failing, and do not disguise the name to slip past the scan. Say in your outcome that you did this.
> - A new test file in Salon.Core.Tests covers each of the person's example lines as rendered, the author's whole message above, a task with no address, a task with no step, and each refusal.
>
> Done when the project builds and the tests pass.
>
> The step's line, as the user approved it: **A commit message has a type.** `Salon.SourceControl.Abstractions` defines `CommitMessage` and `CommitKind` in new files, and references `Salon.Core`. Salon's kinds are `implement`, `write`, `plan`, `work`, `merge`, `take-in`, `up-to-date`, `tick`, `land`, `summary`, `outcome`, `change` and `begin-merge`. The kinds by hand are `plan`, `write-up`, `docs`, `fix`, `change` and `merge`. One internal renderer writes the first line, the body and the trailers as "The author's choices" says. A check refuses, with what is wrong and the right form: a line that is empty, longer than 72 characters, of more than one line, or beginning `[` or `salon:`; a body over 100 words or with a line beginning `Salon-`; a work kind (`implement`, `write`, `plan` or `work` in a salon commit) with no attempt; an attempt below 1 or on any other kind; a task address that is not a task's; a plan address that is not a plan's; a plan beside a step of the same plan; steps of two plans; a step named twice; and a kind outside the set for salon or for a hand commit. A hand commit never has an attempt. SAL-PL-13a defines the type, the check and the renderer, and changes no method of `IRepository`. Files: the contract's new files and `.csproj`; `tests/Salon.Core.Tests/SourceControlContractTests.cs`; a new test file in `Salon.Core.Tests`. Tests cover each of the person's example lines as rendered, an author's whole message as under "Decided", a task with no address, a task with no step, and each refusal.
>
> This is step SAL-PL-13a of the plan in docs/salon/plans/SAL-PL-13-structured-commit-messages.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-13a: the typed commit message, its check and its renderer. I also ticked the step in the plan. `build` passes. The tests I selected by name passed (172 across three projects, including the new `CommitMessageTests`, `SourceControlContractTests` and `ArchitectureTests`). I did not run the whole suite; salon's checks do that.  **What is new, in `src/Salon.SourceControl.Abstractions`** - `CommitKind.cs`: the `CommitKind` enum and `CommitBy` (`Salon` or `Hand`), which says which rules apply. `CommitKinds` gives each set of kinds and their written names. `CommitKinds.Read(name, by)` refuses a name outside the set, using the plan's wording for hand commits. - `CommitMessage.cs`: the record and `Check(CommitBy)`. A refusal throws `CommitMessageException`, which says what is wrong and the right form. - `CommitRenderer.cs`: the internal renderer. `Render(message, by)` runs the check first, so an unchecked message cannot be rendered. It does not write `salon: `. - The `.csproj` now references `Salon.Core`, for `Address` and `StepAddress`. It makes internals visible to the two adapters and `Salon.Core.Tests` only.  **Changes to existing code** - `SourceControlException` is no longer `sealed`, so that `CommitMessageException` can derive from it. Existing handlers will catch a refused message, and later steps can still catch it separately. - The reference test now allows `Salon.Core` and no other project. - **The word scan:** `No_file_of_the_contract_mentions_git` now passes exactly one line, `<InternalsVisibleTo Include="Salon.SourceControl.Git" />`, once, and only in the contract's `.csproj`. A new test shows that a second copy, extra text on that line, a different name, or the same line in another file still fails. The name is not disguised.  **Choices where the step said nothing** - Blank lines around a body are dropped, its line ends become `\n`, and a body that is only whitespace counts as no body. - The `[`, `salon:` and `Salon-` checks are case-sensitive. - A plan beside a step of a *different* plan is accepted, because the step does not list it as a refusal. SAL-PL-13d says `--for` takes "either one plan or steps of one plan", so the command will need to refuse that case itself, or this check will need one more rule. - A step's letter is not validated here. SAL-PL-13d checks letters against the plan's document. | 69214 | e169703c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change does everything the brief and SAL-PL-13a ask: the CommitMessage record, CommitKind with both sets of kinds, CommitBy to say whether a message is salon's or by hand, CommitKinds.Read to read a kind from its written name, the check, one internal CommitRenderer, the csproj reference to Salon.Core and InternalsVisibleTo for exactly the Git adapter, the Simulated adapter and Salon.Core.Tests. No method of IRepository changes. - The check covers every refusal listed: an empty line, a line over 72 characters, more than one line, a line beginning `[` or `salon:`, a body over 100 words, a body line beginning `Salon-`, a work kind with no attempt, an attempt below 1 or on any other kind, an attempt on a hand commit, a wrong task or plan address, a plan beside its own step, steps of two plans, a step named twice, and a kind outside either set. The unknown-kind refusal for a hand commit matches the plan's "The words" exactly, and a test holds it. - The renderer gives `[task plan steps kind·attempt] line`, then the body, then the trailers, with paragraphs separated by one blank line. Tests check the output against the author's whole message and the person's five example lines, minus the adapter's `salon: `. Tests also cover a task with no address, a task with no step (`[SAL-TK-139 plan·1]`), and each refusal. - SourceControlContractTests: the reference test now requires the single reference `..\Salon.Core\Salon.Core.csproj`. The git scan lets through exactly one trimmed `<InternalsVisibleTo Include="Salon.SourceControl.Git" />` line, in the csproj only, and every other hit still fails. A new test checks this: the line said twice fails, a comment after the line fails, a `.Git.Tests` name fails, and the same line in a .cs file fails. The name is not disguised. - Minor note, not blocking: `Types.cs` was changed (SourceControlException is no longer sealed) so that CommitMessageException can derive from it. The step's file list names only the new files and the csproj. The change is small and within the plan's territory, and it lets a refusal be caught as a SourceControlException while still being told apart by its own type, which later steps need. - Not run by me: I did not re-run the tests. The workflow's check passed: build exit 0, 6,438 tests passed. The ticked step a in the plan document matches what was built. | 32491 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,438 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1

## Files reported changed

- `src/Salon.SourceControl.Abstractions/CommitKind.cs`
- `src/Salon.SourceControl.Abstractions/CommitMessage.cs`
- `src/Salon.SourceControl.Abstractions/CommitRenderer.cs`
- `src/Salon.SourceControl.Abstractions/Salon.SourceControl.Abstractions.csproj`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `tests/Salon.Core.Tests/CommitMessageTests.cs`
- `tests/Salon.Core.Tests/SourceControlContractTests.cs`
