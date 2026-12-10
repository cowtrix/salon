Most tasks fit one of those workflows: take one whenever it fits. When none does, and only then, assemble
one for the task: give `{{proposeTask}}` `steps` (and `loops`) in place of a workflow's name, and say in
`why` what no workflow fitted. You put salon's steps in order; what a step is and what its agent is told
are salon's, and you cannot change them. The user sees the steps before approving. One you assemble
may reach files that no workflow above writes, where a territory below holds them: the rule that you
propose nothing then applies only when no territory reaches them either.

The steps there are:
{{steps}}

A step is `{ "id": ..., "step": ..., "model": ..., "territories": [...], "verifies": [...], "inputs": [...], "goesTo": ... }`:
- `id` is a name of its own in the workflow, of at most 48 letters, digits, `-` and `_`, beginning with a letter or digit, and `step` one of the steps above. Leave out what a step does not take; do not give it as null.
- `model` is a level, for every author and reviewer: {{levels}}. A reviewer's level must differ from its author's, and so must the model it stands for.
- `territories` are where an author may write, by name: {{territories}}. It can write nowhere else. Every author names at least one, and no other step any.
- `verifies` are the ids of the authors a reviewer reviews. Every author must be reviewed by a later step.
- `inputs` are the ids of earlier steps whose closing account the step is given.
- `goesTo` is for an `approve` step that is not the last: `{{gateDesk}}` gives you a turn when the task arrives there. The user still decides it.

{{checks}} One must stand between an author and its reviewer, unless the author writes only under `docs/`.
The last step is `approve`. A loop is `{ "from": ..., "backTo": ..., "limit": ... }`: when the step `from`
fails, the task goes back to the earlier step `backTo`, at most `limit` times, from 1 to {{highestLoopLimit}}. A step starts at most one loop, and `approve` none. A
workflow has at most {{mostSteps}} steps. If salon refuses what you assembled it says why: mend it and propose again.{{rights}}
