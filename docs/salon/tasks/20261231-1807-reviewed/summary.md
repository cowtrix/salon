---
task: 20261231-1807-reviewed
address: SAL-TK-1220
workflow: reviewed
steps: SAL-PL-101g
stopped: reviewed
started: 2026-12-31T07:07:56Z
ended: 2026-12-31T08:14:37Z
branch: sal/tk-1220
base: 2f54a394e8df59721216df98b4bf2b867b24d2d8
tokens: 368200
by-model: claude-opus-5-6=120149, claude-sonnet-5-6=127902
budget: 0
---

# Task 20261231-1807-reviewed

## Task

> This step gives the patterns and proves that the write decision holds by them. Nothing calls the new function yet: SAL-PL-101j makes the step tools and the driver use it, and reads the library's `salon.json` at the task's starting pointer. Leave the engine alone. In `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, under "The author's choices", read "Protected paths inside a library are both repositories'".
>
> **Where to start**
> - `src/Salon.Core/SalonConfig.cs`, class `Policy`: `ProtectedPaths(RegisteredProviders)` gives salon's built-in paths and the harness folders, `ProtectedPaths(SalonConfig)` adds the configuration's own, and `IsProtected` matches whatever the case. The new function belongs beside them.
> - `src/Salon.Core/SalonJson.cs`: `ParseConfig(string, RegisteredProviders)`. The overload without providers gives a configuration whose protected paths throw when read.
> - `src/Salon.Core/WriteDecision.cs`: `OutsideScope`, and `Outside`, which goes through it. Both take the protected paths as one list.
> - `src/Salon.Core/Globs.cs`: `Normalize` and `Matches`, for what a pattern may look like.
> - `src/Salon.Core/SpecialistDrafting.cs`: `Guarding`, which takes salon's own entry for Specialist definitions off the list for the drafting workflow.
>
> **Settled**
> - The function does no I/O. It is given the library's `salon.json` as text, and the registered providers have to reach it.
> - A pattern set under the submodule's path matches nothing outside that folder. So the consumer's patterns and the library's fit in one list, which `WriteDecision` can take as the protected paths it takes today. Prefer that to a new parameter; change `WriteDecision`'s code only where that list is not enough.
> - The consumer's patterns stay as written. They are not set under the submodule's path as well.
> - No text (the starting commit has no `salon.json`) counts as one that cannot be read. So does text that `ParseConfig` refuses, for whatever reason. Both protect everything under the submodule's path, and neither throws. The submodule's own path, which is its pointer, is not covered by that.
> - The text is the one at the starting pointer, never the file in the working copy. Say so where the parameter is described, since that is what stops a task from unprotecting a path by its own change.
>
> **Easy to get wrong**
> - A library may write a pattern as `/secrets/**`, `./secrets/**` or with backslashes. `Globs.Normalize` tidies only the start of a whole pattern, so tidy the library's pattern before it is set under the submodule's path.
> - `**/*.key` in the library must protect `Modules/X/a.key` and `Modules/X/deep/a.key`, and not `a.key` of the consumer.
> - Under the drafting workflow, `Guarding` must open only the consumer's definitions, never `Modules/X/docs/salon/specialists/**`.
>
> **Tests**
> Judge through `WriteDecision.OutsideScope` with a step whose scope is `Modules/X/**`, not by comparing lists alone. `TerritoryScopeTests` shows how to make such a `Step`. `TestProviders.Registered` gives providers with `.claude/**` and `.codex/**`. `ConfigTests` and `GlobTests`, both in `JsonAndGlobTests.cs`, show the tests of protected paths. Beside the paths the step names, show that an ordinary file such as `Modules/X/src/a.cs` is allowed with a good library `salon.json`, and refused with a broken one or none. For a task that unprotects a path by its own change, `Modules/X/docs/salon/salon.json` and the path it unprotected are both refused by the starting text.
>
> The step's line, as the user approved it: **Protected paths inside a library.** A function in `Salon.Core` gives, from a consumer's protected paths, a submodule's path and the library's `salon.json` text at the task's starting pointer, the patterns that judge paths under the submodule: the consumer's as written, and salon's built-in paths, the harness folders and the library's `protectedPaths` under the submodule's path. A library `salon.json` that cannot be read refuses the whole folder. `WriteDecision` judges by those patterns. Tests in `Salon.Core.Tests` catch a write of `Modules/X/docs/salon/salon.json`, `Modules/X/docs/salon/workflows/a.json`, `Modules/X/.claude/a` or a path the library alone protects, under a scope of `Modules/X/**`; and the same where the task's own change to the library's `salon.json` unprotects it.
>
> This is step SAL-PL-101g of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I added `Policy.ProtectedPathsWithLibrary` in `src/Salon.Core/SalonConfig.cs` and ticked `SAL-PL-101g`. The build passes, and the selected first-tier tests, including the new ones, passed.  **What it does** - It takes the consumer's protected paths, the submodule's path, the library's `salon.json` text and the registered providers. - It returns the consumer's patterns unchanged, followed by salon's built-in paths, the harness folders and the library's `protectedPaths` under the submodule's path. - If the text is missing or `ParseConfig` refuses it, everything under the submodule is protected, but not the submodule's pointer. - It ignores a byte order mark at the start of the text. Without this, a library `salon.json` saved with one would protect the whole folder.  **Tests** are in the new `tests/Salon.Core.Tests/LibraryProtectedPathsTests.cs` and judge through `WriteDecision.OutsideScope`.  **Left unchanged** - `WriteDecision.cs` is in the plan's file list, but the single list of patterns was enough. - `SpecialistDrafting.Guarding` needed no change: it opens only the consumer's definitions. - Nothing calls the new function yet, so I changed nothing in the manual.  **For `SAL-PL-101j`** - With more than one opted-in submodule, call the function once per submodule and pass each result into the next call. - Pass the `salon.json` text from the starting pointer, never from the working copy. That is what stops a task unprotecting a path through its own change. | 118479 | 6fbc25b6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The byte order mark trim rests on a false comment   `LibraryPaths` in `src/Salon.Core/SalonConfig.cs` (lines 449-450) trims `\uFEFF` before `ParseConfig`, and the comment gives the reason "Text read from a commit keeps its byte order mark, which the parser refuses." The first half is untrue of salon's git adapter. `GitSourceControl.ReadFileAt` returns `GitProcess.Run`'s output, which is decoded through a UTF-8 `StreamReader` that drops the mark, and `ReadFilesAt` says it reads "UTF-8, without a byte order mark". `GitSourceControlTests.Many_files_are_read_together_as_each_is_read_alone` commits `"\uFEFFafter the mark\n"` and expects `"after the mark\n"` from both methods; I ran it and it passes. So the case the trim is for does not arise from the text SAL-PL-101j will read with these methods.      The trim also departs from what the task settled: text that `ParseConfig` refuses, "for whatever reason", counts as unreadable and protects the whole folder. Text with a mark is such text, and here it is accepted.      Mend: pass `config` to `ParseConfig` as it is, and remove the comment and the `[InlineData("\uFEFF" + Library)]` row of `A_library_salon_json_protects_the_same_paths_however_it_is_written` in `tests/Salon.Core.Tests/LibraryProtectedPathsTests.cs`. Nothing else in the function needs to change. | 149714 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I added `Policy.ProtectedPathsWithLibrary` in `src/Salon.Core/SalonConfig.cs`, and `SAL-PL-101g` is ticked. The build passes, and the selected first-tier tests, including the new ones, pass.  **What it does** - It takes the consumer's protected paths, the submodule's path, the library's `salon.json` text and the registered providers. - It returns the consumer's patterns unchanged, followed by salon's built-in paths, the harness folders and the library's `protectedPaths` under the submodule's path. - If the text is missing or `ParseConfig` refuses it, everything under the submodule is protected, but not the submodule's pointer.  **Review finding, fixed:** I removed the byte order mark trim, its comment and its test row. The comment was wrong: salon's git adapter already drops the mark when it reads a file from a commit. The text now goes to `ParseConfig` as it is.  **Tests** are in the new `tests/Salon.Core.Tests/LibraryProtectedPathsTests.cs` and judge through `WriteDecision.OutsideScope`.  **Left unchanged** - `WriteDecision.cs` is in the plan's file list, but the single list of patterns was enough. - `SpecialistDrafting.Guarding` needed no change: it opens only the consumer's definitions. - Nothing calls the new function yet, so I changed nothing in the manual.  **For `SAL-PL-101j`** - With more than one opted-in submodule, call the function once per submodule and pass each result into the next call. - Pass the `salon.json` text from the starting pointer, never from the working copy. That stops a task unprotecting a path through its own change. | 9423 | 8355623f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: pass | 90584 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,246 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,245 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 10, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 11, `test` 2
- implement attempt 2: `read_file` 1, `search_files` 1, `build` 1, `test` 1
- review attempt 2: `read_file` 4, `search_files` 7, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 33 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.Core/SalonConfig.cs`
- `tests/Salon.Core.Tests/LibraryProtectedPathsTests.cs`
