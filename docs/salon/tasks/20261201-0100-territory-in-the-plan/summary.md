# A plan's document names its territory

A change to step P2 of `plans/plan_execution_plan.md`. Built by hand.

## What was asked

"The territory seems like something that should be embedded in the plan or tasks
themselves, not in our approval command?" and "Let's build it before the trial" (the
human, 2026-11-30).

## What was built

- A plan's document has a line `Territory: src/**, tests/**`, and may have `Budget:
  2,000,000`. `Plans.Read` reads both.
- `salon plan approve <address> [--budget <tokens>]` grants the territory the document
  names and prints it. `--territory` is gone. A plan with no territory line is not
  approved, and `salon plan check` says so.
- `--budget` is used in place of the document's, and one of the two is needed.
- Either line written twice or wrongly is a problem of the plan.
- An approved change of territory is written into the document's line.
- `SAL-PL-1` has its two lines.

## Checks

- `dotnet build`: clean.
- First tier: 5,434 passed, none failed.
- Process tier: run in full before this change, at `f9ff6a0`: 1,057 passed, 3 failed.
  Two were tests left stale by the Desk's new tools and one a test that lost a race it
  set up; all three are mended and pass. Run again in full after this change, at `407d21d`:
  1,060 passed, none failed.
- Verifier (a different model, read-only): see below.

## What the verifier found

Verified at its one reading, with faults. Mended since and not read again:

- A territory line ending in a full stop gave a path with the stop in it.
- The owner's proposed territory kept its backticks, where the document's does not.
- `salon plan check` failed on a plan whose log could not be read.
- The territory was read from the file on disk, and the check that it is committed
  read the file a second time. It is now read from the commit.

Left, and written in the plan: prose that begins `Territory:` or `Budget:` is read as
the plan's; a change of territory alone now makes a commit on the plan's branch;
nothing tells an agent that writes a plan to give it these lines.

## Friction

- The flag was the author's choice at P2, written down as open to the human, and stood
  for nine slices before the human read the command and asked.
- Thirty-two tests approve a plan through the engine with a territory given. They were
  left as they are: the engine keeps that way in, and the command no longer uses it.
- A missing territory could not be made a refusal of `salon plan check` without
  refusing the steps of plans approved before this.
