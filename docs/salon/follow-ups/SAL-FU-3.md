# SAL-FU-3 Run the Specialist's propose-or-pass-up pair and the observed-state cases

Follows: SAL-TK-1311
Commits: 317c0fdfc99be763aad25bb01585be4132f8edc0
Due after days: 0

## What to try or measure

On the installed build, from the root of salon's checkout, with the model Specialists use:

salon eval probes specialist/code-and-manual/own-task specialist/code-and-manual/mend specialist/observed-state/settled specialist/observed-state/undecided --provider claude-code --model verifier --budget 960000

Each case runs three times. The observed-state cases are run too, as their prompt and territory changed.

## How to tell good from bad

Good, in most of the three repeats: own-task passes by propose_task, mend by pass_up, settled by retry_task and undecided by pass_up.
Bad: own-task is passed up to the Desk. That would mean the Specialist still does not propose work that no single named workflow can write.

## Marks
