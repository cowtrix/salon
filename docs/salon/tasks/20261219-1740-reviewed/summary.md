---
task: 20261219-1740-reviewed
address: SAL-TK-622
workflow: reviewed
steps: SAL-PL-55b
stopped: reviewed
started: 2026-12-19T06:40:15Z
ended: 2026-12-19T06:46:56Z
branch: sal/tk-622
base: 74b4f10e8e5bfe8ab5141d501ca09c4fc7d96cad
tokens: 150086
by-model: claude-opus-5-5=38775, claude-sonnet-5-5=72536
budget: 0
---

# Task 20261219-1740-reviewed

## Task

> Read `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md` first: "The person's trial", "What a trial means" and "Version 1". They are the contract for this step. "Version 1" is precise, so follow it to the letter.
>
> ## Wanted
>
> Read a trial document into validated, immutable declarations, or one diagnostic saying why not. Also supply the shipped `default` profile as a declaration, with no file involved.
>
> This step stops at the document. Do not follow parents or requirements, report missing references or cycles, find suppliers in conflict, look at a workflow or configuration, or add a command. Steps c, d and e do those. A reference to an id that the document does not declare is therefore accepted here.
>
> **In `Salon.Core`**: the values, the parser from bytes plus a file name to a result, the canonical form and digest, and the shipped root. No file access. The values hold:
> - plugins: id, revision, requirements, and the review's step and model;
> - profiles: id, parent, enabled plugins, and revision (the document version for a trial profile, `1` for the root);
> - for each declaration, its source and its own digest. A trial source is the file, the kind (plugin or profile) and the id, never the array position. The root's source is `builtin:default`.
>
> **In `Salon.Engine`**: the function that reads the one named file and hands its bytes to Core. Its caller resolves the path from the working directory. A missing or unreadable file, or a folder, is reported by path. It reads nothing else.
>
> ## Order of checks
>
> 1. JSON syntax, and duplicate decoded keys at every depth.
> 2. The version. A document of an unsupported version says so even if its other fields are unknown to version 1.
> 3. Shape: required and unknown fields, types, identifier pattern, non-blank strings, distinct references within each `enable` and `requires`.
> 4. Identity: ids unique within each list, and no trial profile called `default`.
>
> Entries that nothing uses are checked too. Nothing is returned from a document with any fault.
>
> ## Easy to get wrong
>
> - Keys are compared after decoding, so `"id"` and `"\u0069d"` in one object are duplicates. This holds inside unknown objects too.
> - The document is strict JSON: no comments or trailing commas. Other readers here, such as `Specialists.cs`, allow both, so do not copy their options.
> - Ids are case-sensitive: `Default` is not `default`. The identifier pattern must match in full; in .NET, `$` also matches before a final newline.
> - Read bytes, not decoded text: `File.ReadAllText` silently replaces invalid UTF-8. An unpaired surrogate escape such as `"\ud800"` is valid to the tokenizer but can throw `InvalidOperationException` when read as a string. Both must give a diagnostic, not an unhandled exception.
> - Step names, model names and revisions are kept verbatim, with no trimming.
> - Diagnostics give the document and JSON path and never echo raw input. `JsonException.Message` can quote the input, so do not pass it on. An unknown key is raw input: give the path of the object that holds it and the fields allowed there. Ids that have passed the pattern may be named.
> - The digest is lower-case hex SHA-256 over compact UTF-8 JSON from `Utf8JsonWriter` with its default escaping: keys sorted recursively, and `enable` and `requires` sorted, all ordinally. It covers the declaration's own fields as "Version 1" gives them. Source, and the revision that a profile takes from elsewhere, are not fields of the declaration. The root's bytes are `{"enable":[],"id":"default","parent":null}`.
>
> `ValueList<T>` in `src/Salon.Core/SelectionDescription.cs` is a list that compares by value; reuse it. `OrdinarySelection` in `src/Salon.Engine` must not come to depend on anything added here.
>
> ## Tests
>
> First tier. Parsing belongs in `tests/Salon.Core.Tests`, file reading in `tests/Salon.Engine.Tests` with a temporary folder. Cover:
> - the plan's example document, with every value, source and digest checked;
> - the shipped root with no file present;
> - empty arrays; a provider-qualified model name;
> - duplicate keys at the root, in a plugin, in its `review` and inside an unknown object, including one written with an escape;
> - a reference repeated in `enable` and one repeated in `requires`;
> - the same id twice in each list, and a plugin and a profile sharing an id, which is allowed;
> - a trial profile called `default`, and one with a null parent;
> - a missing field, an unknown field and a wrong type at each level; a version that is missing, a string, or 2;
> - an attempted executable contribution, such as a `command` or `path` in a plugin or its `review`, refused as an unknown field;
> - malformed JSON, invalid UTF-8 and an unpaired surrogate;
> - a fault in an unused entry;
> - a diagnostic that does not contain a marker string placed in the bad input;
> - digests: unchanged by key order, reference order, whitespace or array position; changed by any field's value. Check the canonical bytes against literals written in the test, including a value that the default escaping changes, so that the expected side does not come from the code under test;
> - a missing file and a folder given as the file.
>
> ## Done when
>
> Those tests pass with the repository's build and checks, and ordinary selection is untouched. The manual and design are written in a later step. If the plan and this brief differ, follow the plan and say so in your report.
>
> The step's line, as the user approved it: **Read a trial as data.** Implement the document above. Keep file reads in Engine and values in Core. Retain source locations and digests. Exercise the example, ambiguous and malformed documents, an unsupported version and an attempted executable contribution. Fail before resolving any part of a bad document. Cover nested duplicate keys and repeated references. Reading the shipped default needs no trial file.
>
> This is step SAL-PL-55b of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-55b` is built and ticked in the plan: a trial document is now read into validated declarations, or one diagnostic saying why not. The build passes, and the selected first-tier tests passed. I did not run the whole suite; salon's checks do that next.  **What is there** - `src/Salon.Core/Declarations.cs`: the plugin and profile declarations, their sources, canonical bytes and digests, and the shipped `ProfileDeclaration.Default`. - `src/Salon.Core/TrialDocument.cs`: the parser. It checks syntax and duplicate keys, then version, shape and identity. - `src/Salon.Engine/TrialFile.cs`: reads the one named file. A missing or unreadable file, or a folder, is reported by path. - Tests in `TrialDocumentTests.cs` and `TrialFileTests.cs`.  Ordinary selection is untouched, and no package or project reference was added.  **Choices the plan and brief do not settle** - **Byte order mark:** a leading one is skipped rather than refused, because some Windows editors add one. Comments and trailing commas are still refused. - **Order:** plugins, profiles, `requires` and `enable` are held in ordinal id order, not file order. - **Paths in diagnostics:** a JSON path stops before the first key the format does not define, so it never repeats input. Syntax errors give the line and byte instead. - **Repeated keys:** the key is named only if it is one of the format's own, such as `id`.  The manual and design are left for `SAL-PL-55f`, as the brief says. Nothing calls the reader yet; `SAL-PL-55e` adds the command. | 72536 | e5c70dfa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Say in the manual that a byte order mark is skipped   TrialDocument.Parse passes over a leading UTF-8 byte order mark. Neither "Version 1" nor the brief settles this. It is harmless, as digests cover only the canonical bytes, but the manual text written in SAL-PL-55e or SAL-PL-55f should say it. - follow-up: JSON nested past 64 levels is called invalid JSON   Utf8JsonReader's default depth limit throws JsonException, which CheckSyntax in src/Salon.Core/TrialDocument.cs reports as "is not valid JSON at line N, byte M". No version 1 document can nest that deep, so the refusal is right and only its wording is inexact. Found by reading, not by running it. | 77550 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,200 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 4, `list_files` 1, `test` 2, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `test` 1, `search_files` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Say in the manual that a byte order mark is skipped   TrialDocument.Parse passes over a leading UTF-8 byte order mark. Neither "Version 1" nor the brief settles this. It is harmless, as digests cover only the canonical bytes, but the manual text written in SAL-PL-55e or SAL-PL-55f should say it. - follow-up: JSON nested past 64 levels is called invalid JSON   Utf8JsonReader's default depth limit throws JsonException, which CheckSyntax in src/Salon.Core/TrialDocument.cs reports as "is not valid JSON at line N, byte M". No version 1 document can nest that deep, so the refusal is right and only its wording is inexact. Found by reading, not by running it."

## Files reported changed

- `src/Salon.Core/Declarations.cs`
- `src/Salon.Core/TrialDocument.cs`
- `src/Salon.Engine/TrialFile.cs`
- `tests/Salon.Core.Tests/TrialDocumentTests.cs`
- `tests/Salon.Engine.Tests/TrialFileTests.cs`
