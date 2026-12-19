# Composing salon with plugins

**Deferred after SAL-PL-55.** The next work is [helping the person decide at the
Desk](desk-design.md). There is no plan to make profiles take effect.

## What we learnt

- [SAL-PL-54](plan-runs/SAL-PL-54/summary.md) added
  [explaining a step](manual/architecture.md#explaining-a-step). Keep it. It helps
  the person and the Desk distinguish recorded events from what today's settings
  would allow. A workflow id alone cannot tell us where it came from.
- [SAL-PL-55](plan-runs/SAL-PL-55/summary.md) added
  [profile preview](manual/architecture.md#previewing-a-profile). A trial can change
  the model of one review and show why. The same choice is already possible when
  proposing a task. Preview has no effect on running work or the next task.

Leave preview isolated. If it starts to complicate ordinary model selection or work
on the Desk, consider removing it before extending it. Full comparisons from both
plans remain in the history of this file at commit `76338c4b`.

## The idea worth keeping

A person could bring a practice such as visual review into a repository in one
decision. A plugin would supply related contributions, perhaps a reviewer, a check
and a way to inspect pictures. A profile would choose them. Someone looking at a
review could follow it back to the rule and supplier that put it there and see
what would change if they removed it. [Cordis](https://cordis.run/en) inspired
the idea of composing a working system from named contributions.

If we return to it, keep these constraints.

- Salon enforces independent review, protected paths, gates, limits and budgets
  (SAL-CN-10, SAL-CN-4, SAL-CN-13). A plugin can add a requirement. It cannot
  waive one, grant itself access or increase its allowance.
- A checkout, a preview and a Desk proposal grant nothing. The person sees
  the consequences and decides. A change to a dependency can change those
  consequences even when the profile text is unchanged.
- Every choice has an explanation. Missing requirements and conflicts identify
  their sources. Discovery order decides nothing. Keep one way to choose what runs.
- Approved work keeps its terms. The build in use continues it. Check authority
  at use and stop if a required capability is withdrawn. Keep results readable
  without the supplier.

## When to reconsider

Try visual review with an ordinary workflow, an independent reviewer and
[`look`](manual/workflows.md). Find out whether the pictures help someone decide
and where the existing tools fall short. This trial can stand on its own.

Reopen the design when a second domain, perhaps Nova's art or game checks, exposes
a shared need that roles, workflows and settings handle poorly. Bring two real
examples, the repeated work or failure, and the existing complexity a shared
contract would remove. Show how the Desk would help the person use it.

Until then defer saving and adopting compositions, plugin management on the page,
bundling visual review and letting the Desk propose profile changes. Distribution,
third-party execution and a registry have no place in the current programme.

## A worked comparison

In SAL-PL-54's first attempt of an unnamed plan task, the author could write
under `src/**`, use checks, fetch from an allowed host and read a cited task log.
With a provider that calls tools directly, the test observed this offer in order:

`delete`, `build`, `test`, `report`, `name_task`, `cannot_do`, `describe_change`,
`plan_step`, `send_report`, `report_friction`, `post`, `read_board`, `withdraw_post`,
`fetch`, `read_log`.

The test could see the provider request. A later reader of the task log cannot
recover that list from calls alone. The same distinction matters when the Desk
explains a decision.
