---
task: 20270102-1229-assembled
address: SAL-TK-1320
workflow: assembled
stopped: gate
started: 2027-01-02T01:30:02Z
ended: 2027-01-02T01:34:11Z
branch: sal/tk-1320
base: 4c6d8c7920aa34a0bfe10d198b8c8f4c992920b8
tokens: 174616
by-model: claude-opus-5-6=47640, claude-sonnet-5-6=79336
budget: 0
---

# Task 20270102-1229-assembled

## Task

> Bring four passages of the documents up to date with work that has merged. Change nothing else, and check each statement against the code named.
>
> 1. `docs/salon/manual/server.md`, "A Specialist proposes a task". SAL-TK-1313 merged as 26605f9e: `ProposeTask` in `src/Salon.Engine/SpecialistRoom.cs` refuses a workflow, named or assembled, that has a gate with `goesTo` of `desk`. Say that such a proposal is refused and records nothing, because in a Specialist's task every gate goes to the person. One sentence, or one short bullet beside "A workflow may be assembled".
>
> 2. `docs/salon/design.md`, "The process fits the work": "a repository may write its own, and the Desk may assemble one for a single task". Since SAL-TK-1302 a Specialist may assemble one too, in a proposal. Write "and one may be assembled for a single task", or words as short. Leave the rest of the document as it is.
>
> 3. `docs/salon/styles/layout.md`, the rule that ends "The icon is never all that names the agent, and a screen reader does not read it." SAL-TK-1308 draws the receipts under a post of the board as a row of the agents' icons with no name beside them (`Marked` and the markup that calls it in `src/Salon.UI/World/BoardView.razor`). There the name and how the delivery stands are in the icon's tip, and a screen reader is given the same words as its label. Add that row as the one exception, and say where the name is.
>
> 4. `docs/salon/styles/layout.md`, the rule on a repository's board under "Where each thing is read and answered": "Under its text each post shows who was given it and the turns each has taken since." Make the sentence agree with what `BoardView.razor` draws now: the row of icons, and what of a delivery is in the tip. Keep it to a sentence or two.
>
> Keep the plain style of these documents (`docs/salon/styles/language.md`). Do not describe work that has not merged: SAL-PL-124 will later let a Specialist give `after`, so do not write of it. Where a passage already says what is asked, leave it and say so in the account.
>
> Done when the four passages agree with the code and no other passage has changed. No follow-up is needed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I updated all four passages; none of them already said what was asked.  1. **`docs/salon/manual/server.md`:** a new bullet under "A workflow may be assembled" says a proposal with a gate that goes to the Desk, named or assembled, is refused and records nothing. This matches `ProposeTask` in `src/Salon.Engine/SpecialistRoom.cs`. 2. **`docs/salon/design.md`:** "and the Desk may assemble one" now reads "and one may be assembled". 3. **`docs/salon/styles/layout.md`, the icon rule:** it now names the row of icons under a board post as the one exception. The name and delivery state are in the icon's tip, and a screen reader gets the same words as its label. 4. **`docs/salon/styles/layout.md`, the board rule:** it now describes one icon for each agent the post tags or was given to, with the plan's address beside an owner's. The icon is in colour where the post was given, and the tip says when and how many turns have passed, or that it is not yet given or has no record.  I checked the statements against `BoardView.razor`, `salon.css` and `SpecialistRoom.cs`. I did not look at the page itself.  One sentence I left alone is now too broad. In the same `server.md` section, "Any workflow a Desk may propose may be named" does not hold for a workflow with a Desk gate. The new bullet states the refusal, but changing the older sentence was outside the task, so I reported it as a follow-up. | 79336 | 185899ab |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 95280 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `D590579F04DECAA1`

## Tool calls

- write attempt 1: `search_files` 9, `read_file` 4
- review attempt 1: `read_file` 4, `search_files` 6

## Friction

None the log has.

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
