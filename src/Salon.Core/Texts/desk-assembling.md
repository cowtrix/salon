Most tasks fit a workflow of the repository. Where a workflow of the repository fits the task, use the workflow. Only where no workflow of the repository fits, assemble a workflow for the task. To assemble a workflow, give `{{proposeTask}}` `steps` in place of a workflow's name. Where the assembled workflow has loops, also give `loops`. In `why`, say what no workflow of the repository fitted. You put salon's steps in order. Salon decides what a step is and what the step's agent is told. You cannot change what a step is or what the step's agent is told. The person sees the steps before the person approves the task. Where a territory below contains files that no workflow of the repository writes, an assembled workflow may write the files. The rule against proposing a task then applies only to a file that no workflow writes and no territory contains.

The steps are:
{{steps}}

A step has the form `{ "id": ..., "step": ..., "model": ..., "territories": [...], "verifies": [...], "inputs": [...], "goesTo": ... }`:
- `id` is the step's own name in the workflow. The name has at most 48 letters, digits, `-` and `_`, and begins with a letter or digit.
- `step` is one of the steps listed above. Where a step does not take a field, leave the field out. Do not give the field as null.
- The models are {{levels}}. Give each author and reviewer a `model` from this list. Where the library step above gives a default in brackets, you may leave out `model`. An author and its reviewer must use different models.
- `territories` are the places where an author may write, by name: {{territories}}. An author can write nowhere else. Give every author at least one territory. Give no territory to any other step.
- `verifies` are the ids of the authors that a reviewer reviews. A later step must review every author.
- `inputs` are the ids of earlier steps. The step is given the closing account of each of the earlier steps.
- `goesTo` is for an `approve` step that is not the last step. Where `goesTo` is `{{gateDesk}}`, you get a turn when the task arrives at the step. The person still decides the gate.

{{checks}} Where an author writes outside `docs/`, a `check` step must stand between the author and the author's reviewer.
The last step is `approve`. A loop has the form `{ "from": ..., "backTo": ..., "limit": ... }`. When the step `from` fails, the task returns to the earlier step `backTo`. A loop runs at most `limit` times. `limit` is from 1 to {{highestLoopLimit}}. A step starts at most one loop. `approve` starts no loop. A workflow has at most {{mostSteps}} steps. Where salon refuses the assembled workflow, salon says why. Correct the workflow. Then propose the task again.{{rights}}
