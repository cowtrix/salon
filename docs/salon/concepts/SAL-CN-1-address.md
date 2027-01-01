# SAL-CN-1 Address

Kind `CN`: a project term with an agreed meaning.

## Definition

An **address** is the one agreed, unmistakable way to refer to a thing, so that agents and
the human can collaborate without several good names for one concept.

The reason is uniformity. A thing may well have a good name, and may have several; what
collaboration needs is one name for it that cannot be mistaken. Uniformity matters more than
the quality of any single name.

## The shortcode

The written form of an address is its **shortcode**:

```
<PREFIX>-<KIND>-<number>        SAL-TK-7
```

- `PREFIX`: three capital letters or digits. It belongs to the repository: the one its
  `salon.json` gives, else the first three letters and digits of its name, filled out with `X`.
- `KIND`: two capital letters, the kind of thing. Salon fixes the kinds, and no project
  setting adds one. It gives addresses of these: `TK` a task, `PL` a plan, `CN` a concept,
  `PR` a Desk's proposal, `FU` a follow-up record (SAL-CN-21).
- `number`: a sequential number within the prefix and kind, written with no leading zeroes:
  `SAL-TK-7`, not `SAL-TK-0007`. It is at least 1. An address written with leading zeroes is
  still read as the same address.

## On the page

The page draws a shortcode as a badge, a `code` whose text is the exact shortcode. Where the
world holds a node with that address, pressing the badge selects it. Where it holds none, the
badge is a plain mark. On the selected node's own address, pressing the badge selects its
text. The rule is 19 of `docs/salon/styles/visual.md`.

In the text of a message or of anything else an agent wrote for the person, the page links an
address of the text's own repository:

- a `TK`, `PL` or `PR` address, and a plan's step or part (`SAL-PL-1a`, `SAL-PL-1a.2`);
- the short forms of `PL` and `TK`, without the prefix (`PL-34`, `PL-34d`, `TK-7`). `PR-12`
  stays text, because it is the usual way to write a pull request.

It links one in plain text, and a code span that is exactly one address. It links nothing in a
code block or in an existing web link, nothing inside a longer word, a path, a branch name or a
file name, and no other repository's address. The badge stands inside the link and holds what
was written. One salon does not know is left as written.

Some links open what is no node. An archived task's address opens the task's page. A `PR`
address opens the proposal, fork or draft in its agent's conversation; the draft of a fork's
option not yet taken has no item of its own, so it opens the fork. A part of a step opens its
step.

## Parts beneath a thing

The page addresses a part of a task beneath it, after a slash:

```
SAL-TK-7/implement        a step of the task
SAL-TK-7/implement/2      the second run of that step
SAL-TK-7/merge            the task's merge
```

These name what the page shows. `after` and commands do not read them.

A step of a plan is the one exception. It is written after the plan's address with no slash,
`SAL-PL-1a`, because it is put where a slash is awkward (`after`, a command, a commit
message) and must not be mistaken for a stage of a task's workflow. A part of a step follows
a full stop, `SAL-PL-1a.2`. The letter is written small and read in either case. Salon never
gives the letters `i`, `l` and `o`, and after `z` comes `aa`. A choice in a plan (SAL-CN-7)
is addressed as a plan's step is, `SAL-PL-1m`.

Files and symbols keep their paths and names, which are already single.

An address names a thing, not what salon recorded of it at one time. One record of a task's or
plan's log is named by a [reference](SAL-CN-16-reference.md).

## Rules

- Addresses are issued by the Catalogue's allocator (`src/Salon.Engine/Catalogue.cs`), which
  gives the next number of any kind and knows nothing of what a kind is. An agent never makes
  one up. `salon commit` refuses to name, with `--for`, a task or plan the catalogue has not
  given, or a step its plan does not have.
- The next number of each kind is in `docs/salon/catalogue.json` of the main checkout. The
  allocator also keeps what it has given in a mark in git's shared folder, and gives a number
  above both, so a file put back to an earlier state repeats nothing.
- Salon commits `catalogue.json`, that one file, where the main checkout has a branch checked
  out that is not a task's or a plan's and has no merge or like operation under way. Elsewhere
  it leaves the file written. A commit that fails is reported: to the task's log, in the
  Desk's answer, or by `salon plan address`.
- A plan's branch that is behind the repository's branch by `catalogue.json` alone holds all
  of it. Nothing is taken in for it, no check of the plan runs again for it, and an approved
  landing still lands.
- A repository that has given addresses keeps its prefix. Salon refuses to give one where
  the catalogue holds another prefix.
- An address is never reused or renumbered. Within one clone of a repository the allocator
  gives no number twice. Two clones that both allocate can collide, and salon does not yet
  deal with this.
- A task is named by its address or by its dated id. Its `TK` address is given when it starts,
  and is its only one; it keeps its dated id as the name of its folder and branch.
- A Desk's proposal has a `PR` address, given when the Desk proposes it. The task that comes
  of it is given its own `TK` address when it starts. A proposal may name tasks,
  proposals, and plan steps or gates in its `after`. Once approved it waits until they have
  merged, and its task is given its `TK` address only when it starts.
- A task from before the Catalogue has no address, and its id serves.
- A repository and its Desk have no address. A link has none and is named by its ends.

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
