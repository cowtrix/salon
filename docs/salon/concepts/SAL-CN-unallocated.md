# SAL-CN-? Address

Kind `CN`: a project term with an agreed meaning. The number in this ticket's own address is
not yet given: see "Its own address" at the end.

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
  design.md section 15), and a project may add kinds in `salon.json`.
- `number`: a sequential number within the prefix and kind, written with no leading zeroes:
  `SAL-TK-7`, not `SAL-TK-0007`. It is at least 1. An address written with leading zeroes is
  still read as the same address.

## Parts beneath a thing

A part of a thing is addressed beneath it, after a slash:

```
SAL-TK-7/implement        a step of the task
SAL-TK-7/implement/2      the second run of that step
```

Files and symbols keep their paths and names, which are already single.

## Rules

- Addresses are issued by the Catalogue's allocator (`src/Salon.Engine/Catalogue.cs`), which
  gives the next number of any kind and knows nothing of what a kind is. An agent never makes
  one up.
- An address is never reused. Within one clone of a repository the allocator gives no number
  twice; two clones that both allocate can collide, which design.md section 16 records as not
  yet dealt with.
- A task is named by its address or by its dated id. It is given an address when it starts
  and keeps its dated id as the name of its folder and branch.
- A task from before the Catalogue has no address, and its id serves.
- A repository and a board have no address. A link has none and is named by its ends.
- A Desk's address has the kind `DK` (`plans/canvas_plan.md`).

## Terminology

"Address" is the concept and "shortcode" is its written form. Do not call it a tag, a handle
or an id: a task's dated id is a different name, kept beside its address.

## Its own address

This ticket is a concept, kind `CN`, and should be `SAL-CN-<n>`. The allocator can give a `CN`
number, but nothing in salon's command line or tools asks it to for any kind but a task
(`Driver.cs` is its only caller), and `docs/salon/catalogue.json` is written only by salon.
The number is therefore the placeholder `?`. The file is named `SAL-CN-unallocated.md`
because `?` cannot be part of a file name on Windows. When a number is allocated, rename the
file to `SAL-CN-<n>.md` and fix the title and the reference in design.md section 15.
