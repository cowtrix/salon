---
task: 20261223-0216-reviewed
address: SAL-TK-686
workflow: reviewed
stopped: gate
started: 2026-12-22T15:16:19Z
ended: 2026-12-22T15:35:11Z
branch: sal/tk-686
base: f97ba60b311bd4bf8abb312c4271eed402c8786f
tokens: 139327
by-model: claude-opus-5-5=35581, claude-sonnet-5-5=68165
budget: 0
---

# Task 20261223-0216-reviewed

## Task

> # A tool call with a wrongly shaped argument says what the right form is
>
> Agents of seven tasks since 2026-12-21 reported that salon's `test` tool failed with only
> "An error occurred invoking 'test'", and most handed over tests they had not run. SAL-TK-680 did so on 2026-12-23.
>
> ## What is known
>
> - Such a call leaves no `toolCallStarted` in the task's log: it fails before `StepToolCalls.Test` in
>   `src/Salon.Tools.Mcp/McpToolServer.cs` is reached, while its arguments are bound.
> - An earlier probe of the server gave this error for `select` as a string ("abc"), a number, a list holding a number,
>   and an object. A list of strings binds.
> - What the agents sent is not recorded. That they sent a string, perhaps a list written as text, is inferred.
>
> ## Wanted
>
> 1. `test` takes `select` as a list of names, as one name in a string, and as a list written as JSON text. Each selects
>    the same tests as the list would. The rules on names, the limits and the refusals stay as they are.
> 2. Any other shape of `select` is answered with a refusal that says what is wrong and the right form, in salon's usual
>    short words. It does not reach the project's command.
> 3. The other tools that take a list of strings (such as `delete_files`, `look`'s `paths`, `search_files`' `queries` and
>    the board's lists) have the same weakness. Treat them the same way where one shared place does it simply.
> 4. An argument that still cannot be bound, on any tool, is not answered by the bare "An error occurred invoking": the
>    answer names the tool and what could not be read. Do not reveal a stack trace or anything of the machine.
> 5. The schema an agent is shown still says plainly that a list of strings is wanted.
>
> `look`'s `steps` already takes a list or its text (`Raw` in the same file): follow it where it suits.
>
> ## Tests
>
> `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` calls the real server and is in the process tier, which no check of this
> task runs. Put what the shapes come to in the first tier where it can be tested without a server. One row a shape in
> `ServerTests` shows that the shape passes the real binding: run that class yourself with `everyTier` true, giving
> `select` as a list. Say in your last message whether it ran.
>
> Change the manual only where it says something of these arguments. Do not change `docs/salon/salon.json`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `test` now takes `select` as a list, as one name in a string, or as a list written as JSON text. Other shapes get a short refusal that names the argument and the form wanted. The build passed. I then ran `ServerTests` (real server, `everyTier` true) and `ListArgumentsTests`. In the last run all 31 tests in `ServerTests` passed. That run came after my final edit, but I did not rerun `ListArgumentsTests` after it.  - **One reader for lists:** a new file, `src/Salon.Tools.Mcp/ListArguments.cs`, reads every list-of-strings argument. A refusal does not reach the project's command. The rules on names, limits and refusals are unchanged. - **Tools covered:** the same treatment applies to `delete`'s `paths` and `look`'s `paths`. It also covers `search_files`' `queries`, and `post`'s `tags`, `plans`, `tasks` and `paths`. The remaining lists are `show_at_gate`'s `quotes` and `findings`, and `listeners`' `assignment` and `paths`. - **Schema:** these parameters are now typed `JsonElement?`, so the schema no longer says "array of strings" by type. Each description now says "A list of strings", and `test`'s gives an example. - **Unbindable arguments:** a call filter in `McpToolServer.cs` replaces the bare "An error occurred invoking" with "The tool X could not read its arguments, or failed on them…". It shows no stack trace and nothing of the machine. - **Limit of that wording:** the SDK does not say which argument failed, so the answer names the tool but not the argument. A genuine error inside a tool gets the same wording. - **Tests:**   - First tier: `ListArgumentsTests`, with one row per accepted and refused shape.   - Process tier, added to `ServerTests`: one row each for a string, a list written as text, and a number refused. Another covers an unbindable `everyTier`.   - The existing list row still passes the real binding. - **Not changed:** I did not touch the manual, since it says nothing of these arguments. I added no packages or project references. | 68165 | 05d56eb0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A refusal for true or false reads "is a true"   `ListArguments.Read` in `src/Salon.Tools.Mcp/ListArguments.cs` builds the refusal for any other kind from `"a " + ValueKind.ToLowerInvariant()`. For a boolean that gives "The argument select is a true.", which is bad English. The row `[InlineData("true", "a true")]` in `ListArgumentsTests` locks that wording in. "a true or false value" would read properly, and the test row should change with it. - follow-up: Unbindable answer names the tool, not the argument   Wanted item 4 asks the answer to name the tool and what could not be read. `NameUnreadArguments` in `McpToolServer.cs` says "could not read its arguments, or failed on them". The tool is named, but the argument is not. The SDK catches the binding exception inside the tool, so the filter never sees it, and the author's reasoning holds up. Naming the argument would mean the filter checking `request.Params.Arguments` against the tool's input schema (top-level kinds for integer, boolean and string). The answer also cannot tell a binding failure apart from a tool that threw. - follow-up: List parameters lost their array type in the schema   The list parameters are now `JsonElement?`, so the schema an agent is shown has no `type: array, items: string` for them. Each one now says "A list of strings" only in its description, as `look`'s `steps` already did. That meets item 5 as written. The type could come back for these parameters through `SchemaCreateOptions.TransformSchemaNode` while the binding stays loose. | 71162 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,685 tests passed

## Tool calls

- implement attempt 1: `search_files` 5, `read_file` 7, `list_files` 1, `build` 1, `test` 3, 1 refused
- review attempt 1: `read_file` 1, `search_files` 4, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A refusal for true or false reads "is a true"   `ListArguments.Read` in `src/Salon.Tools.Mcp/ListArguments.cs` builds the refusal for any other kind from `"a " + ValueKind.ToLowerInvariant()`. For a boolean that gives "The argument select is a true.", which is bad English. The row `[InlineData("true", "a true")]` in `ListArgumentsTests` locks that wording in. "a true or false value" would read properly, and the test row should change with it. - follow-up: Unbindable answer names the tool, not the argument   Wanted item 4 asks the answer to name the tool and what could not be read. `NameUnreadArguments` in `McpToolServer.cs` says "could not read its arguments, or failed on them". The tool is named, but the argument is not. The SDK catches the binding exception inside the tool, so the filter never sees it, and the author's reasoning holds up. Naming the argument would mean the filter checking `request.Params.Arguments` against the tool's input schema (top-level kinds for integer, boolean and string). The answer also cannot tell a binding failure apart from a tool that threw. - follow-up: List parameters lost their array type in the schema   The list parameters are now `JsonElement?`, so the schema an agent is shown has no `type: array, items: string` for them. Each one now says "A list of strings" only in its description, as `look`'s `steps` already did. That meets item 5 as written. The type could come back for these parameters through `SchemaCreateOptions.TransformSchemaNode` while the binding stays loose."

## Files reported changed

- `src/Salon.Tools.Mcp/ListArguments.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Tools.Mcp.Tests/ListArgumentsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
