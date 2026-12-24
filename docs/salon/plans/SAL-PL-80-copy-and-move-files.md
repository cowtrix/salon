# Copy and move tools for author steps, and a warning for files a command leaves

An author step can write text and delete files, and cannot copy or move one. A step that tried to copy 33 pictures through a build target lost its whole attempt. The person, 2026-12-24: "What went wrong: Salon only keeps files a step writes itself, not files its tools produce. This step's whole output was copied portrait art, so Salon refused it."

Territory: src/**, tests/**, docs/salon/manual/**

Icon: 📦

## What is there already

Read from the code. Nothing was run.

- `Rights.ToolsOf` in `src/Salon.Core/Rights.cs` offers `delete` under the right `write`, and `edit_file` where salon serves the working copy. Claude and Codex authors both get salon's tools from this list (`McpToolServer` in `src/Salon.Tools.Mcp/McpToolServer.cs`). `PromptBuilder` in `src/Salon.Core/PromptBuilder.cs` gives a step holding `delete` the section "Deleting files", and leaves `delete` out of the list under "Running things".
- `Delete` in `src/Salon.Engine/StepTools.cs` checks every path before it changes anything: no link (`WorkingCopyFolders.RequireNoLink`), a file, not ignored (`IRepository.IgnoredFiles`), inside the step's scope and not protected (the `outsideScope` delegate). `StepFiles.Deleted` then takes the file out of what `list_files` serves. Nothing yet adds a file to that list but `edit_file` and the first reading of the working copy, and `edit_file` refuses a path that is not listed.
- After each command (`build`, `test`, `look`), `StepTools` puts the paths git reports as changed by that call in `_leftBehind`. Ignored files are not among them. `StillLeftBehind` gives those that are still as the call left them.
- The answer of a command already says "It left these files changed: …. If they are as it left them when you finish, the attempt is discarded." (`Describe` in `StepTools.cs`). It names only what that call changed. A later call that finds the same files unchanged, or rewrites them with the same length and time of writing, says nothing of them. It does not say what to do.
- `src/Salon.Engine/Driver.cs` fails the attempt with "files left behind by tool calls" before it looks at the scope. A file outside the scope is put back (`IRepository.PutBack`, `MayBePutBack`) and the rest kept, and the log records `FilesPutBack`, which the next attempt and the reviewer are told.
- A step's review diff and the page's Change view come from `IRepository.WriteDiff` and `ReadDiff`. `GitSourceControl` passes git no rename or copy option, so a move is shown as a rename only where the person's git settings allow it, and a copy is shown as a new file, for a picture as "Binary files … differ". `ChangedFile.Parse` in `src/Salon.Core/ChangedFile.cs` knows "rename to" and no copy. `Store.Diff` in `src/Salon.SourceControl.Simulated/Store.cs` shows every file in full.
- Nothing in `src` reads `.gitattributes` or names a store for large files beside git.

## Decided

- 2026-12-24, the request: a tool for authors that copies and moves files inside the working copy, of any kind, also many at once or a whole folder, within a stated limit. The target is inside the step's scope and not protected, and for a move the source is too. The answer of a tool that runs a command names the files it left that would fail the attempt, and says what to do. Claude and Codex authors have the same tools and are told the same.
- 2026-12-24, the request: making files by running a command and keeping them, such as generated code, is left out of this plan.

## The author's choices

- **The tools need the right `write`,** as `delete` does. No workflow or `salon.json` names them.
- **Every path is checked before any file is written,** and one that fails refuses the call whole, as `delete` does.
- **A target that exists is refused.** Nothing is overwritten; the author deletes the file first.
- **An ignored file.** A named file that git ignores is refused as source, and a target that git would ignore is refused, as neither would reach a commit as written. Ignored files inside a named folder are left where they are, and the answer says how many, so that a folder with build output in it can still be moved.
- **A file a command left is refused as a source,** as copying it would keep what a tool call wrote.
- **A link is refused,** at the source, at the target, on the way to either, or anywhere inside a named folder.
- **Limits.** A call names at most 50 pairs of paths and writes at most 200 files, a folder counting its files. There is no limit on a file's size: git keeps identical content once. Salon does not read `.gitattributes`, so a copy of a large file to a path that the repository's store does not cover goes into git itself, and the diff then does not show the copy as exact.
- **The reviewer and the person see copies in the diff.** `WriteDiff` and `ReadDiff` show an added file with the same bytes as a file at the start as git shows an exact copy, "copy from" and "copy to", and a moved file as "rename from" and "rename to", whatever the person's git settings. Other files are shown as now.
- **One sentence in the author's text** states the rule that a file a command writes is not kept, as the warning comes only after the command has run.
- **Generated files are left out** because salon cannot tell what a command should have made from what it happened to write, and keeping them needs rules of its own.

## Open

The steps are written once the person has answered choices 146 and 147 of SAL-TK-826.

Findings for the steps, to be folded into them:

- **The diff.** git's `-C100% --find-copies-harder` finds exact copies cheaply but stops showing a moved and edited file as a rename, as one score serves renames and copies. So the adapter needs another way to add the exact copies to a diff that otherwise stays as now, with `--find-renames` given. `ChangedFile` needs a kind for a copy, and `Format.cs` a mark. `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs` holds git and the simulation to one behaviour.
- **A target git would ignore** does not exist yet, so `IgnoredFiles` cannot answer. `IRepository` needs a question of which of some paths git would ignore.
- **A file the tool makes** must join what `StepFiles` lists, or the author can neither read nor edit it. A moved source leaves the list, as with `Deleted`.
- **The warning** names everything `StillLeftBehind` holds and git still reports as changed, not only the last call's. It advises `.gitignore` only where the step may write it.
- **Tests to copy:** `tests/Salon.Engine.Tests/DeleteToolTests.cs` and `tests/Salon.Core.Tests/DeleteFilesTests.cs`. `StepToolAccountTests` and `QuestionsTests` list the tools in order. The warning is asserted in `ToolsTests` and `LookToolTests`.
