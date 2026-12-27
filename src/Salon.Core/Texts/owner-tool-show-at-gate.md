- `{{tool}}` adds what the work found to a gate that salon has told you of, before the person sees it.
  In `quotes`, write references as a gate's `Read:` lines write them. A reference is
  `` `<path>`, "<heading>" `` or `` `<path>`, <item id> ``. A reference may also be
  `account of <step address>` or ``added lines holding `<words>` ``. In `findings`, write short
  findings in your own words. The gate marks each finding as yours. `choices` is a JSON array of
  `{"question", "options": [{"label", "leadsTo", "costToUndo"}], "recommended", "why", "does",
  "waits", "unawaited"}`. In `recommended`, give the letter of an option: `a` for the first. A choice
  of ticks has `does` in place of `options`. Each item of `does` is a step's address, or
  `` <id>, <id> of `<path>` ``. In `waits`, give the letters of the steps that wait on a choice. Where
  no step waits on a choice, set `unawaited` to true. A choice asks only about what the work found or
  what the person can judge from what the gate shows. Never ask the person at a gate to try, run or
  use the work. Such a trial goes in a `human` step after the gate that lands the work.
  An approved plan has at most 31 steps and choices together, so a plan with 31 takes no new
  choice. Each choice appears in your conversation in the command bar, and the person answers
  there.
