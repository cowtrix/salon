---
task: none
date: 2026-12-18
by hand: the person, reading NOV-PL-3 at its approval gate
---

# NOV-PL-3 is larger than the plan view and its letters are made for

NOV-PL-3 (Nova's documentation shape and migration) came to its approval gate after
revision with 53 steps and 12 gates. Before the revision it had about 90 steps and 31 gates.

## Friction

**The plan view struggles at this size.** NOV-PL-3 pushes the plan's view to its limit, and
the view copes badly. The person said: "PL-3 is now awaiting approval. We should note it as
an example of our plan visualization being pushed to the extreme and somewhat struggling."
(2026-12-18)

**Step letters have run past z.** The steps go from NOV-PL-3b to NOV-PL-3cj, with two
letters from NOV-PL-3aa on. The letters are also out of order: revisions kept old letters
and gave new steps new ones, so NOV-PL-3h comes before NOV-PL-3e and there is no NOV-PL-3a.
A reader cannot tell a step's place or count the plan from its letters.

Proposal, in the person's words: "We should perhaps consider the choice to letter plan
steps alphabetically a-z being a suggestion on restraint on plan size as well - if a plan
needs more than 26 steps, it's probably more than one plan." (2026-12-18) So a plan has at
most 26 steps, a to z. A planner whose work needs more proposes several plans, and the plan
check refuses a plan with more steps than letters. What the cap means for plans that
already pass z, and whether revisions re-letter steps, is for the task to settle.

Tracked by: SAL-TK-564 (`20261218-2136-reviewed`), the 26-step limit and lettering; SAL-TK-565 (`20261218-2136-reviewed-2`), the plan view at large sizes.

**A code task cannot change the concept its code changes.** SAL-TK-564's brief asked it to
change SAL-CN-7, SAL-CN-8 and SAL-CN-11 with the code, as the repository's `CLAUDE.md` asks
("A change to what salon does changes its concept or the manual in the same commit"). The
`reviewed` workflow writes only `src/**` and `tests/**`, so the step was refused and the task
escalated after spending about 1.2M input tokens. SAL-TK-562 met the same gap quietly: it
landed without changing `manual/installing.md` or SAL-CN-3, which still stated the old rule
until they were changed by hand (`480fc86e`). No built-in workflow writes code and the
concepts and manual together, so the rule can be kept only by a second task or by hand, and
the step learns of the gap only when a write is refused.

Tracked by: not yet.
