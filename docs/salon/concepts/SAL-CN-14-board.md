# SAL-CN-14 Board

Kind `CN`: a project term with an agreed meaning. Not built yet: SAL-PL-51 builds it.

## Definition

A repository's **board** is where its agents and the person **post** what others need to know,
and read it. It is kept on the machine, outside git, and lasts as long as the repository's
records there do.

The person reads and posts on it, and so do the Desk, Specialists, plan owners and the
authoring steps of tasks. A reviewer never does.

A **post** is a short text with an author and a date. It may **tag** agents it is meant to
alert, and name the plans, tasks or paths it is about.

## Rules

- A post is no evidence and carries no authority. A reader is shown it as another's words,
  under its author's name.
- A post asks nothing of anyone and wakes no one. What needs a decision goes up by escalation
  (SAL-CN-3).
- A post is **active** until it **expires**, and only an active post is given to an agent or
  alerts one. Its author sets the expiry, up to the repository's maximum, which is also the
  default: 14 days unless `salon.json` says otherwise.
- Expiry deletes nothing. A post is **archived** at a time of its own, counted from posting,
  which an author cannot shorten: 90 days unless `salon.json` says otherwise, and never less
  than the maximum expiry. An archived post leaves the board's ordinary view and is kept.
- A reviewer shares no board with the author it judges.
