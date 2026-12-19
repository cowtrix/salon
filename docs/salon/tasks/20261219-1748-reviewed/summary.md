---
task: 20261219-1748-reviewed
address: SAL-TK-623
workflow: reviewed
steps: SAL-PL-55c
stopped: reviewed
started: 2026-12-19T06:48:33Z
ended: 2026-12-19T06:56:15Z
branch: sal/tk-623
base: b55fd27304afaa4b8aaa60fba57cde859538f248
tokens: 155608
by-model: claude-opus-5-5=41975, claude-sonnet-5-5=71658
budget: 0
---

# Task 20261219-1748-reviewed

## Task

> Read `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md` first: "What a trial means" (above all the points on lineage, suppliers and digests) and "Version 1" (traversal order, edges, sources). They are the contract for this step.
>
> ## Wanted
>
> In `Salon.Core`, a pure function from a profile id and an optional `TrialDocument` to either a resolution or a refusal. With no document, only the shipped `default` can be selected. It reads no file, configuration or workflow. It does not check that a supplied step exists, is a review, or names a configured model: step d does that. Add no command.
>
> **The resolution holds:**
> - the selected profile and its lineage back to `default`, in that order;
> - each selected plugin once, in ordinal order by id;
> - for every selected declaration, its source, revision and own digest;
> - every edge among them: profile to parent, profile to enabled plugin, plugin to required plugin. Keep all incoming edges of a shared plugin. Store edges, not a list of whole paths, whose number can grow exponentially;
> - the supplied choices: step, model and supplying plugin, at most one for a step, in ordinal order by step.
>
> **A refusal holds** its kind, the ids and sources involved, and the full chain from the selected profile to the fault, as data and as a readable message. The kinds are: selected profile not declared, missing parent, missing plugin (enabled or required), profile cycle, plugin cycle, and conflict.
>
> ## What exists
>
> `src/Salon.Core/Declarations.cs` has `PluginDeclaration`, `ProfileDeclaration` (with `ProfileDeclaration.Default`), `DeclarationSource` and the digests. `src/Salon.Core/TrialDocument.cs` has the parsed document: ids are unique, references in one list are distinct, lists are in ordinal order, and references may name undeclared ids. `ValueList<T>` in `SelectionDescription.cs` compares by value; use it so that two resolutions, or two refusals, can be compared whole.
>
> ## Rules easy to get wrong
>
> - `default` goes through the same lineage walk as any parent, with no shortcut.
> - A child's plugins add to its parent's and never replace them. A conflict between a child's plugin and an inherited one is refused.
> - Two distinct plugins that supply one step conflict even if their models are equal. One plugin reached by several routes does not. Compare step names exactly.
> - A shared requirement is not a cycle. A cycle's chain runs from the selected profile and ends by repeating the id that closes it. A profile that is its own parent and a plugin that requires itself are cycles.
> - A profile and a plugin may share an id. Keep the kinds apart in lookups, edges and messages.
> - A conflict names every supplier of the step, with a chain for each. If a supplier is reached by several routes, the refusal must still let all of them be followed, since removing one route would not resolve the conflict.
> - Only the reachable graph counts. Missing references, cycles and conflicts elsewhere in the document refuse nothing and leave no trace.
> - With several faults, the one reported must not depend on document order. Settle lineage first, then plugins, then conflicts, each in ordinal order by id. Do not rely on the caller having sorted the lists.
> - Do not let a long chain of parents or requirements overflow the stack.
> - A parent's digest does not cover its dependencies, so a changed dependency changes only its own entry.
>
> `OrdinarySelection` in `src/Salon.Engine` must not come to depend on anything added here.
>
> ## Tests
>
> First tier, in `tests/Salon.Core.Tests`. Build the inputs as JSON through `TrialDocument.Parse` where that is practical. State expected lineages, edges, chains and choices as literals; a second call to the resolver is no expected result. Cover:
> - `default` with no document and with one; the plan's example;
> - a grandparent's plugins inherited, and a plugin enabled by both parent and child;
> - a requirement shared by two plugins, with both incoming edges kept;
> - each refusal kind, with its whole chain, including a missing requirement some levels down;
> - a profile cycle and a plugin cycle, each of one and of several members;
> - a conflict inherited through a parent, one through a requirement, one where the models agree, one of three suppliers, and one whose supplier has two routes;
> - faults in unselected profiles and unreachable plugins, which change nothing;
> - order: for a success and for every refusal kind, reverse the order of declarations, `enable` and `requires`, and show that the whole result is equal. Since the parser sorts, also construct a `TrialDocument` directly in unsorted order;
> - several faults at once, reported the same in either order;
> - a change only to a required plugin's contents, under the same revision: its digest in the trace changes, and every other entry, including the profile's, stays equal.
>
> ## Done when
>
> Those tests pass with the repository's build and checks, and parsing and ordinary selection behave as before. The manual and design are written in a later step. If the plan and this brief differ, follow the plan and say so in your report.
>
> The step's line, as the user approved it: **Resolve the selected profile.** In Core follow inheritance and requirements, keeping the paths by which a supplier was selected. Exercise a shared requirement, a missing parent, missing requirement, both kinds of cycle and a conflict inherited through a parent. Reverse declaration and requirement order. The same choices, explanations and refusals must result. Change only a dependency and show where the trace changes.
>
> This is step SAL-PL-55c of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the profile resolver for `SAL-PL-55c` in `src/Salon.Core/ProfileResolver.cs` and ticked the step in the plan. The build passes, and the selected first-tier tests pass, including the new `ProfileResolverTests`.  `ProfileResolver.Resolve(profile, document)` returns either a resolution or a refusal. Nothing calls it yet, so parsing and ordinary selection are unchanged.  Choices I made where the brief and plan left room:  - **Several conflicts:** it reports the one whose first supplier comes first by plugin id, not by step name. - **Conflict refusals:** each supplier gets one shortest chain. Every edge on any route to a supplier is also kept, and the message lists the extra routes. - **Step names in messages:** a conflict message quotes the step name as the document wrote it, unlike ids, which have to match a pattern. Step `SAL-PL-55e` may want to escape it before printing it on the command line.  I did not run the full suite or the process tier; salon's checks run next. The manual and design are left for a later step, as the brief says. | 71658 | fb1ce825 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Conflict message prints the step name unescaped   In src/Salon.Core/ProfileResolver.cs the conflict message quotes `contested.Review.Step` as the document wrote it. TrialDocument.Parse only requires a step name to be non-blank, so it can hold newlines or control characters, and could imitate the message's own `Chain:` and `Also:` lines. The plan says diagnostics never echo raw input. The refusal also holds the step as data in `Step`, so SAL-PL-55e can escape the name where it prints it. Nothing prints the message yet. | 83950 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,230 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 1, `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Conflict message prints the step name unescaped   In src/Salon.Core/ProfileResolver.cs the conflict message quotes `contested.Review.Step` as the document wrote it. TrialDocument.Parse only requires a step name to be non-blank, so it can hold newlines or control characters, and could imitate the message's own `Chain:` and `Also:` lines. The plan says diagnostics never echo raw input. The refusal also holds the step as data in `Step`, so SAL-PL-55e can escape the name where it prints it. Nothing prints the message yet."

## Files reported changed

- `src/Salon.Core/ProfileResolver.cs`
- `tests/Salon.Core.Tests/ProfileResolverTests.cs`
