# SAL-CN-1 Address

Kind `CN`: a project term with an agreed meaning.

## Definition

An **address** is the one agreed, unmistakable way to refer to a thing, so that agents and
the human can collaborate without several good names for one concept.

The reason is uniformity. A thing may well have a good name, and may have several; what
collaboration needs is one name for it that cannot be mistaken. Uniformity matters more than
the quality of any single name. (design.md section 15, as the human restated it on
2026-11-25.)

## The shortcode

The written form of an address is its **shortcode**:

```
<PREFIX>-<KIND>-<number>        SAL-TK-7
```

- `PREFIX`: three capital letters or digits. It belongs to the repository: the one its
  `salon.json` gives, else the first three letters and digits of its name, filled out with `X`.
- `KIND`: two capital letters, the kind of thing. The kinds are fixed by salon (the table in
  design.md section 15). No project setting adds kinds.
- `number`: a sequential number within the prefix and kind, written with no leading zeroes:
  `SAL-TK-7`, not `SAL-TK-0007`. It is at least 1. An address written with leading zeroes is
  still read as the same address.

## Parts beneath a thing

A part of a thing is addressed beneath it, after a slash:

```
SAL-TK-7/implement        a step of the task
SAL-TK-7/implement/2      the second run of that step
```

A step of a plan is the one exception, decided 2026-11-30: it is written after the plan's
address with no slash, `SAL-PL-1a`, because it is put where a slash is awkward (`after`, a
command, a commit message) and must not be mistaken for a stage of a task's workflow. It
is written with a small letter and read in either case. The letters `i`, `l` and `o` are
never given, and after `z` comes `aa`. A choice in a plan (SAL-CN-7) is addressed as a plan's
step is, `SAL-PL-1m`.

Files and symbols keep their paths and names, which are already single.

## Rules

- Addresses are issued by the Catalogue's allocator (`src/Salon.Engine/Catalogue.cs`), which
  gives the next number of any kind and knows nothing of what a kind is. An agent never makes
  one up.
- An address is never reused. Within one clone of a repository the allocator gives no number
  twice; two clones that both allocate can collide, which design.md section 16 records as not
  yet dealt with.
- A task is named by its address or by its dated id. Its `TK` address is given when it starts,
  and is its only one; it keeps its dated id as the name of its folder and branch.
- A Desk's proposal has a `PR` address, given when the Desk proposes it. The task that comes
  of it is given its own `TK` address when it starts. A proposal cannot be named in `after`:
  chaining is not built, and the Desk proposes a dependent task once the first is approved.
- A task from before the Catalogue has no address, and its id serves.
- A repository has no address. A link has none and is named by its ends.
- A Desk's address has the kind `DK` (`plans/done/canvas_plan.md`).

## Terminology

"Address" is the concept and "shortcode" is its written form. Do not call it a tag, a handle
or an id: a task's dated id is a different name, kept beside its address.

## Addresses of concepts

A task that writes a new concept asks salon for its `CN` address. Its validated workflow
decides whether it may: an authoring step must be able to write a new file under
`docs/salon/concepts/`, within the plan's territory where the task has one. No other
permission is involved. A plan's `PL` address comes only with a task of the `plan` workflow
that writes a new plan, so a `docs` task is refused one. A refused request spends no number.

A request is made as the task starts (`TaskOptions.NewAddress`) or by the writing step with
`request_address`. The allocator is that of the repository's main checkout, whichever branch
is checked out there, also for a task in a linked worktree. The address is given even where
`catalogue.json` could not be committed, and the task records why.

A task has one new concept address. It is recorded in the task's log and put in its writer's
prompt, and asking again, in a retry or after a resume or restart, gives the same one. Where
salon was cut off between numbering and recording, the claim kept in the catalogue's mark
gives the same number: for a request from a step, and for a start whose task id the caller
gave. A start with a new dated id cannot be matched with the one cut off, and its number is
left unused.

A change to a concept that exists keeps its address and asks for nothing. An address gives no
right to write, and agents never edit `catalogue.json`. SAL-CN-1 to SAL-CN-13 were numbered
by hand; salon numbers above the catalogue and above the concept files it finds.

A concept's file is `docs/salon/concepts/<address>-<term>.md`, as `SAL-CN-10-gate.md`. The
term is for a person reading the folder; the address is what is cited.
