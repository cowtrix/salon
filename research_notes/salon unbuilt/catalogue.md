# The Catalogue's clerk, the concept register and the unused address kinds

Proposals that are not built. No plan owes them (choice 151 of SAL-TK-548, 2026-12-18). The
Catalogue was raised 2026-11-24 and is not decided.

## What exists (checked in `src/` on 2026-12-18)

- Addresses `XXX-FF-7`: project, two-letter kind, number without leading zeroes. One allocator
  gives the next number of any kind from `docs/salon/catalogue.json` under a lock, and commits it.
- Kinds in code: `TK`, `PL`, `CN`, `PR`. Plan steps are addressed by letters (`SAL-PL-1a`).
- `request_address` gives an author a new `CN` address (and `PL` comes with a plan's start).
- Concepts are files in `docs/salon/concepts/`, one each.

Not built: a clerk, `register`, `update`, `merge`, `withdraw`, `resolve`, `search`, an index, a
check of addresses in a step's output, and automatic expansion into prompts.

## Why addresses

An address is the one agreed way to refer to a thing. The person, 2026-11-25: "This is for general
concept addressability in a recognizable and uniform shortcode. There might be a good name for a
concept - but the issue is there might be *several* good names for a concept, and uniformity of
definition is important for agentic collaborative processes." Of the allocator, the person said:
"we'd prefer a solution which is catalogue-type agnostic (i.e. gives a unique index for every
ABC-XX-0001 pattern, not just TK)".

Risks: models invent plausible addresses, so each one in an agent's output must be checked; an
address means nothing alone, so write a few words of title with it; over-minting turns the index
into noise, concepts most of all; a bare address in a source comment dangles.

## Unused kinds

| Code | What it would address |
|---|---|
| `ST` | A plan step (salon uses letters instead) |
| `DC` | A recorded decision |
| `FN` | A verifier's or reviewer's finding |
| `QN` | A question put to the person (today a question takes a `PR` address) |
| `DK` | A repository's Desk |
| `IF` | A contract other work depends on |
| `RS` | Something external: a document, service, dataset |

Salon fixes the list of kinds; no project setting adds one. A part of a task was to be addressed
beneath it (`SAL-TK-42/implement/2`). Proposed first use: steps, decisions and findings, which are
already cited by hand. A juncture (a fork with closed options) would get a kind beside `QN`.

## Resolve, mint, index and checking

- **The index is derived.** `docs/salon/index.json` maps each address to kind, title, file and
  status. The driver rebuilds it by scanning. It is committed, agents cannot write it, and it is a
  protected path.
- **Tools:** `resolve` (address to title, location, status) and `mint` (kind and title to a new
  address, where the step may create that kind).
- **The driver checks every address** in a step's output and changed files. An unknown one fails
  the step.
- Addresses are never reused or renumbered. A withdrawn item keeps its address with that status.

## Open point: two clones

One allocator avoids collisions within one clone. Two clones that both mint will collide at merge,
and nothing deals with it. A block of numbers or a sub-prefix for each clone keeps addresses
readable; Beads uses hash ids instead, which cannot be read or said
(`research_notes/Multi agent coding orchestrator lessons/gastown_and_beads.md`).

## The Catalogue's requests and two layers

The one place where addressable things are registered and updated. Any step may propose.

| Request | Effect |
|---|---|
| `register` | New entry: kind, title, short definition, where it lives, who proposed it |
| `update` | Change an entry, with a reason |
| `merge` | Fold one entry into another; the old address redirects |
| `withdraw` | Mark withdrawn; the address is kept |
| `resolve`, `search` | Read-only, open to every step |

- **The registrar is code.** It validates, allocates, catches exact and near-exact duplicates by
  normalised title, writes, rebuilds the index and logs. Mechanical kinds need nothing more.
- **The clerk is an agent**, only for concepts, interfaces and decisions. Fresh context,
  read-only, not in the requester's lineage. It answers accept, merge, reject or refer to the
  person: is this an existing concept under another name, is the definition clear and consistent,
  does this update clarify or change the meaning?
- **It does not block the requester.** The address is issued at once with status `proposed`; the
  clerk handles a batch when the step ends; a merge turns the address into a redirect and the
  driver rewrites the step's citations.
- **A clarification** the clerk may accept. **A redefinition** goes to the person with every place
  that cites the address, since each may now be wrong. Each entry keeps a dated change line.

## The concept register

Proposed: `docs/salon/concepts.md`, one short entry each, protected, written only by the
Catalogue. The files in `docs/salon/concepts/` now hold concepts, so what remains of this is the
curation: the clerk, redirects and the redefinition rule.

## Automatic expansion

When a step's inputs cite an address, the driver adds the entry's title and definition to the
prompt, so the agent need not look it up.

**A risk to design against.** Definitions go into the prompts of later steps, so the register
would let one agent's text reach many, including ones it should have no channel to. So the clerk
screens entries (an entry says what a thing is and never tells a reader what to do); expanded
entries are labelled as reference with no authority; new concepts show to the person as they
arrive; and a verifier's prompt is not expanded with entries the judged author registered. Since
expansion is not built, this is no gap today.

## The same pattern elsewhere

A single writer with a deterministic core and a clerk only for judgement could also serve plan
documents (agents propose edits), model profiles and the project board's upkeep. Proposed: build
the concept Catalogue first, then decide.

## Open points

- How much goes to the person? Proposed: redefinitions need approval; new concepts are shown.
- Each clerk batch is a model call; batching per step bounds it.
- Who may propose: any step (proposed), or a right per step.
- Build order: after the tool endpoint; it was also placed after boards.
