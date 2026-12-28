# Submodules a consumer may change: the design written up

Work done by hand on 2026-12-28, in a conversation with the person. No code was changed, and no
build or test was run.

## What was done

- **Where submodule support stands was read.** SAL-PL-92 is landed and in the installed build
  `bc7a1798d5e3`. Its two human steps, `SAL-PL-92e` and `SAL-PL-92m`, are not done. Callistemon.Blazor
  is still the folder `web/Ui` of project-nova.
- **A new rule was agreed with the person**, in place of Choice 85 of SAL-TK-997 for a submodule
  that is opted in: a consumer's task may change the library on the consumer's own branch of it,
  a landing merges the library side first, and the library alone owns `main`.
- **`docs/salon/plans/submodule_consumer_branches_plan.md` was opened.** It holds what was read,
  the person's words, the design proposed, what is open and an outline of steps. It has no address.
- **`docs/salon/manual/plugins/design.md` was given two paragraphs** that point to the plan, where
  it speaks of the cost of a separate repository and of who established a pass.

Not done: `manual/workflows.md` and SAL-PL-92's document are as they were, since nothing built has
changed. Nothing in project-nova was touched. No reader on another model has checked the plan
against the code.

## Friction

- **A decision recorded as a choice read as a rule.** Choice 86 says "You push; salon never does."
  The person, 2026-12-28: "this was more of a description than a proscription." SAL-PL-92 and the
  manual then built on it as a limit. A choice's record does not say whether the person meant to
  forbid the other options or only picked one for now.
- **Two plans in two repositories decided the same question opposite ways within a day.** NOV-PL-20
  recorded that tasks must write the submodule; SAL-PL-92 chose that they never do. Neither plan's
  author was shown the other's decision.
- **Whether an approved plan's document may take a note by hand was not clear.** SAL-PL-92's
  document was left alone for fear that salon would take the edit for a change to the plan. That
  was not tried. So that Choice 85 is replaced is recorded only in the new plan.
