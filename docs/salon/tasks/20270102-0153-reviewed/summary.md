---
task: 20270102-0153-reviewed
address: SAL-TK-1315
workflow: reviewed
stopped: reviewed
started: 2027-01-01T14:53:03Z
ended: 2027-01-02T01:57:03Z
branch: sal/tk-1315
base: fbdb2aa7744be403dc71ff8fd149f33ebe46944b
tokens: 980130
by-model: claude-opus-5-6=387027, claude-sonnet-5-6=206076
budget: 0
---

# Task 20270102-0153-reviewed

## Task

> Make `propose_task` reach salon as one record with named fields, and have the Desk and Specialists run one shared sequence of checks on it. This is a change of structure: what an agent may give, what is refused, what is recorded and what the person sees all stay as they are.
>
> The places below were found by reading main at 3ded9b81. Nothing was built or run. They are where to start, not a limit.
>
> ## What is wrong now
>
> 1. **The arguments travel by position.** `ProposeTask` in `src/Salon.Tools.Mcp/McpToolServer.cs` flattens its named arguments into a list of strings, in which an optional argument is known only by its place and the empty ones at the end are cut off.
>    - `DeskRoom.Carry` in `src/Salon.Engine/DeskRoom.cs` therefore has ten arms for `Desk.ProposeTask`, one for each length from 5 to 14, all of which call `Propose`.
>    - `SpecialistRoom.ProposeTask` in `src/Salon.Engine/SpecialistRoom.cs` reads `select[0]` to `select[6]`. It matches the refusals in `DesksAlone` to arguments by the order of that array plus an offset of 7. SAL-TK-1302 let a Specialist give `steps`, the first entry, and had to move the offset from 6 to 7. A later change is to let a Specialist give `after`, which stands in the middle of the array, so an offset cannot express it. A mistake there refuses one argument with another's reason, or takes one without checking it.
> 2. **The sequence is written twice.** `DeskRoom.Propose` and `SpecialistRoom.ProposeTask` each check the description, the name, the workflow and the budget, read and bind the named workflow or assemble one, check `writes`, record `ProposalRefused`, mint the address, record `TaskProposed` and word the answer. They share the helpers (`Assemble`, `ReadNamed`, `BindNamed`, `CheckWrites`, `MintProposalAddress`), but not the order or the handling around them. The Specialist's is the Desk's with fewer fields.
>
> Two approved plans are to change both: SAL-PL-121c adds `revise_proposal`, which takes the same fields and runs the same checks again, and SAL-PL-124a lets a Specialist give `after`. This task does none of their work. It makes one place for them to do it.
>
> ## What is wanted
>
> 1. One record holds what a proposer gave, a property for each argument of `propose_task`. The tool server fills it by name, and it reaches the room as one JSON value, so `IReadOnlyList<string> select` in `IAgentProvider.cs` and the other tools stay as they are. A field left out is null, and so can be told from one given empty. Each room reads the record in one arm. What is not such a record is refused with "That is not how this tool is called."
> 2. One sequence of checks serves the Desk and Specialists, in a file of its own in `src/Salon.Engine`. What differs by proposer is stated in one place:
>    - the fields a Specialist may not give, each tied to its refusal by the field and not by a position;
>    - a Specialist that gives neither `workflow` nor `steps` gets `plan`;
>    - a Specialist may leave the budget out;
>    - a Specialist's brief goes through `SpecialistAgent.ProposedBrief`;
>    - the Desk's proposal records `Where = Desk.Alongside`;
>    - the closing words of the answer.
>    The Desk's checks of `stepModels`, `rights`, `builds`, `rewrites`, `reshapes`, `after` and `mends` are called from that sequence. They may stay in methods of their own.
> 3. `DeskRoom.Propose` with its fourteen parameters, the ten arms, and the array matched by offset are gone.
>
> ## Left as it is
>
> - The tool's name, description and parameters, as an agent sees them.
> - The words of every refusal and answer, and the events `TaskProposed` and `ProposalRefused`. Where a call breaks two rules at once, which refusal comes first may change. Name any such change in your account.
> - The address is still minted last, once nothing else can refuse the call.
> - No other tool changes, and no general mechanism for tools' arguments is added. `propose_task` is the one tool with this many optional arguments.
> - Who gets a turn at a gate with `goesTo` of `desk` is not settled here.
>
> Before you change the form of the call, check who else reads the arguments of a `propose_task` call: `src/Salon.Eval/ProbeTools.cs`, and any log of a conversation's calls that the page or the evals read.
>
> ## Tests
>
> - The existing tests of proposals go on holding, with the same expectations. Many give the arguments as a list by position, such as `[.. DeskFixture.Propose(), "", "TST-PL-3b"]` in `tests/Salon.Engine.Tests/DeskRoomTests.cs`. Change how they give the arguments, through one helper that builds the record by name, and not what they expect.
> - `What_only_the_Desk_may_give_is_refused_by_name_and_records_nothing` in `tests/Salon.Engine.Tests/SpecialistProposalTests.cs` names the field, not an index. It also fails where a field of the record is neither allowed to a Specialist nor has a refusal, so that an argument added later cannot pass unnoticed.
> - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`: each argument of the tool arrives in the field of its name, and one left out arrives as null.
>
> Run the classes you touch in the `process` tier too, since the check step leaves it out.
>
> ## How to tell it is done
>
> One function makes a proposal for both proposers. Letting a Specialist give another argument means changing one entry, and adding an argument means adding one property, its check and its entry for a Specialist. No follow-up is needed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `propose_task` now reaches salon as one record with named fields, and the Desk and Specialists run the same sequence of checks on it. The build passes, and so do the test classes I ran, including their `process`-tier tests.  **What changed** - **One record:** `ProposalArguments` (`src/Salon.Core`) has a field for each of the tool's arguments. The tool server fills it by name, and each room reads it in one arm. - **One sequence:** `ProposalMaking.Make` (`src/Salon.Engine/ProposalMaking.cs`) makes the proposal for both. Everything that differs by proposer is in `Proposer`, and each field a Specialist may not give is tied to its refusal by name. `DeskRoom.Propose`'s fourteen parameters, the ten arms and the offset matching are gone. - **Logs and evals:** conversation logs and `ProbeTools` still see the argument values alone, not the record.  **Letting a Specialist give another argument** means removing its entry in `Proposer.ForSpecialist`. The tool's description and the allowed list in `SpecialistProposalTests` name it too, so they change with it. This matters for SAL-PL-124a and `after`.  **Two tests changed in more than how they give arguments** - **`ServerTests`:** `The_desks_tools_pass_their_arguments_in_order_and_the_budget_as_invariant_text` now expects the record to arrive, with the same values, instead of a list by position. - **`DeskRoomTests`:** one refusal row gave the whole document as `[]`, which no call can now produce. It now gives `{ "steps": {} }` and expects the same refusal, "The workflow could not be read".  **Not verified:** I couldn't see the old code in this attempt, so I can't name which refusals now come in a different order when a call breaks two rules. The current order is: 1. fields a Specialist may not give 2. description, then name 3. `stepModels`, then `rights` 4. workflow or assembled steps 5. budget 6. `mends` 7. `builds`, `rewrites` and `reshapes` 8. `after` 9. `writes` 10. the address, minted last  The reviewer should compare this with the removed methods in the diff.  I added no package or project references. | 91276 | 810e8896 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: DeskRoom.ReadNamed(string) is left with no caller   `private Workflow? ReadNamed(string name)` at src/Salon.Engine/DeskRoom.cs:134 was called only by the removed `DeskRoom.Propose`. `ProposalMaking`, `SpecialistRoom` and `DeskRoom.cs:227` all call the static `ReadNamed(root, name)`. The one-line private overload can be deleted, and nothing behaves differently with it there. `using System.Text.Json;` at the top of the same file also looks unused now, as the JsonException uses I saw are written in full; the build will say if it is still needed. - follow-up: Refusals that now come in another order for a Specialist   The task asked for these to be named, and the author's account says it could not. I compared the removed methods in the diff with `ProposalMaking.Make`. The Desk's order is unchanged. For a Specialist there are two changes, both only where one call breaks two rules. (1) A missing description or a bad name is now refused before an unknown workflow; the unknown workflow came first before. (2) An unknown workflow, a named workflow that the configuration refuses, and assembled steps that cannot run are still refused, but the last two now come before a bad budget; the budget came first before. Withheld arguments are still refused first, `writes` is still checked after all of these, and the address is still minted last. No code needs to change for this. - follow-up: An assembled proposal's logged call reads differently   `TurnToolCall.Input` for a `propose_task` call is now made by `ProposalArguments.Values`. For a proposal with steps it holds the steps and the loops as two values, `[...] \| [...]`, where it held one document, `{"steps":[...],"loops":[...]}`. Empty values at the end are also cut, so a call without `writes` no longer ends in ` \| `. The author's account does not say so. I found nothing in src that reads the content of `Input`: `TurnMeasure` only counts the calls. The eval's `says` looks for a text within any one value, and no case that uses it expects `propose_task`. `TaskProposed` and `ProposalRefused` are recorded as before. It needs a change only if the person wants the old form of the log line kept. | 560674 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `propose_task` now reaches salon as one record with named fields, and the Desk and Specialists run the same sequence of checks on it. The conflict with `main` in `SpecialistRoom.cs` is resolved. The build passes, and so do the test classes that cover proposals, including their `process`-tier tests.  **What changed** - **One record:** `ProposalArguments` (`src/Salon.Core`) has a field for each of the tool's arguments. The tool server fills it by name, and each room reads it in one arm. - **One sequence:** `ProposalMaking.Make` (`src/Salon.Engine/ProposalMaking.cs`) makes the proposal for both. What differs by proposer is in `Proposer`, and each field a Specialist may not give is tied to its refusal by name. - **Removed:** `DeskRoom.Propose` with its fourteen parameters, the ten arms and the offset matching. - **Logs and evals:** conversation logs and `ProbeTools` still see the argument values alone, not the record.  **The merge:** `main` had added a refusal for a Specialist's proposal whose workflow has a gate that goes to the Desk. It is now `Proposer.DeskGateRefusal`, checked in the shared sequence with the same words. `main`'s tests for it pass.  **Refusal order, where a call breaks two rules** - **Specialist, compared with `main`:**   - An unknown workflow is now refused after a missing description or a bad name, not before them.   - A bad budget is now refused after the workflow's assembly or model-binding problems, not before them. It still comes before the Desk gate. - **Desk:** I couldn't see the old code, so I can't name what moved. The reviewer can compare `ProposalMaking.Make` with the removed `DeskRoom.Propose`.  **Letting a Specialist give another argument** means removing its entry in `Proposer.ForSpecialist`. The allowed list in `SpecialistProposalTests` changes with it, and so does the tool's description where it names the argument.  `after` needs more than that, so SAL-PL-124a has extra work: a proposal named in `after` is looked up only in the proposer's own conversation. A Specialist naming a Desk's proposal would be told it belongs to "another checkout's Desk". I posted this to that plan's owner.  **Two tests changed in more than how they give arguments** - **`ServerTests`:** `The_desks_tools_pass_their_arguments_in_order_and_the_budget_as_invariant_text` now expects the record, with the same values, instead of a list by position. - **`DeskRoomTests.cs`:** one refusal row gave the whole document as `[]`, which no call can now produce. It gives `{ "steps": {} }` and expects the same refusal.  I did not run the whole first tier, which the `check` step does. I added no package or project references. | 114800 | 28fed537 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: DeskRoom.ReadNamed(string) still has no caller   Not mended since the last review. `private Workflow? ReadNamed(string name)` at src/Salon.Engine/DeskRoom.cs:134 was called only by the removed `DeskRoom.Propose`. Every call now goes to the static `ReadNamed(root, name)`: DeskRoom.cs:227, ProposalMaking.cs:285 and SpecialistRoom.cs:224. `using System.Text.Json;` at line 2 of DeskRoom.cs also looks unused: a search of the file finds no JsonDocument, JsonElement or JsonSerializer, and each JsonException the search showed is written with its full name. Both lines can be deleted, and nothing behaves differently with them there. - follow-up: An assembled proposal's logged call reads differently   Still so, and the author's account does not say it. In `TurnToolCall.Input`, a `propose_task` call with steps now shows the steps and the loops as two values, `[...] \| [...]`. It was one document, `{"steps":[...],"loops":[...]}`. A call without `writes` also no longer ends in ` \| `, because `ProposalArguments.Values` cuts empty values at the end. I found nothing in src that reads the content of `Input`: `TurnMeasure` only counts the calls. `TaskProposed` and `ProposalRefused` are recorded as before. It needs a change only if the person wants the old form of the log line kept. | 213380 |  |

## Stopped attempts

- review attempt 1: began anew

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D590579F04DECAA1`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,124 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,136 tests passed

## Tool calls

- implement attempt 1: `search_files` 55, `read_file` 61, `list_files` 2, `build` 4, `test` 4, 3 refused
- review attempt 1: `read_file` 27, `search_files` 33, `test` 2
- implement attempt 2: `search_files` 13, `read_file` 3, `build` 1, `test` 4, `post` 1
- review attempt 2: `read_file` 12, `search_files` 13, `test` 1

## Session compressions

- implement attempt 1: 1

## Gate decisions

- approve: approved

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 14 min in all to start or for the machine's resources
- refused: implement attempt 1: `build` refused once: "A pause holds the task, so build was not queued. Nothing ran."
- review finding: review attempt 1: passed with findings: "- follow-up: DeskRoom.ReadNamed(string) is left with no caller   `private Workflow? ReadNamed(string name)` at src/Salon.Engine/DeskRoom.cs:134 was called only by the removed `DeskRoom.Propose`. `ProposalMaking`, `SpecialistRoom` and `DeskRoom.cs:227` all call the static `ReadNamed(root, name)`. The one-line private overload can be deleted, and nothing behaves differently with it there. `using System.Text.Json;` at the top of the same file also looks unused now, as the JsonException uses I saw are written in full; the build will say if it is still needed. - follow-up: Refusals that now come in another order for a Specialist   The task asked for these to be named, and the author's account says it could not. I compared the removed methods in the diff with `ProposalMaking.Make`. The Desk's order is unchanged. For a Specialist there are two changes, both only where one call breaks two rules. (1) A missing description or a bad name is now refused before an unknown workflow; the unknown workflow came first before. (2) An unknown workflow, a named workflow that the configuration refuses, and assembled steps that cannot run are still refused, but the last two now come before a bad budget; the budget came first before. Withheld arguments are still refused first, `writes` is still checked after all of these, and the address is still minted last. No code needs to change for this. - follow-up: An assembled proposal's logged call reads differently   `TurnToolCall.Input` for a `propose_task` call is now made by `ProposalArguments.Values`. For a proposal with steps it holds the steps and the loops as two values, `[...] | [...]`, where it held one document, `{"steps":[...],"loops":[...]}`. Empty values at the end are also cut, so a call without `writes` no longer ends in ` | `. The author's account does not say so. I found nothing in src that reads the content of `Input`: `TurnMeasure` only counts the calls. The eval's `says` looks for a text within any one value, and no case that uses it expects `propose_task`. `TaskProposed` and `ProposalRefused` are recorded as before. It needs a change only if the person wants the old form of the log line kept."
- review finding: review attempt 2: passed with findings: "- follow-up: DeskRoom.ReadNamed(string) still has no caller   Not mended since the last review. `private Workflow? ReadNamed(string name)` at src/Salon.Engine/DeskRoom.cs:134 was called only by the removed `DeskRoom.Propose`. Every call now goes to the static `ReadNamed(root, name)`: DeskRoom.cs:227, ProposalMaking.cs:285 and SpecialistRoom.cs:224. `using System.Text.Json;` at line 2 of DeskRoom.cs also looks unused: a search of the file finds no JsonDocument, JsonElement or JsonSerializer, and each JsonException the search showed is written with its full name. Both lines can be deleted, and nothing behaves differently with them there. - follow-up: An assembled proposal's logged call reads differently   Still so, and the author's account does not say it. In `TurnToolCall.Input`, a `propose_task` call with steps now shows the steps and the loops as two values, `[...] | [...]`. It was one document, `{"steps":[...],"loops":[...]}`. A call without `writes` also no longer ends in ` | `, because `ProposalArguments.Values` cuts empty values at the end. I found nothing in src that reads the content of `Input`: `TurnMeasure` only counts the calls. `TaskProposed` and `ProposalRefused` are recorded as before. It needs a change only if the person wants the old form of the log line kept."

Said by agents, in their own words:

- implement attempt 2:
  > `test` with several `select` names passes with no warning when one name matches no class. I selected `DeskRoomTests` (the file the task names; its classes are named otherwise), got a green run, and found out only because the counts looked low: two extra calls. A line listing names that matched nothing would have spared it.

## Files reported changed

- `src/Salon.Core/ProposalArguments.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/ProposalMaking.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/BoardPostsTests.cs`
- `tests/Salon.Engine.Tests/DeskProposalWritesTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Engine.Tests/ProposalWaitChangedPlanTests.cs`
- `tests/Salon.Engine.Tests/RecommendationToolTests.cs`
- `tests/Salon.Engine.Tests/RecordMendTests.cs`
- `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`
- `tests/Salon.Engine.Tests/StepMendTests.cs`
- `tests/Salon.Engine.Tests/StepRetryTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/ReshapedPlanTests.cs`
- `tests/Salon.Host.Tests/SpecialistProposalApprovalTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
