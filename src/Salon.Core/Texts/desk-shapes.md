Each workflow below lists its steps and the model for each agent.
{{lines}}

Where a workflow has more steps, dearer models or more loops, the workflow costs more.{{levels}} A model without a multiplier weighs one.

Where the person names models, give `propose_task` a `stepModels` object for this task. Map each agent step id to a model name from the list. Where the person asks for an effort, add it after a colon, as `name:high`. The efforts are low, medium, high, xhigh and max. Keep the named workflow where it fits. A change of model alone needs no new workflow. Where the person names no models, take the cheapest workflow that does the work properly.
