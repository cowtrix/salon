# Scripts, a shell right, probe tests, search and a tester's read scope

Proposals that are not built. Checked in `src/` on 2026-12-18. No plan owes them.

## Shell right

**Decided 2026-11-25** that agents get no shell to build and test. That makes salon weak at fixing
the build setup itself, such as a broken runner or package restore. For that: a `shell` right, off
by default, granted per step in the workflow, marked in the task summary. Without a sandbox it is
the person's full rights (see `security-gaps.md`). `Rights.cs` has no such right.

## Scripts

**Decided 2026-11-25:** a tool `script` runs a named, registered script, such as a mass rename.
No such tool exists.

- A script is submitted to the Catalogue and approved before anything runs it. An agent does not
  run its own unapproved code.
- Approved scripts are kept and reused by name with parameters. Each call is an event.

Open: the language; what the Catalogue checks, and whether the person signs off; whether an
approved script is pinned by content so an edit needs fresh approval (proposed: yes); where the
register lives (proposed: `docs/salon/scripts/`, committed and outside every write scope). A
script is code with the person's rights, so approval is a security decision, and the submitter's
model should not give it.

## Probe directory

**Decided 2026-11-25:** a verifier may add probe tests only in a directory git ignores, which the
project names so its test runner finds it. The driver confirms git ignores it before a task. The
verifier runs probes with `test`; nothing else it changes is allowed; they go with the worktree.
Not built: a verifier writes nothing. Since a verifier now reads through salon's tools, one way is
a `probe` tool that writes into salon's own copy.

## Search

A right `search`, a query to one named provider. `salon.json` may offer it (`SearchConfig`), and
no tool is given for it.

## A tester that cannot read the code under test

Proposed: a spec-derived tester gets a checkout from before the implementation, plus the plan, so
that its tests follow the spec and not the code. The driver builds what the step can see. No such
step or checkout exists. It relates to the rule that a step never has write access to the checks
that judge it: check commands are protected configuration, but the author of a change also writes
its tests, and only the review guards that.

## Free-form roles

The designer's freedom: level A picks a template, level B assembles library steps (built,
decided 2026-11-28), level C writes new roles and prompts per task. C was proposed as an
experiment, through the same validator. Not built.

## Project role prompts

`docs/salon/roles/` is meant for a project's own role prompts. It is protected, and salon reads
none.
