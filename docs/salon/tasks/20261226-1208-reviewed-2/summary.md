---
task: 20261226-1208-reviewed-2
address: SAL-TK-915
workflow: reviewed
steps: SAL-PL-86h
stopped: reviewed
started: 2026-12-26T01:08:09Z
ended: 2026-12-26T01:32:15Z
branch: sal/tk-915
base: 4dba710c59a7fd9bbf6d75819564e312ce9416a5
tokens: 183549
by-model: claude-opus-5-6=50910, claude-sonnet-5-6=81729
budget: 0
---

# Task 20261226-1208-reviewed-2

## Task

> Where to start, with what was read there, all under `src/Salon.Core/Texts/`:
>
> - `brief-rule.md`: one line of four sentences. The Desk's text, the plan role and the owner's texts for `brief` and `mend` each take it in through `{{briefRule}}`. A sentence put here reaches the Desk, a plan's owner and a planner at once. The first rule goes here, and so does the part of the second rule about a brief that cites a question.
> - `desk.md`: the sentence to remove is the one that holds "places to write or the time limits". Its neighbours that say what salon's prompt tells a step stay.
> - `specialist.md`: it does not take in `{{briefRule}}`, so it needs its own words for the second rule. "Your tasks" and "Work that stops" are near the third rule, and "Asking the person" is near its last sentence. The fourth rule belongs in "Shared plans", which today says to keep next steps, open questions and evidence in the plans, and to propose a plan where none has the Specialist's line. "Your notes" says that pending work belongs in the shared plans, so check that it does not contradict the fourth rule.
>
> What to watch:
>
> - `tests/Salon.Core.Tests/BriefRuleTests.cs` fails where `desk`, `owner-tool-brief`, `owner-tool-mend` or `plan` carries a sentence of `brief-rule.md` itself, and where the rule stands twice in one text.
> - The rule that a committed document cites no question without an answer must reach the Desk, a plan's owner and a Specialist. `brief-rule.md` reaches the first two.
> - These texts are sent at every turn or step. Keep each rule to a sentence or two and merge with a sentence that is there where you can.
>
> Settled: the words are general to every Specialist and name none. No new test reads the words.
>
> Done when each of the four rules stands once in each text that needs it, the old sentence is gone from `desk.md`, and `BriefRuleTests` and the text rules pass.
>
> The step's line, as the user approved it: **Standing texts get four new rules.** This step holds the words of the dropped steps `SAL-PL-86n`, `SAL-PL-86t` and `SAL-PL-86u` too. First, a brief omits what salon enforces. The rule that a brief leaves out everything salon enforces goes into `brief-rule.md`, which the Desk, a plan's owner and a planner all get. The rule covers the places to write and the time limits, and more, with examples, such as that no agent can activate a Specialist. `desk.md` loses its own sentence that a description does not repeat the places to write or the time limits, so that the rule stands once. `desk.md` keeps the sentences that say what salon's prompt tells a step. Second, a cited question gives its words. The standing texts of the Desk, a plan's owner and a Specialist say that a brief which cites a question gives the question's words, not only its address. The standing texts also say that a committed document cites no question that has no answer. Third, a landing or refusal is reviewed. `specialist.md` says that after a landing or a refusal a Specialist compares what landed with its goal before it sends out more work. A Specialist proposes no new work while the Specialist asks why its last proposal was refused. Where decisions for the person depend on one another, the Specialist brings one at a time. The words are general to every Specialist. Fourth, the record and the text agree. Where a Specialist's definition names where its record is kept, `specialist.md` tells the Specialist to keep next steps and evidence there, and does not lead the Specialist to ask for a plan for the record. Where no record is named, the text stays as now. Work that spans several tasks still starts with a plan. No test reads the words. The text rules check the text.
>
> This is step SAL-PL-86h of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The four rules are in the standing texts, and `SAL-PL-86h` is ticked. The build passes, and so do `BriefRuleTests` and the text rules.  - **Briefs omit what salon enforces:** this is in `brief-rule.md`, with the places to write, the time limits and Specialist activation as examples. The old sentence is gone from `desk.md`, and the sentences about what salon's prompt tells a step stay. - **Cited questions:** the two sentences (a brief gives the question's words; a committed document cites no unanswered question) are in `brief-rule.md` and, in their own words, in `specialist.md`. - **Landings and refusals:** `specialist.md` has all three rules, under "Your tasks" and "Asking the person". - **Named record:** under "Shared plans", a Specialist whose definition names a place for its record keeps it there and proposes no plan just to hold it. "Your notes" now allows for that record too, so the two don't contradict each other. Work spanning several tasks still starts with a plan.  **Choices to check:** - The step names next steps and evidence for the named record. I included open questions too, so a Specialist isn't led to propose a plan just to hold them. - I also updated `docs/salon/manual/server.md`, which the plan doesn't list for this step. It describes a Specialist's standing instructions and would otherwise have been out of date.  **Not verified:** whether agents actually follow the new words. No test reads them, as the step asked.  **Follow-up:** a plan owner with both the `brief` and `mend` tools reads the whole brief rule twice. This was already so before this change, but the rule is now longer. | 81729 | 9f4ba1a7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: How a Specialist writes its named record is not said   src/Salon.Core/Texts/specialist.md:91 tells a Specialist to keep next steps, open questions and evidence in the place its definition names. Line 9 says that the Specialist writes no file. For plans the text goes on to say how: propose a planning task. For a named record nothing says that the Specialist changes it by a task of its own within its grant, or by pass_up where the grant does not reach it. The step's line did not ask for this, so it does not hold the change. One sentence after line 92 would settle it. - follow-up: Overlong source line in server.md's Specialist passage   docs/salon/manual/server.md, under "A session is told the Specialist's name": the line that begins "record, to propose a plan for work that spans several tasks" runs far past the width of its paragraph. The new clauses were wrapped, but the text after them was not. It renders the same. The words match specialist.md. - follow-up: An owner with brief and mend reads the brief rule twice   owner-tool-brief.md and owner-tool-mend.md each take in {{briefRule}}, so an owner given both tools is told the whole rule twice. That was so before this change, but brief-rule.md has grown from four sentences to seven. BriefRuleTests gives the owner one tool at a time, so it does not see the repeat. | 101820 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,202 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 20, `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 6, `test` 1, `list_files` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: How a Specialist writes its named record is not said   src/Salon.Core/Texts/specialist.md:91 tells a Specialist to keep next steps, open questions and evidence in the place its definition names. Line 9 says that the Specialist writes no file. For plans the text goes on to say how: propose a planning task. For a named record nothing says that the Specialist changes it by a task of its own within its grant, or by pass_up where the grant does not reach it. The step's line did not ask for this, so it does not hold the change. One sentence after line 92 would settle it. - follow-up: Overlong source line in server.md's Specialist passage   docs/salon/manual/server.md, under "A session is told the Specialist's name": the line that begins "record, to propose a plan for work that spans several tasks" runs far past the width of its paragraph. The new clauses were wrapped, but the text after them was not. It renders the same. The words match specialist.md. - follow-up: An owner with brief and mend reads the brief rule twice   owner-tool-brief.md and owner-tool-mend.md each take in {{briefRule}}, so an owner given both tools is told the whole rule twice. That was so before this change, but brief-rule.md has grown from four sentences to seven. BriefRuleTests gives the owner one tool at a time, so it does not see the repeat."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Texts/brief-rule.md`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist.md`
