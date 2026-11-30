# Plan execution: the owner begins

2026-11-30. By hand, after the planner's note. The human: "Let's proceed with the O work by
hand".

## What was done

Step O2 of `plans/plan_execution_plan.md`.

- An approved plan has an owner: a conversation on the machine, in the folder that holds
  the plan's note. `OwnerRoom` is the engine's side of it.
- A session that begins is told the owner's standing text, the plan as it stands on the
  plan's branch, the note, and each of the plan's tasks with its summary. A session that
  is lost begins again the same way. A session in being is not told them again.
- A conversation may now have an opening, told to each session that begins and to no
  other. The Desk has none.
- The owner ends when the plan's last gate has landed or the plan is declined: no turn is
  given after, and a plan not approved has no owner.
- `salon plan owner <address> [<text>]` says something to the owner and prints what it
  answers.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- Nothing gives the owner a turn but the command (O3), and it has no tools (O4).
- Its turns are counted against no budget (O5), and it is on no page (G3).
- Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,318 passed, none failed.
- Process tier, on the code the verifier first read: 1,059 passed, none failed. It is the
  first run of that tier with no failure since this plan began.
- One verifier, read-only and on another model (Opus; the author was Fable), read the step
  twice. It first refused: the opening told the owner to find a left-out summary in the
  task's folder, where a merged task's is not, and named tasks by address with no id; and
  the plan said less than the code of how the owner's model is found. It passed the mends.

## Friction

- A plan task's summary is committed on the plan's branch and not kept in its folder. The
  author's test found that; the verifier found the sentence that still said otherwise.
- The Desk's conversation was built to be held by anything: the owner needed one new
  setting and no change to how a turn is given.
- The process tier holds the build output for twelve minutes, so the mends waited on it.
