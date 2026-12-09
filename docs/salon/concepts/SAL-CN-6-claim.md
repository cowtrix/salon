# SAL-CN-6 Claim

Kind `CN`: a project term with an agreed meaning.

## Definition

A **claim** is the memory and processors a command asks of the machine before it begins. Claims
wait in one queue for the whole machine.

## Rules

A build, test or look an agent calls, and each check, claims memory and processors before it
begins. It waits in one queue with every salon process on the machine until it is first and its
claim fits, and shows "waiting for resources". The claim is measured, on Windows: the largest
of the last five runs of that kind of command in the repository, and a quarter more. A kind
never measured claims a third of the budget, as does a look and every command off Windows.
Memory is admitted against what the machine has free, less a tenth, less what the commands
already admitted have yet to take; processors against the budget. The budget is three quarters
of the machine, or what `budget.json` in the data folder says (`{ "memoryMb": N, "cpus": N }`),
and the runs are kept beside it in `command-runs.json`. A check or tool given `"claims"` in
`salon.json` claims that instead, and `{}` claims nothing. An agent's call that waits five
minutes is answered with its place and, where it can be told, about when its turn comes; its
place is kept for its next call of the same kind, and held two minutes once its turn comes. A
step offered such a command is given half an hour more than its own time for the waits.
