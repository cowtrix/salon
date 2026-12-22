---
task: 20261222-1940-reviewed
address: SAL-TK-665
workflow: reviewed
steps: SAL-PL-63a
stopped: reviewed
started: 2026-12-22T08:40:28Z
ended: 2026-12-22T08:50:02Z
branch: sal/tk-665
base: 2223ff53d20ff114da2cce84ba9903296078f13e
tokens: 114837
by-model: claude-opus-5-5=26999, claude-sonnet-5-5=60839
budget: 0
---

# Task 20261222-1940-reviewed

## Task

> Goal: a task's record and its prompt can hold several rewritten plans, while every log and proposal written before this change reads as it does now. This step changes `src/Salon.Core` and `tests/Salon.Core.Tests/` only. Do not touch `PlanTasks.cs`, `Driver.cs`, `PlanBranches.cs` or the `Plans.Report` signature. Steps b and c do those.
>
> Where to change:
> 1. `src/Salon.Core/Plans.cs`: add `Plans.Named(string? text)`. It returns `IReadOnlyList<string>`: the text split on commas, each part trimmed and upper-cased, empty parts and repeats dropped, first-seen order kept. Null or blank text gives an empty list. It does not check that a part is a plan address; callers do that.
> 2. `src/Salon.Core/Events.cs`, `TaskStarted` (about lines 146–162, beside `WritesPlan` and `RewrittenDocument`): add `RewrittenPlans`, a nullable list of plan and document. A small record such as `RewrittenPlanStart(string Plan, string Document)` is fine. It is null when absent, so old logs and non-rewrite tasks serialize as before. Keep `WritesPlan` and `RewrittenDocument`. Their doc comments should say that for a rewrite they hold the lead plan, the first one named.
> 3. `src/Salon.Core/TaskState.cs` (fold at about line 355): add `TaskState.RewrittenPlans`, a non-null list. Where the event carries `RewrittenPlans`, use it. Otherwise, where `WritesPlan` and `RewrittenDocument` are both set, it is that one plan. Otherwise it is empty. `NotInPlan`, `OpenForPlan` and everything else that reads `WritesPlan` stay as they are, on the lead plan.
> 4. `src/Salon.Core/Desk.cs`, `TaskProposed.Reshaped` (line 46): take every plan of `Plans.Named(Rewrites)` in place of the one `Rewrites` string, still concatenated after `Reshapes` and made distinct. Update the doc comment at line 40 to say that `Rewrites` may be a comma-separated list. `Rewrites` itself stays a string.
> 5. `src/Salon.Core/PromptBuilder.cs`, section "The plan's address" (about lines 71–85):
>    - Where `state.RewrittenPlans` has two or more plans, name every plan and its document. Say that the first is the lead and that the task's questions are listed in the lead's document. Tell the planner to rewrite each plan where it is, not as a new plan, and to keep each plan's ticked steps and parts as they are, with their letters. Say that no other plan is given an address and that no other plan is to be changed.
>    - Where there is one plan or none, the output must be byte-for-byte what it is today.
>    - `ProjectBoard` (about line 430): also add every plan in `state.RewrittenPlans` to `plans`.
>
> Tests, in `tests/Salon.Core.Tests/`, next to the existing fold, Desk and prompt tests:
> - A `TaskStarted` with only `WritesPlan` and `RewrittenDocument` set folds to one rewritten plan. Build it as an old log would: from JSON without the new field, if the tests deserialize logs that way.
> - A `TaskStarted` with `RewrittenPlans` of two plans folds to both, in order.
> - A `TaskProposed` with `Rewrites = "SAL-PL-3"` has `Reshaped` of exactly `["SAL-PL-3"]`.
> - `"SAL-PL-60, SAL-PL-61"` gives both, once each, in order. Also cover repeats and lower case, such as `"sal-pl-60,SAL-PL-60 , SAL-PL-61"`, through `Plans.Named` and through `Reshaped`.
> - The author prompt of a two-plan rewrite contains both plan addresses and both document paths.
> - The single-plan rewrite prompt is unchanged. Assert the existing exact sentences ("which is there already, and its document is …", "Its ticked steps and parts are kept as they are"), or compare against the text that the existing single-plan test expects.
>
> Done when: `dotnet build` passes, the whole `tests/Salon.Core.Tests` project passes, and the existing tests are unchanged and still pass. Tick SAL-PL-63a in `docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md` when it is built.
>
> The step's line, as the user approved it: **Task record holds several plans.** In `src/Salon.Core`: `Plans.cs` defines `Plans.Named`, which splits a comma-separated list of plan addresses, trims and upper-cases each, drops repeats and keeps the order; the caller checks that each is a plan's address. `Events.cs` gives `TaskStarted` a list `RewrittenPlans` of plan and document, null when absent. `TaskState.cs` folds it into `RewrittenPlans`, which for an old log with only `WritesPlan` and `RewrittenDocument` is that one plan. `Desk.cs` makes `TaskProposed.Reshaped` take each plan of the `Rewrites` list through `Plans.Named`. `PromptBuilder.cs` tells the planner of several plans as the author's choice "Prompt for several plans" says, and `ProjectBoard` adds every rewritten plan to the plans a post may be about. Tests in `tests/Salon.Core.Tests/` show that a log written before the change, with `WritesPlan` and `RewrittenDocument` only, folds to one rewritten plan; that a proposal logged with `"SAL-PL-3"` has `Reshaped` of one plan; that `"SAL-PL-60, SAL-PL-61"` gives both once each; and that the prompt of a two-plan rewrite names both documents and the single-plan prompt is unchanged. The fault they catch is a task log or a proposal written before this plan failing to read, or a second plan missing from the planner's prompt.
>
> This is step SAL-PL-63a of the plan in docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-63a is built: a task's record and prompt can now hold several rewritten plans, and old logs and proposals read as before. I ran only `RewrittenPlansTests`, which passed (12 tests). I didn't run `dotnet build` or the whole `Salon.Core.Tests` project. I ran `TextRulesTests` and `QuestionRoundTests` once, and one new test failed before I corrected it. Salon's `check` step will run the full build and tests.  **What changed** - `Plans.Named(text)` splits on commas, trims, upper-cases, drops empty parts and repeats, and keeps the order. Null or blank text gives an empty list. - `TaskStarted` has a new `RewrittenPlans` field, a list of `RewrittenPlanStart(Plan, Document)`, null when absent. The doc comments on `WritesPlan` and `RewrittenDocument` now say they hold the lead plan. - `TaskState.RewrittenPlans` uses the event's list where there is one. Failing that, `WritesPlan` and `RewrittenDocument` together give one plan; otherwise it is empty. - `TaskProposed.Reshaped` now takes every plan of `Plans.Named(Rewrites)`. `Rewrites` is still a string, and its doc comment says it may be a comma-separated list. - In `PromptBuilder`, a rewrite of two or more plans gets its own section, which names each plan and document. It says the first is the lead and the task's questions are listed in its document. It tells the planner to rewrite each plan in place, keep ticked steps and parts with their letters, give no other plan an address and change no other plan. - The one-plan and no-plan prompts are unchanged; the "Its steps are … Give no other plan an address." sentence is skipped only for several plans. - `ProjectBoard` adds every plan in `RewrittenPlans` to the plans a post may be about. - The tests are in the new `tests/Salon.Core.Tests/RewrittenPlansTests.cs`.   - An old `taskStarted` line, read through `SalonJson.ParseEvent`, folds to one plan.   - A two-plan event folds to both, in order.   - `Plans.Named` and `Reshaped` are checked against your examples, including `"sal-pl-60,SAL-PL-60 , SAL-PL-61"`.   - A two-plan prompt contains both addresses and both documents.   - The one-plan prompt keeps the existing exact sentences.  I added no packages or project references, and I didn't touch the files you named off limits. | 60839 | 318633c4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: ProjectBoard's added rewritten plans have no test   `PromptBuilder.ProjectBoard` (src/Salon.Core/PromptBuilder.cs:448) now also takes each plan of `state.RewrittenPlans`, but no test shows that a board post about the second rewritten plan reaches the planner's prompt. The task didn't ask for one, and step SAL-PL-63d tests that the board gets both plans' posts from the Desk side. A first-tier test here would catch the line being dropped. | 53998 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,647 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 11, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: ProjectBoard's added rewritten plans have no test   `PromptBuilder.ProjectBoard` (src/Salon.Core/PromptBuilder.cs:448) now also takes each plan of `state.RewrittenPlans`, but no test shows that a board post about the second rewritten plan reaches the planner's prompt. The task didn't ask for one, and step SAL-PL-63d tests that the board gets both plans' posts from the Desk side. A first-tier test here would catch the line being dropped."

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `tests/Salon.Core.Tests/RewrittenPlansTests.cs`
