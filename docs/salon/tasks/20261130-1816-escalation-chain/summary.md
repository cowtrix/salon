# An escalation goes up: the owner, the Desk, the user

Steps E1 and E3 of `plans/plan_execution_plan.md`, and the test O4 asks for. Built by
hand.

## What was asked

"Let's continue" (the human, 2026-11-30), after "Let's proceed with the O work by hand".
E1: "An escalation gives each agent above it a turn in order: the plan's owner, then the
Desk, then the user. An agent that does not settle it passes it up with a line." E3: "A
turn that fails or runs out passes the escalation up, recorded as that." O4: the owner
"has none that decides a review or a gate, and a test holds that."

## What was built

- A test that calls every tool salon's tool server offers, and some made up, as a plan's
  owner: all but the owner's five are refused, and no log gains a line.
- What of a plan waits on someone above its tasks is named (`Owner.Escalations`): a task
  escalated or stopped at its own budget, a check failed on the plan's branch, a
  conflict no task mends, a step that cannot be met, the plan's budget used up.
- `pass_up`, a tool of the owner and of the Desk. The owner's turn ending with nothing
  done about an escalation, failing, or not being given passes it up without a line.
- The server records each passing in the plan's log, tells the Desk with what the owner
  said, and gives the Desk a turn. The Desk's passing, or its turn ending, leaves the
  escalation waiting on the user.
- `salon plan show` says what is with the Desk or waits on the user, and what each said.
- A turn that failed now counts only for what it was told of, for a ready step's brief
  as well as for an escalation.

## Checks

- `dotnet build`: clean.
- First tier: 5,371 passed, none failed. The tool server's own tests: 21 passed.
- Process tier: not run, as for the two slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): refused E1 and E3, then verified all three.

## What the verifier found

- First reading. The O4 test held only a list of names, not what the owner could reach.
  An escalation told during a turn went up as failed when that turn failed, though no
  turn had been told of it. One could stay with the Desk for good after a turn cut off
  or a Desk process that failed. A conflict whose mend ended was never put to the owner
  as its to pass up. An owner could pass something up and act on it in one turn.
- Second reading, verified. One more fault: an escalation the Desk had answered stayed
  with it while anything else said to the Desk had no turn. Mended, and put to it again.

## Friction

- An existing test broke for a right reason: its fake server could give the owner no
  turn, so the escalation went up, and what the owner then asked was refused. The
  fixture was changed, not the code, and the verifier was asked to judge that.
- The first design let bringing a task up to date release the escalation at once, which
  that same test showed to be wrong: the owner lost the task before it heard how the
  bringing up to date went.
- Three slices are now committed without the process tier. None of this is tested
  through a real process.
- The folders of the four summaries before this are dated a day ahead of the clock.
